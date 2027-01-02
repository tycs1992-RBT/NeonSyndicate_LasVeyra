// Look Revamp, crystal battle: painted light. The colour of every corner comes with the mesh, a soft picture may shape it,
// and the blend decides if it lies over the picture or is added to it. The eye opens up at night (NeonUrpPost), which made
// every light of the battle burn out white: here the light goes down as the eye opens, so an orange stays an orange.
Shader "NeonSyndicate/Look Light"
{
    Properties
    {
        [MainColor][HDR] _BaseColor("Colour", Color) = (1,1,1,1)
        [MainTexture] _BaseMap("Shape", 2D) = "white" {}
        _EyeShare("How much it follows the eye", Range(0,1)) = 0.75
        // Shafts of light are crossed sheets: from this place on in the picture they fade when one looks along them or stands in them.
        _Sheet("Sheets begin here in the picture (2 is none)", Range(-1,2)) = 2
        // Painted corners are colours as one sees them; a power over 1 makes them deep and full instead of pale.
        _Deepen("Depth of the painted colours", Range(1,3)) = 1
        // What the lit panes of a hall are made of: 0 nothing, 1 glass in lead, 2 ice with cracks, 3 a slow haze.
        _Pane("Pane", Range(0,3)) = 0
        // A line of light or a spark right before the eye would fill the picture: nearer than this it fades away.
        _Close("Fades before the eye (metres, 0 is never)", Float) = 0
        // The hand moves are painted as coloured strips and blades: with this each gets a torn rim, a deep edge and a hot heart.
        _Flame("Strips get the body of fire", Range(0,1)) = 0
        [HideInInspector] _SrcBlend("Source", Float) = 5
        [HideInInspector] _DstBlend("Target", Float) = 1
        [HideInInspector] _Cull("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Name "Light"
            Tags { "LightMode"="UniversalForward" }
            Blend [_SrcBlend] [_DstBlend], One OneMinusSrcAlpha
            ZWrite Off
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor, _BaseMap_ST;
            float _EyeShare, _Sheet, _SrcBlend, _DstBlend, _Cull, _Deepen, _Pane, _Close, _Flame;
            CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            float _LookEye;
            TEXTURE3D(_LookNoise); SAMPLER(sampler_LookNoise);
            float Cloud(float3 p) { return SAMPLE_TEXTURE3D_LOD(_LookNoise, sampler_LookNoise, p, 0).r; }
            struct A { float4 p : POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float4 c : COLOR; float3 uv : TEXCOORD0; float3 ws : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            V Vert(A i)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.ws = TransformObjectToWorld(i.p.xyz);
                o.pos = TransformWorldToHClip(o.ws);
                o.c = float4(pow(max(i.c.rgb, 1e-5), max(_Deepen, 1.0)), i.c.a) * _BaseColor;
                o.uv = float3(TRANSFORM_TEX(i.uv, _BaseMap), ComputeFogFactor(o.pos.z));
                return o;
            }
            // The place in the quad: across 0 to 1, along 0 to 1; plus 2 it is a blade with two points, plus 4 a hard face.
            float4 Fire(float4 c, float2 at, float3 ws)
            {
                float kind = floor(at.x * 0.5 + 0.25);
                if (kind > 1.5) return c;
                float2 q = saturate(at - kind * 2.0);
                float n = SAMPLE_TEXTURE3D_LOD(_LookNoise, sampler_LookNoise, ws * float3(0.72, 0.42, 0.72) - float3(0.0, _Time.y * 0.85, 0.0), 0).g - 0.5;
                float body, shown, heat;
                if (kind < 0.5)
                {
                    body = 1.0 - abs(q.x * 2.0 - 1.0) + n * 0.9;
                    shown = smoothstep(0.02, 0.42, body);
                    heat = smoothstep(0.30, 1.0, body);
                }
                else
                {
                    float s = q.x + q.y, wide = min(s, 2.0 - s);
                    float along = 0.3 * max(q.x, q.y) + 0.7 * min(q.x, q.y);
                    body = (1.0 - abs(q.x - q.y) / max(wide, 1e-3)) * smoothstep(0.0, 0.14, along) * (1.0 - 0.8 * along * along) + n * lerp(0.7, 2.0, along);
                    shown = smoothstep(0.10, 0.42, body) * (1.0 - smoothstep(0.82, 1.0, along));
                    heat = smoothstep(0.30, 0.95, body);
                }
                float top = max(c.r, max(c.g, max(c.b, 1e-4)));
                float3 hue = max(c.rgb / top, 1e-4);
                float3 deep = top * 0.42 * pow(hue, 1.7), hot = top * 1.35 * pow(hue, 0.68);
                c.rgb = heat < 0.5 ? lerp(deep, c.rgb, heat * 2.0) : lerp(c.rgb, hot, heat * 2.0 - 1.0);
                c.a *= shown;
                return c;
            }
            half4 Frag(V i) : SV_Target
            {
                float4 c = i.c * SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv.xy);
                if (_Flame > 0.01) c = lerp(c, Fire(c, i.uv.xy, i.ws), _Flame);
                if (_Pane > 3.5)
                {
                    // A wall of cloud far away: big slow rolls, lit on their shoulders, torn open toward the top (x runs up from 0.5 to 1).
                    float3 p = i.ws * float3(0.0071, 0.0108, 0.0071) + float3(_Time.y * 0.005, -_Time.y * 0.003, 0.0);
                    float body = Cloud(p) * 0.64 + Cloud(p * 2.3 + 0.31) * 0.26 + Cloud(p * 6.1 + 0.17) * 0.10;
                    float high = saturate(i.uv.x * 2.0 - 1.0), lit = saturate((body - 0.34) * 2.5);
                    c.rgb *= 0.58 + 0.95 * lit * lit + 0.35 * high;
                    c.a *= smoothstep(0.16 + 0.34 * high, 0.48 + 0.34 * high, body + 0.12);
                }
                else if (_Pane > 0.5)
                {
                    float3 n = normalize(cross(ddy(i.ws), ddx(i.ws)));
                    float upright = 1.0 - smoothstep(0.45, 0.75, abs(n.y));
                    float cloud = Cloud(i.ws * 0.23 - float3(0.0, _Pane > 2.5 ? _Time.y * 0.02 : 0.0, 0.0));
                    if (_Pane < 1.5)
                    {
                        // Glass in lead: slanted panes, every one with its own depth, black lines between them.
                        float3 t = normalize(float3(n.z + 1e-4, 0.0, -n.x));
                        float2 q = float2(dot(i.ws, t), i.ws.y), d = float2(q.x + q.y * 0.6, q.x - q.y * 0.6) / 0.62;
                        float2 f = abs(frac(d) - 0.5), w = fwidth(d);
                        float lead = smoothstep(0.455 - max(w.x, w.y), 0.455 + max(w.x, w.y), max(f.x, f.y));
                        float tone = frac(sin(dot(floor(d), float2(12.9898, 78.233))) * 43758.5453);
                        c.rgb *= lerp(0.55 + 0.9 * cloud, (0.35 + 0.95 * tone) * (0.7 + 0.6 * cloud) * (1.0 - 0.94 * lead), upright);
                    }
                    else if (_Pane < 2.5)
                    {
                        // Ice: clouds in the depth, long pale cracks and a finer net between them.
                        float a = abs(Cloud(i.ws * 0.17 + 0.37) * 2.0 - 1.0), b = abs(Cloud(i.ws * 0.43 + 0.11) * 2.0 - 1.0);
                        float crack = max(1.0 - smoothstep(0.0, 0.035, a), 0.55 * (1.0 - smoothstep(0.0, 0.055, b)));
                        c.rgb = c.rgb * (0.45 + 1.1 * cloud) + _BaseColor.rgb * float3(0.05, 0.15, 0.28) * crack;
                    }
                    else c.rgb *= 0.45 + 1.15 * cloud;
                }
                c.rgb *= pow(max(_LookEye, 1.0), -_EyeShare);
                c.a = clamp(c.a, 0.0, _DstBlend > 1.5 ? 1.0 : 4.0);
                if (_Close > 0.01) c.a *= smoothstep(_Close * 0.25, _Close, length(_WorldSpaceCameraPos - i.ws));
                if (_Sheet < 1.5 && i.uv.x > _Sheet)
                {
                    float3 to = _WorldSpaceCameraPos - i.ws, n = cross(ddy(i.ws), ddx(i.ws));
                    float far = length(to);
                    c.a *= smoothstep(0.04, 0.50, abs(dot(n, to)) / max(far * length(n), 1e-6)) * smoothstep(0.8, 4.0, far);
                }
                #if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
                c.a *= _Pane > 3.5 ? 1.0 : saturate(ComputeFogIntensity(i.uv.z));
                #endif
                return half4(min(c.rgb, 40.0), c.a);
            }
            ENDHLSL
        }
    }
}
