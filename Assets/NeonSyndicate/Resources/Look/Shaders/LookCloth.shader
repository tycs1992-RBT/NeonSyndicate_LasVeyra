// Look Revamp clothes: one mesh and one draw for everything a person wears. The slot number in the vertex colour picks the
// dye and the kind of cloth: 0 woven, 1 leather, 2 metal, 3 hair, 4 small crystal, and for gear 5 a lit crack, 6 fur, 7 stone,
// 8 chain mail, 9 a grown crystal, 10 a crystal that floats beside him, 11 steel under frost. The scans are laid on the rest
// pose (TEXCOORD1 and 2), so nothing swims when the body moves, and the detail turns with the skinned normal and tangent.
// Woven cloth also says what it is (_Weave x): 1 linen, 2 wool twill, 3 waxed canvas, 4 felt, 5 silk, 6 plaited straw; 0 is the
// plain cloth of before, which the player's gear keeps. Threads, stitches and patches fade out before they are smaller than
// two pixels, so nothing shimmers far away. Folds gather at knee, elbow and waist (_Joints, _Elbow, _ArmAxis).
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
        _Dust("Road dust near the ground", Float) = 1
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
        _Weave0("Weave 0 (weave, worn, patches, folds: 1 legs, 2 top, 3 both)", Vector) = (0,0,0,0)
        _Weave1("Weave 1", Vector) = (0,0,0,0)
        _Weave2("Weave 2", Vector) = (0,0,0,0)
        _Weave3("Weave 3", Vector) = (0,0,0,0)
        _Weave4("Weave 4", Vector) = (0,0,0,0)
        _Weave5("Weave 5", Vector) = (0,0,0,0)
        _Weave6("Weave 6", Vector) = (0,0,0,0)
        _Weave7("Weave 7", Vector) = (0,0,0,0)
        _Weave8("Weave 8", Vector) = (0,0,0,0)
        _Weave9("Weave 9", Vector) = (0,0,0,0)
        _Joints("Knee height, waist height, unused, 1 = known", Vector) = (0.5,1,0,0)
        _Elbow("Elbow on the +x side (w 1 = known)", Vector) = (0.4,1.3,0,0)
        _ArmAxis("From shoulder to elbow on the +x side", Vector) = (1,0,0,0)
    }
    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    CBUFFER_START(UnityPerMaterial)
    float4 _BaseColor, _EmissionColor, _Skull;
    float4 _Dye0, _Dye1, _Dye2, _Dye3, _Dye4, _Dye5, _Dye6, _Dye7, _Dye8, _Dye9;
    float4 _Set0, _Set1, _Set2, _Set3, _Set4, _Set5, _Set6, _Set7, _Set8, _Set9;
    float4 _Weave0, _Weave1, _Weave2, _Weave3, _Weave4, _Weave5, _Weave6, _Weave7, _Weave8, _Weave9;
    float4 _Joints, _Elbow, _ArmAxis;
    float _Bump, _Dust;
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
            void Pick(int k, out float4 dye, out float4 set)
            {
                float4 d[10] = { _Dye0, _Dye1, _Dye2, _Dye3, _Dye4, _Dye5, _Dye6, _Dye7, _Dye8, _Dye9 };
                float4 s[10] = { _Set0, _Set1, _Set2, _Set3, _Set4, _Set5, _Set6, _Set7, _Set8, _Set9 };
                dye = d[k]; set = s[k];
            }
            float4 Wove(int k)
            {
                float4 w[10] = { _Weave0, _Weave1, _Weave2, _Weave3, _Weave4, _Weave5, _Weave6, _Weave7, _Weave8, _Weave9 };
                return w[k];
            }
            // The height of one fold line (0 in the sharp valley, 1 on the round back) and its slope along the way.
            float2 Gather(float a) { float s = sin(a); return float2(abs(s), cos(a) * (s < 0.0 ? -1.0 : 1.0)); }
            V Vert(A i)
            {
                V o;
                o.ws = TransformObjectToWorld(i.p.xyz);
                // Loose crystals hang in the air and bob, each in its own time.
                float at = i.c.b * 255.0 + 0.5;
                int k = clamp((int)floor(at / 25.0), 0, 9);
                float4 dye, set; Pick(k, dye, set);
                if (set.w > 9.5 && set.w < 10.5) o.ws.y += sin(_Time.y * 1.5 + (at - k * 25.0) * 1.7) * 0.011;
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
                float fuzz = kind == 6 ? 1.1 : 0.0, sheen = 0.0;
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
                    // A townsperson's pin is a stone and not a lamp: _Weave y takes most of its own light away.
                    extra = dye.rgb * (0.22 + 0.9 * pow(1.0 - saturate(abs(dot(normalize(i.nw), v))), 2.0)) * (1.0 - Wove(k).y);
                }
                else if (kind == 5)
                {
                    // Light deep in a crack or a seam: a hot thread in the middle, its own colour beside it, dim at the lips. It breathes
                    // slowly and is never the same strength along the way. The alpha of a seam runs from 0 at its lips to 1 in the middle.
                    float hum = 0.88 + 0.12 * sin(_Time.y * 1.6 + own * 6.3 + up * 4.0), mid = smoothstep(0.08, 0.92, i.c.a);
                    float vary = 0.80 + 0.50 * saturate(0.5 + LookN(i.p0 * 6.0 + own).r);
                    extra = dye.rgb * lerp(0.30, set.x * vary, mid * mid) + dot(dye.rgb, float3(0.3, 0.59, 0.11)) * 0.16 * set.x * pow(mid, 6.0);
                    extra *= hum * lerp(1.0, 0.62, _LookWeather.y);
                    col = dye.rgb * 0.18;
                    ao = 1.0; edge = 0.0; dent = 0.0;
                }
                else if (kind == 6)
                {
                    // Fur: every lock dark at the root and pale at the tip, never lit from behind, with fine hairs along it.
                    float hairs = LookN(float3(i.p0.x * 41.0 + i.p0.z * 9.0, i.p0.y * 41.0, own * 3.0)).r;
                    col *= lerp(0.50, 1.08, smoothstep(0.0, 0.75, i.c.a)) * (1.0 + 0.16 * hairs + 0.10 * big.g);
                    side = 1.0; edge = 0.0; dent = 0.0;
                }
                else if (kind == 9 || kind == 10)
                {
                    // Grown crystal: every cut face takes the light in its own strength, from deep colour to nearly white. The room shows
                    // through it bent and stained, light sits at the root and in a few veins, a thin bright line runs along every edge.
                    float3 nf = normalize(i.nw) * side;
                    float nv = saturate(dot(nf, v)), rim = pow(1.0 - nv, 3.0), root = 1.0 - i.c.a, night = lerp(1.0, 0.70, _LookWeather.y);
                    float chance = 0.5 + 0.5 * sin(dot(n0, float3(23.1, 37.7, 29.3)) + own * 9.0), glass = smoothstep(0.70, 0.97, chance);
                    float4 q = LookN(i.p0 * 10.0 + own * 5.0 - v * 0.05);
                    float vein = pow(saturate(1.0 - abs(q.r + q.b * 0.4) * 5.0), 3.0);
                    float3 behind = GlossyEnvironmentReflection(half3(normalize(refract(-v, nf, 0.66) + q.gba * 0.10 + 1e-4)), half(0.22), half(1));
                    float3 mirror = GlossyEnvironmentReflection(half3(reflect(-v, nf)), half(0.12), half(1));
                    float face = lerp(0.16, 1.25, chance * chance);
                    extra = behind * saturate(dye.rgb * 1.2 + 0.04) * 0.55 * face * lerp(0.6, 1.0, ao)
                        + mirror * lerp(dye.rgb, 1.0, 0.55) * (0.04 + 0.42 * glass + 0.40 * rim)
                        + dye.rgb * set.x * (0.10 + 0.62 * root * root + 0.45 * vein * (0.25 + root)) * lerp(face, 1.0, root * 0.4) * night
                        + (dye.rgb * 0.70 + 0.22) * set.x * edge * edge * 0.75 * night;
                    col = dye.rgb * lerp(0.10, 0.45, chance);
                    edge = 0.0; dent = 0.0;
                }
                else if (kind == 8)
                {
                    // Chain mail: rows of rings, every second row pushed over by half a ring; far away only a dull weave stays.
                    float3 q = abs(n0);
                    float2 u = (q.x > q.y && q.x > q.z ? i.p0.zy : q.y > q.z ? i.p0.xz : i.p0.xy) / 0.0092;
                    float seen = saturate(0.0092 / (max(length(ddx(i.p0)), length(ddy(i.p0))) * 3.2) - 0.55);
                    float2 r1 = frac(u) - 0.5, r2 = frac(u + 0.5) - 0.5;
                    float l1 = length(r1) - 0.39, l2 = length(r2) - 0.39, first = step(abs(l1), abs(l2)), ring = 1.0 - smoothstep(0.05, 0.14, min(abs(l1), abs(l2)));
                    float2 tilt = lerp(normalize(r2 + 1e-4) * l2, normalize(r1 + 1e-4) * l1, first) * 6.0 * ring * seen;
                    r0 = normalize(n0 + (q.x > q.y && q.x > q.z ? float3(0, tilt.y, tilt.x) : q.y > q.z ? float3(tilt.x, 0, tilt.y) : float3(tilt.x, tilt.y, 0)));
                    col *= lerp(0.55, lerp(0.10, 1.30, ring), seen) * (1.0 + 0.2 * big.r);
                    metal *= lerp(0.8, ring, seen);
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
                    float4 wv = kind < 2 ? Wove(k) : 0.0;
                    int cloth = kind == 0 ? (int)(wv.x + 0.5) : 0;
                    // Felt and silk have no thread one could see: the scanned weave only whispers there.
                    float scan = cloth == 4 ? 0.30 : cloth == 5 ? 0.35 : cloth == 6 ? 0.5 : 1.0;
                    r0 = normalize(lerp(n0, r0, scan));
                    float weave = dot(c, float3(0.3, 0.5, 0.2)) / max(dot(mean, float3(0.3, 0.5, 0.2)), 0.02);
                    col *= lerp(1.0, clamp(weave, 0.25, 2.2), scan) * (1.0 + 0.17 * big.r + 0.08 * fine.g) * (0.90 + 0.20 * own);
                    ao *= lerp(1.0, m.r, 0.6);
                    smooth *= 1.35 - 0.7 * m.g;
                    // Edges rub pale, folds keep the dirt, and a stitched seam follows every hem.
                    if (kind == 1) { col = lerp(col, col * 1.7 + 0.035, edge * 0.6 * (0.6 + 0.5 * fine.r)); smooth += edge * 0.10; }
                    else if (kind == 2 || kind == 11)
                    {
                        // Forged steel that has seen fights: hammer marks, fine scratches both ways, soot in the corners, rims rubbed bright.
                        float2 u = (w.x > 0.5 ? i.p0.zy : w.y > 0.5 ? i.p0.xz : i.p0.xy);
                        float near = saturate(1.6 - max(length(ddx(i.p0)), length(ddy(i.p0))) / 0.0016);
                        float3 ham = LookN(i.p0 * 5.5 + own * 2.3).gbr;
                        r0 = normalize(r0 + (ham - n0 * dot(ham, n0)) * 0.10);
                        float c0 = LookN(float3(u.x * 1.6 + u.y * 0.9, u.y * 17.0 - u.x * 6.0, own * 3.0)).r, c1 = LookN(float3(u.x * 15.0 + u.y * 8.0, u.y * 1.4, 0.5 + own * 3.0)).g;
                        float cut = (pow(saturate(1.0 - abs(c0) * 3.0), 14.0) + pow(saturate(1.0 - abs(c1) * 3.0), 14.0)) * saturate(0.35 + big.r + 0.6 * fine.b) * near;
                        float rub = saturate(edge * (0.75 + 0.5 * fine.r) + cut * 0.55);
                        float soot = saturate(0.55 * dent + saturate(big.b * 1.3 - 0.35) * 0.55 + (1.0 - ao) * 0.35);
                        col = lerp(col, col * 1.75 + 0.085, rub);
                        col *= 1.0 - 0.42 * soot;
                        smooth += rub * 0.10 - soot * 0.24;
                        metal *= 1.0 - soot * 0.40;
                        if (kind == 11)
                        {
                            // Frost: white and rough on the rims and wherever snow would stay, clear steel between.
                            float ice = saturate(edge * 0.9 + saturate(fine.r * 0.9 + big.g * 0.8 - 0.05) * (0.45 + 0.55 * saturate((tall ? n0.z : n0.y) + 0.35)) - dent * 0.6);
                            col = lerp(col, float3(0.66, 0.76, 0.83) * (0.86 + 0.24 * fine.b), ice * 0.72);
                            metal *= 1.0 - ice * 0.80;
                            smooth = lerp(smooth, 0.30, ice * 0.85);
                        }
                    }
                    else if (kind == 7) { col = lerp(col, col * 1.45 + 0.035, edge * (0.55 + 0.45 * fine.b)); col *= 1.0 - 0.30 * dent - 0.16 * saturate(big.b * 2.0 - 0.2); }
                    else col *= 1.0 + edge * 0.22;
                    if (kind < 2)
                    {
                        // Worn cloth up close: creases that catch the light, threads thick enough to see, rubbed high spots,
                        // grime at the hems and a line of stitches.
                        float px = max(length(ddx(i.p0)), length(ddy(i.p0)));
                        float old = step(wv.x + wv.y + wv.z + wv.w, 0.001), worn = lerp(wv.y, 0.6, old), lum0 = dot(col, float3(0.3, 0.59, 0.11));
                        float3 cp = i.p0 * (kind == 1 ? 3.1 : cloth == 5 ? 1.5 : cloth == 1 ? 2.9 : 2.2) + big.gbr * 0.045 + own * 5.3;
                        const float d = 0.020;
                        float h0 = Crease(cp);
                        float3 g = float3(Crease(cp + float3(d, 0, 0)), Crease(cp + float3(0, d, 0)), Crease(cp + float3(0, 0, d))) - h0;
                        float deep = kind == 1 ? lerp(0.85, 0.55, old) : cloth == 1 ? 1.35 : cloth == 3 ? 1.25 : cloth == 4 ? 0.45 : cloth == 5 ? 0.8 : cloth == 6 ? 0.15 : 1.0;
                        r0 = normalize(r0 - (g - n0 * dot(g, n0)) * deep);
                        col *= lerp(1.03, 0.80, h0 * h0);
                        float2 u = (w.x > 0.5 ? i.p0.zy : w.y > 0.5 ? i.p0.xz : i.p0.xy);
                        // Folds where a limb bends and where the belt gathers the cloth; the same places rub thin.
                        float rubbed = 0.0;
                        [branch] if (_Joints.w > 0.5 && wv.w > 0.5)
                        {
                            float legs = wv.w < 1.5 || wv.w > 2.5 ? 1.0 : 0.0, body = wv.w > 1.5 ? 1.0 : 0.0, turn = big.r * 3.0 + own * 4.0;
                            float sk = up - _Joints.x, gk = exp(-sk * sk / 0.0121) * legs * saturate((_Joints.y - 0.10 - up) / 0.06);
                            float sw = up - _Joints.y - 0.04, gw = exp(-sw * sw / 0.0036) * body * step(abs(i.p0.x), 0.26);
                            float3 q = float3(abs(i.p0.x), i.p0.y, i.p0.z) - _Elbow.xyz, arm = _ArmAxis.xyz;
                            float se = dot(q, arm), ge = exp(-se * se / 0.0081) * saturate((0.105 - length(q - arm * se)) / 0.03) * body * _Elbow.w;
                            float2 fk = Gather(sk * 88.0 + turn), fw = Gather(sw * 105.0 + turn * 1.3), fe = Gather(se * 92.0 + turn);
                            float3 lean = (tall ? float3(0, 0, 1) : float3(0, 1, 0)) * (gk * fk.y + gw * fw.y * 0.8) + float3(i.p0.x < 0.0 ? -arm.x : arm.x, arm.y, arm.z) * (ge * fe.y);
                            float soft = kind == 1 ? 0.30 : cloth == 4 ? 0.35 : 0.55;
                            r0 = normalize(r0 - (lean - n0 * dot(lean, n0)) * soft);
                            col *= 1.0 - 0.24 * (gk * (1.0 - fk.x) + gw * 0.8 * (1.0 - fw.x) + ge * (1.0 - fe.x));
                            rubbed = saturate(gk * 1.15 + exp(-dot(q, q) / 0.0049) * body * _Elbow.w) * saturate(0.35 + 0.9 * fine.b + 0.5 * big.g);
                        }
                        float near = saturate((0.006 / px - 2.2) / 1.6);
                        if (kind == 0 && old > 0.5)
                        {
                            float pitch = 0.0013 + set.x * 0.0018, seen = saturate(pitch / (px * 4.0) - 0.9);
                            float2 q = u * 6.2831853 / pitch, o = sin(q);
                            float over = step(0.0, sin(q.x * 0.5) * sin(q.y * 0.5)), thread = lerp(o.x, o.y, over) * 0.5 + 0.5;
                            float slub = (LookN(float3(u.x * 5.0, u.y * 95.0, 0.37 + own)).r + LookN(float3(u.x * 95.0, u.y * 5.0, 0.71 + own)).g) * saturate(1.4 - px / 0.0012);
                            col *= lerp(1.0, 0.66 + 0.56 * thread, seen) * (1.0 + 0.07 * slub);
                            float2 tilt = float2(cos(q.x) * (1.0 - over), cos(q.y) * over) * 0.34 * seen;
                            r0 = normalize(r0 + (w.x > 0.5 ? float3(0, tilt.y, tilt.x) : w.y > 0.5 ? float3(tilt.x, 0, tilt.y) : float3(tilt.x, tilt.y, 0)));
                            smooth *= 0.85;
                            fuzz = 1.1;
                        }
                        else if (kind == 0)
                        {
                            // A patch sewn on with big stitches, and now and then a tear that was mended.
                            float2 uu = u;
                            float patched = 0.0, thr = 0.0;
                            [branch] if (wv.z > 0.01 && near > 0.0)
                            {
                                float2 cell = floor(u / 0.17), f = u / 0.17 - cell;
                                float4 rnd = LookNLod(float3(cell * 0.137 + own * 0.61, 0.31 + own));
                                float2 half2 = float2(0.20 + rnd.a * 0.10, 0.16 + rnd.b * 0.08), e2 = abs(f - 0.5 - rnd.gb * 0.30) - half2;
                                float inside = -max(e2.x, e2.y) * 0.17, there = step(0.80 - 0.22 * wv.z, rnd.r);
                                patched = there * smoothstep(0.0, 0.0012, inside);
                                float way = (e2.x > e2.y ? f.y : f.x) * 0.17;
                                thr = there * (1.0 - smoothstep(0.0009, 0.0016, abs(inside - 0.0042))) * step(0.42, frac(way / 0.0062));
                                col *= 1.0 - 0.30 * there * (1.0 - smoothstep(0.0, 0.0022, abs(inside)));
                                float3 other = lum0 * (rnd.a > 0.0 ? float3(1.42, 1.28, 1.05) : float3(0.74, 0.62, 0.52));
                                col = lerp(col, lerp(col * (rnd.a > 0.0 ? 1.25 : 0.72), other, 0.55), patched);
                                uu = lerp(u, float2(u.x + u.y, u.x - u.y) * 0.7071, patched);
                                float2 cell2 = floor(u / 0.23 + 0.37), f2 = (u / 0.23 + 0.37 - cell2 - 0.5) * 0.23;
                                float4 rnd2 = LookNLod(float3(cell2 * 0.171 + own * 0.43, 0.77 + own));
                                float2 dir = normalize(rnd2.ba + float2(0.013, 0.007));
                                float al = dot(f2, dir), ac = dot(f2, float2(-dir.y, dir.x)), torn = step(0.82 - 0.20 * wv.z, rnd2.g) * step(abs(al), 0.034);
                                col *= 1.0 - 0.55 * torn * (1.0 - smoothstep(0.0003, 0.0011, abs(ac)));
                                thr = max(thr, torn * step(abs(ac), 0.0050) * (1.0 - smoothstep(0.0006, 0.0012, abs(frac(al / 0.0068) - 0.5) * 0.0068)));
                            }
                            float pitch = cloth == 1 ? 0.0024 : cloth == 2 ? 0.0032 : cloth == 3 ? 0.0030 : cloth == 5 ? 0.0016 : cloth == 6 ? 0.0085 : 0.0026;
                            float seen = saturate((pitch / px - 2.2) / 1.6);
                            float2 q = uu * (6.2831853 / pitch), o = sin(q), tilt = 0.0;
                            float thread = 0.5, lo = 0.66, hi = 1.22;
                            // The fine noise is read without mip levels and only close by, so each kind of cloth runs its own branch alone.
                            [branch] if (cloth == 2)
                            {
                                // Wool twill: slanting ribs, a soft yarn, flecks of other wool in it.
                                float a = q.x + q.y;
                                thread = sin(a) * 0.36 + 0.5 + 0.14 * o.x;
                                tilt = float2(0.30, 0.30) * cos(a);
                                lo = 0.72; hi = 1.20;
                                float fleck = near > 0.0 ? LookNLod(i.p0 * 37.0 + own).a : 0.0;
                                col *= (1.0 + 0.11 * fine.g) * lerp(1.0, 1.0 + 0.55 * saturate(fleck * 2.4 - 0.55), near);
                                fuzz = 1.3;
                            }
                            else if (cloth == 4)
                            {
                                // Felt: no thread at all, a matted fleece with a soft cloudy face.
                                float3 mat = near > 0.0 ? LookNLod(i.p0 * 23.0 + own * 2.0).rgb : 0.0;
                                r0 = normalize(r0 + (mat - n0 * dot(mat, n0)) * 0.16 * near);
                                col *= 1.0 + 0.13 * lerp(big.b, mat.b, near) + 0.07 * fine.r;
                                seen = 0.0;
                                fuzz = 1.5;
                            }
                            else if (cloth == 5)
                            {
                                // Silk: fine ribs across, a face that shines along the thread.
                                thread = o.y * 0.5 + 0.5;
                                tilt = float2(0.0, 0.12) * cos(q.y);
                                lo = 0.90; hi = 1.08;
                                sheen = 1.0;
                            }
                            else if (cloth == 6)
                            {
                                // Plaited straw: broad strands that turn at every row, each a little different.
                                float row = floor(uu.y / pitch), turn2 = frac(row * 0.5) < 0.25 ? 1.0 : -1.0;
                                float a = (uu.x + turn2 * uu.y) * (6.2831853 / (pitch * 0.62));
                                thread = abs(sin(a * 0.5));
                                tilt = float2(0.45, 0.0) * cos(a * 0.5) * (sin(a * 0.5) < 0.0 ? -1.0 : 1.0);
                                lo = 0.58; hi = 1.20;
                                col *= 1.0 + 0.16 * sin(row * 12.9898 + floor(a / 6.2831853) * 4.1);
                                smooth += 0.10 * thread * seen;
                            }
                            else
                            {
                                // Linen and waxed canvas: one thread over, one under. Linen has thick and thin threads, canvas is coarse.
                                float over = step(0.0, sin(q.x * 0.5) * sin(q.y * 0.5));
                                thread = lerp(o.x, o.y, over) * 0.5 + 0.5;
                                tilt = float2(cos(q.x) * (1.0 - over), cos(q.y) * over) * (cloth == 3 ? 0.50 : 0.36);
                                float slub = near > 0.0 ? (LookNLod(float3(uu.x * 5.0, uu.y * 95.0, 0.37 + own)).r + LookNLod(float3(uu.x * 95.0, uu.y * 5.0, 0.71 + own)).g) * near : 0.0;
                                col *= 1.0 + (cloth == 1 ? 0.17 : 0.06) * slub;
                                if (cloth == 3)
                                {
                                    // The wax breaks pale along every crease and stays dark and a little shiny between.
                                    float broken = h0 * h0;
                                    col = lerp(col * (0.80 + 0.10 * big.g), col * 1.5 + 0.018, broken * 0.70);
                                    smooth = lerp(smooth * 1.25, smooth * 0.5, broken);
                                    lo = 0.60; hi = 1.20;
                                }
                                else fuzz = 0.30;
                            }
                            col *= lerp(1.0, lo + (hi - lo) * thread, seen);
                            tilt *= seen;
                            r0 = normalize(r0 + (w.x > 0.5 ? float3(0, tilt.y, tilt.x) : w.y > 0.5 ? float3(tilt.x, 0, tilt.y) : float3(tilt.x, tilt.y, 0)));
                            col = lerp(col, lum0 * float3(1.75, 1.62, 1.36) + 0.03, thr * near);
                            smooth *= 0.85;
                        }
                        else if (old < 0.5)
                        {
                            // Leather: a pebbled grain, dark lines where it creased, scuffs rubbed pale, and a shine wherever a hand or a strap went.
                            float3 grain = near > 0.0 ? LookNLod(i.p0 * 61.0 + own * 3.0).rgb : 0.0;
                            r0 = normalize(r0 + (grain - n0 * dot(grain, n0)) * 0.18 * near);
                            col *= 1.0 - 0.34 * h0 * h0 * h0 * h0;
                            float scuff = saturate(big.b * 1.7 - 0.22) * worn * saturate(0.5 + fine.g);
                            col = lerp(col, lum0 * float3(1.55, 1.36, 1.12) + 0.02, scuff * 0.26);
                            smooth += saturate(edge * 1.4) * 0.20 + rubbed * 0.16 - scuff * 0.16 - h0 * h0 * 0.10;
                        }
                        float rub = saturate(edge * 1.5) * saturate(0.45 + 0.7 * fine.b);
                        col = lerp(col, dot(col, float3(0.3, 0.59, 0.11)) * float3(1.55, 1.48, 1.38) + 0.012, saturate(rub * (kind == 1 ? 0.42 : 0.30) + rubbed * worn * (kind == 1 ? 0.30 : 0.42)));
                        float care = lerp(0.50 + 0.75 * worn, 1.0, old);
                        float grime = saturate(1.05 - i.c.a * 1.25) * saturate(0.62 + 0.55 * big.g + 0.3 * fine.r) + saturate(big.b * 1.5 - 0.62) * 0.6;
                        col = lerp(col, col * float3(0.56, 0.47, 0.38), saturate(grime * care) * 0.62);
                        float seam = abs(i.c.a * 0.05 - 0.0115), line0 = 1.0 - smoothstep(0.0012, 0.0036, seam);
                        col *= 1.0 - 0.42 * line0;
                        float dash = step(0.42, frac(dot(i.p0, float3(1.0, 1.27, 0.83)) * 165.0));
                        col = lerp(col, col * 2.1 + 0.02, dash * (1.0 - smoothstep(0.0006, 0.0014, seam)) * saturate(1.6 - px / 0.0010));
                    }
                }
                col *= (1.0 - 0.32 * dent) * lerp(0.5, 1.0, ao);
                if (!front && kind != 6) col *= 0.55;
                // Road dust on everything near the ground.
                float dust = saturate(1.0 - up / 0.52) * saturate(0.42 + 0.55 * big.b + 0.25 * fine.b) * (kind == 3 || kind == 4 || kind == 5 || kind == 9 || kind == 10 ? 0.0 : _Dust);
                col = lerp(col, float3(0.150, 0.115, 0.080), dust * 0.5);
                smooth = lerp(smooth, smooth * 0.55, dust);
                if (kind != 4 && kind != 5 && kind != 9 && kind != 10) { col *= lerp(1.0, kind == 2 || kind == 8 || kind == 11 ? 0.9 : 0.58, wet); smooth = lerp(smooth, 0.66, wet * 0.65); }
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
                else if (fuzz > 0.0) extra += (s.col + 0.03) * SampleSH(nn) * pow(1.0 - ndv, 3.0) * fuzz * ao;
                // Silk lights up where one looks along it, in its own colour and never brighter than the sky lights it.
                if (sheen > 0.0) extra += s.col * SampleSH(nn) * pow(1.0 - ndv, 2.0) * 0.65 * ao;
                s.emission = extra + _EmissionColor.rgb;
                half4 lit = LookLight(s, i.ws, i.pos, i.fog);
                // Steel in full sun stays steel: the brightest light is pressed together, so a rim never turns into a white hole.
                if (kind == 2 || kind == 8 || kind == 11) { half peak = max(lit.r, max(lit.g, lit.b)); lit.rgb *= peak > 0.85h ? (0.85h + (peak - 0.85h) * 0.30h) / peak : 1.0h; }
                return lit;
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
