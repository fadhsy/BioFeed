using UnityEngine;

public class BiodigesterReceiver : MonoBehaviour
{
    [Header("Pengaturan Energi")]
    [SerializeField] private float energyPerOrganic = 5f;
    [SerializeField] private DigesterEnergyVisual digesterVisual;

    private void Awake()
    {
        if (digesterVisual == null) digesterVisual = GetComponent<DigesterEnergyVisual>();
        if (digesterVisual == null) digesterVisual = GetComponentInParent<DigesterEnergyVisual>();
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        ItemInteractable item = collision.GetComponent<ItemInteractable>();
        if (item == null) return;

        if (CoreGameManager.Instance != null)
        {
            if (item.category == ItemCategory.Organic)
            {
                CoreGameManager.Instance.AddEnergy(energyPerOrganic);
                CoreGameManager.Instance.ModifyScore(item.scoreValue);
                CoreGameManager.Instance.ShowFloatingText(collision.transform.position, "+" + item.scoreValue, Color.green);
            }
            else
            {
                CoreGameManager.Instance.TakeDamage(1);
            }
        }
        else if (item.category == ItemCategory.Organic && digesterVisual != null)
        {
            // Fallback pengujian tanpa CoreGameManager
            digesterVisual.SetEnergy(energyPerOrganic, 100f);
        }

        Destroy(collision.gameObject);
    }
}
