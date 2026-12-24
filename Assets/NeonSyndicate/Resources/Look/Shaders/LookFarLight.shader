// Look Revamp: the lights of the city from far away (LookFarLights). Every star is four corners in one place; they are
// spread here, towards the eye, to the size of the lamp but never smaller than a pixel and a half. Near the eye the star is
// gone, there the real lamp is drawn. The colour is added, and goes down as the eye opens at night, so gold stays gold.
Shader "NeonSyndicate/Look Far Light"
{
    Properties
    {
        _Amount("How strong (0 by day)", Range(0,1)) = 0
        _Strength("Light", Range(0,8)) = 2.6
        [MainTexture] _BaseMap("Unused", 2D) = "white" {}
        [MainColor] _BaseColor("Unused", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-20" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Name "FarLight"
            Tags { "LightMode"="UniversalForward" }
            Blend One One, Zero One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST, _BaseColor;
            float _Amount, _Strength;
            CBUFFER_END
            float _LookEye;
            struct A { float4 p : POSITION; float4 c : COLOR; float4 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float3 c : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            V Vert(A i)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 ws = TransformObjectToWorld(i.p.xyz), to = _WorldSpaceCameraPos - ws;
                float d = max(length(to), 0.01);
                // One pixel of the picture in metres at this distance.
                float pixel = 2.0 * d / max(abs(UNITY_MATRIX_P._m11) * _ScreenParams.y, 1.0);
                float size = max(i.uv.z, pixel * 1.15), kept = saturate(i.uv.z / size);
                float shown = smoothstep(55.0, 110.0, d) * _Amount;
                // They come up one after the other at dusk and tremble a little in the far air.
                shown *= saturate((_Amount * 1.6 - i.uv.w * 0.6) * 2.0);
                float air = 0.30 + 0.70 * exp(-d / 1100.0), tremble = 1.0 - 0.22 * saturate(d / 700.0) * (0.5 + 0.5 * sin(_Time.y * (2.0 + 3.0 * i.uv.w) + i.uv.w * 40.0));
                float3 right = UNITY_MATRIX_V[0].xyz, up = UNITY_MATRIX_V[1].xyz;
                // A little towards the eye, so the glass and the post in front of a lamp do not hide it.
                ws += to / d * min(1.6, d * 0.02) + (right * i.uv.x + up * i.uv.y) * size * 3.2;
                o.pos = shown > 0.003 ? TransformWorldToHClip(ws) : float4(2.0, 2.0, 2.0, 1.0);
                o.c = i.c.rgb * _Strength * shown * air * tremble * lerp(0.42, 1.0, kept) * pow(max(_LookEye, 1.0), -0.62);
                o.uv = i.uv.xy;
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                float2 q = abs(i.uv);
                float r = length(i.uv);
                // A cut spark: a small full heart, four thin rays, hardly any haze.
                float heart = smoothstep(0.34, 0.20, r), ray = saturate(1.0 - (q.x + q.y)) * saturate(1.0 - min(q.x, q.y) * 14.0), haze = pow(saturate(1.0 - r), 3.0) * 0.16;
                return half4(min(i.c * (heart + ray * ray * 0.55 + haze), 12.0), 0.0);
            }
            ENDHLSL
        }
    }
}
