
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

    void Start()
    {
        UpdateCutScene();
    }

    void Update()
    {
        if (isFading)
        {
            return;
        }

        if (Mouse.current != null &&
            Mouse.current.leftButton.wasPressedThisFrame)
        {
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
            float maxWidth = Screen.width - 80f;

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

            PixelFont.Draw(
                new Rect(x, y, textWidth, textHeight),
                wrappedText,
                pixelSize,
                Color.white,
                TextAnchor.MiddleCenter
            );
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
