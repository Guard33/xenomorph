using UnityEngine;

// Sounds made in code (no audio files, so nothing to license):
//   Syllables() - short warbly alien "voice" blips for the intro cutscene
//   PartyLoop() - a looping chiptune dance beat for the spaceship party
//   Whoosh()    - the Q dash
public static class Synth
{
    const int Rate = 22050;

    static readonly System.Collections.Generic.Dictionary<char, AudioClip> letters = new System.Collections.Generic.Dictionary<char, AudioClip>();
    static AudioClip party, whoosh;

    // The alien "language": every letter has its own sound, so the sounds follow the words on screen
    // (the same word always sounds the same). Nothing like a human voice:
    //   vowels     - warbling sine chirps that swoop up or down (like a theremin)
    //   consonants - short metallic clicks and buzzes (FM bleeps)
    //   ! and ?    - a high squeal / a rising whistle
    // Returns null for spaces and anything silent.
    public static AudioClip AlienLetter(char ch)
    {
        ch = char.ToUpperInvariant(ch);
        if (letters.TryGetValue(ch, out AudioClip cached)) return cached;
        AudioClip clip = null;
        bool vowel = "AEIOUY".IndexOf(ch) >= 0;
        if (ch == '!') clip = Chirp("alien_bang", 0.16f, 1400f, 2600f, 22f, 0.5f);
        else if (ch == '?') clip = Chirp("alien_ask", 0.2f, 500f, 1500f, 9f, 0.45f);
        else if (char.IsLetterOrDigit(ch))
        {
            int i = ch - 'A';
            if (i < 0 || i > 25) i = ch % 26;
            // each letter gets its own note on a strange (non-Western) scale: 13 steps per octave
            float note = 360f * Mathf.Pow(2f, (i * 5 % 26) / 13f);
            if (vowel)
            {
                bool up = (i % 2) == 0;
                clip = Chirp("alien_" + ch, 0.075f, up ? note * 0.7f : note * 1.4f, note, 30f + i, 0.5f);
            }
            else clip = Bleep("alien_" + ch, 0.045f, note * 1.5f, 2.7f + 0.13f * i, 0.42f);
        }
        letters[ch] = clip;
        return clip;
    }

    // A sine that glides from f0 to f1 with a fast warble
    static AudioClip Chirp(string name, float seconds, float f0, float f1, float warbleHz, float vol)
    {
        int n = (int)(Rate * seconds);
        float[] d = new float[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float u = (float)i / n, t = (float)i / Rate;
            float f = Mathf.Lerp(f0, f1, u * u) * (1f + 0.06f * Mathf.Sin(2f * Mathf.PI * warbleHz * t));
            phase += f / Rate;
            float env = Mathf.Min(1f, u * 25f) * (1f - u);
            d[i] = Mathf.Sin(2f * Mathf.PI * phase) * env * vol;
        }
        return Make(name, d);
    }

