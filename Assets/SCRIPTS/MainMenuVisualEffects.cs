using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Mengatur mouse parallax background, animasi mengambang ringan pada judul,
/// dan partikel daun piksel berterbangan di scene MainMenu.
/// </summary>
public class MainMenuVisualEffects : MonoBehaviour
{
    [Header("Mouse Parallax Background")]
    [SerializeField] private RectTransform backgroundRect;
    [SerializeField] private Vector2 parallaxMaxOffset = new Vector2(36f, 20f);
    [SerializeField] private float parallaxSmoothSpeed = 5f;
    [SerializeField] private float idleDriftSpeed = 0.25f;
    [SerializeField] private Vector2 idleDriftAmplitude = new Vector2(8f, 4f);

    [Header("Animasi Ringan Judul")]
    [SerializeField] private RectTransform titleRect;
    [SerializeField] private RectTransform titleShadowRect;
    [SerializeField] private Vector2 titleShadowOffset = new Vector2(7f, -9f);
    [SerializeField] private float titleBobAmplitude = 8f;
    [SerializeField] private float titleBobSpeed = 1.6f;
    [SerializeField] private float titlePulseAmount = 0.02f;

    [Header("Partikel Daun Piksel")]
    [SerializeField] private RectTransform leafContainer;
    [SerializeField] private Sprite leafSprite;
    [SerializeField, Range(0, 60)] private int leafCount = 24;
    [SerializeField] private Vector2 leafSizeRange = new Vector2(20f, 38f);
    [SerializeField] private Vector2 leafFallSpeedRange = new Vector2(38f, 78f);
    [SerializeField] private Vector2 leafWindSpeedRange = new Vector2(35f, 95f);
    [SerializeField] private float leafSwayAmplitude = 26f;
    [SerializeField] private Vector2 leafRotationSpeedRange = new Vector2(-45f, 45f);
    [SerializeField] private Color[] leafPalette = new Color[]
    {
        new Color(0.58f, 0.90f, 0.45f, 0.90f),
        new Color(0.75f, 0.95f, 0.52f, 0.85f),
        new Color(0.42f, 0.80f, 0.44f, 0.88f),
        new Color(0.92f, 0.91f, 0.48f, 0.82f)
    };

    private sealed class LeafParticle
    {
        public RectTransform Rect;
        public Vector2 BasePos;
        public float FallSpeed;
        public float WindSpeed;
        public float SwayPhase;
        public float SwayFreq;
        public float RotSpeed;
        public float Angle;
        public float HalfSize;
    }

    private readonly List<LeafParticle> leaves = new List<LeafParticle>();
    private Vector2 backgroundOrigin;
    private Vector2 titleOrigin;
    private Vector3 titleOriginScale = Vector3.one;
    private float spawnHalfWidth = 1040f;
    private float spawnHalfHeight = 620f;

    private void Start()
    {
        if (backgroundRect != null)
        {
            backgroundOrigin = backgroundRect.anchoredPosition;
        }

        if (titleRect != null)
        {
            titleOrigin = titleRect.anchoredPosition;
            titleOriginScale = titleRect.localScale;
        }

        UpdateSpawnBounds();
        SpawnLeaves();
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        float t = Time.unscaledTime;

        UpdateBackgroundParallax(dt, t);
        UpdateTitleMotion(t);
        UpdateLeaves(dt, t);
    }

    private void UpdateBackgroundParallax(float dt, float t)
    {
        if (backgroundRect == null) return;

        Vector2 normMouse = GetNormalizedMouseOffset();
        Vector2 drift = new Vector2(
            Mathf.Sin(t * idleDriftSpeed) * idleDriftAmplitude.x,
            Mathf.Cos(t * idleDriftSpeed * 0.8f) * idleDriftAmplitude.y
        );

        Vector2 targetOffset = new Vector2(
            -normMouse.x * parallaxMaxOffset.x,
            -normMouse.y * parallaxMaxOffset.y
        ) + drift;

        Vector2 targetPos = backgroundOrigin + targetOffset;
        backgroundRect.anchoredPosition = Vector2.Lerp(backgroundRect.anchoredPosition, targetPos, parallaxSmoothSpeed * dt);
    }

    private void UpdateTitleMotion(float t)
    {
        if (titleRect == null) return;

        float bobY = Mathf.Sin(t * titleBobSpeed) * titleBobAmplitude;
        float scaleFactor = 1f + Mathf.Sin(t * titleBobSpeed * 0.85f) * titlePulseAmount;

        Vector2 pos = titleOrigin + new Vector2(0f, bobY);
        Vector3 scale = titleOriginScale * scaleFactor;

        titleRect.anchoredPosition = pos;
        titleRect.localScale = scale;

        if (titleShadowRect != null)
        {
            titleShadowRect.anchoredPosition = pos + titleShadowOffset;
            titleShadowRect.localScale = scale;
        }
    }

