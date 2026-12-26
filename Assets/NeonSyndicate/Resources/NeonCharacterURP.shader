// Character shading for Neon Syndicate's enhanced humans on the Universal Render Pipeline: the URP twin of
// NeonCharacter.shader (same properties, same surface), lit by URP's physically based lighting (main and additional
// lights including Forward+, shadows, fog, spherical harmonics, reflection probes, screen space occlusion).
// Palette albedo (UV0), per-cell metallic, smoothness and fabric-detail strength (_MGTex), glowing seams and lit
// irises (_EmTex), a tiling fabric and tech-weave detail normal map on the second UV set, a soft rim light, wetness,
// and per-renderer hit flash and glow pulse. Phase 2 adds the same per-row shading models as the Built-in shader
// (skin scatter and thin-skin transmission on palette row 0, cloth sheen on rows 1 and 3, a hair strand highlight on
// row 2); here they are evaluated for the main light only (additional lights keep plain PBR).
// SRP Batcher: every material property lives in the UnityPerMaterial constant buffer, declared once for all passes.
// _HitFlash and _Glow come per renderer through a MaterialPropertyBlock (HumanoidRig); Unity draws renderers that
// carry a property block outside the SRP Batcher, with the block's values, so they stay correct (just unbatched).
// The URP SubShader is only compiled when the URP package is installed (PackageRequirements); the second SubShader
// keeps this file valid in a Built-in-only project. Mats.CharacterMaterial only picks this shader on URP.
Shader "NeonSyndicate/Character URP"
{
    Properties
    {
        _MainTex ("Palette", 2D) = "white" {}
        _MGTex ("Metal (R) Detail (G) Smooth (A)", 2D) = "black" {}
        _EmTex ("Emission Palette", 2D) = "black" {}
        _DetailTex ("Detail Normal", 2D) = "bump" {}
        _DetailStrength ("Detail Strength", Range(0, 2)) = 0.75
        _EmissionBoost ("Emission Boost", Float) = 2.4
        _RimColor ("Rim Color (A = strength)", Color) = (0.6, 0.78, 1, 0.14)
        _HitFlash ("Hit Flash", Float) = 0
        _Glow ("Glow Pulse", Float) = 1
        _Wet ("Wetness", Range(0, 1)) = 0
        _SkinScatter ("Skin Scatter (RGB tint, A strength)", Color) = (1.0, 0.32, 0.22, 0.6)
        _ClothSheen ("Cloth Sheen (RGB tint, A strength)", Color) = (1.0, 1.0, 1.0, 0.22)
        _HairAniso ("Hair Highlight (RGB tint, A strength)", Color) = (1.0, 0.92, 0.82, 0.35)
        _LookTone ("Look tone", Color) = (1, 1, 1, 1)
        _LookPearl ("Own hide colour (a: how much)", Color) = (0, 0, 0, 0)
        _LookWing ("Own wing colour", Color) = (0, 0, 0, 0)
        _LookHeart ("Crystal heart colour (a: how much)", Color) = (0, 0, 0, 0)
        _LookStain ("Crystal heart hide (a: how much)", Color) = (0, 0, 0, 0)
        _LookFade ("Opens a window where it covers the hero", Range(0, 1)) = 0
    }

    SubShader
    {
        PackageRequirements
        {
            "com.unity.render-pipelines.universal": "17.3.0"
        }
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
            "RenderPipeline" = "UniversalPipeline"
            "UniversalMaterialType" = "Lit"
            "IgnoreProjector" = "True"
        }
        LOD 300

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        // One layout for every pass (an SRP Batcher requirement).
        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            float4 _DetailTex_ST;
            half _DetailStrength;
            half _EmissionBoost;
            half4 _RimColor;
            half _HitFlash;
            half _Glow;
            half _Wet;
            half4 _SkinScatter;
            half4 _ClothSheen;
            half4 _HairAniso;
            half4 _LookTone;
            half4 _LookPearl;
            half4 _LookWing;
            half4 _LookHeart;
            half4 _LookStain;
            half _LookFade;
        CBUFFER_END

        // What has to stay in view, the same for every body: Malik and the enemy he fights, and how wide the window is there (0 is none).
        float4 _LookHero, _LookFoe;

        // A body between the camera and one of them opens a window: only the grains that cover him vanish, so a great beast stays
        // whole. The same rule stands in CompanionViewRules.Gone, where it is tested: change both together.
        float LookWindow(float3 way, float4 keep)
        {
            float3 to = keep.xyz - _WorldSpaceCameraPos;
            float dist = max(length(to), 0.01), along = dot(way, to / dist);
            float off = length(way - to * (along / dist)), wide = keep.w * saturate(along / dist) + 0.25;
            return keep.w > 0.0 ? saturate((wide * 1.3 - off) / (wide * 0.45)) * saturate((dist - 0.35 - along) * 1.6) : 0.0;
        }

        void LookNear(float4 pos)
        {
            if (_LookFade < 0.01) return;
            float3 way = ComputeWorldSpacePosition(pos.xy / _ScaledScreenParams.xy, pos.z, UNITY_MATRIX_I_VP) - _WorldSpaceCameraPos;
            float lookGone = max(max(LookWindow(way, _LookHero), LookWindow(way, _LookFoe)), saturate((2.2 - length(way)) * 1.2)) * 0.94 * _LookFade;
            if (lookGone > 0.01) clip(frac(52.9829189 * frac(dot(floor(pos.xy), float2(0.06711056, 0.00583715)))) - lookGone);
        }

        TEXTURE2D(_MainTex);    SAMPLER(sampler_MainTex);
        TEXTURE2D(_MGTex);      SAMPLER(sampler_MGTex);
        TEXTURE2D(_EmTex);      SAMPLER(sampler_EmTex);
        TEXTURE2D(_DetailTex);  SAMPLER(sampler_DetailTex);
        ENDHLSL

        // ------------------------------------------------------------------ forward lighting
        // LightMode UniversalForwardOnly, as URP's own forward-only shaders use: drawn by the Forward and Forward+
        // renderers like UniversalForward, and still drawn if the renderer is switched to Deferred.
        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode" = "UniversalForwardOnly" }

            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex CharacterVertex
            #pragma fragment CharacterFragment

            // URP lighting keywords (the same set URP Lit compiles for forward rendering).
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv0 : TEXCOORD0;
                float2 uv1 : TEXCOORD1;
                float4 restPose : TEXCOORD2;      // Look Revamp: creatures carry their rest pose and cover here (people: zero)
                float3 restNormal : TEXCOORD3;
                float4 shade : COLOR;             // Look Revamp: x shade, y edge wear
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 uv : TEXCOORD0;            // xy palette (_MainTex_ST), zw detail (_DetailTex_ST)
                float3 positionWS : TEXCOORD1;
                float4 restPose : TEXCOORD13;
                float3 restNormal : TEXCOORD14;
                float3 tone : TEXCOORD15;         // Look Revamp: the palette colour, read per vertex so that it blends
                float4 shade : TEXCOORD16;        // x shade, y edge wear, z metal, w smooth
                float3 glow : TEXCOORD17;
                float3 normalWS : TEXCOORD2;
                half4 tangentWS : TEXCOORD3;      // xyz tangent, w bitangent sign
            #ifdef _ADDITIONAL_LIGHTS_VERTEX
                half4 fogFactorAndVertexLight : TEXCOORD4;
            #else
                half fogFactor : TEXCOORD4;
            #endif
            #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                float4 shadowCoord : TEXCOORD5;
            #endif
                DECLARE_LIGHTMAP_OR_SH(staticLightmapUV, vertexSH, 6);
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // Look Revamp: natural hide colours, picked by the vertex colour byte (0: the palette's own).
            static const float3 LookTint[20] = { float3(0, 0, 0), float3(.40, .46, .53), float3(.36, .25, .14), float3(.60, .52, .40), float3(.46, .34, .20), float3(.25, .255, .27), float3(.17, .085, .055), float3(.27, .235, .19), float3(.10, .11, .13), float3(.62, .40, .05), float3(.10, .068, .045), float3(.36, .10, .09), float3(.62, .55, .43), float3(.42, .52, .60), float3(.52, .49, .66), float3(.030, .030, .034), float3(.75, .38, .08), float3(.62, .65, .68), float3(.20, .125, .37), float3(.115, .135, .165) };

            Varyings CharacterVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normalInput = GetVertexNormalInputs(input.normalOS, input.tangentOS);

                output.uv.xy = TRANSFORM_TEX(input.uv0, _MainTex);
                output.uv.zw = TRANSFORM_TEX(input.uv1, _DetailTex);
                output.positionWS = vertexInput.positionWS;
                output.normalWS = normalInput.normalWS;
                real sign = input.tangentOS.w * GetOddNegativeScale();
                output.tangentWS = half4(normalInput.tangentWS.xyz, sign);

                half fogFactor = ComputeFogFactor(vertexInput.positionCS.z);
            #ifdef _ADDITIONAL_LIGHTS_VERTEX
                half3 vertexLight = VertexLighting(vertexInput.positionWS, normalInput.normalWS);
                output.fogFactorAndVertexLight = half4(fogFactor, vertexLight);
            #else
                output.fogFactor = fogFactor;
            #endif
            #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                output.shadowCoord = GetShadowCoord(vertexInput);
            #endif
                half4 probeOcclusion = 0;
                OUTPUT_SH4(vertexInput.positionWS, output.normalWS.xyz, GetWorldSpaceNormalizeViewDir(vertexInput.positionWS), output.vertexSH, probeOcclusion);
                output.positionCS = vertexInput.positionCS;
                if (input.restPose.w > 15.5 && input.restPose.w < 16.5 && frac(sin(floor(_Time.y * 13.0) * 12.9898 + floor(input.shade.y * 5.0) * 78.233) * 43758.547) < 0.62) output.positionCS = float4(0, 0, 0, 1);
                output.restPose = input.restPose;
                output.restNormal = input.restNormal;
                half4 lookMg = SAMPLE_TEXTURE2D_LOD(_MGTex, sampler_MGTex, output.uv.xy, 0);
                output.tone = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, output.uv.xy, 0).rgb;
                output.shade = float4(input.shade.xy, lookMg.r, lookMg.a);
                output.glow = SAMPLE_TEXTURE2D_LOD(_EmTex, sampler_EmTex, output.uv.xy, 0).rgb;
                int lookTint = (int)(input.shade.z * 255.0 + 0.5);
                if (input.restPose.w > 0.5 && lookTint > 0 && lookTint < 20) { output.tone = LookTint[lookTint]; output.shade.zw = float2(0.0, 0.34); }
                return output;
            }

            TEXTURE2D(_LookHide); SAMPLER(sampler_LookHide);
            TEXTURE2D(_LookRockC); TEXTURE2D(_LookRockN); TEXTURE2D(_LookIronC); TEXTURE2D(_LookIronN); TEXTURE2D(_LookLeatherN);
            #define TRI(map, tile) (SAMPLE_TEXTURE2D(map, sampler_LookHide, p.zy / (tile)) * w.x + SAMPLE_TEXTURE2D(map, sampler_LookHide, p.xz / (tile)) * w.y + SAMPLE_TEXTURE2D(map, sampler_LookHide, p.xy / (tile)) * w.z)

            float3 LookTriN(TEXTURE2D_PARAM(map, smp), float3 p, float3 n, float3 w, float tile, float k)
            {
                float3 x = UnpackNormalScale(SAMPLE_TEXTURE2D(map, smp, p.zy / tile), k), y = UnpackNormalScale(SAMPLE_TEXTURE2D(map, smp, p.xz / tile), k), z = UnpackNormalScale(SAMPLE_TEXTURE2D(map, smp, p.xy / tile), k);
                return float3(0, x.y, x.x) * w.x + float3(y.x, 0, y.y) * w.y + float3(z.x, z.y, 0) * w.z;
            }

            // Look Revamp: what covers a creature, laid on its rest pose, which is scaled so that every animal is 1.4 m long.
            // Kinds: 1 scales, 2 fur, 3 chitin, 4 stone, 5 old iron, 6 thin skin, 7 wing, 8 horn, 9 crystal, 10 eye.
            // 11 golem heart, 12 grown crystal (shade.y runs from root to tip), 13 wet black, 14 iris, 15 molten seam, 16 lightning, 17 plain light, 18 smoke. shade.z picks a natural hide colour from LookTint (0: the palette's own).
            // Natural hide colours, in the order of TINT in tools/look/blender/clay.py.

            float LookCover(float3 p, float3 n, float kind, inout float3 col, inout float smooth, inout float metal, out float3 lean, out float glow)
            {
                glow = 1;
                float3 w = pow(abs(n), 4.0); w /= max(w.x + w.y + w.z, 1e-4);
                float up = n.y * 0.5 + 0.5, height = 0; float3 tone = 1; lean = 0;
                half4 big = SAMPLE_TEXTURE2D(_LookHide, sampler_LookHide, p.xz * 0.35 + p.y * 0.27);
                [branch] if (kind < 1.5)
                {
                    half4 h = TRI(_LookHide, 0.36), f = TRI(_LookHide, 0.095);
                    height = h.r * 0.0042 + f.r * 0.0009;
                    tone = lerp(0.42, 1.30, h.r) * lerp(0.85, 1.08, f.r) * lerp(0.80, 1.22, h.a);
                    smooth += lerp(-0.18, 0.12, h.r) - 0.10;
                    lean = LookTriN(TEXTURE2D_ARGS(_LookLeatherN, sampler_LookHide), p, n, w, 0.5, 0.5);
                }
                else if (kind < 2.5)
                {
                    float3 q = p; float2 a = q.zy * float2(1.1, 5.0), b = q.xz * float2(5.0, 1.1), c = q.xy * float2(5.0, 1.1);
                    half4 h = SAMPLE_TEXTURE2D(_LookHide, sampler_LookHide, a) * w.x + SAMPLE_TEXTURE2D(_LookHide, sampler_LookHide, b) * w.y + SAMPLE_TEXTURE2D(_LookHide, sampler_LookHide, c) * w.z;
                    height = h.b * 0.0022; tone = lerp(0.72, 1.28, h.b); smooth = min(smooth, 0.30);
                }
                else if (kind < 3.5)
                {
                    half4 h = TRI(_LookHide, 1.15), f = TRI(_LookHide, 0.16);
                    height = -h.g * 0.0050 + f.b * 0.0010; tone = lerp(1.12, 0.45, h.g) * lerp(0.74, 1.22, f.b) * lerp(0.78, 1.2, h.a); smooth += 0.08 - 0.22 * f.b - 0.2 * h.g;
                }
                else if (kind < 4.5)
                {
                    float3 s = TRI(_LookRockC, 0.85).rgb; float l = dot(s, float3(0.3, 0.6, 0.1));
                    s = lerp(l.xxx * float3(0.94, 0.98, 1.02), s, 0.30);
                    // Rock keeps a breath of its own colour: grey for the dark ones, sandstone and ice for the light ones.
                    float own = saturate(dot(col, float3(0.3, 0.6, 0.1)) * 3.2 - 0.12);
                    col = lerp(s * 0.95, col * (0.45 + 1.9 * l), 0.20 + 0.55 * own) * lerp(0.72, 1.18, l * 2.0); smooth = 0.14 + 0.25 * l; metal = 0;
                    lean = LookTriN(TEXTURE2D_ARGS(_LookRockN, sampler_LookHide), p, n, w, 0.85, 1.25);
                }
                else if (kind < 5.5)
                {
                    float3 s = TRI(_LookIronC, 0.8).rgb; half4 h = TRI(_LookHide, 1.6); float rust = saturate(big.b * 2.4 - 0.75);
                    col = lerp(max(col, 0.06) * (0.55 + 1.4 * dot(s, float3(0.3, 0.6, 0.1))), s, rust * 0.75) * lerp(1.0, 0.45, h.g); metal = lerp(metal, 0.1, rust); smooth = lerp(0.52, 0.2, rust);
                    height = -h.g * 0.0040; lean = LookTriN(TEXTURE2D_ARGS(_LookIronN, sampler_LookHide), p, n, w, 0.8, 0.8);
                }
                else if (kind < 6.5)
                {
                    half4 h = TRI(_LookHide, 0.9), f = TRI(_LookHide, 0.22); float vein = pow(h.g, 3.0);
                    height = vein * 0.0022 + f.b * 0.0012; tone = lerp(0.78, 1.22, f.b) * lerp(1.0, 0.62, vein); smooth = clamp(smooth, 0.28, 0.52);
                    lean = LookTriN(TEXTURE2D_ARGS(_LookLeatherN, sampler_LookHide), p, n, w, 0.45, 0.8);
                }
                else if (kind < 7.5)
                {
                    half4 h = TRI(_LookHide, 0.8), f = TRI(_LookHide, 0.20); float vein = pow(h.g, 2.0);
                    height = vein * 0.0030 + f.b * 0.0014; tone = lerp(1.15, 0.45, vein) * lerp(0.75, 1.25, f.b); smooth = 0.36; glow = 0.05 + 0.20 * f.b * (1.0 - vein);
                    lean = LookTriN(TEXTURE2D_ARGS(_LookLeatherN, sampler_LookHide), p, n, w, 0.4, 0.9);
                }
                else if (kind < 8.5) { half4 f = TRI(_LookHide, 0.11), h = TRI(_LookHide, 0.5); height = f.b * 0.0012; tone = lerp(0.62, 1.25, f.b) * lerp(0.75, 1.15, h.b); smooth = clamp(smooth, 0.3, 0.55); }
                else if (kind < 9.5) { half4 h = TRI(_LookHide, 0.55); tone = lerp(0.62, 1.18, h.b); smooth = 0.86; }
                else if (kind < 10.5) { half4 h = TRI(_LookHide, 0.42); lean = 0; glow = 0.22 + 0.95 * h.g * h.g; tone = 0.6; }
                else if (kind > 11.5)
                {
                    lean = 0; metal = 0;
                    if (kind < 12.5) { half4 h = TRI(_LookHide, 0.55); tone = lerp(0.70, 1.15, h.b); smooth = 0.90; }
                    else if (kind < 13.5) { col = 0.005; smooth = 0.96; glow = 0; }
                    else if (kind < 14.5) { half4 h = TRI(_LookHide, 0.10); col = col * 0.30 + 0.012; tone = lerp(0.6, 1.35, h.b); smooth = 0.95; glow = 0.035; }
                    else if (kind < 15.5)
                    {
                        half4 h = TRI(_LookHide, 0.62), f = TRI(_LookHide, 0.19); float hot = saturate(0.18 + h.b * 0.75 + f.b * 0.45 - h.g * 0.3 + 0.10 * sin(_Time.y * 1.3 + big.b * 11.0));
                        glow = 0.10 + 1.9 * hot * hot; col = 0.03; smooth = 0.3; height = f.b * 0.002;
                    }
                    else { col = kind < 17.5 ? 0.0 : 0.012; smooth = 0.2; glow = kind < 16.5 ? 3.2 : kind < 17.5 ? 1.8 : 0.0; }
                }
                else
                {
                    // The heart of a golem: dark rock with light running through its cracks.
                    float3 s = TRI(_LookRockC, 0.7).rgb; half4 h = TRI(_LookHide, 1.0); float vein = pow(h.g, 3.0);
                    glow = 0.02 + 1.9 * vein * vein; col = lerp(dot(s, float3(0.3, 0.6, 0.1)).xxx * 0.55, col, 0.12); smooth = 0.2; metal = 0; height = -vein * 0.004;
                    lean = LookTriN(TEXTURE2D_ARGS(_LookRockN, sampler_LookHide), p, n, w, 0.7, 1.1);
                }
                if (kind < 8.5) tone *= lerp(1.18, 0.84, smoothstep(0.35, 0.95, up) * (kind < 3.5 ? 1.0 : 0.3)) * lerp(0.80, 1.20, big.b);
                col *= tone;
                return height;
            }

            // The light of a blow: which crystal struck rides in the whole part of the number (Core/Look/HitTint.cs).
            half3 HitLight(float packed)
            {
                float k = floor(packed * 0.5 + 0.0005), s = saturate(packed - 2.0 * k);
                half3 c = k < 0.5 ? half3(1.0, 0.72, 0.48) : k < 1.5 ? half3(1.35, 0.42, 0.06) : k < 2.5 ? half3(0.06, 1.15, 0.95) : k < 3.5 ? half3(0.80, 0.20, 1.45) : half3(0.62, 1.05, 1.35);
                return c * s;
            }

            half4 CharacterFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                LookNear(input.positionCS);

                // ---- the surface, exactly as NeonCharacter.shader's surf()
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv.xy);
                half4 mg = SAMPLE_TEXTURE2D(_MGTex, sampler_MGTex, input.uv.xy);
                half3 em = SAMPLE_TEXTURE2D(_EmTex, sampler_EmTex, input.uv.xy).rgb;
                half3 dn = UnpackNormal(SAMPLE_TEXTURE2D(_DetailTex, sampler_DetailTex, input.uv.zw));
                half k = mg.g * _DetailStrength;
                half3 normalTS = normalize(half3(dn.xy * k, 1.0));

                SurfaceData surface = (SurfaceData)0;
                float3 lookN = normalize(input.normalWS);
                float kind = input.restPose.w, shade = input.shade.x; float3 crystal = 0;
                if (kind > 0.5)
                {
                    // A companion with colours of its own: hide, wing skin and pale clear crystal.
                    bool cut = (kind > 8.5 && kind < 9.5) || (kind > 11.5 && kind < 12.5); float3 own = input.tone.rgb * _LookTone.rgb;
                    // A pet with real scale shingles (_LookWing.a = 1, Glint): the pearl lies on the pale scale faces only. The dark skin between
                    // them, the claws and the eye rims keep their own dark, and the warm belly keeps most of its warmth.
                    float lookLum = saturate(dot(input.tone.rgb, 0.6)), lookShare = _LookPearl.a;
                    bool lookScaled = _LookWing.a > 0.5 && !cut && !(kind > 6.5 && kind < 7.5);
                    if (lookScaled) lookShare *= smoothstep(0.25, 0.75, lookLum) * (1.0 - 0.8 * saturate((input.tone.r - input.tone.b) * 4.0));
                    if (kind < 9.5 || cut) own = lerp(own, (cut ? lerp(_LookPearl.rgb, float3(0.78, 0.94, 1.0), _LookWing.a > 0.5 ? 0.45 : 0.75) : kind > 6.5 && kind < 7.5 ? _LookWing.rgb : _LookPearl.rgb) * lerp(0.80, 1.12, lookLum), lookShare);
                    // The crystal heart a pet carries: its crystals, eyes, wings and seams take the heart's colour, the hide drifts after it.
                    float lookLit = saturate(dot(input.tone.rgb, float3(0.35, 0.5, 0.15)) * 1.6), lookLamp = max(input.glow.r, max(input.glow.g, input.glow.b));
                    bool lookWing = kind > 6.5 && kind < 7.5, lookIris = kind > 13.5 && kind < 14.5;
                    if (cut || lookIris) own = lerp(own, _LookHeart.rgb * lerp(0.70, 1.15, lookLit), _LookHeart.a);
                    else if (lookWing) own = lerp(own, lerp(_LookStain.rgb, _LookHeart.rgb, 0.55), _LookHeart.a);
                    else if (kind < 8.5) own = lerp(own, _LookStain.rgb * lerp(0.75, 1.25, lookLit), _LookStain.a);
                    if (lookWing) lookLamp = max(lookLamp, 0.9);
                    float3 lookGlow = lerp(input.glow, _LookHeart.rgb * lookLamp, _LookHeart.a);
                    c.rgb = own; mg.r = input.shade.z; mg.a = input.shade.w; em = lookGlow; k = 0; normalTS = half3(0, 0, 1);
                    float wear = saturate((input.shade.y - 0.5) * 2.0), dent = saturate((0.5 - input.shade.y) * 2.0);
                    // The old palettes are close to black: give the light something to work with.
                    if (kind < 8.5) c.rgb = c.rgb * 1.15 + 0.020;
                    float smooth = mg.a, metal = mg.r, glow; float3 lean, col = c.rgb;
                    float height = LookCover(input.restPose.xyz, normalize(input.restNormal + 1e-5), kind, col, smooth, metal, lean, glow); em *= glow; em /= 1.0 + dot(em, float3(0.3, 0.5, 0.2)) * 0.4;
                    // Young pale hide: the grooves between the scales stay soft.
                    if (kind < 8.5) col = lerp(col, own * 1.05, _LookPearl.a * (_LookWing.a > 0.5 ? 0.22 * saturate(input.shade.y * 2.0 - 0.4) : 0.62));
                    if (kind < 8.5 || (kind > 10.5 && kind < 11.5)) { col = lerp(col, col * 1.7 + 0.03, wear * (kind > 3.5 ? 0.55 : 0.30)) * (1.0 - 0.45 * dent) * lerp(0.42, 1.0, shade); smooth *= 1.0 - 0.4 * dent; }
                    c.rgb = saturate(col); mg.a = saturate(smooth); mg.r = saturate(metal);
                    // The bump from the height itself, so no tangents are needed; the scan leans the normal in the rest pose.
                    float3 dx = ddx(input.positionWS), dy = ddy(input.positionWS), rx = ddx(input.restPose.xyz), r1 = cross(dy, lookN), r2 = cross(lookN, dx);
                    float det = dot(dx, r1), fade = saturate(1.5 - length(input.positionWS - _WorldSpaceCameraPos) * 0.045), unit = length(dx) / max(length(rx), 1e-6);
                    float3 slope = sign(det) * (ddx(height) * r1 + ddy(height) * r2);
                    float3 ry = ddy(input.restPose.xyz); float3 t0 = normalize(rx + 1e-7), tw = normalize(dx + 1e-7), rn = normalize(input.restNormal + 1e-5), b0 = cross(rn, t0), bw = cross(lookN, tw) * (dot(cross(lookN, tw), dy) * dot(b0, ry) < 0 ? -1.0 : 1.0);
                    lookN = normalize(abs(det) * lookN - slope * unit * fade * 1.6);
                    lookN = normalize(lookN + (tw * dot(lean, t0) + bw * dot(lean, b0)) * saturate(fade + 0.25));
                    if (kind > 17.5)
                    {
                        // Smoke: its edges fray and drift, and catch a little violet light.
                        float3 drift = input.restPose.xyz * 3.1 + float3(0.0, -_Time.y * 0.22, _Time.y * 0.05); float nv = saturate(dot(lookN, normalize(_WorldSpaceCameraPos - input.positionWS)));
                        float puff = SAMPLE_TEXTURE2D(_LookHide, sampler_LookHide, drift.xy * 0.35 + drift.z * 0.2).b * 0.6 + SAMPLE_TEXTURE2D(_LookHide, sampler_LookHide, drift.zy * 0.8).b * 0.4;
                        float grain = frac(52.9829189 * frac(dot(input.positionCS.xy, float2(0.06711056, 0.00583715)))); clip(nv * 1.5 + puff * 0.9 - 0.62 - grain * 0.55);
                        crystal = float3(0.16, 0.10, 0.42) * pow(1.0 - nv, 2.0) * (0.25 + puff) * 0.55;
                    }
                    if ((kind > 8.5 && kind < 9.5) || (kind > 11.5 && kind < 12.5))
                    {
                        // Crystal with depth: what stands behind shows through, bent and stained; the light sits at the root and thins out to a clear tip.
                        float3 look = normalize(_WorldSpaceCameraPos - input.positionWS); float nv = saturate(dot(lookN, look)), fr = pow(1.0 - nv, 2.5), along = kind > 11.5 ? input.shade.y : 0.45;
                        float3 bent = refract(-look, lookN, 0.68), deep = input.restPose.xyz * 2.1 + normalize(input.restNormal + 1e-5) * nv * 0.4; half crack = SAMPLE_TEXTURE2D(_LookHide, sampler_LookHide, deep.xy + deep.z * 0.7).g;
                        float3 stain = saturate(own * 1.5 + 0.10); crystal = GlossyEnvironmentReflection(half3(bent), 0.18, 1) * stain * lerp(0.45, 1.05, along) * lerp(0.4, 1.0, shade);
                        crystal += em * (kind > 11.5 ? 1.0 : 0.6) * (crack * crack * 0.9 + 0.25 * fr); em *= kind > 11.5 ? lerp(1.35, 0.10, smoothstep(0.0, 0.75, along)) + 0.45 * fr : 0.30 + 1.0 * fr + 0.4 * wear; c.rgb *= (0.40 + 0.35 * shade);
                    }
                }
                surface.albedo = c.rgb * (1.0 - _Wet * 0.25);
                surface.metallic = mg.r;
                surface.specular = half3(0.0, 0.0, 0.0);
                surface.smoothness = saturate(mg.a + _Wet * 0.35);
                surface.normalTS = normalTS;
                surface.occlusion = kind > 0.5 ? lerp(0.35, 1.0, shade) : 1.0;
                surface.alpha = 1.0;

                // ---- lighting inputs (as URP Lit's InitializeInputData)
                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.positionCS = input.positionCS;
                half3 viewDirWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float sgn = input.tangentWS.w;
                float3 bitangent = sgn * cross(input.normalWS.xyz, input.tangentWS.xyz);
                half3x3 tangentToWorld = half3x3(input.tangentWS.xyz, bitangent.xyz, input.normalWS.xyz);
                inputData.tangentToWorld = tangentToWorld;
                inputData.normalWS = NormalizeNormalPerPixel(TransformTangentToWorld(normalTS, tangentToWorld));
                if (kind > 0.5) inputData.normalWS = lookN;
                inputData.viewDirectionWS = viewDirWS;
            #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                inputData.shadowCoord = input.shadowCoord;
            #elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                inputData.shadowCoord = TransformWorldToShadowCoord(inputData.positionWS);
            #else
                inputData.shadowCoord = float4(0, 0, 0, 0);
            #endif
            #ifdef _ADDITIONAL_LIGHTS_VERTEX
                inputData.fogCoord = InitializeInputDataFog(float4(input.positionWS, 1.0), input.fogFactorAndVertexLight.x);
                inputData.vertexLighting = input.fogFactorAndVertexLight.yzw;
            #else
                inputData.fogCoord = InitializeInputDataFog(float4(input.positionWS, 1.0), input.fogFactor);
            #endif
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.bakedGI = SAMPLE_GI(input.staticLightmapUV, input.vertexSH, inputData.normalWS);
                inputData.shadowMask = SAMPLE_SHADOWMASK(input.staticLightmapUV);

                // ---- glow, rim light and hit flash (emission, on top of the lighting like the surface shader's)
                half rim = pow(1.0 - saturate(dot(viewDirWS, inputData.normalWS)), 3.0);
                surface.emission = crystal + em * _EmissionBoost * _Glow + _RimColor.rgb * (rim * _RimColor.a) + HitLight(_HitFlash) * (0.05 + 0.75 * rim);

                half4 color = UniversalFragmentPBR(inputData, surface);

                // ---- skin scatter, cloth sheen and hair highlight for the main light (as NeonCharacter.shader's lighting model)
                half row = floor(input.uv.y * 16.0);
                half isSkin = row < 0.5 ? 1.0 : 0.0;
                half isCloth = (row > 0.5 && row < 1.5) ? 1.0 : ((row > 2.5 && row < 3.5) ? 0.5 : 0.0);
                half isHair = (row > 1.5 && row < 2.5) ? 1.0 : 0.0;
                if (kind > 0.5) { isSkin = kind > 5.5 && kind < 6.5 ? 0.6 : 0.0; isCloth = kind > 1.5 && kind < 2.5 ? 1.0 : 0.0; isHair = 0.0; }
                Light mainLight = GetMainLight(inputData.shadowCoord, inputData.positionWS, inputData.shadowMask);
                half3 light = mainLight.color * (mainLight.distanceAttenuation * mainLight.shadowAttenuation);
                half3 L = mainLight.direction;
                half3 N = inputData.normalWS;
                half ndl = dot(N, L);
                half ndv = saturate(dot(N, viewDirWS));
                half scatter = isSkin * _SkinScatter.a;
                half3 scatterTint = lerp(_SkinScatter.rgb, c.rgb * _SkinScatter.rgb * 2.0, 0.5);
                half wrap = 0.5 * scatter;
                half wrapped = saturate((ndl + wrap) / ((1.0 + wrap) * (1.0 + wrap)));
                half band = max(0.0, wrapped - saturate(ndl));
                half3 skin = scatterTint * surface.albedo * light * band * 1.6;
                half3 hs = normalize(L + N * 0.3);
                half through = pow(saturate(dot(viewDirWS, -hs)), 4.0) * pow(1.0 - ndv, 2.0);
                skin += scatterTint * light * through * scatter * 0.6;
                half sheen = pow(1.0 - ndv, 4.0) * saturate(ndl + 0.3) * isCloth * _ClothSheen.a;
                half3 strand = normalize(bitangent);
                half3 hv = normalize(L + viewDirWS);
                half tdh = dot(strand, hv);
                half sinTH = sqrt(max(0.0, 1.0 - tdh * tdh));
                half aniso = pow(sinTH, 64.0) * saturate(ndl + 0.2) * isHair * _HairAniso.a;
                color.rgb += skin + light * (sheen * _ClothSheen.rgb + aniso * _HairAniso.rgb);

                // Light through a wing.
                if (kind > 6.5 && kind < 7.5) color.rgb += surface.albedo * float3(1.25, 0.85, 0.65) * light * saturate(-ndl) * 0.85;

                color.rgb = MixFog(color.rgb, inputData.fogCoord);
                // A sun glint on a wet eye stays inside what the picture format holds (see LookLight).
                color.rgb = min(max(color.rgb, 0.0), 60.0);
                color.a = 1.0;
                return color;
            }
            ENDHLSL
        }

        // ------------------------------------------------------------------ shadows (URP's own shadow caster)
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_instancing
            // Directional and punctual light shadows apply the normal bias differently.
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }

        // ------------------------------------------------------------------ depth prepass and depth texture
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthOnlyVertex
            #pragma fragment LookDepthOnly
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            half LookDepthOnly(Varyings input) : SV_Target { LookNear(input.positionCS); return DepthOnlyFragment(input); }
            ENDHLSL
        }

        // ------------------------------------------------------------------ depth and normals (SSAO): vertex normals,
        // so the fabric detail does not speckle the ambient occlusion
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormalsOnly" }

            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthNormalsVertex
            #pragma fragment LookDepthNormals
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthNormalsPass.hlsl"
            void LookDepthNormals(Varyings input, out half4 outNormalWS : SV_Target0) { LookNear(input.positionCS); DepthNormalsFragment(input, outNormalWS); }
            ENDHLSL
        }

        // ------------------------------------------------------------------ per-object motion vectors (TAA, motion
        // blur in Camera and Objects mode); skinned bodies supply their previous positions (skinnedMotionVectors)
        Pass
        {
            Name "MotionVectors"
            Tags { "LightMode" = "MotionVectors" }
            ColorMask RG

            HLSLPROGRAM
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ObjectMotionVectors.hlsl"
            ENDHLSL
        }
    }

    // Without the URP package the SubShader above is skipped; this placeholder keeps the shader valid. The game never
    // uses this shader on the Built-in pipeline (it uses NeonCharacter.shader there).
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                return tex2D(_MainTex, i.uv);
            }
            ENDCG
        }
    }
    FallBack Off
}
