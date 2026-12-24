// Look Revamp landmark light at night: the soft pool round the foot and the wide faint beam over the tip. It is laid over
// the picture (it covers a little and adds a little), so it keeps its colour instead of burning to white. The shape comes
// from the mesh: uv is a soft round spot (a row of it for the beam), vertex colour is the tint and the strength.
Shader "NeonSyndicate/Look Landmark Glow"
{
    Properties
    {
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        _Strength("Brightness", Range(0,3)) = 1
        _Cover("How much it covers what is behind", Range(0,1)) = 0.45
        [MainTexture] _BaseMap("Unused", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Name "Glow"
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor, _BaseMap_ST;
            float _Strength, _Cover;
            CBUFFER_END
            #include "LookCommon.hlsl"
            struct A { float4 p:POSITION; float4 c:COLOR; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos:SV_POSITION; float4 c:TEXCOORD0; float2 uv:TEXCOORD1; float fog:TEXCOORD2; };
            V Vert(A i)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(i);
                o.pos = TransformObjectToHClip(i.p.xyz);
                o.c = i.c;
                o.uv = i.uv;
                o.fog = ComputeFogFactor(o.pos.z);
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                float r = saturate(1.0 - length(i.uv * 2.0 - 1.0));
                // Soft all the way: no line where it ends, the middle only a little stronger than the rest.
                float a = r * r * r * (1.6 - 0.6 * r) * i.c.a * _BaseColor.a * saturate(_LookWeather.y * 1.6 - 0.3);
                a *= saturate(ComputeFogIntensity(i.fog));
                float3 c = i.c.rgb * _BaseColor.rgb * a * _Strength;
                // A cap would make a flat disc with an edge: the light bends towards its limit instead, and goes down as the eye opens.
                c *= LookEyeDim(0.7);
                return half4(c / (1.0 + c * 0.55), a * _Cover);
            }
            ENDHLSL
        }
    }
}
