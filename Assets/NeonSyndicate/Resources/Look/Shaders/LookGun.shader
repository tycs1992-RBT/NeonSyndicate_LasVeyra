// Look Revamp: the six gun makers' own surfaces, worked out in the gun's own space so every shape and size gets them:
// 1 cracked ivory glaze, 2 old bone, 3 tarnished beetle brass, 4 wet ammo sac, 5 black shell with hot seams, 6 ridged horn,
// 7 carved sandstone, 8 copper with green stain, 9 old fittings. The seams take the rarity's colour.
Shader "NeonSyndicate/Look Gun"
{
    Properties
    {
        [MainColor] _BaseColor("Colour", Color) = (0.8,0.76,0.66,1)
        _SeamColor("Light in the seams", Color) = (0,0,0,1)
        _Style("Surface", Float) = 1
    }
    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    CBUFFER_START(UnityPerMaterial)
    float4 _BaseColor, _SeamColor;
    float _Style;
    CBUFFER_END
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
            struct A { float4 p:POSITION; float3 n:NORMAL; };
            struct V { float4 pos:SV_POSITION; float3 ws:TEXCOORD0; float3 nw:TEXCOORD1; float3 p0:TEXCOORD2; float3 n0:TEXCOORD3; float fog:TEXCOORD4; };
            V Vert(A i)
            {
                V o;
                o.ws = TransformObjectToWorld(i.p.xyz);
                o.pos = TransformWorldToHClip(o.ws);
                o.nw = TransformObjectToWorldNormal(i.n);
                o.p0 = i.p.xyz * LookScale();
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
                float under = saturate(-normalize(i.n0).y * 0.5 + 0.5), stain = saturate(big.r * 0.9 + mid.g * 0.5 + under * 0.55 - 0.15);
                if (k == 1)
                {
                    float2 a = Cells(p * 62.0 + mid.rgb * 0.5), b = Cells(p * 190.0 + fine.rgb * 0.4); float crack = 1.0 - smoothstep(0.015, 0.075, a.x), hair = 1.0 - smoothstep(0.02, 0.10, b.x);
                    col *= lerp(float3(1, 1, 1), float3(0.78, 0.66, 0.48), stain * 0.55) * (0.94 + 0.10 * a.y); col = lerp(col, float3(0.13, 0.085, 0.05), crack * 0.85 + hair * 0.28 * saturate(0.4 + mid.r));
                    smooth = lerp(0.86, 0.35, max(crack, hair * 0.4)); high = -crack * 0.00045 - hair * 0.00010; seam = _SeamColor.rgb * crack * saturate(0.5 + mid.b) * 0.8;
                }
                else if (k == 2)
                {
                    float fibre = LookN(float3(p.x * 46.0, p.y * 46.0, p.z * 5.0)).r, pore = saturate(LookN(p * 95.0).g * 2.2 - 1.05);
                    col *= 0.80 + 0.16 * fibre; col = lerp(col, col * float3(0.52, 0.40, 0.27), saturate(stain * 0.9 + pore * 0.7)); smooth = 0.42 - 0.2 * pore + 0.1 * fibre; high = fibre * 0.00022 - pore * 0.0004;
                }
                else if (k == 3)
                {
                    float rib = abs(frac((abs(p.x) * 1.3 + p.y) * 95.0 + mid.r * 0.25) - 0.5) * 2.0, groove = smoothstep(0.72, 0.95, rib), dent = LookN(p * 26.0).b, scratch = saturate(LookN(float3(p.x * 120.0, p.y * 120.0, p.z * 14.0)).r * 3.0 - 1.7);
                    float dirt = saturate(stain * 1.1 + groove * 0.75 - scratch * 0.4); col = lerp(col * (1.0 + 0.15 * dent), float3(0.055, 0.060, 0.038), dirt * 0.80); col = lerp(col, float3(0.10, 0.17, 0.12), saturate(big.g * 1.6 + groove * 0.35 - 0.55) * 0.55);
                    metal = lerp(1.0, 0.45, dirt); smooth = lerp(0.72, 0.34, dirt) + scratch * 0.1; high = -groove * 0.00035 + dent * 0.00055;
                }
                else if (k == 4)
                {
                    float2 a = Cells(p * 48.0 + mid.rgb * 0.7); float web = 1.0 - smoothstep(0.05, 0.22, a.x), thin = saturate(dot(n, v)); col = lerp(float3(0.21, 0.050, 0.030), float3(0.045, 0.020, 0.016), web); smooth = 0.88; high = web * 0.0011 + fine.r * 0.00012;
                    seam = float3(1.0, 0.42, 0.08) * (1.0 - web) * thin * thin * (0.16 + 0.10 * sin(_Time.y * 1.7 + a.y * 6.3)) * (0.5 + a.y);
                }
                else if (k == 5)
                {
                    float band = frac(p.z * 27.0 + abs(p.x) * 9.0 + mid.r * 0.16), edge = smoothstep(0.93, 0.995, band), lip = smoothstep(0.0, 0.10, band); float2 a = Cells(p * 34.0 + mid.rgb * 0.4); float crack = (1.0 - smoothstep(0.01, 0.045, a.x)) * saturate(big.b * 1.6 + 0.15);
                    float hot = saturate(max(edge, crack)); col = float3(0.012, 0.011, 0.013) * (1.0 + mid.g * 0.4); smooth = lerp(0.90, 0.40, hot); high = -hot * 0.0012 + (1.0 - lip) * 0.0005 + LookN(p * 30.0).r * 0.0003; ao = 1.0 - hot * 0.3;
                    seam = lerp(float3(1.0, 0.085, 0.015), _SeamColor.rgb, 0.12) * hot * hot * (1.5 + 0.7 * sin(_Time.y * 2.1 + p.z * 22.0));
                }
                else if (k == 6)
                {
                    float ring = sin((p.z + abs(p.y) * 0.4) * 520.0 + mid.r * 3.0); col = float3(0.020, 0.017, 0.017) * (1.1 + 0.5 * ring); smooth = 0.62 + 0.15 * fine.g; high = ring * 0.00022;
                }
                else if (k == 7)
                {
                    float3 q = abs(normalize(i.n0)); float2 u = q.x > max(q.y, q.z) ? p.zy : q.y > q.z ? p.zx : p.xy; float2 t = u * 31.0; float2 c = abs(frac(t) - 0.5); float box = max(c.x, c.y), key = smoothstep(0.30, 0.44, abs(frac(box * 6.0 + step(frac(t.x), 0.5) * step(frac(t.y), 0.16) * 0.5) - 0.5) * 2.0 * 0.5 + 0.20);
                    float bandm = smoothstep(-0.05, 0.12, sin(u.x * 24.0) * 0.6 + big.g * 0.5), carve = (1.0 - key) * bandm, grain = LookN(p * 130.0).r, bed = LookN(float3(p.x * 6.0, p.y * 34.0, p.z * 6.0)).g; float worn = saturate(mid.b * 1.4 + 0.5); carve *= worn;
                    col *= 0.86 + 0.14 * bed + 0.14 * grain; col = lerp(col, col * float3(0.40, 0.31, 0.24), carve * 0.85 + stain * 0.35); smooth = 0.16 + 0.05 * grain; high = -carve * 0.0011 + grain * 0.00018 + mid.r * 0.0006; ao = 1.0 - carve * 0.35; seam = _SeamColor.rgb * carve * saturate(big.r * 2.0 + 0.1) * 0.35;
                }
                else
                {
                    float wind = k == 8 ? sin(p.z * 1500.0 + mid.r * 1.2) : 0.0, dent = LookN(p * 30.0).b, green = saturate(big.g * 1.5 + mid.b * 0.8 + under * 0.4 - 0.45), soot = saturate(stain - 0.25);
                    col = lerp(col * (1.0 + 0.12 * dent + 0.10 * wind), float3(0.050, 0.035, 0.028), soot * 0.75); col = lerp(col, float3(0.13, 0.33, 0.27), green * (k == 8 ? 0.72 : 0.35)); metal = lerp(1.0, 0.15, green * 0.8); smooth = lerp(0.74, 0.28, max(green, soot * 0.8)); high = wind * 0.00016 + dent * 0.0004 - green * 0.0002;
                }
                LookSurfaceData s = (LookSurfaceData)0; float fade = saturate(1.6 - length(_WorldSpaceCameraPos - i.ws) * 0.12);
                s.col = col; s.n = Bump(n, i.ws, high * fade); s.smooth = saturate(smooth); s.metal = metal; s.ao = ao * (0.72 + 0.28 * saturate(mid.a * 0.5 + 0.7)); s.height = 0.5; s.emission = seam;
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
