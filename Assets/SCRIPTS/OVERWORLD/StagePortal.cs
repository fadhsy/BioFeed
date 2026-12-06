using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Pintu masuk stage di Overworld. Menampilkan 3 bintang tertinggi yang diraih,
/// label stage berfont fibberish, serta prompt interaksi saat player mendekat.
/// </summary>
public class StagePortal : MonoBehaviour
{
    [Header("Konfigurasi Stage")]
    [SerializeField] private DifficultyPreset stagePreset;
    [SerializeField] private string gameplaySceneName = "CoreGameplay";
    [SerializeField] private KeyCode interactKey = KeyCode.E;

    [Header("UI Billboard & Bintang")]
    [SerializeField] private RectTransform billboardRoot;
    [SerializeField] private Image[] starImages;
    [SerializeField] private Sprite filledStarSprite;
    [SerializeField] private Sprite emptyStarSprite;
    [SerializeField] private TextMeshProUGUI stageTitleText;
    [SerializeField] private string customStageLabel;
    [SerializeField] private float bobAmplitude = 0.06f;
    [SerializeField] private float bobSpeed = 2f;

    [Header("UI Prompt & Audio")]
    [SerializeField] private GameObject promptIndicator;
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip enterPortalClip;

    public DifficultyPreset StagePreset => stagePreset;

    private bool playerInRange = false;
    private Transform cachedPlayerTransform;
    private Vector3 billboardBaseLocalPos;
    private bool hasBillboardBase = false;

    private void Awake()
    {
        if (promptIndicator != null) promptIndicator.SetActive(false);

        if (billboardRoot != null)
        {
            billboardBaseLocalPos = billboardRoot.localPosition;
            hasBillboardBase = true;
        }
    }

    private void Start()
    {
        RefreshStarDisplay();
    }

    private void OnEnable()
    {
        RefreshStarDisplay();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsPlayer(other)) return;

        playerInRange = true;
        cachedPlayerTransform = other.transform;
        if (promptIndicator != null) promptIndicator.SetActive(true);
    }

    private void OnTriggerExit(Collider other)
    {
        if (!IsPlayer(other)) return;

        playerInRange = false;
        if (cachedPlayerTransform == other.transform) cachedPlayerTransform = null;
        if (promptIndicator != null) promptIndicator.SetActive(false);
    }

    private void Update()
    {
        if (hasBillboardBase && billboardRoot != null && bobAmplitude > 0f)
        {
            float offset = Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
            billboardRoot.localPosition = billboardBaseLocalPos + new Vector3(0f, offset, 0f);
        }

        if (playerInRange && IsInteractKeyPressed())
        {
            EnterStage();
        }
    }

    public void RefreshStarDisplay()
    {
        int bestStars = StageProgressManager.GetBestStars(stagePreset);

        if (starImages != null)
        {
            for (int i = 0; i < starImages.Length; i++)
            {
                if (starImages[i] == null) continue;

                bool isEarned = i < bestStars;
                Sprite targetSprite = isEarned ? filledStarSprite : emptyStarSprite;
                if (targetSprite != null)
                {
                    starImages[i].sprite = targetSprite;
                }
                starImages[i].color = Color.white;
            }
        }

        if (stageTitleText != null)
        {
            if (!string.IsNullOrEmpty(customStageLabel))
            {
                stageTitleText.text = customStageLabel;
            }
            else if (stagePreset != null)
            {
                stageTitleText.text = stagePreset.difficultyName;
            }
        }
    }

    public void EnterStage()
    {
        if (stagePreset == null)
        {
            Debug.LogWarning($"[StagePortal] stagePreset belum diisi pada {gameObject.name}.", this);
            return;
        }

        Vector3 returnPos = cachedPlayerTransform != null ? cachedPlayerTransform.position : transform.position;
        DifficultyContext.SetReturnPosition(returnPos);
        DifficultyContext.SelectedPreset = stagePreset;

        if (sfxSource != null && enterPortalClip != null)
        {
            sfxSource.PlayOneShot(enterPortalClip);
        }

        SceneManager.LoadScene(gameplaySceneName);
    }

    private static bool IsPlayer(Collider other)
    {
        return other.CompareTag("Player") || other.GetComponent<PlayerMovement25D>() != null;
    }

    private bool IsInteractKeyPressed()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current == null) return false;
        return interactKey switch
        {
            KeyCode.E => Keyboard.current.eKey.wasPressedThisFrame,
            KeyCode.F => Keyboard.current.fKey.wasPressedThisFrame,
            KeyCode.Space => Keyboard.current.spaceKey.wasPressedThisFrame,
            KeyCode.Return => Keyboard.current.enterKey.wasPressedThisFrame,
            _ => Keyboard.current.eKey.wasPressedThisFrame,
        };
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(interactKey);
#else
        return false;
#endif
    }
}
