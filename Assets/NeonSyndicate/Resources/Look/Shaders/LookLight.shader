// Look Revamp, crystal battle: painted light. The colour of every corner comes with the mesh, a soft picture may shape it,
// and the blend decides if it lies over the picture or is added to it. The eye opens up at night (NeonUrpPost), which made
// every light of the battle burn out white: here the light goes down as the eye opens, so an orange stays an orange.
Shader "NeonSyndicate/Look Light"
{
    Properties
    {
        [MainColor][HDR] _BaseColor("Colour", Color) = (1,1,1,1)
        [MainTexture] _BaseMap("Shape", 2D) = "white" {}
        _EyeShare("How much it follows the eye", Range(0,1)) = 0.75
        // Shafts of light are crossed sheets: from this place on in the picture they fade when one looks along them or stands in them.
        _Sheet("Sheets begin here in the picture (2 is none)", Range(-1,2)) = 2
        [HideInInspector] _SrcBlend("Source", Float) = 5
        [HideInInspector] _DstBlend("Target", Float) = 1
        [HideInInspector] _Cull("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Name "Light"
            Tags { "LightMode"="UniversalForward" }
            Blend [_SrcBlend] [_DstBlend], One OneMinusSrcAlpha
            ZWrite Off
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor, _BaseMap_ST;
            float _EyeShare, _Sheet, _SrcBlend, _DstBlend, _Cull;
            CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            float _LookEye;
            struct A { float4 p : POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float4 c : COLOR; float3 uv : TEXCOORD0; float3 ws : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            V Vert(A i)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.ws = TransformObjectToWorld(i.p.xyz);
                o.pos = TransformWorldToHClip(o.ws);
                o.c = i.c * _BaseColor;
                o.uv = float3(TRANSFORM_TEX(i.uv, _BaseMap), ComputeFogFactor(o.pos.z));
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                float4 c = i.c * SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv.xy);
                c.rgb *= pow(max(_LookEye, 1.0), -_EyeShare);
                c.a = clamp(c.a, 0.0, _DstBlend > 1.5 ? 1.0 : 4.0);
                if (_Sheet < 1.5 && i.uv.x > _Sheet)
                {
                    float3 to = _WorldSpaceCameraPos - i.ws, n = cross(ddy(i.ws), ddx(i.ws));
                    float far = length(to);
                    c.a *= smoothstep(0.04, 0.50, abs(dot(n, to)) / max(far * length(n), 1e-6)) * smoothstep(0.8, 4.0, far);
                }
                #if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
                c.a *= saturate(ComputeFogIntensity(i.uv.z));
                #endif
                return half4(min(c.rgb, 40.0), c.a);
            }
            ENDHLSL
        }
    }
}
