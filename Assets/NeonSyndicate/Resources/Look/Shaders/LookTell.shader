// Look Revamp, crystal battle: the signs on the ground before an attack lands.
// Two uses in one pass. Plain (the default, _SignA.x below zero): the colour of every corner comes with the mesh, a dark
// colour covers the ground, a bright one glows. Sign (_SignA.x 0 line, 1 ring, 2 cone, set for each sign by a property
// block from BattleFx.Tell.cs): the whole drawing is worked out here from metres on the ground, so it never stretches
// with the shape: a clean edge line with a dark side, a front that runs from the start to the edge as the time runs out,
// and one pattern for each family (Ember cracks that glow from below, Storm threads between standing sparks, Void slabs
// that are levered up, Glass frost ferns and splinters). The light is laid over the picture, never added to it, so it
// keeps its colour on pale sand. tools/look/blender/tell_show.py runs the same maths for proof pictures and
// BattleFx.TellShape.cs the same edge rules for the mesh: change them together.
Shader "NeonSyndicate/Look Tell"
{
    Properties
    {
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        _Strength("Brightness", Range(0,8)) = 2.2
        [MainTexture] _BaseMap("Unused", 2D) = "white" {}
        _SignA("Sign: shape, size, width or half angle", Vector) = (-1,1,1,0)
        _SignB("Sign: edge band, appear, inner size, calm", Vector) = (1,1,1,0)
        _SignT("Sign: fill, snap, gone, time", Vector) = (0,0,0,0)
        _SignF("Sign: family, seed, ahead x, ahead z", Vector) = (0,0,0,1)
        _SignTint("Sign light", Color) = (1,1,1,1)
        _SignHot("Sign hot light", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Name "Tell"
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            Offset -1, -1
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor, _BaseMap_ST;
            float4 _SignA, _SignB, _SignT, _SignF, _SignTint, _SignHot;
            float _Strength;
            CBUFFER_END
            float _LookEye;

            struct A { float4 p : POSITION; float3 n : NORMAL; float4 c : COLOR; float2 uv : TEXCOORD0; float4 uv1 : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; float4 uv1 : TEXCOORD1; float3 ws : TEXCOORD2; };

            #define SIGN_PI 3.14159265

            float H1(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }
            // A calm scatter that C# repeats exactly (TellShape.Node): the standing sparks of Storm are placed with it.
            float2 Jit(float2 c) { return float2(sin(c.x * 2.4 + c.y * 1.7), cos(c.x * 1.3 - c.y * 2.9)); }
            float Tri(float x) { return abs(frac(x) - 0.5) * 4.0 - 1.0; }
            float VNoise(float2 p)
            {
                float2 i = floor(p), f = p - i;
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(H1(i), H1(i + float2(1.0, 0.0)), f.x), lerp(H1(i + float2(0.0, 1.0)), H1(i + float2(1.0, 1.0)), f.x), f.y);
            }

            // Where a point lies in its sign: q metres inside the edge (negative outside), s metres along the edge,
            // u from the start (0) to where it lands (1), mid the place things are pulled to. The same as TellShape.Edge.
            void SignEdge(float2 p, out float q, out float s, out float u, out float2 mid)
            {
                float a = _SignA.y, b = _SignA.z;
                if (_SignA.x < 0.5)
                {
                    float h = b * 0.5;
                    q = p.x + h; s = p.y;
                    float q2 = h - p.x, q3 = a - p.y, q4 = p.y;
                    if (q2 < q) { q = q2; s = p.y + 97.3; }
                    if (q3 < q) { q = q3; s = p.x + h + 211.7; }
                    if (q4 < q) { q = q4; s = p.x + h + 331.1; }
                    u = p.y / a;
                    mid = float2(0.0, p.y);
                }
                else if (_SignA.x < 1.5)
                {
                    float r = length(p);
                    q = a - r;
                    s = (atan2(p.x, p.y) + SIGN_PI) * a;
                    u = r / a;
                    mid = float2(0.0, 0.0);
                }
                else
                {
                    float r = length(p), phi = atan2(p.x, p.y);
                    float w = clamp(b - abs(phi), -SIGN_PI * 0.5, SIGN_PI * 0.5);
                    q = a - r;
                    s = (phi + b) * a;
                    float qs = r * sin(w);
                    if (qs < q) { q = qs; s = r * cos(w) + (phi > 0.0 ? 97.3 : 211.7); }
                    u = r / a;
                    mid = float2(0.0, 0.6 * a);
                }
            }

            // Lays a colour over what is there (kept premultiplied).
            void Lay(inout float4 o, float3 c, float a)
            {
                a = saturate(a);
                o.rgb = o.rgb * (1.0 - a) + c * a;
                o.a = o.a + a * (1.0 - o.a);
            }

            // Broken ground: the distance to the nearest crack in cells, and a number for the plate.
            float Cracks(float2 g, out float id)
            {
                float2 n = floor(g), f = g - n;
                float f1 = 9.0, f2 = 9.0;
                id = 0.0;
                for (int j = -1; j <= 1; j++)
                    for (int i = -1; i <= 1; i++)
                    {
                        float2 c = n + float2(i, j);
                        float2 r = float2(i, j) + float2(H1(c), H1(c + 17.31)) - f;
                        float dd = dot(r, r);
                        if (dd < f1) { f2 = f1; f1 = dd; id = H1(c + 5.7); }
                        else if (dd < f2) f2 = dd;
                    }
                return sqrt(f2) - sqrt(f1);
            }

            float2 Node(float2 c) { return (c + 0.5 + 0.3 * Jit(c)) * 0.8; }

            float CellOf(float cell)
            {
                // Around a ring the cells are fitted so that no half cell is left at the seam (TellShape.Cell).
                if (_SignA.x > 0.5 && _SignA.x < 1.5)
                {
                    float per = 2.0 * SIGN_PI * _SignA.y;
                    return per / max(1.0, round(per / cell));
                }
                return cell;
            }

            // Ember: the ground cracks open and glows from below; heat runs along the cracks towards the edge.
            void Ember(inout float4 o, float2 p, float2 par, float u, float w, float lit, float px, float E)
            {
                float id, id2;
                float e0 = Cracks(p / 0.7, id) * 0.35;
                float e1 = Cracks((p + par) / 0.7, id2) * 0.35;
                // Cracks break off and thin out; in the calm middle only a few short ones are left.
                float wide = lerp(0.3, 1.0, w) * saturate(VNoise(p * 1.3 + float2(3.1, 7.7)) * 3.0 - 0.75 - (1.0 - w) * 1.3) * 1.25;
                float there = saturate(wide * 8.0);
                Lay(o, float3(0.02, 0.006, 0.0), 0.30 * id * w);
                float open = (1.0 - smoothstep(0.022 * wide, 0.022 * wide + px, e0)) * there;
                Lay(o, float3(0.012, 0.004, 0.0), open * 0.9 * (0.3 + 0.7 * w));
                float heat = 0.62 + 0.38 * sin(u * _SignA.y * 5.0 - _SignT.w * 8.0 + id * 2.0);
                float k = lerp(0.30, 1.0, lit) * heat * (0.2 + 0.8 * w);
                // The glow is read a little to the far side (par): it sits below the ground, so the near wall stays dark.
                float halo = exp(-e1 / (0.045 * wide + 0.004)) * there;
                float body = (1.0 - smoothstep(0.011 * wide, 0.030 * wide + px, e1)) * there;
                float core = (1.0 - smoothstep(0.006 * wide, 0.010 * wide + px, e1)) * there;
                Lay(o, float3(0.9, 0.08, 0.01) * E, halo * 0.42 * k * w);
                Lay(o, _SignTint.rgb * 2.0 * E, body * k);
                Lay(o, _SignHot.rgb * 2.3 * E, core * k * lerp(0.4, 1.0, lit));
            }

            // Storm: thin bright threads jump between small standing sparks; the ground between them is dark and wet.
            void Storm(inout float4 o, float2 p, float w, float lit, float px, float E)
            {
                float2 n = floor(p / 0.8);
                float fil = 9.0, dot0 = 9.0;
                float tick = floor(_SignT.w * lerp(10.0, 4.0, _SignB.w));
                for (int j = -1; j <= 1; j++)
                    for (int i = -1; i <= 1; i++)
                    {
                        float2 c = n + float2(i, j);
                        float2 a = Node(c);
                        dot0 = min(dot0, length(p - a));
                        for (int k = 0; k < 2; k++)
                        {
                            float2 b = Node(c + (k == 0 ? float2(1.0, 0.0) : float2(0.0, 1.0)));
                            // Which threads exist at all (few in the calm middle) and which of them jump right now.
                            float there = step(H1(c * 1.7 + k * 31.0), lerp(-0.25, 0.85, w));
                            float on = step(H1(c + k * 13.0 + tick * 0.37), lerp(0.10, 0.6, lit));
                            float2 ab = b - a;
                            float len = max(length(ab), 0.001);
                            float2 dir = ab / len, rel = p - a;
                            float along = dot(rel, dir), side = dir.x * rel.y - dir.y * rel.x;
                            float t = saturate(along / len);
                            float ph = H1(c + k * 5.0 + tick) * 6.0;
                            float off = (0.045 * Tri(t * len * 2.3 + ph) + 0.03 * Tri(t * len * 6.1 + ph * 1.7)) * smoothstep(0.0, 0.15, t) * (1.0 - smoothstep(0.85, 1.0, t));
                            float ex = max(max(-along, along - len), 0.0);
                            float dd = sqrt((side - off) * (side - off) + ex * ex);
                            fil = min(fil, dd + (1.0 - there * on) * 9.0);
                        }
                    }
                float glow = lerp(0.6, 1.0, lit);
                Lay(o, _SignTint.rgb * 1.5 * E, exp(-fil / 0.045) * 0.6 * glow);
                Lay(o, _SignHot.rgb * 2.5 * E, (1.0 - smoothstep(0.010, 0.014 + px, fil)) * glow);
                // The foot of every standing spark: a small dot from the start, a bright one once the front has passed.
                // None in the calm middle, where no spark stands.
                float mid = saturate((w - 0.25) / 0.75);
                Lay(o, _SignTint.rgb * 1.5 * E, exp(-dot0 / 0.08) * 0.6 * lerp(0.35, 1.0, lit) * mid);
                float rad = lerp(0.03, 0.045, lit);
                Lay(o, lerp(_SignTint.rgb * 0.9, _SignHot.rgb * 2.5, lit) * E, (1.0 - smoothstep(rad, rad + px, dot0)) * mid);
            }

            void Slabs(inout float4 o, float q, float s, float lit, float px, float E, float q0, float q1, float cell, float chance, float row)
            {
                float rs = clamp(_SignB.x / 1.2, 0.45, 1.0);
                q0 *= rs; q1 *= rs;
                cell = CellOf(cell * rs);
                if (q1 > _SignB.z * 0.85) return;
                float sr = s + row * 0.37 * cell;
                float i = floor(sr / cell), f = sr - i * cell;
                if (H1(float2(i, row * 7.0 + 1.0)) > chance) return;
                if (row > 0.5) q1 = q1 - (q1 - q0) * 0.4 * H1(float2(i + 11.0, row * 3.0));
                float inS = min(f - 0.03, cell - 0.03 - f), inQ = min(q - q0, q1 - q);
                float m = smoothstep(0.0, px, min(inS, inQ));
                // Deeper into shadow towards the middle: the slab tips that way.
                float deep = saturate((q - q0) / (q1 - q0));
                // A sign as wide as a room is told by its rim: its inner rows are thin, so that whoever stands on it is seen.
                float thin = row > 0.5 ? lerp(1.0, 0.45, saturate((_SignA.y - 4.0) / 6.0)) : 1.0;
                Lay(o, float3(0.012, 0.006, 0.022), m * lerp(0.78, 0.96, deep) * thin);
                if (row > 0.5)
                {
                    float rim = (1.0 - smoothstep(0.014, 0.014 + px, q - q0)) + 0.5 * (1.0 - smoothstep(0.008, 0.008 + px, inS));
                    Lay(o, _SignTint.rgb * 1.8 * E, m * saturate(rim) * lerp(0.3, 1.0, lit));
                }
            }

            // Void: black slabs along the edge (the first row is real and stands up, the mesh brings it), smaller ones
            // further in, and grit that drifts to the middle.
            void Void(inout float4 o, float2 p, float q, float s, float2 mid, float w, float lit, float px, float E)
            {
                Slabs(o, q, s, lit, px, E, 0.10, 0.62, 0.75, 1.0, 0.0);
                Slabs(o, q, s, lit, px, E, 0.72, 1.10, 0.60, 0.75, 1.0);
                Slabs(o, q, s, lit, px, E, 1.18, 1.48, 0.46, 0.45, 2.0);
                float2 to = mid - p;
                float2 pa = p - to / max(length(to), 0.05) * (_SignT.w * 0.35);
                float2 c = floor(pa / 0.2);
                if (H1(c) < 0.16 && q > 0.08)
                {
                    float2 at = (c + 0.25 + 0.5 * float2(H1(c + 3.0), H1(c + 9.0))) * 0.2;
                    float r = length(pa - at);
                    Lay(o, lerp(_SignTint.rgb * 1.2, _SignHot.rgb * 1.6, H1(c + 1.0)) * E, (1.0 - smoothstep(0.011, 0.013 + px, r)) * 0.85 * (0.1 + 0.9 * saturate((w - 0.25) / 0.75)));
                }
            }

            // Glass: frost ferns grow inward from the edge (the splinters at their feet are real, the mesh brings them).
            void Glass(inout float4 o, float q, float s, float lit, float px, float E)
            {
                float cell = CellOf(0.5);
                float i0 = floor(s / cell), qq = q - 0.07, best = 9.0;
                for (int d = -1; d <= 1; d++)
                {
                    float ci = i0 + d;
                    float s0 = (ci + 0.5 + 0.3 * sin(ci * 7.3)) * cell;
                    float len = min(min(_SignB.x, 1.0) * (0.5 + 0.5 * H1(float2(ci, 3.1))), _SignB.z * 0.8);
                    float a = abs(s - s0);
                    if (qq < 0.0 || qq > len) continue;
                    best = min(best, a);
                    float kq = floor(qq / 0.10);
                    for (int m = 0; m < 3; m++)
                    {
                        float qk = (kq - m) * 0.10;
                        if (qk < 0.0) continue;
                        float reach = min(0.2, 0.5 * (len - qk)) * 0.707, along = qq - qk;
                        if (along <= reach) best = min(best, abs(a - along) * 0.707);
                    }
                }
                // A dark cold bed under the ferns (white on pale sand is not read without it), a breath of frost on the edge.
                Lay(o, float3(0.01, 0.03, 0.06), 0.5 * (1.0 - smoothstep(0.5 * _SignB.x, 1.3 * _SignB.x, q)));
                Lay(o, _SignTint.rgb * 1.1 * E, 0.25 * exp(-max(q, 0.0) / 0.10));
                float fern = 1.0 - smoothstep(0.005, 0.007 + px, best);
                Lay(o, lerp(_SignTint.rgb * 1.2, _SignHot.rgb * 2.1, lit) * E, fern * lerp(0.55, 1.0, lit));
            }

            V Vert(A i)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(i);
                float3 p = i.p.xyz;
                if (_SignA.x > -0.5 && i.uv1.x > 0.5)
                {
                    // A raised piece: its corners carry the way up in metres, how far it stands is decided here.
                    float fam = _SignF.x, fill = _SignT.x, snap = _SignT.y, time = _SignT.w, seed = i.uv1.z;
                    float grow = 1.0;
                    if (fam < 0.5) grow = (0.4 + 0.6 * fill) * (0.6 + 0.4 * sin(time * (9.0 + 7.0 * seed) + seed * 40.0));
                    else if (fam < 1.5) grow = 0.7 + 0.3 * step(0.5, H1(float2(seed * 91.0, floor(time * 10.0))));
                    else if (fam < 2.5) grow = (0.25 + 0.75 * fill) * (1.0 - snap * snap);
                    else grow = 0.3 + 0.7 * fill + 0.2 * snap;
                    p += i.n * (grow * (1.0 - _SignT.z));
                }
                o.pos = TransformObjectToHClip(p);
                o.ws = TransformObjectToWorld(p);
                o.c = i.c * _BaseColor;
                o.uv = i.uv;
                o.uv1 = i.uv1;
                return o;
            }

            half4 Frag(V i) : SV_Target
            {
                // The eye opens at night: painted light goes down with it, or every sign would burn out white.
                float E = pow(max(_LookEye, 1.0), -0.7);
                if (_SignA.x < -0.5)
                {
                    // Cover by alpha, light by colour: a dark corner darkens the ground, a bright one adds its light on top.
                    return half4(i.c.rgb * i.c.a * (_Strength * E), i.c.a);
                }
                float2 p = i.uv;
                float q, s, u;
                float2 mid;
                SignEdge(p, q, s, u, mid);
                float fam = _SignF.x, fill = _SignT.x, snap = _SignT.y, gone = _SignT.z;
                float px = 0.5 * (length(ddx(p)) + length(ddy(p)));
                float fq = fwidth(q);
                float front = (u - fill) * _SignA.y;
                float lit = 1.0 - smoothstep(-0.02, 0.02, front);
                float away = (1.0 - gone) * (1.0 - gone) * _SignB.y;
                float4 o = float4(0.0, 0.0, 0.0, 0.0);
                float3 tint = _SignTint.rgb, hot = _SignHot.rgb;

                if (i.uv1.x > 0.5)
                {
                    // Raised pieces: tip runs from the foot (0) to the top (1), side across the piece.
                    float tip = i.uv1.y, side = i.uv1.w;
                    if (fam < 0.5) Lay(o, lerp(hot * 2.3, tint * 1.6, tip) * E, (1.0 - tip * tip) * lerp(0.5, 1.0, lit));
                    else if (fam < 1.5)
                    {
                        float core = 1.0 - abs(side * 2.0 - 1.0);
                        Lay(o, lerp(tint * 1.6, hot * 2.6, core) * E, core * (1.0 - 0.6 * tip) * lerp(0.25, 1.0, lit));
                    }
                    else if (fam < 2.5)
                    {
                        Lay(o, float3(0.02, 0.012, 0.035), 1.0);
                        float rim = max(smoothstep(0.955, 0.975, tip), 0.6 * smoothstep(0.46, 0.49, abs(side - 0.5)));
                        Lay(o, tint * 1.9 * E, rim * lerp(0.35, 1.0, lit));
                    }
                    else
                    {
                        Lay(o, tint * 0.8 * E, 0.7 * (1.0 - 0.4 * tip));
                        Lay(o, hot * 2.3 * E, step(side, 0.22));
                    }
                    return half4(o.rgb * away, o.a * away);
                }

                // The edge band carries the pattern, the middle stays calm so that bodies in it are read (TellShape.Weight).
                float band = _SignB.x;
                // The pattern steps back behind the fighters: strong at the rim, a breath of it in the middle.
                float w = 0.70 * (1.0 - 0.88 * smoothstep(0.5 * band, 1.2 * band, q));
                float inside = smoothstep(-px, 0.0, q);

                // The bed: the ground goes dark, more so along the edge (the dark side of the line).
                float bedA = (fam < 0.5 ? 0.42 : fam < 1.5 ? 0.62 : 0.40) * lerp(1.0, 0.55, saturate((_SignA.y - 4.0) / 6.0));
                float3 bed = fam < 0.5 ? float3(0.03, 0.008, 0.0) : fam < 1.5 ? float3(0.004, 0.02, 0.03) : fam < 2.5 ? float3(0.012, 0.004, 0.03) : float3(0.01, 0.03, 0.06);
                // The line is 7 cm wide and never thinner than two pixels, so it holds at a flat angle and far away.
                float we = clamp(max(0.07, 2.0 * fq), 0.07, 0.6) * (1.0 + 1.5 * snap);
                float darkIn = (1.0 - smoothstep(we, we + max(0.22, 3.0 * fq), q)) * 0.65;
                Lay(o, bed, inside * max(bedA * 0.72 * (0.30 + 0.70 * w), darkIn));
                // What the front has passed keeps a breath of the family's colour.
                Lay(o, tint * 0.9 * E, inside * lit * 0.05);

                float3 eye = normalize(_WorldSpaceCameraPos - i.ws);
                float2 ah = _SignF.zw, vl = float2(eye.x * ah.y - eye.z * ah.x, eye.x * ah.x + eye.z * ah.y);
                float2 par = vl * (-0.025 / max(eye.y, 0.25));
                par *= min(1.0, 0.045 / max(length(par), 0.0001));

                if (q > 0.0)
                {
                    if (fam < 0.5) Ember(o, p, par, u, w, lit, px, E);
                    else if (fam < 1.5) Storm(o, p, w, lit, px, E);
                    else if (fam < 2.5) Void(o, p, q, s, mid, w, lit, px, E);
                    else Glass(o, q, s, lit, px, E);
                }

                // The front: how long until it lands. It runs from the start to the edge and meets it when the blow falls.
                if (fill > 0.001 && fill < 0.999)
                {
                    Lay(o, tint * 1.4 * E, inside * 0.25 * exp(min(front, 0.0) * 7.0) * step(front, 0.0));
                    Lay(o, tint * 1.8 * E, inside * (1.0 - smoothstep(0.025, 0.03 + px, abs(front))));
                    Lay(o, hot * 2.2 * E, inside * (1.0 - smoothstep(0.006, 0.01 + px, abs(front))));
                }

                // The edge: where it hurts. One unbroken line with a dark side within and without. In the last 0.15 s it
                // snaps: wider and hotter, and nothing else flashes.
                Lay(o, float3(0.0, 0.0, 0.0), 0.8 * smoothstep(-0.06, -0.01, q) * (1.0 - inside));
                float edge = inside * (1.0 - smoothstep(we, we + px, q));
                Lay(o, lerp(tint * 1.6, lerp(tint, hot, 0.45) * 2.0, snap) * E, edge);
                return half4(o.rgb * away, o.a * away);
            }
            ENDHLSL
        }
    }
}
