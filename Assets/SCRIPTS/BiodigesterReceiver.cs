using UnityEngine;

public class BiodigesterReceiver : MonoBehaviour
{
    [Header("Pengaturan Energi & Penalti")]
    [SerializeField] private float energyPerOrganic = 5f;
    [SerializeField] private int normalContaminantDamage = 1;
    [SerializeField] private int b3ContaminantDamage = 2;
    [SerializeField] private DigesterEnergyVisual digesterVisual;

    private Collider2D receiverCollider;

    private void Awake()
    {
        receiverCollider = GetComponent<Collider2D>();
        if (digesterVisual == null) digesterVisual = GetComponent<DigesterEnergyVisual>();
        if (digesterVisual == null) digesterVisual = GetComponentInParent<DigesterEnergyVisual>();
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        ItemInteractable item = collision.GetComponent<ItemInteractable>();
        if (item == null) return;

        ProcessItem(item);
    }

    public void ProcessItem(ItemInteractable item)
    {
        if (item == null || item.IsConsumed) return;
        item.MarkConsumed();

        if (CoreGameManager.Instance != null)
        {
            if (item.wasteCategory == WasteCategory.Organik)
            {
                CoreGameManager.Instance.AddEnergy(energyPerOrganic);
                CoreGameManager.Instance.ModifyScore(item.scoreValue);
                CoreGameManager.Instance.ShowFloatingText(item.transform.position, "+" + item.scoreValue, Color.green);
            }
            else if (item.wasteCategory == WasteCategory.B3)
            {
                CoreGameManager.Instance.TakeDamage(b3ContaminantDamage);
                CoreGameManager.Instance.ShowFloatingText(item.transform.position, "BAHAYA B3! -" + b3ContaminantDamage + " HP", Color.red);
            }
            else
            {
                CoreGameManager.Instance.TakeDamage(normalContaminantDamage);
                CoreGameManager.Instance.ShowFloatingText(item.transform.position, "Kontaminan!", Color.red);
            }
        }
        else if (item.wasteCategory == WasteCategory.Organik && digesterVisual != null)
        {
            // Fallback pengujian tanpa CoreGameManager
            digesterVisual.SetEnergy(energyPerOrganic, 100f);
        }

        Vector3 shrinkTarget = receiverCollider != null ? receiverCollider.bounds.center : transform.position;
        item.ConsumeWithShrink(shrinkTarget);
    }
}
