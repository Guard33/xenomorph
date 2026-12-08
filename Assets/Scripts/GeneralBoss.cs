using UnityEngine;

// Level 3 mini boss: the General, who runs Fort Maple Command.
// He paces the parade ground in front of HQ and never runs away. He takes 12 beam hits
// (shown as a health bar at the top of the screen) and, unlike everyone else, he fights back:
// when he can see the alien (inside his vision cone) he raises the base alarm and fires
// tranquilliser darts at it (1 damage each).
//   Phase 1 (full health)  one dart every 2.2 s
//   Phase 2 (below 2/3)    sounds the base alarm, then 3-dart spreads every 1.8 s
//   Phase 3 (below 1/3)    sounds the alarm again, faster spreads every 1.3 s
// Disguise hides the alien from him; the Psi Shield soaks his darts (up to 3 hearts).
// Armour: no single hit does more than 2 damage to a boss (Civilian.BossMaxDamagePerHit).
[RequireComponent(typeof(Civilian))]
public class GeneralBoss : MonoBehaviour
{
    public string title = "The General";
    public int patrol = -1;             // index into the level's Patrols
    public bool hiTech;                 // Level 4: the Security Chief in an exosuit (stun bolts, faster)
    public float sightRadius = 7.5f;    // tiles
    public float walkSpeed = 1f;
    public float alarmRadius = 14f;

    public static GeneralBoss Instance { get; private set; }
    public int Phase { get; private set; } = 1;
    public int DartsFired { get; private set; }

    private Civilian civ;
    private AlienPlayer alien;
    private SpriteRenderer sr;
    private Vector2[] route;
    private int next = 1, dir = 1;
    private float fireTimer = 1.5f;
    private int maxHits;
    private bool announced;
    private VisionCone cone;
    private TextMesh mark;

    void Awake()
    {
        Instance = this;
        civ = GetComponent<Civilian>();
        civ.holdsPosition = true;
        civ.hidePips = true;
    }

    void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        alien = FindFirstObjectByType<AlienPlayer>();
        maxHits = Mathf.Max(1, civ.toughness);

        Vector2Int[][] patrols = LevelMap.Current.Patrols;
        if (patrol >= 0 && patrol < patrols.Length)
        {
            route = new Vector2[patrols[patrol].Length];
            for (int i = 0; i < route.Length; i++) route[i] = RoadNetwork.TileCenter(patrols[patrol][i]);
        }

