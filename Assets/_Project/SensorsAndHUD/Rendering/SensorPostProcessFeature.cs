using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace Alaca.SensorsAndHUD.Rendering
{
    /// <summary>
    /// URP Renderer Feature: Termal/NVG sensör katmanını ve Elektronik Harp (EW) analog parazit shader'ını
    /// kamera görüntüsüne tam ekran post-process olarak uygular (Unity 6 RenderGraph uyumlu).
    /// </summary>
    public class SensorPostProcessFeature : ScriptableRendererFeature
    {
        [System.Serializable]
        public class Settings
        {
            public RenderPassEvent InjectionPoint = RenderPassEvent.AfterRenderingPostProcessing;
            public Material ThermalMaterial;
            public Material AnalogStaticMaterial;
        }

        [SerializeField] private Settings settings = new();
        private SensorRenderPass _renderPass;

        public override void Create()
        {
            _renderPass = new SensorRenderPass(settings)
            {
                renderPassEvent = settings.InjectionPoint
            };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (renderingData.cameraData.cameraType != CameraType.Game)
            {
                return;
            }

            if (settings.ThermalMaterial == null && settings.AnalogStaticMaterial == null)
            {
                return;
            }

            renderer.EnqueuePass(_renderPass);
        }

        private sealed class SensorRenderPass : ScriptableRenderPass
        {
            private readonly Settings _settings;

            public SensorRenderPass(Settings settings)
            {
                _settings = settings;
                requiresIntermediateTexture = true;
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                var resourceData = frameData.Get<UniversalResourceData>();
                if (resourceData.isActiveTargetBackBuffer)
                {
                    return;
                }

                TextureHandle source = resourceData.activeColorTexture;
                var desc = renderGraph.GetTextureDesc(source);
                desc.clearBuffer = false;

                if (_settings.ThermalMaterial != null)
                {
                    desc.name = "_AlacaThermalTemp";
                    TextureHandle thermalTarget = renderGraph.CreateTexture(desc);
                    var blitParams = new RenderGraphUtils.BlitMaterialParameters(source, thermalTarget, _settings.ThermalMaterial, 0);
                    renderGraph.AddBlitPass(blitParams, "Alaca Thermal/NVG Pass");
                    source = thermalTarget;
                }

                if (_settings.AnalogStaticMaterial != null)
                {
                    desc.name = "_AlacaEWStaticTemp";
                    TextureHandle staticTarget = renderGraph.CreateTexture(desc);
                    var blitParams = new RenderGraphUtils.BlitMaterialParameters(source, staticTarget, _settings.AnalogStaticMaterial, 0);
                    renderGraph.AddBlitPass(blitParams, "Alaca EW Static Pass");
                    source = staticTarget;
                }

                resourceData.cameraColor = source;
            }
        }
    }
}
