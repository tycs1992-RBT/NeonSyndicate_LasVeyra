using UnityEngine;
using K = NeonSyndicate.BigKit;
using S = NeonSyndicate.BigShapes;
using G = NeonSyndicate.GreatShapes;

namespace NeonSyndicate
{
    /// <summary>The first three great attacks: the sweeping ray, the rift between two walls, the whirl.</summary>
    public static partial class GreatFx
    {
        /// <summary>
        /// The great attack of a pet (0 Thousand Facets, 1 Kiln Fall, 2 Eye of the Gale, 3 The Long Hunt, 4 Nightfall) in the
        /// crystal of a heart. Times are those of the design for a length of Length(pet) and stretch with seconds.
        /// </summary>
        public static void Attack(int pet, WarFamily f, Vector3 at, Vector3 dir, float reach, float worth01, float seconds)
        {
            if (BattleFx.Root == null) return;
            try
            {
                K.Owner = Mine;
                pet = Mathf.Clamp(pet, 0, 4);
                dir = Flat(dir);
                at = K.G(at);
                float k = seconds > 0.5f ? seconds / Lengths[pet] : 1f, big = 0.85f + 0.15f * Mathf.Clamp01(worth01);
                switch (pet)
                {
                    case 0: Facets(f, at, dir, Mathf.Max(8f, reach), k, big); break;
                    case 1: KilnFall(f, at, dir, Mathf.Max(8f, reach), k, big); break;
                    case 2: Gale(f, at, dir, Mathf.Max(6f, reach), k, big); break;
                    case 3: Hunt(f, at, dir, Mathf.Max(6f, reach), k, big); break;
                    default: Nightfall(f, at, dir, Mathf.Max(6f, reach), k, big); break;
                }
            }
            catch (System.Exception e) { Log.Warn("Great attack: attack " + pet + " failed: " + e.Message); }
        }

        /// <summary>One ray that turns about the up axis through its own foot.</summary>
        private static void Ray(Material mat, float delay, Vector3 from, Vector3 way, float wide, float length, float seconds, float degrees, Color col, float flick)
        {
            Quaternion rot = K.Along(way);
            K.Add(S.Column(), mat, delay, K.Stay, from, from, 0.1f, Mathf.Max(0.05f, seconds - 0.1f), 0.16f, K.Thin, new Vector3(wide, length, wide), rot, col);
            K.From(new Vector3(wide * 0.3f, length * 0.12f, wide * 0.3f));
            K.Spin(Quaternion.Inverse(rot) * Vector3.up, degrees / Mathf.Max(0.1f, seconds));
            if (flick > 0f) K.Flicker(flick);
        }

