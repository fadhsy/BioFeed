using UnityEngine;

public class SpriteBillboard25D : MonoBehaviour
{
    private Transform mainCamTransform;

    private void Start()
    {
        if (Camera.main != null)
        {
            mainCamTransform = Camera.main.transform;
        }
    }

    private void LateUpdate()
    {
        if (mainCamTransform == null) return;

        // Menyamakan rotasi sprite dengan kamera isometrik agar proporsi gambar 2D tetap utuh
        transform.rotation = mainCamTransform.rotation;
    }
}