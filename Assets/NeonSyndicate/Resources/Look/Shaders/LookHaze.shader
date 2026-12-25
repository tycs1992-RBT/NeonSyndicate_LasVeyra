// Look Revamp air: sunlight made visible. Pass 0 walks each view ray at half size and asks the sun's shadow map where the
// air is lit, so soft beams pour through arches and between towers. Pass 1 lays the result over the picture.
Shader "Hidden/NeonSyndicate/Look Haze"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
        TEXTURE3D(_LookNoise); SAMPLER(sampler_LookNoise);
        float4 _LookShaft;   // x density per metre, y how fast it thins with height, z strength, w how far it is walked
        float4 _LookAir, _LookWeather, _LookHazeTexel;
        ENDHLSL
        Pass
        {
            Name "March"
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.texcoord;
                float dz = SampleSceneDepth(uv);
                float3 cam = GetCameraPositionWS(), d = ComputeWorldSpacePosition(uv, dz, UNITY_MATRIX_I_VP) - cam;
                float len = length(d);
                d /= max(len, 1e-3);
                if (dz == UNITY_RAW_FAR_CLIP_VALUE) len = 4000;
                float reach = min(len, _LookShaft.w);
                float j = InterleavedGradientNoise(i.positionCS.xy, (int)((uint)(_Time.y * 60) % 16u));
                float mu = dot(d, _MainLightPosition.xyz), g = 0.62;
                float phase = (1 - g * g) / pow(max(1e-3, 1 + g * g - 2 * g * mu), 1.5) * 0.25 + 0.10;
                float lit = 0, T = 1, prev = 0;
                const int N = 14;
                [loop] for (int k = 0; k < N; k++)
                {
                    float f = (k + j) / N, t = reach * f * f, dt = t - prev;
                    prev = t;
                    float3 p = cam + d * t;
                    float puff = SAMPLE_TEXTURE3D_LOD(_LookNoise, sampler_LookNoise, p * float3(0.021, 0.055, 0.021) + float3(_LookWeather.w * 0.004, 0, 0), 0).r;
                    float dens = _LookShaft.x * exp(-max(0, p.y) * _LookShaft.y) * (0.35 + 1.3 * puff);
                    float s = MainLightRealtimeShadow(TransformWorldToShadowCoord(p));
                    s = lerp(s, 1, GetMainLightShadowFade(p));
                    float a = 1 - exp(-dens * dt);
                    lit += T * a * s;
                    T *= 1 - a;
                }
                // Towards the sun the air is gold. Everywhere else it throws back the light of the sky: with the sun's own orange
                // on every ray all shade in the world turned brown. A low sun keeps some gold all round.
                float3 sun = _MainLightColor.rgb * _LookAir.rgb;
                float low = saturate((_LookShaft.x - 0.003) * 200.0), gold = lerp(smoothstep(0.30, 0.95, mu), 1.0, 0.35 * low);
                float3 tone = lerp(dot(sun, float3(0.30, 0.59, 0.11)) * float3(0.80, 0.97, 1.20), sun, gold);
                return half4(tone * (lit * phase * _LookShaft.z), lerp(1, T, 0.6));
            }
            ENDHLSL
        }
        Pass
        {
            Name "Blend"
            Blend One SrcAlpha, Zero One
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.texcoord;
                float here = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
                float4 sum = 0;
                float w = 1e-4;
                [loop] for (int y = -1; y <= 1; y++)
                    [loop] for (int x = -1; x <= 1; x++)
                    {
                        float2 o = uv + float2(x, y) * _LookHazeTexel.xy * 1.3;
                        float there = LinearEyeDepth(SampleSceneDepth(o), _ZBufferParams);
                        float k = exp(-abs(there - here) / (0.06 * here + 0.05)) * (x == 0 && y == 0 ? 1.6 : 1.0);
                        sum += SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, o, 0) * k;
                        w += k;
                    }
                return sum / w;
            }
            ENDHLSL
        }
    }
    Fallback Off
}