        /// <summary>
        /// THOUSAND FACETS. 0.8 s: one ray 3 m wide and reach long leaves his palms, a second one the maw of the sire; both sweep
        /// 140 degrees from left to right until 3.0 s and score the ground. 3.0 to 3.6 s: the cut ground bursts into prisms.
        /// </summary>
        private static void Facets(WarFamily f, Vector3 at, Vector3 dir, float reach, float k, float big)
        {
            float t0 = 0.8f * k, t1 = 3.0f * k, sweep = t1 - t0;
            Vector3 up = Vector3.up, palms = at + up * 1.5f + dir * 0.9f, maw = Mouth ?? at - dir * 2.6f + up * 8.0f, d0 = Yawed(dir, -70f);
            // The charge in his hands, then the two rays.
            K.Add(S.Ball(), Light, t0 - 0.3f * k, K.Stay, palms, palms, 0.3f * k, 0f, 0.2f, K.Swell, Vector3.one * 0.5f, Quaternion.identity, K.Light(f, 0.9f, true));
            K.From(Vector3.one * 1.8f);
            K.At(Mathf.Max(0f, t0 - 0.3f * k), K.CueInward, f, palms, up, 3f, 14);
            K.At(t0, K.CueRing, f, palms, d0, 3.2f, 1);
            K.At(t0, K.CueGlint, f, palms + dir * 2f, Vector3.zero, 26f, 8);
            Ray(BigMats.Fire(false), t0, palms, d0, 1.15f, reach, sweep, 140f, K.Light(f, 0.85f, false), 0.12f);
            Ray(BigMats.Fire(true), t0, palms, d0, 0.42f, reach * 0.98f, sweep, 140f, K.Light(f, 1f, true), 0.2f);
            Vector3 far = at + d0 * (reach * 0.55f), slant = far - maw;
            Ray(BigMats.Fire(false), t0 + 0.05f, maw, slant, 0.8f, slant.magnitude * 1.04f, sweep - 0.05f, 140f, K.Light(f, 0.7f, false), 0.2f);
            Ray(BigMats.Fire(true), t0 + 0.05f, maw, slant, 0.28f, slant.magnitude * 1.02f, sweep - 0.05f, 140f, K.Light(f, 1f, true), 0.25f);
            // What the ray leaves behind: glowing scores, then prisms that burst out of them from left to right.
            Material lit = BigMats.Lit(f), stone = BigMats.Stone(f);
            int steps = BattleFx.Calm ? 8 : 15;
            for (int i = 0; i < steps; i++)
            {
                float u = i / (float)(steps - 1), t = t0 + sweep * u;
                Vector3 d = Yawed(dir, -70f + 140f * u);
                for (int j = 0; j < 3; j++)
                {
                    float r = reach * (j == 0 ? 0.26f : j == 1 ? 0.55f : 0.86f) * (0.92f + 0.16f * K.Rnd(i * 7 + j));
                    Vector3 spot = K.G(at + d * r);
                    K.Add(S.Crack(), Light, t, K.Stay, spot, spot, 0.12f, t1 - t + 0.25f, 0.5f, K.Fade, new Vector3(2.6f, 1f, 2.6f), Quaternion.Euler(0f, i * 47f + j * 90f, 0f), K.Light(f, 0.85f, true));
                    K.From(new Vector3(0.3f, 1f, 0.3f));
                    if (j == 1) K.At(t, K.CueShards, f, spot + up * 0.3f, (up + d * 0.6f) * 7f, 0.22f, 3);
                    float tb = t1 + 0.022f * i + 0.04f * j, high = (j == 1 && i % 3 == 0 ? 5.2f : 2.2f + 2.2f * K.Rnd(i * 5 + j * 3)) * big;
                    Vector3 lean = (up + d * 0.35f + Side(d) * ((K.Rnd(i + j * 11) - 0.5f) * 0.6f)).normalized;
                    K.Add(j == 1 && i % 3 == 0 ? S.Spike() : Kind(f), (i + j) % 2 == 0 ? lit : stone, tb, K.Rise, spot - lean * high, spot - lean * (high * 0.05f), 0.13f, 0.28f, 0.7f, K.Scatter, Vector3.one * high, Turn(lean, Side(d)), Color.white);
                    K.Via(lean * 7f + d * 4f);
                    K.Spin(new Vector3(0.5f, 0.2f, 0.8f), 240f);
                    if (j != 0 && i % 2 == 0) K.At(tb + 0.05f, K.CueShards, f, spot + up * 0.5f, lean * 10f, 0.26f, 4);
                }
            }
            K.At(t1, K.CueGlint, f, at + dir * (reach * 0.4f) + up * 3f, Vector3.zero, 34f, 9);
            K.At(t1 + 0.1f, K.CueMotes, f, at + dir * (reach * 0.4f) + up, up * 6f, 0.24f, 24);
        }

