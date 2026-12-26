// Look Revamp hair: thin ribbons with one number per strand (tools/look/blender/hair.py). Two shifted bands of light run
// across the strands, roots lie in shade, and the old locks below are a dark filling (strand number 0).
Shader "NeonSyndicate/Look Hair"
{
    Properties
    {
        [MainTexture] _BaseMap("Painted colour", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        _EmissionColor("Emission", Color) = (0,0,0,1)
        _Shine("Shine", Range(0,2)) = 1
        _Tone("Own colour (w: use it, no picture)", Vector) = (1,1,1,0)
    }
    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    CBUFFER_START(UnityPerMaterial)
    float4 _BaseColor, _EmissionColor, _BaseMap_ST, _Tone;
    float _Shine;
    CBUFFER_END
    // A wide ribbon of a townsperson is many fine hairs: uv.x says how many, uv.y how far along. Close by, the gaps between
    // the hairs open towards the tip. The player's own strands (no tone of their own) stay whole.
    float LookFibre(float4 c, float2 uv, out float phase)
    {
        phase = (c.a * uv.x + frac(c.g * 37.31) + sin(uv.y * 95.0 + c.g * 61.0) * 0.16) * 6.2831853;
        return 0.5 + 0.5 * sin(phase);
    }
    void LookThin(float4 c, float2 uv)
    {
        // The filling below the strands (strand number 0) stays whole: no scalp lies behind it, one would see the sky through it.
        if (_Tone.w < 0.5 || c.g < 0.01) return;
        float phase, hair = LookFibre(c, uv, phase), ribbon = 1.0 / max(fwidth(c.a), 1e-4), wide = ribbon / max(uv.x, 1e-4);
        // A ribbon of a few hairs (beard, short crop, fringe) is no strip of paper: it parts into its hairs from a quarter of
        // its length on and ends in one long point.
        float fine = 1.0 - saturate(uv.x * 0.2 - 1.0);
        clip(hair - saturate(wide * 0.5 - 0.6) * (0.10 + lerp(0.55, 0.80, fine) * smoothstep(lerp(0.35, 0.15, fine), 1.0, c.r)) * saturate(uv.x - 1.5));
        // The end of a ribbon is never cut square: it parts into pointed locks, one for every three or four hairs. A lock
        // narrower than a pixel or two is left whole, so nothing flickers from further away.
        float locks = max(1.0, floor(uv.x / 3.5 + 0.5));
        float shift = locks < 1.5 ? 0.5 : frac(c.g * 17.3) + sin(uv.y * 23.0 + c.g * 40.0) * 0.10;
        float lock = 0.5 + 0.5 * cos((c.a * locks + shift) * 6.2831853), each = ribbon / locks;
        // Every lock ends at a length of its own (equal points in a row read as the teeth of a saw under a hat brim).
        float own = frac(sin(floor(c.a * locks + shift + 0.5) * 12.9898 + c.g * 78.233) * 43758.5453);
        float tip = smoothstep(lerp(0.50, 0.25, fine) - 0.22 * own, lerp(1.0, 0.74, own), c.r);
        tip = lerp(tip, sqrt(tip), fine) * (1.0 + 0.12 * step(0.35, own));
        // A wide ribbon also begins in points (its root is no square patch on the hair below), its long edges wander, and
        // from close by it is parted between its locks along its whole length.
        float wide2 = saturate(uv.x * 0.2 - 1.0), root = 1.0 - smoothstep(0.0, 0.10, c.r);
        float ends = max(tip * tip, root * root * wide2) * 0.96 * saturate(each * 0.5 - 0.6);
        clip(lock + 0.04 - ends - 0.13 * saturate(each * 0.25 - 1.0) * wide2);
        float wander = 0.5 + 0.5 * sin(uv.y * 210.0 + c.g * 77.0) * sin(uv.y * 57.0 + c.g * 31.0);
        clip(1.0 - abs(c.a - 0.5) * 2.0 - 0.24 * wander * wide2 * saturate(ribbon * 0.1 - 0.5));
    }
    // A hair thinner than a pixel flickers. A townsperson's fine ribbons (hair line, loose hairs, lashes) are drawn at least
    // a pixel and a quarter wide, turned to the eye, and the loose ones go one by one between five and ten metres.
    // w is 0 when the point is not drawn at all.
    float4 LookWiden(float3 ws, float3 dir, float3 n, float2 uv, float4 c)
    {
        if (_Tone.w < 0.5 || uv.x > 3.5) return float4(ws, 1);
        float3 eye = _WorldSpaceCameraPos - ws;
        float away = max(length(eye), 1e-4), onePixel = away * 2.0 / (_ScreenParams.y * max(abs(UNITY_MATRIX_P[1][1]), 1e-4));
        if (uv.x < 1.5 && away > 5.0 + 5.0 * frac(c.g * 7.7)) return float4(ws, 0);
        float lack = 0.62 * onePixel - uv.x * 0.00045;
        float3 side = cross(dir, eye / away);
        float len = length(side);
        if (lack <= 0.0 || len < 1e-3) return float4(ws, 1);
        side *= (dot(side, cross(dir, n)) < 0.0 ? -1.0 : 1.0) / len;
        return float4(ws + side * (c.a * 2.0 - 1.0) * lack, 1);
    }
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
            #define LOOK_BOUNCE (_Tone.w > 0.5 ? 0.6 : 0.45)
            #include "LookCommon.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            struct A { float4 p:POSITION; float3 n:NORMAL; float4 t:TANGENT; float2 uv:TEXCOORD0; float4 c:COLOR; };
            struct V { float4 pos:SV_POSITION; float3 ws:TEXCOORD0; float3 nw:TEXCOORD1; float3 tw:TEXCOORD2; float2 uv:TEXCOORD3; float4 c:COLOR; float fog:TEXCOORD4; };
            V Vert(A i)
            {
                V o;
                o.nw = TransformObjectToWorldNormal(i.n);
                o.tw = TransformObjectToWorldDir(i.t.xyz);
                float4 at = LookWiden(TransformObjectToWorld(i.p.xyz), o.tw, o.nw, i.uv, i.c);
                o.ws = at.xyz;
                o.pos = at.w > 0.5 ? TransformWorldToHClip(o.ws) : float4(2, 2, 2, 1);
                o.uv = i.uv;
                o.c = i.c;
                o.fog = ComputeFogFactor(o.pos.z);
                return o;
            }
            float Band(float3 dir, float3 h, float power) { float th = dot(dir, h); return pow(sqrt(saturate(1.0 - th * th)), power) * saturate(1.0 - 0.6 * abs(th)); }
            half4 Frag(V i):SV_Target
            {
                LookThin(i.c, i.uv);
                float id = i.c.g, along = i.c.r, ao = i.c.b, across = i.c.a, phase = 0;
                bool own = _Tone.w > 0.5;
                bool under = id < 0.01;
                float3 v = GetWorldSpaceNormalizeViewDir(i.ws), dir = normalize(i.tw), n = normalize(i.nw);
                n = normalize(n - dir * dot(n, dir) * 0.8);
                if (dot(n, v) < -0.15) n = -n;
                float3 side = normalize(cross(n, dir));
                float r1 = frac(id * 91.7), r2 = frac(id * 37.31 + 0.31), r3 = frac(id * 173.1 + 0.7);
                // The painted map gives root and tip their colour; every strand has a tone of its own.
                float3 col = own ? _Tone.rgb : SAMPLE_TEXTURE2D_BIAS(_BaseMap, sampler_BaseMap, i.uv, 3.0).rgb * _BaseColor.rgb;
                float grain = LookNLod(float3(i.uv * float2(41.0, 1.3), id * 7.0)).r;
                float hairs = under ? grain : 0.5 + 0.5 * sin((across * 2.0 + r2 + grain * 0.35) * 6.2831853);
                // Every hair of a townsperson's ribbon has a tone of its own once it is wide enough on the screen to be told apart.
                float seen = 0.0, one = 0.5;
                if (own)
                {
                    hairs = LookFibre(i.c, i.uv, phase);
                    seen = saturate(1.0 / max(fwidth(across) * max(i.uv.x, 1.0), 1e-4) - 0.5);
                    one = frac(sin(floor(phase / 6.2831853) * 12.9898 + id * 78.233) * 43758.5453);
                    // A wide ribbon is many hairs: it differs less from its neighbours than one hair does from the next.
                    float few = saturate(1.3 - i.uv.x * 0.05);
                    r2 *= few;
                    col *= (1.0 + (lerp(0.84, 1.14, r1) - 1.0) * few) * lerp(0.93, (0.74 + 0.38 * hairs) * (0.80 + 0.40 * one), seen);
                    // Short hair and beards have two or three tones, and black hair is never one sheet of black: every third
                    // ribbon of a few hairs is a dark brown that takes the light.
                    float fine = 1.0 - saturate(i.uv.x * 0.2 - 1.0), dark = 1.0 - smoothstep(0.03, 0.14, dot(_Tone.rgb, float3(0.3, 0.59, 0.11)));
                    col *= lerp(1.0, lerp(0.80, 1.30, r3 * r3), fine);
                    col += float3(0.050, 0.038, 0.028) * smoothstep(0.55, 0.95, r3) * dark * fine;
                    // The edges of a ribbon turn away and lie in the shade of the next one.
                    col *= 1.0 - 0.10 * pow(abs(across - 0.5) * 2.0, 3.0) * saturate(i.uv.x - 1.5);
                }
                else col *= lerp(0.66, 1.30, r1) * (0.78 + 0.40 * hairs);
                col = lerp(col, col * float3(1.10, 0.97, 0.82), r2 * 0.7);
                // Roots lie deep and dark; the ends have seen more sun.
                if (own) col *= lerp(0.70, 1.0, smoothstep(0.0, 0.16, along)) * lerp(1.0, float3(1.16, 1.10, 1.0), smoothstep(0.55, 1.0, along));
                else col *= lerp(0.62, 1.0, saturate(along * 3.5 + 0.12));
                if (under) col *= 0.60;
                // Sun-warmed brown rather than copper.
                col = lerp(dot(col, float3(0.30, 0.59, 0.11)).xxx * float3(1.06, 0.98, 0.88), col, own ? 1.0 : 0.52) * 0.92;
                float wet = _LookWeather.x * (1.0 - _LookInside);
                col *= lerp(1.0, 0.6, wet);
                n = normalize(n + side * (own ? cos(phase) * 0.55 + (across - 0.5) * 0.5 : (across - 0.5) * 1.1));
                float shade = lerp(0.42, 1.0, ao);
                LookSurfaceData s = (LookSurfaceData)0;
                s.col = saturate(col * shade);
                s.n = n;
                s.smooth = lerp(0.22, 0.45, wet);
                s.metal = 0;
                s.ao = saturate(ao * 1.05);
                s.height = 0.5;
                // Two bands of light, one pushed towards the root and one towards the tip, each hair a little off its neighbours.
                float sway = own ? (one - 0.5) * seen : 0.0;
                float3 d1 = normalize(dir + n * (-0.09 + (r3 - 0.5) * 0.20 + sway * 0.16)), d2 = normalize(dir + n * (0.13 + (r1 - 0.5) * 0.24 + sway * 0.22));
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.ws));
                float3 h = normalize(sun.direction + v);
                float face = saturate(dot(n, sun.direction) * 0.7 + 0.35);
                float3 light = sun.color * sun.shadowAttenuation * face * ao;
                // Both highlights carry the colour of the hair (a white one turned it silver in the moonlight), and the moon asks for less.
                float3 extra = light * (Band(d1, h, own ? 80.0 : 110.0) * ((own ? 0.045 : 0.018) + s.col * (own ? 0.55 : 0.40)) * (0.4 + r2) + Band(d2, h, own ? 20.0 : 26.0) * s.col * (own ? 0.85 : 0.50)) * _Shine * (under ? 0.25 : 1.0) * lerp(1.0, 0.45, _LookWeather.y);
                // Light through the loose outer strands, and the sky along the rim.
                float ndv = saturate(dot(n, v)), back = pow(saturate(dot(-v, sun.direction)), 5.0);
                extra += s.col * sun.color * sun.shadowAttenuation * back * 0.5 * (under ? 0.0 : 1.0);
                extra += s.col * SampleSH(n) * pow(1.0 - ndv, 3.0) * 0.7 * ao;
                s.emission = extra + _EmissionColor.rgb;
                if (own)
                {
                    // A ribbon stands off the skin at an angle, but the hair it stands for lies on it: it takes the light of the skin
                    // below. White and grey hair lets light through, so its roots never sink into black.
                    float pale = smoothstep(0.10, 0.30, dot(_Tone.rgb, float3(0.3, 0.59, 0.11)));
                    s.n = normalize(normalize(i.nw) * 1.6 + n * 0.4);
                    s.ao = lerp(s.ao, max(s.ao, 0.92), pale);
                    s.col = lerp(max(s.col, float3(0.024, 0.021, 0.019) * (0.55 + 0.9 * hairs)), saturate(col * lerp(0.95, 1.05, ao)), pale);
                }
                return LookLight(s, i.ws, i.pos, i.fog);
            }
            ENDHLSL
        }
        Pass
        {
            // Only the filling casts a shadow: single strands are finer than the shadow map can draw.
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition;
            struct A { float4 p:POSITION; float3 n:NORMAL; float4 c:COLOR; };
            float4 Vert(A i):SV_POSITION
            {
                if (i.c.g > 0.01) return float4(2, 2, 2, 1);
                float3 ws = TransformObjectToWorld(i.p.xyz), n = TransformObjectToWorldNormal(i.n);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 l = normalize(_LightPosition - ws);
                #else
                float3 l = _LightDirection;
                #endif
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(ws, n, l)));
            }
            half4 Frag():SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            struct A { float4 p:POSITION; float3 n:NORMAL; float4 t:TANGENT; float2 uv:TEXCOORD0; float4 c:COLOR; };
            struct V { float4 p:SV_POSITION; float3 n:TEXCOORD0; float2 uv:TEXCOORD1; float4 c:COLOR; };
            V Vert(A i)
            {
                V o;
                o.n = TransformObjectToWorldNormal(i.n);
                float4 at = LookWiden(TransformObjectToWorld(i.p.xyz), TransformObjectToWorldDir(i.t.xyz), o.n, i.uv, i.c);
                o.p = at.w > 0.5 ? TransformWorldToHClip(at.xyz) : float4(2, 2, 2, 1);
                o.uv = i.uv;
                o.c = i.c;
                return o;
            }
            half4 Frag(V i):SV_Target { LookThin(i.c, i.uv); return i.p.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            struct A { float4 p:POSITION; float3 n:NORMAL; float4 t:TANGENT; float2 uv:TEXCOORD0; float4 c:COLOR; };
            struct V { float4 p:SV_POSITION; float3 n:TEXCOORD0; float2 uv:TEXCOORD1; float4 c:COLOR; };
            V Vert(A i)
            {
                V o;
                o.n = TransformObjectToWorldNormal(i.n);
                float4 at = LookWiden(TransformObjectToWorld(i.p.xyz), TransformObjectToWorldDir(i.t.xyz), o.n, i.uv, i.c);
                o.p = at.w > 0.5 ? TransformWorldToHClip(at.xyz) : float4(2, 2, 2, 1);
                o.uv = i.uv;
                o.c = i.c;
                return o;
            }
            half4 Frag(V i, bool front:SV_IsFrontFace):SV_Target { LookThin(i.c, i.uv); return half4(normalize(i.n) * (front ? 1 : -1), 0); }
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
