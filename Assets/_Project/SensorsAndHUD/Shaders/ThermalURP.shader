Shader "Alaca/Sensors/ThermalURP"
{
    Properties
    {
        _SensorMode ("Sensor Mode (0=EO, 1=FLIR-W, 2=FLIR-B, 3=NVG)", Float) = 0
        _ThermalContrast ("Thermal Contrast", Range(0.5, 3.0)) = 1.45
        _NvgGain ("NVG Gain", Range(0.5, 4.0)) = 2.2
        _NvgNoise ("NVG Grain", Range(0.0, 0.35)) = 0.12
        _VignetteStrength ("Vignette Strength", Range(0.0, 1.0)) = 0.35
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off
        Cull Off
        ZTest Always

        Pass
        {
            Name "AlacaThermalNVGPass"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float _SensorMode;
            float _AlacaSensorMode;
            float _ThermalContrast;
            float _NvgGain;
            float _NvgNoise;
            float _VignetteStrength;

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                half4 col = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);

                float mode = max(_SensorMode, _AlacaSensorMode);
                if (mode < 0.5)
                {
                    return col;
                }

                float luma = dot(col.rgb, float3(0.299, 0.587, 0.114));
                float2 centered = uv - 0.5;
                float vignette = 1.0 - dot(centered, centered) * 2.2 * _VignetteStrength;

                // Mode 1: FLIR White-Hot | Mode 2: FLIR Black-Hot
                if (mode < 2.5)
                {
                    // Kırmızı/parlak kanallar ısı imzasına daha yüksek ağırlık verir
                    float heat = saturate((luma * 0.65 + col.r * 0.55 - 0.15) * _ThermalContrast);
                    if (mode > 1.5)
                    {
                        heat = 1.0 - heat;
                    }

                    // Hafif termal sensör gürültüsü
                    float grain = (Hash21(uv * 512.0 + _Time.y * 23.0) - 0.5) * 0.04;
                    heat = saturate(heat + grain);

                    half3 thermalCol = lerp(half3(0.04, 0.06, 0.09), half3(0.97, 0.98, 1.0), heat);
                    return half4(thermalCol * vignette, 1.0);
                }

                // Mode 3: Gece Görüşü (NVG Fosfor Yeşili)
                float grainNvg = (Hash21(uv * 640.0 + _Time.y * 60.0) - 0.5) * _NvgNoise;
                float amplified = saturate(pow(luma, 0.72) * _NvgGain + grainNvg);
                half3 phosphor = half3(0.12, 0.95, 0.28) * amplified;
                return half4(phosphor * vignette, 1.0);
            }
            ENDHLSL
        }
    }
}
