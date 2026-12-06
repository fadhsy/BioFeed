using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    [Header("Referensi Tombol & Info")]
    [SerializeField] private Button newGameButton;
    [SerializeField] private Button loadGameButton;
    [SerializeField] private TextMeshProUGUI statusText;

    [Header("Background Music")]
    [SerializeField] private AudioSource bgmSource;
    [SerializeField] private AudioClip bgmClip;
    [SerializeField, Range(0f, 1f)] private float bgmVolume = 0.45f;
    [SerializeField] private float bgmFadeInDuration = 1.2f;
    [SerializeField] private bool loopBgm = true;

    [Header("Pengaturan Scene & Save")]
    [SerializeField] private string overworldSceneName = "Overworld";
    [SerializeField] private string saveFlagKey = "BioFeed_HasSaveData";
    [SerializeField] private bool disableLoadWhenNoSave = false;
    [SerializeField] private float statusMessageDuration = 2.2f;

    private Coroutine statusCoroutine;

    private void Start()
    {
        if (statusText != null)
        {
            statusText.text = string.Empty;
        }

        if (loadGameButton != null && disableLoadWhenNoSave)
        {
            loadGameButton.interactable = HasSaveData();
        }

        StartBackgroundMusic();
    }

    private void StartBackgroundMusic()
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
        bgmSource.loop = loopBgm;
        bgmSource.playOnAwake = false;
        bgmSource.spatialBlend = 0f;

        if (bgmFadeInDuration > 0.01f)
        {
            bgmSource.volume = 0f;
            bgmSource.Play();
            StartCoroutine(FadeInBgmRoutine());
        }
        else
        {
            bgmSource.volume = bgmVolume;
            bgmSource.Play();
        }
    }

    private IEnumerator FadeInBgmRoutine()
    {
        float elapsed = 0f;
        while (elapsed < bgmFadeInDuration && bgmSource != null && bgmSource.isPlaying)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / bgmFadeInDuration);
            bgmSource.volume = Mathf.Lerp(0f, bgmVolume, t);
            yield return null;
        }

        if (bgmSource != null)
        {
            bgmSource.volume = bgmVolume;
        }
    }

    public void OnNewGameClicked()
    {
        DifficultyContext.SelectedPreset = null;
        DifficultyContext.ClearReturnPosition();
        StageProgressManager.ResetAllProgress();
        PlayerPrefs.SetInt(saveFlagKey, 1);
        PlayerPrefs.Save();

        LoadOverworld();
    }

    public void OnLoadGameClicked()
    {
        if (!HasSaveData())
        {
            ShowStatusMessage("Belum ada progres tersimpan. Mulai lewat New Game!");
            return;
        }

        DifficultyContext.SelectedPreset = null;
        LoadOverworld();
    }

    private bool HasSaveData()
    {
        return PlayerPrefs.GetInt(saveFlagKey, 0) == 1;
    }

    private void LoadOverworld()
    {
        Time.timeScale = 1f;

        if (!Application.CanStreamedLevelBeLoaded(overworldSceneName))
        {
            Debug.LogWarning($"[MainMenu] Scene '{overworldSceneName}' belum terdaftar di Build Settings.");
            ShowStatusMessage($"Scene '{overworldSceneName}' belum ada di Build Settings.");
            return;
        }

        SceneManager.LoadScene(overworldSceneName);
    }

    private void ShowStatusMessage(string message)
    {
        if (statusText == null) return;

        statusText.text = message;
        if (statusCoroutine != null)
        {
            StopCoroutine(statusCoroutine);
        }
        statusCoroutine = StartCoroutine(ClearStatusRoutine());
    }

    private IEnumerator ClearStatusRoutine()
    {
        yield return new WaitForSecondsRealtime(statusMessageDuration);
        if (statusText != null)
        {
            statusText.text = string.Empty;
        }
        statusCoroutine = null;
    }
}
