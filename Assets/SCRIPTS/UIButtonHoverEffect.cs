using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Memberikan efek hover (skala membesar & tint warna) pada tombol UI, selaras dengan feedback hover pada TrashBin.
/// Tetap berjalan lancar saat Time.timeScale = 0 (pause / endgame).
/// </summary>
public class UIButtonHoverEffect : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerDownHandler,
    IPointerUpHandler
{
    [Header("Pengaturan Efek Hover")]
    [SerializeField] private Graphic targetGraphic;
    [SerializeField] private float hoverScaleMultiplier = 1.1f;
    [SerializeField] private float pressScaleMultiplier = 0.96f;
    [SerializeField] private Color hoverTint = new Color(1f, 0.95f, 0.78f, 1f);
    [SerializeField] private float transitionSpeed = 16f;

    private Button button;
    private Vector3 originalScale;
    private Color originalColor = Color.white;
    private bool isInitialized = false;
    private bool isHovered = false;
    private bool isPressed = false;

    private void Awake()
    {
        Initialize();
    }

    private void Initialize()
    {
        if (isInitialized) return;

        button = GetComponent<Button>();
        if (targetGraphic == null) targetGraphic = GetComponent<Graphic>();

        originalScale = transform.localScale;
        if (targetGraphic != null) originalColor = targetGraphic.color;

        isInitialized = true;
    }

    private void Update()
    {
        if (!isInitialized) return;

        bool activeHover = isHovered && (button == null || button.interactable);
        float targetMultiplier = 1f;
        if (activeHover)
        {
            targetMultiplier = isPressed ? pressScaleMultiplier : hoverScaleMultiplier;
        }

        Vector3 targetScale = originalScale * targetMultiplier;
        Color targetColor = activeHover ? hoverTint : originalColor;

        float step = transitionSpeed * Time.unscaledDeltaTime;
        transform.localScale = Vector3.Lerp(transform.localScale, targetScale, step);

        if (targetGraphic != null)
        {
            targetGraphic.color = Color.Lerp(targetGraphic.color, targetColor, step);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        Initialize();
        isHovered = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        isPressed = false;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        Initialize();
        isPressed = true;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        isPressed = false;
    }

    private void OnDisable()
    {
        isHovered = false;
        isPressed = false;

        if (isInitialized)
        {
            transform.localScale = originalScale;
            if (targetGraphic != null) targetGraphic.color = originalColor;
        }
    }
}
