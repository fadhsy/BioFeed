using UnityEngine;

public class SpawnerManager : MonoBehaviour
{
    public static SpawnerManager Instance { get; private set; }
    public static float GlobalConveyorSpeed { get; private set; }

    [Header("Daftar Prefab Sampah")]
    [SerializeField] private GameObject[] organicPrefabs;
    [SerializeField] private GameObject[] contaminantPrefabs;

    [Header("Referensi Posisi")]
    [SerializeField] private Transform spawnPoint;

    [Header("Rentang Waktu Spawn Acak (Fase Awal -> Akhir)")]
    [SerializeField] private float startMinDelay = 1.5f;
    [SerializeField] private float startMaxDelay = 3.2f;
    [SerializeField] private float endMinDelay = 0.7f;
    [SerializeField] private float endMaxDelay = 1.6f;

    [Header("Pengaturan Kecepatan Conveyor")]
    [SerializeField] private float initialConveyorSpeed = 2.5f;
    [SerializeField] private float maxConveyorSpeed = 5.5f;
    [SerializeField] private float timeToMaxDifficulty = 120f;

    [Header("Pengaturan Area & Jarak Aman (Skala 1x1)")]
    [SerializeField] private float itemHalfSize = 0.5f;
    [SerializeField] private float minItemSpacing = 1.25f;
    [SerializeField] private float minHorizontalGap = 0.85f;

    [Header("Peluang Muncul Kontaminan")]
    [Range(0f, 1f)]
    [SerializeField] private float contaminantProbability = 0.4f;

    private float nextSpawnDelay;
    private float timer;
    private float elapsedGameTime;
    private bool isSpawning = true;
    private int nextSortingOrder = 5;

