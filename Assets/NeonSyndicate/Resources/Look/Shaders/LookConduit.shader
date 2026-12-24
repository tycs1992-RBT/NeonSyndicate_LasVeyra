// Look Revamp conduit: channels of liquid crystal light in carved stone, floor roses and the crystal heads of risers.
// One material draws everything; uv.z says what a face is (0 pool of light on the ground, 1 carved stone, 2 the bed with
// the lit seam, 3 the inlaid floor of a rose, 4 cut crystal, 5 the round pool of a rose). Most of it is dark stone: the
// light is narrow, deep and moving. By day the seam is coloured crystal, at dusk it starts to glow, at night it lays a
// soft pool of colour on the ground beside it. The light is laid over the picture, never added to it.
Shader "NeonSyndicate/Look Conduit"
{
    Properties
    {
        _Stone("Carved stone", Color) = (0.070, 0.066, 0.064, 1)
        _Field("Paler stone of a rose", Color) = (0.20, 0.185, 0.165, 1)
        _Night("Light at night", Range(0, 4)) = 0.62
        _Day("Own light by day", Range(0, 1)) = 0.16
        _PoolGain("Pool of light on the ground", Range(0, 1)) = 0.32
        _Speed("Pulse speed in metres a second", Float) = 3.2
        _Period("Metres between pulses", Float) = 26
        _Depth("How deep the light lies", Range(0, 0.08)) = 0.03
        [MainColor] _BaseColor("Unused", Color) = (1, 1, 1, 1)
        [MainTexture] _BaseMap("Unused", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-390" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Name "Conduit"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            ZWrite On
            Cull Back
            Offset -1, -1
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Stone, _Field, _BaseColor, _BaseMap_ST;
            float _Night, _Day, _PoolGain, _Speed, _Period, _Depth;
            CBUFFER_END
            #include "LookCommon.hlsl"

            struct A { float4 p : POSITION; float3 n : NORMAL; float4 uv : TEXCOORD0; float3 flow : TEXCOORD1; float4 c : COLOR; };
            struct V { float4 pos : SV_POSITION; float3 ws : TEXCOORD0; float3 nw : TEXCOORD1; float4 uv : TEXCOORD2; float3 flow : TEXCOORD3; float4 c : TEXCOORD4; float fog : TEXCOORD5; };

            V Vert(A i)
            {
                V o;
                o.ws = TransformObjectToWorld(i.p.xyz);
                o.pos = TransformWorldToHClip(o.ws);
                o.nw = TransformObjectToWorldNormal(i.n);
                o.uv = i.uv;
                o.flow = TransformObjectToWorldDir(i.flow);
                o.c = i.c;
                o.fog = ComputeFogFactor(o.pos.z);
                return o;
            }

            // How much of a far thing the haze lets through (1 when the air is clear).
            float CFogKeep(float fog)
            {
            #if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
                return ComputeFogIntensity(fog);
            #else
                return 1.0;
            #endif
            }

            // Smooth noise 0..1 from the shared hash.
            float CNoise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(LookHash(i), LookHash(i + float2(1, 0)), f.x), lerp(LookHash(i + float2(0, 1)), LookHash(i + float2(1, 1)), f.x), f.y);
            }

            // A pulse of light that travels along the flow: a sharp head and a tail behind it, plus a smaller slow one.
            float CPulse(float along, float phase, float t)
            {
                float a = frac((along - t * _Speed) / _Period + phase), b = frac((along - t * _Speed * 0.45) / (_Period * 0.37) + phase * 3.0);
                float big = pow(a, 5.0) * smoothstep(1.0, 0.965, a) * 1.18, small = pow(b, 3.0) * smoothstep(1.0, 0.93, b);
                return saturate(big + small * 0.28);
            }

            // Carved dark stone: blocks with joints, a tone for each block, the marks of the chisel.
            float3 CStone(float3 ws, float2 q, float kind, float3 base, float wet)
            {
                float len = 0.74, row = floor(q.y / len), fy = frac(q.y / len);
                float tone = LookHash(float2(row, kind * 7.0 + step(0.0, q.x)));
                float joint = smoothstep(0.006, 0.02, min(fy, 1.0 - fy) * len);
                float grain = CNoise(ws.xz * 41.0 + ws.y * 23.0) * 0.5 + CNoise(ws.xz * 9.0 + ws.y * 5.0) * 0.5;
                float pale = kind > 0.5 ? 1.35 : 1.0;
                return base * pale * (0.72 + 0.56 * tone) * (0.80 + 0.40 * grain) * lerp(0.35, 1.0, joint) * lerp(1.0, 0.6, wet);
            }

            half4 Frag(V i) : SV_Target
            {
                float night = saturate(_LookWeather.y), wet = saturate(_LookWeather.x), t = _Time.y;
                // The light comes up through dusk and is full when the night is.
                float glow = smoothstep(0.15, 0.9, night);
                float3 fam = i.c.rgb;
                float part = i.uv.z;
                float3 N = normalize(i.nw), view = GetCameraPositionWS() - i.ws;
                float dist = length(view);
                float3 Vd = view / max(dist, 1e-3);
                Light L = GetMainLight(TransformWorldToShadowCoord(i.ws));
                float3 sun = L.color * L.shadowAttenuation, amb = max(SampleSH(N), 0.0);
                float ndl = saturate(dot(N, L.direction));
                float3 H = normalize(L.direction + Vd);
                float fog = InitializeInputDataFog(float4(i.ws, 1.0), i.fog);
                float3 c = 0;
                float alpha = 1;
                // Seen from the air: past 120 m the lit seam grows to three times its width and gets somewhat brighter,
                // and its quick sparkle is replaced by its mean, so a thin line neither vanishes nor shimmers.
                float farSeam = smoothstep(120.0, 320.0, dist);

                if (part < 0.5)
                {
                    // The pool of light on the ground: a dark seat by day, the colour of the family at night.
                    float w = saturate(i.uv.w);
                    float pulse = CPulse(i.uv.y, i.c.a, t);
                    float lit = _PoolGain * glow * pow(w, 2.6) * (0.55 + 0.95 * pulse) * (1.0 + 0.6 * wet);
                    float seat = 0.26 * pow(w, 7.0);
                    alpha = saturate(lit + seat * (1.0 - lit));
                    c = lerp(float3(0.012, 0.011, 0.010) * (amb + sun), fam * 0.95, saturate(lit / max(lit + seat, 1e-4)));
                    return half4(c, alpha * CFogKeep(fog));
                }
                if (part > 4.5)
                {
                    // The round pool of a rose.
                    float r = length(i.uv.xy), reach = i.c.a * 4.0, out1 = saturate(1.0 - max(r - i.uv.w, 0.0) / max(reach, 0.01));
                    float ring = CPulse(r, 0.37, t * 0.55);
                    float lit = _PoolGain * glow * out1 * out1 * (0.6 + 0.8 * ring) * (1.0 + 0.6 * wet);
                    return half4(fam * 0.95, saturate(lit) * CFogKeep(fog));
                }
                if (part < 1.5)
                {
                    // Carved stone, with the light of the seam on what lies beside it.
                    float pulse = CPulse(i.uv.y, i.c.a, t);
                    float3 albedo = CStone(i.ws, i.uv.xy, i.uv.w, _Stone.rgb, wet);
                    c = albedo * (amb + sun * ndl) + sun * pow(saturate(dot(N, H)), 48.0) * (0.05 + 0.45 * wet);
                    // Only the stone right beside the seam catches its light; the stones that bridge it stay dark against it.
                    c += fam * glow * _Night * 0.20 * exp(-max(abs(i.uv.x) - 0.085, 0.0) * 55.0) * (0.45 + pulse) * step(i.uv.w, 0.5);
                    float halfFar = 0.06 * (1.0 + 2.0 * farSeam), aaFar = max(fwidth(i.uv.x), 0.002);
                    float wideSeam = farSeam * (1.0 - smoothstep(halfFar - aaFar, halfFar + aaFar, abs(i.uv.x))) * step(i.uv.w, 0.5);
                    float calm = lerp(pulse, 0.35, farSeam);
                    float3 farLight = fam * (amb * 0.9 + sun * 0.6) * 0.62 + fam * _Day * (0.9 + 1.6 * calm) + fam * glow * _Night * 0.9 * (0.55 + 0.90 * calm);
                    c = lerp(c, farLight * 1.3, wideSeam);
                }
                else if (part < 2.5)
                {
                    // The bed: stone with a slot, and deep in the slot the liquid light. The eye meets it below the stone.
                    float3 T = normalize(i.flow), S = cross(N, T);
                    float under = _Depth / max(dot(Vd, N), 0.22);
                    float u = i.uv.x - dot(Vd, S) * under, v = i.uv.y - dot(Vd, T) * under;
                    float pulse = CPulse(v, i.c.a, t);
                    float halfSeam = 0.06 * (1.0 + 2.0 * farSeam);
                    float slot = 1.0 - smoothstep(halfSeam, halfSeam + 0.005, abs(i.uv.x));
                    float inLight = 1.0 - smoothstep(halfSeam - 0.006, halfSeam, abs(u));
                    float core = saturate(1.0 - abs(u) / halfSeam);
                    core = core * core * (3.0 - 2.0 * core);
                    float streak = CNoise(float2(u * 70.0, v * 2.4 - t * 1.5)), swirl = CNoise(float2(u * 26.0 + t * 0.3, v * 7.0 - t * 2.6));
                    float liquid = lerp(0.5 + 0.5 * (0.6 * streak + 0.4 * swirl), 0.75, farSeam);
                    pulse = lerp(pulse, 0.35, farSeam);
                    float3 day = fam * (amb * 0.9 + sun * 0.6) * (0.30 + 0.70 * core) * liquid + fam * _Day * (0.4 + 0.6 * core) * (1.0 + 1.6 * pulse);
                    day += sun * step(0.972, CNoise(float2(u * 95.0, v * 42.0 - t * 0.7))) * 0.3 * core * (1.0 - farSeam);
                    float3 lit = fam * _Night * (0.30 + 0.70 * core) * (0.40 + 0.60 * liquid) * (0.55 + 0.90 * pulse);
                    float3 light = (day + lit * glow) * (1.0 + 0.3 * farSeam);
                    float3 wall = _Stone.rgb * 0.3 * (amb + sun * 0.3) + fam * (_Day * 0.25 + glow * _Night * 0.2 * (0.5 + pulse));
                    float3 stone = CStone(i.ws, i.uv.xy, 3.0, _Stone.rgb * 0.75, wet) * (amb * 0.8 + sun * ndl * 0.7);
                    stone += fam * glow * _Night * 0.35 * exp(-(abs(i.uv.x) - halfSeam) * 34.0) * (0.45 + pulse);
                    c = lerp(stone, lerp(wall, light, inLight), slot);
                }
                else if (part < 3.5)
                {
                    // The floor of a rose: a star of eight crystal petals, long and short in turn, in paler stone, and a ring
                    // of light inside the rim.
                    float R = max(i.uv.w, 0.5);
                    float2 p = i.uv.xy / R;
                    float rho = length(p), ang = atan2(p.y, p.x), sector = 0.78539816;
                    float k = floor(ang / sector), da = (frac(ang / sector) - 0.5) * sector;
                    float isLong = step(0.5, frac(k * 0.5 + 0.25));
                    float tip = lerp(0.54, 0.80, isLong), wide = lerp(0.30, 0.36, isLong), most = lerp(0.066, 0.082, isLong);
                    float along = rho * cos(da), across = rho * sin(da);
                    float hw = most * min((along - 0.17) / (wide - 0.17), (tip - along) / (tip - wide));
                    float sd = (abs(across) - hw) * R;
                    float aa = max(fwidth(sd), 0.002);
                    float petal = 1.0 - smoothstep(-aa, aa, sd);
                    float pulse = CPulse(along * R, i.c.a, t * 0.6);
                    // Stone field: slabs cut along the sectors and one ring, each its own tone.
                    float band = step(0.60, rho);
                    float tone = LookHash(float2(k + band * 17.0, 3.0 + band));
                    float cut = smoothstep(0.004, 0.014, (0.5 * sector - abs(da)) * rho * R) * smoothstep(0.004, 0.014, abs(rho - 0.60) * R);
                    float grain = CNoise(i.ws.xz * 41.0) * 0.5 + CNoise(i.ws.xz * 9.0) * 0.5;
                    float3 field = _Field.rgb * (0.75 + 0.5 * tone) * (0.8 + 0.4 * grain) * lerp(0.3, 1.0, cut) * lerp(1.0, 0.6, wet);
                    field *= lerp(0.45, 1.0, smoothstep(0.0, 0.02, sd));
                    c = field * (amb + sun * ndl) + fam * glow * _Night * 0.22 * exp(-max(sd, 0.0) * 9.0) * (0.45 + pulse);
                    // Petals: cut crystal, one half of each a little darker, a bright ridge down the middle.
                    float facet = lerp(0.62, 1.0, step(0.0, across)), ridge = exp(-abs(across) * R * 60.0);
                    float3 gem = fam * (amb * 0.9 + sun * 0.6) * facet * (0.75 + 0.25 * CNoise(i.ws.xz * 30.0)) + fam * _Day * (1.0 + 1.6 * pulse) + sun * ridge * 0.12;
                    gem += fam * glow * _Night * (0.35 + 0.65 * facet) * (0.55 + 0.90 * pulse);
                    c = lerp(c, gem, petal);
                    // The ring channel.
                    float ringAt = abs(rho - 0.865) * R, ring = 1.0 - smoothstep(0.045, 0.055, ringAt);
                    float round = CPulse(ang * R * 0.865, i.c.a, t);
                    float3 ringCol = fam * (amb * 0.9 + sun * 0.6) * (0.5 + 0.5 * CNoise(float2(rho * 60.0, ang * R * 2.0 - t * 1.5))) + fam * _Day;
                    ringCol += fam * glow * _Night * (0.45 + 1.2 * round) * saturate(1.0 - ringAt / 0.05);
                    c = lerp(c, ringCol, ring);
                    c = lerp(c, _Stone.rgb * 0.5 * amb, (1.0 - ring) * (1.0 - smoothstep(0.055, 0.075, ringAt)));
                }
                else
                {
                    // Cut crystal: a dark body with a lit heart.
                    float ndv = saturate(dot(N, Vd));
                    float beat = 0.5 + 0.5 * sin(t * 1.3 + i.c.a * 6.2831853);
                    c = fam * (amb * 0.8 + sun * (0.25 + 0.75 * ndl)) * (0.40 + 0.60 * ndv);
                    c += sun * pow(saturate(dot(N, H)), 60.0) * 0.8 + fam * _Day * 1.6 * ndv;
                    c += fam * glow * _Night * (0.20 + 0.80 * ndv * ndv) * (0.6 + 0.6 * beat);
                }
                c = LookFog(c, i.ws, fog);
                return half4(min(max(c, 0.0), 60.0), alpha);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
