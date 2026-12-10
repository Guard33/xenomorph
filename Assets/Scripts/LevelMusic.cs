using UnityEngine;

// Background music for a level: plays Resources/Music/level<N> on a loop if that track exists.
// Fades in at the start and plays quieter while the game is paused (pause menu, level ending).
// To give another level music, drop its track in Assets/Resources/Music as level2.wav, level3.wav ...
public class LevelMusic : MonoBehaviour
{
    public const float Volume = 0.45f;        // under the sound effects
    const float PausedVolume = 0.18f;
    const float FadeIn = 1.5f;

    AudioSource source;
    float startTime;

    public static void Play(int level)
    {
        AudioClip clip = Resources.Load<AudioClip>("Music/level" + level);
        if (clip == null) return;
        var music = new GameObject("Level Music").AddComponent<LevelMusic>();
        music.source = music.gameObject.AddComponent<AudioSource>();
        music.source.clip = clip;
        music.source.loop = true;
        music.source.spatialBlend = 0f;   // same volume wherever the camera is
        music.source.volume = 0f;
        music.source.Play();
        music.startTime = Time.unscaledTime;
    }

    void Update()
    {
        float target = Time.timeScale == 0f ? PausedVolume : Volume;
        float fade = Mathf.Clamp01((Time.unscaledTime - startTime) / FadeIn);
        source.volume = Mathf.MoveTowards(source.volume, target * fade, Time.unscaledDeltaTime);
    }
}