    // A short FM bleep: a carrier wobbled by a non-harmonic modulator sounds metallic and robotic
    static AudioClip Bleep(string name, float seconds, float carrier, float ratio, float vol)
    {
        int n = (int)(Rate * seconds);
        float[] d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float u = (float)i / n, t = (float)i / Rate;
            float index = 3f * (1f - u);   // starts bright and clicky, mellows as it fades
            float s = Mathf.Sin(2f * Mathf.PI * carrier * t + index * Mathf.Sin(2f * Mathf.PI * carrier * ratio * t));
            d[i] = s * Mathf.Min(1f, u * 40f) * Mathf.Pow(1f - u, 2f) * vol;
        }
        return Make(name, d);
    }

    // 4 bars at 124 bpm: kick, clap, hi-hats, a bouncy bass line and a sparkly arpeggio. Loops cleanly.
    public static AudioClip PartyLoop()
    {
        if (party != null) return party;
        float beat = 60f / 124f;
        int beats = 16, n = (int)(Rate * beat * beats);
        float[] d = new float[n];
        // bass roots per bar (A minor, F, C, G) and their arpeggio notes
        float[] roots = { 55f, 43.65f, 65.41f, 49f };
        float[][] chords =
        {
            new[] { 440f, 523.25f, 659.25f, 880f },
            new[] { 349.23f, 440f, 523.25f, 698.46f },
            new[] { 523.25f, 659.25f, 783.99f, 1046.5f },
            new[] { 392f, 493.88f, 587.33f, 783.99f },
        };
        System.Random rng = new System.Random(7);
        for (int b = 0; b < beats; b++)
        {
            int bar = b / 4, start = (int)(b * beat * Rate);
            AddKick(d, start);
            if (b % 2 == 1) AddNoise(d, start, 0.12f, 0.32f, rng, 0.6f);                     // clap
            AddNoise(d, start + (int)(beat * 0.5f * Rate), 0.04f, 0.16f, rng, 0.05f);       // off-beat hat
            // bass: root on the beat, octave on the "and"
            AddSquare(d, start, beat * 0.45f, roots[bar] * 2f, 0.16f);
            AddSquare(d, start + (int)(beat * 0.5f * Rate), beat * 0.4f, roots[bar] * 4f, 0.11f);
            // arpeggio: four 16th notes per beat
            for (int s = 0; s < 4; s++)
                AddSquare(d, start + (int)(beat * 0.25f * s * Rate), beat * 0.2f, chords[bar][(b * 4 + s) % 4], 0.05f);
        }
        for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(d[i], -1f, 1f) * 0.8f;
        party = Make("party_loop", d);
        return party;
    }

    // The bosses' charge-up: a rising, faster-wobbling whine that lasts exactly the charge time
    public static AudioClip ChargeUp(float seconds)
    {
        int n = (int)(Rate * seconds);
        float[] d = new float[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float u = (float)i / n, t = (float)i / Rate;
            float f = Mathf.Lerp(180f, 900f, u * u) * (1f + 0.04f * Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(6f, 30f, u) * t));
            phase += f / Rate;
            float sq = Mathf.Repeat(phase, 1f) < 0.5f ? 1f : -1f;
            d[i] = (0.6f * Mathf.Sin(2f * Mathf.PI * phase) + 0.15f * sq) * Mathf.Min(1f, u * 6f) * Mathf.Lerp(0.35f, 0.8f, u);
        }
        return Make("boss_charge", d);
    }

    static AudioClip blast;
    // The charged shot going off: a deep boom with a crackle on top
    public static AudioClip Blast()
    {
        if (blast != null) return blast;
        int n = (int)(Rate * 0.5f);
        float[] d = new float[n];
        System.Random rng = new System.Random(9);
        float phase = 0f, lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float u = (float)i / n;
            phase += Mathf.Lerp(120f, 35f, Mathf.Sqrt(u)) / Rate;
            lp += 0.3f * ((float)rng.NextDouble() * 2f - 1f - lp);
            d[i] = (0.75f * Mathf.Sin(2f * Mathf.PI * phase) + 0.45f * lp) * Mathf.Pow(1f - u, 1.8f);
        }
        blast = Make("boss_blast", d);
        return blast;
    }

    public static AudioClip Whoosh()
    {
        if (whoosh != null) return whoosh;
        int n = (int)(Rate * 0.22f);
        float[] d = new float[n];
        System.Random rng = new System.Random(3);
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float u = (float)i / n;
            float cut = Mathf.Lerp(0.05f, 0.5f, Mathf.Sin(u * Mathf.PI));   // brightens then fades
            lp += cut * ((float)rng.NextDouble() * 2f - 1f - lp);
            d[i] = lp * Mathf.Sin(u * Mathf.PI) * 0.9f;
        }
        whoosh = Make("dash_whoosh", d);
        return whoosh;
    }

    // ------------------------------------------------------------------ helpers
    static AudioClip Make(string name, float[] data)
    {
        AudioClip c = AudioClip.Create(name, data.Length, 1, Rate, false);
        c.SetData(data, 0);
        return c;
    }

    static void Smooth(float[] d, int passes)
    {
        for (int p = 0; p < passes; p++)
            for (int i = 1; i < d.Length; i++) d[i] = 0.5f * (d[i] + d[i - 1]);
    }

    static void AddKick(float[] d, int start)
    {
        int n = (int)(Rate * 0.18f);
        float phase = 0f;
        for (int i = 0; i < n && start + i < d.Length; i++)
        {
            float u = (float)i / n;
            phase += Mathf.Lerp(150f, 45f, Mathf.Sqrt(u)) / Rate;
            d[start + i] += Mathf.Sin(2f * Mathf.PI * phase) * Mathf.Pow(1f - u, 2f) * 0.7f;
        }
    }

    static void AddNoise(float[] d, int start, float seconds, float vol, System.Random rng, float tone)
    {
        int n = (int)(Rate * seconds);
        float lp = 0f;
        for (int i = 0; i < n && start + i < d.Length; i++)
        {
            float u = (float)i / n;
            float w = (float)rng.NextDouble() * 2f - 1f;
            lp += tone * (w - lp);
            d[start + i] += (w - lp) * Mathf.Pow(1f - u, 3f) * vol;   // high-passed noise
        }
    }

    static void AddSquare(float[] d, int start, float seconds, float freq, float vol)
    {
        int n = (int)(Rate * seconds);
        for (int i = 0; i < n && start + i < d.Length; i++)
        {
            float u = (float)i / n;
            float sq = Mathf.Repeat(freq * i / Rate, 1f) < 0.5f ? 1f : -1f;
            d[start + i] += sq * vol * Mathf.Min(1f, u * 40f) * (1f - u);
        }
    }
}
