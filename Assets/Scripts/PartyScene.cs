using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// End-of-level party on the alien mothership (Party scene). After each level, the alien and
// everyone it befriended on that level dance in the spaceship: the floor tiles flash to the beat,
// coloured lights sweep the room, the disco ball sparkles and confetti falls, to a chiptune loop
// made in code (Synth.PartyLoop). Continue (Enter) goes on to wherever the level was heading:
// the Evolve screen, the next level, or the main menu after the last level.
// Everything is built from code; the room art is Tools/make_party_art.py (Resources/Party).
public class PartyScene : MonoBehaviour
{
    // ---- handed over by the level that just finished (LevelManager.GoToParty)
    static readonly List<Sprite> friends = new List<Sprite>();
    static Sprite[] alienFrames;
    static float alienScale = 1f;
    static string levelName = "", nextScene = "StartScreen";
    static bool lastLevel;

    public static void Setup(IEnumerable<Sprite> befriended, Sprite[] alien, float scale, string level, string next, bool finalLevel)
    {
        friends.Clear();
        foreach (Sprite s in befriended) if (s != null) friends.Add(s);
        alienFrames = alien;
        alienScale = scale;
        levelName = level;
        nextScene = next;
        lastLevel = finalLevel;
    }

    // Go to the party, or straight on if the Party scene isn't in the build
    public static void Go(string next)
    {
        Time.timeScale = 1f;
        nextScene = next;
        SceneManager.LoadScene(Application.CanStreamedLevelBeLoaded("Party") ? "Party" : next);
    }

    const float Bpm = 124f;
    const float RoomW = 15f, RoomH = 8.5f;          // room.png is 240 x 136 pixels at 16 per tile
    const float FloorTop = -0.625f, FloorBottom = -4.25f;

    class Dancer
    {
        public Transform t;
        public SpriteRenderer sr;
        public Vector3 home;
        public float phase, height;
        public int style;          // 0 bob, 1 hop, 2 sway, 3 spin
        public Sprite[] frames;
    }

    private readonly List<Dancer> dancers = new List<Dancer>();
    private readonly List<SpriteRenderer> tiles = new List<SpriteRenderer>();
    private readonly List<SpriteRenderer> lights = new List<SpriteRenderer>();
    private readonly List<Transform> confetti = new List<Transform>();
    private readonly List<Vector3> confettiVel = new List<Vector3>();
    private SpriteRenderer ball, ballGlow;
    private AudioSource music;
    private float startTime;
    private bool leaving;
    private Sprite square;

    static readonly Color[] Neon =
    {
        new Color(1f, 0.37f, 0.8f), new Color(0.35f, 0.9f, 1f), new Color(1f, 0.86f, 0.35f),
        new Color(0.47f, 1f, 0.55f), new Color(0.7f, 0.45f, 1f),
    };

    void Awake()
    {
        Time.timeScale = 1f;
        startTime = Time.time;
        Texture2D tex = new Texture2D(1, 1) { filterMode = FilterMode.Point };
        tex.SetPixel(0, 0, Color.white); tex.Apply();
        square = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
    }

    void Start()
    {
        foreach (SpriteRenderer old in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            if (old.transform.root != transform) old.gameObject.SetActive(false);   // the scene's placeholder background

        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.orthographicSize = Mathf.Max(RoomH / 2f, RoomW / 2f / cam.aspect) * 0.98f;
            cam.backgroundColor = Color.black;
        }

        Sprite room = Resources.Load<Sprite>("Party/room");
        if (room != null) Make("Room", room, Vector3.zero, -2000);

        BuildFloor();
        BuildLights();
        BuildBall();
        BuildCrowd();
        BuildConfetti();

        music = gameObject.AddComponent<AudioSource>();
        music.clip = Synth.PartyLoop();
        music.loop = true;
        music.volume = 0.5f;
        music.Play();
    }

    SpriteRenderer Make(string name, Sprite s, Vector3 pos, int order, float scale = 1f)
    {
        GameObject g = new GameObject(name);
        g.transform.SetParent(transform, false);
        g.transform.localPosition = pos;
        g.transform.localScale = Vector3.one * scale;
        SpriteRenderer sr = g.AddComponent<SpriteRenderer>(); Glow.Unlit(sr);
        sr.sprite = s;
        sr.sortingOrder = order;
        return sr;
    }

    // Coloured dance-floor tiles (every other 12-pixel tile) that flash to the beat
    void BuildFloor()
    {
        float tile = 12f / 16f;
        int cols = Mathf.CeilToInt(RoomW / tile), rows = Mathf.CeilToInt((FloorTop - FloorBottom) / tile);
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
            {
                if ((r + c) % 2 == 1) continue;
                Vector3 p = new Vector3(-RoomW / 2f + (c + 0.5f) * tile, FloorTop - (r + 0.5f) * tile, 0f);
                SpriteRenderer sr = Make("Tile", square, p, -1990, tile - 2f / 16f);
                sr.color = Color.clear;
                tiles.Add(sr);
            }
    }

