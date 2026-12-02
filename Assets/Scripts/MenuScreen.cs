using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Start screen and game over screen (same script, two kinds).
public class MenuScreen : MonoBehaviour
{
    public enum Kind { Start, GameOver }

    public Kind kind = Kind.Start;
    public string gameTitle = "XENOMORPH";
    public string gameScene = "Level1";
    public string startScene = "StartScreen";

    public AudioSource buttonSound;    // click for menu keys and buttons (Talia)

    // Stage select (start screen only): jump straight to any built level.
    // Stages after Level 1 need the skills from the evolutions before them, so those are picked here too.
    private bool stageSelect;
    private int selected;                                   // index into Stages()
    private readonly int[] picks = new int[UpgradePath.Tiers.Length];   // skill picked per evolution

    // Scoreboard screen (start screen only): best number of friends on each level
    private readonly ScoreboardScreen scores = new ScoreboardScreen();

    // Controls (Tab) and Settings pages, shared with the in-level pause menu
    private bool showControls, showSettings;

    struct Stage { public string name, scene; }

    static Stage[] Stages()
    {
        Stage[] list = new Stage[UpgradePath.Tiers.Length + 1];
        list[0] = new Stage { name = "Quiet Farm Town", scene = "Level1" };
        for (int i = 0; i < UpgradePath.Tiers.Length; i++)
        {
            string n = UpgradePath.Tiers[i].nextLevel;
            int colon = n.IndexOf(':');
            list[i + 1] = new Stage { name = colon >= 0 ? n.Substring(colon + 1).Trim() : n, scene = UpgradePath.Tiers[i].scene };
        }
        return list;
    }

    static bool Playable(Stage s) => !string.IsNullOrEmpty(s.scene) && Application.CanStreamedLevelBeLoaded(s.scene);

    // When the game starts up, Talia's intro cutscene plays before the start screen (once per launch)
    void Start()
    {
        if (kind == Kind.Start && !CutScene.Played && Application.CanStreamedLevelBeLoaded("CutScene"))
            SceneManager.LoadScene("CutScene");
        if (kind == Kind.GameOver) GameOverTips.Build();   // hint tips for what went wrong
    }

    void Update()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        if (kb == null) return;
        if (scores.Open) { scores.HandleKeys(kb); return; }
        if (showControls || showSettings)
        {
            if (kb.escapeKey.wasPressedThisFrame || (showControls && kb.tabKey.wasPressedThisFrame)) showControls = showSettings = false;
            return;
        }
        if (stageSelect)
        {
            int count = Stages().Length;
            if (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame) { PlayButtonSound(); selected = (selected + count - 1) % count; }
            if (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame) { PlayButtonSound(); selected = (selected + 1) % count; }
            for (int i = 0; i < count && i < 9; i++)
                if (kb[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) { PlayButtonSound(); selected = i; }
            if (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) { PlayButtonSound(); PlayStage(selected); }
            if (kb.escapeKey.wasPressedThisFrame) { PlayButtonSound(); stageSelect = false; }
            return;
        }
        if (kb.tabKey.wasPressedThisFrame) { PlayButtonSound(); showControls = true; return; }
        if (kind == Kind.GameOver && kb.tKey.wasPressedThisFrame) { PlayButtonSound(); GameOverTips.Next(); return; }
        if (kind == Kind.Start && kb.sKey.wasPressedThisFrame) { PlayButtonSound(); stageSelect = true; return; }
        if (kind == Kind.Start && kb.bKey.wasPressedThisFrame) { PlayButtonSound(); scores.Open = true; return; }
        if (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.rKey.wasPressedThisFrame) { PlayButtonSound(); Play(); }
        if (kb.escapeKey.wasPressedThisFrame) { PlayButtonSound(); Back(); }
#else
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.R)) Play();
        if (Input.GetKeyDown(KeyCode.Escape)) Back();
