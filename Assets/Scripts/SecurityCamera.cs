using System.Collections.Generic;
using UnityEngine;

// Level 4: a security camera on the lab wall. It sweeps a vision cone back and forth across the room;
// walls and tall equipment block its view. If it sees the alien for half a second it calls a
// LOCKDOWN (the lab-wide alarm, BaseAlarm) and tells every guard where the alien is.
// Cameras can't be befriended, but any beam that hits one fries it for a while (it goes dark).
// Disguise fools it, like it fools the guards.
public class SecurityCamera : MonoBehaviour
{
    public float facing = -90f;        // degrees, the middle of the sweep (-90 = looking down)
    public float sweep = 50f;          // degrees either side of facing
    public float sweepSpeed = 0.6f;
    public float range = 7f;           // tiles
    public float halfAngle = 22f;
    public float spotTime = 0.5f;
    public float friedSeconds = 12f;

    public static readonly List<SecurityCamera> All = new List<SecurityCamera>();
    public static int Spots { get; private set; }
    public static int Fried { get; private set; }

    public bool IsFried => friedTimer > 0f;

    private VisionCone cone;
    private AlienPlayer alien;
    private SpriteRenderer sr;
    private float seen, friedTimer, phase;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetCounts() { Spots = 0; Fried = 0; All.Clear(); }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void Start()
    {
        alien = FindFirstObjectByType<AlienPlayer>();
        sr = GetComponent<SpriteRenderer>();
        phase = transform.position.x * 0.37f;
        // The cone starts at the lens, near the top of the tile
        Transform lens = new GameObject("Lens").transform;
        lens.SetParent(transform, false);
        lens.localPosition = new Vector3(0.5f, 0.55f, 0f);
        cone = VisionCone.Attach(lens, range, halfAngle, facing);
    }

    // Where the camera looks from (the lens)
    public Vector2 Lens => (Vector2)transform.position + new Vector2(0.5f, 0.55f);

    void Update()
    {
        if (friedTimer > 0f)
        {
            friedTimer -= Time.deltaTime;
            cone.Visible = false;
            if (sr != null) sr.color = Mathf.Repeat(friedTimer * 6f, 1f) < 0.5f ? new Color(0.4f, 0.4f, 0.45f) : new Color(0.6f, 0.6f, 0.65f);
            if (friedTimer <= 0f && sr != null) sr.color = Color.white;
            return;
        }
        cone.Visible = true;

        bool sees = alien != null && !alien.IsDead && !AlienPlayer.Disguised && cone.Sees(alien.transform.position);
        if (sees)
        {
            // Lock on and follow the alien
            cone.TurnTowards(VisionCone.AngleOf((Vector2)alien.transform.position - Lens), 160f);
            seen += Time.deltaTime;
            if (seen >= spotTime)
            {
                if (!BaseAlarm.Active) { Spots++; BaseAlarm.Raise(alien.transform.position, "A security camera spotted the alien! BASE ALARM!"); }
                else BaseAlarm.Spotted(alien.transform.position);
            }
        }
        else
        {
            seen = Mathf.Max(0f, seen - Time.deltaTime);
            float target = facing + Mathf.Sin(Time.time * sweepSpeed + phase) * sweep;
            cone.TurnTowards(target, BaseAlarm.Active ? 120f : 60f);
        }
        bool red = seen > 0f || (BaseAlarm.Active && sees);
        cone.color = red ? new Color(1f, 0.25f, 0.25f, 0.22f) : new Color(0.55f, 0.9f, 1f, 0.12f);
    }

    // A beam hit the camera: it goes dark for a while
    public void Fry()
    {
        if (IsFried) return;
        friedTimer = friedSeconds;
        seen = 0f;
        Fried++;
        if (LevelManager.Instance != null) LevelManager.Instance.Flash("Camera fried!", 1.2f);
    }

    // Fry every camera a beam passes over (beams pass through people, so this is a simple line test)
    public static int FryInLine(Vector2 origin, Vector2 dir, float range, float width)
    {
        int n = 0;
        foreach (SecurityCamera c in All.ToArray())
        {
            if (c.IsFried) continue;
            Vector2 to = c.Lens - origin;
            float along = Vector2.Dot(to, dir);
            float side = Mathf.Abs(to.x * dir.y - to.y * dir.x);
            if (along >= -0.3f && along <= range && side <= width * 0.5f + 0.5f) { c.Fry(); n++; }
        }
        return n;
    }
}
