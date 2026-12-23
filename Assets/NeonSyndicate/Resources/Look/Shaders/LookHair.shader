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
        if (_Tone.w < 0.5) return;
        float phase, hair = LookFibre(c, uv, phase), wide = 1.0 / max(fwidth(c.a) * uv.x, 1e-4);
        clip(hair - saturate(wide * 0.5 - 0.6) * (0.10 + 0.55 * smoothstep(0.35, 1.0, c.r)) * saturate(uv.x - 1.5));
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
            #define LOOK_BOUNCE 0.45
            #include "LookCommon.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            struct A { float4 p:POSITION; float3 n:NORMAL; float4 t:TANGENT; float2 uv:TEXCOORD0; float4 c:COLOR; };
            struct V { float4 pos:SV_POSITION; float3 ws:TEXCOORD0; float3 nw:TEXCOORD1; float3 tw:TEXCOORD2; float2 uv:TEXCOORD3; float4 c:COLOR; float fog:TEXCOORD4; };
            V Vert(A i)
            {
                V o;
                o.ws = TransformObjectToWorld(i.p.xyz);
                o.pos = TransformWorldToHClip(o.ws);
                o.nw = TransformObjectToWorldNormal(i.n);
                o.tw = TransformObjectToWorldDir(i.t.xyz);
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
                if (own) hairs = LookFibre(i.c, i.uv, phase);
                col *= lerp(0.66, 1.30, r1) * (own ? 0.62 + 0.62 * hairs : 0.78 + 0.40 * hairs);
                col = lerp(col, col * float3(1.10, 0.97, 0.82), r2 * 0.7);
                col *= lerp(0.62, 1.0, saturate(along * 3.5 + 0.12));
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
                float3 d1 = normalize(dir + n * (-0.09 + (r3 - 0.5) * 0.20)), d2 = normalize(dir + n * (0.13 + (r1 - 0.5) * 0.24));
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.ws));
                float3 h = normalize(sun.direction + v);
                float face = saturate(dot(n, sun.direction) * 0.7 + 0.35);
                float3 light = sun.color * sun.shadowAttenuation * face * ao;
                // Both highlights carry the colour of the hair (a white one turned it silver in the moonlight), and the moon asks for less.
                float3 extra = light * (Band(d1, h, 110.0) * (0.018 + s.col * 0.40) * (0.4 + r2) + Band(d2, h, 26.0) * s.col * 0.50) * _Shine * (under ? 0.25 : 1.0) * lerp(1.0, 0.45, _LookWeather.y);
                // Light through the loose outer strands, and the sky along the rim.
                float ndv = saturate(dot(n, v)), back = pow(saturate(dot(-v, sun.direction)), 5.0);
                extra += s.col * sun.color * sun.shadowAttenuation * back * 0.5 * (under ? 0.0 : 1.0);
                extra += s.col * SampleSH(n) * pow(1.0 - ndv, 3.0) * 0.7 * ao;
                s.emission = extra + _EmissionColor.rgb;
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
            struct A { float4 p:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; float4 c:COLOR; };
            struct V { float4 p:SV_POSITION; float3 n:TEXCOORD0; float2 uv:TEXCOORD1; float4 c:COLOR; };
            V Vert(A i) { V o; o.p = TransformObjectToHClip(i.p.xyz); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; o.c = i.c; return o; }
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
            struct A { float4 p:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; float4 c:COLOR; };
            struct V { float4 p:SV_POSITION; float3 n:TEXCOORD0; float2 uv:TEXCOORD1; float4 c:COLOR; };
            V Vert(A i) { V o; o.p = TransformObjectToHClip(i.p.xyz); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; o.c = i.c; return o; }
            half4 Frag(V i, bool front:SV_IsFrontFace):SV_Target { LookThin(i.c, i.uv); return half4(normalize(i.n) * (front ? 1 : -1), 0); }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
