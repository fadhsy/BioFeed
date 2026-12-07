using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

public enum InteractionType
{
    DirectDrag,      // Langsung tarik (Karet, botol, kaleng, sisa makanan)
    DoubleTap,       // 2x tap lalu tarik (Tisu basah, kertas berminyak)
    Hold,            // Tahan 0.35s lalu tarik (Tusuk sate, bohlam pecah)
    SwipeSplit,      // Gesek untuk membelah jadi 2 prefab baru (Mixed Bundle)
    SlipperyGrip,    // Licin: genggaman terlepas otomatis jika durasi habis
    CountdownHazard  // Berbahaya: timer singkat di sabuk, meledak jika telat dibuang
}

[RequireComponent(typeof(ItemMovement))]
public class ItemInteractable : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [Header("Konfigurasi Jenis & Interaksi Sampah")]
    public WasteCategory wasteCategory = WasteCategory.Organik;
    public InteractionType interactionType = InteractionType.DirectDrag;
    public int scoreValue = 100;

    [Header("Parameter Interaksi & Jarak Aman (Skala 1x1)")]
    [SerializeField] private float holdDurationRequired = 0.35f;
    [SerializeField] private LayerMask trashBinLayer;
    [SerializeField] private float dropDetectRadius = 0.4f;
    [SerializeField] private float itemHalfSize = 0.5f;
    [SerializeField] private float minItemDistance = 1.15f;

    [Header("Mekanik 1: Swipe / Belah (SwipeSplit)")]
    [SerializeField] private GameObject splitPrefabA;
    [SerializeField] private GameObject splitPrefabB;
    [SerializeField] private float swipeThresholdDistance = 60f;
    [SerializeField] private float splitHorizontalSpread = 0.6f;

    [Header("Mekanik 2: Genggaman Terbatas (SlipperyGrip)")]
    [SerializeField] private float maxGripDuration = 0.75f;

    [Header("Mekanik 3: Target Prioritas (CountdownHazard)")]
    [SerializeField] private float hazardDuration = 3.8f;
    [SerializeField] private int explosionDamage = 1;

    [Header("Variasi Sprite Interaksi (Opsional)")]
    [SerializeField] private Sprite normalSprite;
    [SerializeField] private Sprite holdingSprite;
    [SerializeField] private Sprite readySprite;
    [SerializeField] private Sprite hazardWarningSprite;

    [Header("Slot Efek Suara (SFX)")]
    [SerializeField] private AudioClip interactClip;    // Suara saat tap / hold / swipe / licin
    [SerializeField] private AudioClip validDropClip;   // Suara saat kontaminan masuk tong sampah sesuai
    [SerializeField] private AudioClip penaltyDropClip; // Suara saat salah tong / organik terbuang

    [Header("Animasi Masuk Tong / Digester")]
    [SerializeField] private float consumeShrinkDuration = 0.2f;
    [SerializeField, Range(0f, 1f)] private float consumePullFactor = 0.85f;

    public bool IsConsumed { get; private set; } = false;

    private ItemMovement itemMovement;
    private SpriteRenderer spriteRenderer;
    private Camera mainCam;

    private int tapCount = 0;
    private float holdTimer = 0f;
    private bool isHolding = false;
    private bool isDragging = false;
    private bool isReadyToDrag = false;

    private bool isSwiping = false;
    private float swipeAccumulatedDistance = 0f;
    private Vector2 lastPointerScreenPos;

    private float gripTimer = 0f;
    private float hazardTimer = 0f;

    private Vector3 originalScale;
    private Color originalColor = Color.white;
    private int defaultSortingOrder = 5;

    private float minConveyorX = -8.5f;
    private float maxConveyorX = 2.5f;
    private float minConveyorY = -2.94f;
    private float maxConveyorY = -2.19f;
    private bool hasConveyorBounds = false;

    private TrashBin currentHoveredBin;
    private static GameObject cachedConveyorObj;

    public void MarkConsumed()
    {
        IsConsumed = true;
    }

    private void Awake()
    {
        itemMovement = GetComponent<ItemMovement>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        mainCam = Camera.main;
        originalScale = transform.localScale;
        if (spriteRenderer != null)
        {
            originalColor = spriteRenderer.color;
            defaultSortingOrder = spriteRenderer.sortingOrder;
            if (normalSprite == null) normalSprite = spriteRenderer.sprite;
            else ApplySprite(normalSprite);
        }

        if (interactionType == InteractionType.DirectDrag ||
            interactionType == InteractionType.SlipperyGrip ||
            interactionType == InteractionType.CountdownHazard)
        {
            isReadyToDrag = true;
        }

        hazardTimer = hazardDuration;
        CalculateConveyorBounds();
    }

    public static GameObject FindConveyorObject()
    {
        if (cachedConveyorObj != null) return cachedConveyorObj;

        // 1. Cari dengan nama tepat "conveyor"
        GameObject obj = GameObject.Find("conveyor");
        if (obj != null) { cachedConveyorObj = obj; return obj; }

        // 2. Cari dengan nama "conveyor (1)"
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

    private bool IsInteractionBlocked()
    {
        if (IsConsumed) return true;
        if (CoreGameManager.Instance != null && (CoreGameManager.Instance.IsPaused || CoreGameManager.Instance.IsGameOver))
        {
            return true;
        }
        return false;
    }

    private void Update()
    {
        if (IsConsumed) return;

        if (CoreGameManager.Instance != null && (CoreGameManager.Instance.IsPaused || CoreGameManager.Instance.IsGameOver))
        {
            if (isDragging)
            {
                isDragging = false;
                ClearBinHover();
                SnapToNearestConveyorSlot2D();
                ResetDragVisualAndControllers();
            }
            isHolding = false;
            isSwiping = false;
            return;
        }

        // Petunjuk visual: DoubleTap bergetar ringan setelah tap ke-1 sebagai tanda sudah setengah terlepas
        if (interactionType == InteractionType.DoubleTap && tapCount == 1 && !isReadyToDrag)
        {
            float wiggleAngle = Mathf.Sin(Time.time * 35f) * 8f;
            transform.rotation = Quaternion.Euler(0f, 0f, wiggleAngle);
        }

        // Petunjuk visual & progres Hold
        if (interactionType == InteractionType.Hold && isHolding && !isReadyToDrag)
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
                ApplySprite(readySprite != null ? readySprite : holdingSprite);
                StartDragging();
            }
        }

        // Mekanik Genggaman Terbatas (SlipperyGrip): hitung durasi genggaman saat sedang di-drag
        if (interactionType == InteractionType.SlipperyGrip && isDragging)
        {
            UpdateSlipperyGrip();
        }

        // Mekanik Target Prioritas (CountdownHazard): hitung mundur bahaya ledakan di sabuk
        if (interactionType == InteractionType.CountdownHazard)
        {
            UpdateCountdownHazard();
        }
    }

    private void UpdateSlipperyGrip()
    {
        gripTimer -= Time.deltaTime;
        float ratioRemaining = Mathf.Clamp01(gripTimer / Mathf.Max(0.01f, maxGripDuration));

        if (ratioRemaining < 0.45f)
        {
            float wobbleAngle = Mathf.Sin(Time.time * 45f) * 10f;
            transform.rotation = Quaternion.Euler(0f, 0f, wobbleAngle);
            if (spriteRenderer != null)
            {
                spriteRenderer.color = Color.Lerp(originalColor, new Color(1f, 0.7f, 0.2f), 1f - (ratioRemaining / 0.45f));
            }
        }

        if (gripTimer <= 0f)
        {
            ForceReleaseSlipperyGrip();
        }
    }

    private void ForceReleaseSlipperyGrip()
    {
        isDragging = false;
        ClearBinHover();
        ResetDragVisualAndControllers();
        SnapToNearestConveyorSlot2D();

        if (CoreGameManager.Instance != null)
        {
            CoreGameManager.Instance.PlaySFX(interactClip);
            CoreGameManager.Instance.ShowFloatingText(transform.position, "Licin!", new Color(1f, 0.65f, 0f));
        }
    }

    private void UpdateCountdownHazard()
    {
        hazardTimer -= Time.deltaTime;
        float urgency = 1f - Mathf.Clamp01(hazardTimer / Mathf.Max(0.1f, hazardDuration));
        float blinkSpeed = Mathf.Lerp(5f, 18f, urgency);
        float flash = Mathf.PingPong(Time.time * blinkSpeed, 1f);

        if (isDragging)
        {
            ApplySprite(holdingSprite != null ? holdingSprite : (readySprite != null ? readySprite : normalSprite));
            if (spriteRenderer != null)
            {
                spriteRenderer.color = Color.Lerp(originalColor, Color.red, flash * 0.35f * urgency);
            }
        }
        else
        {
            if (hazardWarningSprite != null && urgency >= 0.3f)
            {
                ApplySprite(flash >= 0.5f ? hazardWarningSprite : normalSprite);
            }
            else
            {
                ApplySprite(normalSprite);
            }

            if (spriteRenderer != null)
            {
                spriteRenderer.color = Color.Lerp(originalColor, Color.red, flash * (0.5f + 0.5f * urgency));
            }

            transform.localScale = originalScale * (1f + flash * 0.1f * urgency);
        }

        if (hazardTimer <= 0f)
        {
            TriggerHazardExplosion();
        }
    }

    private void TriggerHazardExplosion()
    {
        if (IsConsumed) return;
        MarkConsumed();

        isDragging = false;
        isHolding = false;
        ClearBinHover();
        ResetDragVisualAndControllers();

        if (CoreGameManager.Instance != null)
        {
            CoreGameManager.Instance.TakeDamage(explosionDamage);
            CoreGameManager.Instance.ShowFloatingText(transform.position, "MELEDAK!", Color.red);
        }

        Destroy(gameObject);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (IsInteractionBlocked()) return;

        if (interactionType == InteractionType.SwipeSplit)
        {
            isSwiping = true;
            swipeAccumulatedDistance = 0f;
            lastPointerScreenPos = eventData.position;
            if (CoreGameManager.Instance != null) CoreGameManager.Instance.PlaySFX(interactClip);

            if (CharacterAnimationController.Instance != null)
                CharacterAnimationController.Instance.SetInteracting(true);
            return;
        }

        if (interactionType == InteractionType.DoubleTap && !isReadyToDrag)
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
        else if (interactionType == InteractionType.Hold && !isReadyToDrag)
        {
            isHolding = true;
            holdTimer = 0f;
            ApplySprite(holdingSprite);
            if (CoreGameManager.Instance != null) CoreGameManager.Instance.PlaySFX(interactClip);

            if (CharacterAnimationController.Instance != null)
                CharacterAnimationController.Instance.SetInteracting(true);
        }
        else if (isReadyToDrag)
        {
            if (CoreGameManager.Instance != null) CoreGameManager.Instance.PlaySFX(interactClip);
            StartDragging();
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (IsInteractionBlocked()) return;

        if (interactionType == InteractionType.SwipeSplit)
        {
            if (!isSwiping) return;

            swipeAccumulatedDistance += Vector2.Distance(lastPointerScreenPos, eventData.position);
            lastPointerScreenPos = eventData.position;

            float progress = Mathf.Clamp01(swipeAccumulatedDistance / Mathf.Max(1f, swipeThresholdDistance));
            transform.localScale = Vector3.Lerp(originalScale, originalScale * 1.15f, progress);
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(progress * Mathf.PI * 4f) * 10f);

            if (swipeAccumulatedDistance >= swipeThresholdDistance)
            {
                TriggerSwipeSplit();
            }
            return;
        }

        if (!isReadyToDrag || !isDragging) return;

        if (mainCam == null) mainCam = Camera.main;
        if (mainCam == null) return;

        Vector3 worldPos = mainCam.ScreenToWorldPoint(eventData.position);
        worldPos.z = 0f;
        transform.position = worldPos;

        // Perbarui efek hover pada tong sampah terdekat
        Collider2D nearestBinCol = FindNearestTrashBinColliderAt(transform.position);
        TrashBin hoveredBin = nearestBinCol != null ? GetTrashBinComponent(nearestBinCol) : null;
        UpdateBinHover(hoveredBin);
    }

    private void TriggerSwipeSplit()
    {
        if (IsConsumed) return;
        MarkConsumed();

        isSwiping = false;
        ResetDragVisualAndControllers();

        if (CoreGameManager.Instance != null)
        {
            CoreGameManager.Instance.PlaySFX(interactClip);
            CoreGameManager.Instance.ShowFloatingText(transform.position, "Terpisah!", Color.cyan);
        }

        SpawnSplitPiece(splitPrefabA, -splitHorizontalSpread, defaultSortingOrder);
        SpawnSplitPiece(splitPrefabB, splitHorizontalSpread, defaultSortingOrder + 1);

        Destroy(gameObject);
    }

    private void SpawnSplitPiece(GameObject prefab, float xOffset, int sortingOrder)
    {
        if (prefab == null) return;

        float spawnX = Mathf.Clamp(transform.position.x + xOffset, minConveyorX, maxConveyorX);
        float spawnY = Mathf.Clamp(transform.position.y, minConveyorY, maxConveyorY);

        GameObject pieceObj = Instantiate(prefab, new Vector3(spawnX, spawnY, 0f), Quaternion.identity);

        ItemInteractable pieceInteractable = pieceObj.GetComponent<ItemInteractable>();
        if (pieceInteractable != null)
        {
            pieceInteractable.defaultSortingOrder = sortingOrder;
            pieceInteractable.SnapToNearestConveyorSlot2D();
        }
        else
        {
            SpriteRenderer sr = pieceObj.GetComponent<SpriteRenderer>();
            if (sr != null) sr.sortingOrder = sortingOrder;
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (IsConsumed) return;

        isHolding = false;
        holdTimer = 0f;

        if (interactionType == InteractionType.SwipeSplit)
        {
            isSwiping = false;
            swipeAccumulatedDistance = 0f;
            ResetDragVisualAndControllers();
            return;
        }

        if (CharacterAnimationController.Instance != null)
            CharacterAnimationController.Instance.SetInteracting(false);

        if (CoreGameManager.Instance != null && (CoreGameManager.Instance.IsPaused || CoreGameManager.Instance.IsGameOver))
        {
            if (isDragging)
            {
                isDragging = false;
                ClearBinHover();
                ResetDragVisualAndControllers();
                SnapToNearestConveyorSlot2D();
            }
            return;
        }

        if (!isReadyToDrag)
        {
            if (interactionType == InteractionType.Hold)
            {
                transform.localScale = originalScale;
                if (spriteRenderer != null) spriteRenderer.color = originalColor;
                ApplySprite(normalSprite);
            }
            return;
        }

        isDragging = false;
        ClearBinHover();
        ResetDragVisualAndControllers();

        Collider2D hitTrashBin = FindNearestTrashBinColliderAt(transform.position);
        if (hitTrashBin != null)
        {
            HandleDroppedInTrashBin(hitTrashBin);
            return;
        }

        BiodigesterReceiver hitDigester = FindBiodigesterAt(transform.position);
        if (hitDigester != null)
        {
            hitDigester.ProcessItem(this);
            return;
        }

        SnapToNearestConveyorSlot2D();
    }

    private void StartDragging()
    {
        isDragging = true;
        itemMovement.isBeingDragged = true;
        transform.localScale = originalScale * 1.2f;
        if (spriteRenderer != null) spriteRenderer.sortingOrder = 30;

        if (interactionType == InteractionType.SlipperyGrip)
        {
            gripTimer = maxGripDuration;
        }

        if (CursorManager.Instance != null)
            CursorManager.Instance.SetDragCursor();

        if (CharacterAnimationController.Instance != null)
            CharacterAnimationController.Instance.SetInteracting(true);
    }

    private void ResetDragVisualAndControllers()
    {
        transform.localScale = originalScale;
        transform.rotation = Quaternion.identity;
        if (spriteRenderer != null && interactionType != InteractionType.CountdownHazard)
        {
            spriteRenderer.color = originalColor;
        }
        if (interactionType != InteractionType.Hold || !isReadyToDrag)
        {
            ApplySprite(normalSprite);
        }

        if (CursorManager.Instance != null)
            CursorManager.Instance.SetNormalCursor();

        if (CharacterAnimationController.Instance != null)
            CharacterAnimationController.Instance.SetInteracting(false);
    }

    private void ApplySprite(Sprite targetSprite)
    {
        if (spriteRenderer != null && targetSprite != null && spriteRenderer.sprite != targetSprite)
        {
            spriteRenderer.sprite = targetSprite;
        }
    }

    private Collider2D FindNearestTrashBinColliderAt(Vector2 pos)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(pos, dropDetectRadius, trashBinLayer);
        if (hits == null || hits.Length == 0) return null;

        Collider2D nearest = null;
        float minDst = float.MaxValue;
        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i] == null) continue;
            float dst = Vector2.Distance(pos, hits[i].ClosestPoint(pos));
            if (dst < minDst)
            {
                minDst = dst;
                nearest = hits[i];
            }
        }
        return nearest;
    }

    private TrashBin GetTrashBinComponent(Collider2D col)
    {
        if (col == null) return null;
        TrashBin bin = col.GetComponent<TrashBin>();
        if (bin == null) bin = col.GetComponentInParent<TrashBin>();
        return bin;
    }

    private BiodigesterReceiver FindBiodigesterAt(Vector2 pos)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(pos, dropDetectRadius);
        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i] == null || hits[i].gameObject == gameObject) continue;
            BiodigesterReceiver receiver = hits[i].GetComponent<BiodigesterReceiver>();
            if (receiver == null) receiver = hits[i].GetComponentInParent<BiodigesterReceiver>();
            if (receiver != null) return receiver;
        }
        return null;
    }

    private void UpdateBinHover(TrashBin newHoveredBin)
    {
        if (currentHoveredBin == newHoveredBin) return;

        if (currentHoveredBin != null)
        {
            currentHoveredBin.SetHovered(false);
        }

        currentHoveredBin = newHoveredBin;

        if (currentHoveredBin != null)
        {
            currentHoveredBin.SetHovered(true);
        }
    }

    private void ClearBinHover()
    {
        if (currentHoveredBin != null)
        {
            currentHoveredBin.SetHovered(false);
            currentHoveredBin = null;
        }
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
            if (other == null || other == this || other.IsConsumed) continue;
            if (other.itemMovement != null && other.itemMovement.isBeingDragged) continue;

            float dst = Vector2.Distance(other.transform.position, candidate);
            if (dst < minDst)
            {
                minDst = dst;
            }
        }
        return minDst;
    }

    private void HandleDroppedInTrashBin(Collider2D binCollider)
    {
        MarkConsumed();

        if (CoreGameManager.Instance != null)
        {
            TrashBin bin = GetTrashBinComponent(binCollider);

            if (wasteCategory == WasteCategory.Organik)
            {
                CoreGameManager.Instance.ModifyScore(-scoreValue);
                CoreGameManager.Instance.PlaySFX(penaltyDropClip);
                CoreGameManager.Instance.ShowFloatingText(transform.position, "Organik ke Biodigester!", Color.red);
            }
            else if (bin == null || bin.AcceptedCategory == wasteCategory)
            {
                // Valid jika tong sesuai kategori (atau fallback jika scene masih memakai tong tunggal lama)
                CoreGameManager.Instance.ModifyScore(scoreValue);
                CoreGameManager.Instance.PlaySFX(validDropClip);
                CoreGameManager.Instance.ShowFloatingText(transform.position, "+" + scoreValue, Color.green);
            }
            else
            {
                int penalty = (wasteCategory == WasteCategory.B3) ? scoreValue * 2 : scoreValue;
                CoreGameManager.Instance.ModifyScore(-penalty);
                CoreGameManager.Instance.PlaySFX(penaltyDropClip);
                CoreGameManager.Instance.ShowFloatingText(transform.position, GetWrongBinText(wasteCategory, penalty), Color.red);
            }
        }

        Vector3 shrinkTarget = binCollider != null ? binCollider.bounds.center : transform.position;
        ConsumeWithShrink(shrinkTarget);
    }

    /// <summary>
    /// Memainkan animasi item mengecil dan tertarik masuk ke target (tong sampah atau biodigester) sebelum dihancurkan.
    /// </summary>
    public void ConsumeWithShrink(Vector3 targetWorldPos)
    {
        MarkConsumed();

        if (isDragging || isHolding || isSwiping)
        {
            ResetDragVisualAndControllers();
        }

        isDragging = false;
        isHolding = false;
        isSwiping = false;
        ClearBinHover();

        if (itemMovement != null)
        {
            itemMovement.isBeingDragged = true;
        }

        if (TryGetComponent<Collider2D>(out Collider2D col))
        {
            col.enabled = false;
        }

        if (consumeShrinkDuration <= 0.01f)
        {
            Destroy(gameObject);
            return;
        }

        StartCoroutine(ShrinkAndDestroyRoutine(targetWorldPos));
    }

    private IEnumerator ShrinkAndDestroyRoutine(Vector3 targetWorldPos)
    {
        Vector3 startPos = transform.position;
        Vector3 targetPos = new Vector3(targetWorldPos.x, targetWorldPos.y, startPos.z);
        Vector3 pullTarget = Vector3.Lerp(startPos, targetPos, consumePullFactor);
        Vector3 startScale = transform.localScale;
        Color startColor = spriteRenderer != null ? spriteRenderer.color : Color.white;

        float elapsed = 0f;
        while (elapsed < consumeShrinkDuration)
        {
            if (CoreGameManager.Instance != null && CoreGameManager.Instance.IsPaused)
            {
                yield return null;
                continue;
            }

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / consumeShrinkDuration);
            float eased = t * t;

            transform.position = Vector3.Lerp(startPos, pullTarget, eased);
            transform.localScale = Vector3.Lerp(startScale, Vector3.zero, eased);

            if (spriteRenderer != null)
            {
                Color c = startColor;
                c.a = Mathf.Lerp(startColor.a, 0.25f, eased);
                spriteRenderer.color = c;
            }

            yield return null;
        }

        Destroy(gameObject);
    }

    private string GetWrongBinText(WasteCategory expectedCategory, int penalty)
    {
        switch (expectedCategory)
        {
            case WasteCategory.Anorganik:
                return $"Harus Tong Kuning! (-{penalty})";
            case WasteCategory.B3:
                return $"Harus Tong Merah B3! (-{penalty})";
            case WasteCategory.Residu:
                return $"Harus Tong Abu-abu! (-{penalty})";
            default:
                return $"-{penalty}";
        }
    }

    private void OnDestroy()
    {
        ClearBinHover();

        if (isDragging || isHolding || isSwiping)
        {
            if (CursorManager.Instance != null)
                CursorManager.Instance.SetNormalCursor();
            if (CharacterAnimationController.Instance != null)
                CharacterAnimationController.Instance.SetInteracting(false);
        }
    }
}
