Shader "Alaca/Sensors/AnalogStatic"
{
    Properties
    {
        _JammingIntensity ("Jamming Intensity", Range(0.0, 1.0)) = 0.0
        _ScanlineDensity ("Scanline Density", Float) = 320.0
        _ChromaticShift ("Chromatic Shift", Range(0.0, 0.05)) = 0.015
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off
        Cull Off
        ZTest Always

        Pass
        {
            Name "AlacaEWStaticPass"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float _JammingIntensity;
            float _AlacaJammingIntensity;
            float _ScanlineDensity;
            float _ChromaticShift;

            float Hash12(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                float jam = saturate(max(_JammingIntensity, _AlacaJammingIntensity));

                if (jam <= 0.001)
                {
                    return SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);
                }

                // Rolling shutter / yatay senkronizasyon kayması (horizontal tear)
                float band = floor(uv.y * 42.0);
                float tearTrigger = step(1.0 - jam * 0.65, Hash12(float2(band, floor(_Time.y * 24.0))));
                float tearOffset = (Hash12(float2(band + 17.0, _Time.y * 19.0)) - 0.5) * 0.14 * jam * tearTrigger;

                // Dikey V-Sync kayması (yüksek karıştırmada)
                float vRoll = jam > 0.6 ? frac(_Time.y * (jam - 0.5) * 1.6) : 0.0;
                float2 distortedUV = float2(frac(uv.x + tearOffset), frac(uv.y + vRoll));

                // Analog renk ayrışması (RGB shift)
                float shift = _ChromaticShift * jam;
                half r = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, distortedUV + float2(shift, 0)).r;
                half g = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, distortedUV).g;
                half b = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, distortedUV - float2(shift, 0)).b;
                half3 video = half3(r, g, b);

                // Tarama çizgileri (scanlines)
                float scanline = 1.0 - (sin(uv.y * _ScanlineDensity * 6.28318 + _Time.y * 12.0) * 0.5 + 0.5) * 0.25 * jam;
                video *= scanline;

                // Analog karlanma (static snow)
                float staticNoise = Hash12(floor(uv * float2(480.0, 270.0)) + _Time.y * 137.0);
                float snowWeight = pow(jam, 1.35) * 0.85;
                half3 finalColor = lerp(video, half3(staticNoise, staticNoise, staticNoise), snowWeight);

                return half4(finalColor, 1.0);
            }
            ENDHLSL
        }
    }
}
