// The Look Revamp world surface: scanned colour, normal and mask maps projected in metres (no UVs needed), so every wall,
// road, roof and rock the city code builds gets real stone, brick, metal or earth with wear, moss, snow, dust and rain.
Shader "NeonSyndicate/Look Surface"
{
    Properties
    {
        [MainTexture] _BaseMap("Colour", 2D) = "white" {}
        [Normal] _BumpMap("Normal", 2D) = "bump" {}
        _MaskMap("Mask (AO, roughness, height or metal)", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        _Tile("Metres per tile", Float) = 2
        _BumpScale("Bump", Range(0,3)) = 1
        _Desat("Desaturate the scan", Range(0,1)) = 0
        _Smoothness("Smoothness", Range(0,1.5)) = 0.8
        _SmoothAdd("Smoothness added", Range(-1,1)) = 0
        _Metallic("Metallic", Range(0,1)) = 0
        _MetalMap("Metal is in the mask", Range(0,1)) = 0
        _Macro("Macro variation", Range(0,2)) = 1
        _Grime("Grime", Range(0,1)) = 0.5
        _Moss("Moss", Range(0,2)) = 0.5
        _Dust("Dust", Range(0,2)) = 1
        _Snow("Snow", Range(0,2)) = 1
        _Wet("Rain", Range(0,1)) = 0.7
        _Puddle("Puddles", Range(0,1)) = 0
        _VColor("Vertex colour", Range(0,1)) = 0
        [HDR] _EmissionColor("Emission", Color) = (0,0,0,1)
        [Toggle(_LOOK_UV)] _UseUv("Use the mesh UVs", Float) = 0
        _UvScale("UV scale", Vector) = (1,1,0,0)
        [Toggle(_LOOK_VARY)] _Vary("Break the repeat", Float) = 0
        [Toggle(_LOOK_BLEND)] _Blend("Second surface", Float) = 0
        _BaseMap2("Colour 2", 2D) = "white" {}
        [Normal] _BumpMap2("Normal 2", 2D) = "bump" {}
        _MaskMap2("Mask 2", 2D) = "white" {}
        _BaseColor2("Tint 2", Color) = (1,1,1,1)
        _Tile2("Metres per tile 2", Float) = 2
        _BlendSize("Patch size in metres", Float) = 18
        _BlendBias("Share of the second surface", Range(-1,1)) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
    }
    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST, _BaseColor, _BaseColor2, _EmissionColor, _UvScale;
    float _Tile, _BumpScale, _Desat, _Smoothness, _SmoothAdd, _Metallic, _MetalMap, _Macro, _Grime, _Moss, _Dust, _Snow, _Wet, _Puddle, _VColor, _Tile2, _BlendSize, _BlendBias, _Cull;
    CBUFFER_END
    ENDHLSL
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 300
        Cull [_Cull]
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local_fragment _LOOK_UV
            #pragma shader_feature_local_fragment _LOOK_VARY
            #pragma shader_feature_local_fragment _LOOK_BLEND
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
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); TEXTURE2D(_MaskMap);
            TEXTURE2D(_BaseMap2); TEXTURE2D(_BumpMap2); TEXTURE2D(_MaskMap2);
            struct A { float4 p:POSITION; float3 n:NORMAL; float4 t:TANGENT; float2 uv:TEXCOORD0; float4 c:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos:SV_POSITION; float3 ws:TEXCOORD0; float3 nw:TEXCOORD1; float4 tw:TEXCOORD2; float2 uv:TEXCOORD3; float3 os:TEXCOORD4; float3 no:TEXCOORD5; float4 region:TEXCOORD6; float fog:TEXCOORD7; float4 c:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };
            V Vert(A i)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_TRANSFER_INSTANCE_ID(i, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.ws = TransformObjectToWorld(i.p.xyz);
                o.pos = TransformWorldToHClip(o.ws);
                o.nw = TransformObjectToWorldNormal(i.n);
                o.tw = float4(TransformObjectToWorldDir(i.t.xyz), i.t.w * GetOddNegativeScale());
                o.uv = i.uv;
                o.os = i.p.xyz * LookScale();
                o.no = i.n;
                o.region = LookRegionAt(o.ws);
                o.fog = ComputeFogFactor(o.pos.z);
                o.c = i.c;
                return o;
            }
            half4 Frag(V i, bool front:SV_IsFrontFace):SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float side = front ? 1.0 : -1.0;
                float3 ng = normalize(i.nw) * side;
                LookMaps m;
                float3 N;
                bool vary = false;
                float k = 0;
                #if defined(_LOOK_VARY)
                    vary = true;
                    k = LookN(float3(i.ws.xz / (_Tile * 26.0), 0.31)).r;
                #endif
                #if defined(_LOOK_UV)
                    float2 uv = i.uv * _UvScale.xy + _UvScale.zw;
                    float3 t;
                    LookPlane(TEXTURE2D_ARGS(_BaseMap, sampler_BaseMap), _BumpMap, _MaskMap, uv, _BumpScale, vary, k, m.col, t, m.mask);
                    float3 T = normalize(i.tw.xyz + 1e-5), B = cross(ng, T) * i.tw.w;
                    N = normalize(t.x * T + t.y * B + t.z * ng);
                #else
                    m = LookTri(TEXTURE2D_ARGS(_BaseMap, sampler_BaseMap), _BumpMap, _MaskMap, i.os / _Tile, normalize(i.no) * side, _BumpScale, vary, k);
                    N = TransformObjectToWorldNormal(m.n);
                #endif
                float3 col = lerp(m.col, dot(m.col, float3(0.3, 0.6, 0.1)).xxx, _Desat) * _BaseColor.rgb;
                float3 mask = m.mask;
                #if defined(_LOOK_BLEND)
                    LookMaps q = LookTri(TEXTURE2D_ARGS(_BaseMap2, sampler_BaseMap), _BumpMap2, _MaskMap2, i.os / _Tile2, normalize(i.no) * side, _BumpScale, false, 0);
                    float4 bn = LookN(float3(i.ws.xz / (_BlendSize * 4.0), 0.77));
                    float bw = smoothstep(0.30, 0.70, bn.r * 0.62 + bn.g * 0.34 + _BlendBias + 0.5 + (q.mask.b - m.mask.b) * 0.45);
                    col = lerp(col, q.col * _BaseColor2.rgb, bw);
                    mask = lerp(mask, q.mask, bw);
                    N = normalize(lerp(N, TransformObjectToWorldNormal(q.n), bw));
                #endif
                LookSurfaceData s;
                s.col = col * lerp(float3(1, 1, 1), i.c.rgb, _VColor);
                s.n = N;
                s.ao = mask.r;
                s.smooth = (1.0 - mask.g) * _Smoothness + _SmoothAdd;
                s.metal = _Metallic * lerp(1.0, mask.b, _MetalMap);
                s.height = lerp(mask.b, 0.6, _MetalMap);
                s.emission = _EmissionColor.rgb;
                LookWear w;
                w.macro = _Macro; w.grime = _Grime; w.moss = _Moss; w.dust = _Dust; w.snow = _Snow; w.wet = _Wet; w.puddle = _Puddle;
                LookWeathering(s, w, i.ws, ng, i.region);
                return LookLight(s, i.ws, i.pos, i.fog);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float3 _LightPosition;
            struct A { float4 p:POSITION; float3 n:NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 Vert(A i):SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 ws = TransformObjectToWorld(i.p.xyz), n = TransformObjectToWorldNormal(i.n);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    float3 l = normalize(_LightPosition - ws);
                #else
                    float3 l = _LightDirection;
                #endif
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(ws, n, l)));
            }
            half4 Frag():SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            struct A { float4 p:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 Vert(A i):SV_POSITION { UNITY_SETUP_INSTANCE_ID(i); return TransformObjectToHClip(i.p.xyz); }
            half4 Frag(float4 p:SV_POSITION):SV_Target { return p.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            struct A { float4 p:POSITION; float3 n:NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p:SV_POSITION; float3 n:TEXCOORD0; };
            V Vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); o.p = TransformObjectToHClip(i.p.xyz); o.n = TransformObjectToWorldNormal(i.n); return o; }
            half4 Frag(V i, bool front:SV_IsFrontFace):SV_Target { return half4(normalize(i.n) * (front ? 1 : -1), 0); }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
