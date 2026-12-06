using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class SplashScreenController : MonoBehaviour
{
    [Header("Referensi UI")]
    [SerializeField] private CanvasGroup splashContentGroup;
    [SerializeField] private Image logoImage;
    [SerializeField] private Animator logoAnimator;
    [SerializeField] private TextMeshProUGUI teamNameText;
    [SerializeField] private CanvasGroup teamNameGroup;

    [Header("Pengaturan Teks & Animasi")]
    [SerializeField] private string teamName = "NFC Team";
    [SerializeField] private float fadeInDuration = 0.4f;
    [SerializeField] private float textDelayAfterStart = 0.45f;
    [SerializeField] private float textFadeDuration = 0.5f;
    [SerializeField] private float textSlideOffsetY = 18f;
    [SerializeField] private float holdDuration = 2.0f;
    [SerializeField] private float fadeOutDuration = 0.5f;

    [Header("Pengaturan Audio")]
    [SerializeField] private AudioSource bgmSource;
    [SerializeField] private AudioSource voiceoverSource;
    [SerializeField] private AudioClip bgmClip;
    [SerializeField] private AudioClip voiceoverClip;
    [SerializeField, Range(0f, 1f)] private float bgmVolume = 0.7f;
    [SerializeField, Range(0f, 1f)] private float voiceoverVolume = 1f;
    [SerializeField] private float bgmDelay = 0f;
    [SerializeField] private float voiceoverDelay = 0.45f;

    [Header("Navigasi Scene")]
    [SerializeField] private string nextSceneName = "MainMenu";
    [SerializeField] private bool autoLoadNextScene = true;
    [SerializeField] private bool allowSkip = true;

    private bool skipRequested = false;
    private bool isExiting = false;

    private void Start()
    {
        EnsureAudioSources();

        if (teamNameText != null && !string.IsNullOrEmpty(teamName))
        {
            teamNameText.text = teamName;
        }

        if (splashContentGroup != null)
        {
            splashContentGroup.alpha = 0f;
        }

        if (teamNameGroup != null)
        {
            teamNameGroup.alpha = 0f;
        }

        StartCoroutine(PlaySplashSequence());
    }

    private void Update()
    {
        if (allowSkip && !skipRequested && IsSkipPressed())
        {
            skipRequested = true;
        }
    }

    private IEnumerator PlaySplashSequence()
    {
        StartCoroutine(PlayDelayedClip(bgmSource, bgmClip, bgmVolume, bgmDelay));
        StartCoroutine(PlayDelayedClip(voiceoverSource, voiceoverClip, voiceoverVolume, voiceoverDelay));

        // Fade-in seluruh kontainer splash
        yield return FadeCanvasGroup(splashContentGroup, 0f, 1f, fadeInDuration);

        // Tunggu sebentar sampai animasi pembentukan logo hampir selesai, lalu munculkan teks nama tim
        float remainingTextDelay = Mathf.Max(0f, textDelayAfterStart - fadeInDuration);
        if (remainingTextDelay > 0f && !skipRequested)
        {
            yield return WaitOrSkip(remainingTextDelay);
        }

        yield return RevealTeamName();

        // Tahan tampilan logo & nama tim sebelum lanjut ke scene berikutnya
        if (!skipRequested)
        {
            yield return WaitOrSkip(holdDuration);
        }

        if (!autoLoadNextScene || string.IsNullOrEmpty(nextSceneName))
        {
            yield break;
        }

        if (!Application.CanStreamedLevelBeLoaded(nextSceneName))
        {
            Debug.LogWarning($"[SplashScreen] Scene '{nextSceneName}' belum ditemukan di Build Settings. Splash screen tetap ditampilkan.");
            yield break;
        }

        isExiting = true;
        yield return FadeOutSplashAndAudio(fadeOutDuration);
        SceneManager.LoadScene(nextSceneName);
    }

    private void EnsureAudioSources()
    {
        if (bgmSource == null && bgmClip != null)
        {
            bgmSource = CreateSplashAudioSource();
        }
        if (voiceoverSource == null && voiceoverClip != null)
        {
            voiceoverSource = CreateSplashAudioSource();
        }
    }

    private AudioSource CreateSplashAudioSource()
    {
        AudioSource src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = false;
        src.spatialBlend = 0f;
        return src;
    }

    private IEnumerator PlayDelayedClip(AudioSource source, AudioClip clip, float volume, float delay)
    {
        if (source == null || clip == null) yield break;

        if (delay > 0f)
        {
            float elapsed = 0f;
            while (elapsed < delay)
            {
                if (skipRequested || isExiting) yield break;
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        if (isExiting) yield break;

        source.clip = clip;
        source.loop = false;
        source.spatialBlend = 0f;
        source.volume = volume;
        source.Play();
    }

    private IEnumerator FadeOutSplashAndAudio(float duration)
    {
        float startAlpha = splashContentGroup != null ? splashContentGroup.alpha : 1f;
        float startBgmVol = bgmSource != null ? bgmSource.volume : 0f;
        float startVoVol = voiceoverSource != null ? voiceoverSource.volume : 0f;

        if (duration <= 0.01f)
        {
            if (splashContentGroup != null) splashContentGroup.alpha = 0f;
            if (bgmSource != null) bgmSource.Stop();
            if (voiceoverSource != null) voiceoverSource.Stop();
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            if (splashContentGroup != null) splashContentGroup.alpha = Mathf.Lerp(startAlpha, 0f, t);
            if (bgmSource != null && bgmSource.isPlaying) bgmSource.volume = Mathf.Lerp(startBgmVol, 0f, t);
            if (voiceoverSource != null && voiceoverSource.isPlaying) voiceoverSource.volume = Mathf.Lerp(startVoVol, 0f, t);

            yield return null;
        }

        if (splashContentGroup != null) splashContentGroup.alpha = 0f;
        if (bgmSource != null) bgmSource.Stop();
        if (voiceoverSource != null) voiceoverSource.Stop();
    }

    private IEnumerator RevealTeamName()
    {
        if (teamNameGroup == null) yield break;

        RectTransform rect = teamNameText != null ? teamNameText.rectTransform : null;
        Vector2 endPos = rect != null ? rect.anchoredPosition : Vector2.zero;
        Vector2 startPos = endPos - new Vector2(0f, textSlideOffsetY);

        if (textFadeDuration <= 0.01f || skipRequested)
        {
            teamNameGroup.alpha = 1f;
            if (rect != null) rect.anchoredPosition = endPos;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < textFadeDuration)
        {
            if (skipRequested)
            {
                break;
            }

            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / textFadeDuration);
            float eased = 1f - Mathf.Pow(1f - t, 3f);

            teamNameGroup.alpha = eased;
            if (rect != null)
            {
                rect.anchoredPosition = Vector2.Lerp(startPos, endPos, eased);
            }

            yield return null;
        }

        teamNameGroup.alpha = 1f;
        if (rect != null) rect.anchoredPosition = endPos;
    }

    private IEnumerator WaitOrSkip(float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration && !skipRequested)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    private IEnumerator FadeCanvasGroup(CanvasGroup group, float from, float to, float duration)
    {
        if (group == null) yield break;

        if (duration <= 0.01f)
        {
            group.alpha = to;
            yield break;
        }

        float elapsed = 0f;
        group.alpha = from;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            group.alpha = Mathf.Lerp(from, to, t);
            yield return null;
        }
        group.alpha = to;
    }

    private static bool IsSkipPressed()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.escapeKey.wasPressedThisFrame))
            return true;
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            return true;
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            return true;
        return false;
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return);
#else
        return false;
#endif
    }
}
