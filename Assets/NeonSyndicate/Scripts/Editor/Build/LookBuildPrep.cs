#if NS_URP
using System;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NeonSyndicate.EditorTools
{
    /// <summary>
    /// Look Revamp: Play mode and the tests can leave the contact shadow feature switched off in the editor's memory. A build
    /// made at that moment would leave its shader out, and the finished game could never switch it on again. This puts it on
    /// right before every build; the game itself still switches it off on Low and Medium.
    /// </summary>
    public sealed class LookBuildPrep : IPreprocessBuildWithReport
    {
        public int callbackOrder { get { return int.MinValue + 10; } }

        public void OnPreprocessBuild(BuildReport report)
        {
            Log.Info("Look build step: contact shadows switched on in " + SwitchOn() + " renderer(s).");
        }

        /// <summary>Switches the feature on in every renderer of the active pipeline asset and says how many carry it.</summary>
        public static int SwitchOn()
        {
            int found = 0;
            foreach (RenderPipelineAsset each in new[] { GraphicsSettings.defaultRenderPipeline, QualitySettings.renderPipeline })
            {
                UniversalRenderPipelineAsset asset = each as UniversalRenderPipelineAsset;
                if (asset == null) continue;
                ReadOnlySpan<ScriptableRendererData> renderers = asset.rendererDataList;
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] == null) continue;
                    foreach (ScriptableRendererFeature feature in renderers[i].rendererFeatures)
                    {
                        if (!(feature is ScreenSpaceAmbientOcclusion)) continue;
                        if (!feature.isActive) feature.SetActive(true);
                        found++;
                    }
                }
            }
            return found;
        }
    }
}
#endif
