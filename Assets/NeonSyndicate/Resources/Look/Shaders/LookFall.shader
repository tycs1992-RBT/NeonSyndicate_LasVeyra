// Look Revamp: falling water (LookCourt.cs). Thin jets from the spouts of a fountain and the foam where they land. The second
// texture coordinate of a jet is the time its water has been falling, so the pattern stretches by itself as it gets faster.
// Vertex colour: r a number of its own, g 0 jet or 1 foam, b how far down it is, a strength. Laid over the picture, not added.
Shader "NeonSyndicate/Look Fall"
{
    Properties
    {
        [MainColor] _BaseColor("Water", Color) = (0.62,0.76,0.80,1)
        _Foam("Foam", Color) = (0.90,0.94,0.96,1)
        _Cover("How much it covers", Range(0,1)) = 0.8
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Name "Fall"
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor, _Foam;
            float _Cover;
            CBUFFER_END
            #include "LookCommon.hlsl"
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; float4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float3 ws : TEXCOORD0; float3 uv : TEXCOORD1; float4 c : COLOR; float3 n : TEXCOORD2; };
            V Vert(A i)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(i);
                o.ws = TransformObjectToWorld(i.p.xyz);
                o.pos = TransformWorldToHClip(o.ws);
                o.uv = float3(i.uv, ComputeFogFactor(o.pos.z));
                o.c = i.c;
                o.n = TransformObjectToWorldNormal(i.n);
                return o;
            }
            float Hash1(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Soft(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash1(i), Hash1(i + float2(1, 0)), f.x), lerp(Hash1(i + float2(0, 1)), Hash1(i + 1.0), f.x), f.y);
            }
            half4 Frag(V i) : SV_Target
            {
                float t = _LookWeather.w, own = i.c.r * 37.0, a, foam;
                if (i.c.g < 0.5)
                {
                    // The jet: threads along it that a drop carries with it, whole at the spout and torn further down.
                    float q = i.uv.y - t, x = i.uv.x;
                    float sway = (Soft(float2(q * 5.0, own)) - 0.5) * 0.5 * i.c.b;
                    float threads = Soft(float2((x + sway) * 2.6 + own, q * 15.0)) * 0.55 + Soft(float2((x + sway) * 6.5 - own, q * 34.0)) * 0.45;
                    float wide = 0.78 + 0.22 * Soft(float2(q * 11.0, own + 3.0)) - 0.10 * i.c.b;
                    float body = 1.0 - smoothstep(wide * 0.62, wide, abs(x + sway));
                    float torn = smoothstep(0.20 + 0.36 * i.c.b, 0.62 + 0.20 * i.c.b, threads + 0.30);
                    a = body * lerp(0.55, 1.0, threads) * torn;
                    foam = saturate(threads * 1.5 - 0.45) * (0.45 + 0.55 * i.c.b);
                }
                else
                {
                    // The foam: a boiling middle and rings that run out of it.
                    float r = length(i.uv.xy), ang = atan2(i.uv.y, i.uv.x);
                    float boil = Soft(i.uv.xy * 5.0 + float2(own, -t * 2.1)) * 0.6 + Soft(i.uv.xy * 11.0 + float2(-t * 3.0, own)) * 0.5;
                    float middle = (1.0 - smoothstep(0.10, 0.50, r + (boil - 0.5) * 0.4)) * smoothstep(0.25, 0.75, boil + 0.25);
                    float rings = pow(saturate(0.5 + 0.5 * sin((r * 3.4 - t * 1.7 + own) * 6.2831 + sin(ang * 3.0 + own) * 0.7)), 6.0) * (1.0 - smoothstep(0.35, 1.0, r)) * smoothstep(0.12, 0.4, r);
                    a = saturate(middle + rings * 0.30);
                    foam = saturate(middle * 1.2 + 0.4);
                }
                // Seen along its own plane a ribbon would be a line: it fades there and the crossed one carries the jet.
                float3 to = _WorldSpaceCameraPos - i.ws, plane = cross(ddy(i.ws), ddx(i.ws));
                float far = length(to);
                a *= i.c.g > 0.5 ? 1.0 : smoothstep(0.05, 0.45, abs(dot(plane, to)) / max(far * length(plane), 1e-7));
                a *= i.c.a * _Cover * smoothstep(0.15, 0.7, far);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.ws));
                float3 sky = SampleSH(float3(0.0, 1.0, 0.0)), look = -to / max(far, 1e-4);
                // Water lights up when the sun stands behind it.
                float through = pow(saturate(dot(look, sun.direction)), 6.0);
                float3 light = sky * 0.95 + sun.color * sun.shadowAttenuation * (0.30 + 0.9 * through) + LookPools(i.ws, float3(0.0, 1.0, 0.0)) * LookEyeDim(0.75);
                if (_LookMoon.w > 0.001) light += _LookMoon.rgb * 0.8 * (1.0 - _LookInside);
                float3 col = lerp(_BaseColor.rgb, _Foam.rgb, foam) * light;
                col = LookFog(col, i.ws, InitializeInputDataFog(float4(i.ws, 1.0), i.uv.z));
                a = saturate(a);
                return half4(min(col, 40.0) * a, a);
            }
            ENDHLSL
        }
    }
}
