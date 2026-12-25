// Look Revamp landmark crystal: a body a hundred metres tall. Big flat facets with a light and a dark side, long growth
// lines along each crystal, a few wide inner fractures, a thin edge the sun comes through, rock crust and dust at the foot.
// At night the body stays dark: light lives in the core (it shows in the clefts between the crystals), in the fractures,
// along the edges and at the tips. Nothing here adds more than 1.5 in one colour channel.
// Vertex colour: R shade, G edge, B a number per facet, A 0.75 root to 1 tip (under 0.7: lightning, three sets).
// UV: x along the crystal (0 root, 1 tip), y round it.
Shader "NeonSyndicate/Look Landmark"
{
    Properties
    {
        [MainColor] _BaseColor("Body", Color) = (0.13,0.34,0.62,1)
        _DeepColor("Deep", Color) = (0.02,0.06,0.16,1)
        [HDR] _GlowColor("Light of the core at night", Color) = (0.2,0.5,1,1)
        _RimColor("Light through thin edges", Color) = (0.4,0.7,1,1)
        _CrustColor("Rock crust at the foot", Color) = (0.20,0.19,0.18,1)
        [HDR] _ArcColor("Lightning", Color) = (0.5,1.4,1.5,1)
        _Heart("Core: height 0 to 1, reach 0 to 1, fractures, breathing", Vector) = (0.45,0.5,1,0.3)
        _Crust("Height of the crust in metres", Float) = 12
        _Smoothness("Smoothness", Range(0,1)) = 0.62
        _DayGlow("Share of the core light by day", Range(0,1)) = 0.10
        _Kit("Blender part", Float) = 1
        [MainTexture] _BaseMap("Unused", 2D) = "white" {}
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
    }
    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST, _BaseColor, _DeepColor, _GlowColor, _RimColor, _CrustColor, _ArcColor, _Heart;
    float _Crust, _Smoothness, _DayGlow, _Kit, _Cull;
    CBUFFER_END
    // Lightning comes in three sets (.1 .3 .5 in the spare vertex channel). Each jumps now and then for a fifth of a second.
    #define LOOK_ARC 1
    float LookArcKeep(float a)
    {
        if (a > 0.7) return 1.0;
        float2 q = frac(float2(floor(_Time.y * 5.0) * 0.1731, floor(a * 5.0) * 0.377 + UNITY_MATRIX_M._m03 * 0.013));
        return step(0.80, frac(sin(dot(q, float2(12.9898, 78.233))) * 43758.547));
    }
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
            struct A { float4 p:POSITION; float3 n:NORMAL; float4 c:COLOR; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos:SV_POSITION; float3 ws:TEXCOORD0; float3 nw:TEXCOORD1; float3 om:TEXCOORD2; float4 c:TEXCOORD3; float3 uvh:TEXCOORD4; float fog:TEXCOORD5; UNITY_VERTEX_INPUT_INSTANCE_ID };
            V Vert(A i)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(i);
                i.p.xyz *= LookArcKeep(i.c.a);
                UNITY_TRANSFER_INSTANCE_ID(i, o);
                o.ws = TransformObjectToWorld(i.p.xyz);
                o.pos = TransformWorldToHClip(o.ws);
                o.nw = TransformObjectToWorldNormal(i.n);
                // The body's own axes in metres (the model is one unit tall and is scaled by its height).
                o.om = i.p.xyz * LookScale();
                o.c = i.c;
                o.uvh = float3(i.uv, i.p.y);
                o.fog = ComputeFogFactor(o.pos.z);
                return o;
            }
            // A body one sees into: healed cracks cross it as flat planes a few metres apart, each mirrors another piece of the
            // sky, stained by the length of its way. cell: how far apart the planes stand, in metres.
            float3 Within(float3 om, float3 rd, float3 size, float3 wob, float id, float cell, out float turn)
            {
                const float3 wall[5] = { float3(0.86, 0.46, 0.22), float3(-0.52, 0.55, 0.65), float3(0.33, -0.42, 0.85), float3(-0.88, 0.34, -0.33), float3(0.17, 0.80, -0.58) };
                float3 o = om / cell + wob * 0.10 + id * 2.3, face = wall[0];
                float least = 1e3;
                turn = 0.5;
                [unroll] for (int j = 0; j < 5; j++)
                {
                    float gap = 0.42 + 0.13 * j, way = dot(rd, wall[j]), at = dot(o, wall[j]) / gap + 0.37 * j, low = floor(at);
                    float t = (way > 0 ? low + 1.0 - at : at - low) * gap / max(abs(way), 0.02);
                    if (t < least) { least = t; face = wall[j] * (way > 0 ? -1.0 : 1.0); turn = LookHash(float2(low + (way > 0 ? 1.0 : 0.0), j * 3.7 + 1.3)); }
                }
                float3 away = normalize(TransformObjectToWorldDir(normalize(reflect(rd, normalize(face + (turn - 0.5) * 0.35))) / size, false));
                float3 stain = pow(saturate(_BaseColor.rgb * 1.5 + 0.06), 0.55 + 0.9 * saturate(least));
                return GlossyEnvironmentReflection(half3(away), half(0.10), half(1)) * stain * (0.55 + 1.1 * turn);
            }
            half4 Frag(V i):SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                if (i.c.a < 0.7) return half4(MixFog(_ArcColor.rgb, i.fog), 1);
                float3 n = normalize(i.nw);
                float3 v = GetWorldSpaceNormalizeViewDir(i.ws);
                float nv = saturate(dot(n, v));
                float night = saturate(_LookWeather.y);
                float tip = saturate(i.c.a * 4.0 - 3.0), edge = saturate((i.c.g - 0.56) * 2.6), shade = i.c.r, id = i.c.b;
                float along = i.uvh.x, around = i.uvh.y, up = saturate(i.uvh.z);
                // The eye's way into the body, in the body's axes, for everything that lies under the skin.
                float3 size = LookScale();
                float3 rd = normalize(TransformWorldToObjectDir(normalize(refract(-v, n, 0.67) + 1e-4), false) * size);
                float3 inm = i.om + rd * 7.0;
                float4 big = LookN(inm * 0.021 + id * 3.1), fine = LookN(i.om * 0.11);

                // ---- skin: one tone per facet, long growth lines along the crystal, a few steps across it
                float lines = around * 30.0 + id * 7.0, lw = fwidth(lines);
                float lineTone = (LookHash(float2(floor(lines), id * 91.0 + 3.0)) - 0.5) * saturate(1.3 - lw * 2.0);
                float steps = along * 9.0 + id * 5.0;
                float stepTone = (LookHash(float2(floor(steps), id * 37.0 + 11.0)) - 0.5) * saturate(1.3 - fwidth(steps) * 2.0);
                float hair = around * 150.0 + id * 13.0, hairTone = (LookHash(float2(floor(hair), id * 57.0 + 5.0)) - 0.5) * saturate(1.3 - fwidth(hair) * 2.0);
                float tone = 0.50 + (id - 0.5) * 0.55 + lineTone * 0.18 + hairTone * 0.12 + stepTone * 0.10 + big.r * 0.10;
                float3 col = lerp(_DeepColor.rgb, _BaseColor.rgb, saturate(tone + tip * 0.35 - 0.12));
                col *= lerp(0.70, 1.15, tip) * lerp(0.50, 1.0, shade) * lerp(1.0, 0.35, night);

                // ---- one sees into the body: near the eye small cells, from afar wide ones, so it never is painted wood
                float eye = distance(_WorldSpaceCameraPos, i.ws), turn = 0.5;
                float open = saturate(1.30 - eye / 130.0), broad = saturate(eye / 80.0 - 0.6) * (1.0 - open);
                float3 inside = 0;
                if (open > 0.01) inside = Within(i.om, rd, size, big.rgb, id, 7.5, turn) * open;
                if (broad > 0.01)
                {
                    float other;
                    inside += Within(i.om, rd, size, big.rgb, id + 0.31, 21.0, other) * broad;
                    turn = lerp(other, turn, saturate(open * 2.0));
                }
                inside *= lerp(0.35, 1.0, shade) * (0.35 + 0.65 * nv);
                col *= 1.0 - (0.35 * open + 0.45 * broad) * nv;

                // ---- a few wide inner fractures: flat planes deep in the body that catch the light
                const float3 cut[3] = { float3(0.78, 0.52, 0.34), float3(-0.46, 0.62, 0.64), float3(0.24, 0.58, -0.78) };
                float vein = 0.0, blur = length(fwidth(inm));
                [unroll] for (int k = 0; k < 3; k++)
                {
                    float gap = 26.0 + 9.0 * k, t = dot(inm, cut[k]) / gap + 0.37 * k + id * 0.21;
                    float d = abs(frac(t) - 0.5) * gap, w = 0.55 + blur;
                    float spot = saturate((k == 0 ? big.g : k == 1 ? big.b : big.a) * 2.2 - 0.25);
                    vein = max(vein, smoothstep(w, w * 0.25, d) * spot);
                }
                vein *= saturate(nv * 1.6) * _Heart.z;

                // ---- rock crust and dust where it leaves the ground
                float crust = saturate(1.15 - (i.om.y + fine.r * 4.0 + big.a * 5.0) / max(_Crust, 0.5));
                crust = smoothstep(0.15, 0.75, crust) * (1.0 - tip);
                col = lerp(col, _CrustColor.rgb * (0.80 + 0.35 * fine.g), crust * 0.9);

                // ---- the sun: a bright bevel, light through thin edges and tips
                Light sun = GetMainLight();
                float back = pow(saturate(dot(v, -normalize(sun.direction + n * 0.35))), 3.0);
                float thin = saturate(edge * 0.6 + tip * 0.5 + pow(1.0 - nv, 3.0) * 0.5) * (1.0 - crust);
                col += edge * _BaseColor.rgb * 0.55 * (1.0 - crust);
                float3 through = _RimColor.rgb * sun.color * (0.10 + 0.55 * back) * thin * lerp(0.6, 1.0, shade);
                float3 sheen = _RimColor.rgb * sun.color * vein * 0.22 * saturate(dot(n, sun.direction) * 0.5 + 0.5);

                // ---- the light inside: strongest where a face is turned to the eye, held round the core, dim at the foot
                float h = (up - _Heart.x) / max(_Heart.y, 0.05);
                // The core shows in the clefts between the fused crystals (where the baked shade is deep), hardly on open faces.
                float band = exp(-h * h), cleft = saturate((0.58 - shade) * 3.0);
                float breath = 1.0 + _Heart.w * 0.12 * sin(_Time.y * 1.3 + i.ws.x * 0.05);
                float core = band * (cleft * (0.45 + 0.55 * nv) * 1.05 + pow(nv, 3.0) * 0.14 * (0.6 + 0.4 * big.r)) * breath;
                float inner = core + vein * (0.35 + 0.60 * band) + (edge * 0.20 + tip * tip * 0.34) * (0.30 + 0.70 * nv);
                inner *= (1.0 - crust) * smoothstep(0.0, 0.30, up) * lerp(_DayGlow, 1.0, night) * lerp(1.0, 0.40 + 1.2 * turn, max(open, broad));
                float3 glow = min(_GlowColor.rgb * inner, 1.5);

                LookSurfaceData s;
                s.col = saturate(col);
                s.n = n;
                s.smooth = lerp(_Smoothness - 0.10 * saturate(fine.a), 0.22, crust);
                s.metal = 0.0;
                s.ao = lerp(0.50, 1.0, shade);
                s.height = 0.8;
                s.emission = glow + min(through + sheen, 0.9) + inside * (1.0 - crust);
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
