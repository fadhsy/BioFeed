using UnityEngine;

public class DigesterEnergyVisual : MonoBehaviour
{
    public static DigesterEnergyVisual Instance { get; private set; }

    [Header("Referensi Komponen")]
    [SerializeField] private Animator digesterAnimator;
    [SerializeField] private SpriteRenderer energyBarRenderer; // Opsional: isi jika energy bar terpisah dari badan digester
    [SerializeField] private Sprite emptyEnergySprite;         // Opsional: sprite khusus saat energi 0%

    [Header("Pengaturan Animasi")]
    [SerializeField] private string animationStateName = "ENERGYBARDIGESTER";
    [SerializeField] private int totalFrames = 30;
    [SerializeField] private float transitionSpeed = 12f; // Kecepatan perpindahan frame transisi (frame per detik)

    private float currentFrame = 0f;
    private float targetFrame = 0f;
    private bool isEmpty = true;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else if (Instance != this) Destroy(this);

        if (digesterAnimator == null)
            digesterAnimator = GetComponent<Animator>();

        if (energyBarRenderer == null)
            energyBarRenderer = GetComponent<SpriteRenderer>();
    }

    private void Start()
    {
        if (digesterAnimator == null)
            digesterAnimator = GetComponent<Animator>();

        if (energyBarRenderer == null)
            energyBarRenderer = GetComponent<SpriteRenderer>();

        EnsureValidAnimationState();

        if (digesterAnimator != null)
            digesterAnimator.speed = 0f;

        SetEnergy(0f, 100f);
    }

    private void EnsureValidAnimationState()
    {
        if (digesterAnimator == null) return;

        // Cek apakah state saat ini valid di Animator
        if (!string.IsNullOrEmpty(animationStateName) && digesterAnimator.HasState(0, Animator.StringToHash(animationStateName)))
        {
            return;
        }

        // Coba kandidat nama state yang ada di project
        string[] candidates = { "ENERGYBARDIGESTER", "digester (1) 2", "Digester_Energy", "EnergyBar" };
        foreach (string cand in candidates)
        {
            if (digesterAnimator.HasState(0, Animator.StringToHash(cand)))
            {
                animationStateName = cand;
                return;
            }
        }

        animationStateName = "ENERGYBARDIGESTER";
    }

    private void Update()
    {
        if (isEmpty) return;

        // Geser currentFrame secara bertahap melewati frame transisi menuju frame kelipatan target
        if (!Mathf.Approximately(currentFrame, targetFrame))
        {
            currentFrame = Mathf.MoveTowards(currentFrame, targetFrame, transitionSpeed * Time.deltaTime);
            ApplyFrameToAnimator(currentFrame);
        }
    }

    /// <summary>
    /// Panggil method ini setiap kali sampah organik masuk ke Biodigester.
    /// Contoh: digesterVisual.SetEnergy(currentEnergy, maxEnergy);
    /// </summary>
    public void SetEnergy(float currentEnergy, float maxEnergy)
    {
        float ratio = Mathf.Clamp01(currentEnergy / Mathf.Max(1f, maxEnergy));

        if (ratio <= 0f)
        {
            isEmpty = true;
            currentFrame = 0f;
            targetFrame = 0f;

            // Jika punya sprite 0% terpisah, tampilkan; jika tidak, tahan di frame pertama
            if (energyBarRenderer != null && emptyEnergySprite != null)
            {
                if (digesterAnimator != null) digesterAnimator.enabled = false;
                energyBarRenderer.sprite = emptyEnergySprite;
            }
            else
            {
                ApplyFrameToAnimator(0f);
            }
            return;
        }

        if (isEmpty)
        {
            isEmpty = false;
            if (digesterAnimator != null)
            {
                digesterAnimator.enabled = true;
                digesterAnimator.speed = 0f;
            }
        }

        // Pemetaan akurat: 10% -> frame indeks 2, 20% -> indeks 5, ..., 100% -> indeks 29
        targetFrame = Mathf.Clamp((ratio * totalFrames) - 1f, 0f, totalFrames - 1f);
    }

    private void ApplyFrameToAnimator(float frameIndex)
    {
        if (digesterAnimator == null) return;

        if (!digesterAnimator.enabled)
        {
            digesterAnimator.enabled = true;
        }

        digesterAnimator.speed = 0f;
        EnsureValidAnimationState();

        // +0.1f memastikan posisi waktu berada tepat di tengah durasi frame tersebut
        float normalizedTime = Mathf.Clamp01((frameIndex + 0.1f) / totalFrames);
        digesterAnimator.Play(animationStateName, 0, normalizedTime);
        digesterAnimator.Update(0f); // Paksa evaluator animator untuk segera mengaplikasikan sprite frame tersebut
    }
}