        // The "!" is a child of a 2x sprite, so undo the scale
        float s = Mathf.Max(0.01f, transform.localScale.x);
        cone = VisionCone.Attach(transform, sightRadius, 50f, 0f);
        mark = TownLookout.MakeMark(transform);
        mark.transform.localScale = Vector3.one / s;
        mark.transform.localPosition = new Vector3(0f, 1.1f / s + 0.5f, 0f);
    }

    public float Health01 => (float)civ.HitsLeft / maxHits;

    // EMP Burst: visor and rifle jammed, can't see or shoot for a while
    private float jammed;
    public bool IsJammed => jammed > 0f;
    public void Jam(float seconds) { jammed = Mathf.Max(jammed, seconds); }


    void Update()
    {
        if (!civ.CanBeBefriended || (alien != null && alien.IsDead)) CancelCharge();
        if (!civ.CanBeBefriended)
        {
            if (cone != null) cone.Visible = false;
            if (mark != null) mark.text = "";
            if (!announced)
            {
                announced = true;
                if (LevelManager.Instance != null) LevelManager.Instance.Flash(title + " is your friend now!", 3f);
            }
            return;
        }

        if (jammed > 0f)
        {
            CancelCharge();   // EMP Burst fizzles the charge
            jammed -= Time.deltaTime;
            cone.Visible = false;
            mark.text = "?";
            mark.color = new Color(0.5f, 0.9f, 1f);
            return;
        }
        cone.Visible = true;

        // Phase changes: sound the base alarm
        int phase = Health01 > 0.67f ? 1 : Health01 > 0.34f ? 2 : 3;
        if (phase > Phase)
        {
            Phase = phase;
            fireTimer = 0.8f;
            Civilian.AlertAround(transform.position, alarmRadius);
            if (alien != null) BaseAlarm.Raise(alien.transform.position, title + ": \"Sound the alarm!\"");
            if (LevelManager.Instance != null)
                LevelManager.Instance.Flash(Phase == 2 ? title + ": \"Sound the alarm!\"" : title + ": \"All units, stop that alien!\"", 2.5f);
        }

        bool sees = alien != null && !alien.IsDead && !AlienPlayer.Disguised && cone.Sees(alien.transform.position);

        // Charged attack: once started it plays out even if the alien ducks out of sight
        // (that is the point: get behind cover or out of the red line before it fires)
        if (charging > 0f) { UpdateCharge(sees); return; }
        if (sees)
        {
            chargeCooldown -= Time.deltaTime;
            if (chargeCooldown <= 0f) { StartCharge(); return; }
        }

        if (sees)
        {
            Vector2 to = alien.transform.position - transform.position;
            cone.TurnTowards(VisionCone.AngleOf(to), 400f);
            if (!BaseAlarm.Active) BaseAlarm.Raise(alien.transform.position, title + " spotted the alien! BASE ALARM!");
            else BaseAlarm.Spotted(alien.transform.position);
            if (sr != null && Mathf.Abs(to.x) > 0.05f) sr.flipX = to.x < 0f;
            fireTimer -= Time.deltaTime;
            if (fireTimer <= 0f)
            {
                Fire(to.normalized);
                fireTimer = (Phase == 1 ? 2.2f : Phase == 2 ? 1.8f : 1.3f) * (hiTech ? 0.75f : 1f);
            }
        }
        else
        {
            fireTimer = Mathf.Max(fireTimer, 0.6f);   // a moment to aim after spotting the alien again
            Walk();
        }

        mark.text = sees ? "!" : "";
        mark.color = new Color(1f, 0.35f, 0.25f);
        cone.color = sees ? new Color(1f, 0.3f, 0.25f, 0.2f) : new Color(1f, 0.6f, 0.35f, 0.12f);
    }

    // ------------------------------------------------------------------ charged attack
    // Every few seconds while he can see the alien, the boss stops and charges up a big shot:
    // a red line shows where it will go, following the alien at first and then LOCKING for the last
    // moment (the line turns white and flashes). Then it fires a charged blast down that line that
    // does 3 damage. Rubble (Level 3), barricades and tipped tables (Level 4), buildings and walls stop
    // it, and so does the Psi Shield. An EMP jams the charge.
    public const int ChargeDamage = 3;
    public float ChargeTime => hiTech ? 1.25f : 1.5f;
    const float LockTime = 0.45f;          // the aim stops following the alien for this long before the shot
    public bool IsCharging => charging > 0f;
    public int ChargedShotsFired { get; private set; }

    private float chargeCooldown = 3.5f;   // the first charge comes soon after he first spots the alien
    private float charging;
    private Vector2 chargeAim = Vector2.right;
    private SpriteRenderer telegraph, chargeGlow;
    private AudioSource chargeSound;

    float ChargeCooldown => (Phase == 1 ? 8f : Phase == 2 ? 6.5f : 5f) * (hiTech ? 0.85f : 1f);

    void StartCharge()
    {
        charging = ChargeTime;
        chargeAim = ((Vector2)(alien.transform.position - transform.position)).normalized;
        if (telegraph == null)
        {
            telegraph = MakeFx("Charge Line", BeamEffect.Pixel, 29400);
            chargeGlow = MakeFx("Charge Glow", TownLookout.CircleSprite(), 29450);
            chargeSound = gameObject.AddComponent<AudioSource>();
            chargeSound.playOnAwake = false;
        }
        telegraph.enabled = chargeGlow.enabled = true;
        chargeSound.clip = Synth.ChargeUp(ChargeTime);
        chargeSound.volume = 0.5f;
        chargeSound.Play();
        if (LevelManager.Instance != null) LevelManager.Instance.Flash(title + " is charging up! Get behind cover!", 1.2f);
    }

    SpriteRenderer MakeFx(string name, Sprite s, int order)
    {
        GameObject g = new GameObject(name);   // not a child: the boss sprite is drawn at 2x and flips
        SpriteRenderer r = g.AddComponent<SpriteRenderer>(); Glow.Unlit(r);
        r.sprite = s;
        r.sortingOrder = order;
        return r;
    }

    void UpdateCharge(bool sees)
    {
        charging -= Time.deltaTime;
        bool locked = charging <= LockTime;
        if (!locked && sees)
            chargeAim = ((Vector2)(alien.transform.position - transform.position)).normalized;
        cone.TurnTowards(VisionCone.AngleOf(chargeAim), 600f);
        if (sr != null && Mathf.Abs(chargeAim.x) > 0.05f) sr.flipX = chargeAim.x < 0f;

        // The red line runs to the first thing that would stop the shot, so cover shows as safe
        Vector2 from = (Vector2)transform.position + chargeAim * 0.6f;
        float len = ChargedShot.Reach(from, chargeAim, 16f);
        float t = 1f - charging / ChargeTime;
        float flash = locked ? (Mathf.Repeat(Time.time * 14f, 1f) < 0.5f ? 1f : 0.45f) : 0.55f + 0.25f * Mathf.Sin(Time.time * 18f);
        telegraph.transform.position = from + chargeAim * len / 2f;
        telegraph.transform.rotation = Quaternion.Euler(0f, 0f, VisionCone.AngleOf(chargeAim));
        telegraph.transform.localScale = new Vector3(len, Mathf.Lerp(0.08f, 0.32f, t), 1f);
        telegraph.color = locked ? new Color(1f, 0.95f, 0.9f, 0.85f * flash) : new Color(1f, 0.2f, 0.15f, 0.6f * flash);
        chargeGlow.transform.position = (Vector2)transform.position + chargeAim * 0.5f + Vector2.up * 0.4f;
        chargeGlow.transform.localScale = Vector3.one * Mathf.Lerp(0.3f, 1.2f, t);
        chargeGlow.color = hiTech ? new Color(0.45f, 0.95f, 1f, 0.75f) : new Color(1f, 0.45f, 0.25f, 0.75f);
        mark.text = locked ? "!!" : "!";
        mark.color = locked ? Color.white : new Color(1f, 0.35f, 0.25f);

        if (charging <= 0f)
        {
            telegraph.enabled = chargeGlow.enabled = false;
            ChargedShot.Spawn(from, chargeAim, hiTech, title + (hiTech ? "'s charged cannon knocked the alien out!" : "'s charged shot knocked the alien out!"));
            ChargedShotsFired++;
            chargeCooldown = ChargeCooldown;
            fireTimer = Mathf.Max(fireTimer, 0.8f);   // a breather before the darts start again
        }
    }

    void CancelCharge()
    {
        if (charging <= 0f) return;
        charging = 0f;
        chargeCooldown = ChargeCooldown * 0.5f;
        if (telegraph != null) telegraph.enabled = chargeGlow.enabled = false;
        if (chargeSound != null) chargeSound.Stop();
    }

    void OnDestroy()
    {
        if (telegraph != null) Destroy(telegraph.gameObject);
        if (chargeGlow != null) Destroy(chargeGlow.gameObject);
    }

    // Hit by the alien's beam: the boss turns to face it and the whole base is on alert
    public void Alerted(Vector2 alienPos)
    {
        if (!civ.CanBeBefriended || jammed > 0f || cone == null) return;
        if (charging <= 0f) cone.facing = VisionCone.AngleOf(alienPos - (Vector2)transform.position);   // never turns a locked shot
        if (!BaseAlarm.Active) BaseAlarm.Raise(alienPos, title + " was hit! " + BaseAlarm.Name + "!");
        else BaseAlarm.Spotted(alienPos);
    }

    void Fire(Vector2 aim)
    {
        float speed = 4.5f + Phase * 0.7f + (hiTech ? 1.5f : 0f);
        float[] angles = Phase == 1 ? new[] { 0f } : new[] { -16f, 0f, 16f };
        foreach (float a in angles)
        {
            Vector2 d = Quaternion.Euler(0f, 0f, a) * aim;
            if (hiTech) Dart.Stun(transform.position, d, speed, title + "'s stun cannon knocked the alien out!");
            else Dart.Spawn(transform.position, d, speed, title + "'s darts knocked the alien out!");
        }
        DartsFired += angles.Length;
    }

    void Walk()
    {
        if (route == null || route.Length < 2) return;
        Vector2 target = route[next];
        if (sr != null && Mathf.Abs(target.x - transform.position.x) > 0.01f)
            sr.flipX = target.x < transform.position.x;
        cone.TurnTowards(VisionCone.AngleOf(target - (Vector2)transform.position), 200f);
        transform.position = Vector2.MoveTowards(transform.position, target, walkSpeed * Time.deltaTime);
        if (Vector2.Distance(transform.position, target) < 0.05f)
        {
            if (next + dir < 0 || next + dir >= route.Length) dir = -dir;
            next += dir;
        }
    }

    // Health bar at the top of the screen, under the tip bubble
    void OnGUI()
    {
        if (!civ.CanBeBefriended || LevelManager.Instance == null || LevelManager.Instance.IsComplete) return;
        Hud.Use(GameSettings.UiPart.Tips);
        float k = Hud.Scale, u = Hud.Unit;
        float w = 360f * k, h = 6 * u;
        float x = (Screen.width - w) / 2f, y = 100f * k;   // below the tip bubble
        Hud.Text(new Rect(x, y - 22f * k, w, 20f * k), title + (Phase > 1 ? "  (phase " + Phase + ")" : ""), 13, new Color(1f, 0.75f, 0.6f));
        Hud.Panel(new Rect(x, y, w, h), new Color(0.12f, 0.06f, 0.06f, 0.9f));
        float fill = (w - 2 * u) * Health01;
        Hud.Fill(new Rect(x + u, y + u, Mathf.Round(fill / u) * u, h - 2 * u), new Color(0.9f, 0.25f, 0.2f));
    }
}

