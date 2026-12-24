// Look Revamp: a thin skin of another ground (red earth, sand, dry turf, snow) laid over the ground below it. It is blended,
// not cut: the edge follows the height of the scan and a broad noise, so earth runs out between stones and grass instead of
// ending in a straight line. The first mesh coordinate says how far inside a corner lies: 1 in the middle, 0 at the rim.
// The names of the properties are those of Look Surface, so a material of that shader can be switched to this one.
Shader "NeonSyndicate/Look Patch"
{
    Properties
    {
        [MainTexture] _BaseMap("Colour", 2D) = "white" {}
        [Normal] _BumpMap("Normal", 2D) = "bump" {}
        _MaskMap("Mask (AO, roughness, height)", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        _Tile("Metres per tile", Float) = 2
        _BumpScale("Bump", Range(0,3)) = 1
        _Desat("Desaturate the scan", Range(0,1)) = 0
        _Smoothness("Smoothness", Range(0,1.5)) = 0.8
        _SmoothAdd("Smoothness added", Range(-1,1)) = 0
        _Macro("Macro variation", Range(0,2)) = 1
        _Grime("Grime", Range(0,1)) = 0.5
        _Moss("Moss", Range(0,2)) = 0.5
        _Dust("Dust", Range(0,2)) = 1
        _Snow("Snow", Range(0,2)) = 1
        _Wet("Rain", Range(0,1)) = 0.7
        _Puddle("Puddles", Range(0,1)) = 0
    }
    SubShader
    {
        // In the opaque part of the picture, after the solid ground: the haze then lies over both alike.
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest+40" "IgnoreProjector"="True" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, Zero One
            ZWrite Off
            Offset -1, -1
            Cull Back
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST, _BaseColor;
            float _Tile, _BumpScale, _Desat, _Smoothness, _SmoothAdd, _Macro, _Grime, _Moss, _Dust, _Snow, _Wet, _Puddle;
            CBUFFER_END
            #include "LookCommon.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); TEXTURE2D(_MaskMap);
            struct A { float4 p:POSITION; float2 uv:TEXCOORD0; };
            struct V { float4 pos:SV_POSITION; float3 ws:TEXCOORD0; float2 uv:TEXCOORD1; float4 region:TEXCOORD2; float fog:TEXCOORD3; };
            V Vert(A i)
            {
                V o;
                o.ws = TransformObjectToWorld(i.p.xyz);
                o.pos = TransformWorldToHClip(o.ws);
                o.uv = i.uv;
                o.region = LookRegionAt(o.ws);
                o.fog = ComputeFogFactor(o.pos.z);
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                float4 wide = LookN(float3(i.ws.xz * 0.045, 0.21 + i.uv.y)), fine = LookN(float3(i.ws.xz * 0.21, 0.63 + i.uv.y));
                float3 c, t, m;
                LookPlane(TEXTURE2D_ARGS(_BaseMap, sampler_BaseMap), _BumpMap, _MaskMap, i.ws.xz / _Tile, _BumpScale, true, wide.g, c, t, m);
                // Tongues from the broad noise, crumbs from the fine one, and the scan itself decides grain by grain.
                float lie = i.uv.x * 2.4 - 0.62 + wide.r * 0.42 + wide.a * 0.16 + fine.g * 0.24 + (m.b - 0.5) * 0.55;
                float a = smoothstep(0.0, 0.42, lie) * smoothstep(0.0, 0.10, i.uv.x);
                clip(a - 0.004);
                LookSurfaceData s;
                s.col = lerp(c, dot(c, float3(0.3, 0.6, 0.1)).xxx, _Desat) * _BaseColor.rgb;
                // Where it thins out it lies in the joints: a little darker and flatter than in the middle.
                s.col *= lerp(0.80, 1.0, a);
                s.n = normalize(float3(t.x, t.z, t.y));
                s.ao = m.r;
                s.smooth = (1.0 - m.g) * _Smoothness + _SmoothAdd;
                s.metal = 0.0;
                s.height = m.b;
                s.emission = 0.0;
                LookWear w;
                w.macro = _Macro; w.grime = _Grime; w.moss = _Moss; w.dust = _Dust; w.snow = _Snow; w.wet = _Wet; w.puddle = _Puddle;
                LookWeathering(s, w, i.ws, float3(0, 1, 0), i.region);
                return half4(LookLight(s, i.ws, i.pos, i.fog).rgb, a);
            }
            ENDHLSL
        }
    }
}
