// Look Revamp: living skin. The painted map stays; on top come pores, light that travels a little way through the skin and
// leaves it red past the edge of the shade, the soft bounce of ground and clothes on a shaded face, and a skin sheen.
// Heads carry more in their vertex colours (tools/look/blender/faces.py): r open sky, g eye, b 1 on the lips and about a
// third where skin shines (brow, nose ridge, cheek bone), a the soft shade under brow, nose, lip and chin. A head made before
// that (a = 1) is drawn as it always was, except that the lid now shades the eye and the eye holds a glint.
Shader "NeonSyndicate/Look Skin"
{
    Properties
    {
        _BaseMap("Skin", 2D) = "white" {}
        [Normal] _BumpMap("Normal", 2D) = "bump" {}
        [Normal] _PoreN("Pores", 2D) = "bump" {}
        _BaseColor("Tint", Color) = (1,1,1,1)
        _EmissionColor("Glow", Color) = (0,0,0,0)
        _BumpScale("Normal strength", Float) = 1
        _Pores("Pore repeats over the map", Float) = 26
        _Lift("Lift", Float) = 1.22
        _Smoothness("Sheen", Float) = 0.46
        _Tone("Own tone (w: use it and forget the tint)", Vector) = (1,1,1,0)
        _Face("Made as a face: vertex colours carry shade and eyes", Float) = 0
    }
    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST, _BaseColor, _EmissionColor, _Tone;
    float _BumpScale, _Pores, _Lift, _Smoothness, _Face;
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
            #define LOOK_BOUNCE 0.6
            #include "LookCommon.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_PoreN); SAMPLER(sampler_PoreN);
            struct A { float4 p:POSITION; float3 n:NORMAL; float4 t:TANGENT; float2 uv:TEXCOORD0; float4 c:COLOR; };
            struct V { float4 pos:SV_POSITION; float3 ws:TEXCOORD0; float3 nw:TEXCOORD1; float4 tw:TEXCOORD2; float2 uv:TEXCOORD3; float fog:TEXCOORD4; float4 c:COLOR; };
            V Vert(A i)
            {
                V o;
                o.ws = TransformObjectToWorld(i.p.xyz);
                o.pos = TransformWorldToHClip(o.ws);
                o.nw = TransformObjectToWorldNormal(i.n);
                o.tw = float4(TransformObjectToWorldDir(i.t.xyz), i.t.w * GetOddNegativeScale());
                o.uv = i.uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
                o.c = _Face > 0.5 ? i.c : float4(1, 0, 0, 1);
                o.fog = ComputeFogFactor(o.pos.z);
                return o;
            }
            // The sharp layer of a face: it is counted, not painted, so it stays crisp however small the face picture is.
            float SkinDot(float2 p)
            {
                p = frac(p * float2(0.1031, 0.1030));
                p += dot(p, p.yx + 33.33);
                return frac((p.x + p.y) * p.y);
            }
            float SkinGrain(float2 p)
            {
                float2 c = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(SkinDot(c), SkinDot(c + float2(1, 0)), f.x), lerp(SkinDot(c + float2(0, 1)), SkinDot(c + float2(1, 1)), f.x), f.y);
            }
            half4 Frag(V i):SV_Target
            {
                float3 base = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * lerp(_BaseColor.rgb, 1.0, _Tone.w) * _Tone.rgb;
                float eye = i.c.g, shade = i.c.r;
                float made = step(i.c.a, 0.985) * step(0.5, _Face), form = lerp(1.0, saturate(i.c.a / 0.97), made);
                float lip = smoothstep(0.55, 0.90, i.c.b) * (1.0 - eye) * made;
                float oil = saturate(i.c.b / 0.35) * (1.0 - smoothstep(0.38, 0.52, i.c.b)) * made;
                // The ball of the eye itself (the brass of a pair of glasses has g 0.7).
                float ball = smoothstep(0.85, 1.0, eye);
                // The new heads are photographed skin: a calmer, darker read keeps them from shining out of the street in the sun.
                float light0 = dot(base, float3(0.3, 0.6, 0.1));
                float3 calm = lerp(light0.xxx, base, 0.88) * lerp(lerp(0.70, 0.56, saturate((light0 - 0.30) * 2.4)), 0.92, eye);
                // The older bodies' necks and hands: less orange, so they belong to the head above them.
                float3 plain = lerp(light0.xxx, base, 0.72) * float3(0.86, 0.88, 0.90);
                base = lerp(plain, calm, _Tone.w);
                // The lid lays its shade on the ball: up there the white is never white.
                // A narrow or dark eye must never close to one black hole: the shade takes two fifths at most. The picture tells
                // white from iris: the white is lifted to a warm grey, a dark iris to a brown that can be read, and the pupil
                // (black in the picture) stays black.
                float eyeLum = dot(base, float3(0.3, 0.6, 0.1));
                float lidShade = lerp(0.60, 1.0, smoothstep(0.04, 0.50, shade));
                float irisLift = lerp(lerp(1.0, 1.55, smoothstep(0.008, 0.03, eyeLum)), 1.22, smoothstep(0.06, 0.16, eyeLum));
                base *= lerp(1.0, lidShade * irisLift * float3(1.0, 0.95, 0.91), ball);
                float3 n = normalize(i.nw), t = normalize(i.tw.xyz + float3(1e-5, 0, 0)), b = cross(n, t) * i.tw.w;
                float3 nt = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv), _BumpScale);
                float near = saturate(1.6 - length(i.ws - _WorldSpaceCameraPos) * 0.22);
                float3 pore = UnpackNormalScale(SAMPLE_TEXTURE2D(_PoreN, sampler_PoreN, i.uv * _Pores), 0.38 * near);
                pore.xy *= (1.0 - eye) * (1.0 - 0.6 * lip);
                // Within arm's length a face shows its grain: cells of skin a millimetre wide, pores inside them, short fine lines
                // and the furrows of the lips. Each layer goes before it would be smaller than a point of the screen.
                float close = saturate(1.9 - length(i.ws - _WorldSpaceCameraPos) * 0.9) * step(0.5, _Face) * (1.0 - eye);
                float2 cell = i.uv * 420.0, dot2 = i.uv * 1100.0, furrow = float2(i.uv.x * 1500.0, i.uv.y * 90.0);
                float seen1 = saturate(1.3 - fwidth(cell.x) * 0.8) * close, seen2 = saturate(1.3 - fwidth(dot2.x) * 0.8) * close;
                float g0 = SkinGrain(cell), g1 = SkinGrain(dot2), f0 = SkinGrain(furrow);
                float2 lean = float2(SkinGrain(cell + float2(0.35, 0)) - g0, SkinGrain(cell + float2(0, 0.35)) - g0) * 0.32 * seen1 * (1.0 - 0.6 * lip);
                lean.x += (SkinGrain(furrow + float2(0.4, 0)) - f0) * 0.45 * lip * seen2;
                float lines = smoothstep(0.60, 0.80, SkinGrain(float2(i.uv.x * 160.0, i.uv.y * 1300.0))) * (1.0 - lip);
                base *= (1.0 + (g0 - 0.5) * 0.15 * seen1 + (g1 - 0.5) * 0.12 * seen2) * (1.0 - 0.05 * lines * seen2) * (1.0 - 0.14 * smoothstep(0.55, 0.75, f0) * lip * seen2);
                // No face is one tone from brow to chin: blotches some millimetres wide, the darker ones a little redder, show
                // at talking distance and are gone before four metres.
                float blotch = SkinGrain(i.uv * 46.0) * 0.6 + SkinGrain(i.uv * 113.0) * 0.4;
                float talk = saturate(2.6 - length(i.ws - _WorldSpaceCameraPos) * 0.7) * made * (1.0 - eye) * (1.0 - lip);
                base *= lerp(1.0, (1.0 + (blotch - 0.5) * 0.13) * lerp(float3(1.0, 1.0, 1.0), float3(1.03, 0.94, 0.92), 1.0 - smoothstep(0.20, 0.50, blotch)), talk);
                pore.xy += lean;
                nt = normalize(float3(nt.xy + pore.xy, nt.z));
                if (_Face > 0.5)
                {
                    // The picture carries wrinkles, lip lines and brows: its light and dark become a fine relief.
                    float3 k = float3(0.3, 0.6, 0.1);
                    float h = dot(base, k), hx = dot(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv + float2(0.0012, 0)).rgb * _Tone.rgb, k), hy = dot(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv + float2(0, 0.0012)).rgb * _Tone.rgb, k);
                    nt = normalize(float3(nt.xy - clamp(float2(hx - h, hy - h) / max(h, 0.04), -0.6, 0.6) * 0.8 * near * (1.0 - eye), nt.z));
                }
                float3 nn = normalize(t * nt.x + b * nt.y + n * nt.z), v = GetWorldSpaceNormalizeViewDir(i.ws);
                float wet = _LookWeather.x * (1.0 - _LookInside), ndv = saturate(dot(nn, v));
                LookSurfaceData s = (LookSurfaceData)0;
                // Dark painted maps lose their shape in shade: lift the low end, keep the light end.
                float lum = dot(base, float3(0.3, 0.6, 0.1));
                s.col = saturate(base * lerp(lerp(_Lift * 1.28, 1.0, saturate(lum * 2.6)), 0.92, eye));
                s.n = nn;
                // Lips are moist and the brow, the ridge of the nose and the cheek bones shine a little; the rest of a face is duller
                // than the skin of a hand or an arm and takes less of the sky along its rim, so no face looks dipped in wax.
                float face = step(0.5, _Face);
                s.smooth = saturate(_Smoothness - 0.14 * face + 0.10 * (1.0 - ndv) * (1.0 - face) + 0.24 * wet - (pore.x + pore.y) * 0.25 + 0.15 * lip + 0.22 * oil);
                s.smooth = lerp(s.smooth, 0.93, eye);
                // The shade of brow, nose and chin is soft, and no brim or hood may take a face away: it never falls below half.
                s.ao = shade * lerp(0.55, 1.0, form);
                s.ao = lerp(s.ao, max(s.ao, 0.5), face);
                s.ao = lerp(s.ao, max(s.ao, 0.82), ball);
                s.height = 0.5;
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.ws));
                float nl = dot(normalize(lerp(nn, n, 0.6)), sun.direction), wrap = saturate((nl + 0.5) / 1.5);
                float bleed = max(0.0, wrap * wrap - saturate(nl));
                float3 through = float3(0.95, 0.34, 0.20) * (0.35 + s.col);
                float3 extra = s.col * through * sun.color * bleed * lerp(0.45, 1.0, sun.shadowAttenuation) * 1.15;
                // Ears and the sides of the nose glow when the sun stands behind them.
                extra += s.col * through * sun.color * pow(saturate(dot(v, -normalize(sun.direction + n * 0.35))), 5.0) * pow(1.0 - ndv, 2.0) * 0.8;
                // What the paving and a light coat throw back into a shaded face.
                float3 ground = SampleSH(float3(0, 1, 0)) * float3(0.62, 0.56, 0.48);
                extra += s.col * ground * (0.34 + 0.30 * saturate(dot(nn, normalize(v + float3(0, -0.25, 0)))));
                extra += (s.col * 0.8 + 0.03) * SampleSH(nn) * pow(1.0 - ndv, 3.0) * lerp(0.9, 0.45, face);
                // The fill light of ground and sky does not reach under brow, nose, lip and chin.
                extra *= lerp(0.62, 1.0, form);
                // Under a brim or a hood the light of the ground and of the sky still finds the face.
                extra += s.col * (sun.color * 0.10 + SampleSH(float3(0, 1, 0)) * 0.35) * (1.0 - sun.shadowAttenuation) * face * saturate(sun.direction.y * 3.0 + 0.2);
                // A wet eye always holds one small bright point: the sky, seen a little above and beside the line of sight.
                float3 across = normalize(cross(float3(0, 1, 0), v) + float3(1e-4, 0, 0));
                float aim = saturate(dot(n, normalize(v + float3(0, 0.26, 0) + across * 0.20)));
                float3 day = sun.color * (0.25 + 0.75 * sun.shadowAttenuation) * saturate(sun.direction.y * 4.0 + 0.3) + SampleSH(float3(0, 1, 0)) * 1.5;
                float3 glint = day * (pow(aim, 520.0) + 0.025 * pow(aim, 30.0)) * ball * smoothstep(0.06, 0.30, shade) * 0.9;
                // The thin wet line where the ball meets the lower lid; at night the wide open eye of the picture gets less of both.
                float wetLow = smoothstep(0.05, 0.15, shade) * (1.0 - smoothstep(0.15, 0.32, shade)) * smoothstep(0.12, 0.38, v.y - n.y);
                glint = (glint + day * 0.07 * wetLow * ball) * LookEyeDim(0.8);
                s.emission = extra * lerp(1.0, 0.35, eye) * lerp(lerp(0.35, 0.60, face), 1.0, shade) + glint + _EmissionColor.rgb;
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
