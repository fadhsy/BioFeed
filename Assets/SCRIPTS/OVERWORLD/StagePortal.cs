using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Pintu masuk stage di Overworld. Mengatur DifficultyPreset aktif sebelum memuat scene gameplay.
/// </summary>
public class StagePortal : MonoBehaviour
{
    [Header("Konfigurasi Stage")]
    [SerializeField] private DifficultyPreset stagePreset;
    [SerializeField] private string gameplaySceneName = "CoreGameplay";
    [SerializeField] private KeyCode interactKey = KeyCode.E;

    [Header("UI Prompt (Opsional)")]
    [SerializeField] private GameObject promptIndicator;

    private bool playerInRange = false;

    private void Awake()
    {
        if (promptIndicator != null) promptIndicator.SetActive(false);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsPlayer(other)) return;
        playerInRange = true;
        if (promptIndicator != null) promptIndicator.SetActive(true);
    }

    private void OnTriggerExit(Collider other)
    {
        if (!IsPlayer(other)) return;
        playerInRange = false;
        if (promptIndicator != null) promptIndicator.SetActive(false);
    }

    private void Update()
    {
        if (playerInRange && IsInteractKeyPressed())
        {
            EnterStage();
        }
    }

    public void EnterStage()
    {
        if (stagePreset == null)
        {
            Debug.LogWarning($"[StagePortal] stagePreset belum diisi pada {gameObject.name}.", this);
            return;
        }

        DifficultyContext.SelectedPreset = stagePreset;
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
