using System.Collections.Generic;
using UnityEngine;

// L option: Friend Army (sneak path). The people the alien has already befriended come back for
// 8 seconds and stand in front of the exit closest to the alien. Scared people treat that exit as
// blocked and run for another one (see RoadNetwork.IsBlocked), so the alien can corner a crowd.
public class FriendArmy : MonoBehaviour
{
    public const float Seconds = 8f;

    public static int GuardedExit { get; private set; } = -1;
    public static bool IsGuarded(int exit) => exit >= 0 && exit == GuardedExit;
    public static int TimesUsed { get; private set; }

    // Sprites of everyone befriended on this level (Civilian adds to this)
    public static readonly List<Sprite> Friends = new List<Sprite>();

    private float timer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetAll() { GuardedExit = -1; TimesUsed = 0; Friends.Clear(); }

    void OnDestroy() { if (GuardedExit >= 0 && timer > 0f) GuardedExit = -1; }

    // Call the friends to the exit nearest the alien. Returns the exit index.
    public static int Call(Vector2 alienPos, Sprite fallback)
    {
        Vector2Int[] exits = RoadNetwork.Exits;
        int best = 0;
        for (int i = 1; i < exits.Length; i++)
            if (Vector2.Distance(alienPos, RoadNetwork.TileCenter(exits[i])) < Vector2.Distance(alienPos, RoadNetwork.TileCenter(exits[best]))) best = i;

        foreach (FriendArmy old in FindObjectsByType<FriendArmy>(FindObjectsSortMode.None)) Destroy(old.gameObject);
        GameObject go = new GameObject("Friend Army");
        go.transform.position = RoadNetwork.TileCenter(exits[best]);
        FriendArmy army = go.AddComponent<FriendArmy>();
        army.timer = Seconds;
        GuardedExit = best;
        TimesUsed++;

        // Up to 5 friends stand in a little crowd in front of the exit (inside the map)
        Vector2 exitPos = go.transform.position;
        Vector2 inward = (new Vector2(LevelMap.Current.Width / 2f, LevelMap.Current.Height / 2f) - exitPos).normalized;
        Vector2 side = new Vector2(-inward.y, inward.x);
        int count = Mathf.Clamp(Friends.Count, 3, 5);
        for (int i = 0; i < count; i++)
        {
            Sprite s = Friends.Count > 0 ? Friends[(Friends.Count - 1 - i + Friends.Count * 5) % Friends.Count] : fallback;
            Vector2 p = exitPos + inward * (1.2f + (i % 2) * 0.6f) + side * ((i - (count - 1) / 2f) * 0.8f);
            GameObject f = new GameObject("Friend");
            f.transform.SetParent(go.transform);
            f.transform.position = p;
            SpriteRenderer r = f.AddComponent<SpriteRenderer>();
            r.sprite = s;
            r.color = new Color(1f, 0.8f, 0.92f, 0.95f);
            r.sortingOrder = Mathf.RoundToInt(-p.y * 10f);
            f.AddComponent<SortByY>();
        }

        // Pink ring on the exit
        GameObject ring = new GameObject("Guarded exit");
        ring.transform.SetParent(go.transform);
        ring.transform.position = exitPos;
        ring.transform.localScale = Vector3.one * 4.5f;
        SpriteRenderer rr = ring.AddComponent<SpriteRenderer>(); Glow.Unlit(rr);
        rr.sprite = TownLookout.CircleSprite();
        rr.sortingOrder = -1430;
        rr.color = new Color(0.96f, 0.45f, 0.68f, 0.25f);

        // People already running for this exit pick another one straight away
        foreach (Civilian c in Civilian.All.ToArray()) c.RouteChanged();
        if (LevelManager.Instance != null) LevelManager.Instance.Flash("Friend Army! Exit " + (char)('A' + best) + " is blocked", 1.8f);
        return best;
    }

    void Update()
    {
        timer -= Time.deltaTime;
        // Fade out over the last second
        float a = Mathf.Clamp01(timer);
        foreach (SpriteRenderer r in GetComponentsInChildren<SpriteRenderer>())
        {
            Color c = r.color;
            r.color = new Color(c.r, c.g, c.b, Mathf.Min(c.a, a));
        }
        if (timer <= 0f)
        {
            GuardedExit = -1;
            Destroy(gameObject);
        }
    }
}
