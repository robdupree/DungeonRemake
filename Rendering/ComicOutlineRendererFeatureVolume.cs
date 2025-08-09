using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class ComicOutlineRendererFeatureVolume : ScriptableRendererFeature
{
    private ComicOutlineVolumePass outlinePass;
    private Material outlineMaterial;

    public override void Create()
    {
        if (outlineMaterial == null)
        {
            Shader shader = Shader.Find("Custom/ComicOutlineVolume");
            if (shader != null)
            {
                outlineMaterial = new Material(shader);
            }
            else
            {
                Debug.LogError("Comic Outline Volume Shader not found!");
                return;
            }
        }

        outlinePass = new ComicOutlineVolumePass(outlineMaterial);

        // Execute AFTER post-processing to preserve SSAO
        outlinePass.renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing;
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        if (outlineMaterial == null) return;
        if (renderingData.cameraData.cameraType != CameraType.Game) return;

        renderer.EnqueuePass(outlinePass);
    }

    protected override void Dispose(bool disposing)
    {
        if (outlineMaterial != null)
        {
            if (Application.isPlaying)
                Destroy(outlineMaterial);
            else
                DestroyImmediate(outlineMaterial);
        }
    }
}

public class ComicOutlineVolumePass : ScriptableRenderPass
{
    private Material material;
    private ComicOutlineVolumeComponent volumeComponent;

    private static readonly int OutlineThicknessId = Shader.PropertyToID("_OutlineThickness");
    private static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");
    private static readonly int BrightnessFadeId = Shader.PropertyToID("_BrightnessFade");
    private static readonly int SensitivityId = Shader.PropertyToID("_Sensitivity");
    private static readonly int CurvatureSettingsId = Shader.PropertyToID("_CurvatureSettings");
    private static readonly int DebugModeId = Shader.PropertyToID("_DebugMode");
    private static readonly int BlendModeId = Shader.PropertyToID("_BlendMode");
    private static readonly int SourceTextureId = Shader.PropertyToID("_SourceTexture");

    public ComicOutlineVolumePass(Material material)
    {
        this.material = material;
        profilingSampler = new ProfilingSampler("ComicOutlineVolume");
    }

    public override void OnCameraSetup(CommandBuffer cmd, ref RenderingData renderingData)
    {
        // Request Depth input for edge detection
        ConfigureInput(ScriptableRenderPassInput.Depth);
    }

    public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
    {
        if (material == null)
        {
            Debug.LogError("Comic Outline Material is null!");
            return;
        }

        // Get volume component
        var stack = VolumeManager.instance.stack;
        volumeComponent = stack.GetComponent<ComicOutlineVolumeComponent>();

        if (volumeComponent == null || !volumeComponent.IsActive())
        {
            return;
        }

        var renderer = renderingData.cameraData.renderer;
        var colorTarget = renderer.cameraColorTargetHandle;

        // Create temp texture descriptor
        var descriptor = renderingData.cameraData.cameraTargetDescriptor;
        descriptor.msaaSamples = 1;
        descriptor.depthBufferBits = 0;

        CommandBuffer cmd = CommandBufferPool.Get("ComicOutlineVolume");

        using (new ProfilingScope(cmd, profilingSampler))
        {
            try
            {
                // Get temp render texture
                cmd.GetTemporaryRT(Shader.PropertyToID("_TempOutlineRT"), descriptor);
                var tempRT = new RenderTargetIdentifier("_TempOutlineRT");

                // Set all volume parameters to shader
                material.SetFloat(OutlineThicknessId, volumeComponent.outlineThickness.value);
                material.SetColor(OutlineColorId, volumeComponent.outlineColor.value);
                material.SetVector(BrightnessFadeId, new Vector2(
                    volumeComponent.brightnessFadeStart.value,
                    volumeComponent.brightnessFadeEnd.value));
                material.SetVector(SensitivityId, new Vector4(
                    volumeComponent.depthSensitivity.value,
                    volumeComponent.normalSensitivity.value,
                    volumeComponent.luminanceSensitivity.value,
                    0f
                ));
                material.SetVector(CurvatureSettingsId, new Vector2(
                    volumeComponent.curvatureSensitivity.value,
                    volumeComponent.enableCurvature.value ? 1f : 0f
                ));
                material.SetFloat(DebugModeId, volumeComponent.debugMode.value ? 1f : 0f);
                material.SetFloat(BlendModeId, (float)volumeComponent.blendMode.value);

                // Set source texture properly
                material.SetTexture(SourceTextureId, colorTarget);

                // Proper two-step blit to avoid feedback loop
                cmd.Blit(colorTarget, tempRT, material, 1); // Apply outline to temp
                cmd.Blit(tempRT, colorTarget); // Copy back without material (clean copy)

                // Release temp RT
                cmd.ReleaseTemporaryRT(Shader.PropertyToID("_TempOutlineRT"));
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Comic Outline Volume Error: {e.Message}");
            }
        }

        context.ExecuteCommandBuffer(cmd);
        CommandBufferPool.Release(cmd);
    }

    public override void OnCameraCleanup(CommandBuffer cmd)
    {
        // Clean cleanup
    }
}