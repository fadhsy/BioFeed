using UnityEngine;

public enum WasteCategory
{
    Organik,    // Tujuan: Biodigester
    Anorganik,  // Tujuan: Tong Kuning
    B3,         // Tujuan: Tong Merah
    Residu      // Tujuan: Tong Abu-abu
}

public class TrashBin : MonoBehaviour
{
    [Header("Konfigurasi Kategori Tong")]
    [SerializeField] private WasteCategory acceptedCategory = WasteCategory.Anorganik;
    [SerializeField] private SpriteRenderer binRenderer;
    [SerializeField] private Color hoverTint = new Color(1.2f, 1.2f, 1.2f, 1f);
    [SerializeField] private float hoverScaleMultiplier = 1.1f;

    public WasteCategory AcceptedCategory => acceptedCategory;

    private Vector3 originalScale;
    private Color originalColor = Color.white;
    private bool isInitialized = false;

    private void Awake()
    {
        InitializeVisuals();
    }

    private void InitializeVisuals()
    {
        if (isInitialized) return;
        if (binRenderer == null) binRenderer = GetComponent<SpriteRenderer>();
        originalScale = transform.localScale;
        if (binRenderer != null) originalColor = binRenderer.color;
        isInitialized = true;
    }

    public void SetHovered(bool isHovered)
    {
        InitializeVisuals();
        transform.localScale = isHovered ? originalScale * hoverScaleMultiplier : originalScale;
        if (binRenderer != null)
        {
            binRenderer.color = isHovered ? hoverTint : originalColor;
        }
    }

    private void OnDisable()
    {
        if (isInitialized)
        {
            SetHovered(false);
        }
    }
}