    private void UpdateSpawnBounds()
    {
        if (leafContainer != null)
        {
            Rect r = leafContainer.rect;
            if (r.width > 100f && r.height > 100f)
            {
                spawnHalfWidth = r.width * 0.5f + 80f;
                spawnHalfHeight = r.height * 0.5f + 80f;
                return;
            }
        }

        spawnHalfWidth = 1040f;
        spawnHalfHeight = 620f;
    }

    private void SpawnLeaves()
    {
        if (leafContainer == null || leafCount <= 0) return;

        Sprite activeLeafSprite = leafSprite != null ? leafSprite : CreateFallbackLeafSprite();
        if (activeLeafSprite == null) return;

        for (int i = 0; i < leafCount; i++)
        {
            GameObject go = new GameObject($"Leaf_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.layer = leafContainer.gameObject.layer;

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(leafContainer, false);

            float size = Random.Range(leafSizeRange.x, leafSizeRange.y);
            rect.sizeDelta = new Vector2(size, size);

            Image img = go.GetComponent<Image>();
            img.sprite = activeLeafSprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            img.color = leafPalette != null && leafPalette.Length > 0
                ? leafPalette[Random.Range(0, leafPalette.Length)]
                : Color.white;

            LeafParticle p = new LeafParticle
            {
                Rect = rect,
                BasePos = new Vector2(
                    Random.Range(-spawnHalfWidth, spawnHalfWidth),
                    Random.Range(-spawnHalfHeight, spawnHalfHeight)
                ),
                FallSpeed = Random.Range(leafFallSpeedRange.x, leafFallSpeedRange.y),
                WindSpeed = Random.Range(leafWindSpeedRange.x, leafWindSpeedRange.y),
                SwayPhase = Random.Range(0f, Mathf.PI * 2f),
                SwayFreq = Random.Range(1.2f, 2.4f),
                RotSpeed = Random.Range(leafRotationSpeedRange.x, leafRotationSpeedRange.y),
                Angle = Random.Range(0f, 360f),
                HalfSize = size * 0.5f
            };

            rect.anchoredPosition = p.BasePos;
            rect.localRotation = Quaternion.Euler(0f, 0f, p.Angle);
            leaves.Add(p);
        }
    }

    private void UpdateLeaves(float dt, float t)
    {
        if (leaves.Count == 0) return;

        UpdateSpawnBounds();

        for (int i = 0; i < leaves.Count; i++)
        {
            LeafParticle p = leaves[i];
            if (p.Rect == null) continue;

            p.BasePos.x += p.WindSpeed * dt;
            p.BasePos.y -= p.FallSpeed * dt;
            p.Angle += p.RotSpeed * dt;

            if (p.BasePos.y < -spawnHalfHeight - p.HalfSize)
            {
                p.BasePos.y = spawnHalfHeight + p.HalfSize;
                p.BasePos.x = Random.Range(-spawnHalfWidth, spawnHalfWidth);
            }
            if (p.BasePos.x > spawnHalfWidth + p.HalfSize)
            {
                p.BasePos.x = -spawnHalfWidth - p.HalfSize;
            }

            float swayX = Mathf.Sin(t * p.SwayFreq + p.SwayPhase) * leafSwayAmplitude;
            float swayY = Mathf.Cos(t * p.SwayFreq * 0.7f + p.SwayPhase) * (leafSwayAmplitude * 0.25f);

            p.Rect.anchoredPosition = p.BasePos + new Vector2(swayX, swayY);
            p.Rect.localRotation = Quaternion.Euler(0f, 0f, p.Angle);
        }
    }

    private static Vector2 GetNormalizedMouseOffset()
    {
        if (Screen.width <= 0 || Screen.height <= 0) return Vector2.zero;

        Vector2 pointerPos;
#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null)
        {
            pointerPos = Mouse.current.position.ReadValue();
        }
        else
        {
            return Vector2.zero;
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        pointerPos = Input.mousePosition;
#else
        return Vector2.zero;
#endif

        float nx = Mathf.Clamp((pointerPos.x / Screen.width) * 2f - 1f, -1f, 1f);
        float ny = Mathf.Clamp((pointerPos.y / Screen.height) * 2f - 1f, -1f, 1f);
        return new Vector2(nx, ny);
    }

    private static Sprite CreateFallbackLeafSprite()
    {
        Texture2D tex = new Texture2D(8, 8, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        Color clear = new Color(0f, 0f, 0f, 0f);
        Color dark = new Color(0.22f, 0.45f, 0.22f, 1f);
        Color light = new Color(0.85f, 0.96f, 0.72f, 1f);
        string[] rows =
        {
            "....OO..",
            "...OLLo.",
            "..OLLLo.",
            ".OLLLLo.",
            ".OLLLo..",
            ".OLLo...",
            "OOo.....",
            "........"
        };
        for (int y = 0; y < 8; y++)
        {
            for (int x = 0; x < 8; x++)
            {
                char c = rows[7 - y][x];
                tex.SetPixel(x, y, c == 'L' ? light : (c == 'O' || c == 'o' ? dark : clear));
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0f, 0f, 8f, 8f), new Vector2(0.5f, 0.5f), 16f);
    }
}