#endif
    }

    void Play()
    {
        if (kind == Kind.Start)
        {
            UpgradePath.Reset();   // a new game starts with no evolutions
            SceneManager.LoadScene(gameScene);
        }
        else SceneManager.LoadScene(Application.CanStreamedLevelBeLoaded(GameResult.Scene) ? GameResult.Scene : gameScene);   // try the same level again
    }

    void PlayStage(int index)
    {
        Stage[] stages = Stages();
        if (index < 0 || index >= stages.Length || !Playable(stages[index])) return;
        UpgradePath.Reset();
        // Give the alien the skills it would have evolved by this stage
        for (int t = 0; t < index && t < UpgradePath.Chosen.Length; t++) UpgradePath.Chosen[t] = picks[t];
        SceneManager.LoadScene(stages[index].scene);
    }

    void Back()
    {
        if (kind == Kind.GameOver) SceneManager.LoadScene(startScene);
        else Application.Quit();
    }

    // Same pixel-art style as the in-game HUD (PixelFont + Hud panels and buttons)
    void OnGUI()
    {
        Hud.Use(GameSettings.UiPart.Menus);
        if (stageSelect) { DrawStageSelect(); return; }
        if (scores.Open) { scores.Draw(); return; }
        if (showControls) { if (MenuPages.DrawControls(null)) showControls = false; return; }
        if (showSettings) { if (MenuPages.DrawSettings()) showSettings = false; return; }
        float W = Screen.width, H = Screen.height, k = Hud.Scale;
        bool start = kind == Kind.Start;

        string title = start ? gameTitle : "GAME OVER";
        Color titleColor = start ? new Color(0.55f, 1f, 0.6f) : new Color(1f, 0.35f, 0.35f);
        Hud.Text(new Rect(0, H * 0.14f, W, H * 0.16f), title, 72, titleColor);

        string sub = start
            ? "A lonely alien crash-lands on Earth.\nBrainwash the people before they escape!"
            : GameResult.Reason + "\nFriends " + GameResult.Friends + "/" + GameResult.Needed + "   Escaped " + GameResult.Escaped
              + "\nBest on this level: " + Scoreboard.Best(GameResult.Level) + " friends";
        Hud.Text(new Rect(0, H * 0.34f, W, H * 0.12f), sub, 16, Color.white);

        // The start screen has 5 buttons, so they are a little smaller there
        float bw = 260f * k, bh = (start ? 44f : 56f) * k, gap = (start ? 10f : 18f) * k;
        float bx = (W - bw) / 2f, by = H * 0.47f;
        if (!start)
        {
            // Game over: a tip box under the result, the buttons below it
            // tall enough for a 3-line tip at full size on every window (at 900p tips wrap to 3 lines)
            float tw = 700f * k, th = 158f * k;
            string close = GameOverTips.CloseCall;
            if (close != null) Hud.Text(new Rect(0, by - 6f * k, W, 22f * k), close, 15, new Color(1f, 0.85f, 0.35f));
            GameOverTips.Draw(new Rect((W - tw) / 2f, by + 22f * k, tw, th));
            by += th + 44f * k;
        }
        if (Hud.Button(new Rect(bx, by, bw, bh), start ? "Start" : "Try again", 20)) { PlayButtonSound(); Play(); }
        if (start)
        {
            if (Hud.Button(new Rect(bx, by + bh + gap, bw, bh), "Stage select", 20)) { PlayButtonSound(); stageSelect = true; }
            by += bh + gap;
            if (Hud.Button(new Rect(bx, by + bh + gap, bw, bh), "Scoreboard", 20)) { PlayButtonSound(); scores.Open = true; }
            by += bh + gap;
            if (Hud.Button(new Rect(bx, by + bh + gap, bw, bh), "Settings", 20)) { PlayButtonSound(); showSettings = true; }
            by += bh + gap;
        }
        if (Hud.Button(new Rect(bx, by + bh + gap, bw, bh), start ? "Quit" : "Main menu", 20)) { PlayButtonSound(); Back(); }

        // The two hint lines go under the last button, never on top of it (the game over tip box
        // pushes the buttons down, which on a small window reaches the usual spot for these lines)
        float lastButton = by + 2f * bh + gap;
        float blinkY = Mathf.Max(H * 0.79f, lastButton + 8f * k);
        float keysY = Mathf.Max(H * 0.87f, blinkY + 30f * k);
        bool blink = Mathf.Repeat(Time.unscaledTime, 1.2f) < 0.8f;
        if (blink)
            Hud.Text(new Rect(0, blinkY, W, 24f * k), start ? "Press Enter to start" : "Press Enter to try again", 14, new Color(1f, 1f, 1f, 0.85f));
        if (start)
            Hud.Text(new Rect(0, keysY, W, 24f * k), "Enter start   S stage select   B scores   Tab controls   Esc quit", 13, new Color(1f, 1f, 1f, 0.7f));
        else
            Hud.Text(new Rect(0, keysY, W, 24f * k), "Enter try again   T next tip   Esc main menu", 13, new Color(1f, 1f, 1f, 0.7f));
    }

    void DrawStageSelect()
    {
        float W = Screen.width, H = Screen.height, k = Hud.Scale;
        Stage[] stages = Stages();
        Hud.Text(new Rect(0, H * 0.07f, W, H * 0.1f), "STAGE SELECT", 40, new Color(0.55f, 1f, 0.6f));

        // Stage list
        float rw = 460f * k, rh = 52f * k, gap = 12f * k;
        float rx = (W - rw) / 2f, ry = H * 0.2f;
        for (int i = 0; i < stages.Length; i++)
        {
            Rect r = new Rect(rx, ry + i * (rh + gap), rw, rh);
            bool ok = Playable(stages[i]);
            bool sel = i == selected;
            Color fill = !ok ? new Color(0.1f, 0.1f, 0.12f, 0.85f)
                       : sel ? new Color(0.25f, 0.55f, 0.3f, 0.95f)
                       : Hud.Hover(r) ? new Color(0.19f, 0.4f, 0.23f, 0.95f) : new Color(0.14f, 0.3f, 0.17f, 0.95f);
            Hud.Panel(r, fill);
            Color tc = ok ? Color.white : new Color(1f, 1f, 1f, 0.35f);
            Hud.Text(new Rect(r.x + 18f * k, r.y, r.width - (ok ? 36f : 90f) * k, r.height), (i + 1) + "  " + stages[i].name, 18, tc, TextAnchor.MiddleLeft);
            if (!ok) Hud.Text(new Rect(r.x, r.y, r.width - 18f * k, r.height), "soon", 13, tc, TextAnchor.MiddleRight);
            if (Hud.Clicked(r)) { PlayButtonSound(); selected = i; }
        }

        // Skills the alien has by the selected stage (one pick per earlier evolution)
        float y = ry + stages.Length * (rh + gap) + 10f * k;
        for (int t = 0; t < selected && t < UpgradePath.Tiers.Length; t++)
        {
            UpgradePath.Tier tier = UpgradePath.Tiers[t];
            Hud.Text(new Rect(0, y, W, 24f * k), tier.key + " skill", 15, new Color(1f, 0.9f, 0.5f));
            y += 30f * k;
            int n = tier.options.Length;
            // Each choice is wide enough for its name; a row of 4 is wider than the stage list
            float ow = Mathf.Max((rw - (n - 1) * 10f * k) / n, 160f * k), oh = 44f * k;
            float rowW = n * ow + (n - 1) * 10f * k, ox = (W - rowW) / 2f;
            for (int o = 0; o < n; o++)
            {
                Rect r = new Rect(ox + o * (ow + 10f * k), y, ow, oh);
                bool on = picks[t] == o;
                Hud.Panel(r, on ? new Color(0.62f, 0.3f, 0.6f, 0.95f) : Hud.Hover(r) ? new Color(0.3f, 0.22f, 0.32f, 0.95f) : new Color(0.18f, 0.14f, 0.2f, 0.95f));
                Hud.Text(r, tier.options[o].name, 13, on ? Color.white : new Color(1f, 1f, 1f, 0.7f));
                if (Hud.Clicked(r)) { PlayButtonSound(); picks[t] = o; }
            }
            y += oh + 14f * k;
        }

        // Play / Back
        float bw = 220f * k, bh = 52f * k;
        float by = Mathf.Max(y + 10f * k, H * 0.72f);
        bool canPlay = Playable(stages[selected]);
        if (Hud.Button(new Rect(W / 2f - bw - 10f * k, by, bw, bh), canPlay ? "Play" : "Not built yet", 18) && canPlay) { PlayButtonSound(); PlayStage(selected); }
        if (Hud.Button(new Rect(W / 2f + 10f * k, by, bw, bh), "Back", 18)) { PlayButtonSound(); stageSelect = false; }
        Hud.Text(new Rect(0, H - 40f * k, W, 24f * k), "W S or 1-" + Mathf.Min(9, stages.Length) + " choose   Enter play   Esc back", 13, new Color(1f, 1f, 1f, 0.7f));
    }

    void PlayButtonSound()
    {
        if (buttonSound != null) buttonSound.Play();
    }
}

// Score from the last game, shown on the game over screen.
public static class GameResult
{
    public static string Reason = "Too many people escaped!";
    public static string Scene = "Level1";   // the level that was lost
    public static int Level = 1;             // its number, for the scoreboard
    public static int Friends;
    public static int Escaped;
    public static int Needed = 10;
    public static bool KnockedOut;           // lost because the alien was knocked out (not escapes)
    public static int BestCombo;             // longest combo in the lost run
}
