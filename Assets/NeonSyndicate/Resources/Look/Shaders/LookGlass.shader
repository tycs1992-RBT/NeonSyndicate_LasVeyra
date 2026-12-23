// Look Revamp glass: clear panes with a faint tint (the room mirrored in them, stronger at a flat angle), and the hard-light sheet of the
// Lattice shield: a web of hexagons in pale glass with a bright rim. The colour's alpha sets how strong it stands, so a shield can fade.
Shader "NeonSyndicate/Look Glass"
{
    Properties
    {
        [MainColor] _BaseColor("Colour", Color) = (0.5,0.8,1,0.3)
        [HDR] _EmissionColor("Unused", Color) = (0,0,0,1)
        _Cells("Hexagon size in metres (0 = plain glass)", Range(0,0.3)) = 0
        _Strength("Brightness", Range(0,6)) = 1.5
        [MainTexture] _BaseMap("Unused", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Name "Glass"
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor, _EmissionColor, _BaseMap_ST;
            float _Cells, _Strength;
            CBUFFER_END
            #include "LookCommon.hlsl"
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; float4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float3 ws : TEXCOORD0; float3 nw : TEXCOORD1; float3 uv : TEXCOORD2; };
            V Vert(A i)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(i);
                o.ws = TransformObjectToWorld(i.p.xyz);
                o.pos = TransformWorldToHClip(o.ws);
                o.nw = TransformObjectToWorldNormal(i.n);
                o.uv = float3(i.uv, i.c.r);
                return o;
            }
            // How far a point is from the border of its hexagon (0 at the border, 0.5 in the middle), and which hexagon it is.
            float Comb(float2 p, out float2 id)
            {
                const float2 s = float2(1.0, 1.7320508);
                float4 c = floor(float4(p, p - float2(0.5, 1.0)) / s.xyxy) + 0.5;
                float4 h = float4(p - c.xy * s, p - (c.zw + 0.5) * s);
                bool first = dot(h.xy, h.xy) < dot(h.zw, h.zw);
                float2 q = abs(first ? h.xy : h.zw);
                id = first ? c.xy : c.zw + 0.5;
                return 0.5 - max(q.x, dot(q, s * 0.5));
            }
            half4 Frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                float3 v = GetWorldSpaceNormalizeViewDir(i.ws), n = normalize(i.nw) * (front ? 1.0 : -1.0);
                float nv = saturate(dot(n, v)), bend = pow(1.0 - nv, 5.0), night = lerp(1.0, 0.62, _LookWeather.y);
                float3 mirror = GlossyEnvironmentReflection(half3(reflect(-v, n)), half(0.06), half(1));
                [branch] if (_Cells < 0.001)
                {
                    float shine = 0.05 + 0.75 * bend;
                    float3 tint = _BaseColor.rgb * _BaseColor.a * (SampleSH(n) + 0.35 * _MainLightColor.rgb);
                    return half4(mirror * shine + tint, saturate(_BaseColor.a + shine));
                }
                float2 u = i.uv.xy / _Cells, id;
                float e = Comb(u, id), wide = max((fwidth(u.x) + fwidth(u.y)) * 0.75, 0.035), rim = i.uv.z;
                float web = (1.0 - smoothstep(wide * 0.45, wide * 1.6, e)) * saturate(0.055 / wide + 0.25);
                float cell = 0.5 + 0.5 * sin(dot(id, float2(12.9, 78.2)) + _Time.y * 0.9);
                float sweep = pow(saturate(1.0 - abs(frac(i.uv.y * 0.42 - _Time.y * 0.17) * 2.0 - 1.0) * 1.0), 10.0);
                float glow = 1.0 - e * 2.0;
                float a = saturate(_BaseColor.a);
                float3 pale = lerp(_BaseColor.rgb, 1.0, 0.42);
                float cover = saturate(a * (0.55 + 0.35 * cell * cell + 1.1 * web + 2.4 * rim * rim));
                float3 light = pale * a * _Strength * night * (0.12 + 0.16 * glow * glow + 1.15 * web + 0.55 * sweep * (0.4 + web) + 3.2 * rim * rim * rim);
                return half4(pale * cover * (SampleSH(n) * 0.55 + 0.12) + light + mirror * (0.03 + 0.5 * bend) * saturate(a * 3.0), cover);
            }
            ENDHLSL
        }
    }
}
