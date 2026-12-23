// Look Revamp clothes: one mesh and one draw for everything a person wears. The slot number in the vertex colour picks the
// dye and the kind of cloth (scanned leather, denim, linen or metal, hair or crystal). The scans are laid on the rest pose
// (TEXCOORD1 and 2), so nothing swims when the body moves, and the detail turns with the skinned normal and tangent.
Shader "NeonSyndicate/Look Cloth"
{
    Properties
    {
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        _EmissionColor("Emission", Color) = (0,0,0,1)
        _Cloth("Cloth colours", 2DArray) = "" {}
        _ClothN("Cloth normals", 2DArray) = "" {}
        _ClothM("Cloth masks", 2DArray) = "" {}
        _Skull("Middle of the skull (w 1 = the mesh stands along z)", Vector) = (0,1.6,0,0)
        _Bump("Bump", Float) = 1
        _Dye0("Dye 0 (w layer)", Vector) = (0.5,0.5,0.5,0)
        _Dye1("Dye 1", Vector) = (0.5,0.5,0.5,0)
        _Dye2("Dye 2", Vector) = (0.5,0.5,0.5,0)
        _Dye3("Dye 3", Vector) = (0.5,0.5,0.5,0)
        _Dye4("Dye 4", Vector) = (0.5,0.5,0.5,0)
        _Dye5("Dye 5", Vector) = (0.5,0.5,0.5,0)
        _Dye6("Dye 6", Vector) = (0.5,0.5,0.5,0)
        _Dye7("Dye 7", Vector) = (0.5,0.5,0.5,0)
        _Dye8("Dye 8", Vector) = (0.5,0.5,0.5,0)
        _Dye9("Dye 9", Vector) = (0.5,0.5,0.5,0)
        _Set0("Set 0 (tile, smoothness, metal, kind)", Vector) = (0.3,0.3,0,0)
        _Set1("Set 1", Vector) = (0.3,0.3,0,0)
        _Set2("Set 2", Vector) = (0.3,0.3,0,0)
        _Set3("Set 3", Vector) = (0.3,0.3,0,0)
        _Set4("Set 4", Vector) = (0.3,0.3,0,0)
        _Set5("Set 5", Vector) = (0.3,0.3,0,0)
        _Set6("Set 6", Vector) = (0.3,0.3,0,0)
        _Set7("Set 7", Vector) = (0.3,0.3,0,0)
        _Set8("Set 8", Vector) = (0.3,0.3,0,0)
        _Set9("Set 9", Vector) = (0.3,0.3,0,0)
    }
    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    CBUFFER_START(UnityPerMaterial)
    float4 _BaseColor, _EmissionColor, _Skull;
    float4 _Dye0, _Dye1, _Dye2, _Dye3, _Dye4, _Dye5, _Dye6, _Dye7, _Dye8, _Dye9;
    float4 _Set0, _Set1, _Set2, _Set3, _Set4, _Set5, _Set6, _Set7, _Set8, _Set9;
    float _Bump;
    CBUFFER_END
    ENDHLSL
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #include "LookCommon.hlsl"
            TEXTURE2D_ARRAY(_Cloth); SAMPLER(sampler_Cloth);
            TEXTURE2D_ARRAY(_ClothN);
            TEXTURE2D_ARRAY(_ClothM);
            struct A { float4 p:POSITION; float3 n:NORMAL; float4 t:TANGENT; float4 c:COLOR; float3 p0:TEXCOORD1; float3 n0:TEXCOORD2; };
            struct V { float4 pos:SV_POSITION; float3 ws:TEXCOORD0; float3 nw:TEXCOORD1; float3 tw:TEXCOORD2; float3 p0:TEXCOORD3; float3 n0:TEXCOORD4; float3 t0:TEXCOORD5; float4 c:COLOR; nointerpolation float slot:TEXCOORD6; float fog:TEXCOORD7; };
            // The same rule LookWardrobe.Side uses for the mesh tangents.
            float3 Side(float3 n) { return normalize(cross(n, abs(n.y) < 0.9 ? float3(0, 1, 0) : float3(1, 0, 0))); }
            V Vert(A i)
            {
                V o;
                o.ws = TransformObjectToWorld(i.p.xyz);
                o.pos = TransformWorldToHClip(o.ws);
                o.nw = TransformObjectToWorldNormal(i.n);
                o.tw = TransformObjectToWorldDir(i.t.xyz);
                o.p0 = i.p0;
                o.n0 = i.n0;
                o.t0 = Side(normalize(i.n0));
                o.c = i.c;
                o.slot = i.c.b * 255.0;
                o.fog = ComputeFogFactor(o.pos.z);
                return o;
            }
            void Pick(int k, out float4 dye, out float4 set)
            {
                float4 d[10] = { _Dye0, _Dye1, _Dye2, _Dye3, _Dye4, _Dye5, _Dye6, _Dye7, _Dye8, _Dye9 };
                float4 s[10] = { _Set0, _Set1, _Set2, _Set3, _Set4, _Set5, _Set6, _Set7, _Set8, _Set9 };
                dye = d[k]; set = s[k];
            }
            float Crease(float3 p) { float c = 1.0 - abs(LookN(p).r); return c * c; }
            float Strand(float turn, float high) { return LookNLod(float3(turn * 3.0, high * 0.45, 0.31)).r * 0.62 + LookNLod(float3(turn * 8.0, high * 0.7, 0.73)).g * 0.5; }
            half4 Frag(V i, bool front:SV_IsFrontFace):SV_Target
            {
                int k = clamp((int)floor((i.slot + 0.5) / 25.0), 0, 9);
                float own = saturate((i.slot - k * 25.0) / 24.0);
                float4 dye, set; Pick(k, dye, set);
                int kind = (int)(set.w + 0.5);
                bool tall = _Skull.w > 0.5;
                float side = front ? 1.0 : -1.0;
                float3 n0 = normalize(i.n0), t0 = normalize(i.t0), b0 = cross(n0, t0);
                float up = tall ? i.p0.z : i.p0.y;
                float3 v = GetWorldSpaceNormalizeViewDir(i.ws);
                float4 big = LookN(i.p0 * 1.7 + own * 3.1), fine = LookN(i.p0 * 9.0 + own);
                float edge = saturate((i.c.g - 0.5) * 2.2), dent = saturate((0.5 - i.c.g) * 2.2), ao = i.c.r;
                float wet = _LookWeather.x * (1.0 - _LookInside);
                float3 col = dye.rgb, r0 = n0, extra = 0;
                float smooth = set.y, metal = set.z;
                float3 strandDir = 0;
                [branch] if (kind == 3)
                {
                    // Hair: strands run from the crown down; the tips are lighter than the roots.
                    float3 q = i.p0 - _Skull.xyz; q = tall ? q.xzy : q;
                    float turn = atan2(q.x, q.z) / 6.2831853, s = Strand(turn, q.y), s2 = Strand(turn + 0.004, q.y);
                    col *= (0.66 + 0.55 * s) * (0.85 + 0.3 * edge) * (1.0 + 0.25 * big.g);
                    float3 axis = tall ? float3(0, 0, 1) : float3(0, 1, 0), around = normalize(cross(axis, n0) + 1e-4);
                    r0 = normalize(n0 + around * clamp((s2 - s) * 1.6, -0.55, 0.55));
                    strandDir = normalize(-axis - n0 * dot(-axis, n0) + 1e-4);
                    smooth += 0.08 * s;
                }
                else if (kind == 4)
                {
                    extra = dye.rgb * (0.22 + 0.9 * pow(1.0 - saturate(abs(dot(normalize(i.nw), v))), 2.0));
                }
                else
                {
                    float3 p = i.p0 / set.x + own * 7.3, w = pow(abs(n0), 5.0); w /= w.x + w.y + w.z;
                    float2 ux = p.zy, uy = p.xz, uz = p.xy;
                    float3 c = SAMPLE_TEXTURE2D_ARRAY(_Cloth, sampler_Cloth, ux, dye.w).rgb * w.x + SAMPLE_TEXTURE2D_ARRAY(_Cloth, sampler_Cloth, uy, dye.w).rgb * w.y + SAMPLE_TEXTURE2D_ARRAY(_Cloth, sampler_Cloth, uz, dye.w).rgb * w.z;
                    float3 m = SAMPLE_TEXTURE2D_ARRAY(_ClothM, sampler_Cloth, ux, dye.w).rgb * w.x + SAMPLE_TEXTURE2D_ARRAY(_ClothM, sampler_Cloth, uy, dye.w).rgb * w.y + SAMPLE_TEXTURE2D_ARRAY(_ClothM, sampler_Cloth, uz, dye.w).rgb * w.z;
                    float3 mean = SAMPLE_TEXTURE2D_ARRAY_LOD(_Cloth, sampler_Cloth, float2(0.5, 0.5), dye.w, 12).rgb;
                    float3 nx = UnpackNormalScale(SAMPLE_TEXTURE2D_ARRAY(_ClothN, sampler_Cloth, ux, dye.w), _Bump), ny = UnpackNormalScale(SAMPLE_TEXTURE2D_ARRAY(_ClothN, sampler_Cloth, uy, dye.w), _Bump), nz = UnpackNormalScale(SAMPLE_TEXTURE2D_ARRAY(_ClothN, sampler_Cloth, uz, dye.w), _Bump);
                    r0 = normalize(n0 + float3(0, nx.y, nx.x) * w.x + float3(ny.x, 0, ny.y) * w.y + float3(nz.x, nz.y, 0) * w.z);
                    float weave = dot(c, float3(0.3, 0.5, 0.2)) / max(dot(mean, float3(0.3, 0.5, 0.2)), 0.02);
                    col *= clamp(weave, 0.25, 2.2) * (1.0 + 0.17 * big.r + 0.08 * fine.g) * (0.90 + 0.20 * own);
                    ao *= lerp(1.0, m.r, 0.6);
                    smooth *= 1.35 - 0.7 * m.g;
                    // Edges rub pale, folds keep the dirt, and a stitched seam follows every hem.
                    if (kind == 1) { col = lerp(col, col * 1.7 + 0.035, edge * 0.6 * (0.6 + 0.5 * fine.r)); smooth += edge * 0.10; }
                    else if (kind == 2) { col = lerp(col, col * 1.3 + 0.05, edge * 0.7); smooth += edge * 0.12 - dent * 0.2; metal *= 1.0 - dent * 0.35; }
                    else col *= 1.0 + edge * 0.22;
                    if (kind < 2)
                    {
                        // Worn cloth up close: creases that catch the light, threads thick enough to see, rubbed high spots,
                        // grime at the hems and a line of stitches.
                        float px = max(length(ddx(i.p0)), length(ddy(i.p0)));
                        float3 cp = i.p0 * (kind == 1 ? 3.1 : 2.2) + big.gbr * 0.045 + own * 5.3;
                        const float d = 0.020;
                        float h0 = Crease(cp);
                        float3 g = float3(Crease(cp + float3(d, 0, 0)), Crease(cp + float3(0, d, 0)), Crease(cp + float3(0, 0, d))) - h0;
                        r0 = normalize(r0 - (g - n0 * dot(g, n0)) * (kind == 1 ? 0.55 : 1.0));
                        col *= lerp(1.03, 0.80, h0 * h0);
                        float2 u = (w.x > 0.5 ? i.p0.zy : w.y > 0.5 ? i.p0.xz : i.p0.xy);
                        if (kind == 0)
                        {
                            float pitch = 0.0013 + set.x * 0.0018, seen = saturate(pitch / (px * 4.0) - 0.9);
                            float2 q = u * 6.2831853 / pitch, o = sin(q);
                            float over = step(0.0, sin(q.x * 0.5) * sin(q.y * 0.5)), thread = lerp(o.x, o.y, over) * 0.5 + 0.5;
                            float slub = (LookN(float3(u.x * 5.0, u.y * 95.0, 0.37 + own)).r + LookN(float3(u.x * 95.0, u.y * 5.0, 0.71 + own)).g) * saturate(1.4 - px / 0.0012);
                            col *= lerp(1.0, 0.66 + 0.56 * thread, seen) * (1.0 + 0.07 * slub);
                            float2 tilt = float2(cos(q.x) * (1.0 - over), cos(q.y) * over) * 0.34 * seen;
                            r0 = normalize(r0 + (w.x > 0.5 ? float3(0, tilt.y, tilt.x) : w.y > 0.5 ? float3(tilt.x, 0, tilt.y) : float3(tilt.x, tilt.y, 0)));
                            smooth *= 0.85;
                        }
                        float rub = saturate(edge * 1.5) * saturate(0.45 + 0.7 * fine.b);
                        col = lerp(col, dot(col, float3(0.3, 0.59, 0.11)) * float3(1.55, 1.48, 1.38) + 0.012, rub * (kind == 1 ? 0.42 : 0.30));
                        float grime = saturate(1.05 - i.c.a * 1.25) * saturate(0.62 + 0.55 * big.g + 0.3 * fine.r) + saturate(big.b * 1.5 - 0.62) * 0.6;
                        col = lerp(col, col * float3(0.56, 0.47, 0.38), saturate(grime) * 0.62);
                        float seam = abs(i.c.a * 0.05 - 0.0115), line0 = 1.0 - smoothstep(0.0012, 0.0036, seam);
                        col *= 1.0 - 0.42 * line0;
                        float dash = step(0.42, frac(dot(i.p0, float3(1.0, 1.27, 0.83)) * 165.0));
                        col = lerp(col, col * 2.1 + 0.02, dash * (1.0 - smoothstep(0.0006, 0.0014, seam)) * saturate(1.6 - px / 0.0010));
                    }
                }
                col *= (1.0 - 0.32 * dent) * lerp(0.5, 1.0, ao);
                if (!front) col *= 0.55;
                // Road dust on everything near the ground.
                float dust = saturate(1.0 - up / 0.52) * saturate(0.42 + 0.55 * big.b + 0.25 * fine.b) * (kind == 3 || kind == 4 ? 0.0 : 1.0);
                col = lerp(col, float3(0.150, 0.115, 0.080), dust * 0.5);
                smooth = lerp(smooth, smooth * 0.55, dust);
                if (kind != 4) { col *= lerp(1.0, kind == 2 ? 0.9 : 0.58, wet); smooth = lerp(smooth, 0.66, wet * 0.65); }
                // From the rest pose to the moving body.
                float3 n = normalize(i.nw) * side, t = normalize(i.tw - n * dot(n, i.tw)), b = cross(n, t) * side;
                float3 nn = normalize(t * dot(r0, t0) + b * dot(r0, b0) + n * dot(r0, n0));
                LookSurfaceData s = (LookSurfaceData)0;
                s.col = saturate(col * _BaseColor.rgb);
                s.n = nn;
                s.smooth = saturate(smooth);
                s.metal = saturate(metal);
                s.ao = saturate(ao);
                s.height = 0.5;
                float ndv = saturate(dot(nn, v));
                [branch] if (kind == 3)
                {
                    float3 dir = normalize(t * dot(strandDir, t0) + b * dot(strandDir, b0) + n * dot(strandDir, n0));
                    Light sun = GetMainLight(TransformWorldToShadowCoord(i.ws));
                    float th = dot(dir, normalize(sun.direction + v)), shine = pow(sqrt(saturate(1.0 - th * th)), 70.0);
                    extra += (s.col * 1.6 + 0.02) * shine * sun.color * sun.shadowAttenuation * saturate(dot(n, sun.direction) + 0.3) * 0.55 * ao;
                    extra += s.col * SampleSH(nn) * pow(1.0 - ndv, 3.0) * 0.5 * ao;
                }
                else if (kind == 0) extra += (s.col + 0.03) * SampleSH(nn) * pow(1.0 - ndv, 3.0) * 1.1 * ao;
                s.emission = extra + _EmissionColor.rgb;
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
            #include "LookPasses.hlsl"
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
