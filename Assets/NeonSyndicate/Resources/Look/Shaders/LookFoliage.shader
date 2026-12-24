// Look Revamp leaves and grass: two-sided, light shines through from behind, wind moves the tips, colour drifts between
// plants. Works with a cutout picture (cards) or on plain leaf geometry (no picture).
Shader "NeonSyndicate/Look Foliage"
{
    Properties
    {
        [MainTexture] _BaseMap("Leaf picture (alpha cut)", 2D) = "white" {}
        [Normal] _BumpMap("Normal", 2D) = "bump" {}
        // Older code asks every material for these maps and refuses its art without them; they are carried, not drawn.
        [HideInInspector] _MetallicGlossMap("Packed map of older materials", 2D) = "white" {}
        [HideInInspector] _DetailAlbedoMap("Detail of older materials", 2D) = "grey" {}
        [HideInInspector] _DetailNormalMap("Detail normal of older materials", 2D) = "bump" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        _ThroughColor("Light through the leaf", Color) = (0.55,0.75,0.2,1)
        _Cutoff("Cutoff", Range(0,1)) = 0.4
        _Smoothness("Smoothness", Range(0,1)) = 0.25
        _BumpScale("Bump", Range(0,2)) = 0.8
        _Wind("Wind", Range(0,1)) = 0.25
        _Vary("Colour drift", Range(0,1)) = 0.6
        _VColor("Vertex colour", Range(0,1)) = 0
        _Snow("Snow", Range(0,2)) = 0.9
        _EmissionColor("Emission", Color) = (0,0,0,1)
        _Kit("Blender plant (baked shade, colour drift and wind weight)", Float) = 0
        _DryColor("Dry colour", Color) = (0.6,0.5,0.28,1)
        _Dry("Share of dry blades", Range(0,1)) = 0
    }
    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST, _BaseColor, _ThroughColor, _EmissionColor, _DryColor;
    float _Cutoff, _Smoothness, _BumpScale, _Wind, _Vary, _VColor, _Snow, _Kit, _Dry;
    CBUFFER_END
    TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
    float4 _LookWeather;
    float4 _LookHero;       // his chest while the picture follows him, w 1; w 0 in cutscenes, first person and photos
    // Leaves between the camera and the hero open like a curtain, in a fine grain that the smoothing of the picture closes.
    void LookCurtain(float3 ws, float2 pixel)
    {
        if (_LookHero.w < 0.5) return;
        float3 way = _LookHero.xyz - _WorldSpaceCameraPos, p = ws - _WorldSpaceCameraPos;
        float far = max(length(way), 0.5);
        float along = clamp(dot(p, way) / far, 0.0, max(far - 1.2, 0.0));
        float off = length(p - way / far * along) / (0.75 + 0.55 * along / far);
        float gone = 1.0 - smoothstep(0.75, 1.6, off);
        clip(1.0 - gone * 0.98 - frac(52.9829189 * frac(dot(floor(pixel), float2(0.06711056, 0.00583715)))));
    }
    float3 LookSway(float3 ws, float3 os, float weight)
    {
        float high = os.y * length(UNITY_MATRIX_M._m01_m11_m21);
        float h = (_Kit > 0.5 ? weight : saturate(high * 0.35)) * _Wind;
        float t = _LookWeather.w;
        float a = sin(t * 1.3 + ws.x * 0.35 + ws.z * 0.27) + 0.5 * sin(t * 2.9 + ws.x * 1.3 + ws.y * 1.1);
        float b = cos(t * 1.1 + ws.z * 0.31 - ws.x * 0.21) + 0.5 * cos(t * 3.3 + ws.z * 1.7);
        return ws + float3(a, -abs(a) * 0.15, b) * 0.055 * h;
    }
    ENDHLSL
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull Off
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            AlphaToMask On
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
            #pragma multi_compile_instancing
            #define NS_LOOK_WEATHER_DECLARED
            #include "LookCommon.hlsl"
            TEXTURE2D(_BumpMap);
            struct A { float4 p:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; float4 c:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos:SV_POSITION; float3 ws:TEXCOORD0; float3 nw:TEXCOORD1; float2 uv:TEXCOORD3; float4 region:TEXCOORD4; float fog:TEXCOORD5; float3 vary:TEXCOORD6; float4 c:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            V Vert(A i)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_TRANSFER_INSTANCE_ID(i, o);
                o.ws = LookSway(TransformObjectToWorld(i.p.xyz), i.p.xyz, i.c.a);
                o.pos = TransformWorldToHClip(o.ws);
                o.nw = TransformObjectToWorldNormal(i.n);
                o.uv = i.uv;
                o.region = LookRegionAt(o.ws);
                o.fog = ComputeFogFactor(o.pos.z);
                float4 n = LookNLod(o.ws / 37.0), m = LookNLod(o.ws / 6.0);
                o.vary = float3(n.r, m.g, n.b);
                o.c = i.c;
                return o;
            }
            half4 Frag(V i, bool front:SV_IsFrontFace):SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                float a = saturate((t.a - _Cutoff) / max(fwidth(t.a), 0.0001) + 0.5);
                clip(t.a - _Cutoff);
                LookCurtain(i.ws, i.pos.xy);
                bool kit = _Kit > 0.5;
                // Kit leaves already carry the round normal of their whole plant, so the back of a leaf keeps it.
                float side = front || kit ? 1.0 : -1.0, shade = kit ? i.c.r : 1.0;
                float3 ng = normalize(i.nw) * side;
                float3 b = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BaseMap, i.uv), _BumpScale);
                float3 n = LookUvNormal(b, ng, i.ws, i.uv);
                float3 col = t.rgb * _BaseColor.rgb * lerp(float3(1, 1, 1), i.c.rgb, _VColor);
                col *= 1.0 + i.vary.x * 0.28 * _Vary + i.vary.y * 0.20 * _Vary;
                col = lerp(col, col * float3(1.35, 1.08, 0.62), saturate(i.vary.z * 0.7 + 0.1) * _Vary * 0.7);
                UNITY_BRANCH if (kit)
                {
                    float own = frac(i.c.b * 5.3 + LookHash(UNITY_MATRIX_M._m03_m23 * 0.37));
                    float dry = saturate((own * 0.75 + i.vary.x * 0.45 + i.vary.z * 0.35 + 0.28 + i.region.b * 0.35 - i.region.r * 0.18) - 1.0 + _Dry * 1.25) * 2.4;
                    col = lerp(col, _DryColor.rgb * (0.75 + 0.5 * i.c.b), saturate(dry) * step(0.001, _Dry));
                    col *= (0.82 + 0.36 * own) * lerp(0.45, 1.0, shade);
                }
                float3 through = _ThroughColor.rgb * dot(col, 0.5) * 1.6 * shade;
                float sn = saturate(_Snow * i.region.g * smoothstep(0.25, 0.7, i.nw.y * side + i.vary.y * 0.3));
                col = lerp(col, float3(0.80, 0.85, 0.92), sn);
                through *= 1.0 - sn;
                InputData d = (InputData)0;
                d.positionWS = i.ws;
                d.positionCS = i.pos;
                d.normalWS = n;
                d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.ws);
                d.shadowCoord = TransformWorldToShadowCoord(i.ws);
                d.fogCoord = InitializeInputDataFog(float4(i.ws, 1), i.fog);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.pos);
                d.shadowMask = half4(1, 1, 1, 1);
                d.bakedGI = SampleSH(lerp(n, float3(0, 1, 0), 0.35));
                SurfaceData f = (SurfaceData)0;
                f.albedo = saturate(col);
                f.smoothness = _Smoothness;
                f.occlusion = lerp(0.25, 1.0, shade);
                f.alpha = 1;
                f.normalTS = half3(0, 0, 1);
                f.emission = _EmissionColor.rgb;
                half4 c = UniversalFragmentPBR(d, f);
                Light sun = GetMainLight(d.shadowCoord);
                float back = saturate(dot(-n, sun.direction)) * 0.65 + pow(saturate(dot(d.viewDirectionWS, -sun.direction)), 5.0) * 0.8;
                c.rgb += through * sun.color * sun.shadowAttenuation * back;
                c.rgb += through * SampleSH(-n) * 0.35;
                c.rgb = LookFog(c.rgb, i.ws, d.fogCoord);
                return half4(c.rgb, a);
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
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct A { float4 p:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; float4 c:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p:SV_POSITION; float2 uv:TEXCOORD0; };
            V Vert(A i)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(i);
                float3 ws = LookSway(TransformObjectToWorld(i.p.xyz), i.p.xyz, i.c.a);
                o.p = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(ws, TransformObjectToWorldNormal(i.n), _LightDirection)));
                o.uv = i.uv;
                return o;
            }
            half4 Frag(V i):SV_Target { clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - _Cutoff); return 0; }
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
            #pragma multi_compile_instancing
            struct A { float4 p:POSITION; float2 uv:TEXCOORD0; float4 c:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p:SV_POSITION; float2 uv:TEXCOORD0; float3 ws:TEXCOORD1; };
            V Vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); o.ws = LookSway(TransformObjectToWorld(i.p.xyz), i.p.xyz, i.c.a); o.p = TransformWorldToHClip(o.ws); o.uv = i.uv; return o; }
            half4 Frag(V i):SV_Target { clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - _Cutoff); LookCurtain(i.ws, i.p.xy); return i.p.z; }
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
            #pragma multi_compile_instancing
            struct A { float4 p:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; float4 c:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p:SV_POSITION; float3 n:TEXCOORD0; float2 uv:TEXCOORD1; float3 ws:TEXCOORD2; };
            V Vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); o.ws = LookSway(TransformObjectToWorld(i.p.xyz), i.p.xyz, i.c.a); o.p = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; return o; }
            half4 Frag(V i, bool front:SV_IsFrontFace):SV_Target { clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - _Cutoff); LookCurtain(i.ws, i.p.xy); return half4(normalize(i.n) * (front ? 1 : -1), 0); }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
