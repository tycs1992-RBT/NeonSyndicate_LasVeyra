// Look Revamp ice: the clear crystal of the Glass family (gauntlets, crew crystals, arrows, shards). Every flat face is its
// own facet with a bright cut edge, the body is aqua and gets deeper where the eye looks straight into it, pale cracks and a
// milky layer lie inside and move with the eye, what stands behind shows through stained and shifted, flat angles mirror the
// sky. Nothing is added to the picture: every light is laid over it, so the ice stays aqua against a bright day sky.
// One pass. It writes depth, so a gauntlet can never show its parts through each other in the wrong order.
Shader "NeonSyndicate/Look Ice"
{
    Properties
    {
        [HDR][MainColor] _BaseColor("Body (alpha: how much of the body covers what is behind)", Color) = (0.13,0.62,0.74,0.55)
        [HDR] _DeepColor("Deep (seen flat on)", Color) = (0.015,0.20,0.30,1)
        [HDR] _EdgeColor("Cut edges and rim", Color) = (0.70,1.75,1.85,1)
        [HDR] _GlowColor("Cracks inside", Color) = (0.42,1.55,1.75,1)
        _Glow("Strength of the cracks inside", Range(0,4)) = 1
        _Lit("Lit crystal (0 clear ice, 1 a glowing crack)", Range(0,1)) = 0
        _Solid("How solid it stands in the picture", Range(0,1)) = 0.84
        _Scale("Size of the crack web in metres", Float) = 0.085
        _Seen("Sees what stands behind (0 without the camera's opaque picture)", Range(0,1)) = 1
        [HDR] _EmissionColor("Unused", Color) = (0,0,0,1)
        [MainTexture] _BaseMap("Unused", 2D) = "white" {}
    }
    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    CBUFFER_START(UnityPerMaterial)
    float4 _BaseColor, _DeepColor, _EdgeColor, _GlowColor, _EmissionColor, _BaseMap_ST;
    float _Glow, _Lit, _Solid, _Scale, _Seen;
    CBUFFER_END
    ENDHLSL
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-100" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Name "Ice"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            ZWrite On
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "LookCommon.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            struct A { float4 p : POSITION; float3 n : NORMAL; float4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V
            {
                float4 pos : SV_POSITION;
                float3 ws : TEXCOORD0;
                float3 nw : TEXCOORD1;
                float3 os : TEXCOORD2;
                float4 c : TEXCOORD3;
                float4 sky : TEXCOORD4;     // rgb the light of the sky on this facet, a fog
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            V Vert(A i)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_TRANSFER_INSTANCE_ID(i, o);
                o.ws = TransformObjectToWorld(i.p.xyz);
                o.pos = TransformWorldToHClip(o.ws);
                o.nw = TransformObjectToWorldNormal(i.n);
                o.os = i.p.xyz * LookScale();
                o.c = i.c;
                o.sky = float4(SampleSH(o.nw), ComputeFogFactor(o.pos.z));
                return o;
            }
            // Healed cracks inside the ice: thin long veins where a sheet of noise crosses a shell that lies under the skin.
            float Cracks(float3 q, out float milk)
            {
                float4 a = LookN(q * float3(0.26, 0.10, 0.26) + 0.17);
                float u = abs(a.r), wide = max(fwidth(u) * 1.4, 0.016);
                milk = a.g;
                return (1.0 - smoothstep(wide * 0.35, wide, u)) * saturate(0.05 / wide) * saturate(a.b * 2.0 + 0.9);
            }
            half4 Frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 v = GetWorldSpaceNormalizeViewDir(i.ws), n = normalize(i.nw) * (front ? 1.0 : -1.0);
                float nv = saturate(dot(n, v)), f1 = 1.0 - nv, bend = f1 * f1;
                bend *= bend * f1;
                float night = _LookWeather.y, back = front ? 0.0 : 1.0;
                // The cut edges: a flat face has one normal, so the normal only changes where two faces meet.
                float3 dn = fwidth(i.nw);
                float edge = saturate(dot(dn, dn) * 14.0 - 0.02);
                // Every facet has its own depth of colour.
                float tone = 0.5 + 0.5 * sin(dot(n, float3(9.1, 13.7, 6.3)));
                float deep = saturate(nv * 0.70 + (tone - 0.5) * 0.80 + back * 0.35 + (1.0 - i.c.r) * 0.4);
                // The light that falls on it.
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.ws));
                float3 day = sun.color * sun.shadowAttenuation;
                float3 light = i.sky.rgb + day * (0.30 + 0.70 * saturate(dot(n, sun.direction)));
                float level = clamp(dot(light, float3(0.3, 0.6, 0.1)), 0.22, 1.5);
                // What stands behind: stained by the way through the ice, shifted by the slope of the facet.
                float2 uv = GetNormalizedScreenSpaceUV(i.pos);
                float3 nview = TransformWorldToViewDir(n);
                float3 behind;
                [branch] if (_Seen > 0.5) behind = SampleSceneColor(saturate(uv - nview.xy * (0.022 / max(distance(i.ws, _WorldSpaceCameraPos), 0.35))));
                else behind = GlossyEnvironmentReflection(half3(normalize(n * 0.35 - v)), half(0.35), half(1));
                float3 stain = lerp(float3(0.50, 0.88, 0.97), _BaseColor.rgb, 0.35 + 0.65 * deep);
                float3 body = lerp(_BaseColor.rgb, _DeepColor.rgb, deep) * (light * 0.8 + 0.10 * night);
                float3 col = lerp(behind * stain, body, saturate(_BaseColor.a + back * 0.2));
                // Cracks and a milky layer inside, on two shells under the skin: they move against the facets as the eye moves.
                float3 rd = normalize(TransformWorldToObjectDir(normalize(refract(-v, n, 0.72) + 1e-4), false) * LookScale());
                float3 p = i.os / max(_Scale, 0.01);
                float m0, m1;
                float c0 = Cracks(p + rd * 0.35, m0), c1 = Cracks(p.yzx * 1.7 + rd.yzx * 1.10 + 3.1, m1);
                float crack = saturate(c0 + c1 * 0.55) * (1.0 - back * 0.5);
                float milk = saturate(m0 * 0.9 + m1 * 0.5 - 0.15) * (1.0 - _Lit);
                col = lerp(col, float3(0.62, 0.90, 0.96) * level, milk * 0.22);
                // The sky at flat angles, cold, laid over and never added.
                float3 mirror = GlossyEnvironmentReflection(half3(reflect(-v, n)), half(0.07), half(1)) * float3(0.62, 0.90, 1.0);
                col = lerp(col, mirror, (0.05 + 0.55 * bend) * (1.0 - back));
                // The sun on one facet.
                float glint = pow(saturate(dot(n, normalize(sun.direction + v))), 180.0) * (1.0 - back);
                // A lit crystal glows through its whole body; clear ice only in its cracks. Less at night, when the eye is wide open.
                float shine = LookEyeDim(0.85);
                float3 glow = _GlowColor.rgb * (shine * _Glow);
                col = lerp(col, glow * (0.55 + 0.45 * tone), _Lit * 0.72);
                col = lerp(col, glow, crack * saturate(0.55 + 0.45 * _Glow) * (1.0 - _Lit * 0.5));
                // The cut edges and the cold rim. The far side of a crystal only hints at its edges.
                float rim = saturate(edge * lerp(1.0, 0.3, back) + (bend * 0.85 + glint) * (1.0 - back));
                col = lerp(col, _EdgeColor.rgb * ((level * 0.85 + 0.10) * shine), rim * 0.92);
                float alpha = saturate(_Solid + (1.0 - _Solid) * saturate(rim + crack + _Lit)) * i.c.a;
                col = MixFog(col, i.sky.a);
                return half4(min(max(col, 0.0), 12.0), alpha);
            }
            ENDHLSL
        }
        // A lit crack is drawn with the solid things (see LookIce.Lit), so it needs their shadow and depth passes. Clear ice
        // in the see-through queue only ever uses the shadow.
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
}
