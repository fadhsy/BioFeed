using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering.Universal;
using TMPro;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class CoreGameManager : MonoBehaviour
{
    public static CoreGameManager Instance { get; private set; }
    public bool IsPaused { get; private set; } = false;

    [Header("Aturan Ronde")]
    [SerializeField] private float roundDuration = 120f;
    [SerializeField] private float targetEnergy = 100f;
    [SerializeField] private int maxHealth = 3;

    [Header("Referensi UI HUD")]
    [SerializeField] private Slider energySlider;
    [SerializeField] private Image[] heartIcons;
    [SerializeField] private TextMeshProUGUI timerText;
    [SerializeField] private TextMeshProUGUI scoreText;

    [Header("Referensi UI Pause")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject pauseButton;

    [Header("Referensi UI Layar Akhir")]
    [SerializeField] private GameObject endGamePanel;
    [SerializeField] private TextMeshProUGUI resultTitleText;
    [SerializeField] private TextMeshProUGUI reportDetailText;

    [Header("Referensi Manager & Audio")]
    [SerializeField] private SpawnerManager spawnerManager;
    [SerializeField] private AudioSource bgmSource;
    [SerializeField] private AudioSource sfxSource;

    [Header("Slot Klip Suara Sistem (SFX)")]
    [SerializeField] private AudioClip energyGainClip;
    [SerializeField] private AudioClip machineDamageClip;
    [SerializeField] private AudioClip winClip;
    [SerializeField] private AudioClip loseClip;

    [Header("Efek Visual URP & Feedback")]
    [SerializeField] private Light2D reactorLight;
    [SerializeField] private Color reactorNormalColor = new Color(0.2f, 1f, 0.4f);
    [SerializeField] private Color reactorDamageColor = Color.red;
    [SerializeField] private FloatingText floatingTextPrefab;
    [SerializeField] private DigesterEnergyVisual digesterVisual;
    [SerializeField] private string overworldSceneName = "Overworld";

    private float currentEnergy = 0f;
    private float currentTime;
    private int currentHealth;
    private int currentScore = 0;
    private int organicProcessedCount = 0;
    private bool isGameOver = false;
    private bool isFlashingDamage = false;
    private Vector3 originalCameraPos;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        Time.timeScale = 1f;
        IsPaused = false;
    }

    private void Start()
    {
        if (Camera.main != null) originalCameraPos = Camera.main.transform.position;

        currentTime = roundDuration;
        currentHealth = maxHealth;
        currentEnergy = 0f;

        if (energySlider != null)
        {
            energySlider.minValue = 0f;
            energySlider.maxValue = targetEnergy;
            energySlider.value = 0f;
        }

        if (endGamePanel != null) endGamePanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(false);
        if (pauseButton != null) pauseButton.SetActive(true);

        if (digesterVisual == null) digesterVisual = FindAnyObjectByType<DigesterEnergyVisual>();
        if (digesterVisual != null) digesterVisual.SetEnergy(currentEnergy, targetEnergy);
        else if (DigesterEnergyVisual.Instance != null) DigesterEnergyVisual.Instance.SetEnergy(currentEnergy, targetEnergy);

        UpdateReactorLight();
        UpdateHUD();
        UpdateTimerUI();
    }

    private void Update()
    {
        if (!isGameOver && IsEscapePressed())
        {
            TogglePause();
        }

        if (isGameOver || IsPaused) return;

        currentTime -= Time.deltaTime;
        if (currentTime <= 0f)
        {
            currentTime = 0f;
            EndGame(false, "Waktu Habis! Target energi harian kota belum terpenuhi.");
        }

        if (bgmSource != null)
        {
            bool isCritical = (currentTime <= 30f || currentHealth == 1);
            float targetPitch = isCritical ? 1.2f : 1.0f;
            bgmSource.pitch = Mathf.Lerp(bgmSource.pitch, targetPitch, Time.deltaTime * 2f);
        }

        UpdateTimerUI();
    }

    private bool IsEscapePressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.Escape);
#else
        return false;
