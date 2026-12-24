// Look Revamp, crystal battle: the signs on the ground before an attack lands. Plain painted light: the colour of every
// corner comes with the mesh, a dark colour covers the ground so the sign reads in bright sun, a bright one glows at night.
Shader "NeonSyndicate/Look Tell"
{
    Properties
    {
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        _Strength("Brightness", Range(0,8)) = 2.2
        [MainTexture] _BaseMap("Unused", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Name "Tell"
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            Offset -1, -1
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor, _BaseMap_ST;
            float _Strength;
            CBUFFER_END
            float _LookEye;
            struct A { float4 p : POSITION; float4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float4 c : COLOR; };
            V Vert(A i)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(i);
                o.pos = TransformObjectToHClip(i.p.xyz);
                o.c = i.c * _BaseColor;
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                // Cover by alpha, light by colour: a dark corner darkens the ground, a bright one adds its light on top.
                // The eye opens at night: the light goes down with it, or every sign would burn out white.
                return half4(i.c.rgb * i.c.a * (_Strength * pow(max(_LookEye, 1.0), -0.7)), i.c.a);
            }
            ENDHLSL
        }
    }
}
