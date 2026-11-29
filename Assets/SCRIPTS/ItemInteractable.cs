using UnityEngine;
using UnityEngine.EventSystems;

public enum ItemCategory
{
    Organic,        // Sisa sayur, kulit buah, nasi, tulang ikan (penalti jika dibuang)
    RubberBand,     // Karet gelang / tali rafia (langsung drag)
    WetTissue,      // Tisu bekas / kertas minyak (2x tap lalu drag)
    Skewer          // Tusuk sate / tusuk gigi (hold 0.35s lalu drag)
}

[RequireComponent(typeof(ItemMovement))]
public class ItemInteractable : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [Header("Konfigurasi Jenis Sampah")]
    public ItemCategory category;
    public int scoreValue = 100;

    [Header("Parameter Interaksi & Jarak Aman (Skala 1x1)")]
    [SerializeField] private float holdDurationRequired = 0.35f;
    [SerializeField] private LayerMask trashBinLayer;
    [SerializeField] private float itemHalfSize = 0.5f;
    [SerializeField] private float minItemDistance = 1.15f;

    [Header("Slot Efek Suara (SFX)")]
    [SerializeField] private AudioClip interactClip;    // Suara saat tap tisu / pegang tusuk sate
    [SerializeField] private AudioClip validDropClip;   // Suara saat kontaminan masuk tong sampah
    [SerializeField] private AudioClip penaltyDropClip; // Suara saat organik terbuang (penalti)

    private ItemMovement itemMovement;
    private SpriteRenderer spriteRenderer;
    private Camera mainCam;

    private int tapCount = 0;
    private float holdTimer = 0f;
    private bool isHolding = false;
    private bool isDragging = false;
    private bool isReadyToDrag = false;

    private Vector3 originalScale;
    private Color originalColor;
    private int defaultSortingOrder = 5;

    private float minConveyorX = -8.5f;
    private float maxConveyorX = 2.5f;
    private float minConveyorY = -2.94f;
    private float maxConveyorY = -2.19f;
    private bool hasConveyorBounds = false;

    private static GameObject cachedConveyorObj;

    private void Awake()
    {
        itemMovement = GetComponent<ItemMovement>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        mainCam = Camera.main;
        originalScale = transform.localScale;
        if (spriteRenderer != null) originalColor = spriteRenderer.color;

        if (category == ItemCategory.Organic || category == ItemCategory.RubberBand)
        {
            isReadyToDrag = true;
        }

        CalculateConveyorBounds();
    }

    public static GameObject FindConveyorObject()
    {
        if (cachedConveyorObj != null) return cachedConveyorObj;

        // 1. Cari dengan nama tepat "conveyor"
        GameObject obj = GameObject.Find("conveyor");
        if (obj != null) { cachedConveyorObj = obj; return obj; }

        // 2. Cari dengan nama "conveyor (1)" (jika Unity otomatis menambahkan angka duplikasi)
        obj = GameObject.Find("conveyor (1)");
        if (obj != null) { cachedConveyorObj = obj; return obj; }

        // 3. Cari dari root GameObject di scene aktif
        UnityEngine.SceneManagement.Scene activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (activeScene.isLoaded)
        {
            foreach (GameObject root in activeScene.GetRootGameObjects())
            {
                if (root.name.IndexOf("conveyor", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    cachedConveyorObj = root;
                    return root;
                }
            }
        }

        // 4. Cari dari semua Collider2D di scene yang mengandung kata "conveyor"
        Collider2D[] allColliders = FindObjectsByType<Collider2D>(FindObjectsSortMode.None);
        foreach (Collider2D col in allColliders)
        {
            if (col.gameObject.name.IndexOf("conveyor", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                cachedConveyorObj = col.gameObject;
                return col.gameObject;
            }
        }

        return null;
    }

    private void CalculateConveyorBounds()
    {
        GameObject conveyorObj = FindConveyorObject();
        if (conveyorObj != null)
        {
            // Prioritaskan BoxCollider2D agar area drop hanya pada permukaan sabuk
            Collider2D convCollider = conveyorObj.GetComponent<Collider2D>();
            Renderer convRenderer = conveyorObj.GetComponent<Renderer>();

            Bounds bounds;
            if (convCollider != null) bounds = convCollider.bounds;
            else if (convRenderer != null) bounds = convRenderer.bounds;
            else bounds = new Bounds(conveyorObj.transform.position, new Vector3(16f, 1.8f, 0f));

            minConveyorX = Mathf.Max(bounds.min.x + itemHalfSize, -8.5f);
            maxConveyorX = bounds.max.x - itemHalfSize;
            minConveyorY = bounds.min.y + itemHalfSize;
            maxConveyorY = bounds.max.y - itemHalfSize;

            if (minConveyorY > maxConveyorY)
            {
                float centerY = bounds.center.y;
                minConveyorY = centerY;
                maxConveyorY = centerY;
            }

            hasConveyorBounds = true;
        }
        else
        {
            // Fallback aman jika conveyor belum ditemukan
            minConveyorX = -8.5f;
            maxConveyorX = 2.5f;
            minConveyorY = -2.94f;
            maxConveyorY = -2.19f;
            hasConveyorBounds = true;
        }
    }

    private void Start()
    {
        if (spriteRenderer != null)
        {
            defaultSortingOrder = spriteRenderer.sortingOrder;
        }
    }

    private void Update()
    {
        if (CoreGameManager.Instance != null && CoreGameManager.Instance.IsPaused)
        {
            if (isDragging)
            {
                isDragging = false;
                SnapToNearestConveyorSlot2D();

                if (CursorManager.Instance != null)
                    CursorManager.Instance.SetNormalCursor();
                if (CharacterAnimationController.Instance != null)
                    CharacterAnimationController.Instance.SetInteracting(false);
            }
            isHolding = false;
            return;
        }

        // Petunjuk visual: Tisu bergetar ringan setelah tap ke-1 sebagai tanda sudah setengah terlepas
        if (category == ItemCategory.WetTissue && tapCount == 1 && !isReadyToDrag)
        {
            float wiggleAngle = Mathf.Sin(Time.time * 35f) * 8f;
            transform.rotation = Quaternion.Euler(0f, 0f, wiggleAngle);
        }

        // Petunjuk visual & progres Hold untuk Tusuk Sate
        if (category == ItemCategory.Skewer && isHolding && !isReadyToDrag)
        {
            holdTimer += Time.deltaTime;
            float progress = Mathf.Clamp01(holdTimer / holdDurationRequired);
            transform.localScale = Vector3.Lerp(originalScale, originalScale * 1.18f, progress);
            if (spriteRenderer != null)
            {
                spriteRenderer.color = Color.Lerp(originalColor, Color.yellow, progress * 0.6f);
            }

            if (holdTimer >= holdDurationRequired)
            {
                isReadyToDrag = true;
                if (spriteRenderer != null) spriteRenderer.color = originalColor;
                StartDragging();
            }
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (CoreGameManager.Instance != null && CoreGameManager.Instance.IsPaused) return;

        if (category == ItemCategory.WetTissue && !isReadyToDrag)
        {
            tapCount++;
            if (CoreGameManager.Instance != null) CoreGameManager.Instance.PlaySFX(interactClip);

            if (tapCount == 1)
            {
                transform.localScale = originalScale * 1.12f;
                if (spriteRenderer != null) spriteRenderer.color = Color.Lerp(originalColor, Color.cyan, 0.35f);
            }
            else if (tapCount >= 2)
            {
                isReadyToDrag = true;
                transform.rotation = Quaternion.identity;
                if (spriteRenderer != null) spriteRenderer.color = originalColor;
                StartDragging();
            }
        }
        else if (category == ItemCategory.Skewer && !isReadyToDrag)
        {
            isHolding = true;
            holdTimer = 0f;
            if (CoreGameManager.Instance != null) CoreGameManager.Instance.PlaySFX(interactClip);

            if (CharacterAnimationController.Instance != null)
                CharacterAnimationController.Instance.SetInteracting(true);
        }
        else if (isReadyToDrag)
        {
            StartDragging();
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (CoreGameManager.Instance != null && CoreGameManager.Instance.IsPaused) return;
        if (!isReadyToDrag || !isDragging) return;

        if (mainCam == null) mainCam = Camera.main;
        if (mainCam == null) return;

        Vector3 worldPos = mainCam.ScreenToWorldPoint(eventData.position);
        worldPos.z = 0f;
        transform.position = worldPos;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        isHolding = false;
        holdTimer = 0f;

        if (CharacterAnimationController.Instance != null)
            CharacterAnimationController.Instance.SetInteracting(false);

        if (CoreGameManager.Instance != null && CoreGameManager.Instance.IsPaused) return;

        if (!isReadyToDrag)
        {
            if (category == ItemCategory.Skewer)
            {
                transform.localScale = originalScale;
                if (spriteRenderer != null) spriteRenderer.color = originalColor;
            }
            return;
        }

        isDragging = false;

        if (CursorManager.Instance != null)
            CursorManager.Instance.SetNormalCursor();

        Collider2D hitTrashBin = Physics2D.OverlapCircle(transform.position, 0.35f, trashBinLayer);

        if (hitTrashBin != null)
        {
            HandleDroppedInTrashBin();
        }
        else
        {
            SnapToNearestConveyorSlot2D();
        }
    }

    private void StartDragging()
    {
        isDragging = true;
        itemMovement.isBeingDragged = true;
        transform.localScale = originalScale * 1.2f;
        if (spriteRenderer != null) spriteRenderer.sortingOrder = 30;

        if (CursorManager.Instance != null)
            CursorManager.Instance.SetDragCursor();

        if (CharacterAnimationController.Instance != null)
            CharacterAnimationController.Instance.SetInteracting(true);
    }

    private void SnapToNearestConveyorSlot2D()
    {
        if (!hasConveyorBounds)
        {
            CalculateConveyorBounds();
        }

        // 1. Selalu batasi koordinat ke dalam area aman conveyor (Drop di luar conveyor otomatis masuk ke conveyor)
        float clampedX = Mathf.Clamp(transform.position.x, minConveyorX, maxConveyorX);
        float clampedY = Mathf.Clamp(transform.position.y, minConveyorY, maxConveyorY);
        Vector2 clampedTarget = new Vector2(clampedX, clampedY);

        // 2. Cari slot aman pada conveyor yang tidak tumpang tindih dengan item lain
        Vector2 safePos = FindNearestSafeConveyorPosition(clampedTarget);

        transform.position = new Vector3(safePos.x, safePos.y, 0f);
        transform.localScale = originalScale;
        if (spriteRenderer != null) spriteRenderer.sortingOrder = defaultSortingOrder;

        itemMovement.isBeingDragged = false;
    }

    private Vector2 FindNearestSafeConveyorPosition(Vector2 targetPos)
    {
        ItemInteractable[] allItems = FindObjectsByType<ItemInteractable>(FindObjectsSortMode.None);

        // Jika posisi target langsung bebas tanpa tumpang tindih, pakai langsung
        if (IsPositionFree2D(targetPos, allItems, minItemDistance))
        {
            return targetPos;
        }

        // Jalur Y pada belt yang akan diuji
        float centerY = (minConveyorY + maxConveyorY) * 0.5f;
        float[] yLanes;
        if (Mathf.Approximately(minConveyorY, maxConveyorY))
        {
            yLanes = new float[] { minConveyorY };
        }
        else
        {
            yLanes = new float[] { targetPos.y, centerY, minConveyorY, maxConveyorY };
        }

        Vector2 bestCandidate = targetPos;
        float maxMinDistance = -1f;

        // Cari slot kosong di sepanjang sabuk conveyor (meluas ke kiri & kanan dari targetPos)
        float stepSize = 0.2f;
        float maxSearchRange = Mathf.Max(targetPos.x - minConveyorX, maxConveyorX - targetPos.x);
        int steps = Mathf.CeilToInt(maxSearchRange / stepSize);

        for (int i = 1; i <= steps; i++)
        {
            float offset = i * stepSize;

            // Prioritaskan ke kiri (arah hulu/awal conveyor)
            float candLeftX = targetPos.x - offset;
            if (candLeftX >= minConveyorX)
            {
                for (int l = 0; l < yLanes.Length; l++)
                {
                    Vector2 candidate = new Vector2(candLeftX, yLanes[l]);
                    float dist = GetMinDistanceToOthers(candidate, allItems);
                    if (dist >= minItemDistance)
                    {
                        return candidate;
                    }
                    if (dist > maxMinDistance)
                    {
                        maxMinDistance = dist;
                        bestCandidate = candidate;
                    }
                }
            }

            // Coba ke kanan (arah hilir conveyor)
            float candRightX = targetPos.x + offset;
            if (candRightX <= maxConveyorX)
            {
                for (int l = 0; l < yLanes.Length; l++)
                {
                    Vector2 candidate = new Vector2(candRightX, yLanes[l]);
                    float dist = GetMinDistanceToOthers(candidate, allItems);
                    if (dist >= minItemDistance)
                    {
                        return candidate;
                    }
                    if (dist > maxMinDistance)
                    {
                        maxMinDistance = dist;
                        bestCandidate = candidate;
                    }
                }
            }
        }

        // Jika semua titik memiliki jarak < minItemDistance (conveyor sangat penuh),
        // gunakan posisi terbaik dengan celah paling luas (jarak terjauh dari item lain)
        return bestCandidate;
    }

    private bool IsPositionFree2D(Vector2 candidate, ItemInteractable[] allItems, float requiredDistance)
    {
        return GetMinDistanceToOthers(candidate, allItems) >= requiredDistance;
    }

    private float GetMinDistanceToOthers(Vector2 candidate, ItemInteractable[] allItems)
    {
        float minDst = float.MaxValue;
        for (int i = 0; i < allItems.Length; i++)
        {
            ItemInteractable other = allItems[i];
            if (other == null || other == this) continue;
            if (other.itemMovement != null && other.itemMovement.isBeingDragged) continue;

            float dst = Vector2.Distance(other.transform.position, candidate);
            if (dst < minDst)
            {
                minDst = dst;
            }
        }
        return minDst;
    }

    private void HandleDroppedInTrashBin()
    {
        if (CoreGameManager.Instance != null)
        {
            if (category == ItemCategory.Organic)
            {
                CoreGameManager.Instance.ModifyScore(-scoreValue);
                CoreGameManager.Instance.PlaySFX(penaltyDropClip);
                CoreGameManager.Instance.ShowFloatingText(transform.position, "-" + scoreValue, Color.red);
            }
            else
            {
                CoreGameManager.Instance.ModifyScore(scoreValue);
                CoreGameManager.Instance.PlaySFX(validDropClip);
                CoreGameManager.Instance.ShowFloatingText(transform.position, "+" + scoreValue, Color.green);
            }
        }

        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (isDragging || isHolding)
        {
            if (CursorManager.Instance != null)
                CursorManager.Instance.SetNormalCursor();
            if (CharacterAnimationController.Instance != null)
                CharacterAnimationController.Instance.SetInteracting(false);
        }
    }
}