// A tranquilliser dart (the General, soldiers and sentries). Flies straight, stops at buildings
// and walls, and does 1 damage and slows the alien for a second if it hits (unless the Psi Shield blocks it).
public class Dart : MonoBehaviour
{
    public Vector2 velocity;
    public string reason = "A tranquilliser dart knocked the alien out!";
    public float slow = 1f;             // seconds the alien is slowed after a hit
    private float life = 3f;
    private AlienPlayer alien;

    public static int Hits { get; private set; }
    public static int Blocked { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetCounts() { Hits = 0; Blocked = 0; }

    // Level 4 lab security: a stun bolt. Faster, glows cyan and slows the alien for longer.
    public static Dart Stun(Vector2 from, Vector2 dir, float speed, string reason)
    {
        Dart d = Spawn(from, dir, speed, reason);
        d.slow = 1.6f;
        d.transform.localScale = new Vector3(0.55f, 0.16f, 1f);
        d.GetComponent<SpriteRenderer>().color = new Color(0.45f, 0.95f, 1f);
        return d;
    }

    // Every dart and stun bolt flies this much faster than the speed its shooter asks for
    public const float SpeedBoost = 1.25f;

    public static Dart Spawn(Vector2 from, Vector2 dir, float speed, string reason = null)
    {
        speed *= SpeedBoost;
        GameObject go = new GameObject("Dart");
        go.transform.position = from + dir * 0.6f;
        go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        go.transform.localScale = new Vector3(0.4f, 0.12f, 1f);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>(); Glow.Unlit(sr);
        sr.sprite = BeamEffect.Pixel;
        sr.color = new Color(1f, 0.85f, 0.3f);
        sr.sortingOrder = 29500;
        Dart d = go.AddComponent<Dart>();
        d.velocity = dir.normalized * speed;
        if (reason != null) d.reason = reason;
        return d;
    }

    void Start() { alien = FindFirstObjectByType<AlienPlayer>(); }

    void Update()
    {
        life -= Time.deltaTime;
        transform.position += (Vector3)(velocity * Time.deltaTime);
        if (life <= 0f || Stops(transform.position)) { Destroy(gameObject); return; }   // off the map, or hit a building or wall

        if (alien != null && Vector2.Distance(alien.transform.position, transform.position) < 0.45f)
        {
            if (alien.TakeDamage(1, reason)) { Hits++; alien.Tranquilize(slow); }
            else Blocked++;
            Destroy(gameObject);
        }
    }

    // Water and low things (fields) don't stop darts; buildings, vehicles, trees and fences do
    public static bool IsGround(Vector2Int t)
    {
        char g = LevelMap.Current.Ground[t.y][t.x];
        return g == '~' || g == '=';
    }

    // Does something at this point stop a shot? (off the map, or a building, wall, rubble, barricade...)
    public static bool Stops(Vector2 p)
    {
        Vector2Int t = RoadNetwork.TileAt(p);
        bool inMap = t.x >= 0 && t.y >= 0 && t.x < LevelMap.Current.Width && t.y < LevelMap.Current.Height;
        return !inMap || (!RoadNetwork.Walkable(t) && !IsGround(t));
    }
}

// The bosses' charged blast: a big glowing orb that flies straight down the telegraphed line,
// does 3 damage (GeneralBoss.ChargeDamage) and stuns the alien for a moment. Stopped by the same
// things as darts (buildings, walls, rubble, barricades) and by the Psi Shield.
public class ChargedShot : MonoBehaviour
{
    public Vector2 velocity;
    public string reason;
    private float life = 2.5f, trail;
    private AlienPlayer alien;
    private Color color;

