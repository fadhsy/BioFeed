using UnityEngine;

public class ItemMovement : MonoBehaviour
{
    [Header("Pengaturan Pergerakan (Fallback)")]
    public float moveSpeed = 2.5f;
    [HideInInspector] public bool isBeingDragged = false;

    private void Update()
    {
        if (!isBeingDragged)
        {
            float currentSpeed = CoreGameManager.Instance != null
                ? CoreGameManager.Instance.CurrentBeltSpeed
                : moveSpeed;

            transform.Translate(Vector3.right * currentSpeed * Time.deltaTime);
        }
    }
}