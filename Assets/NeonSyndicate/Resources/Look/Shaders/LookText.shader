// Look Revamp sign text: letters that belong to their wall. One-sided, hidden by whatever stands in front, hazy with
// distance. The engine's own text shader draws through walls and shows mirrored from behind.
Shader "NeonSyndicate/Look Text"
{
    Properties
    {
        _MainTex("Letters", 2D) = "white" {}
        [MainColor] _Color("Colour", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Name "Text"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Back
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST, _Color;
            CBUFFER_END
            // How far the eye is open (1 by day, about 3.5 on a dark night; 0 when nobody set it). Inlaid letters keep
            // their colour at night instead of burning out to white.
            float _LookEye;
            struct A { float4 p : POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; float fog : TEXCOORD1; };
            V Vert(A i)
            {
                V o;
                o.pos = TransformObjectToHClip(i.p.xyz);
                o.c = i.c * _Color;
                o.uv = i.uv;
                o.fog = ComputeFogFactor(o.pos.z);
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                float a = i.c.a * SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a;
                clip(a - 0.004);
                return half4(MixFog(i.c.rgb * pow(max(_LookEye, 1.0), -0.9), i.fog), a);
            }
            ENDHLSL
        }
    }
}
