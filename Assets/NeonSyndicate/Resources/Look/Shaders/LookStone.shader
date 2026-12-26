// Look Revamp battle stone: what a beaten enemy turns into, the pieces it breaks into and the stump it leaves.
// Three families of solid crystal with their own light. Ember: dark red glass whose cracks glow orange and cool to black.
// Storm: teal prisms with a bright core and dark edges. Void: black facets where only the edges carry violet light,
// the same by day and by night. (Glass is clear ice and has its own shader; the fourth look here is only a stand-in.)
// Opaque and lit: the light sits in cracks, cores and edges beside a dark body, so it reads before a pale wall too.
Shader "NeonSyndicate/Look Stone"
{
    Properties
    {
        _Family("Family: 0 Ember, 1 Storm, 2 Void, 3 Glass", Float) = 0
        _Cut("1: the mesh carries its rest place and family, the edges of its facets and its heat", Float) = 0
        _Cell("Size of a crack cell in metres", Float) = 0.17
        _Glow("Strength of the light", Float) = 1
        _Spread("Hit point and radius of the creeping front (radius 0: none)", Vector) = (0,0,0,0)
    }
    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    CBUFFER_START(UnityPerMaterial)
    float4 _Spread;
    float _Family, _Cut, _Cell, _Glow;
    CBUFFER_END
    ENDHLSL
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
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
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "LookCommon.hlsl"
            // One value for each piece that is drawn many at once: x its heat (1 lit, 0 gone out), y 1 when the light
            // leaves from the top down (a stump), z a number that makes its cracks its own.
            #ifdef UNITY_INSTANCING_ENABLED
            UNITY_INSTANCING_BUFFER_START(StonePieces)
            UNITY_DEFINE_INSTANCED_PROP(float4, _Inst)
            UNITY_INSTANCING_BUFFER_END(StonePieces)
            #define STONE_INST UNITY_ACCESS_INSTANCED_PROP(StonePieces, _Inst)
            #else
            #define STONE_INST float4(1, 0, 0, 0)
            #endif
            struct A { float4 p:POSITION; float3 n:NORMAL; float4 uv0:TEXCOORD0; float4 uv1:TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos:SV_POSITION; float3 ws:TEXCOORD0; float3 nw:TEXCOORD1; float4 lp:TEXCOORD2; float4 e:TEXCOORD3; float fog:TEXCOORD4; UNITY_VERTEX_INPUT_INSTANCE_ID };
            V Vert(A i)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_TRANSFER_INSTANCE_ID(i, o);
                o.ws = TransformObjectToWorld(i.p.xyz);
                o.pos = TransformWorldToHClip(o.ws);
                o.nw = TransformObjectToWorldNormal(i.n);
                bool cut = _Cut > 0.5, own = cut && i.uv0.w > 0.5;
                float4 inst = STONE_INST;
                float heat = (cut ? i.uv1.z : 1.0) * inst.x;
                // A stump goes dark from its tip to its root (its shapes are one unit tall around their middle).
                heat = lerp(heat, saturate((inst.x * 1.4 - (i.p.y + 0.5)) / 0.4), inst.y);
                o.lp = float4((own ? i.uv0.xyz : i.p.xyz * LookScale()) + inst.z * 7.31 + (cut ? i.uv1.w : 0.0) * 3.17, own ? i.uv0.w - 1.0 : _Family);
                o.e = float4(cut ? i.uv1.xy : float2(0.333, 0.333), heat, cut ? 1.0 : 0.0);
                o.fog = ComputeFogFactor(o.pos.z);
                return o;
            }
            float3 StoneHash(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yxx) * p.zyx);
            }
            // The cells a crystal is cracked into: how far the nearest crack is (0 on it), and a tone for the cell.
            float StoneCells(float3 x, out float tone)
            {
                float3 base = floor(x), f = x - base;
                float f1 = 8.0, f2 = 8.0;
                tone = 0.5;
                for (int a = -1; a <= 1; a++)
                for (int b = -1; b <= 1; b++)
                for (int c = -1; c <= 1; c++)
                {
                    float3 g = float3(a, b, c), h = StoneHash(base + g), r = g + h - f;
                    float d = dot(r, r);
                    if (d < f1) { f2 = f1; f1 = d; tone = h.x; }
                    else if (d < f2) f2 = d;
                }
                return sqrt(f2) - sqrt(f1);
            }
            half4 Frag(V i, bool front:SV_IsFrontFace):SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 v = GetWorldSpaceNormalizeViewDir(i.ws);
                float3 ng = normalize(i.nw) * (front ? 1 : -1);
                bool cut = i.e.w > 0.5;
                // A body that turns to stone is cut into flat facets, each triangle of it its own face.
                float3 nf = cross(ddy(i.ws), ddx(i.ws));
                nf = normalize(nf + 1e-9);
                nf *= dot(nf, v) < 0 ? -1.0 : 1.0;
                float3 n = cut ? ng : normalize(lerp(ng, nf, 0.8));
                float fam = i.lp.w, heat = saturate(i.e.z);
                float tone;
                float3 p = i.lp.xyz / max(_Cell, 0.02);
                float edge = StoneCells(p * float3(1.0, 0.62, 1.0), tone);
                float crack = 1.0 - smoothstep(0.012, 0.055, edge), halo = exp(-edge * 9.0);
                float nv = saturate(dot(n, v)), rim = pow(1.0 - nv, 3.0);
                float3 bc = float3(i.e.xy, 1.0 - i.e.x - i.e.y);
                // The edges of a facet are a line of the same width on a large face and on a sliver, about two pixels.
                float mb = min(bc.x, min(bc.y, bc.z)), px = mb / max(fwidth(mb), 1e-5);
                // A face seen almost from its side would be all edge: there the line fades and the rim takes over.
                float facet = cut ? (1.0 - smoothstep(0.7, 2.0, px)) * (1.0 - smoothstep(0.10, 0.24, mb)) * saturate(nv * 3.0 - 0.15) : 0.0;
                float core = cut ? smoothstep(0.08, 0.36, mb) : nv * nv * 0.75;
                float3 col, em;
                float gloss, ao = 1.0;
                if (fam < 0.5)
                {
                    // Ember: dark red glass, orange in the cracks, black when it has cooled.
                    float3 hot = lerp(float3(0.085, 0.006, 0.005), float3(0.27, 0.018, 0.012), tone * tone);
                    col = lerp(float3(0.022, 0.019, 0.018), hot, saturate(heat * 1.6));
                    em = heat * (crack * float3(2.5, 0.82, 0.09) + halo * float3(0.30, 0.030, 0.004) + nv * nv * float3(0.07, 0.004, 0.0) + facet * float3(0.55, 0.10, 0.01));
                    gloss = lerp(0.45, 0.88, heat);
                }
                else if (fam < 1.5)
                {
                    // Storm: teal prisms, bright in the core of every face, dark along its edges, lightning in the cracks.
                    float flick = 0.65 + 0.35 * step(0.5, frac(_Time.y * 11.0 + tone * 7.0));
                    col = lerp(float3(0.006, 0.075, 0.090), float3(0.035, 0.30, 0.31), tone) * lerp(0.35, 1.0, nv) * (1.0 - 0.7 * facet);
                    em = heat * (core * core * float3(0.02, 0.46, 0.43) * (0.25 + 0.75 * tone * tone) + crack * float3(0.40, 1.9, 1.8) * flick);
                    gloss = 0.72;
                }
                else if (fam < 2.5)
                {
                    // Void: black, smooth facets. Light only on the edges and the rim, by day as by night.
                    col = float3(0.030, 0.020, 0.050) * (0.7 + 0.6 * tone);
                    float seam = cut ? facet : crack;
                    em = heat * (seam * float3(0.50, 0.12, 1.70) + rim * float3(0.26, 0.07, 0.85));
                    gloss = 0.62;
                    ao = 0.55;
                }
                else
                {
                    // Stand-in for Glass while the ice shader is missing: pale ice with white fracture planes.
                    col = lerp(float3(0.50, 0.70, 0.82), float3(0.95, 0.97, 1.0), max(crack, facet));
                    em = heat * crack * float3(0.25, 0.32, 0.36);
                    gloss = 0.9;
                }
                if (_Spread.w > 0.001)
                {
                    // The front of the crystal as it creeps over the body from the hit.
                    float fr = exp(-abs(distance(i.ws, _Spread.xyz) - _Spread.w) * 26.0);
                    float3 lit = fam < 0.5 ? float3(2.6, 1.0, 0.14) : fam < 1.5 ? float3(0.5, 2.3, 2.2) : fam < 2.5 ? float3(1.2, 0.45, 2.4) : float3(1.2, 1.5, 1.7);
                    em += lit * fr * 0.9;
                }
                LookSurfaceData s;
                s.col = col;
                s.n = n;
                s.smooth = gloss;
                s.metal = 0;
                s.ao = ao;
                s.height = 0.8;
                s.emission = em * (_Glow * LookEyeDim(0.6));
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
