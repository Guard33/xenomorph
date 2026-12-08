using System.Collections.Generic;
using UnityEngine;

// Breakable cover: the rubble on Fort Maple Command's parade field and the barricades and tipped
// tables in the lab atrium. Hiding behind it has a price: every shot that hits it chips it away
// (darts and stun bolts 1, the bosses' charged shots 3, the Security Chief slamming into it with his
// dash 2). After 6 it breaks: it collapses into low debris on the floor, and the tiles open up for
// walking, seeing and shooting through.
// Set up by LevelManager when a level starts; Dart, ChargedShot and GeneralBoss report hits.
public class Cover : MonoBehaviour
{
    public const int MaxHp = 6;
    static readonly string[] Kinds = { "rubble_", "lab_barricade", "tipped_table" };
    static readonly Dictionary<Vector2Int, Cover> byTile = new Dictionary<Vector2Int, Cover>();

    public static int Broken { get; private set; }

    public int Hp { get; private set; } = MaxHp;
    public bool IsBroken => Hp <= 0;
    private readonly List<Vector2Int> tiles = new List<Vector2Int>();
    private SpriteRenderer sr;
    private Vector3 home;
    private float shake;

    public static bool IsCover(string sprite)
    {
        foreach (string k in Kinds) if (sprite.StartsWith(k)) return true;
        return false;
    }

    // Find each cover piece the Level Builder placed (named after its sprite, at its tile) and make it breakable
    public static void Setup()
    {
        byTile.Clear();
        Broken = 0;
        LevelMap map = LevelMap.Current;
        if (map == null) return;
        var candidates = new List<GameObject>();
        foreach (SpriteRenderer r in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            if (IsCover(r.gameObject.name)) candidates.Add(r.gameObject);
        foreach (Obj o in map.Objects)
        {
            if (!IsCover(o.sprite)) continue;
            Vector3 at = new Vector3(o.x, map.Height - (o.y + o.h), 0f);   // where the Level Builder put it
            GameObject best = null;
            foreach (GameObject g in candidates)
                if (g.name == o.sprite && (g.transform.position - at).sqrMagnitude < 0.01f) { best = g; break; }
            if (best == null) continue;
            Cover c = best.GetComponent<Cover>();
            if (c == null) c = best.AddComponent<Cover>();
            c.sr = best.GetComponent<SpriteRenderer>();
            c.home = best.transform.position;
            for (int y = o.y; y < o.y + o.h; y++)
                for (int x = o.x; x < o.x + o.w; x++)
                {
                    Vector2Int t = new Vector2Int(x, y);
                    c.tiles.Add(t);
                    byTile[t] = c;
                }
        }
    }

    public static int Count => new HashSet<Cover>(byTile.Values).Count;

    // A shot (or the Chief) hit whatever is at this point: if it is cover, it takes the damage
    public static bool Damage(Vector2 world, int amount)
    {
        if (byTile.TryGetValue(RoadNetwork.TileAt(world), out Cover c) && c != null && !c.IsBroken)
        {
            c.Hit(amount);
            return true;
        }
        return false;
    }

    public static Cover At(Vector2 world) => byTile.TryGetValue(RoadNetwork.TileAt(world), out Cover c) ? c : null;

    void Hit(int amount)
    {
        Hp -= amount;
        shake = 0.18f;
        if (Hp > 0)
        {
            // darker and dustier as it takes damage
            float worn = 1f - (float)Hp / MaxHp;
            sr.color = Color.Lerp(Color.white, new Color(0.55f, 0.52f, 0.5f), worn);
            Dust(0.8f, 0.35f);
            return;
        }
        Hp = 0;
        Broken++;
        // Collapse into low debris on the floor: no longer blocks anything
        foreach (Collider2D col in GetComponents<Collider2D>()) col.enabled = false;
        RoadNetwork.Open(tiles);
        foreach (Vector2Int t in tiles) byTile.Remove(t);
        transform.position = home;
        transform.localScale = new Vector3(transform.localScale.x, transform.localScale.y * 0.35f, 1f);
        sr.color = new Color(0.45f, 0.42f, 0.42f);
        sr.sortingOrder = -1390;   // on the floor, under people
        Dust(2.2f, 0.7f);
        Vector3 ear = Camera.main != null ? Camera.main.transform.position : transform.position;
        AudioSource.PlayClipAtPoint(Synth.Blast(), ear, 0.35f);
        if (LevelManager.Instance != null) LevelManager.Instance.Flash("Cover destroyed!", 0.8f);
    }

    void Update()
    {
        if (shake <= 0f) return;
        shake -= Time.deltaTime;
        transform.position = shake > 0f ? home + (Vector3)(Random.insideUnitCircle * 0.06f) : home;
    }

    // A puff of grey dust over the piece
    void Dust(float size, float alpha)
    {
        Vector2 centre = Vector2.zero;
        foreach (Vector2Int t in tiles) centre += RoadNetwork.TileCenter(t);
        centre /= Mathf.Max(1, tiles.Count);
        GameObject g = new GameObject("Cover Dust");
        g.transform.position = centre;
        SpriteRenderer r = g.AddComponent<SpriteRenderer>(); Glow.Unlit(r);
        r.sprite = TownLookout.CircleSprite();
        r.sortingOrder = 29300;
        g.AddComponent<FadeRing>().Init(r, new Color(0.75f, 0.72f, 0.68f), size, alpha);
    }
}