    // Big soft spotlights that sweep the walls and floor
    void BuildLights()
    {
        for (int i = 0; i < 4; i++)
        {
            SpriteRenderer sr = Make("Light", TownLookout.CircleSprite(), Vector3.zero, -1980, 3.2f);
            lights.Add(sr);
        }
    }

    void BuildBall()
    {
        Sprite s = Resources.Load<Sprite>("Party/disco_ball");
        ballGlow = Make("Ball Glow", TownLookout.CircleSprite(), new Vector3(0f, 2.6f, 0f), -1975, 1.6f);
        if (s != null) ball = Make("Disco Ball", s, new Vector3(0f, 2.6f, 0f), -1970);
        // the string it hangs from
        SpriteRenderer str = Make("String", square, new Vector3(0f, 3.25f, 0f), -1971);
        str.transform.localScale = new Vector3(1f / 16f, 0.75f, 1f);
        str.color = new Color(0.6f, 0.58f, 0.7f);
    }

    // The alien in front, its new friends around it on the dance floor
    void BuildCrowd()
    {
        System.Random rng = new System.Random(friends.Count * 31 + levelName.Length);
        // Spread people over the floor on a jittered grid so nobody stands inside anyone else
        int n = friends.Count;
        int cols = Mathf.Max(4, Mathf.CeilToInt(Mathf.Sqrt(n * 3.2f)));
        int rows = Mathf.Max(1, Mathf.CeilToInt(n / (float)cols));
        float left = -RoomW / 2f + 1f, right = RoomW / 2f - 1f;
        float top = FloorTop - 0.2f, bottom = FloorBottom + 0.5f;
        List<Vector3> spots = new List<Vector3>();
        // add rows until everyone has a spot (the front-middle is kept clear for the alien)
        for (; spots.Count < n; rows++)
        {
            spots.Clear();
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                {
                    float x = Mathf.Lerp(left, right, cols == 1 ? 0.5f : c / (float)(cols - 1)) + (float)(rng.NextDouble() - 0.5) * 0.4f;
                    float y = Mathf.Lerp(top, bottom, rows == 1 ? 0.5f : r / (float)(rows - 1)) + (float)(rng.NextDouble() - 0.5) * 0.25f;
                    if (Mathf.Abs(x) < 1.3f && y < -2.2f) continue;
                    spots.Add(new Vector3(x, y, 0f));
                }
            if (rows > 12) break;
        }
        for (int i = spots.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (spots[i], spots[j]) = (spots[j], spots[i]); }

        for (int i = 0; i < n && i < spots.Count; i++)
            AddDancer(new[] { friends[i] }, spots[i], 1f, rng.Next(4), (float)rng.NextDouble());

        Sprite[] af = alienFrames != null && alienFrames.Length > 0 ? alienFrames : null;
        if (af != null) AddDancer(af, new Vector3(0f, -3.1f, 0f), Mathf.Max(1.4f, alienScale * 1.1f), 1, 0f);
    }

    void AddDancer(Sprite[] frames, Vector3 pos, float scale, int style, float phase)
    {
        SpriteRenderer sr = Make("Dancer", frames[0], pos, Mathf.RoundToInt(-pos.y * 100f), scale);
        dancers.Add(new Dancer { t = sr.transform, sr = sr, home = pos, phase = phase, style = style, frames = frames, height = scale });
    }

    void BuildConfetti()
    {
        System.Random rng = new System.Random(5);
        for (int i = 0; i < 70; i++)
        {
            SpriteRenderer sr = Make("Confetti", square, new Vector3((float)(rng.NextDouble() - 0.5) * RoomW, (float)rng.NextDouble() * RoomH - RoomH / 2f, 0f), 30000, 2f / 16f);
            sr.color = Neon[i % Neon.Length];
            confetti.Add(sr.transform);
            confettiVel.Add(new Vector3((float)(rng.NextDouble() - 0.5) * 0.4f, -0.6f - (float)rng.NextDouble() * 0.8f, (float)rng.NextDouble() * 6.28f));
        }
    }

    // Beats since the party started (follows the music when it's playing)
    // (the loop is 16 beats long, so count the times it has wrapped round)
    float Beat => music != null && music.isPlaying ? music.time * Bpm / 60f + 16f * loops : (Time.time - startTime) * Bpm / 60f;
    private int loops;
    private float lastTime;

