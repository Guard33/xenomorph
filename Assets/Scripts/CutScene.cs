
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections;

[System.Serializable]
public class AlienAnimation
{
    public Sprite[] frames;
}

public class CutScene : MonoBehaviour
{
    public Image alienGirl;
    public string StartScreen;

    public AlienAnimation[] animations;
    public string[] dialogue;

    public float animationSpeed = 0.15f;
    public float fadeDuration = 1.5f;

    private float fadeTimer = 0f;
    private int currentIndex = 0;
    private bool isFading = false;

    private Coroutine animationCoroutine;

    // The intro plays once each time the game is started up (the Start screen sends you here first)
    public static bool Played { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetPlayed() { Played = false; }

    // Skip button in the top-right corner (screen rect, set while drawing)
    private Rect skipRect;

    void Start()
    {
        Played = true;
        UpdateCutScene();
    }

    public void Skip()
    {
        if (isFading) return;
        if (animationCoroutine != null) StopCoroutine(animationCoroutine);
        StartCoroutine(FadeOut());
    }

    void Update()
    {
        if (isFading)
        {
            return;
        }

        Keyboard kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame) { Skip(); return; }

        // A click on the Skip button is handled by the button, not as "next line"
        bool clickedSkip = false;
        if (Mouse.current != null)
        {
            Vector2 m = Mouse.current.position.ReadValue();
            clickedSkip = skipRect.Contains(new Vector2(m.x, Screen.height - m.y));
        }

        Speak();

        bool next = (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && !clickedSkip)
                    || (kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame));
        // First press while a line is still typing shows all of it; the next press moves on
        if (next && currentIndex < dialogue.Length && shown < dialogue[currentIndex].Length)
        {
            shown = dialogue[currentIndex].Length;
            next = false;
        }
        if (next)
        {
            shown = 0f;
            voiced = 0;
            currentIndex++;

            if (currentIndex < dialogue.Length)
            {
                UpdateCutScene();
            }
            else
            {
                StartCoroutine(FadeOut());
            }
        }
    }

    // ------------------------------------------------------------------ voice
    // The line types out letter by letter, and every letter makes its own alien sound as it appears
    // (Synth.AlienLetter: chirps for vowels, clicks and bleeps for consonants, silence for spaces).
    // So the sounds follow the words, and the same word always sounds the same. Shouting lines are higher.
    public float lettersPerSecond = 26f;
    public float voiceVolume = 0.5f;
    private float shown;       // letters of the current line on screen
    private int voiced;        // letters already given a syllable
    private AudioSource voice;

    void Speak()
    {
        if (currentIndex >= dialogue.Length) return;
        string line = dialogue[currentIndex];
        shown = Mathf.Min(line.Length, shown + lettersPerSecond * Time.deltaTime);
        if (voice == null)
        {
            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
        }
        bool shout = line.Contains("!!");
        int target = (int)shown;
        // Finishing a line early (click) doesn't fire every remaining sound at once
        if (target - voiced > 3) voiced = target - 1;
        for (; voiced < target; voiced++)
        {
            AudioClip c = Synth.AlienLetter(line[voiced]);
            if (c == null) continue;   // spaces and odd symbols are silent: the gaps between words
            if (line[voiced] == '!' && voiced > 0 && line[voiced - 1] == '!') continue;   // one squeal for "!!!!"
            voice.pitch = shout ? 1.12f : 1f;
            voice.PlayOneShot(c, voiceVolume);
        }
    }

    void UpdateCutScene()
    {
        if (animationCoroutine != null)
        {
            StopCoroutine(animationCoroutine);
        }

        animationCoroutine = StartCoroutine(AnimateAlien());
    }

    IEnumerator AnimateAlien()
    {
        if (currentIndex >= animations.Length)
        {
            yield break;
        }

        Sprite[] currentAnimation = animations[currentIndex].frames;

        if (currentAnimation == null || currentAnimation.Length == 0)
        {
            yield break;
        }

        int frameIndex = 0;

        while (true)
        {
            alienGirl.sprite = currentAnimation[frameIndex];

            frameIndex++;

            if (frameIndex >= currentAnimation.Length)
            {
                frameIndex = 0;
            }

            yield return new WaitForSeconds(animationSpeed);
        }
    }

    IEnumerator FadeOut()
    {
        isFading = true;
        fadeTimer = 0f;

        while (fadeTimer < fadeDuration)
        {
            fadeTimer += Time.deltaTime;
            yield return null;
        }

        SceneManager.LoadScene(StartScreen);
    }
    void OnGUI()
    {
        if (currentIndex < dialogue.Length)
        {
            float pixelSize = PixelFont.PixelSize(60);
            float maxWidth = Screen.width - 80f - 4f * pixelSize;   // leaves the margin PixelFont keeps

            string[] words = dialogue[currentIndex].Split(' ');
            string wrappedText = "";
            string currentLine = "";

            foreach (string word in words)
            {
                string testLine = currentLine == ""
                    ? word
                    : currentLine + " " + word;

                if (PixelFont.LineWidth(testLine, pixelSize) > maxWidth)
                {
                    wrappedText += currentLine + "\n";
                    currentLine = word;
                }
                else
                {
                    currentLine = testLine;
                }
            }

            wrappedText += currentLine;

            float textWidth = maxWidth;
            float textHeight = PixelFont.Height(wrappedText, pixelSize);

            float x = 40f;
            float y = Screen.height * 0.70f;

            y = Mathf.Min(y, Screen.height - textHeight - 10f);

            // Typewriter: each line sits where the whole line will end up, so words don't slide
            // around as letters appear (the wrapped text has the same letters, spaces became line breaks)
            string[] lines = wrappedText.Split('\n');
            int left = Mathf.FloorToInt(shown);
            float lineY = y;
            foreach (string full in lines)
            {
                if (left <= 0) break;
                string part = full.Substring(0, Mathf.Min(full.Length, left));
                left -= full.Length + 1;
                float lx = x + (textWidth - PixelFont.LineWidth(full, pixelSize)) / 2f;
                PixelFont.Draw(new Rect(lx, lineY, Screen.width - lx, PixelFont.Height(part, pixelSize)), part, pixelSize, Color.white, TextAnchor.UpperLeft);
                lineY += (PixelFont.GlyphHeight + 3) * pixelSize;
            }
        }
        // Skip button: same pixel-art button as the menus, top-right corner
        if (!isFading)
        {
            Hud.Use(GameSettings.UiPart.Menus);
            float k = Hud.Scale;
            float bw = 150f * k, bh = 46f * k, m = 20f * k;
            skipRect = new Rect(Screen.width - bw - m, m, bw, bh);
            if (Hud.Button(skipRect, "Skip", 18)) Skip();
            Hud.Text(new Rect(skipRect.x - 40f * k, skipRect.yMax + 4f * k, skipRect.width + 40f * k, 20f * k),
                     "Esc", 12, new Color(1f, 1f, 1f, 0.6f), TextAnchor.MiddleRight);
        }

        if (isFading)
        {
            float alpha = Mathf.Clamp01(fadeTimer / fadeDuration);

            GUI.color = new Color(0f, 0f, 0f, alpha);

            GUI.DrawTexture(
                new Rect(0, 0, Screen.width, Screen.height),
                Texture2D.whiteTexture
            );

            GUI.color = Color.white;
        }
    }
}
