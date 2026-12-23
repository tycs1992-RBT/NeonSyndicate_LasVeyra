// Look Revamp water, used by every river, canal, pond, fountain and pool: colour that deepens with the depth of water in
// front of the bed, a bent view of the bed, light patterns on it, reflections of what is on screen with the sky behind
// them, moving ripples with calm and busy patches, sun sparkle, foam where it meets stone, and rings in the rain.
Shader "NeonSyndicate/Look Water"
{
    Properties
    {
        _Shallow("Light kept per metre", Vector) = (0.52,0.80,0.62,1)
        _Scatter("Water glow colour", Vector) = (0.032,0.098,0.064,1)
        _Density("Depth density", Range(0,6)) = 1.5
        _ScatterDensity("Glow density", Range(0,6)) = 1.1
        _RippleA("Large ripple size (m)", Float) = 0.85
        _RippleB("Small ripple size (m)", Float) = 0.26
        _Height("Ripple strength", Range(0,2)) = 0.9
        _Refract("Refraction", Range(0,1)) = 0.09
        _Reflect("Reflection strength", Range(0,1.5)) = 1
        _Sparkle("Sun sparkle", Range(0,60)) = 22
        _Foam("Foam", Range(0,2)) = 1.0
        _Caustic("Light on the bed", Range(0,3)) = 0.6
        _Flow("Flow direction", Vector) = (0.42,-0.10,0,0)
        [HDR] _EmissionColor("Own light", Color) = (0,0,0,1)
        [MainColor] _BaseColor("Unused", Color) = (1,1,1,1)
        // Older code asks every material for these maps and refuses its art without them; they are carried, not drawn.
        [HideInInspector] _MetallicGlossMap("Packed map of older materials", 2D) = "white" {}
        [HideInInspector] _DetailAlbedoMap("Detail of older materials", 2D) = "grey" {}
        [HideInInspector] _DetailNormalMap("Detail normal of older materials", 2D) = "bump" {}
        [HideInInspector][Normal] _BumpMap("Normal of older materials", 2D) = "bump" {}
        [MainTexture] _BaseMap("Unused", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-100" "RenderType"="Transparent" }
        Pass
        {
            Name "Water"
            Tags { "LightMode"="UniversalForward" }
            ZWrite On
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Shallow, _Scatter, _Flow, _EmissionColor, _BaseColor, _BaseMap_ST;
            float _Density, _ScatterDensity, _RippleA, _RippleB, _Height, _Refract, _Reflect, _Sparkle, _Foam, _Caustic;
            CBUFFER_END
            #include "LookCommon.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            struct A { float4 p : POSITION; float3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float3 ws : TEXCOORD0; float fog : TEXCOORD1; float up : TEXCOORD2; };
            V Vert(A i)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(i);
                o.ws = TransformObjectToWorld(i.p.xyz);
                o.pos = TransformWorldToHClip(o.ws);
                o.fog = ComputeFogFactor(o.pos.z);
                o.up = abs(TransformObjectToWorldNormal(i.n).y);
                return o;
            }

            float2 H2(float2 p) { p = float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3))); return frac(sin(p) * 43758.5453); }
            // Gradient noise with its slope: value, d/dx, d/dy.
            float3 GN(float2 p)
            {
                float2 i = floor(p), f = frac(p), u = f * f * f * (f * (f * 6 - 15) + 10), du = 30 * f * f * (f * (f - 2) + 1);
                float2 a = H2(i) * 2 - 1, b = H2(i + float2(1, 0)) * 2 - 1, c = H2(i + float2(0, 1)) * 2 - 1, d = H2(i + 1) * 2 - 1;
                float va = dot(a, f), vb = dot(b, f - float2(1, 0)), vc = dot(c, f - float2(0, 1)), vd = dot(d, f - 1);
                return float3(va + u.x * (vb - va) + u.y * (vc - va) + u.x * u.y * (va - vb - vc + vd),
                    a + u.x * (b - a) + u.y * (c - a) + u.x * u.y * (a - b - c + d) + du * (u.yx * (va - vb - vc + vd) + float2(vb, vc) - va));
            }
            float2 Slope(float2 p, float dist)
            {
                float t = _LookWeather.w;
                float2 F = _Flow.xy, s = 0;
                float2x2 R = float2x2(0.97, 0.24, -0.24, 0.97);
                float2 q = mul(R, p), warp = GN(p * 0.9 + t * 0.11).yz * 0.10;
                float3 a = GN((q + warp - F * t * 0.55) * float2(1, 2.1) / _RippleA);
                s += mul(a.yz * float2(1, 2.1), R) * 0.105;
                float3 b = GN((p * float2(1.7, 1) + warp + F.yx * t * 0.42 + 3.7) / _RippleA * 1.35);
                s += b.yz * float2(1.7, 1) * 0.055;
                float k = saturate(1 - dist / 34);
                UNITY_BRANCH if (k > 0.01)
                {
                    float3 c = GN((q - F * t * 0.9 + 9) * float2(1, 1.8) / _RippleB);
                    s += mul(c.yz * float2(1, 1.8), R) * 0.045 * k;
                    float3 d = GN((p + F * t * 0.7 + 1.3) / _RippleB * 2.1);
                    s += d.yz * 0.024 * k * k;
                }
                float3 l = GN(p * 0.16 + t * 0.07);
                s *= 0.48 + 1.0 * saturate(l.x * 1.5 + 0.5);
                s /= 1.0 + dist * 0.012;
                if (_LookWeather.z > 0.01 && _LookInside < 0.5) s += LookRipples(p, t) * 0.30 * _LookWeather.z * k;
                return s * _Height;
            }
            float Caustic(float2 p)
            {
                float t = _LookWeather.w * 0.55;
                float2 w = GN(p * 1.1 + t * 0.5).yz * 0.22;
                float a = abs(GN((p + w) * 2.3 + t * 0.45).x), b = abs(GN((p - w) * 2.9 - t * 0.38 + 5).x);
                return pow(saturate(1 - 2.6 * min(a, b) - 0.35 * (a + b)), 5) * 2.4;
            }
            float DepthAt(float2 uv) { return SAMPLE_TEXTURE2D_X_LOD(_CameraDepthTexture, sampler_PointClamp, uv, 0).r; }
            float3 ColorAt(float2 uv) { return SAMPLE_TEXTURE2D_X_LOD(_CameraOpaqueTexture, sampler_LinearClamp, uv, 0).rgb; }
            // Walks the reflected ray through the depth picture. rgb what it hit, a how sure it is.
            float4 ScreenReflection(float3 ws, float3 r, float dist, float jitter)
            {
                float len = 0.30 + dist * 0.035;
                float3 p = ws + r * len * (0.4 + jitter), prev = ws;
                float4x4 vp = GetWorldToHClipMatrix();
                [loop] for (int i = 0; i < 24; i++)
                {
                    float4 h = mul(vp, float4(p, 1));
                    if (h.w <= 0.01) break;
                    #if UNITY_UV_STARTS_AT_TOP
                    h.y = -h.y;
                    #endif
                    float2 uv = h.xy / h.w * 0.5 + 0.5;
                    if (any(uv <= 0.001) || any(uv >= 0.999)) break;
                    float gap = h.w - LinearEyeDepth(DepthAt(uv), _ZBufferParams);
                    if (gap > 0 && gap < len * 2.2 + 0.4)
                    {
                        float3 a = prev, b = p;
                        [loop] for (int j = 0; j < 5; j++)
                        {
                            float3 m = (a + b) * 0.5;
                            float4 hm = mul(vp, float4(m, 1));
                            #if UNITY_UV_STARTS_AT_TOP
                            hm.y = -hm.y;
                            #endif
                            float2 um = hm.xy / hm.w * 0.5 + 0.5;
                            if (hm.w - LinearEyeDepth(DepthAt(um), _ZBufferParams) > 0) { b = m; uv = um; } else a = m;
                        }
                        float2 e = min(uv, 1 - uv);
                        return float4(ColorAt(uv), saturate(e.x * 9) * saturate(e.y * 9) * saturate(1.3 - i / 24.0));
                    }
                    prev = p;
                    p += r * len;
                    len *= 1.24;
                }
                return 0;
            }

            half4 Frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                float2 uv = GetNormalizedScreenSpaceUV(i.pos);
                float3 view = GetCameraPositionWS() - i.ws;
                float dist = length(view);
                view /= dist;
                float2 s = Slope(i.ws.xz, dist) * i.up;
                float3 N = normalize(float3(-s.x, 1, -s.y));
                if (view.y < 0) N = -N;
                float ld0 = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams), me = i.pos.w;
                // Bend the view of the bed, but never pull in things that stand in front of the water.
                float2 off = s * _Refract * saturate((ld0 - me) * 1.5) * float2(1, 1.4) / (1 + dist * 0.12), ruv = uv + off;
                float ld = LinearEyeDepth(SampleSceneDepth(ruv), _ZBufferParams);
                if (ld < me + 0.02) { ruv = uv; ld = ld0; }
                float3 bed = ComputeWorldSpacePosition(ruv, SampleSceneDepth(ruv), UNITY_MATRIX_I_VP);
                float deep = max(0, i.ws.y - bed.y), path = min(max(0, distance(bed, i.ws)), deep * 3.2 + 0.02);
                Light L = GetMainLight(TransformWorldToShadowCoord(i.ws), i.ws, 1);
                float sh = L.shadowAttenuation;
                float3 amb = SampleSH(float3(0, 1, 0));
                float3 col = SampleSceneColor(ruv);
                col *= 1 + _Caustic * (Caustic(bed.xz + s * 0.3) - 0.22) * sh * saturate(deep * 3) * exp(-deep * 1.1) * saturate(1 - dist / 26) * saturate(dot(L.color, 0.4));
                float3 T = pow(max(_Shallow.rgb, 0.001), path * _Density);
                float3 glow = _Scatter.rgb * (amb * 1.7 + L.color * (0.35 + 0.65 * sh) * 0.8) + _EmissionColor.rgb;
                col = col * T + glow * (1 - exp(-path * _ScatterDensity));
                // Reflections: what the screen shows first, the sky where it does not.
                float calm = 0.85 / (1.0 + dist * 0.05);
                float3 Nr = normalize(float3(-s.x * calm, 1, -s.y * calm)), R = reflect(-view, Nr);
                R.y = abs(R.y) + 0.01;
                R = normalize(R);
                float3 env = GlossyEnvironmentReflection(R, 0.10, 1);
                float4 hit = ScreenReflection(i.ws, R, dist, InterleavedGradientNoise(i.pos.xy, (int)((uint)(_LookWeather.w * 60) % 16u)));
                float3 refl = lerp(env, hit.rgb, hit.a) * _Reflect;
                float fres = 0.02 + 0.98 * pow(1 - saturate(dot(view, N)), 5);
                col = lerp(col, refl, saturate(fres));
                // Sparkle: narrow glints that switch on and off.
                float3 H = normalize(L.direction + view);
                float2 s2 = s + GN(i.ws.xz * 19 + _LookWeather.w * 1.2).yz * 0.05 + GN(i.ws.xz * 43 - _LookWeather.w * 1.7).yz * 0.035;
                float3 Ns = normalize(float3(-s2.x * 1.5, 1, -s2.y * 1.5));
                col += L.color * sh * min(pow(saturate(dot(Ns, H)), 900) * _Sparkle, 14);
                // Foam against stone and legs, broken up by noise.
                float3 b0 = ComputeWorldSpacePosition(uv, SampleSceneDepth(uv), UNITY_MATRIX_I_VP);
                float vd = max(0, i.ws.y - b0.y);
                float fn = GN(i.ws.xz * 5 + _LookWeather.w * 0.25).x * 0.6 + GN(i.ws.xz * 15 - _LookWeather.w * 0.4).x * 0.5;
                float edge = smoothstep(0.14, 0.02, vd + fn * 0.07) * smoothstep(-0.25, 0.35, fn);
                float ring = smoothstep(0.10, 0.0, abs(vd - 0.13 - 0.03 * sin(_LookWeather.w * 1.1 + i.ws.x * 2) + fn * 0.05) - 0.004) * 0.30 * smoothstep(0, 0.4, fn);
                col = lerp(col, (amb * 0.9 + L.color * sh * 0.55) * float3(0.62, 0.66, 0.60), saturate((edge + ring) * _Foam) * 0.75);
                col = lerp(SampleSceneColor(uv) * 0.72, col, saturate(vd * 18));
                col = LookFog(col, i.ws, InitializeInputDataFog(float4(i.ws, 1), i.fog));
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
