#if NS_URP
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace NeonSyndicate
{
    /// <summary>
    /// Look Revamp air on URP: walks the sun's shadow map at half size after the solid world and the sky are drawn, then
    /// lays soft beams of sunlit haze over the picture (High and Ultra). Numbers come from Atmosphere.Look.cs as globals.
    /// </summary>
    public sealed class LookHazeFeature : ScriptableRendererFeature
    {
        private HazePass _pass;
        private Material _material;
        private bool _missing;

        public override void Create()
        {
            _pass = new HazePass { renderPassEvent = RenderPassEvent.BeforeRenderingTransparents };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (renderingData.cameraData.cameraType != CameraType.Game || !renderingData.cameraData.postProcessEnabled) return;
            if (Settings.Graphics < GraphicsPreset.High || Shader.GetGlobalVector("_LookShaft").z <= 0.001f) return;
            if (_material == null)
            {
                if (_missing) return;
                Shader shader = Resources.Load<Shader>("Look/Shaders/LookHaze");
                if (shader == null || !shader.isSupported) { _missing = true; return; }
                _material = CoreUtils.CreateEngineMaterial(shader);
            }
            if (_pass == null) Create();
            _pass.Material = _material;
            _pass.ConfigureInput(ScriptableRenderPassInput.Depth);
            renderer.EnqueuePass(_pass);
        }

        protected override void Dispose(bool disposing)
        {
            CoreUtils.Destroy(_material);
            _material = null;
            _missing = false;
        }

        private sealed class HazePass : ScriptableRenderPass
        {
            public Material Material;

            private sealed class PassData
            {
                public Material Material;
                public TextureHandle Source;
            }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
            {
                UniversalResourceData resources = frameData.Get<UniversalResourceData>();
                UniversalCameraData camera = frameData.Get<UniversalCameraData>();
                if (Material == null || resources.isActiveTargetBackBuffer || !resources.cameraDepthTexture.IsValid()) return;
                int w = Mathf.Max(1, camera.cameraTargetDescriptor.width / 2), h = Mathf.Max(1, camera.cameraTargetDescriptor.height / 2);
                TextureDesc desc = new TextureDesc(w, h)
                {
                    format = GraphicsFormat.R16G16B16A16_SFloat,
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp,
                    clearBuffer = false,
                    name = "Look Haze"
                };
                TextureHandle half = graph.CreateTexture(desc);
                Material.SetVector("_LookHazeTexel", new Vector4(1f / w, 1f / h, w, h));
                using (IRasterRenderGraphBuilder builder = graph.AddRasterRenderPass("Look Haze March", out PassData data))
                {
                    data.Material = Material;
                    builder.UseTexture(resources.cameraDepthTexture);
                    if (resources.mainShadowsTexture.IsValid()) builder.UseTexture(resources.mainShadowsTexture);
                    builder.SetRenderAttachment(half, 0);
                    builder.AllowPassCulling(false);
                    builder.SetRenderFunc((PassData d, RasterGraphContext c) => Blitter.BlitTexture(c.cmd, new Vector4(1f, 1f, 0f, 0f), d.Material, 0));
                }
                using (IRasterRenderGraphBuilder builder = graph.AddRasterRenderPass("Look Haze Blend", out PassData data))
                {
                    data.Material = Material;
                    data.Source = half;
                    builder.UseTexture(half);
                    builder.UseTexture(resources.cameraDepthTexture);
                    builder.SetRenderAttachment(resources.activeColorTexture, 0, AccessFlags.ReadWrite);
                    builder.AllowPassCulling(false);
                    builder.SetRenderFunc((PassData d, RasterGraphContext c) => Blitter.BlitTexture(c.cmd, d.Source, new Vector4(1f, 1f, 0f, 0f), d.Material, 1));
                }
            }
        }
    }
}
#endif
