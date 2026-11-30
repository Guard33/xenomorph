using UnityEngine;

// J option: Lure Beacon (brain path). The alien drops a glowing orb a couple of tiles ahead.
// For 6 seconds, calm people within 6 tiles who can walk to it stop what they're doing and wander
// over to stare at it. While they're entranced they don't panic, even when the alien comes close,
// so the alien can gather a crowd and befriend them one after another.
// Guards (police, soldiers, security) are trained not to look and ignore it.
public class LureBeacon : MonoBehaviour
{
    public const float Seconds = 6f;
    public const float Radius = 6f;

    public static LureBeacon Active { get; private set; }
    public static int Lured { get; private set; }

    private float age, check;
    private SpriteRenderer orb, glow;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetCounts() { Lured = 0; Active = null; }

    // Drop the orb up to 2 tiles in front of the alien (on open ground)
    public static LureBeacon Place(Vector2 alienFeet, Vector2 facing)
    {
        Vector2 at = alienFeet;
        for (float t = 0.25f; t <= 2f; t += 0.25f)
        {
            Vector2 p = alienFeet + facing.normalized * t;
            if (!RoadNetwork.Walkable(p)) break;
            at = p;
        }
        if (Active != null) Destroy(Active.gameObject);
        GameObject go = new GameObject("Lure Beacon");
        go.transform.position = at;
        Active = go.AddComponent<LureBeacon>();
        return Active;
    }

    void Start()
    {
        glow = Disc("Glow", 2.2f, -1430);
        orb = Disc("Orb", 0.55f, Mathf.RoundToInt(-transform.position.y * 10f) + 2);
        orb.transform.localPosition = new Vector3(0f, 0.35f, 0f);
        Pull();
        if (LevelManager.Instance != null) LevelManager.Instance.Flash("Lure Beacon!", 1f);
    }

    SpriteRenderer Disc(string name, float size, int order)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.transform.localScale = Vector3.one * size;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>(); Glow.Unlit(sr);
        sr.sprite = TownLookout.CircleSprite();
        sr.sortingOrder = order;
        return sr;
    }

    // Draw in everyone nearby who isn't already lured, running, or a guard
    void Pull()
    {
        foreach (Civilian c in Civilian.All.ToArray())
        {
            if (!c.CanBeBefriended || c.holdsPosition || c.IsAlerted || c.IsLured) continue;
            if (Vector2.Distance(c.transform.position, transform.position) > Radius) continue;
            if (c.Lure(transform.position, Seconds - age)) Lured++;
        }
    }

    void Update()
    {
        age += Time.deltaTime;
        check -= Time.deltaTime;
        if (check <= 0f && age < Seconds - 1f) { check = 1f; Pull(); }   // people who wander into range later
        float pulse = 0.5f + 0.5f * Mathf.Sin(age * 7f);
        float fade = Mathf.Clamp01(Seconds - age);
        orb.color = new Color(1f, 0.7f, 0.88f, (0.75f + 0.25f * pulse) * fade);
        glow.color = new Color(1f, 0.55f, 0.8f, (0.12f + 0.1f * pulse) * fade);
        glow.transform.localScale = Vector3.one * (2.2f + 0.4f * pulse);
        if (age >= Seconds)
        {
            if (Active == this) Active = null;
            Destroy(gameObject);
        }
    }
}