    public static int Hits { get; private set; }
    public static int Blocked { get; private set; }     // hit cover, or the Psi Shield
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetCounts() { Hits = 0; Blocked = 0; }

    // How far a shot from 'from' along 'dir' gets before something stops it (up to 'max' tiles)
    public static float Reach(Vector2 from, Vector2 dir, float max)
    {
        for (float t = 0.2f; t <= max; t += 0.2f)
            if (Dart.Stops(from + dir * t)) return t;
        return max;
    }

    public static ChargedShot Spawn(Vector2 from, Vector2 dir, bool hiTech, string reason)
    {
        GameObject go = new GameObject("Charged Shot");
        go.transform.position = from;
        go.transform.localScale = Vector3.one * 0.75f;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>(); Glow.Unlit(sr);
        sr.sprite = TownLookout.CircleSprite();
        sr.sortingOrder = 29600;
        ChargedShot s = go.AddComponent<ChargedShot>();
        s.color = hiTech ? new Color(0.5f, 0.95f, 1f) : new Color(1f, 0.55f, 0.25f);
        sr.color = s.color;
        s.velocity = dir.normalized * (hiTech ? 13f : 11f);
        s.reason = reason;
        Vector3 ear = Camera.main != null ? Camera.main.transform.position : (Vector3)from;
        AudioSource.PlayClipAtPoint(Synth.Blast(), ear, 0.6f);
        return s;
    }

