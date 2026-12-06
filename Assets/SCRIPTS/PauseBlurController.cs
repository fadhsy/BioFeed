using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Rendering.RenderGraphModule.Util.RenderGraphUtils;

/// <summary>
/// Mengaktifkan efek blur halus pada layar gameplay saat game di-pause melalui URP RenderGraph.
/// </summary>
public class PauseBlurController : MonoBehaviour
{
    private static readonly int BlurSpreadId = Shader.PropertyToID("_BlurSpread");

    [Header("Referensi Shader & UI Backdrop")]
    [SerializeField] private Material blurMaterial;
    [SerializeField] private Shader fallbackBlurShader;
    [SerializeField] private GameObject pauseBackdrop;

    [Header("Pengaturan Blur Pause")]
    [SerializeField, Range(0.2f, 4f)] private float maxBlurSpread = 1.6f;
    [SerializeField] private float fadeSpeed = 8f;

    private Material runtimeMaterial;
    private PauseBlurRenderPass blurPass;
    private Camera targetCamera;
    private float currentBlur = 0f;
    private float targetBlur = 0f;

    private void Awake()
    {
        targetCamera = Camera.main;
        EnsureRuntimeMaterial();
        blurPass = new PauseBlurRenderPass();
        ResetImmediate();
    }

    private void OnEnable()
    {
        RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
    }

    private void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
        ResetImmediate();
    }

    private void OnDestroy()
    {
        if (runtimeMaterial != null)
        {
            Destroy(runtimeMaterial);
            runtimeMaterial = null;
        }
    }

    private void Update()
    {
        if (Mathf.Approximately(currentBlur, targetBlur)) return;

        currentBlur = Mathf.MoveTowards(currentBlur, targetBlur, fadeSpeed * Time.unscaledDeltaTime);
    }

    public void SetBlurActive(bool active)
    {
        targetBlur = active ? 1f : 0f;
        if (pauseBackdrop != null) pauseBackdrop.SetActive(active);
    }

    public void ResetImmediate()
    {
        targetBlur = 0f;
        currentBlur = 0f;
        if (pauseBackdrop != null) pauseBackdrop.SetActive(false);
    }

    private void EnsureRuntimeMaterial()
    {
        if (runtimeMaterial != null) return;

        if (blurMaterial != null)
        {
            runtimeMaterial = new Material(blurMaterial);
            return;
        }

        Shader shader = fallbackBlurShader != null
            ? fallbackBlurShader
            : Shader.Find("Hidden/BioFeed/PauseBlur");

        if (shader != null)
        {
            runtimeMaterial = new Material(shader);
        }
    }

    private void OnBeginCameraRendering(ScriptableRenderContext context, Camera cam)
    {
        if (currentBlur <= 0.001f || runtimeMaterial == null) return;
        if (cam.cameraType != CameraType.Game) return;

        if (targetCamera == null) targetCamera = Camera.main;
        if (targetCamera != null && cam != targetCamera) return;

        UniversalAdditionalCameraData additionalData = cam.GetUniversalAdditionalCameraData();
        if (additionalData == null || additionalData.scriptableRenderer == null) return;

        runtimeMaterial.SetFloat(BlurSpreadId, currentBlur * maxBlurSpread);
        blurPass.Setup(runtimeMaterial);
        additionalData.scriptableRenderer.EnqueuePass(blurPass);
    }

    private sealed class PauseBlurRenderPass : ScriptableRenderPass
    {
        private Material material;

        public PauseBlurRenderPass()
        {
            renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
            requiresIntermediateTexture = true;
        }

        public void Setup(Material blurMat)
        {
            material = blurMat;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            if (material == null) return;

            UniversalResourceData resourcesData = frameData.Get<UniversalResourceData>();
            if (!resourcesData.activeColorTexture.IsValid()) return;

            TextureHandle activeColor = resourcesData.activeColorTexture;
            TextureDesc tempDesc = renderGraph.GetTextureDesc(activeColor);
            tempDesc.name = "_PauseBlurTemp";
            tempDesc.clearBuffer = false;
            tempDesc.depthBufferBits = DepthBits.None;

            TextureHandle tempColor = renderGraph.CreateTexture(tempDesc);

            renderGraph.AddBlitPass(
                new BlitMaterialParameters(activeColor, tempColor, material, 0),
                passName: "Pause Blur Horizontal"
            );

            renderGraph.AddBlitPass(
                new BlitMaterialParameters(tempColor, activeColor, material, 1),
                passName: "Pause Blur Vertical"
            );
        }
    }
}
