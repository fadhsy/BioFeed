using UnityEngine;

public class CursorManager : MonoBehaviour
{
    public static CursorManager Instance { get; private set; }

    [Header("Aset Kursor")]
    [SerializeField] private Texture2D normalCursor;
    [SerializeField] private Texture2D dragCursor;

    [Header("Titik Aktif (Hotspot Offset)")]
    [SerializeField] private Vector2 normalHotspot = Vector2.zero; // Pojok kiri atas
    [SerializeField] private Vector2 dragHotspot = new Vector2(16f, 16f); // Tengah (sesuaikan ukuran gambar)

    private void Awake()
    {
        // Setup Singleton
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        // Set kursor biasa di awal permainan
        SetNormalCursor();
    }

    public void SetNormalCursor()
    {
        if (normalCursor != null)
        {
            Cursor.SetCursor(normalCursor, normalHotspot, CursorMode.Auto);
        }
    }

    public void SetDragCursor()
    {
        if (dragCursor != null)
        {
            Cursor.SetCursor(dragCursor, dragHotspot, CursorMode.Auto);
        }
    }
}