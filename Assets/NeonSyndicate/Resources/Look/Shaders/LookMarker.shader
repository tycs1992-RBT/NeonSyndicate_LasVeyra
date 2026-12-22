// Look Revamp marker: quest beams, rings, wards and halos as soft light instead of coloured glass. The light is strongest
// at the foot and along the rim, fades upwards, melts into whatever it touches and never stands as a wall at the camera.
Shader "NeonSyndicate/Look Marker"
{
    Properties
    {
        [MainColor] _BaseColor("Colour", Color) = (0.3,0.8,1,0.3)
        [HDR] _EmissionColor("Unused", Color) = (0,0,0,1)
        _Strength("Brightness", Range(0,6)) = 1.5
        [MainTexture] _BaseMap("Unused", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+20" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Name "Marker"
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor, _EmissionColor, _BaseMap_ST;
            float _Strength;
            CBUFFER_END
            #include "LookCommon.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            struct A { float4 p : POSITION; float3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float3 ws : TEXCOORD0; float3 nw : TEXCOORD1; };
            V Vert(A i)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(i);
                o.ws = TransformObjectToWorld(i.p.xyz);
                o.pos = TransformWorldToHClip(o.ws);
                o.nw = TransformObjectToWorldNormal(i.n);
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                float3 lo = unity_RendererBounds_Min.xyz, size = max(unity_RendererBounds_Max.xyz - lo, 0.01);
                float3 v = GetCameraPositionWS() - i.ws;
                float dist = length(v);
                v /= max(dist, 1e-3);
                float h = saturate((i.ws.y - lo.y) / size.y);
                // Beams, wards and domes fade upwards and show at the rim; rings, discs and small signs keep their light.
                float tall = saturate((size.y - 0.45) / 0.55);
                float up = lerp(1.0, pow(saturate(1.0 - h), 2.4), tall);
                float rim = pow(saturate(1.0 - abs(dot(normalize(i.nw), v))), 1.7);
                float body = lerp(1.0, 0.28 + 1.0 * rim, tall);
                float gap = LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.pos)), _ZBufferParams) - i.pos.w;
                float soft = saturate(gap / lerp(0.04, 0.5, tall)), near = saturate((dist - 0.5) / 1.8);
                float a = saturate(_BaseColor.a * up * body) * soft * near * exp(-dist * 0.0035);
                // Light rather than paint: mostly added, with a little cover so it still reads on pale sunlit stone.
                return half4(_BaseColor.rgb * a * _Strength * lerp(1.15, 0.8, _LookWeather.y), a * lerp(0.62, 0.35, tall));
            }
            ENDHLSL
        }
    }
}