        /// <summary>
        /// KILN FALL. 1.4 s: the fists land 2.6 m before him. A glowing rift 8 m wide runs forward to reach in 0.55 s and a wall
        /// stands on each edge for 4 s: fire and blades (Ember), bolts and prongs (Storm), hanging blocks (Void), panes (Glass).
        /// </summary>
        private static void KilnFall(WarFamily f, Vector3 at, Vector3 dir, float reach, float k, float big)
        {
            float hit = 1.4f * k, run = 0.55f, stand = 4f, half = 5.5f * Mathf.Clamp(reach / 30f, 0.6f, 1.3f);
            Vector3 up = Vector3.up, right = Side(dir), p0 = K.G(at + dir * 2.6f);
            Quaternion face = Quaternion.LookRotation(dir, up);
            PetUnleashFx.Peak(f, p0, 7f, 10f, hit);
            K.At(hit, K.CueGlint, f, p0 + up * 2f, Vector3.zero, 30f, 9);
            // The rift: a wide glow, a hot heart, and tongues that stand in it.
            K.Add(G.Rift(), Light, hit, K.Stay, p0, p0, run, stand, 0.9f, K.Fade, new Vector3(half * 2f, 1f, reach), face, K.Light(f, 0.6f, false));
            K.From(new Vector3(half * 2f, 1f, 1.5f));
            K.Add(G.Rift(), Light, hit + 0.03f, K.Stay, p0 + up * 0.03f, p0 + up * 0.03f, run, stand - 0.3f, 0.7f, K.Fade, new Vector3(half * 0.8f, 1f, reach * 0.97f), face, K.Light(f, 1f, true));
            K.From(new Vector3(half * 0.8f, 1f, 1.2f));
            K.Flicker(0.25f);
            int n = BattleFx.Calm ? 6 : 10;
            Material stone = BigMats.Stone(f), lit = BigMats.Lit(f);
            for (int i = 0; i < n; i++)
            {
                float z = 1.5f + i * (reach - 3.5f) / (n - 1), t = hit + 0.05f + run * (z / reach);
                Vector3 mid = K.G(p0 + dir * z);
                K.Add(S.Flame(), BigMats.Fire(true), t, K.Stay, mid, mid, 0.14f, stand - 0.6f, 0.5f, K.Thin, new Vector3(1.6f, 1.5f + K.Rnd(i + 3), 1.6f), Quaternion.Euler(0f, i * 70f, 0f), K.Light(f, 0.8f, true));
                K.Flicker(0.6f);
                if (i % 3 == 1) PetUnleashFx.Cracks(f, mid, half * 1.5f, t, 0.2f, stand - 1f, 0.6f);
                for (int s = -1; s <= 1; s += 2)
                {
                    int seed = i * 13 + (s > 0 ? 5 : 90);
                    Vector3 foot = K.G(mid + right * (s * half * (0.96f + 0.1f * K.Rnd(seed)))), outward = right * s;
                    float high = (5.2f + 2.8f * K.Rnd(seed + 1)) * big;
                    Wall(f, stone, lit, foot, dir, outward, high, t, stand, seed);
                    if (i % 2 == 0) K.At(t, K.CueShards, f, foot + up * 0.4f, (up + outward * 0.4f) * 9f, 0.24f, 4);
                }
            }
            K.At(hit + run, K.CueMotes, f, p0 + dir * (reach * 0.5f) + up, up * 7f, 0.24f, 24);
        }

        /// <summary>One post of a wall on the edge of the rift, in the language of its heart.</summary>
        private static void Wall(WarFamily f, Material stone, Material lit, Vector3 foot, Vector3 dir, Vector3 outward, float high, float t, float stand, int seed)
        {
            Vector3 up = Vector3.up, lean = (up + outward * 0.14f + dir * ((K.Rnd(seed + 2) - 0.5f) * 0.3f)).normalized;
            switch (f)
            {
                case WarFamily.Ember:
                    K.Add(S.Flame(), BigMats.Fire(false), t, K.Stay, foot, foot, 0.14f, stand, 0.6f, K.Thin, new Vector3(4.4f, high, 4.4f), Quaternion.Euler(0f, seed * 37f, 0f), K.Light(f, 0.95f, false));
                    K.From(new Vector3(4.4f, 0.6f, 4.4f));
                    K.Flicker(0.5f);
                    K.Add(S.Flame(), BigMats.Fire(true), t + 0.04f, K.Stay, foot, foot, 0.14f, stand - 0.2f, 0.5f, K.Thin, new Vector3(2.2f, high * 0.55f, 2.2f), Quaternion.Euler(0f, seed * 71f, 0f), K.Light(f, 0.9f, true));
                    K.Flicker(0.6f);
                    K.Add(S.Blade(), stone, t, K.Rise, foot - lean * 2.6f, foot - lean * 0.1f, 0.14f, stand, 0.5f, K.Sink, Vector3.one * (1.7f + 1.2f * K.Rnd(seed + 4)), Turn(lean, outward), Color.white);
                    break;
                case WarFamily.Storm:
                    K.Add(S.Bolt(), Light, t, K.Stay, foot, foot, 0.06f, stand, 0.3f, K.Fade, new Vector3(7f, high * 1.15f, 7f), Quaternion.Euler(0f, seed * 37f, 0f), K.Light(f, 1f, true));
                    K.Flicker(0.85f);
                    K.Add(S.Bolt(), Light, t + 0.05f, K.Stay, foot + dir * 1.4f, foot + dir * 1.4f, 0.06f, stand, 0.3f, K.Fade, new Vector3(12f, high * 0.8f, 12f), Quaternion.Euler(0f, seed * 37f + 90f, 0f), K.Light(f, 0.8f, false));
                    K.Flicker(0.9f);
                    K.Add(S.Prong(), lit, t, K.Rise, foot - lean * 3.4f, foot - lean * 0.1f, 0.14f, stand, 0.5f, K.Sink, Vector3.one * (2.6f + 1.2f * K.Rnd(seed + 4)), Turn(lean, outward), Color.white);
                    break;
                case WarFamily.Void:
                    for (int b = 0; b < 3; b++)
                    {
                        Vector3 hang = foot + up * (1.3f + 2.1f * b) * (high / 6.5f) + outward * (0.3f * b);
                        K.Add(S.Block(), b == 1 ? lit : stone, t + 0.07f * b, K.Rise, foot - up * 1.5f, hang, 0.3f, stand - 0.07f * b, 0.5f, K.Drop, Vector3.one * (2.1f - 0.45f * b), Quaternion.Euler(seed * 11f, seed * 37f, b * 40f), Color.white);
                        K.Spin(up, 50f - 30f * b);
                    }
                    K.Add(S.Column(), BigMats.Fire(false), t, K.Stay, foot, foot, 0.14f, stand, 0.5f, K.Thin, new Vector3(0.45f, high * 1.1f, 0.45f), Quaternion.identity, K.Light(f, 0.6f, false));
                    break;
                default:
                    K.Add(S.Pane(), lit, t, K.Rise, foot - lean * high, foot - lean * (high * 0.04f), 0.13f, stand, 0.5f, K.Sink, Vector3.one * high, Turn(lean, outward), Color.white);
                    K.Add(S.Pane(), stone, t + 0.05f, K.Rise, foot + dir * 1.5f - lean * high * 0.6f, foot + dir * 1.5f + outward * 0.5f, 0.13f, stand, 0.5f, K.Sink, Vector3.one * (high * 0.6f), Turn((lean + dir * 0.2f).normalized, outward + dir * 0.4f), Color.white);
                    K.Add(S.Column(), BigMats.Fire(false), t, K.Stay, foot, foot, 0.14f, stand, 0.5f, K.Thin, new Vector3(0.5f, high * 1.2f, 0.5f), Quaternion.identity, K.Light(f, 0.4f, true));
                    break;
            }
        }