#endif
    }

    public void PlaySFX(AudioClip clip)
    {
        if (sfxSource != null && clip != null)
        {
            sfxSource.PlayOneShot(clip);
        }
    }

    public void ShowFloatingText(Vector3 worldPosition, string text, Color color)
    {
        if (floatingTextPrefab == null) return;
        FloatingText instance = Instantiate(floatingTextPrefab, worldPosition, Quaternion.identity);
        instance.Setup(text, color);
    }

    public void TogglePause()
    {
        if (isGameOver) return;
        if (IsPaused) ResumeGame();
        else PauseGame();
    }

    public void PauseGame()
    {
        if (isGameOver || IsPaused) return;

        IsPaused = true;
        Time.timeScale = 0f;

        if (pausePanel != null) pausePanel.SetActive(true);
        //if (pauseButton != null) pauseButton.SetActive(false);
        if (bgmSource != null) bgmSource.Pause();
    }

    public void ResumeGame()
    {
        if (!IsPaused) return;

        IsPaused = false;
        Time.timeScale = 1f;

        if (pausePanel != null) pausePanel.SetActive(false);
        if (pauseButton != null) pauseButton.SetActive(true);
        if (bgmSource != null) bgmSource.UnPause();
    }

    public void AddEnergy(float amount)
    {
        if (isGameOver || IsPaused) return;

        currentEnergy = Mathf.Clamp(currentEnergy + amount, 0f, targetEnergy);
        organicProcessedCount++;
        PlaySFX(energyGainClip);
        UpdateReactorLight();
        UpdateHUD();

        if (digesterVisual != null)
        {
            digesterVisual.SetEnergy(currentEnergy, targetEnergy);
        }
        else if (DigesterEnergyVisual.Instance != null)
        {
            DigesterEnergyVisual.Instance.SetEnergy(currentEnergy, targetEnergy);
        }

        if (currentEnergy >= targetEnergy)
        {
            EndGame(true, "Target Biogas 100% Tercapai! Kota terhindar dari pemadaman.");
        }
    }

    public void TakeDamage(int damage)
    {
        if (isGameOver || IsPaused) return;

        currentHealth = Mathf.Max(0, currentHealth - damage);
        PlaySFX(machineDamageClip);
        StartCoroutine(TriggerDamageFeedback());
        UpdateHUD();

        if (currentHealth <= 0)
        {
            EndGame(false, "Mesin Biodigester Rusak akibat terlalu banyak kontaminan!");
        }
    }

    private void UpdateReactorLight()
    {
        if (reactorLight == null || isFlashingDamage) return;

        float ratio = Mathf.Clamp01(currentEnergy / Mathf.Max(1f, targetEnergy));
        reactorLight.color = reactorNormalColor;
        reactorLight.intensity = Mathf.Lerp(0.3f, 2.2f, ratio);
    }

    private IEnumerator TriggerDamageFeedback()
    {
        isFlashingDamage = true;

        if (reactorLight != null)
        {
            reactorLight.color = reactorDamageColor;
            reactorLight.intensity = 2.5f;
        }

        // Getaran kamera ringan selama 0.25 detik
        float elapsed = 0f;
        float shakeDuration = 0.25f;
        float shakeMagnitude = 0.12f;

        while (elapsed < shakeDuration)
        {
            if (Camera.main != null && !IsPaused)
            {
                float offsetX = Random.Range(-1f, 1f) * shakeMagnitude;
                float offsetY = Random.Range(-1f, 1f) * shakeMagnitude;
                Camera.main.transform.position = originalCameraPos + new Vector3(offsetX, offsetY, 0f);
            }
            elapsed += Time.deltaTime;
            yield return null;
        }

        if (Camera.main != null) Camera.main.transform.position = originalCameraPos;

        isFlashingDamage = false;
        UpdateReactorLight();
    }

    public void ModifyScore(int amount)
    {
        if (isGameOver || IsPaused) return;

        currentScore = Mathf.Max(0, currentScore + amount);
        UpdateHUD();
    }

    private void UpdateHUD()
    {
        if (energySlider != null) energySlider.value = currentEnergy;
        if (scoreText != null) scoreText.text = currentScore.ToString("D6");

        if (heartIcons != null)
        {
            for (int i = 0; i < heartIcons.Length; i++)
            {
                if (heartIcons[i] != null)
                {
                    heartIcons[i].enabled = (i < currentHealth);
                }
            }
        }
    }

    private void UpdateTimerUI()
    {
        if (timerText == null) return;
        int minutes = Mathf.FloorToInt(currentTime / 60f);
        int seconds = Mathf.FloorToInt(currentTime % 60f);
        timerText.text = string.Format("{0:00}:{1:00}", minutes, seconds);
    }

    private void EndGame(bool isWin, string reason)
    {
        isGameOver = true;
        IsPaused = false;
        Time.timeScale = 1f;

        if (spawnerManager != null) spawnerManager.StopSpawning();
        if (bgmSource != null) bgmSource.pitch = 1.0f;
        if (pauseButton != null) pauseButton.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(false);

        PlaySFX(isWin ? winClip : loseClip);

        if (endGamePanel != null)
        {
            endGamePanel.SetActive(true);
            if (resultTitleText != null)
                resultTitleText.text = isWin ? "MISI BERHASIL!" : "OPERASI GAGAL";

            float wasteSavedKg = organicProcessedCount * 0.5f;
            int housesPowered = Mathf.FloorToInt(currentEnergy / 10f);

            if (reportDetailText != null)
            {
                reportDetailText.text = $"{reason}\n\n" +
                                        $"--- LAPORAN FASILITAS (SDGs) ---\n" +
                                        $"• Limbah Organik Terolah: {wasteSavedKg:F1} kg (SDG 12 & 13)\n" +
                                        $"• Rumah Teraliri Listrik Biogas: {housesPowered} Rumah (SDG 7)\n" +
                                        $"• Skor Akhir: {currentScore}";
            }
        }
    }

    public void RestartStage()
    {
        Time.timeScale = 1f;
        IsPaused = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // Disiapkan untuk tombol kembali ke peta lingkungan
    public void ReturnToOverworld()
    {
        Time.timeScale = 1f;
        IsPaused = false;
        if (Application.CanStreamedLevelBeLoaded(overworldSceneName))
        {
            SceneManager.LoadScene(overworldSceneName);
        }
    }
}