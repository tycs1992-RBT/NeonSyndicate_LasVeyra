// Look Revamp flying life: the glass rays, the lantern moths and glass dragonflies, and the great drifter.
// One instanced draw for each kind. The wing beat is made here, in the vertex stage, from what the kit parts carry
// (tools/look/blender/kit_flyers.py):
//   colour r shade, g what it is made of (0 dark keratin, 1/3 stone, 2/3 moss, 1 glass of the family),
//   colour b own light, colour a how far the beat bends the corner,
//   uv.x the place across the span (signed), uv.y the place along the body (over 1: a tail or ribbon that sways).
// Each flyer brings _FlA (beat phase, beat speed, beat size in radians, own light) and _FlB (colour, held wing lift).
// Both sides of a face are drawn. Own light goes down as the eye opens at night (LookEyeDim), so it keeps its colour.
// With the keyword _FLYER_SHADOW the same shader lays the drifter's soft shadow on whatever lies under a box.
Shader "NeonSyndicate/Look Flyer"
{
    Properties
    {
        _Dark("Keratin", Color) = (0.030, 0.032, 0.040, 1)
        _Stone("Stone", Color) = (0.30, 0.28, 0.26, 1)
        _Moss("Moss and leaf", Color) = (0.15, 0.24, 0.07, 1)
        _Wave("Span lag, tail sway (m), tail lag, travelling light", Vector) = (2.2, 0.22, 1.6, 0)
        _Ribs("Ribs across the membrane", Float) = 5
        _Grain("Stone grain: 4 cells in 1 / this many metres", Float) = 0.125
        _DayGlow("Own light by day", Range(0, 2)) = 0.5
        _NightGlow("Own light at night", Range(0, 4)) = 1.25
        _EyeShare("How far the open eye dims it", Range(0, 1)) = 0.75
        _Shadow("Shadow: strength, colour", Color) = (0.30, 0.34, 0.46, 0.5)
        [HideInInspector] _SrcBlend("Src", Float) = 1
        [HideInInspector] _DstBlend("Dst", Float) = 0
        [HideInInspector] _ZWrite("ZWrite", Float) = 1
        [HideInInspector] _ZTest("ZTest", Float) = 4
        [HideInInspector] _Cull("Cull", Float) = 0
        [MainColor] _BaseColor("Unused", Color) = (1, 1, 1, 1)
        [MainTexture] _BaseMap("Unused", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-380" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Name "Flyer"
            Tags { "LightMode"="UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            ZTest [_ZTest]
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma multi_compile_local _ _FLYER_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Dark, _Stone, _Moss, _Wave, _Shadow, _BaseColor, _BaseMap_ST;
            float _Ribs, _Grain, _DayGlow, _NightGlow, _EyeShare, _SrcBlend, _DstBlend, _ZWrite, _ZTest, _Cull;
            CBUFFER_END
            UNITY_INSTANCING_BUFFER_START(FlyerProps)
                UNITY_DEFINE_INSTANCED_PROP(float4, _FlA)
                UNITY_DEFINE_INSTANCED_PROP(float4, _FlB)
            UNITY_INSTANCING_BUFFER_END(FlyerProps)
            #include "LookCommon.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            struct A
            {
                float4 p : POSITION; float3 n : NORMAL; float4 c : COLOR; float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct V
            {
                float4 pos : SV_POSITION; float3 ws : TEXCOORD0; float3 nw : TEXCOORD1; float4 c : TEXCOORD2;
                float2 uv : TEXCOORD3; float3 os : TEXCOORD4; float fog : TEXCOORD5;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            V Vert(A i)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_TRANSFER_INSTANCE_ID(i, o);
                float3 p = i.p.xyz, n = i.n;
            #ifndef _FLYER_SHADOW
                float4 a = UNITY_ACCESS_INSTANCED_PROP(FlyerProps, _FlA), b = UNITY_ACCESS_INSTANCED_PROP(FlyerProps, _FlB);
                float t = _Time.y;
                // The beat runs from the shoulder out: every corner turns about the spine, later the further out it is.
                float side = i.uv.x > 0.001 ? 1.0 : (i.uv.x < -0.001 ? -1.0 : 0.0);
                float ang = (a.z * sin(a.y * t + a.x - _Wave.x * abs(i.uv.x)) + b.a) * i.c.a * side;
                float cs = cos(ang), sn = sin(ang);
                p.xy = float2(p.x * cs - p.y * sn, p.x * sn + p.y * cs);
                n.xy = float2(n.x * cs - n.y * sn, n.x * sn + n.y * cs);
                // Tails and ribbons trail and sway, more the further back they are.
                float k = max(i.uv.y - 1.0, 0.0) * _Wave.y;
                p.y += k * sin(a.y * t + a.x - _Wave.z * i.uv.y);
                p.x += 0.6 * k * cos(a.y * 0.7 * t + a.x * 1.7 - _Wave.z * i.uv.y);
            #endif
                o.os = i.p.xyz;
                o.ws = TransformObjectToWorld(p);
                o.pos = TransformWorldToHClip(o.ws);
                o.nw = TransformObjectToWorldNormal(n);
                o.c = i.c;
                o.uv = i.uv;
                o.fog = ComputeFogFactor(o.pos.z);
                return o;
            }

            half4 Frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
            #ifdef _FLYER_SHADOW
                // The drifter's shadow: whatever the eye sees inside the box is dimmed in the outline of the body and
                // its two wings, soft at the rim. The sky and things outside the box stay as they are.
                float2 suv = GetNormalizedScreenSpaceUV(i.pos);
                float raw = SampleSceneDepth(suv);
            #if UNITY_REVERSED_Z
                clip(raw - 1e-7);
            #else
                clip(1.0 - 1e-7 - raw);
            #endif
                float3 q = TransformWorldToObject(ComputeWorldSpacePosition(suv, raw, UNITY_MATRIX_I_VP));
                clip(0.5 - abs(q.y));
                float2 f = q.xz * 2.0;
                float body = 1.0 - smoothstep(0.55, 1.0, length(float2(f.x * 3.2, f.y - 0.05)));
                float wings = 1.0 - smoothstep(0.55, 1.0, abs(f.x) * 1.02 + abs(f.y - 0.22 + 0.35 * abs(f.x)) * 2.6);
                float m = saturate(max(body, wings)) * _Shadow.a;
                return half4(lerp(float3(1, 1, 1), _Shadow.rgb, m), 1);
            #else
                float4 a = UNITY_ACCESS_INSTANCED_PROP(FlyerProps, _FlA), b = UNITY_ACCESS_INSTANCED_PROP(FlyerProps, _FlB);
                float3 tint = b.rgb;
                float3 N = normalize(i.nw) * (front ? 1.0 : -1.0);
                float3 view = GetCameraPositionWS() - i.ws;
                float3 Vd = view / max(length(view), 1e-3);
                float g = i.c.g, u = i.uv.x, v = i.uv.y;
                // What it is made of: keratin, stone, moss, and from two thirds on the glass of the family.
                float3 solid = g < 0.3333 ? lerp(_Dark.rgb, _Stone.rgb, saturate(g * 3.0)) : lerp(_Stone.rgb, _Moss.rgb, saturate(g * 3.0 - 1.0));
                solid *= 1.0 + 0.35 * LookN(i.os * _Grain).r;
                float share = saturate(g * 3.0 - 2.0);
                // The membrane: thin and clear between dark ribs that fan from the shoulder.
                float d = _Ribs > 0.5 ? abs(frac(v * _Ribs - abs(u) * 1.5) - 0.5) * 2.0 : 1.0;
                float3 glass = tint * (0.10 + 0.36 * smoothstep(0.0, 0.5, d));
                float3 albedo = lerp(solid, glass, share) * i.c.r;
                Light L = GetMainLight();
                float3 amb = max(SampleSH(N), 0.0);
                float ndl = dot(N, L.direction);
                // Glass takes light round its edge and lets the sun through from behind.
                float wrap = saturate(ndl * 0.5 + 0.5) * 0.55 + saturate(-ndl) * 0.9;
                float3 c = albedo * (amb + L.color * lerp(saturate(ndl), wrap, share));
                float fres = pow(1.0 - saturate(dot(N, Vd)), 4.0);
                c += share * fres * (amb * 1.5 + L.color * 0.25) * (0.5 + 0.5 * tint);
                float3 H = normalize(L.direction + Vd);
                c += share * pow(saturate(dot(N, H)), 60.0) * 0.6 * L.color;
                // Own light: the crystal ridge, the lantern, the belly. On the drifter a slow band travels from the
                // nose to the tail between dark pleats.
                float glow = i.c.b;
                if (_Wave.w > 0.5)
                {
                    float pulse = pow(0.5 + 0.5 * sin(6.2832 * (v * 1.6 - _Time.y * 0.07)), 10.0);
                    float groove = 0.5 + 0.5 * cos(u * 44.0);
                    glow *= (0.05 + pulse) * (0.15 + 0.85 * groove * groove);
                }
                float night = saturate(_LookWeather.y);
                float3 own = tint * glow * a.w * lerp(_DayGlow, _NightGlow * LookEyeDim(_EyeShare), night);
                // Laid over the body, not added to it: by day the light stays a colour beside the dark spine.
                c = c * (1.0 - 0.6 * saturate(glow)) + own;
                c = MixFog(c, InitializeInputDataFog(float4(i.ws, 1.0), i.fog));
                return half4(c, 1);
            #endif
            }
            ENDHLSL
        }
    }
    Fallback Off
}
