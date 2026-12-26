// Look Revamp hand light: crystal made of light for everything that leaves his hand and lives less than a second (echo
// hands, the weapon of a style for one blow). A dark saturated body in the family's colour, bright cut edges, a hot core
// line along its axis and a rim in the rarity colour. Nothing is added to the picture: every light is laid over it, so it
// keeps its colour against pale stone by day, and it is turned down with the open eye at night.
// _Family: 0 Ember (cinder crust, fire in the cracks), 1 Storm (clear teal, running arcs), 2 Void (near black, violet edges,
// pulls the picture inwards at its rim), 3 Glass (clear ice, prism edges).
// _Grow 0 to 1 pours it out along _Axis with a hot front line. _Break 0 to 1: every piece leaves along its own direction
// plus _Push, turns, shrinks and goes out. Corner data (HandLightMesh): uv1 = middle of the piece (xyz) and its number (w),
// uv2 = distances to the sharp edges of the triangle. One pass, depth written, per renderer values by property block.
Shader "NeonSyndicate/Look Hand Light"
{
    Properties
    {
        _Family("Family (0 Ember, 1 Storm, 2 Void, 3 Glass)", Float) = 0
        _Grow("Grown (0 in the hand, 1 whole)", Range(0,1)) = 1
        _Break("Broken (0 whole, 1 gone)", Range(0,1)) = 0
        _Axis("Axis it is poured along (xyz, object space), w where it starts", Vector) = (0,0,1,0)
        _Span("x length along the axis, y half width, z spread of the pieces in metres, w seed", Vector) = (1,0.2,0.6,0)
        _Push("Push of the pieces (object space, metres)", Vector) = (0,0,0,0)
        [HDR] _Rim("Rim in the rarity colour (alpha 0: the family's own)", Color) = (0,0,0,0)
        _Seen("Sees what stands behind (the Void pull)", Range(0,1)) = 1
        _Order("Breaks in order from the far end of the axis to its start (0 by chance, 1 in order)", Range(0,1)) = 0
        [MainTexture] _BaseMap("Unused", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-90" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Name "HandLight"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            ZWrite On
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Axis, _Span, _Push, _Rim, _BaseMap_ST;
            float _Family, _Grow, _Break, _Seen, _Order;
            CBUFFER_END
            #include "LookCommon.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            struct A { float4 p : POSITION; float3 n : NORMAL; float4 c : COLOR; float4 piece : TEXCOORD1; float3 edge : TEXCOORD2; };
            struct V
            {
                float4 pos : SV_POSITION;
                float3 ws : TEXCOORD0;
                float3 nw : TEXCOORD1;
                float3 os : TEXCOORD2;
                float4 k : TEXCOORD3;      // x along the axis 0 to 1, y distance from the axis 0 to 1, z how far this piece has gone, w its number
                float3 edge : TEXCOORD4;
                float4 mid : TEXCOORD5;    // xy the middle of the whole thing on the screen, z fog
            };
            float3 Hash3(float n) { return frac(sin(float3(n * 12.9898, n * 78.233, n * 37.719) + _Span.w) * 43758.5453); }
            // Turns a point round an axis (Rodrigues).
            float3 Turn(float3 p, float3 a, float w)
            {
                float s = sin(w), c = cos(w);
                return p * c + cross(a, p) * s + a * dot(a, p) * (1.0 - c);
            }
            V Vert(A i)
            {
                V o;
                float3 p = i.p.xyz, n = i.n, axis = normalize(_Axis.xyz);
                float3 r = Hash3(i.piece.w + 1.0);
                // Every piece starts a little later than the last and is gone before the end.
                float tipward = saturate((dot(i.piece.xyz, axis) - _Axis.w) / max(_Span.x, 1e-3));
                float wait = lerp(r.x, 1.0 - tipward, _Order), late = lerp(0.35, 1.1, _Order);
                float gone = saturate(_Break * (1.0 + late) - wait * late);
                if (gone > 0.0)
                {
                    float3 mid = i.piece.xyz, turn = normalize(r * 2.0 - 1.0 + 1e-3);
                    float3 away = normalize(mid - axis * (_Axis.w + _Span.x * 0.5) + (r.zxy - 0.5) * 0.6 * _Span.y + 1e-4);
                    float w = gone * (3.0 + 6.0 * r.y);
                    float fly = 1.0 - (1.0 - gone) * (1.0 - gone);
                    // It thins to a splinter along the hand while it flies: a lump that only gets smaller looks like gravel.
                    float3 part = p - mid;
                    float slim = dot(part, axis);
                    part = axis * slim + (part - axis * slim) * (1.0 - 0.85 * gone);
                    p = mid + Turn(part, turn, w) * (1.0 - gone * gone);
                    p += away * (fly * _Span.z * (0.45 + 0.75 * r.z)) + _Push.xyz * (fly * (0.55 + 0.6 * r.y));
                    n = Turn(n, turn, w);
                }
                float along = (dot(i.p.xyz, axis) - _Axis.w) / max(_Span.x, 1e-3);
                float3 off = i.p.xyz - axis * dot(i.p.xyz, axis);
                // Poured out: what lies beyond the front is drawn back to it, thin.
                float past = saturate((along - _Grow) * 12.0) * step(_Grow, 0.999);
                p = lerp(p, axis * (_Axis.w + _Grow * _Span.x) + off * 0.15, past);
                o.ws = TransformObjectToWorld(p);
                o.pos = TransformWorldToHClip(o.ws);
                o.nw = TransformObjectToWorldNormal(n);
                o.os = i.p.xyz;
                o.k = float4(along, length(off) / max(_Span.y, 1e-3), gone, i.piece.w);
                o.edge = i.edge;
                float4 m = TransformWorldToHClip(TransformObjectToWorld(axis * (_Axis.w + _Span.x * 0.5)));
                o.mid = float4(m.xy / max(m.w, 1e-3) * float2(0.5, 0.5 * _ProjectionParams.x) + 0.5, ComputeFogFactor(o.pos.z), 0);
                return o;
            }
            // Thin veins where a sheet of the shared noise crosses zero: cracks, and arcs when they move.
            float Veins(float3 q, float wide)
            {
                float u = abs(LookN(q).r);
                return 1.0 - smoothstep(wide * 0.3, wide, u);
            }
            half4 Frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                clip(_Grow + 0.02 - i.k.x * step(_Grow, 0.999));
                float3 v = GetWorldSpaceNormalizeViewDir(i.ws), n = normalize(i.nw) * (front ? 1.0 : -1.0);
                float nv = saturate(dot(n, v)), f1 = 1.0 - nv, bend = f1 * f1 * f1;
                float time = _LookWeather.w, fam = _Family;
                // The cut edges: a line of about one pixel. A facet smaller than some twenty pixels loses its line bit by bit,
                // or the hand would be a net of wire and no body.
                float e = min(i.edge.x, min(i.edge.y, i.edge.z));
                float fe = max(fwidth(e), 1e-4), ew = max(fe * 1.1, 0.010);
                float edge = (1.0 - smoothstep(ew * 0.5, ew, e)) * saturate(0.045 / fe);
                float tone = 0.5 + 0.5 * sin(dot(n, float3(9.1, 13.7, 6.3)) + i.k.w * 1.7);
                // The four families: body, deep, edge and hot core.
                float3 body, deep, edgeC, hot;
                float solid, vein;
                float3 q = i.os / max(_Span.y, 0.02);
                if (fam < 0.5)
                {
                    body = float3(0.16, 0.035, 0.018); deep = float3(0.045, 0.012, 0.010); edgeC = float3(1.9, 0.36, 0.03); hot = float3(2.4, 0.80, 0.08); solid = 0.96;
                    vein = Veins(q * 0.55 + 0.3, 0.085) * (0.75 + 0.25 * sin(time * 9.0 + i.k.w));
                }
                else if (fam < 1.5)
                {
                    body = float3(0.02, 0.38, 0.34); deep = float3(0.006, 0.16, 0.16); edgeC = float3(0.10, 1.15, 1.25); hot = float3(0.40, 1.60, 1.70); solid = 0.86;
                    vein = Veins(q * 0.40 + float3(0, time * 2.6, floor(time * 14.0) * 0.37), 0.05);
                }
                else if (fam < 2.5)
                {
                    body = float3(0.115, 0.040, 0.270); deep = float3(0.014, 0.005, 0.040); edgeC = float3(0.95, 0.42, 2.1); hot = float3(1.05, 0.50, 2.3); solid = 0.97;
                    vein = Veins(q * 0.30 + 1.7, 0.04) * 0.8;
                }
                else
                {
                    body = float3(0.06, 0.34, 0.80); deep = float3(0.012, 0.13, 0.44); solid = 0.85; hot = float3(0.40, 1.30, 1.60);
                    // Prism edges: the colour of an edge turns with the eye, between aqua, violet and gold, never white.
                    float turn = frac(dot(n, v) * 1.9 + tone * 0.6 + i.k.w * 0.13);
                    edgeC = turn < 0.5 ? lerp(float3(0.20, 1.20, 1.50), float3(0.80, 0.35, 1.50), turn * 2.0) : lerp(float3(0.80, 0.35, 1.50), float3(1.50, 1.00, 0.25), turn * 2.0 - 1.0);
                    vein = Veins(q * 0.22 + 0.9, 0.022) * 0.6;
                }
                float shine = LookEyeDim(0.9), dim = LookEyeDim(0.45);
                float level = clamp(dot(_MainLightColor.rgb, float3(0.3, 0.6, 0.1)) * 0.6 + 0.45, 0.4, 1.3);
                float3 col = lerp(body, deep, saturate(nv * 0.75 + (tone - 0.5) * 0.7)) * (level * dim);
                // Cut stone, not a drawing of it: the day lies on the facets, and light from inside gathers where they turn away.
                float3 sun = normalize(_MainLightPosition.xyz + float3(0, 1e-3, 0));
                col *= 0.62 + 0.78 * saturate(dot(n, sun));
                col = lerp(col, edgeC * (0.42 * shine), saturate(f1 * f1 * 1.15) * (fam > 1.5 && fam < 2.5 ? 0.62 : 0.45));
                float alpha = solid;
                // Glass and Storm let what stands behind show through, stained; Void draws it inwards at its rim.
                if (_Seen > 0.5 && fam > 1.5 && fam < 2.5)
                {
                    float2 uv = GetNormalizedScreenSpaceUV(i.pos);
                    float3 pulled = SampleSceneColor(saturate(lerp(uv, i.mid.xy, 0.22 * bend + 0.05)));
                    col = lerp(col, pulled * float3(0.55, 0.40, 0.85), saturate(bend * 1.4) * 0.55);
                    alpha = 1.0;
                }
                // The hot core line along the axis, seen through the body where the eye looks straight in.
                float core = saturate(1.0 - i.k.y * 3.5) * nv;
                core *= core;
                col = lerp(col, hot * shine, core * 0.6);
                col = lerp(col, hot * shine, vein * (fam < 0.5 ? 0.9 : 0.6));
                // One hard glint of the sun or the moon on the facet that looks at it.
                float glint = pow(saturate(dot(reflect(-v, n), sun)), 36.0);
                col = lerp(col, hot * (1.2 * shine), saturate(glint * 0.85) * saturate(level));
                // Cut edges and the rim (rarity colour from Rare up).
                float3 rimC = lerp(edgeC, _Rim.rgb, _Rim.a);
                float rim = saturate(bend * f1 * f1 * 1.6);
                col = lerp(col, edgeC * shine, edge * 0.70);
                col = lerp(col, rimC * shine, rim * (front ? 0.8 : 0.2));
                // The hot front line while it is poured out, and the last flash of a piece before it goes out.
                float frontLine = saturate(1.0 - (_Grow - i.k.x) * 14.0) * step(_Grow, 0.999);
                col = lerp(col, hot * (1.25 * shine), frontLine);
                float go = i.k.z;
                col = lerp(col, rimC * shine, saturate(go * 2.0 - 0.9) * saturate(0.12 + edge + bend));
                alpha = saturate(alpha + edge + rim * 0.5 + vein * 0.5 + core * 0.3 + frontLine) * saturate((1.0 - go) * 3.0);
                col = MixFog(col, i.mid.z);
                return half4(min(max(col, 0.0), 12.0), alpha);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
