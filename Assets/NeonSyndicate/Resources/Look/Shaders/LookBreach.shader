// Look Revamp breach: everything one sees of a tear in the world, in one shader with five kinds (_Mode).
// 0 the tear itself: a hole with depth inside, a dark body round a hot seam, in the outline of its family.
// 1 grown crystal: the splinters at its edge and the chest (they grow by _Grow and spring apart by _Burst).
// 2 the cracks in the ground, which reach farther with _Grow.
// 3 loose shards: the stream that pours out and falls, the breath that drifts in, the burst when it splits.
// 4 what rises: the beam of the chest (a ribbon turned to the eye), the shards in it, and the pillar over a mark:
//   a broad column of its family (smoke lit from below, a veil with a bolt that strikes, a dark column, a fan of panes),
//   the wound it leaves in the clouds and the light at its foot.
// Light is laid over the picture, never added, and every bright shape has a dark body, so it reads against a bright sky.
// The outline is the same formula as BreachShapes.Outline (Core/Look/BreachLook.Shapes.cs): change both together.
Shader "NeonSyndicate/Look Breach"
{
    Properties
    {
        [MainColor] _BaseColor("Family light", Color) = (0.56,0.22,1,1)
        _Hot("Hottest light", Color) = (0.84,0.6,1,1)
        _Dark("Dark body", Color) = (0.02,0.01,0.04,1)
        _Body("Lit crystal", Color) = (0.07,0.04,0.12,1)
        _Rim("Rim (alpha 1 = it glows)", Color) = (0.6,0.3,1,1)
        _Deep("Deep inside", Color) = (0.012,0.006,0.03,1)
        _Mode("Kind", Float) = 0
        _Shape("Family 0 to 3", Float) = 0
        _Rough("How torn the edge is", Float) = 1
        _Vein("Lit veins in the crystal", Float) = 0.3
        _Inner("Light inside the tear", Float) = 0.6
        _Open("How far it is open", Float) = 1
        _Grow("Growth", Float) = 1
        _Light("Brightness", Float) = 1
        _Fade("Cover", Float) = 1
        _Pour("Stream", Float) = 0
        _Breath("Breath", Float) = 0
        _Burst("Seconds since it sprang apart", Float) = 0
        _Grav("Fall", Float) = 0
        _Floor("Height of the ground", Float) = -4
        _Flash("White moment", Float) = 0
        _Seed("Seed", Float) = 0
        _Calm("Speed (0.5 with reduced effects)", Float) = 1
        _Half("Sheet half width, half height, tear height, tear width", Vector) = (5.2,3.95,6,1)
        _Near("Gone nearer than x, whole beyond y (0 = never)", Vector) = (0,0,0,0)
        _Wide("Width that grows with distance", Float) = 0.0032
        _Speed("Speed of the rising shards", Float) = 0.25
        _Src("Blend source", Float) = 5
        _Dst("Blend target", Float) = 10
        _ZW("Writes depth", Float) = 0
        [MainTexture] _BaseMap("Unused", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+12" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }
        Pass
        {
            Name "Breach"
            Tags { "LightMode"="UniversalForward" }
            Blend [_Src] [_Dst]
            ZWrite [_ZW]
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor, _Hot, _Dark, _Body, _Rim, _Deep, _Half, _Near, _BaseMap_ST;
            float _Mode, _Shape, _Rough, _Vein, _Inner, _Open, _Grow, _Light, _Fade, _Pour, _Breath, _Burst, _Grav, _Floor, _Flash, _Seed, _Calm, _Wide, _Speed, _Src, _Dst, _ZW;
            CBUFFER_END
            #include "LookCommon.hlsl"
            struct A { float4 p : POSITION; float4 c : COLOR; float4 a : TEXCOORD0; float4 b : TEXCOORD1; float4 d : TEXCOORD2; };
            struct V { float4 pos : SV_POSITION; float3 ws : TEXCOORD0; float3 os : TEXCOORD1; float4 q : TEXCOORD2; float4 k : TEXCOORD3; };

            float3 Spin(float3 v, float3 ax, float ang)
            {
                float s, c;
                sincos(ang, s, c);
                return v * c + cross(ax, v) * s + ax * dot(ax, v) * (1.0 - c);
            }
            float2 Turn(float2 v, float a) { float s, c; sincos(a, s, c); return float2(v.x * c - v.y * s, v.x * s + v.y * c); }
            float Zig(float x) { return abs(frac(x) * 2.0 - 1.0) * 2.0 - 1.0; }

            // Where the middle of the tear lies and how wide half of it is at a height t (0 foot, 1 top), in metres.
            float2 Outline(float t)
            {
                if (t <= 0.0 || t >= 1.0) return float2(0.0, 0.0);
                float s = max(sin(3.14159265 * t), 1e-5);
                if (_Shape < 0.5) return float2(0.07 * sin(6.2832 * t), 0.62 * pow(max(sin(3.14159265 * pow(t, 0.62)), 1e-5), 0.85) * (1.0 + 0.22 * Zig(t * 7.0 + 0.25) * t));
                if (_Shape < 1.5) return float2(0.30 * Zig(t * 3.0 + 0.25) * pow(s, 0.3), 0.25 * pow(s, 0.5));
                if (_Shape < 2.5) return float2(0.10 * (frac(t * 2.5 + 0.2) >= 0.5 ? 1.0 : -1.0), 0.66 * max(floor(pow(s, 0.6) * 3.0 + 0.6), 1.0) / 3.0);
                return float2(0.0, 0.46 * (1.0 - abs(2.0 * t - 1.0)));
            }
            float Edge(float x, float t)
            {
                // Above the top and below the foot there is no outline: there it is the distance to the tip.
                float past = max(max(-t, t - 1.0), 0.0) * _Half.z;
                if (past > 0.0) return sqrt(x * x + past * past) + 0.02;
                float2 cw = Outline(t);
                return abs(x - cw.x * _Half.w) - cw.y * _Half.w * _Open;
            }

            V Vert(A i)
            {
                V o;
                float time = _Time.y * _Calm + _Seed * 7.3;
                float3 os = i.p.xyz, cam = GetCameraPositionWS();
                float3 ws;
                o.q = i.a;
                o.k = float4(i.c.r, i.c.g, 1.0, 0.0);
                if (_Mode > 3.5)
                {
                    // A ribbon between two points of a path, or a shard that rises from one to the next.
                    float3 from = TransformObjectToWorld(os), to = TransformObjectToWorld(i.b.xyz);
                    if (i.a.w > 1.5)
                    {
                        // The pillar. Its body and the light at its foot stand upright and turn to the eye; the wound lies flat in the sky.
                        float3 flat = float3(cam.x - from.x, 0.0, cam.z - from.z);
                        float gone = max(length(flat), 1.0), w = i.a.z;
                        float3 across = float3(-flat.z, 0.0, flat.x) / gone;
                        ws = from;
                        if (i.a.w < 2.5)
                        {
                            w = max(w, gone * 0.0011 * w);
                            ws = from + across * (i.a.x * w);
                        }
                        else if (i.a.w > 3.5)
                        {
                            w = max(w, gone * 0.028);
                            ws = from + across * (i.a.x * w) + float3(0.0, i.a.y * w * 0.9, 0.0);
                        }
                        o.q = float4(i.a.x, i.a.y, i.a.w, w);
                    }
                    else if (i.a.w < 0.5)
                    {
                        float3 side = normalize(cross(normalize(to - from), cam - from));
                        float w = max(i.a.z, distance(cam, from) * _Wide * i.a.z);
                        ws = from + side * (i.a.x * w * 0.5);
                        o.q = float4(i.a.x, i.a.y, 0.0, 0.0);
                    }
                    else
                    {
                        float ph = frac(time * _Speed * (0.6 + i.d.z * 0.8) + i.d.z * 13.7);
                        float3 c = lerp(from, to, ph);
                        float s = max(i.d.w, distance(cam, c) * _Wide * i.d.w) * sin(3.14159265 * ph);
                        float3 right = normalize(cross(float3(0, 1, 0), cam - c));
                        ws = c + (right * i.d.x + float3(0, 1, 0) * i.d.y) * s;
                        o.q = float4(i.d.x / 0.42, i.a.y, 1.0, i.d.y < -0.5 ? -1.0 : i.d.y > 0.5 ? 1.0 : 0.0);
                    }
                    float3 root = TransformObjectToWorld(float3(0, 0, 0));
                    float away = length((cam - root).xz);
                    o.k.z = _Near.y > 0.0 ? smoothstep(_Near.x, _Near.y, away) : 1.0;
                    os = i.p.xyz;
                }
                else if (_Mode > 2.5)
                {
                    float ka = i.a.x, kb = i.a.y, kc = i.a.z;
                    float3 centre, ax = normalize(float3(kb - 0.5, kc - 0.5, ka - 0.5) + 1e-3);
                    float size, ang;
                    if (i.a.w < 0.5)
                    {
                        // The stream: out of the tear towards the viewer, down to the ground, a short slide, gone.
                        float ph = frac(time * 0.55 + ka), life = ph * 1.8;
                        float3 start = float3((kb - 0.5) * 1.1 * _Half.w, (kc - 0.5) * _Half.z * 0.55, 0.15);
                        float3 vel = float3((kb - 0.5) * 4.0 + sin(ka * 51.0) * 1.2, 0.8 + kc * 2.4, 2.4 + frac(ka * 7.13) * 3.0);
                        float tl = (vel.y + sqrt(vel.y * vel.y + 19.6 * max(start.y - _Floor, 0.0))) / 9.8, te = min(life, tl);
                        centre = start + vel * te;
                        centre.y -= 4.9 * te * te;
                        centre.xz += vel.xz * 0.3 * saturate(life - tl);
                        size = _Pour * smoothstep(0.0, 0.06, ph) * (1.0 - smoothstep(0.78, 1.0, ph));
                        ang = te * (5.0 + kb * 7.0);
                    }
                    else if (i.a.w < 1.5)
                    {
                        // The breath: crystals drift inwards in a slow turn and are swallowed.
                        float ph = frac(time * 0.3 + ka), r = lerp(7.5, 0.15, pow(ph, 0.6)), an = kb * 6.2832 + ph * 2.6;
                        centre = float3(cos(an) * r, (kc - 0.5) * 6.0 * (1.0 - ph), sin(an) * r * 0.7);
                        size = _Breath * sin(3.14159265 * ph);
                        ang = time * (1.0 + kb * 2.0);
                    }
                    else
                    {
                        // The burst when it splits for the boss.
                        float life = _Burst;
                        float3 dir = normalize(float3(cos(kb * 6.2832), (kc - 0.35) * 1.3, 0.25 + abs(sin(kb * 6.2832)) * 0.6));
                        centre = dir * (2.0 + ka * 8.0) * (1.0 - exp(-max(life, 0.0) * 2.6));
                        centre.y -= 1.6 * life * life;
                        size = step(0.0, life) * saturate(1.5 - life);
                        ang = life * (4.0 + ka * 6.0);
                    }
                    os = centre + Spin(i.p.xyz, ax, ang) * size;
                    ws = TransformObjectToWorld(os);
                    os = i.p.xyz;
                }
                else if (_Mode > 0.5 && _Mode < 1.5)
                {
                    // Grown crystal: it swells out of its foot, moves with the edge of the tear, or springs apart and falls.
                    float3 piv = i.b.xyz, vel = i.d.xyz;
                    float grown = saturate((_Grow - i.c.b) * 6.0);
                    float3 rel = (os - piv) * grown * (1.0 + 0.03 * sin(time * 2.0 + i.c.g * 40.0));
                    float t = _Burst;
                    if (_Grav > 0.0)
                    {
                        float tl = (vel.y + sqrt(max(vel.y * vel.y + 2.0 * _Grav * max(piv.y - _Floor, 0.0), 0.0))) / _Grav;
                        t = min(max(t, 0.0), tl);
                        float3 ax = normalize(cross(vel + float3(1e-4, 0, 0), float3(0, 1, 0)) + 1e-5);
                        rel = Spin(rel, ax, i.d.w * t);
                    }
                    os = piv + rel + vel * t;
                    os.y -= 0.5 * _Grav * t * t;
                    ws = TransformObjectToWorld(os);
                }
                else
                {
                    ws = TransformObjectToWorld(os);
                }
                o.ws = ws;
                o.os = os;
                o.pos = TransformWorldToHClip(ws);
                return o;
            }

            // The pillar over a mark. q: side (-1 to 1), height (0 to 1), what (2 body, 3 wound, 4 light at the foot), width in metres.
            float4 Pillar(float4 q, float time, float L)
            {
                float u = q.x, t = q.y, au = abs(u);
                // Teal and blue have two strong channels: at full strength a broad face of them is white.
                float share = _Shape < 0.5 ? 0.62 : _Shape < 1.5 ? 0.34 : _Shape < 2.5 ? 0.80 : 0.42;
                float3 lit = _BaseColor.rgb * L * share, hot = lerp(_BaseColor.rgb, _Hot.rgb, 0.4) * L * share * 1.5;
                // The storm: a bolt every few seconds, for a blink, each time another one.
                float beat = time / 7.0 + _Seed, since = frac(beat) * 7.0, r = frac(sin(floor(beat) * 12.9898) * 43758.5453);
                float strike = _Shape > 0.5 && _Shape < 1.5 ? exp(-since * 4.5) * (0.5 + 0.5 * step(0.45, frac(since * 8.0))) : 0.0;
                if (q.z > 3.5)
                {
                    // Rays that stand up from the wound in the ground.
                    float an = atan2(u, t + 0.06), rays = LookNLod(float3(an * 0.55 + _Seed, 0.31, time * 0.02)).x;
                    float r0 = length(float2(u, t));
                    return float4(lit * (1.0 + strike * 2.0), pow(saturate(1.0 - r0), 1.4) * saturate(0.45 + rays * 0.9) * 0.85);
                }
                if (q.z > 2.5)
                {
                    // The wound in the clouds: a torn hole, its lit edge, and cloud that is drawn round it.
                    float r1 = length(q.xy), an = atan2(q.y, q.x) - r1 * 2.6 + time * 0.03;
                    float4 swirl = LookNLod(float3(cos(an) * 0.35, sin(an) * 0.35, r1 * 0.5 + _Seed));
                    float torn = 0.34 + 0.20 * swirl.x, hole = smoothstep(torn, torn - 0.07, r1), seam = saturate(1.0 - abs(r1 - torn) * 9.0);
                    float cloud = smoothstep(0.95, 0.30, r1 + 0.35 * swirl.y);
                    float3 c = lerp(lerp(_Dark.rgb * 2.0, lit, saturate(0.45 + swirl.z)), _Dark.rgb * 0.5, hole);
                    c = lerp(c, hot, seam * 0.9) + hot * strike * 1.5 * cloud;
                    return float4(c, max(max(hole * 0.96, seam), cloud * 0.72) * smoothstep(1.0, 0.72, r1));
                }
                float4 big = LookNLod(float3(u * 0.24 + _Seed, t * 2.6 - time * 0.030, time * 0.008));
                float4 fine = LookNLod(float3(u * 0.55 + _Seed, t * 7.0 - time * 0.085, time * 0.016));
                float ends = smoothstep(0.0, 0.02, t);
                if (_Shape < 0.5)
                {
                    // Ember: smoke that billows up, lit from below, with fire in its cracks.
                    float edge = 0.70 + big.x * 0.36 + fine.x * 0.18, body = smoothstep(edge, edge - 0.20, au);
                    float under = saturate(1.05 - t * 1.7 + big.y * 0.5), crack = pow(saturate(1.0 - abs(fine.y) * 3.2), 3.0) * saturate(1.25 - t);
                    float bulge = saturate(1.0 - pow(au / max(edge, 0.05), 2.0));
                    float3 c = lerp(float3(0.050, 0.030, 0.030) * (0.6 + 0.9 * bulge), lit, saturate(under * under * 0.75 * (0.4 + 0.6 * bulge) + crack * 0.8));
                    return float4(lerp(c, hot, crack * under * 0.7), body * lerp(0.97, 0.72, t) * ends);
                }
                if (_Shape < 1.5)
                {
                    // Storm: a veil of charged rain under its cloud, lit at its edges, and the bolt.
                    float edge = 0.78 + big.x * 0.26, body = smoothstep(edge, edge - 0.16, au), rim = smoothstep(edge - 0.42, edge - 0.06, au);
                    float rain = saturate(LookNLod(float3(u * 1.5 + _Seed, t * 0.9 + time * 0.05, 0.3)).x * 1.6);
                    float3 c = lerp(_Dark.rgb * 1.3, lit, saturate(rim * 0.85 + rain * 0.35));
                    float at = 0.40 * Zig(t * 2.3 + r) + 0.20 * Zig(t * 5.9 + r * 3.1) + 0.10 * Zig(t * 13.7 + r * 7.7);
                    float off = abs(u - at), bolt = smoothstep(0.15, 0.07, off) * saturate(strike * 2.2), aura = smoothstep(0.75, 0.1, off) * strike;
                    c = lerp(c + hot * aura, lerp(hot * 2.0, float3(1.0, 1.0, 1.0) * L, smoothstep(0.07, 0.02, off)), bolt);
                    return float4(c, max(body * 0.80, max(bolt, aura * 0.5)) * ends);
                }
                if (_Shape < 2.5)
                {
                    // Void: a column that swallows the light. Only its rim burns, and streams fall down inside it.
                    float edge = 0.82 + big.x * 0.12, body = smoothstep(edge + 0.03, edge - 0.03, au), rim = smoothstep(edge - 0.34, edge - 0.05, au);
                    float fall = pow(saturate(1.0 - abs(LookNLod(float3(u * 0.8 + _Seed, t * 1.4 + time * 0.05, 0.6)).x) * 6.0), 3.0);
                    float3 c = lerp(float3(0.006, 0.003, 0.015), lit, saturate(rim * rim * 1.05 + fall * 0.45));
                    return float4(lerp(c, hot, pow(rim, 6.0) * 0.6), body * 0.97 * ends);
                }
                // Glass: a tall fan of five panes, each with a bright edge and its own height.
                float3 fan = 0;
                float cover = 0;
                [unroll] for (int k = 0; k < 5; k++)
                {
                    float lean = k - 2.0, mid = lean * (0.09 + 0.27 * t), wide2 = 0.17 * (1.15 - 0.5 * t);
                    float top = 0.97 - 0.13 * abs(lean) - 0.04 * (k & 1), side = u - mid, slant = top + side * 0.35 - t;
                    float in0 = smoothstep(wide2, wide2 - 0.015, abs(side)) * smoothstep(0.0, 0.006, slant);
                    float rim2 = saturate(smoothstep(wide2 - 0.060, wide2 - 0.025, abs(side)) + smoothstep(0.022, 0.008, slant));
                    float glint = smoothstep(0.05, 0.0, abs(frac(t * 1.3 + lean * 0.21 - time * 0.03) - 0.5 - side * 0.8));
                    float3 pane = lerp(lerp(_Dark.rgb * 2.5, lit * 0.55, 0.35 + 0.35 * frac(k * 0.618)), hot, saturate(rim2 + glint * 0.7));
                    float hold = in0 * lerp(0.62, 0.98, saturate(rim2 + glint));
                    fan = lerp(fan, pane, hold);
                    cover = 1.0 - (1.0 - cover) * (1.0 - hold);
                }
                return float4(fan / max(cover, 1e-3), cover * ends);
            }

            half4 Frag(V i) : SV_Target
            {
                float time = _Time.y * _Calm + _Seed * 7.3;
                float night = _LookWeather.y;
                // About twice a white wall by day, half of that at night, and half again with reduced effects.
                float L = _Light * LookEyeDim(0.85) * lerp(2.3, 1.6, night) * lerp(0.5, 1.0, saturate(_Calm * 2.0 - 1.0));
                float3 cam = GetCameraPositionWS();
                // Flat faces come from the picture itself, so the meshes need no normals.
                float3 n = normalize(cross(ddy(i.ws), ddx(i.ws)) + 1e-9);
                float3 col = 0;
                float a = 1.0;
                if (_Mode > 3.5)
                {
                    if (i.q.z > 1.5)
                    {
                        float4 sky4 = Pillar(i.q, time, L);
                        col = sky4.rgb;
                        a = sky4.a;
                    }
                    else if (i.q.z < 0.5)
                    {
                        float au = abs(i.q.x), core = smoothstep(0.42, 0.18, au), edge = smoothstep(1.0, 0.66, au);
                        col = lerp(_Dark.rgb, lerp(_BaseColor.rgb, _Hot.rgb, smoothstep(0.16, 0.0, au) * 0.55) * L, core);
                        a = edge * lerp(0.84, 1.0, core) * smoothstep(0.0, 0.05, i.q.y) * smoothstep(1.0, 0.86, i.q.y);
                    }
                    else
                    {
                        float e = abs(i.q.x) + abs(i.q.w);
                        col = lerp(lerp(_BaseColor.rgb, _Hot.rgb, 0.5) * L, _Dark.rgb, smoothstep(0.42, 0.74, e));
                        a = smoothstep(1.0, 0.86, i.q.y);
                    }
                    a *= i.k.z * _Fade;
                }
                else if (_Mode > 2.5 || (_Mode > 0.5 && _Mode < 1.5))
                {
                    // Crystal: a dark body, the family's light where the mesh says it glows and in its veins, a rim.
                    float3 v = normalize(cam - i.ws);
                    if (dot(n, v) < 0.0) n = -n;
                    Light sun = GetMainLight();
                    float ndl = saturate(dot(n, sun.direction));
                    float3 shine = min(sun.color * ndl + float3(0.24, 0.27, 0.34) * lerp(1.0, 0.3, night), 2.5);
                    float g = saturate(i.k.x);
                    float3 body = _Body.rgb * shine + _Dark.rgb * 0.6;
                    float vein = pow(saturate(1.0 - abs(LookNLod(i.os * 0.31 + i.k.y).g) * 5.0), 2.0) * _Vein;
                    float glow = saturate(smoothstep(0.2, 1.0, g) + vein);
                    col = lerp(body, _BaseColor.rgb * L, glow * 0.92);
                    col = lerp(col, lerp(_BaseColor.rgb, _Hot.rgb, 0.7) * L * 1.1, pow(g, 6.0));
                    float rim = pow(1.0 - saturate(dot(n, v)), 2.5);
                    col = lerp(col, _Rim.rgb * lerp(1.0, L, _Rim.a), rim * 0.7);
                    col += sun.color * pow(saturate(dot(n, normalize(v + sun.direction))), 40.0) * 0.45;
                }
                else if (_Mode > 1.5)
                {
                    // A crack: a black gap with the family's light deep in it, hottest where it is still growing.
                    float reach = i.q.x, u = i.q.y;
                    float vis = smoothstep(_Grow + 0.01, _Grow - 0.05, reach) * step(1e-3, _Grow);
                    float core = smoothstep(0.6, 0.0, abs(u)), body = saturate(sqrt(saturate(1.0 - u * u)) * 1.7);
                    float pulse = 0.55 + 0.45 * sin(reach * 22.0 - time * 2.4 + i.q.z * 6.0);
                    float tip = smoothstep(_Grow - 0.2, _Grow - 0.03, reach);
                    col = lerp(_Dark.rgb * 0.5, lerp(_BaseColor.rgb, _Hot.rgb, tip * 0.6) * L * (pulse + tip), core);
                    a = vis * body * 0.94 * _Fade;
                }
                else
                {
                    // The tear.
                    float2 xy = i.os.xy;
                    float t = xy.y / _Half.z + 0.5;
                    float4 big = LookNLod(float3(xy.x * 0.11 + _Seed, xy.y * 0.16, time * 0.045));
                    float4 fine = LookNLod(float3(xy.x * 0.45, xy.y * 0.6 - time * 0.06, time * 0.09 + _Seed));
                    float x = xy.x + (big.x * 0.10 + fine.x * 0.05) * _Rough;
                    float e = 0.05 / _Half.z;
                    float d = Edge(x, t), above = Edge(x, t + e), below = Edge(x, t - e);
                    // A flat step in the outline has no side to measure from: there the seam is where above and below disagree.
                    float cut = step(above * below, 0.0);
                    float inside = smoothstep(0.012, -0.012, d);
                    float seam = saturate(max(exp(-abs(d) * 40.0), cut * 0.9));
                    float3 eye = TransformWorldToObject(cam) - i.os;
                    float2 slide = eye.xy / max(abs(eye.z), 0.6);
                    float3 deep = _Deep.rgb;
                    [unroll] for (int k = 1; k <= 3; k++)
                    {
                        // Three depths behind the tear: they shift against each other as the viewer moves.
                        float2 p = xy - float2(0.0, 0.2) + slide * (0.55 * k);
                        float r = length(p * float2(1.0, 0.55));
                        p = Turn(p, time * (0.14 - 0.03 * k) + 1.6 / (r + 0.6));
                        float cloud = LookNLod(float3(p * 0.13 * k, 0.37 * k + time * 0.012)).x * 0.6 + LookNLod(float3(p * 0.34 * k, 0.71 * k)).y * 0.4;
                        cloud = smoothstep(0.02, 0.72, cloud + 0.16);
                        deep += _BaseColor.rgb * cloud * (0.3 * _Inner / k);
                        float2 grid = p * (1.5 + 0.9 * k), cell = floor(grid), in01 = frac(grid) - 0.5;
                        float shard = step(0.8, LookHash(cell + k * 17.0)) * saturate(1.0 - (abs(in01.x) * 3.4 + abs(in01.y) * 1.5) * 1.7);
                        deep += shard * lerp(_BaseColor.rgb, _Hot.rgb, 0.5) * (0.7 / k);
                    }
                    float heart = exp(-length((xy + slide * 1.2) * float2(1.0, 0.45)) * 1.6);
                    deep += heart * _BaseColor.rgb * _Inner * (0.85 + 0.15 * sin(time * 2.6));
                    // Dark towards the rim: that is what makes it a hole and not a lamp.
                    deep *= L * lerp(0.12, 1.0, saturate(-d * 2.2));
                    deep = lerp(deep, lerp(_BaseColor.rgb, _Hot.rgb, 0.5) * 3.0, saturate(_Flash));
                    float lick = saturate(0.6 + 0.8 * LookNLod(float3(xy.x * 0.25 - sign(xy.x) * time * 0.1, xy.y * 0.3 + time * 0.03, _Seed + 0.3)).z);
                    float halo = exp(-max(d, 0.0) * 3.0) * 0.45 * lick * saturate(_Light + _Flash);
                    float band = smoothstep(0.42, 0.18, d) * 0.92;
                    col = _BaseColor.rgb * L;
                    a = halo;
                    col = lerp(col, _Dark.rgb, band);
                    a = max(a, band);
                    col = lerp(col, deep, inside);
                    a = max(a, inside);
                    col = lerp(col, lerp(_BaseColor.rgb, _Hot.rgb, 0.45) * L * 1.15 + _Hot.rgb * _Flash * 2.0, seam);
                    a = max(a, seam);
                    a *= smoothstep(1.0, 0.8, abs(xy.x) / _Half.x) * smoothstep(1.0, 0.9, abs(xy.y) / _Half.y);
                    // A slit that is all but shut shows nothing but its seam.
                    a *= saturate(_Open * 12.0) * _Fade;
                }
                return half4(col, a);
            }
            ENDHLSL
        }
    }
}
