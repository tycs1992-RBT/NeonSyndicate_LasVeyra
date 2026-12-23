// Look Revamp Veil: everything in the Inner World that is made of light. One shader, four kinds of drawing: a stream of
// light that flows toward a rift or a quest place, a pale echo of a person that comes apart into rising streaks, curtains
// of light and stars over the whole sky, and the broken moon with its burning inside. Nothing here casts a shadow.
Shader "NeonSyndicate/Look Veil"
{
    Properties
    {
        [HDR][MainColor] _BaseColor("Colour", Color) = (0.8,0.6,1,1)
        [HDR] _Second("Second colour", Color) = (1,0.3,0.9,1)
        [MainTexture] _BaseMap("Unused", 2D) = "white" {}
        _Kind("0 stream, 1 echo, 2 sky, 3 moon", Float) = 0
        _Fade("Strength", Range(0,1)) = 1
        _From("Stream: w length. Echo: y ground. Sky and moon: way to the light", Vector) = (0,0,0,0)
        _To("Stream: w metres left behind its end. Sky: way to the moon", Vector) = (0,0,0,0)
        _P0("Point 0", Vector) = (0,0,0,0)
        _P1("Point 1", Vector) = (0,0,0,0)
        _P2("Point 2", Vector) = (0,0,0,0)
        _P3("Point 3", Vector) = (0,0,0,0)
        _P4("Point 4", Vector) = (0,0,0,0)
        _P5("Point 5", Vector) = (0,0,0,0)
        _P6("Point 6", Vector) = (0,0,0,0)
        _P7("Point 7", Vector) = (0,0,0,0)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 0
        _ZWrite("Writes depth", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-60" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Name "Veil"
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite [_ZWrite]
            ZTest LEqual
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor, _Second, _BaseMap_ST, _From, _To, _P0, _P1, _P2, _P3, _P4, _P5, _P6, _P7;
            float _Kind, _Fade, _Cull, _ZWrite;
            CBUFFER_END
            TEXTURE3D(_LookNoise); SAMPLER(sampler_LookNoise);
            float4 N(float3 p) { return SAMPLE_TEXTURE3D_LOD(_LookNoise, sampler_LookNoise, p, 0); }

            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; float3 ws : TEXCOORD0; float3 nw : TEXCOORD1; float4 uv : TEXCOORD2; };

            float3 Point8(int i)
            {
                float3 p[8] = { _P0.xyz, _P1.xyz, _P2.xyz, _P3.xyz, _P4.xyz, _P5.xyz, _P6.xyz, _P7.xyz };
                return p[clamp(i, 0, 7)];
            }
            // A smooth line through the eight points.
            float3 Way(float u)
            {
                float f = saturate(u) * 6.999;
                int i = (int)f;
                f -= i;
                float3 a = Point8(i - 1), b = Point8(i), c = Point8(i + 1), d = Point8(i + 2);
                return 0.5 * (2.0 * b + (c - a) * f + (2.0 * a - 5.0 * b + 4.0 * c - d) * f * f + (3.0 * b - a - 3.0 * c + d) * f * f * f);
            }
            // Metres from the goal: patterns are tied to the goal, so they stand still when the player walks.
            float Left(float u) { return (1.0 - u) * _From.w + _To.w; }
            float3 Strand(float u, float s)
            {
                float3 p = Way(u), d = Way(u + 0.01) - Way(u - 0.01);
                float2 side = normalize(float2(-d.z, d.x) + 1e-4);
                float m = Left(u), t = _Time.y, open = smoothstep(0.0, 0.12, u) * smoothstep(1.0, 0.86, u);
                p.xz += side * open * (sin(m * 0.16 + s * 2.1 + t * 0.55) * (0.42 + 0.17 * s) + sin(m * 0.43 + s * 4.0 - t * 0.8) * 0.16);
                p.y += lerp(0.75, 2.1, smoothstep(0.0, 0.4, u)) + open * sin(m * 0.21 + s * 1.7 - t * 0.6) * 0.40;
                return p;
            }

            V Vert(A i)
            {
                V o;
                o.nw = TransformObjectToWorldNormal(i.n);
                o.uv = float4(i.uv, 0, 0);
                if (_Kind < 0.5)
                {
                    // The mesh holds only the way along (x), the edge (y) and the number of the strand (z).
                    float3 c = Strand(i.p.x, i.p.z), d = Strand(i.p.x + 0.012, i.p.z) - c, eye = _WorldSpaceCameraPos - c;
                    float wide = (i.p.z < 0.5 ? 0.11 : 0.032 + 0.008 * i.p.z) + length(eye) * 0.0011;
                    o.ws = c + normalize(cross(d, eye) + 1e-5) * (i.p.y * wide);
                    o.uv = float4(i.p.x, i.p.y, Left(i.p.x), i.p.z);
                    o.pos = TransformWorldToHClip(o.ws);
                }
                else if (_Kind < 1.5)
                {
                    o.ws = TransformObjectToWorld(i.p.xyz);
                    o.pos = TransformWorldToHClip(o.ws);
                }
                else if (_Kind < 2.5)
                {
                    // The sky lies behind everything: only pixels where nothing else was drawn are touched.
                    o.ws = _WorldSpaceCameraPos + i.p.xyz * 100.0;
                    o.pos = TransformWorldToHClip(o.ws);
                    o.pos.z = UNITY_RAW_FAR_CLIP_VALUE * o.pos.w;
                }
                else
                {
                    o.ws = TransformObjectToWorld(i.p.xyz);
                    o.pos = TransformWorldToHClip(o.ws);
                    o.uv = float4(i.p.xyz, i.uv.x);
                }
                return o;
            }

            half4 Stream(V i)
            {
                float t = _Time.y, m = i.uv.z, s = i.uv.w, u = i.uv.x;
                float edge = 1.0 - abs(i.uv.y);
                edge *= edge;
                float flow = N(float3(m * 0.045 + t * 0.21, s * 0.37 + 0.1, 0.2)).r;
                // Bright drops of light run toward the goal, each with a tail behind it.
                float p = frac(-m * 0.085 - t * 0.42 + s * 0.31), q = frac(p * 2.0 + 0.3);
                float head = pow(p, 9.0) * smoothstep(1.0, 0.94, p) + 0.35 * pow(q, 14.0) * smoothstep(1.0, 0.95, q);
                float dist = length(_WorldSpaceCameraPos - i.ws);
                float a = edge * ((s < 0.5 ? 0.10 : 0.16) + 0.42 * flow * flow + 1.7 * head) * smoothstep(0.0, 0.07, u) * smoothstep(1.0, 0.80, u) * saturate((dist - 0.7) / 2.2) * _Fade;
                float3 c = lerp(_BaseColor.rgb, _Second.rgb, saturate(flow * 0.7 + s * 0.15)) + head * 0.6;
                return half4(c * a, a * 0.12);
            }

            half4 Echo(V i)
            {
                float3 v = normalize(_WorldSpaceCameraPos - i.ws), n = normalize(i.nw);
                float rim = pow(1.0 - saturate(abs(dot(n, v))), 1.8), t = _Time.y;
                float3 q = i.ws * float3(0.95, 0.34, 0.95);
                q.y -= t * 0.16;
                float broken = N(q).g, fine = N(q * 2.3 + 0.4).r, hole = saturate(broken * 0.7 + fine * 0.3);
                float edge = _Fade * 1.5 - 0.25;
                float keep = smoothstep(hole - 0.16, hole + 0.16, edge), burn = keep * (1.0 - smoothstep(hole + 0.10, hole + 0.42, edge));
                float feet = smoothstep(-0.02, 0.75, i.ws.y - _From.y), lines = 0.86 + 0.14 * sin(i.ws.y * 55.0 - t * 4.0);
                float a = keep * (0.09 + 0.80 * rim) * lines * lerp(0.12, 1.0, feet) * _BaseColor.a;
                float3 c = _BaseColor.rgb + _Second.rgb * burn * 1.4;
                return half4(c * a, a * 0.5);
            }

            float Star(float3 d)
            {
                float3 q = d * 64.0, c = floor(q), f = frac(q) - 0.5;
                float3 h = frac(c * float3(0.1031, 0.1030, 0.0973));
                h += dot(h, h.yxz + 33.33);
                float r = frac((h.x + h.y) * h.z);
                return step(0.955, r) * pow(saturate(1.0 - length(f) * 3.4), 2.0) * (0.55 + 0.45 * sin(_Time.y * (1.0 + r * 3.0) + r * 70.0));
            }
            half4 Sky(V i)
            {
                float3 d = normalize(i.ws - _WorldSpaceCameraPos), moon = normalize(_To.xyz + 1e-5);
                float t = _Time.y, y = saturate(d.y);
                // Curtains: a folded line of noise seen from below, sharp on one side and fading out in fine rays on the other.
                float2 p = d.xz / (y + 0.22);
                float fold = N(float3(p * 0.055, t * 0.0032)).r - 0.5 + (N(float3(p * 0.15 + 0.3, t * 0.006)).g - 0.5) * 0.30, turned = 0.13 - fold;
                float line1 = exp(-abs(fold) * (fold > 0.0 ? 13.0 : 75.0)), line2 = exp(-abs(turned) * (turned > 0.0 ? 15.0 : 75.0));
                float ray = N(float3(atan2(d.x, d.z) * 0.3183099 * 9.0 + fold * 0.6, y * 0.10, t * 0.013)).g;
                float where = 0.40 + 0.60 * smoothstep(0.36, 0.66, N(float3(p * 0.03 + float2(0.7, 0.0), t * 0.002 + 0.4)).r);
                float high = smoothstep(0.05, 0.24, d.y) * smoothstep(1.0, 0.45, d.y);
                float3 c = (_BaseColor.rgb * line1 * 2.2 + _Second.rgb * line2 * 1.1) * ((0.12 + 2.0 * ray * ray) * where * high);
                c += lerp(float3(0.8, 0.75, 1.0), _Second.rgb, 0.25) * Star(d) * smoothstep(0.03, 0.2, d.y) * 0.8;
                // The glow round the broken moon.
                float m = saturate(dot(d, moon));
                c += _Second.rgb * (pow(m, 90.0) * 0.34 + pow(m, 12.0) * 0.06) * smoothstep(-0.02, 0.12, d.y);
                return half4(c * _Fade, 0.0);
            }

            half4 Moon(V i)
            {
                float3 n = normalize(i.nw), p = i.uv.xyz, d = normalize(i.ws - _WorldSpaceCameraPos);
                float lit = saturate(dot(n, normalize(_From.xyz + 1e-5)) * 1.05 + 0.06);
                float sea = N(p * 0.21 + 0.17).r, fine = N(p * 0.85).g, pit = N(p * 1.9 + 0.6).r;
                float3 stone = _BaseColor.rgb * lerp(0.40, 1.0, smoothstep(0.30, 0.68, sea)) * lerp(0.78, 1.12, fine) * lerp(0.9, 1.05, pit) * (0.055 + 0.945 * lit);
                float3 fire = _Second.rgb * (0.35 + 1.1 * fine * fine + 0.25 * sin(_Time.y * 0.7 + p.y * 9.0));
                float3 c = lerp(stone, fire, saturate(i.uv.w));
                // Air in front of it: the lower part melts into the haze.
                float a = _Fade * smoothstep(0.02, 0.24, d.y) * 0.94;
                return half4(c * a, a);
            }

            half4 Frag(V i) : SV_Target
            {
                [branch] if (_Kind < 0.5) return Stream(i);
                [branch] if (_Kind < 1.5) return Echo(i);
                [branch] if (_Kind < 2.5) return Sky(i);
                return Moon(i);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
