using System.Collections.Generic;
using UnityEngine;

// Hint tips on the game over screen (Danesh).
// When a level is lost, the game over screen shows a tip that fits what went wrong:
//   - knocked out: tips about cover, vision cones, dashing and the defensive skills the alien has
//   - too many escaped: tips about blocking exits, beam range and the crowd skills the alien has
// plus tips for that level (lookouts, police, cameras). The best tip comes first;
// the player can press T (or click Next tip) to see the others.
// Note: the pixel font has no apostrophe, so tips are written without one.
public static class GameOverTips
{
    static readonly List<string> tips = new List<string>();
    static int shown;
    public const int MaxTips = 5;

    public static int Count => tips.Count;
    public static int Index => shown;
    public static string Current => tips.Count > 0 ? tips[shown] : "";

    // "So close!" when the player was only 1 or 2 friends short
    public static string CloseCall
    {
        get
        {
            int left = GameResult.Needed - GameResult.Friends;
            if (left <= 0 || left > 2) return null;
            return "So close! You needed only " + left + " more " + (left == 1 ? "friend." : "friends.");
        }
    }

    static bool Has(string skillId)
    {
        for (int t = 0; t < UpgradePath.Tiers.Length; t++)
            if (UpgradePath.PickedId(t) == skillId) return true;
        return false;
    }

    static void Add(string tip) { if (tips.Count < MaxTips && !tips.Contains(tip)) tips.Add(tip); }

    // Picks the tips for the last lost level (GameResult). Called when the game over screen opens.
    public static void Build()
    {
        tips.Clear();
        shown = 0;
        int level = GameResult.Level;
        string reason = GameResult.Reason ?? "";

        if (GameResult.KnockedOut)
        {
            if (reason.Contains("charged"))
                Add("A red line shows where the boss's charged shot goes. Step out of it or hide behind cover.");
            if (reason.Contains("rammed"))
                Add("When the Chief crouches and a cyan band appears, step sideways. His dash rams for 2 hearts.");
            if (reason.Contains("General") || reason.Contains("Chief"))
                Add("Beam the boss from behind cover, then press Q to dash away when he fires.");
            if (Has("psi_shield")) Add("Psi Shield (K) soaks 3 hearts of damage for 10 seconds, then shatters. Turn it on before you get close.");
            if (Has("blink")) Add("Blink (K) teleports you 4 tiles. Use it to dodge darts.");
            if (Has("disguise")) Add("Disguise (K) makes you look human for 5 seconds. Guards and cameras will not notice you.");
            if (Has("emp_burst")) Add("EMP Burst (L) fries cameras and jams guards for 5 seconds.");
            Add("Darts and stun bolts stop at buildings and walls. Keep cover between you and the guards.");
            Add("Guards only see you inside their vision cone. Go around the cone, not through it.");
            if (level >= 4) Add("Cameras call a lockdown if they see you. Any beam fries a camera for a while.");
            Add("Press Q to dash 4 tiles out of danger.");
        }
        else
        {
            Add("Scared people run to the closest exit. Stand in that exit and they will run for another one.");
            if (Has("friend_trap")) Add("Put a Friend Trap (J) on the road to an exit. Runners walk right into it.");
            if (Has("calm_hum")) Add("Calm Hum (J) stops panic around you. Use it as soon as people start to run.");
            if (Has("lure_beacon")) Add("Lure Beacon (J) pulls calm people to a glowing orb. Gather a crowd, then beam them.");
            if (Has("wide_wave")) Add("Wide Wave (J) hits 3 different people at once. Save it for groups.");
            if (Has("friend_army")) Add("Friend Army (L) blocks an exit for 8 seconds. Use it on the busiest exit.");
            if (Has("tractor_beam")) Add("Tractor Beam (L) pulls everyone near you in. Use it in a crowd.");
            Add("Your beam reaches further than people can notice you. Beam them before you get too close.");
            if (level <= 1) Add("Lookouts never run, but they raise the alarm if you stay in their circle. Befriend them first.");
            if (level == 2) Add("Police blow the whistle when they see you. Stay out of their vision cone.");
            if (level >= 3) Add("When the base alarm goes off, people near you run. Hide until it dies down.");
            Add("Watch the mini map in the corner (M) to see where people are.");
        }
        if (GameResult.BestCombo < 3)
            Add("Befriend people within 3 seconds of each other to build a combo and earn bonus points.");
    }