        /// <summary>
        /// EYE OF THE GALE. 0.8 to 3.2 s: a whirl of reach radius and 8 m height turns round him (arms of light on the floor, three
        /// walls of streaks, crystal carried round in quarter circles). 3.2 to 4.2 s: nine bolts from her eye, 11 m up, one after
        /// another, then the whirl lets go as one ring.
        /// </summary>
        private static void Gale(WarFamily f, Vector3 at, Vector3 dir, float reach, float k, float big)
        {
            float t0 = 0.8f * k, t1 = 3.2f * k, run = t1 - t0, high = 8f * big;
            Vector3 up = Vector3.up, eye = at + up * 11f;
            K.At(t0, K.CueRing, f, at + up * 0.2f, up, reach * 0.5f, 1);
            K.Add(G.Swirl(), Light, t0, K.Stay, at, at, 0.5f, run - 0.1f, 0.6f, K.Fade, new Vector3(reach, 1f, reach), Quaternion.identity, K.Light(f, 0.6f, false));
            K.From(new Vector3(reach * 0.15f, 1f, reach * 0.15f));
            K.Spin(up, 110f);
            K.Add(G.Swirl(), Light, t0 + 0.1f, K.Stay, at + up * 0.04f, at + up * 0.04f, 0.4f, run - 0.2f, 0.5f, K.Fade, new Vector3(reach * 0.5f, 1f, reach * 0.5f), Quaternion.identity, K.Light(f, 0.85f, true));
            K.From(new Vector3(reach * 0.1f, 1f, reach * 0.1f));
            K.Spin(up, 200f);
            for (int w = 0; w < 3; w++)
            {
                float r = reach * (w == 0 ? 1f : w == 1 ? 0.62f : 0.3f), h = high * (w == 0 ? 1f : w == 1 ? 0.8f : 1.2f);
                K.Add(G.Gale(), Light, t0 + 0.08f * w, K.Stay, at, at, 0.5f, run - 0.2f, 0.6f, K.Swell, new Vector3(r, h, r), Quaternion.Euler(0f, w * 77f, 0f), K.Light(f, w == 2 ? 0.9f : 0.7f, w == 2));
                K.From(new Vector3(r * 0.3f, h * 0.2f, r * 0.3f));
                K.Spin(up, w == 0 ? 85f : w == 1 ? 130f : 210f);
            }
            // Crystal that the whirl carries: each piece goes round in quarter circles and climbs.
            Material stone = BigMats.Stone(f), lit = BigMats.Lit(f);
            int count = BattleFx.Calm ? 7 : 14;
            for (int i = 0; i < count; i++)
            {
                float r = 4.5f + (reach - 7f) * K.Rnd(i * 3 + 1), a = K.Rnd(i * 5 + 2) * 6.283f, quarter = 0.42f + 0.016f * r, size = 1.1f + 1.3f * K.Rnd(i * 7 + 3);
                int arcs = Mathf.Max(1, Mathf.FloorToInt(run / quarter));
                float y = 0f;
                for (int q = 0; q < arcs; q++)
                {
                    float y1 = Mathf.Min(high * 0.8f, 1.2f + (high * 0.7f) * K.Rnd(i * 11 + q) * (q + 1f) / arcs);
                    Vector3 from = at + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r + up * y;
                    Vector3 to = at + new Vector3(Mathf.Cos(a - 1.5708f), 0f, Mathf.Sin(a - 1.5708f)) * r + up * y1;
                    Vector3 via = at + new Vector3(Mathf.Cos(a - 0.7854f), 0f, Mathf.Sin(a - 0.7854f)) * (r * 1.414f) + up * ((y + y1) * 0.5f);
                    K.Add(Kind(f), i % 2 == 0 ? stone : lit, t0 + q * quarter, K.Arc, from, to, quarter, 0f, 0.02f, K.Hide, Vector3.one * size, Quaternion.Euler(i * 40f, i * 70f, 25f), Color.white);
                    K.Via(via);
                    K.Spin(new Vector3(0.4f, 1f, 0.2f), 200f);
                    a -= 1.5708f;
                    y = y1;
                }
                Vector3 last = at + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r + up * y;
                K.At(t0 + arcs * quarter, K.CueShards, f, last, Vector3.down * 6f, size * 0.2f, 4);
                if (i % 3 == 0) K.At(t0 + 0.3f * i * k * 0.3f, K.CueMotes, f, at + up * 2f, up * 5f, 0.2f, 10);
            }
            // Her eye answers: one bolt into each place, a column and cracks where it lands.
            int bolts = BattleFx.Calm ? 5 : 9;
            for (int i = 0; i < bolts; i++)
            {
                float a = i * 6.283f / bolts + K.Rnd(i + 60) * 0.5f, r = 4f + (reach - 6f) * K.Rnd(i + 70), tb = t1 + 0.09f * i * k;
                Vector3 spot = K.G(at + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r);
                Bolt(f, eye, spot, tb, 1f);
            }
            K.At(t1, K.CueGlint, f, eye - up * 3f, Vector3.zero, 36f, 9);
            PetUnleashFx.Wave(f, at, reach * 0.2f, reach, t1 + 0.85f * k, 0.35f, true);
        }

