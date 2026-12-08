using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// The alien the player controls.
// W A S D move up, left, down, right. Q dashes 4 tiles ahead. H J K L are the four skill slots.
// Level 1 only has H (Small Beam). After Level 1 the player picks a J skill on the
// Evolve screen (Wide Wave, Calm Hum or Friend Trap), after Level 2 a K skill
// (Long Beam, Disguise or Psi Shield), after Level 3 an L skill (Tractor Beam or Friend Army).
// Every evolution also makes the alien stronger: +1 max HP, a longer beam and a bit more speed.
// Stage sprites: put the frames for stage N in Assets/Resources/Alien/stageN/ and that level
// uses them automatically (stage2 for Level 2, stage3 for Level 3). A level with no model of its own
// borrows the one before it, drawn a little bigger (Level 4 uses stage3).
[RequireComponent(typeof(Rigidbody2D))]
public class AlienPlayer : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 4f;        // tiles per second
    public float acceleration = 30f;    // how fast it reaches full speed
    public float deceleration = 40f;    // how fast it stops when you let go

    [Header("Health")]
    public int maxHp = 5;

    [Header("Skills (H J K L)")]
    public AlienSkill[] skills =
    {
        new AlienSkill { key = "H", name = "Small Beam", unlocked = true, cooldown = 0.6f },
        new AlienSkill { key = "J", name = "Locked" },
        new AlienSkill { key = "K", name = "Locked" },
        new AlienSkill { key = "L", name = "Locked" },
    };

    // Q: Dash, from Level 1 on. Kept out of the H J K L array so the saved scenes don't need changing.
    [System.NonSerialized] public AlienSkill dash = new AlienSkill { key = "Q", id = "dash", name = "Dash", unlocked = true, cooldown = 2.5f };
    public const float DashDistance = 4f;    // tiles
    public const float DashTime = 0.16f;     // seconds the dash takes
    public bool IsDashing { get; private set; }

    [Header("Small Beam")]
    public float beamRange = 3.5f;      // tiles
    public float beamWidth = 0.9f;      // tiles

    [Header("Sounds (Talia)")]
    public AudioSource beamAudio;       // every beam
    public AudioSource walkingAudio;    // loops while moving

    [Header("Disguise")]
    public Sprite disguiseSprite;       // what the alien looks like while disguised (a soldier)

    public int Hp { get; private set; }
    public int Stage { get; private set; } = 1;

    // Disguise: nobody notices the alien. Psi Shield: no damage.
    public static bool Disguised { get; private set; }
    public bool Shielded => shieldTimer > 0f;

    // While the Psi Shield (psionic field) is up, every other skill does +1 damage
    static AlienPlayer current;
    public static int PowerBonus => current != null && current.Shielded ? 1 : 0;
    public const float ShieldSeconds = 10f;
    public bool IsDead => Hp <= 0;
    public Vector2 Facing { get; private set; } = Vector2.down;
    public float DistanceMoved { get; private set; }

    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private Vector2 input;
    private float hurtFlash;
    private float slowTimer;            // tranquilliser darts slow the alien for a moment
    private float disguiseTimer, shieldTimer;
    private SpriteFlipbook flipbook;
    private Sprite normalSprite;
    private SpriteRenderer shieldBubble;

    void Awake()
    {
        current = this;
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        flipbook = GetComponent<SpriteFlipbook>();
        Disguised = false;
        Hp = maxHp;
    }

    void Start()
    {
        if (GetComponent<AlwaysVisible>() == null) gameObject.AddComponent<AlwaysVisible>();   // never fully hidden behind a structure
        // J is the skill picked on the Evolve screen after Level 1.
        // Testing Level 2 straight from the editor (nothing picked) uses the level's default.
        int level = LevelInfo.Instance != null ? LevelInfo.Instance.level : 1;
        string j = UpgradePath.PickedId(0);
        if (j == null && level >= 2) j = LevelInfo.Instance.defaultJSkill;
        if (j != null) SetSkill(1, j);
        string k = UpgradePath.PickedId(1);
        if (k == null && level >= 3) k = LevelInfo.Instance.defaultKSkill;
        if (k != null) SetSkill(2, k);
        string l = UpgradePath.PickedId(2);
        if (l == null && level >= 4) l = LevelInfo.Instance.defaultLSkill;
        if (l != null) SetSkill(3, l);

        // Each level is one evolution stage further: the alien grows stronger
        Stage = Mathf.Max(1, level);
        int ups = Stage - 1;
        maxHp += ups;
        Hp = maxHp;
        beamRange += 0.5f * ups;
        moveSpeed *= 1f + 0.06f * ups;
        UseStageSprites();
    }

    // Frames for this stage from Resources/Alien/stageN (falls back to the slime, drawn bigger)
    void UseStageSprites()
    {
        Sprite[] frames = null;
        int found = Stage;
        for (; found >= 2 && (frames == null || frames.Length == 0); found--)
            frames = Resources.LoadAll<Sprite>("Alien/stage" + found);
        found++;
        if (frames != null && frames.Length > 0)
        {
            // Frames named walk_* play while moving; everything else is the idle loop
            System.Array.Sort(frames, (a, b) => string.CompareOrdinal(a.name, b.name));
            Sprite[] walk = System.Array.FindAll(frames, f => f.name.StartsWith("walk"));
            Sprite[] idle = System.Array.FindAll(frames, f => !f.name.StartsWith("walk"));
            if (idle.Length == 0) idle = walk;
            if (flipbook != null)
            {
                flipbook.frames = idle;
                flipbook.walkFrames = walk;
                flipbook.frameTime = 0.2f;
            }
            if (sr != null) sr.sprite = idle[0];
            // A later stage borrowing an earlier stage's model is drawn a little bigger
            if (found < Stage) transform.localScale = Vector3.one * (1f + 0.12f * (Stage - found));
        }
        else if (Stage > 1)
            transform.localScale = Vector3.one * (1f + 0.12f * (Stage - 1));
        normalSprite = sr != null ? sr.sprite : null;
        MeasureBody();
    }

    // The alien's own idle frames (not the disguise) for the end-of-level party
    public Sprite[] PartyFrames =>
        flipbook != null && flipbook.frames != null && flipbook.frames.Length > 0 ? flipbook.frames
        : new[] { normalSprite != null ? normalSprite : (sr != null ? sr.sprite : null) };

    // How big the alien is drawn, in tiles (the Level 1 slime is 1), and where the middle of the
    // drawing is. Beams, the shield, the aim arrow and the other effects are sized from this,
    // so they grow with each evolution's bigger model.
    public float BodySize { get; private set; } = 1f;
    public Vector2 BodyCenter => (Vector2)transform.position + bodyOffset * transform.localScale.y;
    // Beams widen half as fast as the body so a big model doesn't bury itself in its own beam
    float BeamScale => 1f + 0.5f * (BodySize - 1f);
    private Vector2 bodyOffset;          // middle of the drawing from the feet pivot, before scaling

    void MeasureBody()
    {
        if (sr == null || sr.sprite == null) return;
        Bounds b = sr.sprite.bounds;
        bodyOffset = b.center;
        BodySize = Mathf.Max(1f, Mathf.Max(b.size.x, b.size.y) * transform.localScale.y);
    }

    // Put a skill on a key (by its UpgradePath id)
    public void SetSkill(int slot, string id)
    {
        AlienSkill s = skills[slot];
        UpgradePath.Option o = UpgradePath.Find(id);
        s.id = id;
        s.name = o != null ? o.name : id;
        s.unlocked = true;
        s.cooldown = id == "wide_wave" ? 1.2f : id == "calm_hum" ? 8f : id == "friend_trap" ? 6f
                   : id == "long_beam" ? 1.5f : id == "disguise" ? 12f : id == "psi_shield" ? 20f
                   : id == "tractor_beam" ? 9f : id == "friend_army" ? 18f
                   : id == "lure_beacon" ? 10f : id == "blink" ? 6f : id == "emp_burst" ? 16f : 1f;
        s.timer = 0f;
    }

    void Update()
    {
        if (IsDead || PauseMenu.IsOpen)
        {
            input = Vector2.zero;
            if (flipbook != null) flipbook.moving = false;
            return;
        }

        input = ReadMove();
        if (input.sqrMagnitude > 1f)
            input.Normalize();
        if (input.sqrMagnitude > 0.01f)
            Facing = input.normalized;

        if (sr != null && Mathf.Abs(input.x) > 0.01f)
            sr.flipX = input.x < 0f;
        if (flipbook != null) flipbook.moving = input.sqrMagnitude > 0.01f;

        for (int i = 0; i < skills.Length; i++)
        {
            skills[i].Tick(Time.deltaTime);
            if (SkillPressed(i))
                UseSkill(i);
        }
        dash.Tick(Time.deltaTime);
        if (DashPressed() && dash.Ready && !IsDashing) Dash();

        if (slowTimer > 0f) slowTimer -= Time.deltaTime;
        if (hurtFlash > 0f)
        {
            hurtFlash -= Time.deltaTime;
            if (sr != null) sr.color = hurtFlash > 0f ? new Color(1f, 0.4f, 0.4f) : Color.white;
        }

        if (disguiseTimer > 0f)
        {
            disguiseTimer -= Time.deltaTime;
            if (disguiseTimer <= 0f) EndDisguise();
        }
        if (shieldTimer > 0f)
        {
            shieldTimer -= Time.deltaTime;
            if (shieldBubble != null)
            {
                // blinks during the last second so the player knows it is about to drop
                // fainter as it takes hits; blinks during the last second
                float a = shieldTimer < 1f && Mathf.Repeat(shieldTimer * 8f, 1f) < 0.5f ? 0.15f : 0.2f + 0.08f * ShieldHp;
                if (shieldFlash > 0f) { shieldFlash -= Time.deltaTime; a = 0.8f; }
                shieldBubble.color = new Color(0.75f, 0.5f, 1f, shieldTimer > 0f ? a : 0f);
            }
        }
    }

    void FixedUpdate()
    {
        if (IsDashing) return;   // the dash moves the alien itself
        Vector2 target = input * moveSpeed * (slowTimer > 0f ? 0.55f : 1f);
        float rate = input.sqrMagnitude > 0.01f ? acceleration : deceleration;
        rb.linearVelocity = Vector2.MoveTowards(rb.linearVelocity, target, rate * Time.fixedDeltaTime);
        DistanceMoved += rb.linearVelocity.magnitude * Time.fixedDeltaTime;
        if (walkingAudio != null)
        {
            bool moving = rb.linearVelocity.magnitude > 0.1f && !IsDead;
            if (moving && !walkingAudio.isPlaying) walkingAudio.Play();
            else if (!moving && walkingAudio.isPlaying) walkingAudio.Stop();
        }
    }

    // ------------------------------------------------------------------ skills
    public void UseSkill(int slot)
    {
        AlienSkill s = skills[slot];
        if (!s.unlocked)
        {
            if (LevelManager.Instance != null) LevelManager.Instance.Flash(s.key + " unlocks when you evolve.");
            return;
        }
        if (!s.Ready) return;
        s.Use();

        // Using any other skill gives the disguise away
        if (Disguised && s.id != "disguise") EndDisguise();

        if (slot == 0) FireSmallBeam();
        else if (s.id == "wide_wave") FireWideWave();
        else if (s.id == "calm_hum") CalmHum();
        else if (s.id == "friend_trap") FriendTrap.Place(transform.position, BodySize);
        else if (s.id == "long_beam") FireLongBeam();
        else if (s.id == "disguise") StartDisguise();
        else if (s.id == "psi_shield") RaiseShield();
        else if (s.id == "tractor_beam") TractorBeam();
        else if (s.id == "friend_army") FriendArmy.Call(transform.position, normalSprite);
        else if (s.id == "lure_beacon") LureBeacon.Place(transform.position, Facing);
        else if (s.id == "blink") Blink();
        else if (s.id == "emp_burst") EmpBurst();
    }

    // K option: Blink (sneak path) - teleport up to 4 tiles the way the alien is facing.
    // Stops before walls, buildings and water. Darts already in the air miss, and guards who
    // were watching lose sight of it.
    public const float BlinkDistance = 4f;
    public float Blink()
    {
        Vector2 from = transform.position;
        Vector2 dir = Facing.normalized;
        CircleCollider2D body = GetComponent<CircleCollider2D>();
        float r = body != null ? body.radius * transform.localScale.x : 0.3f;
        Vector2 off = body != null ? body.offset * transform.localScale.x : Vector2.zero;
        Vector2 best = from;
        for (float t = 0.25f; t <= BlinkDistance + 0.001f; t += 0.25f)
        {
            Vector2 p = from + dir * t;
            if (!RoadNetwork.Walkable(p + off)) break;   // the grid: walls, buildings, water
            bool solid = false;
            foreach (Collider2D c in Physics2D.OverlapCircleAll(p + off, r * 0.9f))
                if (c != null && !c.isTrigger && c.attachedRigidbody != rb) { solid = true; break; }
            if (!solid) best = p;
        }
        float moved = Vector2.Distance(from, best);
        if (moved < 0.5f)
        {
            if (LevelManager.Instance != null) LevelManager.Instance.Flash("No room to blink", 0.8f);
            skills[SlotOf("blink")].timer = 0.3f;   // nearly free if it didn't go anywhere
            return 0f;
        }
        Puff(new Color(0.55f, 0.85f, 1f, 0.55f));
        BeamEffect.Spawn(BodyCenter, dir, moved, 0.25f * BodySize, new Color(0.6f, 0.9f, 1f, 0.5f));
        rb.position = best;
        transform.position = best;
        rb.linearVelocity = dir * moveSpeed;
        Puff(new Color(0.55f, 0.85f, 1f, 0.55f));
        return moved;
    }

    // Q: Dash - a quick rush 4 tiles the way the alien is facing. Unlike Blink it really travels
    // the distance, so it stops at the first wall, building, water or person in the way.
    // Returns how far it will go (0 if there was no room).
    public float Dash()
    {
        Vector2 from = rb.position;
        Vector2 dir = Facing.normalized;
        CircleCollider2D body = GetComponent<CircleCollider2D>();
        float r = body != null ? body.radius * transform.localScale.x : 0.3f;
        Vector2 off = body != null ? body.offset * transform.localScale.x : Vector2.zero;
        Vector2 end = from;
        for (float t = 0.125f; t <= DashDistance + 0.001f; t += 0.125f)
        {
            Vector2 p = from + dir * t;
            if (!RoadNetwork.Walkable(p + off)) break;
            bool solid = false;
            foreach (Collider2D c in Physics2D.OverlapCircleAll(p + off, r * 0.9f))
                if (c != null && !c.isTrigger && c.attachedRigidbody != rb) { solid = true; break; }
            if (solid) break;
            end = p;
        }
        float dist = Vector2.Distance(from, end);
        if (dist < 0.3f) { dash.timer = 0.2f; return 0f; }   // up against something: nearly free
        dash.Use();
        Vector3 ear = Camera.main != null ? Camera.main.transform.position : transform.position;
        AudioSource.PlayClipAtPoint(Synth.Whoosh(), ear, 0.45f);
        StartCoroutine(DashMove(from, end, dir));
        return dist;
    }

    System.Collections.IEnumerator DashMove(Vector2 from, Vector2 end, Vector2 dir)
    {
        IsDashing = true;
        rb.linearVelocity = Vector2.zero;
        Puff(new Color(0.7f, 1f, 0.75f, 0.45f));
        float time = DashTime * Vector2.Distance(from, end) / DashDistance, t = 0f, ghost = 0f;
        while (t < time && !IsDead)
        {
            t += Time.fixedDeltaTime;
            float f = Mathf.Clamp01(t / time);
            f = 1f - (1f - f) * (1f - f);   // fast start, eases into the stop
            rb.MovePosition(Vector2.Lerp(from, end, f));
            DistanceMoved += Vector2.Distance(from, end) * Time.fixedDeltaTime / time;
            ghost -= Time.fixedDeltaTime;
            if (ghost <= 0f) { ghost = 0.03f; AfterImage(); }
            yield return new WaitForFixedUpdate();
        }
        rb.linearVelocity = dir * moveSpeed * 0.5f;   // carries a little speed out of the dash
        IsDashing = false;
    }

    // A fading green copy of the alien left behind during a dash
    void AfterImage()
    {
        if (sr == null || sr.sprite == null) return;
        GameObject g = new GameObject("Dash Ghost");
        g.transform.position = transform.position;
        g.transform.localScale = transform.localScale;
        SpriteRenderer gs = g.AddComponent<SpriteRenderer>(); Glow.Unlit(gs);
        gs.sprite = sr.sprite;
        gs.flipX = sr.flipX;
        gs.sortingOrder = sr.sortingOrder - 1;
        StartCoroutine(FadeGhost(gs));
    }

    System.Collections.IEnumerator FadeGhost(SpriteRenderer gs)
    {
        for (float a = 0.55f; a > 0f; a -= Time.deltaTime * 2.5f)
        {
            if (gs == null) yield break;
            gs.color = new Color(0.55f, 1f, 0.65f, a);
            yield return null;
        }
        if (gs != null) Destroy(gs.gameObject);
    }

    int SlotOf(string id)
    {
        for (int i = 0; i < skills.Length; i++) if (skills[i].id == id) return i;
        return 0;
    }

    // L option: EMP Burst (sneak path) - an electromagnetic pulse 8 tiles across: every security
    // camera in range is fried, and guards' visors and rifles are jammed for 5 seconds (they can't
    // see the alien or shoot). The boss's exosuit shrugs it off after 2.5 seconds. Goes through walls.
    public const float EmpRadius = 8f;
    public int EmpBurst()
    {
        Vector2 c = BodyCenter;
        int n = 0;
        foreach (SecurityCamera cam in SecurityCamera.All.ToArray())
            if (!cam.IsFried && Vector2.Distance(cam.Lens, c) <= EmpRadius) { cam.Fry(); n++; }
        foreach (PolicePatrol p in FindObjectsByType<PolicePatrol>(FindObjectsSortMode.None))
            if (p.GetComponent<Civilian>().CanBeBefriended && Vector2.Distance(p.transform.position, c) <= EmpRadius) { p.Jam(5f); n++; }
        foreach (TownLookout t in FindObjectsByType<TownLookout>(FindObjectsSortMode.None))
            if (t.GetComponent<Civilian>().CanBeBefriended && Vector2.Distance(t.transform.position, c) <= EmpRadius) { t.Jam(5f); n++; }
        foreach (GeneralBoss b in FindObjectsByType<GeneralBoss>(FindObjectsSortMode.None))
            if (b.GetComponent<Civilian>().CanBeBefriended && Vector2.Distance(b.transform.position, c) <= EmpRadius) { b.Jam(2.5f); n++; }

        // A crackling cyan ring that grows out to the edge of the pulse
        GameObject ring = new GameObject("EMP Burst");
        ring.transform.position = c;
        SpriteRenderer p2 = ring.AddComponent<SpriteRenderer>(); Glow.Unlit(p2);
        p2.sprite = TownLookout.CircleSprite();
        p2.sortingOrder = 29000;
        StartCoroutine(Grow(ring.transform, p2));
        if (LevelManager.Instance != null) LevelManager.Instance.Flash(n > 0 ? "EMP! " + n + " jammed" : "EMP! Nothing in range", 1.2f);
        return n;
    }

    System.Collections.IEnumerator Grow(Transform ring, SpriteRenderer p)
    {
        float time = 0f;
        while (time < 0.4f)
        {
            time += Time.deltaTime;
            float k = time / 0.4f;
            ring.localScale = Vector3.one * Mathf.Lerp(0.6f, EmpRadius * 2f, k);
            p.color = new Color(0.5f, 0.95f, 1f, 0.45f * (1f - k) * (Mathf.Repeat(time * 30f, 1f) < 0.5f ? 1f : 0.6f));
            yield return null;
        }
        Destroy(ring.gameObject);
    }

    // L option: Tractor Beam (brain path) - everyone within 5 tiles is pulled in close to the alien,
    // takes 1 hit and is too dizzy to run for 2 seconds. The mini boss is too heavy to pull.
    public const float TractorRadius = 5f;
    public int TractorBeam()
    {
        if (beamAudio != null) beamAudio.Play();
        Vector2 centre = BodyCenter;
        int pulled = 0;
        foreach (Civilian c in Civilian.All.ToArray())
        {
            if (!c.CanBeBefriended || Vector2.Distance(c.transform.position, centre) > TractorRadius) continue;
            if (!RoadNetwork.LineOfSight(centre, c.transform.position)) continue;   // not through walls
            pulled++;
            if (c.GetComponent<GeneralBoss>() == null) StartCoroutine(Pull(c));
            else c.Hit(1 + PowerBonus);
        }
        // A big ring that shrinks onto the alien
        GameObject ring = new GameObject("Tractor Beam");
        ring.transform.position = centre;
        SpriteRenderer p = ring.AddComponent<SpriteRenderer>(); Glow.Unlit(p);
        p.sprite = TownLookout.CircleSprite();
        p.sortingOrder = -1440;
        StartCoroutine(Shrink(ring.transform, p));
        if (LevelManager.Instance != null && pulled > 0) LevelManager.Instance.Flash("Tractor Beam! " + pulled + " pulled in", 1.2f);
        return pulled;
    }

    System.Collections.IEnumerator Pull(Civilian c)
    {
        c.CalmDown(2f);   // too dizzy to run
        Vector2 start = c.transform.position;
        Vector2 dir = (Vector2)transform.position - start;
        float stop = Mathf.Max(0f, dir.magnitude - (0.9f + 0.3f * BodySize));
        Vector2 end = start + dir.normalized * stop;
        // don't drag anyone into a wall or desk: stop at the last open tile on the way
        Vector2 last = start;
        for (float t = 0f; t <= stop; t += 0.25f)
        {
            Vector2 p = start + dir.normalized * t;
            if (!RoadNetwork.Walkable(p)) break;
            last = p;
        }
        if (RoadNetwork.Walkable(end)) last = end;
        float time = 0f;
        while (time < 0.35f && c != null && c.CanBeBefriended)
        {
            time += Time.deltaTime;
            c.transform.position = Vector2.Lerp(start, last, Mathf.SmoothStep(0f, 1f, time / 0.35f));
            yield return null;
        }
        if (c != null && c.CanBeBefriended)
        {
            c.Settle(last);
            c.Hit(1 + PowerBonus);
        }
    }

    System.Collections.IEnumerator Shrink(Transform ring, SpriteRenderer p)
    {
        float time = 0f;
        while (time < 0.45f)
        {
            time += Time.deltaTime;
            float k = time / 0.45f;
            ring.localScale = Vector3.one * Mathf.Lerp(TractorRadius * 2f, 0.6f, k);
            p.color = new Color(0.55f, 0.95f, 1f, 0.4f * (1f - k * 0.7f));
            yield return null;
        }
        Destroy(ring.gameObject);
    }

    // Indoors, beams stop at walls and tall equipment
    float Reach(Vector2 origin, Vector2 dir, float range)
    {
        if (!LevelMap.Current.Indoors) return range;
        for (float t = 0.5f; t <= range; t += 0.2f)
            if (RoadNetwork.BlocksSight(origin + dir * t)) return Mathf.Max(0.4f, t - 0.1f);
        return range;
    }

    // K option: Long Beam (Danesh) - double range, goes through people and hits everyone in the line
    public int FireLongBeam()
    {
        if (beamAudio != null) beamAudio.Play();
        Vector2 origin = BodyCenter;
        float width = beamWidth * BeamScale, range = Reach(origin, Facing, beamRange * 2f);
        BeamEffect.Spawn(origin, Facing, range, width, new Color(0.4f, 0.9f, 1f, 0.9f));
        SecurityCamera.FryInLine(origin, Facing, range, width);
        int hits = 0;
        foreach (Civilian c in Civilian.All.ToArray())
            if (c.CanBeBefriended && InLine(origin, Facing, range, width, c.transform.position)) { c.Hit(2 + PowerBonus); hits++; }
        return hits;
    }

    // K option: Disguise (Danesh) - look like a soldier for 5 seconds: nobody notices the alien,
    // guards don't raise the alarm and the General doesn't shoot. Using another skill ends it.
    public void StartDisguise()
    {
        Disguised = true;
        disguiseTimer = 5f;
        if (flipbook != null) flipbook.enabled = false;
        if (sr != null && disguiseSprite != null) sr.sprite = disguiseSprite;
        Puff(new Color(0.75f, 0.85f, 0.6f, 0.5f));
        if (LevelManager.Instance != null) LevelManager.Instance.Flash("Disguised!", 1.2f);
    }

    public void EndDisguise()
    {
        if (!Disguised) return;
        Disguised = false;
        disguiseTimer = 0f;
        if (flipbook != null) flipbook.enabled = true;
        if (sr != null && normalSprite != null) sr.sprite = normalSprite;
        Puff(new Color(0.75f, 0.85f, 0.6f, 0.5f));
    }

    // K option: Psi Shield (new) - a psionic field that lasts 10 seconds and gives every other skill
    // +1 damage while it is up (20 s cooldown). It soaks up to 3 hearts of damage, then shatters:
    // the hit that breaks it is still fully blocked, the next one gets through.
    public const int ShieldMaxHp = 3;
    public int ShieldHp { get; private set; }
    private float shieldFlash;

    public void RaiseShield()
    {
        shieldTimer = ShieldSeconds;
        ShieldHp = ShieldMaxHp;
        if (shieldBubble == null)
        {
            GameObject b = new GameObject("Psi Shield");
            b.transform.SetParent(transform, false);
            shieldBubble = b.AddComponent<SpriteRenderer>(); Glow.Unlit(shieldBubble);
            shieldBubble.sprite = TownLookout.CircleSprite();
            shieldBubble.sortingOrder = 29000;
        }
        // A bubble around the whole drawing, centred on its middle (not the feet)
        shieldBubble.transform.localPosition = bodyOffset;
        shieldBubble.transform.localScale = Vector3.one * 1.5f * BodySize / Mathf.Max(0.01f, transform.localScale.x);
        shieldBubble.color = new Color(0.75f, 0.5f, 1f, 0.45f);
    }

    // A hit lands on the shield: it flashes, and shatters once it has soaked 3 hearts
    void ShieldTakes(int amount)
    {
        ShieldHp -= amount;
        shieldFlash = 0.12f;
        if (ShieldHp > 0) return;
        ShieldHp = 0;
        shieldTimer = 0f;
        if (shieldBubble != null) shieldBubble.color = Color.clear;
        Puff(new Color(0.75f, 0.5f, 1f, 0.8f));
        if (LevelManager.Instance != null) LevelManager.Instance.Flash("Psi Shield shattered!", 1.2f);
    }

    void Puff(Color c)
    {
        GameObject pulse = new GameObject("Puff");
        pulse.transform.position = BodyCenter;
        pulse.transform.localScale = Vector3.one * 1.6f * BodySize;
        SpriteRenderer p = pulse.AddComponent<SpriteRenderer>(); Glow.Unlit(p);
        p.sprite = TownLookout.CircleSprite();
        p.sortingOrder = 29000;
        BeamEffect.FadeOut(p, c, 0.4f);
    }

    // A short straight beam in the direction the alien is facing.
    // The closest person inside the beam is hit (most people are befriended at once).
    public Civilian FireSmallBeam()
    {
        if (beamAudio != null) beamAudio.Play();
        Vector2 origin = BodyCenter;
        float width = beamWidth * BeamScale, range = Reach(origin, Facing, beamRange);
        BeamEffect.Spawn(origin, Facing, range, width, new Color(0.45f, 1f, 0.55f, 0.85f));
        SecurityCamera.FryInLine(origin, Facing, range, width);
        Civilian hit = FirstInLine(origin, Facing, range, width);
        if (hit != null) hit.Hit(1 + PowerBonus);
        return hit;
    }

    // J option: Wide Wave (Danesh) - 3 beams in a 40 degree fan, each hits the first person it touches.
    // It is for crowds: one press hits each person only once, even if two or three beams touch them
    // (up close they would otherwise all land on the same guard or boss and triple the damage).
    public int FireWideWave()
    {
        if (beamAudio != null) beamAudio.Play();
        Vector2 origin = BodyCenter;
        float width = beamWidth * BeamScale;
        var struck = new System.Collections.Generic.HashSet<Civilian>();
        foreach (float angle in new[] { -20f, 0f, 20f })
        {
            Vector2 dir = Quaternion.Euler(0f, 0f, angle) * Facing;
            float range = Reach(origin, dir, beamRange);
            BeamEffect.Spawn(origin, dir, range, width * 0.6f, new Color(0.96f, 0.5f, 0.75f, 0.85f));
            SecurityCamera.FryInLine(origin, dir, range, width * 0.6f);
            Civilian c = FirstInLine(origin, dir, range, width * 0.7f);
            if (c != null && struck.Add(c)) c.Hit(1 + PowerBonus);
        }
        return struck.Count;
    }

    // J option: Calm Hum (Danesh) - everyone within 3 tiles stops panicking for 4 seconds.
    // Runners stop and wander home; lookouts and police nearby don't raise the alarm meanwhile.
    public int CalmHum()
    {
        const float radius = 3f, seconds = 4f;
        int calmed = 0;
        foreach (Civilian c in Civilian.All)
            if (c.CanBeBefriended && Vector2.Distance(c.transform.position, transform.position) < radius) { c.CalmDown(seconds); calmed++; }

        GameObject pulse = new GameObject("Calm Hum");
        pulse.transform.position = BodyCenter;
        pulse.transform.localScale = Vector3.one * radius * 2f;
        SpriteRenderer p = pulse.AddComponent<SpriteRenderer>(); Glow.Unlit(p);
        p.sprite = TownLookout.CircleSprite();
        p.sortingOrder = -1440;
        BeamEffect.FadeOut(p, new Color(0.45f, 0.7f, 1f, 0.45f), 0.8f);
        return calmed;
    }

    static bool InLine(Vector2 origin, Vector2 dir, float range, float width, Vector2 p)
    {
        Vector2 to = p - origin;
        float along = Vector2.Dot(to, dir);
        float side = Mathf.Abs(to.x * dir.y - to.y * dir.x);
        return along >= -0.3f && along <= range && side <= width * 0.5f + 0.3f;
    }

    static Civilian FirstInLine(Vector2 origin, Vector2 dir, float range, float width)
    {
        Civilian hit = null;
        float best = float.MaxValue;
        foreach (Civilian c in Civilian.All)
        {
            if (!c.CanBeBefriended || !InLine(origin, dir, range, width, c.transform.position)) continue;
            float along = Vector2.Dot((Vector2)c.transform.position - origin, dir);
            if (along < best) { best = along; hit = c; }
        }
        return hit;
    }

    // ------------------------------------------------------------------ health
    // Hit by a tranquilliser dart: slower for a moment
    public void Tranquilize(float seconds) { slowTimer = Mathf.Max(slowTimer, seconds); }
    public bool Slowed => slowTimer > 0f;

    // Returns false if the hit did nothing (already dead, or blocked by the Psi Shield)
    public bool TakeDamage(int amount, string reason = null)
    {
        if (IsDead || amount <= 0) return false;
        if (Shielded) { ShieldTakes(amount); return false; }
        bool canDie = LevelManager.Instance == null || LevelManager.Instance.alienCanDie;
        Hp = Mathf.Max(canDie ? 0 : 1, Hp - amount);
        hurtFlash = 0.2f;
        if (IsDead)
        {
            rb.linearVelocity = Vector2.zero;
            if (LevelManager.Instance != null) LevelManager.Instance.AlienDied(reason);
        }
        return true;
    }

    public void Heal(int amount)
    {
        if (IsDead) return;
        Hp = Mathf.Min(maxHp, Hp + amount);
    }

    // ------------------------------------------------------------------ input
    Vector2 ReadMove()
    {
        Vector2 v = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        if (kb == null) return v;
        if (kb.aKey.isPressed) v.x -= 1f;
        if (kb.dKey.isPressed) v.x += 1f;
        if (kb.sKey.isPressed) v.y -= 1f;
        if (kb.wKey.isPressed) v.y += 1f;
#else
        if (Input.GetKey(KeyCode.A)) v.x -= 1f;
        if (Input.GetKey(KeyCode.D)) v.x += 1f;
        if (Input.GetKey(KeyCode.S)) v.y -= 1f;
        if (Input.GetKey(KeyCode.W)) v.y += 1f;
#endif
        return v;
    }

    bool DashPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Q);
#endif
    }

    bool SkillPressed(int slot)
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        if (kb == null) return false;
        switch (slot)
        {
            case 0: return kb.hKey.wasPressedThisFrame;
            case 1: return kb.jKey.wasPressedThisFrame;
            case 2: return kb.kKey.wasPressedThisFrame;
            case 3: return kb.lKey.wasPressedThisFrame;
        }
        return false;
#else
        KeyCode[] keys = { KeyCode.H, KeyCode.J, KeyCode.K, KeyCode.L };
        return slot < keys.Length && Input.GetKeyDown(keys[slot]);
#endif
    }
}

// One skill slot on H, J, K or L.
[System.Serializable]
public class AlienSkill
{
    public string key;
    public string id;     // which skill this is (UpgradePath id); H is always the Small Beam
    public string name;
    public bool unlocked;
    public float cooldown;

    [System.NonSerialized] public float timer;

    public bool Ready => timer <= 0f;
    public float Cooldown01 => cooldown > 0f ? Mathf.Clamp01(timer / cooldown) : 0f;

    public void Tick(float dt) { if (timer > 0f) timer -= dt; }
    public void Use() { timer = cooldown; }
}
