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
    private static readonly int GlowColorId = Shader.PropertyToID("_GlowColor");

    public static CoreGameManager Instance { get; private set; }
    public bool IsPaused { get; private set; } = false;
    public bool IsGameOver => isGameOver;
    public float CurrentBeltSpeed { get; private set; } = 2.5f;

    [Header("Sistem Difficulty & Stage")]
    [SerializeField] private DifficultyPreset defaultDifficulty;
    [SerializeField] private Animator conveyorAnimator;
    [SerializeField] private float referenceAnimBeltSpeed = 2.5f;
    [SerializeField] private Image backgroundImage;
    [SerializeField] private GameObject binAnorganikObject;
    [SerializeField] private GameObject binResiduObject;
    [SerializeField] private GameObject binB3Object;

    [Header("Aturan Ronde (Fallback jika tanpa Preset)")]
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
    [SerializeField] private PauseBlurController pauseBlurController;

    [Header("Referensi UI Layar Akhir")]
    [SerializeField] private GameObject endGamePanel;
    [SerializeField] private TextMeshProUGUI resultTitleText;
    [SerializeField] private TextMeshProUGUI reportDetailText;
    [SerializeField] private Color winTitleColor = new Color(0.2f, 0.9f, 0.35f, 1f);
    [SerializeField] private Color loseTitleColor = new Color(1f, 0.25f, 0.25f, 1f);
    [SerializeField] private bool syncResultTitleGlow = true;
    [SerializeField, Range(0f, 1f)] private float resultTitleGlowAlpha = 0.75f;
    [SerializeField] private GameObject endGameExitButton;
    [SerializeField] private GameObject endGameRestartButton;
    [SerializeField] private GameObject endGameContinueButton;
    [SerializeField] private Vector2 endGameLeftButtonPos = new Vector2(-80f, -70f);
    [SerializeField] private Vector2 endGameRightButtonPos = new Vector2(80f, -70f);

    [System.Serializable]
    private struct EndGameStarSlot
    {
        public Image starImage;
        public Sprite filledSprite;
        public Sprite emptySprite;
    }

    [Header("Sistem Bintang Layar Akhir")]
    [SerializeField] private int minScoreForStar = 1500;
    [SerializeField] private EndGameStarSlot[] endGameStarSlots;
    [SerializeField] private Sprite defaultFilledStarSprite;
    [SerializeField] private Sprite defaultEmptyStarSprite;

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
    private DifficultyPreset activeDifficulty;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else
        {
            Destroy(gameObject);
            return;
        }

        Time.timeScale = 1f;
        IsPaused = false;

        activeDifficulty = DifficultyContext.SelectedPreset != null
            ? DifficultyContext.SelectedPreset
            : defaultDifficulty;

        ApplyActiveDifficulty();
    }

    private void ApplyActiveDifficulty()
    {
        if (activeDifficulty == null)
        {
            CurrentBeltSpeed = referenceAnimBeltSpeed;
            return;
        }

        roundDuration = activeDifficulty.roundDuration;
        targetEnergy = activeDifficulty.targetEnergy;
        maxHealth = activeDifficulty.maxHealth;
        if (activeDifficulty.minScoreForBonusStar > 0)
        {
            minScoreForStar = activeDifficulty.minScoreForBonusStar;
        }
        CurrentBeltSpeed = activeDifficulty.baseBeltSpeed;

        if (backgroundImage != null && activeDifficulty.stageBackgroundSprite != null)
        {
            backgroundImage.sprite = activeDifficulty.stageBackgroundSprite;
        }

        if (bgmSource != null && activeDifficulty.stageBgm != null)
        {
            bgmSource.clip = activeDifficulty.stageBgm;
            if (!bgmSource.isPlaying) bgmSource.Play();
        }

        if (binAnorganikObject != null) binAnorganikObject.SetActive(activeDifficulty.enableAnorganikBin);
        if (binResiduObject != null) binResiduObject.SetActive(activeDifficulty.enableResiduBin);
        if (binB3Object != null) binB3Object.SetActive(activeDifficulty.enableB3Bin);

        if (spawnerManager != null)
        {
            spawnerManager.ApplyDifficulty(activeDifficulty);
        }
    }

    private void Start()
    {
        if (Camera.main != null) originalCameraPos = Camera.main.transform.position;

        if (conveyorAnimator == null)
        {
            GameObject conv = ItemInteractable.FindConveyorObject();
            if (conv != null) conveyorAnimator = conv.GetComponent<Animator>();
        }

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

        if (pauseBlurController == null) pauseBlurController = FindAnyObjectByType<PauseBlurController>();
        if (pauseBlurController != null) pauseBlurController.ResetImmediate();

        if (digesterVisual == null) digesterVisual = FindAnyObjectByType<DigesterEnergyVisual>();
        if (digesterVisual != null) digesterVisual.SetEnergy(currentEnergy, targetEnergy);
        else if (DigesterEnergyVisual.Instance != null) DigesterEnergyVisual.Instance.SetEnergy(currentEnergy, targetEnergy);

        UpdateBeltSpeedAndAnimation();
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

        UpdateBeltSpeedAndAnimation();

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

    private void UpdateBeltSpeedAndAnimation()
    {
        if (activeDifficulty != null)
        {
            float energyProgress = Mathf.Clamp01(currentEnergy / Mathf.Max(1f, targetEnergy));
            CurrentBeltSpeed = Mathf.Lerp(activeDifficulty.baseBeltSpeed, activeDifficulty.maxBeltSpeed, energyProgress);
        }
        else if (spawnerManager != null)
        {
            CurrentBeltSpeed = SpawnerManager.GlobalConveyorSpeed;
        }

        if (conveyorAnimator != null && referenceAnimBeltSpeed > 0f)
        {
            conveyorAnimator.speed = CurrentBeltSpeed / referenceAnimBeltSpeed;
        }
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
        if (pauseBlurController != null) pauseBlurController.SetBlurActive(true);
        //if (pauseButton != null) pauseButton.SetActive(false);
        if (bgmSource != null) bgmSource.Pause();
    }

    public void ResumeGame()
    {
        if (!IsPaused) return;

        IsPaused = false;
        Time.timeScale = 1f;

        if (pausePanel != null) pausePanel.SetActive(false);
        if (pauseBlurController != null) pauseBlurController.SetBlurActive(false);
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
        if (isGameOver) return;

        isGameOver = true;
        IsPaused = false;
        Time.timeScale = 1f;
        CurrentBeltSpeed = 0f;

        if (conveyorAnimator != null) conveyorAnimator.speed = 0f;
        if (spawnerManager != null) spawnerManager.StopSpawning();
        if (bgmSource != null)
        {
            bgmSource.pitch = 1.0f;
            bgmSource.Stop();
        }
        if (pauseButton != null) pauseButton.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(false);
        if (pauseBlurController != null) pauseBlurController.SetBlurActive(endGamePanel != null);

        PlaySFX(isWin ? winClip : loseClip);

        if (isWin && activeDifficulty != null)
        {
            StageProgressManager.SaveStageResult(activeDifficulty, CalculateEarnedStars(true));
        }

        if (endGamePanel != null)
        {
            endGamePanel.SetActive(true);
            if (resultTitleText != null)
            {
                Color titleColor = isWin ? winTitleColor : loseTitleColor;
                resultTitleText.text = isWin ? "MISI BERHASIL!" : "OPERASI GAGAL";
                resultTitleText.color = titleColor;
                ApplyResultTitleGlow(titleColor);
            }

            UpdateEndGameStars(isWin);

            if (isWin)
            {
                ConfigureEndGameButton(endGameRestartButton, true, endGameLeftButtonPos);
                ConfigureEndGameButton(endGameContinueButton, true, endGameRightButtonPos);
                ConfigureEndGameButton(endGameExitButton, false, endGameLeftButtonPos);
            }
            else
            {
                ConfigureEndGameButton(endGameExitButton, true, endGameLeftButtonPos);
                ConfigureEndGameButton(endGameRestartButton, true, endGameRightButtonPos);
                ConfigureEndGameButton(endGameContinueButton, false, endGameRightButtonPos);
            }

            if (reportDetailText != null)
            {
                reportDetailText.text = BuildReportDetailText(isWin);
            }
        }
    }

    private string BuildReportDetailText(bool isWin)
    {
        int earnedStars = CalculateEarnedStars(isWin);
        bool hasEnergyTarget = isWin && currentEnergy >= targetEnergy;
        bool hasScoreBonus = isWin && currentScore >= minScoreForStar;
        bool hasFullHealth = isWin && currentHealth >= maxHealth;

        return $"Bintang Diperoleh: {earnedStars}/3\n" +
               $"- Target Energi ({Mathf.RoundToInt(currentEnergy)}/{Mathf.RoundToInt(targetEnergy)}): {FormatConditionStatus(hasEnergyTarget, "+1 Bintang", "Gagal")}\n" +
               $"- Skor Minimal ({currentScore}/{minScoreForStar}): {FormatConditionStatus(hasScoreBonus, "+1 Bintang", "Belum")}\n" +
               $"- Health Point Utuh ({currentHealth}/{maxHealth}): {FormatConditionStatus(hasFullHealth, "+1 Bintang", "Belum")}";
    }

    private static string FormatConditionStatus(bool achieved, string passLabel, string failLabel)
    {
        return achieved
            ? $"<color=#1B7A2F>[{passLabel}]</color>"
            : $"<color=#A82424>[{failLabel}]</color>";
    }

    private int CalculateEarnedStars(bool isWin)
    {
        if (!isWin) return 0;

        int stars = 1; // Bintang dasar karena menang
        if (currentScore >= minScoreForStar) stars++;
        if (currentHealth >= maxHealth) stars++;
        return Mathf.Clamp(stars, 0, 3);
    }

    private void UpdateEndGameStars(bool isWin)
    {
        if (endGameStarSlots == null) return;

        int earnedStars = CalculateEarnedStars(isWin);
        for (int i = 0; i < endGameStarSlots.Length; i++)
        {
            EndGameStarSlot slot = endGameStarSlots[i];
            if (slot.starImage == null) continue;

            bool isFilled = i < earnedStars;
            Sprite targetSprite = isFilled
                ? (slot.filledSprite != null ? slot.filledSprite : defaultFilledStarSprite)
                : (slot.emptySprite != null ? slot.emptySprite : defaultEmptyStarSprite);

            if (targetSprite != null)
            {
                slot.starImage.sprite = targetSprite;
            }

            slot.starImage.color = Color.white;
        }
    }

    private void ApplyResultTitleGlow(Color titleColor)
    {
        if (!syncResultTitleGlow || resultTitleText == null) return;

        Material titleMat = resultTitleText.fontMaterial;
        if (titleMat == null) return;

        titleMat.EnableKeyword("GLOW_ON");
        if (titleMat.HasProperty(GlowColorId))
        {
            Color glowColor = titleColor;
            glowColor.a = resultTitleGlowAlpha;
            titleMat.SetColor(GlowColorId, glowColor);
        }
    }

    private static void ConfigureEndGameButton(GameObject buttonObj, bool isActive, Vector2 anchoredPos)
    {
        if (buttonObj == null) return;

        buttonObj.SetActive(isActive);
        if (isActive && buttonObj.TryGetComponent<RectTransform>(out RectTransform rect))
        {
            rect.anchoredPosition = anchoredPos;
        }
    }

    public void RestartStage()
    {
        Time.timeScale = 1f;
        IsPaused = false;
        if (pauseBlurController != null) pauseBlurController.ResetImmediate();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // Disiapkan untuk tombol kembali ke peta lingkungan
    public void ReturnToOverworld()
    {
        Time.timeScale = 1f;
        IsPaused = false;
        if (pauseBlurController != null) pauseBlurController.ResetImmediate();
        if (Application.CanStreamedLevelBeLoaded(overworldSceneName))
        {
            SceneManager.LoadScene(overworldSceneName);
        }
    }
}