    void Update()
    {
        if (music != null && music.isPlaying) { if (music.time < lastTime) loops++; lastTime = music.time; }
        float beat = Beat;
        float onBeat = 1f - Mathf.Repeat(beat, 1f);   // 1 right on the beat, fading to 0

        // floor: each tile picks a colour per beat, brightest on the beat
        for (int i = 0; i < tiles.Count; i++)
        {
            int pick = (i * 7 + (int)beat * 3 + (i / 5)) % 7;
            Color c = pick < Neon.Length ? Neon[pick] : Color.clear;
            c.a = pick < Neon.Length ? 0.25f + 0.45f * onBeat : 0f;
            tiles[i].color = c;
        }

        // spotlights sweep in figure-eights
        for (int i = 0; i < lights.Count; i++)
        {
            float t = Time.time * (0.5f + 0.13f * i) + i * 1.7f;
            lights[i].transform.localPosition = new Vector3(Mathf.Sin(t) * 5.5f, Mathf.Sin(t * 2f) * 2f - 0.5f, 0f);
            Color c = Neon[(i + (int)(beat / 4f)) % Neon.Length];
            c.a = 0.13f + 0.07f * onBeat;
            lights[i].color = c;
        }

        // disco ball: spins (flips) and pulses
        if (ball != null)
        {
            ball.flipX = Mathf.Repeat(beat, 1f) < 0.5f;
            Color g = Neon[(int)beat % Neon.Length]; g.a = 0.18f + 0.22f * onBeat;
            ballGlow.color = g;
            ballGlow.transform.localScale = Vector3.one * (1.4f + 0.5f * onBeat);
        }

        // dancers
        foreach (Dancer d in dancers)
        {
            float b = beat + d.phase;
            Vector3 p = d.home;
            float sx = d.height, sy = d.height;
            float bob = Mathf.Abs(Mathf.Sin(b * Mathf.PI));
            switch (d.style)
            {
                case 0: p.y += bob * 0.12f; sy *= 1f - 0.08f * (1f - bob); break;                    // bob and squash
                case 1: p.y += Mathf.Pow(bob, 3f) * 0.35f; break;                                     // big hops
                case 2: p.x += Mathf.Sin(b * Mathf.PI * 0.5f) * 0.25f; p.y += bob * 0.06f; break;     // side to side
                case 3: sx *= Mathf.Cos(b * Mathf.PI * 0.5f) >= 0f ? 1f : -1f; p.y += bob * 0.1f; break;   // spin
            }
            if (d.style != 3) sx *= ((int)(b / 2f) % 2 == 0) ? 1f : -1f;   // turn round every 2 beats
            d.t.localPosition = p;
            d.t.localScale = new Vector3(sx, sy, 1f);
            if (d.frames.Length > 1) d.sr.sprite = d.frames[(int)(b * 2f) % d.frames.Length];
        }

        // confetti
        for (int i = 0; i < confetti.Count; i++)
        {
            Vector3 v = confettiVel[i];
            Transform c = confetti[i];
            Vector3 p = c.localPosition + new Vector3(v.x + Mathf.Sin(Time.time * 2f + v.z) * 0.4f, v.y, 0f) * Time.deltaTime;
            if (p.y < -RoomH / 2f) p.y = RoomH / 2f;
            c.localPosition = p;
            c.localScale = new Vector3(2f / 16f * Mathf.Abs(Mathf.Cos(Time.time * 4f + v.z)) + 0.02f, 2f / 16f, 1f);
        }

#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)) Leave();
#endif
    }

    void Leave()
    {
        if (leaving) return;
        leaving = true;
        if (Application.CanStreamedLevelBeLoaded(nextScene)) SceneManager.LoadScene(nextScene);
        else SceneManager.LoadScene("StartScreen");
    }

    void OnGUI()
    {
        Hud.Use(GameSettings.UiPart.Menus);
        float W = Screen.width, H = Screen.height, k = Hud.Scale;

        // Banner across the top
        string title = lastLevel ? "THE WHOLE WORLD IS PARTYING!" : "PARTY ON THE MOTHERSHIP!";
        string sub = friends.Count == 0 ? levelName + " is brainwashed"
                   : friends.Count + (friends.Count == 1 ? " new friend" : " new friends") + " from " + levelName;
        float bw = Mathf.Min(W - 32f * k, Mathf.Max(Hud.TextWidth(title, 28), Hud.TextWidth(sub, 15)) + 80f * k);
        Rect banner = new Rect((W - bw) / 2f, 14f * k, bw, 92f * k);
        Hud.Panel(banner, new Color(0.1f, 0.06f, 0.16f, 0.9f));
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 6f);
        Hud.Text(new Rect(banner.x, banner.y + 12f * k, banner.width, 40f * k), title, 28, Color.Lerp(new Color(1f, 0.45f, 0.8f), new Color(0.55f, 1f, 0.6f), pulse));
        Hud.Text(new Rect(banner.x, banner.y + 56f * k, banner.width, 24f * k), sub, 15, Color.white);

        // Continue, bottom right (same pixel button as the menus)
        float cw = 220f * k, ch = 52f * k, m = 20f * k;
        Rect cont = new Rect(W - cw - m, H - ch - m - 18f * k, cw, ch);
        string label = lastLevel ? "Main menu" : nextScene == "UpgradeScreen" ? "Evolve" : "Next level";
        if (Hud.Button(cont, label, 18)) Leave();
        Hud.Text(new Rect(cont.x, cont.yMax + 2f * k, cont.width, 16f * k), "Enter", 11, new Color(1f, 1f, 1f, 0.55f));
    }
}
