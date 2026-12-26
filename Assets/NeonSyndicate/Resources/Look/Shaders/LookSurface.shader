// The Look Revamp world surface: scanned colour, normal and mask maps projected in metres (no UVs needed), so every wall,
// road, roof and rock the city code builds gets real stone, brick, metal or earth with wear, moss, snow, dust and rain.
Shader "NeonSyndicate/Look Surface"
{
    Properties
    {
        [MainTexture] _BaseMap("Colour", 2D) = "white" {}
        [Normal] _BumpMap("Normal", 2D) = "bump" {}
        // Older code asks every material for these maps and refuses its art without them; they are carried, not drawn.
        [HideInInspector] _MetallicGlossMap("Packed map of older materials", 2D) = "white" {}
        [HideInInspector] _DetailAlbedoMap("Detail of older materials", 2D) = "grey" {}
        [HideInInspector] _DetailNormalMap("Detail normal of older materials", 2D) = "bump" {}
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
        _UseUv("Use the mesh UVs", Float) = 0
        _UvScale("UV scale", Vector) = (1,1,0,0)
        _Vary("Break the repeat", Float) = 0
        _Blend("Second surface", Float) = 0
        _BaseMap2("Colour 2", 2D) = "white" {}
        [Normal] _BumpMap2("Normal 2", 2D) = "bump" {}
        _MaskMap2("Mask 2", 2D) = "white" {}
        _BaseColor2("Tint 2", Color) = (1,1,1,1)
        _Tile2("Metres per tile 2", Float) = 2
        _BlendSize("Patch size in metres", Float) = 18
        _BlendBias("Share of the second surface", Range(-1,1)) = 0
        _BlendGreen("Second surface follows the green map", Range(0,1)) = 0
        _Kit("Blender part (baked shade, wear and a number per stone)", Float) = 0
        _Night("Window glass, lit at night", Float) = 0
        _SnowLine("Snow above this height in metres (0 is off, under 0 snow from the ground up)", Float) = 0
        _Strata("Beds and cracks on cliffs", Range(0,1)) = 0
        _Mount("A mountain of the horizon", Float) = 0
        _Ripple("Wind ripples on bare flat ground", Range(0,1)) = 0
        _Cracked("Share of the ground dried to plates (1.4 is all)", Range(0,1.5)) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
    }
    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST, _BaseColor, _BaseColor2, _EmissionColor, _UvScale;
    float _Tile, _BumpScale, _Desat, _Smoothness, _SmoothAdd, _Metallic, _MetalMap, _Macro, _Grime, _Moss, _Dust, _Snow, _Wet, _Puddle, _VColor, _Tile2, _BlendSize, _BlendBias, _Cull, _UseUv, _Vary, _Blend, _BlendGreen, _Kit, _Night, _SnowLine, _Strata, _Mount, _Ripple, _Cracked;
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
            #include "LookGround.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); TEXTURE2D(_MaskMap);
            TEXTURE2D(_BaseMap2); TEXTURE2D(_BumpMap2); TEXTURE2D(_MaskMap2);
            struct A { float4 p:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; float4 c:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos:SV_POSITION; float3 ws:TEXCOORD0; float3 nw:TEXCOORD1; float2 uv:TEXCOORD3; float3 os:TEXCOORD4; float3 no:TEXCOORD5; float3 p2:TEXCOORD8; float4 region:TEXCOORD6; float fog:TEXCOORD7; float4 c:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };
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
                o.os = i.p.xyz * LookScale();
                o.no = i.n;
                o.p2 = o.os;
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
                LookPeak = _Mount;
                LookOnSnow = _SnowLine < -0.5 ? 1.0 : 0.0;
                LookMaps m;
                float3 N;
                bool vary = _Vary > 0.5;
                float k = 0;
                UNITY_BRANCH if (vary) k = LookN(float3(i.ws.xz / (_Tile * 26.0), 0.31)).r;
                // A Blender part carries a number per stone: every stone takes its own piece of the scan and its own tone.
                float stone = 0.5, copy = 0.5, big = 1.0;
                float3 hand = i.os; // the scan at its own size, for a mountain one stands on
                UNITY_BRANCH if (_Kit > 0.5)
                {
                    float3 at = UNITY_MATRIX_M._m03_m13_m23;
                    copy = LookHash(at.xz * 0.731 + at.y * 1.37 + 3.1);
                    stone = frac(i.c.b * 7.13 + copy * 5.7);
                    // Mountains and mesas take the scan larger, so it still reads from afar.
                    float3 size = LookScale();
                    big = smoothstep(4.0, 11.0, length(i.os)); // only parts that reach this far from their own middle are cliffs
                    i.os /= clamp(max(size.x, size.z) / 16.0, 1.0, 9.0);
                    if (abs(_SnowLine) > 0.5) i.region.g = max(i.region.g, smoothstep(_SnowLine, _SnowLine + 45.0, i.ws.y));
                    i.os += float3(stone * 5.3, frac(stone * 3.7) * 4.1, frac(stone * 11.3) * 6.7);
                }
                UNITY_BRANCH if (_UseUv > 0.5)
                {
                    float2 uv = i.uv * _UvScale.xy + _UvScale.zw;
                    float3 t;
                    LookPlane(TEXTURE2D_ARGS(_BaseMap, sampler_BaseMap), _BumpMap, _MaskMap, uv, _BumpScale, false, 0, m.col, t, m.mask);
                    N = LookUvNormal(t, ng, i.ws, uv);
                    m.n = N;
                }
                else
                {
                    m = LookTri(TEXTURE2D_ARGS(_BaseMap, sampler_BaseMap), _BumpMap, _MaskMap, i.os / _Tile, normalize(i.no) * side, _BumpScale, vary, k);
                    N = TransformObjectToWorldNormal(m.n);
                }
                float3 col = lerp(m.col, dot(m.col, float3(0.3, 0.6, 0.1)).xxx, _Desat) * _BaseColor.rgb;
                float3 mask = m.mask;
                float bare = 1.0;
                UNITY_BRANCH if (_Blend > 0.5)
                {
                    LookMaps q = LookTri(TEXTURE2D_ARGS(_BaseMap2, sampler_BaseMap), _BumpMap2, _MaskMap2, (_Mount > 0.5 ? hand : i.os) / _Tile2, normalize(i.no) * side, _BumpScale, vary, k);
                    float3 bent = LookBent(i.ws) / (_BlendSize * 4.0);
                    float4 bn = LookN(float3(bent.x * 0.874 - bent.z * 0.486, 0.77, bent.x * 0.486 + bent.z * 0.874));
                    // A much broader layer says where there are many patches and where few.
                    float many = LookN(float3(bent.z * 0.23 + 0.19, 0.31, bent.x * 0.23)).r;
                    float share = lerp(_BlendBias, i.region.r * 1.5 - 0.95 + _BlendBias, _BlendGreen) + many * 0.26;
                    float bw = smoothstep(0.30, 0.70, bn.r * 0.62 + bn.g * 0.34 + share + 0.5 + (q.mask.b - m.mask.b) * 0.45);
                    if (_Mount > 0.5) { bw = 0.94 - 0.94 * smoothstep(24.0, 210.0, distance(i.ws, _WorldSpaceCameraPos)); q.col = lerp(q.col, dot(q.col, float3(0.3, 0.6, 0.1)).xxx, _Desat); }
                    col = lerp(col, q.col * _BaseColor2.rgb, bw);
                    mask = lerp(mask, q.mask, bw);
                    N = normalize(lerp(N, TransformObjectToWorldNormal(q.n), bw));
                    bare = saturate(1.0 - bw * 1.6);
                }
                LookSurfaceData s;
                s.col = col * lerp(float3(1, 1, 1), i.c.rgb, _VColor);
                float shade = 1.0;
                UNITY_BRANCH if (_Kit > 0.5)
                {
                    shade = lerp(0.36, 1.0, pow(saturate(i.c.r), 1.15));
                    s.col *= (0.80 + 0.40 * stone) * (1.0 + (i.c.g - 0.5) * 0.75) * lerp(0.80, 1.0, saturate(i.c.r * 1.5));
                    // Small chips at the edges a Blender part knows about: fresh pale stone in cells of a few centimetres.
                    float3 cell = floor(i.p2 * 36.0 + stone * 9.0);
                    float chip = smoothstep(0.66, 0.74, i.c.g + (LookHash(cell.xy + cell.z * 7.3) - 0.5) * 0.22) * (1.0 - _MetalMap) * (1.0 - _Mount);
                    s.col = lerp(s.col, s.col * 1.30 + 0.03, chip * 0.55);
                }
                s.n = N;
                s.ao = mask.r * shade;
                s.smooth = (1.0 - mask.g) * _Smoothness + _SmoothAdd;
                s.metal = _Metallic * lerp(1.0, mask.b, _MetalMap);
                s.height = lerp(mask.b, 0.6, _MetalMap);
                s.emission = _EmissionColor.rgb;
                UNITY_BRANCH if (_Night > 1.5)
                {
                    // Coals: a dark crust with fire in its cracks, breathing slowly.
                    float3 op = TransformWorldToObject(i.ws) * LookScale();
                    float4 k = LookN(op * 2.3), k2 = LookN(op * 6.7 + 0.3);
                    float crack = pow(saturate(1.0 - abs(k.r * 1.2 + k2.g * 0.5)), 4.0);
                    s.emission *= (crack * 1.5 + 0.05) * (0.78 + 0.22 * sin(_LookWeather.w * 1.9 + k.b * 7.0));
                }
                else if (_Night > 0.5)
                {
                    // Leaded glass: small diamond panes, each set a little out of true, with lamplight behind some windows.
                    float2 q = float2(i.p2.x + i.p2.y, i.p2.x - i.p2.y) * 3.3, c = floor(q), f = abs(q - c - 0.5);
                    float wide = saturate(fwidth(q.x) * 1.5), lead = (1.0 - smoothstep(0.03, 0.06 + wide, 0.5 - max(f.x, f.y))) * (1.0 - wide * 0.7);
                    float pane = LookHash(c + copy * 17.0);
                    s.col = lerp(s.col * (0.6 + 0.9 * pane), float3(0.035, 0.035, 0.04), lead);
                    s.n = normalize(s.n + (float3(LookHash(c + 3.3), LookHash(c + 7.1), LookHash(c + 5.7)) - 0.5) * 0.10 * (1.0 - wide));
                    s.smooth = lerp(s.smooth, 0.35, lead);
                    s.emission *= _LookWeather.y * step(0.38, copy) * (1.0 - lead * 0.95) * (0.45 + 0.75 * pane) * (0.55 + 0.6 * copy);
                }
                UNITY_BRANCH if (_Mount > 0.5)
                {
                    // A mountain has its ridges, gullies and benches in its shape. The paint tells the rest: broad beds of harder
                    // and softer rock on the steep faces, fine ribs that run down them, iron stains and sun bleached fields.
                    float4 m0 = LookN(i.ws * 0.0041 + 0.2), m1 = LookN(float3(i.ws.x, i.ws.y * 0.20, i.ws.z) * 0.023 + 0.7);
                    float steep = saturate(1.62 - abs(ng.y) * 1.75);
                    float y = i.ws.y * 0.082 + m0.r * 2.1 + m1.b * 0.30, id = floor(y), f = y - id;
                    float tone = lerp(LookHash(float2(id, 3.1)), LookHash(float2(id + 1.0, 3.1)), smoothstep(0.66, 1.0, f));
                    float under = smoothstep(0.66, 0.92, f) * (1.0 - smoothstep(0.94, 1.0, f));
                    float3 beds = lerp(float3(0.66, 0.60, 0.58), float3(1.30, 1.20, 1.10), tone) * (1.0 - 0.34 * under);
                    s.col *= lerp(float3(1, 1, 1), beds, steep * _Strata);
                    s.col *= (1.0 + 0.38 * m0.a) * (1.0 + 0.26 * m1.r * steep) * lerp(1.10, 0.96, steep);
                    s.ao *= 1.0 - 0.30 * steep * smoothstep(0.05, -0.35, m1.g);
                    s.n = normalize(s.n + float3(m1.g, 0, m1.a) * 0.70 * steep);
                }
                else if (_Strata * big > 0.01)
                {
                    // Cliffs and mesas: beds of harder and softer rock, broken by upright joints into blocks that stand out or
                    // lie back, each bed with blocks of its own width, and wide pale and dark fields. The bed lines jump from
                    // one column to the next and fade in and out: an even line that runs on for ever looks like grain in wood.
                    float4 m0 = LookN(i.ws * 0.0085 + 0.2), m1 = LookN(float3(i.ws.x, i.ws.y * 0.16, i.ws.z) * 0.060 + 0.7), m3 = LookN(i.ws * 0.23 + 0.4);
                    bool turned = abs(ng.x) > abs(ng.z);
                    float u = turned ? i.ws.z : i.ws.x, column = floor(u * 0.085 + m1.g * 0.8);
                    float y = i.ws.y * 0.36 + m0.r * 1.7 + m3.r * 0.14 + LookHash(float2(column, 11.0)) * 0.9, id = floor(y), f = y - id;
                    float narrow = lerp(0.12, 0.33, LookHash(float2(id, 8.7))), x = u * narrow + LookHash(float2(id, 5.3)) * 19.0 + m3.g * 0.20, ix = floor(x), fx = x - ix;
                    float block = LookHash(float2(ix, id * 1.7 + 0.3)), pixel = max(length(fwidth(i.ws)), 0.01);
                    float joint = (1.0 - smoothstep(0.04, 0.15 + pixel, min(fx, 1.0 - fx) / narrow)) * step(0.45, LookHash(float2(ix + step(0.5, fx), id + 3.0))) * saturate(1.25 - pixel);
                    float steep = saturate(1.50 - abs(ng.y) * 1.35) * _Strata * big;
                    // Gullies: broad ravines that shape a whole hillside.
                    float4 m2 = LookN(float3(i.ws.x, i.ws.y * 0.30, i.ws.z) * 0.0165 + 0.35);
                    float gully = smoothstep(0.26, 0.0, abs(m2.r)) * saturate(1.7 - abs(ng.y) * 1.5) * _Strata * big;
                    float tone = LookHash(float2(id, 3.1)) * 0.62 + block * 0.38;
                    float under = smoothstep(0.78, 0.97, f) * saturate(block * 1.5 - 0.30 + m3.b * 0.8), lip = (1.0 - smoothstep(0.0, 0.16, f)) * saturate(1.3 - block);
                    float crack = joint;
                    float3 beds = lerp(float3(0.70, 0.65, 0.63), float3(1.24, 1.17, 1.10), tone);
                    s.col *= lerp(1.0, beds * (1.0 - 0.45 * under) * (1.0 - 0.50 * crack), steep) * (1.0 + 0.45 * m0.a * _Strata * big) * (1.0 - 0.42 * gully);
                    s.ao *= 1.0 - steep * saturate(0.45 * under + 0.5 * crack);
                    float lean = (fx > 0.5 ? 1.0 : -1.0) * joint * 0.7 + (block - 0.5) * 0.34;
                    s.n = normalize(s.n + float3(0, 1, 0) * steep * (lip * 0.55 - under * 0.7 + (frac(block * 7.3) - 0.5) * 0.24) + (turned ? float3(0, 0, 1) : float3(1, 0, 0)) * lean * steep + float3(m2.g, 0, m2.a) * 0.75 * _Strata * big * saturate(1.6 - abs(ng.y) * 1.3));
                }
                // Where grass grows the ground is held by roots and stays moist: no plates, hardly a ripple.
                float dryLand = 1.0 - smoothstep(0.25, 0.55, i.region.r);
                UNITY_BRANCH if (_Ripple + _Cracked > 0.01) LookDryGround(s, i.ws, ng, bare, _Ripple * lerp(0.25, 1.0, dryLand), _Cracked * dryLand);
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
        Pass
        {
            // Where every point stood a frame ago. Without it the smoothing of the picture looks in the wrong place and a quick
            // body tears into dots.
            Name "MotionVectors"
            Tags { "LightMode"="MotionVectors" }
            ColorMask RG
            HLSLPROGRAM
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ObjectMotionVectors.hlsl"
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
