using UnityEngine;

public class ItemMovement : MonoBehaviour
{
    [Header("Pengaturan Pergerakan")]
    public float moveSpeed = 2.5f;
    [HideInInspector] public bool isBeingDragged = false;

    private void Update()
    {
        if (!isBeingDragged)
        {
            transform.Translate(Vector3.right * moveSpeed * Time.deltaTime);
        }
    }
}