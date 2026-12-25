// Look Revamp: the six gun makers' own surfaces, worked out in the gun's own space so every shape and size gets them:
// 1 cracked ivory glaze, 2 old bone, 3 tarnished beetle brass, 4 wet ammo sac, 5 black shell with hot seams, 6 ridged horn,
// 7 carved sandstone, 8 copper with green stain, 9 old fittings. The seams take the rarity's colour.
// F4: with _Style 0 the whole gun is ONE mesh and one material: every corner names its own surface in uv.x (the nine above and
// 10 amber, 11 glass bulb, 12 cut shard, 13 rarity crystal, 14 the heart, 15 hot point, 16 fin skin, 17 dark iron), uv.y is the
// part (0 body, 1 metal, 2 accent), uv.z above 0 is the phase of a loose piece that circles the gun's axis at height uv.w,
// below 0 that of a shard that hovers in its place. A part from 10 on is SCULPTED (Combat/LootGunModels.Carved.cs): its shape
// is in the mesh, so no ribs, plates or keys are painted on it, and its colour holds shade (r), wear (g: over 0.5 an edge,
// under it a groove) and a number for the piece (b). More surfaces for them: 18 leather, 19 mother of pearl, 20 seed pod,
// 21 wet dark flesh.
// Rarity (0 Common to 5 Mythic) draws the cracks of light over every surface: none, thin, more, wide, burning, and a Mythic
// turns to living crystal altogether.
Shader "NeonSyndicate/Look Gun"
{
    Properties
    {
        [MainColor] _BaseColor("Colour", Color) = (0.8,0.76,0.66,1)
        _SeamColor("Light in the seams", Color) = (0,0,0,1)
        _Style("Surface", Float) = 1
        _HeartColor("Light of the heart", Color) = (0.2,0.9,1,1)
        _Rarity("Rarity step", Float) = 0
        _Loose("Loose parts: bob, turn per second, drift", Vector) = (0,0,0,0)
        _Life("Charge, kick of the last shot, running, too hot", Vector) = (0,0,0,0)
    }
    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    CBUFFER_START(UnityPerMaterial)
    float4 _BaseColor, _SeamColor, _HeartColor, _Loose, _Life;
    float _Style, _Rarity;
    CBUFFER_END
    // A loose piece (phase above 0) circles the axis of the gun, bobs and drifts. A charge draws the loose pieces in, a shot
    // throws them apart and pushes the front of the gun back a little.
    void GunLoose(inout float3 p, inout float3 n, float4 uv)
    {
        if (_Style > 0.5) return;
        p.z -= _Life.y * 0.022 * smoothstep(0.02, 0.34, p.z);
        if (uv.z < 0.0)
        {
            // Every shard is stiff: one direction and one beat for all its corners.
            float beat = -uv.z * 6.2832, w = _Time.y; float3 way = normalize(float3(sin(beat * 7.0) + 0.001, cos(beat * 5.0), 0.6 * sin(beat * 3.0)));
            p += float3(sin(w * 1.3 + beat * 3.0) * 0.5, sin(w * 1.7 + beat), sin(w * 1.1 + beat * 2.0) * 0.7) * _Loose.x * 0.42 + way * (0.024 * _Life.y - 0.0035 * _Life.x);
            return;
        }
        if (uv.z <= 0.0) return;
        float t = _Time.y, a = t * _Loose.y + _Life.y * 0.5, s = sin(a), c = cos(a);
        float2 q = float2(p.x, p.y - uv.w) * (1.0 - 0.30 * _Life.x + 0.55 * _Life.y);
        p.x = q.x * c - q.y * s; p.y = q.x * s + q.y * c + uv.w;
        n.xy = float2(n.x * c - n.y * s, n.x * s + n.y * c);
        p.y += _Loose.x * sin(t * 1.7 + uv.z * 6.2832);
        p.z += _Loose.z * sin(t * 1.1 + uv.z * 12.566);
    }
    ENDHLSL
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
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
            struct A { float4 p:POSITION; float3 n:NORMAL; float4 uv:TEXCOORD0; float4 c:COLOR; };
            struct V { float4 pos:SV_POSITION; float3 ws:TEXCOORD0; float3 nw:TEXCOORD1; float3 p0:TEXCOORD2; float3 n0:TEXCOORD3; float fog:TEXCOORD4; float3 kind:TEXCOORD5; float3 shade:TEXCOORD6; };
            V Vert(A i)
            {
                V o;
                o.p0 = i.p.xyz * LookScale();
                o.kind = float3(i.uv.x, i.uv.y, i.uv.z);
                o.shade = i.c.rgb;
                GunLoose(i.p.xyz, i.n, i.uv);
                o.ws = TransformObjectToWorld(i.p.xyz);
                o.pos = TransformWorldToHClip(o.ws);
                o.nw = TransformObjectToWorldNormal(i.n);
                o.n0 = i.n;
                o.fog = ComputeFogFactor(o.pos.z);
                return o;
            }
            float3 Hash3(float3 p) { p = frac(p * float3(0.1031, 0.1030, 0.0973)); p += dot(p, p.yxz + 33.33); return frac((p.xxy + p.yxx) * p.zyx); }
            // Distance to the nearest edge between cells (x) and a number for the cell (y).
            float2 Cells(float3 p)
            {
                float3 b = floor(p), f = p - b; float d1 = 9.0, d2 = 9.0, id = 0.0;
                for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) for (int z = -1; z <= 1; z++)
                {
                    float3 o = float3(x, y, z), h = Hash3(b + o + 57.0), q = o + h - f; float d = dot(q, q);
                    if (d < d1) { d2 = d1; d1 = d; id = h.x; } else if (d < d2) d2 = d;
                }
                return float2(sqrt(d2) - sqrt(d1), id);
            }
            float3 Bump(float3 n, float3 ws, float h)
            {
                float3 dx = ddx(ws), dy = ddy(ws), r1 = cross(dy, n), r2 = cross(n, dx); float det = dot(dx, r1);
                return normalize(abs(det) * n - sign(det) * (ddx(h) * r1 + ddy(h) * r2));
            }
            half4 Frag(V i) : SV_Target
            {
                float3 p = i.p0, n = normalize(i.nw), v = normalize(_WorldSpaceCameraPos - i.ws); float4 big = LookN(p * 2.1), mid = LookN(p * 9.0 + 0.3), fine = LookN(p * 41.0 + 0.7);
                float3 col = _BaseColor.rgb, seam = 0; float smooth = 0.5, metal = 0, high = 0, ao = 1; int k = (int)(_Style + 0.5);
                bool own = k == 0, carved = own && i.kind.y > 9.5; int part = (int)(i.kind.y - (carved ? 10.0 : 0.0) + 0.5); float fres = pow(1.0 - saturate(dot(n, v)), 3.0), lit = LookEyeDim(0.75);
                if (own)
                {
                    k = (int)(i.kind.x + 0.5);
                    col = k == 1 ? float3(0.80, 0.75, 0.62) : k == 2 ? float3(0.60, 0.52, 0.38) : k == 3 ? (part == 0 ? float3(0.62, 0.45, 0.20) : float3(0.40, 0.29, 0.14))
                        : k == 7 ? (part == 0 ? float3(0.56, 0.44, 0.29) : float3(0.42, 0.33, 0.22)) : k == 8 ? float3(0.72, 0.36, 0.20) : k == 9 ? float3(0.50, 0.37, 0.18)
                        : k == 16 ? float3(0.74, 0.66, 0.50) : k == 17 ? float3(0.20, 0.19, 0.19) : float3(0.03, 0.03, 0.03);
                }
                // Sculpted pieces: how open a place lies, its worn edges, its grooves, and the dirt that gathers in both.
                float open = carved ? i.shade.r : 1.0, edge0 = carved ? saturate(i.shade.g * 2.6 - 1.45) : 0.0, pit = carved ? saturate(1.0 - i.shade.g * 2.4) : 0.0;
                float crease = carved ? saturate(max(pit, 1.12 - open * 1.45)) : 0.0, rim0 = edge0 * saturate(0.55 + mid.r * 0.9);
                float under = saturate(-normalize(i.n0).y * 0.5 + 0.5), stain = saturate(big.r * 0.9 + mid.g * 0.5 + under * 0.55 - 0.15);
                if (k == 1)
                {
                    float2 a = Cells(p * 62.0 + mid.rgb * 0.5), b = Cells(p * 190.0 + fine.rgb * 0.4); float crack = 1.0 - smoothstep(0.015, 0.075, a.x), hair = 1.0 - smoothstep(0.02, 0.10, b.x);
                    col *= lerp(float3(1, 1, 1), float3(0.78, 0.66, 0.48), stain * 0.55) * (0.94 + 0.10 * a.y); col = lerp(col, float3(0.13, 0.085, 0.05), crack * 0.85 + hair * 0.28 * saturate(0.4 + mid.r));
                    smooth = lerp(0.86, 0.35, max(crack, hair * 0.4)); high = -crack * 0.00045 - hair * 0.00010; seam = own ? float3(0, 0, 0) : _SeamColor.rgb * crack * saturate(0.5 + mid.b) * 0.8;
                    col = lerp(col, float3(0.24, 0.160, 0.085), crease * 0.80); col = lerp(col, float3(0.93, 0.89, 0.78), rim0 * 0.55);
                }
                else if (k == 2)
                {
                    float fibre = LookN(float3(p.x * 46.0, p.y * 46.0, p.z * 5.0)).r, pore = saturate(LookN(p * 95.0).g * 2.2 - 1.05);
                    col *= 0.80 + 0.16 * fibre; col = lerp(col, col * float3(0.52, 0.40, 0.27), saturate(stain * 0.9 + pore * 0.7)); smooth = 0.42 - 0.2 * pore + 0.1 * fibre; high = fibre * 0.00022 - pore * 0.0004;
                    col = lerp(col, float3(0.115, 0.070, 0.036), crease * 0.82); col = lerp(col, float3(0.80, 0.72, 0.55), rim0 * 0.60); smooth += rim0 * 0.18;
                }
                else if (k == 3)
                {
                    float rib = abs(frac((abs(p.x) * 1.3 + p.y) * 95.0 + mid.r * 0.25) - 0.5) * 2.0, groove = carved ? crease : smoothstep(0.72, 0.95, rib), dent = LookN(p * 26.0).b, scratch = saturate(LookN(float3(p.x * 120.0, p.y * 120.0, p.z * 14.0)).r * 3.0 - 1.7);
                    float dirt = saturate(stain * 1.1 + groove * 0.75 - scratch * 0.4); col = lerp(col * (1.0 + 0.15 * dent), float3(0.055, 0.060, 0.038), dirt * 0.80); col = lerp(col, float3(0.10, 0.17, 0.12), saturate(big.g * 1.6 + groove * 0.35 - 0.55) * 0.55);
                    metal = lerp(1.0, 0.45, dirt); smooth = lerp(0.72, 0.34, dirt) + scratch * 0.1; high = -groove * 0.00035 + dent * 0.00055;
                    if (carved) { high = dent * 0.00040 - scratch * 0.00006; col = lerp(col, float3(0.92, 0.70, 0.36), rim0 * 0.75); metal = lerp(metal, 1.0, rim0); smooth = lerp(smooth, 0.80, rim0); }
                }
                else if (k == 4)
                {
                    float2 a = Cells(p * 48.0 + mid.rgb * 0.7); float web = 1.0 - smoothstep(0.05, 0.22, a.x), thin = saturate(dot(n, v)); col = lerp(float3(0.21, 0.050, 0.030), float3(0.045, 0.020, 0.016), web); smooth = 0.88; high = web * 0.0011 + fine.r * 0.00012;
                    seam = float3(1.0, 0.42, 0.08) * (1.0 - web) * thin * thin * (0.16 + 0.10 * sin(_Time.y * 1.7 + a.y * 6.3)) * (0.5 + a.y);
                }
                else if (k == 5)
                {
                    float band = frac(p.z * 27.0 + abs(p.x) * 9.0 + mid.r * 0.16), edge = carved ? 0.0 : smoothstep(0.93, 0.995, band), lip = carved ? 1.0 : smoothstep(0.0, 0.10, band); float2 a = Cells(p * 34.0 + mid.rgb * 0.4); float crack = (1.0 - smoothstep(0.01, 0.045, a.x)) * saturate(big.b * 1.6 + 0.15);
                    float hot = carved ? 0.0 : saturate(max(edge, crack)); col = float3(0.012, 0.011, 0.013) * (1.0 + mid.g * 0.4); smooth = lerp(0.90, 0.40, hot); high = -hot * 0.0012 + (1.0 - lip) * 0.0005 + LookN(p * 30.0).r * 0.0003; ao = 1.0 - hot * 0.3;
                    seam = lerp(float3(1.0, 0.085, 0.015), _SeamColor.rgb, 0.12) * hot * hot * (1.5 + 0.7 * sin(_Time.y * 2.1 + p.z * 22.0));
                    if (carved)
                    {
                        // The plates are in the mesh: their thorns are polished, and the fire under them shines out of the deep places.
                        float deep = saturate(0.80 - open) * 1.5; col = lerp(col, float3(0.060, 0.052, 0.056), rim0); smooth = lerp(smooth, 0.94, rim0 * 0.6);
                        seam += float3(1.0, 0.085, 0.015) * deep * deep * (1.3 + 0.5 * sin(_Time.y * 2.1 + p.z * 22.0));
                    }
                }
                else if (k == 6)
                {
                    float ring = sin((p.z + abs(p.y) * 0.4) * 520.0 + mid.r * 3.0); col = float3(0.020, 0.017, 0.017) * (1.1 + 0.5 * ring); smooth = 0.62 + 0.15 * fine.g; high = ring * 0.00022;
                }
                else if (k == 7)
                {
                    float3 q = abs(normalize(i.n0)); float2 u = q.x > max(q.y, q.z) ? p.zy : q.y > q.z ? p.zx : p.xy; float2 t = u * 31.0; float2 c = abs(frac(t) - 0.5); float box = max(c.x, c.y), key = smoothstep(0.30, 0.44, abs(frac(box * 6.0 + step(frac(t.x), 0.5) * step(frac(t.y), 0.16) * 0.5) - 0.5) * 2.0 * 0.5 + 0.20);
                    float bandm = smoothstep(-0.05, 0.12, sin(u.x * 24.0) * 0.6 + big.g * 0.5), carve = carved ? crease : (1.0 - key) * bandm, grain = LookN(p * 130.0).r, bed = LookN(float3(p.x * 6.0, p.y * 34.0, p.z * 6.0)).g; float worn = saturate(mid.b * 1.4 + 0.5); carve *= worn;
                    col *= 0.86 + 0.14 * bed + 0.14 * grain; col = lerp(col, col * float3(0.40, 0.31, 0.24), carve * 0.85 + stain * 0.35); smooth = 0.16 + 0.05 * grain; high = (carved ? 0.0 : -carve * 0.0011) + grain * 0.00018 + mid.r * 0.0006; ao = 1.0 - carve * 0.35; seam = own ? float3(0, 0, 0) : _SeamColor.rgb * carve * saturate(big.r * 2.0 + 0.1) * 0.35;
                }
                else if (k == 10)
                {
                    // Amber: deep and clear, dark at the rim, with a slow light that lives inside and a few trapped specks.
                    float2 a = Cells(p * 55.0 + mid.rgb * 0.5); float face = saturate(dot(n, v)), speck = 1.0 - smoothstep(0.0, 0.5, a.x + 0.42 - a.y * 0.3);
                    col = lerp(float3(0.30, 0.085, 0.006), float3(0.62, 0.27, 0.02), face); smooth = 0.94; high = fine.r * 0.00005;
                    seam = float3(1.0, 0.50, 0.06) * face * face * (0.55 + 0.25 * sin(_Time.y * 1.3 + a.y * 6.3)) * (1.0 - speck * 0.7) * lit;
                }
                else if (k == 11)
                {
                    // A glass bulb: dark clear body, a bright rim, and a forked thread of the heart's light that jumps inside it.
                    float face = saturate(dot(n, v)), t = floor(_Time.y * 9.0), arc = abs(p.x * 26.0 + LookN(float3(p.y * 19.0, t * 0.37, p.z * 9.0)).r * 0.9 + LookN(float3(p.y * 70.0, t * 0.61, 0.3)).g * 0.25);
                    float thread = (1.0 - smoothstep(0.02, 0.16, arc)) * face;
                    col = lerp(float3(0.10, 0.22, 0.24), float3(0.012, 0.035, 0.045), face); smooth = 0.97; metal = 0.0;
                    seam = _HeartColor.rgb * (thread * 2.6 + face * face * 0.22 + fres * 0.35) * lit;
                }
                else if (k == 12)
                {
                    // A cut shard: violet at the root of the light, teal where it leaves, every face of its own brightness.
                    float3 fn = normalize(i.n0); float facet = frac(dot(fn, float3(12.9, 78.2, 37.7)) * 43.7), face = saturate(dot(n, v));
                    float3 deep = lerp(float3(0.20, 0.07, 0.48), float3(0.05, 0.36, 0.46), saturate(facet * 1.3 - 0.15 + mid.r * 0.2 + (part == 2 ? 0.45 : 0.0)));
                    col = deep * (0.55 + 0.6 * facet); smooth = 0.95; high = fine.g * 0.00004;
                    seam = (deep * (0.5 + 1.1 * face * facet) + _HeartColor.rgb * fres * 0.5) * lit;
                }
                else if (k == 13)
                {
                    // Rarity crystal: the cut stone the cracks of light grow into.
                    float3 fn = normalize(i.n0); float facet = frac(dot(fn, float3(27.1, 61.7, 12.3)) * 51.3);
                    col = _SeamColor.rgb * (0.22 + 0.3 * facet); smooth = 0.93;
                    seam = _SeamColor.rgb * (0.35 + 0.22 * _Rarity) * (0.45 + 0.9 * facet + fres) * lit;
                }
                else if (k == 14)
                {
                    // The heart: a dark stone with the element burning in its cells, beating slowly.
                    float2 a = Cells(p * 70.0 + mid.rgb * 0.6); float cell = smoothstep(0.02, 0.30, a.x), beat = 0.72 + 0.28 * sin(_Time.y * 2.4 + a.y * 6.3);
                    col = _HeartColor.rgb * 0.10; smooth = 0.88;
                    seam = _HeartColor.rgb * (0.5 + 2.4 * cell * beat + fres * 0.8) * lit;
                }
                else if (k == 15)
                {
                    // A hot point: black at the root, glowing to the tip like iron from the fire.
                    float heat = saturate(0.55 + mid.r * 0.5 + fine.g * 0.2);
                    col = float3(0.03, 0.008, 0.006); smooth = 0.55;
                    seam = lerp(float3(1.0, 0.085, 0.015), _HeartColor.rgb, 0.25) * heat * (1.7 + 0.6 * sin(_Time.y * 2.1 + p.z * 22.0)) * lit;
                }
                else if (k == 16)
                {
                    // Fin skin: thin pale hide between rays, the light of the day coming through it warm.
                    float ray = abs(frac((p.z * 0.7 + p.y) * 60.0 + mid.r * 0.2) - 0.5) * 2.0, vein = carved ? crease * 0.6 : smoothstep(0.78, 0.97, ray);
                    col *= 0.86 + 0.12 * mid.g; col = lerp(col, col * float3(0.55, 0.40, 0.28), vein * 0.8 + stain * 0.3); smooth = 0.5; high = -vein * 0.0003;
                    seam = float3(0.55, 0.30, 0.12) * (1.0 - saturate(dot(n, v))) * 0.18 * lit;
                }
                else if (k == 18)
                {
                    // Leather in bands: dark in the folds, worn pale on the ridges.
                    float grain = LookN(p * 150.0).r, fold = LookN(float3(p.x * 40.0, p.y * 90.0, p.z * 40.0)).g;
                    col = float3(0.105, 0.060, 0.036) * (0.70 + 0.45 * fold + 0.25 * grain); col = lerp(col, float3(0.030, 0.018, 0.012), crease * 0.8); col = lerp(col, float3(0.30, 0.195, 0.115), rim0 * 0.6);
                    smooth = 0.34 + 0.16 * rim0 - 0.10 * grain; high = grain * 0.00022 + fold * 0.0003;
                }
                else if (k == 19)
                {
                    // Mother of pearl: the colour slides with the angle one looks from.
                    float slide = frac(fres * 0.9 + mid.r * 0.55 + big.g * 0.4); float3 hue = 0.5 + 0.5 * cos(6.2832 * (slide + float3(0.0, 0.33, 0.67)));
                    col = lerp(float3(0.70, 0.62, 0.56), hue, 0.30) * lerp(0.45, 1.0, open); smooth = 0.88; high = fine.r * 0.00005;
                }
                else if (k == 20)
                {
                    // A seed pod: tough brown hide, the light of the heart behind its thin places.
                    float face = saturate(dot(n, v)), spot = smoothstep(0.35, 0.75, LookN(p * 62.0).g);
                    col = lerp(float3(0.30, 0.215, 0.115), float3(0.150, 0.095, 0.050), saturate(spot * 0.7 + crease * 0.5)); smooth = 0.56; high = spot * 0.0003 + fine.g * 0.00012;
                    seam = _HeartColor.rgb * face * face * (0.10 + 0.16 * (1.0 - spot)) * (0.75 + 0.25 * sin(_Time.y * 1.7 + mid.r * 5.0)) * (1.0 - crease) * lit;
                }
                else if (k == 21)
                {
                    // Flesh under the wing cases: nearly black, wet, red where it turns away.
                    col = lerp(float3(0.050, 0.019, 0.015), float3(0.016, 0.008, 0.007), crease) * (0.8 + 0.5 * mid.g); smooth = 0.86; high = fine.r * 0.00016 + mid.b * 0.0004;
                    seam = float3(0.16, 0.022, 0.010) * fres * 0.5 * lit;
                }
                else
                {
                    float wind = k == 8 && !carved ? sin(p.z * 1500.0 + mid.r * 1.2) : 0.0, dent = LookN(p * 30.0).b, green = saturate(big.g * 1.5 + mid.b * 0.8 + under * 0.4 - 0.45), soot = saturate(stain - 0.25);
                    col = lerp(col * (1.0 + 0.12 * dent + 0.10 * wind), float3(0.050, 0.035, 0.028), soot * 0.75); col = lerp(col, float3(0.13, 0.33, 0.27), green * (k == 8 ? 0.72 : 0.35)); metal = lerp(1.0, 0.15, green * 0.8); smooth = lerp(0.74, 0.28, max(green, soot * 0.8)); high = wind * 0.00016 + dent * 0.0004 - green * 0.0002;
                    if (carved)
                    {
                        col = lerp(col, k == 8 ? float3(0.95, 0.56, 0.36) : k == 9 ? float3(0.80, 0.62, 0.34) : float3(0.46, 0.45, 0.45), rim0 * 0.7);
                        col = lerp(col, float3(0.030, 0.028, 0.022), crease * 0.75); metal = lerp(metal, 1.0, rim0); smooth = lerp(smooth, 0.82, rim0);
                    }
                }
                if (own && k != 13 && k != 14)
                {
                    // Rarity: cracks of light over the whole gun. Common is dull and whole; every step opens more and wider cracks;
                    // a Mythic is crystal all through. A dark groove lies under the light so it holds against a bright sky.
                    float rs = _Rarity, wide = 0.012 + 0.011 * rs; float2 rc = Cells(p * 36.0 + mid.rgb * 0.55 + 11.0);
                    float cover = saturate((big.r * 0.5 + 0.5 + mid.b * 0.2) * 2.2 - (1.45 - 0.30 * rs)) * saturate(rs * 4.0);
                    float groove = (1.0 - smoothstep(wide, wide * 2.4, rc.x)) * cover, line0 = (1.0 - smoothstep(wide * 0.25, wide, rc.x)) * cover;
                    float alive = rs > 4.5 ? 1.0 : 0.0, breath = 0.8 + 0.2 * sin(_Time.y * 1.6 + rc.y * 6.3);
                    col = lerp(col, col * 0.86 + 0.02, rs < 0.5 ? 1.0 : 0.0); smooth *= rs < 0.5 ? 0.8 : 1.0;
                    col = lerp(col, _SeamColor.rgb * (0.30 + 0.25 * rc.y), alive * 0.78); smooth = lerp(smooth, 0.92, alive);
                    col *= 1.0 - groove * 0.72; high -= groove * 0.0006;
                    seam += _SeamColor.rgb * (line0 * (0.55 + 0.42 * rs) * breath + alive * (0.30 + 0.5 * fres + 0.35 * rc.y)) * lit;
                }
                if (own)
                {
                    // The life of a held gun: brighter while it charges, on the shot and while it runs; red when it is too hot.
                    float wake = 1.0 + 1.1 * _Life.x + 1.8 * _Life.y + 0.8 * _Life.z;
                    seam *= k == 10 || k == 11 || k == 12 || k == 14 || k == 15 ? wake : 1.0 + 0.45 * (wake - 1.0);
                    seam = lerp(seam, float3(1.0, 0.13, 0.025) * (dot(seam, float3(0.4, 0.4, 0.4)) * 1.5 + 0.10 * saturate(p.z * 3.0 + mid.r - 0.2)), saturate(_Life.w) * 0.85);
                }
                LookSurfaceData s = (LookSurfaceData)0; float fade = saturate(1.6 - length(_WorldSpaceCameraPos - i.ws) * 0.12);
                s.col = col; s.n = Bump(n, i.ws, high * fade); s.smooth = saturate(smooth); s.metal = metal; s.ao = ao * (0.72 + 0.28 * saturate(mid.a * 0.5 + 0.7)) * lerp(0.28, 1.0, open); s.height = 0.5; s.emission = seam;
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
            #pragma vertex GunShadowVert
            #pragma fragment LookShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "LookPasses.hlsl"
            struct GunIn { float4 p:POSITION; float3 n:NORMAL; float4 uv:TEXCOORD0; };
            float4 GunShadowVert(GunIn g):SV_POSITION { GunLoose(g.p.xyz, g.n, g.uv); LookPassIn i = (LookPassIn)0; i.p = g.p; i.n = g.n; return LookShadowVert(i); }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex GunDepthVert
            #pragma fragment LookDepthFrag
            #include "LookPasses.hlsl"
            struct GunIn { float4 p:POSITION; float3 n:NORMAL; float4 uv:TEXCOORD0; };
            float4 GunDepthVert(GunIn g):SV_POSITION { GunLoose(g.p.xyz, g.n, g.uv); return TransformObjectToHClip(g.p.xyz); }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex GunDepthNormalsVert
            #pragma fragment LookDepthNormalsFrag
            #include "LookPasses.hlsl"
            struct GunIn { float4 p:POSITION; float3 n:NORMAL; float4 uv:TEXCOORD0; };
            LookPassOut GunDepthNormalsVert(GunIn g) { GunLoose(g.p.xyz, g.n, g.uv); LookPassOut o; o.p = TransformObjectToHClip(g.p.xyz); o.n = TransformObjectToWorldNormal(g.n); return o; }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
