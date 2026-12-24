using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace HoverRacer
{
    /// One click: switches the project to HDRP on DirectX 12 with ray tracing.
    [InitializeOnLoad]
    public static class RayTracingSetup
    {
        const string AssetPath = "Assets/Settings/HoverRacer HDRP.asset";

        static RayTracingSetup() { EditorApplication.delayCall += Offer; }

        static bool Ready
        {
            get
            {
                return GraphicsSettings.defaultRenderPipeline is HDRenderPipelineAsset
                    && PlayerSettings.colorSpace == ColorSpace.Linear
                    && PlayerSettings.GetGraphicsAPIs(BuildTarget.StandaloneWindows64).FirstOrDefault() == GraphicsDeviceType.Direct3D12;
            }
        }

        static void Offer()
        {
            if (Ready || Application.isBatchMode || SessionState.GetBool("HoverRacer.Asked", false)) return;
            SessionState.SetBool("HoverRacer.Asked", true);
            if (EditorUtility.DisplayDialog("Hover Racer", "Switch this project to HDRP with ray tracing? Unity restarts once at the end.", "Set up", "Not now")) Run();
        }

        [MenuItem("Hover Racer/Set Up Ray Tracing")]
        static void Run()
        {
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D12 });

            var asset = AssetDatabase.LoadAssetAtPath<HDRenderPipelineAsset>(AssetPath);
            if (asset == null)
            {
                Directory.CreateDirectory("Assets/Settings");
                AssetDatabase.Refresh();
                asset = ScriptableObject.CreateInstance<HDRenderPipelineAsset>();
                AssetDatabase.CreateAsset(asset, AssetPath);
            }

            RenderPipelineSettings s = asset.currentPlatformRenderPipelineSettings;
            s.supportRayTracing = true;
            s.supportedRayTracingMode = RenderPipelineSettings.SupportedRayTracingMode.Both;
            s.supportSSR = true;
            s.supportSSGI = true;
            s.supportedLitShaderMode = RenderPipelineSettings.SupportedLitShaderMode.DeferredOnly;
            s.supportMotionVectors = true;
            s.supportWater = false;
            s.supportVolumetricClouds = false;
            s.supportDecals = false;
            s.supportSubsurfaceScattering = true;
            s.hdShadowInitParams.directionalShadowFilteringQuality = HDShadowFilteringQuality.High; // soft edges
            // Full native resolution, no upscaling
            GlobalDynamicResolutionSettings d = s.dynamicResolutionSettings;
            d.enabled = false;
            s.dynamicResolutionSettings = d;
            asset.currentPlatformRenderPipelineSettings = s;
            EditorUtility.SetDirty(asset);

            GraphicsSettings.defaultRenderPipeline = asset;
            int quality = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = null; }
            QualitySettings.SetQualityLevel(quality, true);

            AssetDatabase.ImportAsset(CityTextures.Folder.TrimEnd('/'), ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            AssetDatabase.SaveAssets();

            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Direct3D12 &&
                EditorUtility.DisplayDialog("Hover Racer", "Setup is done. Unity must restart to use DirectX 12.", "Restart now", "Later"))
                EditorApplication.OpenProject(Directory.GetCurrentDirectory());
        }
    }
}