    private float minSpawnY;
    private float maxSpawnY;
    private bool hasConveyorBounds = false;
    private bool hasActivePreset = false;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        GlobalConveyorSpeed = initialConveyorSpeed;
        CalculateConveyorVerticalBounds();
    }

    private void Start()
    {
        SetNextRandomDelay();
    }

    // Dipanggil oleh CoreGameManager saat memuat DifficultyPreset stage
    public void ApplyDifficulty(DifficultyPreset preset)
    {
        if (preset == null) return;

        hasActivePreset = true;

        if (preset.organicPrefabs != null && preset.organicPrefabs.Length > 0)
        {
            organicPrefabs = preset.organicPrefabs;
        }

        if (preset.contaminantPrefabs != null && preset.contaminantPrefabs.Length > 0)
        {
            contaminantPrefabs = preset.contaminantPrefabs;
        }

        startMinDelay = preset.minSpawnDelay;
        startMaxDelay = preset.maxSpawnDelay;
        endMinDelay = Mathf.Max(0.5f, preset.minSpawnDelay * 0.6f);
        endMaxDelay = Mathf.Max(0.8f, preset.maxSpawnDelay * 0.6f);

        initialConveyorSpeed = preset.baseBeltSpeed;
        maxConveyorSpeed = preset.maxBeltSpeed;
        timeToMaxDifficulty = Mathf.Max(1f, preset.roundDuration);
        contaminantProbability = Mathf.Clamp01(preset.contaminantChance);

        GlobalConveyorSpeed = initialConveyorSpeed;
        elapsedGameTime = 0f;
        timer = 0f;
        SetNextRandomDelay();
    }

    // Dipanggil oleh Overworld/SessionManager saat masuk ke stage tertentu
    public void SetupDifficulty(float startSpeed, float maxSpeed, float minDelayStart, float maxDelayStart, float contaminantChance)
    {
        hasActivePreset = false;
        initialConveyorSpeed = startSpeed;
        maxConveyorSpeed = maxSpeed;
        startMinDelay = minDelayStart;
        startMaxDelay = maxDelayStart;
        contaminantProbability = Mathf.Clamp01(contaminantChance);

        GlobalConveyorSpeed = initialConveyorSpeed;
        elapsedGameTime = 0f;
        SetNextRandomDelay();
    }

    private void CalculateConveyorVerticalBounds()
    {
        GameObject conveyorObj = ItemInteractable.FindConveyorObject();
        if (conveyorObj != null)
        {
            // Prioritaskan BoxCollider2D agar area spawn hanya di permukaan sabuk (bukan kaki mesin)
            Collider2D convCollider = conveyorObj.GetComponent<Collider2D>();
            Renderer convRenderer = conveyorObj.GetComponent<Renderer>();

            Bounds bounds;
            if (convCollider != null) bounds = convCollider.bounds;
            else if (convRenderer != null) bounds = convRenderer.bounds;
            else bounds = new Bounds(conveyorObj.transform.position, new Vector3(16f, 1.8f, 0f));

            minSpawnY = bounds.min.y + itemHalfSize;
            maxSpawnY = bounds.max.y - itemHalfSize;

            if (minSpawnY > maxSpawnY)
            {
                float centerY = bounds.center.y;
                minSpawnY = centerY;
                maxSpawnY = centerY;
            }

            hasConveyorBounds = true;
        }
        else
        {
            minSpawnY = -2.94f;
            maxSpawnY = -2.19f;
            hasConveyorBounds = true;
        }
    }

    private void Update()
    {
        if (!isSpawning) return;

        elapsedGameTime += Time.deltaTime;
        float difficultyProgress = Mathf.Clamp01(elapsedGameTime / Mathf.Max(1f, timeToMaxDifficulty));

        GlobalConveyorSpeed = (hasActivePreset && CoreGameManager.Instance != null)
            ? CoreGameManager.Instance.CurrentBeltSpeed
            : Mathf.Lerp(initialConveyorSpeed, maxConveyorSpeed, difficultyProgress);

        timer += Time.deltaTime;
        if (timer >= nextSpawnDelay)
        {
            if (TrySpawnRandomItem())
            {
                timer = 0f;
                SetNextRandomDelay();
            }
            else
            {
                timer = nextSpawnDelay - 0.25f;
            }
        }
    }

    private void SetNextRandomDelay()
    {
        float difficultyProgress = Mathf.Clamp01(elapsedGameTime / Mathf.Max(1f, timeToMaxDifficulty));

        float currentMin = Mathf.Lerp(startMinDelay, endMinDelay, difficultyProgress);
        float currentMax = Mathf.Lerp(startMaxDelay, endMaxDelay, difficultyProgress);

        nextSpawnDelay = Random.Range(Mathf.Min(currentMin, currentMax), Mathf.Max(currentMin, currentMax));
    }

    private bool TrySpawnRandomItem()
    {
        if (spawnPoint == null) return false;

        Vector3 validSpawnPos = spawnPoint.position;
        bool foundClearSpot = false;

        for (int attempt = 0; attempt < 10; attempt++)
        {
            float candidateY = hasConveyorBounds
                ? Random.Range(minSpawnY, maxSpawnY)
                : spawnPoint.position.y;

            Vector3 candidatePos = new Vector3(spawnPoint.position.x, candidateY, 0f);

            if (IsPositionClear(candidatePos))
            {
                validSpawnPos = candidatePos;
                foundClearSpot = true;
                break;
            }
        }

        if (!foundClearSpot) return false;

        GameObject selectedPrefab = null;
        if (Random.value < contaminantProbability && contaminantPrefabs.Length > 0)
        {
            selectedPrefab = contaminantPrefabs[Random.Range(0, contaminantPrefabs.Length)];
        }
        else if (organicPrefabs.Length > 0)
        {
            selectedPrefab = organicPrefabs[Random.Range(0, organicPrefabs.Length)];
        }

        if (selectedPrefab == null) return false;

        GameObject spawnedObj = Instantiate(selectedPrefab, validSpawnPos, Quaternion.identity);

        SpriteRenderer sr = spawnedObj.GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            sr.sortingOrder = nextSortingOrder;
            nextSortingOrder++;
            if (nextSortingOrder > 18) nextSortingOrder = 5;
        }

        return true;
    }

    private bool IsPositionClear(Vector2 position)
    {
        ItemInteractable[] allItems = FindObjectsByType<ItemInteractable>(FindObjectsSortMode.None);
        foreach (ItemInteractable item in allItems)
        {
            if (item == null) continue;

            if (Vector2.Distance(item.transform.position, position) < minItemSpacing)
            {
                return false;
            }

            if (Mathf.Abs(item.transform.position.x - position.x) < minHorizontalGap)
            {
                return false;
            }
        }
        return true;
    }

    public void StopSpawning()
    {
        isSpawning = false;
    }
}