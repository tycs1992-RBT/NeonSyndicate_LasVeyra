// Look Revamp rift: a torn hole in the air. The inside is deep space behind the tear (clouds and stars on three depths that
// shift with the view and turn slowly), the rim is a thin hot line, outside licks of violet light flicker and fade.
Shader "NeonSyndicate/Look Rift"
{
    Properties
    {
        [MainColor] _BaseColor("Glow", Color) = (0.62,0.22,1,1)
        _Hot("Hot rim", Color) = (1,0.86,1,1)
        _Deep("Deep inside", Color) = (0.018,0.008,0.05,1)
        _Half("Half width and height of the picture", Vector) = (1.9,5.4,0,0)
        _Open("How far it is open", Range(0,1)) = 1
        _Seed("Seed", Float) = 0
        [MainTexture] _BaseMap("Unused", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }
        Pass
        {
            Name "Rift"
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor, _Hot, _Deep, _Half, _BaseMap_ST;
            float _Open, _Seed;
            CBUFFER_END
            #include "LookCommon.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            struct A { float4 p : POSITION; };
            struct V { float4 pos : SV_POSITION; float3 ws : TEXCOORD0; float2 q : TEXCOORD1; float3 side : TEXCOORD2; };
            V Vert(A i)
            {
                V o;
                // The picture turns around its own upright axis so it always faces the player.
                float3 root = TransformObjectToWorld(float3(0,0,0));
                float3 to = GetCameraPositionWS() - root;
                to.y = 0.0;
                to = dot(to, to) > 1e-4 ? normalize(to) : float3(0,0,1);
                float3 side = normalize(cross(float3(0,1,0), to));
                float wide = length(TransformObjectToWorldDir(float3(1,0,0), false)), high = length(TransformObjectToWorldDir(float3(0,1,0), false));
                o.ws = root + side * i.p.x * wide + float3(0,1,0) * i.p.y * high;
                o.pos = TransformWorldToHClip(o.ws);
                o.q = float2(i.p.x / _Half.x, i.p.y / _Half.y);
                o.side = side;
                return o;
            }
            float2 Turn(float2 v, float a) { float s, c; sincos(a, s, c); return float2(v.x * c - v.y * s, v.x * s + v.y * c); }
            half4 Frag(V i) : SV_Target
            {
                float time = _LookWeather.w + _Seed * 7.3;
                float2 q = i.q;
                float t = saturate(q.y);
                // The outline: a leaf with a slight S, its edge torn by two sizes of noise that crawl along it.
                float4 big = LookN(float3(q.x * 0.35 + _Seed, q.y * 0.9, time * 0.045));
                float4 small = LookN(float3(q.x * 1.3, q.y * 3.1 - time * 0.06, time * 0.09 + _Seed));
                float bow = sin(t * 6.2832) * 0.07 + big.x * 0.07;
                float w = 0.40 * pow(max(sin(t * 3.14159), 1e-4), 0.75) * (0.75 + 0.25 * _Open) * _Open;
                float d = abs(q.x - bow) - w + big.y * 0.055 + small.x * 0.035;
                float3 view = normalize(GetCameraPositionWS() - i.ws);
                float2 slide = float2(dot(view, i.side), view.y);
                // Inside: three depths of cloud and stars around a slow whirl.
                float2 c = float2((q.x - bow) * _Half.x, (t - 0.46) * _Half.y);
                float3 deep = _Deep.rgb;
                [unroll] for (int k = 1; k <= 3; k++)
                {
                    float2 p = c - slide * (0.55 * k);
                    float r = length(p * float2(1.0, 0.62));
                    p = Turn(p, time * (0.16 - 0.03 * k) + 1.9 / (r + 0.55));
                    float cloud = LookN(float3(p * 0.16 * k, 0.37 * k + time * 0.012)).x * 0.6 + LookN(float3(p * 0.42 * k, 0.71 * k)).y * 0.4;
                    cloud = smoothstep(0.02, 0.72, cloud + 0.16);
                    deep += _BaseColor.rgb * cloud * (0.46 / k) * float3(1.0, 0.7, 1.05);
                    float2 cell = floor(p * (5.0 + 2.0 * k));
                    float2 in01 = frac(p * (5.0 + 2.0 * k)) - 0.5;
                    float star = step(0.955, LookHash(cell + k * 17.0)) * saturate(1.0 - length(in01) * 4.2);
                    deep += star * star * (0.5 + 0.5 * sin(time * 3.0 + cell.x * 5.1)) * float3(1.4, 1.2, 1.9);
                }
                float heart = exp(-length(c * float2(1.0, 0.7)) * 1.25);
                deep += heart * float3(0.52, 0.12, 0.44) * (0.85 + 0.15 * sin(time * 2.6));
                // The eye opens at night: the same light would wash the hole out.
                deep *= lerp(1.0, 0.55, _LookWeather.y);
                // Darker toward the rim, so the hole looks deep.
                deep *= lerp(0.55, 1.0, saturate(-d * 6.0));
                float inside = smoothstep(0.010, -0.014, d);
                float seam = exp(-abs(d) * 78.0);
                float lick = saturate(0.55 + 0.9 * LookN(float3(q.x * 0.8 - sign(q.x) * time * 0.10, q.y * 1.7 + time * 0.03, _Seed + 0.3)).z);
                float glow = exp(-max(d, 0.0) * 9.0) * lick;
                float frame = smoothstep(1.0, 0.72, abs(q.x)) * smoothstep(0.0, 0.05, t) * smoothstep(1.0, 0.95, t);
                float dist = length(GetCameraPositionWS() - i.ws);
                float gap = LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.pos)), _ZBufferParams) - i.pos.w;
                float soft = saturate(gap / 0.45), air = exp(-dist * 0.0022);
                inside *= frame * saturate(gap / 0.12);
                float3 light = _BaseColor.rgb * glow * (1.0 - inside) * 1.35 + lerp(_BaseColor.rgb, _Hot.rgb, 0.65) * seam * 2.7;
                float3 col = deep * inside + light * frame * soft;
                return half4(col * air, inside * lerp(0.9, 1.0, air));
            }
            ENDHLSL
        }
    }
}