    void Start() { alien = FindFirstObjectByType<AlienPlayer>(); }

    void Update()
    {
        life -= Time.deltaTime;
        transform.position += (Vector3)(velocity * Time.deltaTime);
        // a white-hot core pulse and a short fading trail
        GetComponent<SpriteRenderer>().color = Color.Lerp(color, Color.white, 0.5f + 0.5f * Mathf.Sin(Time.time * 40f));
        trail -= Time.deltaTime;
        if (trail <= 0f) { trail = 0.025f; Puff(0.45f, 0.5f); }

        if (life <= 0f || Dart.Stops(transform.position))
        {
            Blocked++;
            Puff(1.4f, 0.8f);      // bursts against the cover
            Destroy(gameObject);
            return;
        }
        if (alien != null && !alien.IsDead && Vector2.Distance(alien.BodyCenter, transform.position) < 0.55f + 0.2f * alien.BodySize)
        {
            if (alien.TakeDamage(GeneralBoss.ChargeDamage, reason)) { Hits++; alien.Tranquilize(1.2f); }
            else Blocked++;
            Puff(1.6f, 0.9f);
            Destroy(gameObject);
        }
    }

    // A glowing ring that grows and fades (trail and impact)
    void Puff(float size, float alpha)
    {
        GameObject g = new GameObject("Shot Puff");
        g.transform.position = transform.position;
        SpriteRenderer r = g.AddComponent<SpriteRenderer>(); Glow.Unlit(r);
        r.sprite = TownLookout.CircleSprite();
        r.sortingOrder = 29550;
        g.AddComponent<FadeRing>().Init(r, color, size, alpha);
    }
}

// Grows and fades a ring, then removes it (used by the charged shot)
public class FadeRing : MonoBehaviour
{
    private SpriteRenderer r;
    private Color c;
    private float size, alpha, t;
    public void Init(SpriteRenderer sr, Color color, float s, float a) { r = sr; c = color; size = s; alpha = a; }
    void Update()
    {
        t += Time.deltaTime * 3f;
        if (t >= 1f) { Destroy(gameObject); return; }
        transform.localScale = Vector3.one * Mathf.Lerp(size * 0.4f, size, t);
        c.a = alpha * (1f - t);
        r.color = c;
    }
}