        /// <summary>One bolt from a point down into a place: two forked ribbons, a column, cracks, splinters.</summary>
        private static void Bolt(WarFamily f, Vector3 from, Vector3 to, float delay, float power)
        {
            Vector3 way = to - from;
            float len = way.magnitude;
            if (len < 0.5f) return;
            Quaternion rot = K.Along(way);
            K.Add(S.Bolt(), Light, delay, K.Stay, from, from, 0.04f, 0.12f, 0.25f, K.Fade, new Vector3(len * 0.5f, len, len * 0.5f), rot, K.Light(f, 1f, true));
            K.Flicker(0.5f);
            K.Add(S.Bolt(), Light, delay, K.Stay, from, from, 0.04f, 0.08f, 0.3f, K.Fade, new Vector3(len * 1.1f, len, len * 1.1f), rot * Quaternion.Euler(0f, 90f, 0f), K.Light(f, 0.75f, false));
            K.Flicker(0.7f);
            PetUnleashFx.Column(f, to, 0.55f * power, 6f * power, delay + 0.02f, 0.1f, 0.55f, true);
            PetUnleashFx.Cracks(f, to, 2.8f * power, delay + 0.02f, 0.1f, 0.6f, 0.9f);
            K.At(delay + 0.02f, K.CueShards, f, to + Vector3.up * 0.3f, Vector3.up * 10f, 0.24f, 6);
            K.At(delay + 0.02f, K.CueRing, f, to + Vector3.up * 0.1f, Vector3.up, 2.6f * power, 1);
        }
    }
}
