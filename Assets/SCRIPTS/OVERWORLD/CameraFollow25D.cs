using UnityEngine;

public class CameraFollow25D : MonoBehaviour
{
    [Header("Target & Kehalusan Kamera")]
    [SerializeField] private Transform target;
    [SerializeField] private float smoothSpeed = 8f;
    [SerializeField] private Vector3 offset = Vector3.zero;

    [Header("Batas Kamera (Camera Clamp)")]
    [SerializeField] private bool clampCameraBounds = true;
    [SerializeField] private Vector2 minBoundsXZ = new Vector2(-12.5f, -11.5f);
    [SerializeField] private Vector2 maxBoundsXZ = new Vector2(14.5f, 15.5f);

    private void Start()
    {
        if (target == null) return;
        transform.position = GetClampedDesiredPosition();
    }

    private void LateUpdate()
    {
        if (target == null) return;

        Vector3 desiredPosition = GetClampedDesiredPosition();
        transform.position = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);
    }

    private Vector3 GetClampedDesiredPosition()
    {
        Vector3 desiredPosition = target.position + offset;
        if (!clampCameraBounds) return desiredPosition;

        desiredPosition.x = Mathf.Clamp(desiredPosition.x, minBoundsXZ.x, maxBoundsXZ.x);
        desiredPosition.z = Mathf.Clamp(desiredPosition.z, minBoundsXZ.y, maxBoundsXZ.y);
        return desiredPosition;
    }

    private void OnDrawGizmosSelected()
    {
        if (!clampCameraBounds) return;

        Gizmos.color = new Color(0.2f, 0.9f, 0.8f, 0.85f);
        Vector3 center = new Vector3(
            (minBoundsXZ.x + maxBoundsXZ.x) * 0.5f,
            0.5f,
            (minBoundsXZ.y + maxBoundsXZ.y) * 0.5f
        );
        Vector3 size = new Vector3(
            Mathf.Abs(maxBoundsXZ.x - minBoundsXZ.x),
            0.2f,
            Mathf.Abs(maxBoundsXZ.y - minBoundsXZ.y)
        );
        Gizmos.DrawWireCube(center, size);
    }
}
