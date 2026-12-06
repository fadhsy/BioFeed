using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Mengatur HUD ringan di Overworld (total bintang, navigasi kembali ke MainMenu, dan BGM).
/// </summary>
public class OverworldHUDController : MonoBehaviour
{
    [Header("Referensi UI")]
    [SerializeField] private TextMeshProUGUI totalStarsText;
    [SerializeField] private StagePortal[] stagePortals;

    [Header("Navigasi & Audio")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";
    [SerializeField] private AudioSource bgmSource;
    [SerializeField] private AudioClip bgmClip;
    [SerializeField, Range(0f, 1f)] private float bgmVolume = 0.25f;

    private void Start()
    {
        RefreshTotalStars();
        StartBgm();
    }

    private void Update()
    {
        if (IsEscapePressed())
        {
            ReturnToMainMenu();
        }
    }

    public void RefreshTotalStars()
    {
        if (totalStarsText == null) return;

        StagePortal[] portals = stagePortals != null && stagePortals.Length > 0
            ? stagePortals
            : FindObjectsByType<StagePortal>(FindObjectsSortMode.None);

        int earned = 0;
        int maxStars = portals.Length * 3;
        for (int i = 0; i < portals.Length; i++)
        {
            if (portals[i] != null && portals[i].StagePreset != null)
            {
                earned += StageProgressManager.GetBestStars(portals[i].StagePreset);
            }
        }

        totalStarsText.text = $"{earned} / {maxStars}";
    }

    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        if (Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
        {
            SceneManager.LoadScene(mainMenuSceneName);
        }
    }

    private void StartBgm()
    {
        if (bgmClip == null) return;

        if (bgmSource == null)
        {
            bgmSource = GetComponent<AudioSource>();
            if (bgmSource == null)
            {
                bgmSource = gameObject.AddComponent<AudioSource>();
            }
        }

        bgmSource.clip = bgmClip;
        bgmSource.loop = true;
        bgmSource.playOnAwake = false;
        bgmSource.spatialBlend = 0f;
        bgmSource.volume = bgmVolume;
        if (!bgmSource.isPlaying)
        {
            bgmSource.Play();
        }
    }

    private static bool IsEscapePressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.Escape);
#else
        return false;
#endif
    }
}
