// Look Revamp crystal: a mineral with depth. Facets catch the sky, the inside shows layered veins and inclusions by
// parallax, thin edges let light through, and a low inner glow (stronger at night) replaces the flat neon wash.
Shader "NeonSyndicate/Look Crystal"
{
    Properties
    {
        [MainColor] _BaseColor("Body", Color) = (0.32,0.14,0.52,1)
        _DeepColor("Deep", Color) = (0.05,0.02,0.10,1)
        [HDR] _EmissionColor("Inner light", Color) = (0.35,0.12,0.7,1)
        _Smoothness("Smoothness", Range(0,1)) = 0.93
        _Metallic("Metallic", Range(0,1)) = 0
        _Scale("Vein size in metres", Float) = 1.1
        _Frost("Cloudy surface", Range(0,1)) = 0.35
        _NightGlow("Glow gained at night", Range(0,4)) = 1.4
        [MainTexture] _BaseMap("Unused", 2D) = "white" {}
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
    }
    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST, _BaseColor, _DeepColor, _EmissionColor;
    float _Smoothness, _Metallic, _Scale, _Frost, _NightGlow, _Cull;
    CBUFFER_END
    ENDHLSL
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull [_Cull]
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "LookCommon.hlsl"
            struct A { float4 p:POSITION; float3 n:NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos:SV_POSITION; float3 ws:TEXCOORD0; float3 nw:TEXCOORD1; float3 os:TEXCOORD2; float4 region:TEXCOORD3; float fog:TEXCOORD4; UNITY_VERTEX_INPUT_INSTANCE_ID };
            V Vert(A i)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_TRANSFER_INSTANCE_ID(i, o);
                o.ws = TransformObjectToWorld(i.p.xyz);
                o.pos = TransformWorldToHClip(o.ws);
                o.nw = TransformObjectToWorldNormal(i.n);
                o.os = i.p.xyz * LookScale();
                o.region = LookRegionAt(o.ws);
                o.fog = ComputeFogFactor(o.pos.z);
                return o;
            }
            half4 Frag(V i, bool front:SV_IsFrontFace):SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 ng = normalize(i.nw) * (front ? 1 : -1);
                float3 v = GetWorldSpaceNormalizeViewDir(i.ws);
                float3 p = i.os / (_Scale * 4.0);
                float3 vd = TransformWorldToObjectDir(-v);
                float4 a = LookN(p * 1.0);
                // Two layers under the surface, seen through a bent ray: veins and cloudy inclusions with real depth.
                float3 rd = normalize(refract(-v, ng, 0.65) + 1e-4), ro = TransformWorldToObjectDir(rd);
                float4 d1 = LookN(p + ro * 0.05 + 0.31), d2 = LookN(p * 1.9 + ro * 0.14 + 0.77);
                float vein = pow(1.0 - saturate(abs(d1.r) * 3.2), 3.0) * 0.8 + pow(1.0 - saturate(abs(d2.b) * 3.6), 3.0) * 0.6;
                float cloud = saturate(d2.g * 0.8 + 0.45);
                float3 n = normalize(ng + (a.agb * 0.05 + LookN(p * 3.1).rga * 0.05));
                float nv = saturate(dot(n, v)), rim = pow(1.0 - nv, 3.0);
                float3 body = lerp(_DeepColor.rgb, _BaseColor.rgb, saturate(cloud * 0.75 + vein * 0.6));
                body = lerp(body, dot(body, 0.33).xxx * 1.8 + 0.06, _Frost * saturate(a.g * 0.7 + 0.25) * 0.35);
                Light sun = GetMainLight();
                float back = pow(saturate(dot(v, -normalize(sun.direction + n * 0.45))), 3.0);
                float glow = 0.30 + vein * 0.9 + rim * 0.55;
                LookSurfaceData s;
                s.col = body * 0.85;
                s.n = n;
                s.smooth = _Smoothness - _Frost * saturate(a.g * 0.8 + 0.2) * 0.30;
                s.metal = _Metallic;
                s.ao = lerp(0.75, 1.0, cloud);
                s.height = 0.8;
                s.emission = _EmissionColor.rgb * glow * lerp(0.35, 1.0 + _NightGlow * 0.6, _LookWeather.y) + _BaseColor.rgb * back * sun.color * 0.5;
                LookWear w;
                w.macro = 0.35; w.grime = 0.12; w.moss = 0.18; w.dust = 0.35; w.snow = 0.7; w.wet = 0.5; w.puddle = 0;
                LookWeathering(s, w, i.ws, ng, i.region);
                return LookLight(s, i.ws, i.pos, i.fog);
            }
            ENDHLSL
        }
        UsePass "NeonSyndicate/Look Surface/ShadowCaster"
        UsePass "NeonSyndicate/Look Surface/DepthOnly"
        UsePass "NeonSyndicate/Look Surface/DepthNormals"
    }
    FallBack "Universal Render Pipeline/Lit"
}
