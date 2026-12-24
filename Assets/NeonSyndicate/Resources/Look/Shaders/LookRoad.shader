// The roads of the crystal kingdom: worn stone setts with two wheel tracks of long slabs polished dark by hover keels, a
// dished gutter, and a middle line and crossings INLAID in brass and flat cut crystal (no paint anywhere). The pattern is
// worked out per pixel in metres (LookRoadPattern.hlsl), every stone takes its own piece of one scanned stone, and the
// world wears it down like every other Look surface (moss in joints, dust, snow, rain that darkens it and mirrors lights).
// The mesh says where a pixel lies: for a road uv = (metres across from the middle, metres along); for a junction
// uv = metres from its middle plus 64 times (half size times 8); for a crossing uv = (metres across, metres into the band).
Shader "NeonSyndicate/Look Road"
{
    Properties
    {
        [MainTexture] _BaseMap("Stone colour", 2D) = "white" {}
        [Normal] _BumpMap("Stone normal", 2D) = "bump" {}
        _MaskMap("Stone mask (AO, roughness, height)", 2D) = "white" {}
        _EarthMap("Sand of a country road", 2D) = "white" {}
        [HideInInspector] _MetallicGlossMap("Packed map of older materials", 2D) = "white" {}
        [HideInInspector] _DetailAlbedoMap("Detail of older materials", 2D) = "grey" {}
        [HideInInspector] _DetailNormalMap("Detail normal of older materials", 2D) = "bump" {}
        [MainColor] _BaseColor("Stone tint (times the scan)", Color) = (1,1,1,1)
        _Joint("Joint", Color) = (0.20, 0.175, 0.14, 1)
        _Brass("Brass", Color) = (0.74, 0.55, 0.26, 1)
        _Earth("Sand tint (times the scan)", Color) = (1,1,1,1)
        _Grass("Grass between the setts", Color) = (0.20, 0.27, 0.10, 1)
        [HDR] _Family("Crystal of the land", Color) = (0.30, 0.66, 1.0, 1)
        _Tile("Metres per tile of the scan", Float) = 1.7
        _BumpScale("Bump of the scan", Range(0,3)) = 1
        _Relief("Bevel of the stones", Range(0,2)) = 0.75
        _Mode("0 road, 1 junction, 2 crossing", Float) = 0
        _Kind("0 street, 1 avenue, 2 boulevard, 3 highway, 4 country", Float) = 0
        _HalfWidth("Half width in metres", Float) = 6.1
        _Lanes("Lanes each way", Float) = 1
        _LaneWidth("Lane width", Float) = 3.5
        _Median("Median width", Float) = 0
        _CrossWidth("Depth of a crossing band", Float) = 3.4
        _Glimmer("Crystal light at night", Range(0,4)) = 0.9
        _GlimmerDay("Crystal light by day", Range(0,1)) = 0.10
        _Macro("Macro variation", Range(0,2)) = 0.9
        _Grime("Grime", Range(0,1)) = 0.3
        _Moss("Moss", Range(0,2)) = 0.3
        _Dust("Dust", Range(0,2)) = 0.8
        _Snow("Snow", Range(0,2)) = 1
        _Wet("Rain", Range(0,1)) = 1
        _Puddle("Puddles", Range(0,1)) = 0.8
    }
    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST, _BaseColor, _Joint, _Brass, _Earth, _Grass, _Family;
    float _Tile, _BumpScale, _Relief, _Mode, _Kind, _HalfWidth, _Lanes, _LaneWidth, _Median, _CrossWidth, _Glimmer, _GlimmerDay;
    float _Macro, _Grime, _Moss, _Dust, _Snow, _Wet, _Puddle;
    CBUFFER_END
    ENDHLSL
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 300
        Cull Back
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
            #include "LookRoadPattern.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); TEXTURE2D(_MaskMap); TEXTURE2D(_EarthMap);
            struct A { float4 p:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos:SV_POSITION; float3 ws:TEXCOORD0; float3 nw:TEXCOORD1; float2 uv:TEXCOORD2; float4 region:TEXCOORD3; float fog:TEXCOORD4; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };
            V Vert(A i)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_TRANSFER_INSTANCE_ID(i, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.ws = TransformObjectToWorld(i.p.xyz);
                o.pos = TransformWorldToHClip(o.ws);
                o.nw = TransformObjectToWorldNormal(i.n);
                o.uv = i.uv;
                o.region = LookRegionAt(o.ws);
                o.fog = ComputeFogFactor(o.pos.z);
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 ng = normalize(i.nw);
                float2 w = i.ws.xz;
                // Broad noise of the world: the same two taps the weathering takes, plus one long scuff along the way.
                float4 na = LookN(i.ws / 13.0), nb = LookN(i.ws / 61.0 + 0.37);
                float2 p = i.uv, fw = fwidth(i.uv);
                float f1 = max(fwidth(w.x), fwidth(w.y));
                float scuff = LookN(float3(i.uv.x / 0.84, i.uv.y / 24.0, 0.5)).r;
                // The two directions of the pattern in the world (across and along), from how uv moves over the ground.
                float3 T = float3(1, 0, 0), B = float3(0, 0, 1);
                RoadStone o;
                UNITY_BRANCH if (_Mode > 1.5)
                {
                    o = RoadCrossing(p, _CrossWidth, fw);
                }
                else if (_Mode > 0.5)
                {
                    float2 k = round(i.uv / 64.0);
                    p = i.uv - k * 64.0;
                    o = RoadJunction(p, k / 8.0, f1, float4(na.r, na.g, nb.r, 0));
                }
                else
                {
                    o = RoadStrip(p, w, fw, float4(na.r, na.g, nb.r, scuff), _HalfWidth, _Lanes, _Median, _LaneWidth, _Kind);
                }
                UNITY_BRANCH if (_Mode < 0.5 || _Mode > 1.5)
                {
                    float3 dpx = ddx(i.ws), dpy = ddy(i.ws);
                    float2 dux = ddx(i.uv), duy = ddy(i.uv);
                    float det = dux.x * duy.y - duy.x * dux.y;
                    det = abs(det) < 1e-12 ? 1e-12 : det;
                    T = normalize((dpx * duy.y - dpy * dux.y) / det + float3(1e-6, 0, 0));
                    B = normalize((dpy * dux.x - dpx * duy.x) / det + float3(0, 0, 1e-6));
                }
                // Every stone takes its own piece of the scan, so the scan never repeats in a way anybody sees.
                float2 uv = w / _Tile, dx = ddx(uv), dy = ddy(uv);
                uv += float2(o.h * 5.3, frac(o.h * 3.7) * 4.1);
                float3 scan = SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap, uv, dx, dy).rgb;
                float3 tn = UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(_BumpMap, sampler_BaseMap, uv, dx, dy), _BumpScale);
                float3 mask = SAMPLE_TEXTURE2D_GRAD(_MaskMap, sampler_BaseMap, uv, dx, dy).rgb;
                float lum = dot(scan, float3(0.3, 0.6, 0.1));
                float3 col = lerp(lum.xxx, scan, 0.55) * _BaseColor.rgb * o.tone;
                col *= 1.0 - 0.7 * o.mean;
                col = lerp(col, _Joint.rgb, o.joint * 0.9);
                LookSurfaceData s;
                s.smooth = o.gloss * (1.0 - 0.5 * o.joint) * (1.15 - mask.g * 0.5);
                s.metal = 0;
                s.ao = mask.r * (1.0 - 0.55 * o.joint);
                s.height = saturate(mask.b * 0.5 + 0.5 - o.joint * 0.7 - o.dish * 0.30 - o.track * 0.12);
                // Country road: sand and grass where the setts are gone.
                UNITY_BRANCH if (o.gone > 0.003)
                {
                    float3 earth = SAMPLE_TEXTURE2D_GRAD(_EarthMap, sampler_BaseMap, w / 2.6, ddx(w / 2.6), ddy(w / 2.6)).rgb * _Earth.rgb;
                    float green = saturate(na.a * 1.5 + na.b + i.region.r * 1.4 - 0.5);
                    earth = lerp(earth, _Grass.rgb * (0.8 + 0.4 * na.a), green * 0.8);
                    col = lerp(col, earth, o.gone);
                    s.smooth *= 1.0 - o.gone * 0.8;
                    s.height = lerp(s.height, 0.25, o.gone);
                    tn = lerp(tn, float3(0, 0, 1), o.gone * 0.6);
                }
                // Brass strips and cut crystal.
                col = lerp(col, _Brass.rgb * (0.75 + 0.35 * lum), o.brass);
                s.metal = 0.9 * o.brass;
                s.smooth = lerp(s.smooth, 0.68, o.brass);
                float facet = 0.55 + 0.15 * o.facet;
                col = lerp(col, _Family.rgb * 0.20 * facet, o.crystal);
                s.smooth = lerp(s.smooth, 0.92, o.crystal);
                s.col = col;
                float plain = 1.0 - max(o.crystal, o.brass);
                float3 N = ng + (T * tn.x + B * tn.y) * plain - (T * o.su + B * o.sv) * _Relief * plain * (1.0 - o.gone) + T * sign(p.x) * o.dish * 0.10;
                s.n = normalize(N);
                // The crystals glimmer a little at night in the colour of the land; they dim as the eye opens, so they keep it.
                float twinkle = 0.85 + 0.15 * sin(_LookWeather.w * 1.3 + (floor(w.x / 3.0) + floor(w.y / 3.0)) * 2.1);
                s.emission = _Family.rgb * o.crystal * facet * (_GlimmerDay + _Glimmer * _LookWeather.y) * LookEyeDim(0.7) * twinkle;
                LookWear wr;
                wr.macro = _Macro; wr.grime = _Grime; wr.moss = _Moss; wr.dust = _Dust; wr.snow = _Snow; wr.wet = _Wet; wr.puddle = _Puddle;
                float3 lit = s.emission;
                LookWeathering(s, wr, i.ws, ng, i.region);
                s.emission = lit;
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
            #pragma vertex LookShadowVert
            #pragma fragment LookShadowFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "LookPasses.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex LookDepthVert
            #pragma fragment LookDepthFrag
            #pragma multi_compile_instancing
            #include "LookPasses.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex LookDepthNormalsVert
            #pragma fragment LookDepthNormalsFrag
            #pragma multi_compile_instancing
            #include "LookPasses.hlsl"
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