    public static void Next()
    {
        if (tips.Count > 0) shown = (shown + 1) % tips.Count;
    }

    // The tip box: a wooden sign with a light bulb, the tip, and a Next tip button
    public static void Draw(Rect r)
    {
        if (tips.Count == 0) return;
        float k = Hud.Scale, u = Hud.Unit;
        Hud.Board(r);
        LightBulb(new Vector2(r.x + 46f * k, r.center.y), Mathf.Round(u * 1.6f));   // a bit bigger than other icons

        float tx = r.x + 86f * k, tw = r.width - 86f * k - 24f * k;
        Color gold = new Color(1f, 0.85f, 0.35f);
        string head = "TIP " + (shown + 1) + "/" + tips.Count;
        Hud.Text(new Rect(tx, r.y + 12f * k, tw, 20f * k), head, 14, gold, TextAnchor.MiddleLeft);
        Hud.Text(new Rect(tx, r.y + 38f * k, tw, r.height - 80f * k), Current, 13, new Color(1f, 0.96f, 0.88f), TextAnchor.UpperLeft);

        if (tips.Count > 1)
        {
            Rect b = new Rect(r.xMax - 170f * k, r.yMax - 46f * k, 150f * k, 34f * k);
            if (Hud.Button(b, "Next tip (T)", 12)) Next();
        }
    }

    // A small pixel-art light bulb (7 x 10 art pixels) with blinking rays
    static void LightBulb(Vector2 c, float u)
    {
        string[] rows =
        {
            "..###..",
            ".#####.",
            "##o####",
            "#o#####",
            "#######",
            ".#####.",
            "..###..",
            "..=-=..",
            "..-=-..",
            "...=...",
        };
        Color glass = new Color(1f, 0.9f, 0.35f), shine = new Color(1f, 1f, 0.85f);
        Color metal = new Color(0.62f, 0.64f, 0.7f), dark = new Color(0.4f, 0.42f, 0.48f);
        Color shadow = new Color(0.16f, 0.09f, 0.03f, 0.9f);
        float x0 = Mathf.Round(c.x - 3.5f * u), y0 = Mathf.Round(c.y - 5f * u);

        // Rays around the bulb, on and off
        if (Mathf.Repeat(Time.unscaledTime, 1f) < 0.6f)
        {
            Color ray = new Color(1f, 0.9f, 0.4f, 0.9f);
            Hud.Fill(new Rect(x0 + 3 * u, y0 - 2 * u, u, u), ray);
            Hud.Fill(new Rect(x0 - 2 * u, y0 + 3 * u, u, u), ray);
            Hud.Fill(new Rect(x0 + 8 * u, y0 + 3 * u, u, u), ray);
            Hud.Fill(new Rect(x0 - u, y0, u, u), ray);
            Hud.Fill(new Rect(x0 + 7 * u, y0, u, u), ray);
        }
        for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < 7; x++)
                if (rows[y][x] != '.') Hud.Fill(new Rect(x0 + x * u + u, y0 + y * u + u, u, u), shadow);
        for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < 7; x++)
            {
                char ch = rows[y][x];
                if (ch == '.') continue;
                Color col = ch == '#' ? glass : ch == 'o' ? shine : ch == '=' ? metal : dark;
                Hud.Fill(new Rect(x0 + x * u, y0 + y * u, u, u), col);
            }
    }
}
