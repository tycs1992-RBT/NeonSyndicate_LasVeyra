using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The corners of one breach shape before it becomes a mesh. Every corner carries a colour (glow, seed, order of
    /// growth, kind) and three sets of four numbers the LookBreach shader moves it with. Plain lists, no engine calls.
    /// </summary>
    public sealed class BreachMesh
    {
        public readonly List<Vector3> P = new List<Vector3>();
        public readonly List<Color> C = new List<Color>();
        public readonly List<Vector4> A = new List<Vector4>(), B = new List<Vector4>(), D = new List<Vector4>();
        public readonly List<int> T = new List<int>();

        /// <summary>How many triangles the shape has.</summary>
        public int Triangles { get { return T.Count / 3; } }

        /// <summary>Adds one corner and returns its number.</summary>
        public int Add(Vector3 p, Color c, Vector4 a, Vector4 b, Vector4 d)
        {
            P.Add(p);
            C.Add(c);
            A.Add(a);
            B.Add(b);
            D.Add(d);
            return P.Count - 1;
        }

        /// <summary>Adds one triangle.</summary>
        public void Tri(int a, int b, int c)
        {
            T.Add(a);
            T.Add(b);
            T.Add(c);
        }

        /// <summary>The smallest and largest corner, for tests and for the box around the mesh.</summary>
        public void Box(out Vector3 min, out Vector3 max)
        {
            min = new Vector3(1e9f, 1e9f, 1e9f);
            max = new Vector3(-1e9f, -1e9f, -1e9f);
            for (int i = 0; i < P.Count; i++)
            {
                Vector3 p = P[i];
                min = new Vector3(Mathf.Min(min.x, p.x), Mathf.Min(min.y, p.y), Mathf.Min(min.z, p.z));
                max = new Vector3(Mathf.Max(max.x, p.x), Mathf.Max(max.y, p.y), Mathf.Max(max.z, p.z));
            }
        }
    }

    /// <summary>
    /// The shapes and numbers of a breach as plain maths: the outline of the tear of each family, the splinters that grow
    /// at its edge, the cracks in the ground, the stream, the pillar in the sky and the chest. The outline here and the
    /// one in LookBreach.shader are the same formula: change both together.
    /// </summary>
    public static class BreachShapes
    {
        /// <summary>The middle of the tear hangs this high over its place.</summary>
        public const float MiddleUp = 4f;
        /// <summary>Half the size of the sheet the tear is painted on.</summary>
        public const float SheetHalfX = 5.2f, SheetHalfY = 3.95f;
        /// <summary>The pillar is gone nearer than the first number and whole beyond the second (metres on the ground).</summary>
        public const float PillarNearFrom = 45f, PillarNearTo = 75f;
        /// <summary>How long a won breach takes to fold into its chest, and a lost one to go out.</summary>
        public const float FoldSeconds = 1.7f, GoOutSeconds = 0.7f;
        /// <summary>How wide the tear stands open for the boss (1 is the width of a wave).</summary>
        public const float BossOpen = 2.3f;
        /// <summary>The chest is this large, corner to corner.</summary>
        public const float ChestX = 1.1f, ChestY = 0.8f, ChestZ = 0.8f;
        public const int PourShards = 120, BreathShards = 36, BurstShards = 48;

        private const float Pi = 3.14159265f;

        /// <summary>A tier between 1 and 5.</summary>
        public static int Tier(int tier) { return tier < 1 ? 1 : tier > 5 ? 5 : tier; }

        /// <summary>How tall the tear of a tier is, in metres (about 6).</summary>
        public static float TearHeight(int tier) { return 5.4f + 0.3f * Tier(tier); }

        /// <summary>How much wider than the plain outline the tear of a tier is.</summary>
        public static float TearWide(int tier) { return 0.8f + 0.14f * Tier(tier); }

        /// <summary>How far the cracks of a tier reach at the last wave, in metres.</summary>
        public static float CrackReach(int tier) { return 6f + Tier(tier); }

        /// <summary>How tall the pillar of a tier is, in metres.</summary>
        public static float PillarHeight(int tier) { return 200f + 20f * Tier(tier); }

        /// <summary>A wave that runs from -1 to 1 and back in straight lines, once for every 1 of x.</summary>
        public static float Zig(float x)
        {
            float f = x - Mathf.Floor(x);
            return Mathf.Abs(f * 2f - 1f) * 2f - 1f;
        }

        /// <summary>
        /// The outline of the tear at a height t (0 foot, 1 top): where its middle lies and how wide half of it is, in
        /// metres before tier and opening. Ember is a flame with a low belly and tongues, Storm a thin zigzag bolt, Void a
        /// stack of square blocks, Glass a clean diamond with straight sides.
        /// </summary>
        public static void Outline(WarFamily f, float t, out float centre, out float half)
        {
            centre = 0f;
            half = 0f;
            if (t <= 0f || t >= 1f) return;
            float s = Mathf.Sin(Pi * t);
            switch (f)
            {
                case WarFamily.Ember:
                    centre = 0.07f * Mathf.Sin(6.2832f * t);
                    half = 0.62f * Mathf.Pow(Mathf.Sin(Pi * Mathf.Pow(t, 0.62f)), 0.85f) * (1f + 0.22f * Zig(t * 7f + 0.25f) * t);
                    break;
                case WarFamily.Storm:
                    centre = 0.30f * Zig(t * 3f + 0.25f) * Mathf.Pow(s, 0.3f);
                    half = 0.25f * Mathf.Pow(s, 0.5f);
                    break;
                case WarFamily.Void:
                    centre = 0.10f * (t * 2.5f + 0.2f - Mathf.Floor(t * 2.5f + 0.2f) >= 0.5f ? 1f : -1f);
                    half = 0.66f * Mathf.Max(Mathf.Floor(Mathf.Pow(s, 0.6f) * 3f + 0.6f), 1f) / 3f;
                    break;
                default:
                    half = 0.46f * (1f - Mathf.Abs(2f * t - 1f));
                    break;
            }
        }

        // ------------------------------------------------------------------ the run of a breach in numbers

        /// <summary>How far the tear is open: a slit while it waits, narrower in the quiet, 1 in a wave.</summary>
        public static float Open(int wave) { return wave < 0 ? 0.22f : wave == 0 ? 0.62f : 1f; }

        /// <summary>How bright the tear burns: low in the quiet, a step brighter each wave, 1 at the last.</summary>
        public static float Light(int wave, int waves)
        {
            if (wave <= 0) return 0.45f;
            return Mathf.Lerp(0.62f, 1f, Mathf.Clamp01((wave - 1f) / Mathf.Max(1f, waves - 1f)));
        }

        /// <summary>How far the ground cracks reach, as a share of their full reach: a step farther each wave.</summary>
        public static float CrackShare(int wave, int waves)
        {
            if (wave <= 0) return 0f;
            return Mathf.Clamp01(wave / (float)Mathf.Max(1, waves));
        }

        /// <summary>How much of the crystal at the edge has grown: a third while it waits, all at the last wave.</summary>
        public static float Grown(int wave, int waves)
        {
            if (wave <= 0) return 0.34f;
            return Mathf.Lerp(0.5f, 1.05f, Mathf.Clamp01(wave / (float)Mathf.Max(1, waves)));
        }

        /// <summary>How much of the pillar shows at a distance on the ground: nothing near, everything far.</summary>
        public static float PillarNear(float metres)
        {
            float k = Mathf.Clamp01((metres - PillarNearFrom) / (PillarNearTo - PillarNearFrom));
            return k * k * (3f - 2f * k);
        }

        /// <summary>The seven steps the torn chord climbs, wave by wave, as a pitch factor (a minor scale).</summary>
        public static float ChordStep(int wave)
        {
            int[] steps = Steps;
            int w = wave < 0 ? 0 : wave;
            int octave = w / steps.Length;
            return Mathf.Pow(2f, (steps[w % steps.Length] + 12 * octave) / 12f);
        }

        private static readonly int[] Steps = { 0, 2, 3, 5, 7, 8, 10 };

        // ------------------------------------------------------------------ random numbers that repeat

        private struct Rand
        {
            private uint _s;
            public Rand(int seed) { _s = (uint)(seed * 747796405 + 2891336453u) | 1u; }
            public float Next()
            {
                _s ^= _s << 13;
                _s ^= _s >> 17;
                _s ^= _s << 5;
                return (_s & 0xFFFFFF) / 16777216f;
            }
            public float Range(float a, float b) { return a + (b - a) * Next(); }
        }

        private static Vector3 Norm(Vector3 v)
        {
            float m = Mathf.Sqrt(v.x * v.x + v.y * v.y + v.z * v.z);
            return m < 1e-6f ? new Vector3(0f, 1f, 0f) : new Vector3(v.x / m, v.y / m, v.z / m);
        }

        private static Vector3 Cross(Vector3 a, Vector3 b)
        {
            return new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        }

        /// <summary>
        /// One crystal: a prism of some sides around an axis with a point at both ends (tip 0 gives flat ends, a block).
        /// flat squeezes it into a blade. It grows from its foot when the shader's growth passes order, and moves by vel.
        /// </summary>
        private static void Prism(BreachMesh m, Vector3 foot, Vector3 axis, float length, float radius, float flat, int sides, float tip,
            float glowFoot, float glowTip, float seed, float order, Vector3 vel, float spin, Vector3 pivot, float turn)
        {
            Vector3 a = Norm(axis);
            Vector3 u = Mathf.Abs(a.z) > 0.9f ? Norm(Cross(a, new Vector3(1f, 0f, 0f))) : Norm(Cross(a, new Vector3(0f, 0f, 1f)));
            Vector3 v = Cross(a, u);
            Vector4 piv = new Vector4(pivot.x, pivot.y, pivot.z, seed), move = new Vector4(vel.x, vel.y, vel.z, spin), none = new Vector4(0f, 0f, 0f, 0f);
            float low = tip > 0f ? length * 0.16f : 0f, high = length * (1f - tip);
            int first = m.P.Count;
            for (int ring = 0; ring < 2; ring++)
            {
                float along = ring == 0 ? low : high, r = ring == 0 ? radius : radius * (tip > 0f ? 0.78f : 1f);
                float glow = Mathf.Lerp(glowFoot, glowTip, along / length);
                for (int i = 0; i < sides; i++)
                {
                    float ang = turn + 6.2832f * i / sides, wob = 1f + 0.16f * Mathf.Sin(seed * 31f + i * 2.3f);
                    Vector3 p = foot + a * along + (u * Mathf.Cos(ang) + v * (Mathf.Sin(ang) * flat)) * (r * wob);
                    m.Add(p, new Color(glow, seed, order, 0f), none, piv, move);
                }
            }
            int bottom = m.Add(foot, new Color(glowFoot, seed, order, 0f), none, piv, move);
            int top = m.Add(foot + a * length, new Color(glowTip, seed, order, 0f), none, piv, move);
            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                m.Tri(first + i, first + sides + i, first + sides + j);
                m.Tri(first + i, first + sides + j, first + j);
                m.Tri(first + sides + i, top, first + sides + j);
                m.Tri(first + j, bottom, first + i);
            }
        }

        // ------------------------------------------------------------------ the crystal at the edge of the tear

        /// <summary>
        /// The splinters that grow at the edge of the tear, around its middle (x across, y up, z to the viewer). Ember:
        /// fat six sided flames that lean upwards, in pairs. Storm: thin stems with needles, like frozen sparks. Void:
        /// square blocks, some adrift. Glass: fans of three long thin blades.
        /// </summary>
        public static BreachMesh Splinters(WarFamily f, int tier, int seed)
        {
            tier = Tier(tier);
            BreachMesh m = new BreachMesh();
            Rand r = new Rand(seed * 7 + (int)f * 131 + tier);
            float high = TearHeight(tier), wide = TearWide(tier), big = 0.8f + 0.1f * tier;
            int perSide = f == WarFamily.Glass ? 3 + 2 * tier : 4 + 2 * tier;
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < perSide; i++)
                {
                    float t = 0.06f + 0.88f * (i + r.Next()) / perSide;
                    float c0, w0, c1, w1;
                    Outline(f, t, out c0, out w0);
                    Outline(f, Mathf.Min(0.985f, t + 0.02f), out c1, out w1);
                    float x = (c0 + side * w0) * wide, y = (t - 0.5f) * high;
                    Vector3 along = new Vector3((c1 + side * w1) * wide - x, 0.02f * high, 0f);
                    Vector3 outward = Norm(new Vector3(along.y * side, -along.x * side, 0f));
                    if (outward.x * side < 0.15f) outward = Norm(new Vector3(side, outward.y, 0f));
                    float mid = Mathf.Sin(Pi * t), len = r.Range(0.35f, 1.1f) * (0.6f + 0.5f * mid) * big;
                    // The first ones stand at once; the rest come wave by wave, the middle first.
                    float order = i % 3 == 0 ? r.Range(0.02f, 0.28f) : Mathf.Clamp01(r.Range(0.3f, 0.8f) + (1f - mid) * 0.2f);
                    float s = r.Next();
                    Vector3 vel = new Vector3(side * w0 * wide, 0f, 0f);
                    Vector3 foot = new Vector3(x, y, r.Range(-0.14f, 0.14f));
                    switch (f)
                    {
                        case WarFamily.Ember:
                        {
                            Vector3 dir = Norm(outward * 0.8f + new Vector3(0f, 1f, r.Range(-0.35f, 0.35f)));
                            float tall = len * 1.45f;
                            Prism(m, foot, dir, tall, tall * 0.24f, 0.8f, 6, 0.38f, 0.8f, 0.1f, s, order, vel, 0f, foot, s * 6f);
                            Vector3 lean = Norm(outward * 1.3f + new Vector3(0f, 0.45f, r.Range(-0.5f, 0.5f)));
                            Prism(m, foot + outward * (tall * 0.1f), lean, tall * 0.6f, tall * 0.16f, 0.85f, 6, 0.4f, 0.8f, 0.15f, s * 0.7f, Mathf.Min(1f, order + 0.08f), vel, 0f, foot, s * 3f);
                            break;
                        }
                        case WarFamily.Storm:
                        {
                            Vector3 dir = Norm(outward + new Vector3(0f, r.Range(-0.2f, 0.7f), r.Range(-0.4f, 0.4f)));
                            float stem = len * 1.35f;
                            Prism(m, foot, dir, stem, len * 0.07f, 1f, 3, 0.5f, 0.5f, 1f, s, order, vel, 0f, foot, s * 6f);
                            Vector3 u = Norm(Cross(dir, new Vector3(0f, 0f, 1f))), v = Cross(dir, u);
                            for (int k = 0; k < 4; k++)
                            {
                                float at = 0.28f + 0.17f * k, ang = k * 2.4f + s * 6f;
                                Vector3 twig = Norm(dir * 0.75f + u * Mathf.Cos(ang) + v * Mathf.Sin(ang));
                                Prism(m, foot + dir * (stem * at), twig, len * 0.5f * (1f - at * 0.45f), len * 0.045f, 1f, 3, 0.6f, 0.6f, 1f, s, Mathf.Min(1f, order + 0.05f * k), vel, 0f, foot, ang);
                            }
                            break;
                        }
                        case WarFamily.Void:
                        {
                            // Blocks lie along the axes only, and every second one has come loose and hangs apart.
                            int way = (int)(r.Next() * 3f);
                            Vector3 dir = way == 0 ? new Vector3(side, 0f, 0f) : way == 1 ? new Vector3(0f, r.Next() < 0.5f ? 1f : -1f, 0f) : new Vector3(side * 0.7f, 0f, 0.7f * (r.Next() < 0.5f ? 1f : -1f));
                            float gap = i % 2 == 1 ? r.Range(0.18f, 0.55f) * big : 0f;
                            Vector3 at = foot + new Vector3(side * gap, 0f, 0f);
                            float block = len;
                            Prism(m, at, dir, block, block * r.Range(0.3f, 0.46f), 1f, 4, 0f, 0.03f, 0.1f, s, order, vel, 0f, at + dir * (block * 0.5f), 0.7854f);
                            break;
                        }
                        default:
                        {
                            for (int k = -1; k <= 1; k++)
                            {
                                float ang = k * 0.4f + r.Range(-0.08f, 0.08f), co = Mathf.Cos(ang), si = Mathf.Sin(ang);
                                Vector3 dir = Norm(new Vector3(outward.x * co - outward.y * si, outward.x * si + outward.y * co, r.Range(-0.18f, 0.18f)));
                                float blade = len * (k == 0 ? 1.75f : 1.15f);
                                Prism(m, foot, dir, blade, len * 0.11f, 0.3f, 4, 0.55f, 0.12f, 0.9f, s, Mathf.Min(1f, order + 0.06f * (k + 1)), vel, 0f, foot, 0f);
                            }
                            break;
                        }
                    }
                }
            }
            return m;
        }

        // ------------------------------------------------------------------ the cracks in the ground

        /// <summary>
        /// The cracks under the tear, flat around its place (x and z, y is zero): branches that wander outwards and fork.
        /// The first of the four numbers says how far out a corner lies (0 middle, 1 full reach), the second which side
        /// of the crack it is on. Corners come in pairs, one pair for each point of a crack.
        /// </summary>
        public static BreachMesh Cracks(int tier, int seed)
        {
            tier = Tier(tier);
            BreachMesh m = new BreachMesh();
            Rand r = new Rand(seed * 13 + tier * 17 + 5);
            float reach = CrackReach(tier);
            int mains = 7 + tier;
            for (int i = 0; i < mains; i++)
            {
                float angle = 6.2832f * (i + r.Range(-0.3f, 0.3f)) / mains;
                float len = reach * r.Range(0.72f, 1f);
                // A crack starts a little off the middle, so the branches do not all meet in one point.
                CrackLine(m, ref r, Mathf.Sin(angle) * 0.25f, Mathf.Cos(angle) * 0.25f, 0.25f, angle, len, 12, 0.5f * (0.8f + 0.08f * tier), reach, true);
            }
            return m;
        }

        private static void CrackLine(BreachMesh m, ref Rand r, float fromX, float fromZ, float fromOut, float angle, float length, int segments, float width, float reach, bool main)
        {
            float heading = angle, step = length / segments, seed = r.Next();
            int last = -1;
            float px = fromX, pz = fromZ;
            Vector4 none = new Vector4(0f, 0f, 0f, 0f);
            for (int i = 0; i <= segments; i++)
            {
                float k = i / (float)segments, thin = Mathf.Lerp(1f, 0.12f, k), w = width * thin * 0.5f;
                float sx = Mathf.Cos(heading), sz = -Mathf.Sin(heading);
                float far = Mathf.Clamp01((fromOut + k * length) / reach);
                int at = m.Add(new Vector3(px + sx * w, 0f, pz + sz * w), new Color(0f, seed, 0f, 0f), new Vector4(far, 1f, seed, 0f), none, none);
                m.Add(new Vector3(px - sx * w, 0f, pz - sz * w), new Color(0f, seed, 0f, 0f), new Vector4(far, -1f, seed, 0f), none, none);
                if (last >= 0)
                {
                    m.Tri(last, at, at + 1);
                    m.Tri(last, at + 1, last + 1);
                }
                last = at;
                float left = length - k * length;
                if (main && (i == 4 || i == 8) && left > 1.2f)
                {
                    float off = (r.Next() < 0.5f ? -1f : 1f) * r.Range(0.6f, 1.1f);
                    CrackLine(m, ref r, px, pz, fromOut + k * length, heading + off, left * r.Range(0.45f, 0.7f), 5, width * thin * 0.7f, reach, false);
                }
                // A main crack wanders but keeps its way outwards; a fork just wanders.
                heading = main ? Mathf.Lerp(heading + r.Range(-0.55f, 0.55f), angle, 0.3f) : heading + r.Range(-0.45f, 0.45f);
                px += Mathf.Sin(heading) * step;
                pz += Mathf.Cos(heading) * step;
            }
        }

        // ------------------------------------------------------------------ the stream, the breath and the burst

        /// <summary>
        /// The loose shards of a tear: those that pour out and fall (kind 0), those that drift in during the quiet (1)
        /// and those that fly apart when it splits for the boss (2). Each is a small crystal with two points around its
        /// own middle; the shader carries it along by its three random numbers.
        /// </summary>
        public static BreachMesh Motes(int seed)
        {
            BreachMesh m = new BreachMesh();
            Rand r = new Rand(seed * 3 + 11);
            for (int i = 0; i < PourShards + BreathShards + BurstShards; i++)
            {
                int kind = i < PourShards ? 0 : i < PourShards + BreathShards ? 1 : 2;
                float size = kind == 0 ? r.Range(0.28f, 0.66f) : kind == 1 ? r.Range(0.12f, 0.3f) : r.Range(0.3f, 0.85f);
                // The stream is spread evenly over its turn, so it never comes in clumps.
                float a = kind == 0 ? (i + r.Next() * 0.5f) / PourShards : r.Next();
                Vector4 rnd = new Vector4(a, r.Next(), r.Next(), kind), none = new Vector4(0f, 0f, 0f, 0f);
                float thick = size * r.Range(0.22f, 0.36f), seed01 = r.Next();
                int first = m.P.Count;
                m.Add(new Vector3(0f, size * 0.5f, 0f), new Color(kind == 1 ? 1f : 0.62f, seed01, 0f, 0f), rnd, none, none);
                m.Add(new Vector3(0f, -size * 0.5f, 0f), new Color(kind == 1 ? 0.6f : 0.02f, seed01, 0f, 0f), rnd, none, none);
                for (int k = 0; k < 4; k++)
                {
                    float ang = 1.5708f * k + seed01, lift = size * r.Range(-0.16f, 0.1f);
                    m.Add(new Vector3(Mathf.Cos(ang) * thick, lift, Mathf.Sin(ang) * thick * 0.7f), new Color(kind == 1 ? 0.7f : 0.04f, seed01, 0f, 0f), rnd, none, none);
                }
                for (int k = 0; k < 4; k++)
                {
                    int j = (k + 1) % 4;
                    m.Tri(first, first + 2 + k, first + 2 + j);
                    m.Tri(first + 1, first + 2 + j, first + 2 + k);
                }
            }
            return m;
        }

        // ------------------------------------------------------------------ the pillar in the sky

        /// <summary>
        /// The points of the crack of light over a mark, from its foot upwards (metres from the mark): long straight
        /// runs and sharp turns like a bolt that froze, never straight, and its foot stands over the mark.
        /// </summary>
        public static Vector3[] PillarPath(int tier, int seed)
        {
            tier = Tier(tier);
            Rand r = new Rand(seed * 5 + 3);
            const int points = 14;
            Vector3[] p = new Vector3[points];
            float high = PillarHeight(tier), y = 9f, x = 0f, z = 0f, way = r.Next() < 0.5f ? -1f : 1f, turn = r.Range(0f, 6.2832f);
            float[] rise = new float[points - 1];
            float sum = 0f;
            for (int i = 0; i < rise.Length; i++)
            {
                rise[i] = i % 2 == 0 ? r.Range(1.2f, 2.2f) : r.Range(0.25f, 0.6f);
                sum += rise[i];
            }
            p[0] = new Vector3(0f, y, 0f);
            for (int i = 1; i < points; i++)
            {
                y += rise[i - 1] / sum * (high - 9f);
                // Short runs jump far sideways, long runs lean back: that is the frozen bolt.
                float jump = i % 2 == 0 ? r.Range(16f, 30f) : r.Range(3f, 8f);
                way = -way;
                turn += r.Range(-0.5f, 0.5f);
                x += Mathf.Cos(turn) * jump * way;
                z += Mathf.Sin(turn) * jump * way;
                x *= 0.85f;
                z *= 0.85f;
                p[i] = new Vector3(x, y, z);
            }
            return p;
        }

        /// <summary>
        /// The pillar as a ribbon the shader turns to the eye and keeps wide enough to read from far away, with one fork
        /// for each tier above the first and the shards that fall up it. Four numbers: side, height (0 to 1), width in
        /// metres, kind (0 ribbon, 1 shard).
        /// </summary>
        public static BreachMesh Pillar(int tier, int seed)
        {
            tier = Tier(tier);
            BreachMesh m = new BreachMesh();
            Rand r = new Rand(seed * 9 + tier);
            Vector3[] path = PillarPath(tier, seed);
            float high = PillarHeight(tier);
            Ribbon(m, Rough(path, ref r), 1.5f + 0.2f * tier, high, 0f);
            // Hairlines leave the main crack on both sides, thin and short: they take the drawn look from it.
            for (int k = 0; k < 7; k++)
            {
                int from = 1 + (k * 5 + 2) % (path.Length - 3);
                Vector3 at = path[from], along = Norm(path[from + 1] - path[from]), side = Norm(new Vector3(r.Range(-1f, 1f), r.Range(-0.5f, 0.7f), r.Range(-1f, 1f)));
                Vector3[] hair = new Vector3[4];
                hair[0] = at;
                for (int i = 1; i < 4; i++) hair[i] = hair[i - 1] + Norm(along * 0.5f + side) * r.Range(4f, 9f) + new Vector3(r.Range(-2f, 2f), r.Range(-1f, 1f), r.Range(-2f, 2f));
                Ribbon(m, hair, 0.55f, high, 0.9f);
            }
            for (int k = 1; k < tier; k++)
            {
                int from = 2 + k * 2;
                Vector3 start = path[from], dir = Norm(new Vector3(r.Range(-1f, 1f), r.Range(0.5f, 0.9f), r.Range(-1f, 1f)));
                Vector3[] fork = new Vector3[4];
                fork[0] = start;
                for (int i = 1; i < 4; i++)
                {
                    Vector3 bend = new Vector3(r.Range(-5f, 5f), 0f, r.Range(-5f, 5f));
                    fork[i] = fork[i - 1] + dir * r.Range(9f, 15f) + bend;
                }
                Ribbon(m, fork, 1.2f, high, 0.8f);
            }
            Shards(m, ref r, path, 64 + 8 * tier, 0.55f, 1.25f, 2.6f, high);
            return m;
        }

        /// <summary>The path broken again: two uneven points in every run, off the straight line by a share of its length.</summary>
        private static Vector3[] Rough(Vector3[] path, ref Rand r)
        {
            Vector3[] p = new Vector3[(path.Length - 1) * 3 + 1];
            for (int i = 0; i + 1 < path.Length; i++)
            {
                Vector3 a = path[i], b = path[i + 1], d = b - a;
                float off = 0.10f * new Vector2(d.x, d.z).magnitude + 0.05f * d.y;
                p[i * 3] = a;
                p[i * 3 + 1] = a + d * r.Range(0.24f, 0.42f) + new Vector3(r.Range(-off, off), 0f, r.Range(-off, off));
                p[i * 3 + 2] = a + d * r.Range(0.58f, 0.76f) + new Vector3(r.Range(-off, off), 0f, r.Range(-off, off));
            }
            p[p.Length - 1] = path[path.Length - 1];
            return p;
        }

        /// <summary>The beam over an open chest: a straight thin ribbon with a few shards rising in it.</summary>
        public static BreachMesh Beam(float height, int seed)
        {
            BreachMesh m = new BreachMesh();
            Rand r = new Rand(seed + 77);
            Vector3[] path = new Vector3[6];
            for (int i = 0; i < path.Length; i++) path[i] = new Vector3(0f, height * i / (path.Length - 1f), 0f);
            Ribbon(m, path, 0.34f, height, 0f);
            Shards(m, ref r, path, 16, 0.07f, 0.16f, 0.3f, height);
            return m;
        }

        private static void Ribbon(BreachMesh m, Vector3[] path, float width, float high, float taper)
        {
            int last = -1;
            Vector4 none = new Vector4(0f, 0f, 0f, 0f);
            for (int i = 0; i < path.Length; i++)
            {
                Vector3 before = path[i > 0 ? i - 1 : i], after = path[i < path.Length - 1 ? i + 1 : i];
                Vector3 to = path[i] + Norm(after - before);
                // Forks thin out to nothing; the main line keeps its width to the top, where the shader fades it.
                float v = Mathf.Clamp01(path[i].y / high), w = width * (1f - taper * i / (path.Length - 1f));
                int at = m.Add(path[i], new Color(0f, 0f, 0f, 0f), new Vector4(-1f, v, w, 0f), new Vector4(to.x, to.y, to.z, 0f), none);
                m.Add(path[i], new Color(0f, 0f, 0f, 0f), new Vector4(1f, v, w, 0f), new Vector4(to.x, to.y, to.z, 0f), none);
                if (last >= 0)
                {
                    m.Tri(last, at, at + 1);
                    m.Tri(last, at + 1, last + 1);
                }
                last = at;
            }
        }

        private static void Shards(BreachMesh m, ref Rand r, Vector3[] path, int count, float small, float large, float spread, float high)
        {
            for (int i = 0; i < count; i++)
            {
                int seg = (int)(r.Next() * (path.Length - 1));
                if (seg > path.Length - 2) seg = path.Length - 2;
                Vector3 off = new Vector3(r.Range(-spread, spread), 0f, r.Range(-spread, spread));
                Vector3 a = path[seg] + off, b = path[seg + 1] + off;
                float seed = r.Next(), size = r.Range(small, large), v = Mathf.Clamp01((a.y + b.y) * 0.5f / high);
                int first = m.P.Count;
                for (int k = 0; k < 4; k++)
                {
                    float cx = k == 1 ? 0.42f : k == 3 ? -0.42f : 0f, cy = k == 0 ? -1.2f : k == 2 ? 1.6f : 0.1f;
                    m.Add(a, new Color(0f, seed, 0f, 0f), new Vector4(cx, v, 0f, 1f), new Vector4(b.x, b.y, b.z, 0f), new Vector4(cx, cy, seed, size));
                }
                m.Tri(first, first + 1, first + 2);
                m.Tri(first, first + 2, first + 3);
            }
        }

        // ------------------------------------------------------------------ the chest

        /// <summary>
        /// The chest of grown crystal around its own middle: a cradle of blunt crystals with a lit heart, closed by long
        /// blades that meet in a crest. A better rarity has more blades. The blades carry the push that springs them
        /// apart when it opens; the cradle and the heart stay.
        /// </summary>
        public static BreachMesh Chest(int rarity, int seed)
        {
            rarity = rarity < 0 ? 0 : rarity > 5 ? 5 : rarity;
            BreachMesh m = new BreachMesh();
            Rand r = new Rand(seed * 11 + rarity + 1);
            float floor = -ChestY * 0.5f;
            Vector3 none = new Vector3(0f, 0f, 0f);
            const int wall = 10;
            for (int i = 0; i < wall; i++)
            {
                float ang = 6.2832f * (i + r.Range(-0.2f, 0.2f)) / wall, co = Mathf.Cos(ang), si = Mathf.Sin(ang);
                Vector3 foot = new Vector3(co * 0.34f, floor - 0.03f, si * 0.22f);
                Vector3 dir = Norm(new Vector3(co * 0.2f, 1f, si * 0.2f));
                float len = r.Range(0.40f, 0.54f);
                Prism(m, foot, dir, len, r.Range(0.10f, 0.13f), 1f, 5, 0.22f, 0f, 0.14f, r.Next(), 0f, none, 0f, foot, r.Next() * 6f);
            }
            // The heart: one lit crystal standing in the cradle.
            Prism(m, new Vector3(0f, floor, 0f), new Vector3(0.05f, 1f, 0.02f), 0.5f, 0.12f, 0.8f, 6, 0.4f, 0.7f, 1f, 0.5f, 0f, none, 0f, new Vector3(0f, floor, 0f), 0.3f);
            int lid = 6 + rarity;
            for (int i = 0; i < lid; i++)
            {
                float ang = 6.2832f * (i + r.Range(-0.15f, 0.15f)) / lid, co = Mathf.Cos(ang), si = Mathf.Sin(ang);
                Vector3 foot = new Vector3(co * 0.44f, 0.04f + r.Range(-0.03f, 0.03f), si * 0.30f);
                Vector3 crest = new Vector3(co * 0.05f, 0.36f, si * 0.04f);
                Vector3 dir = crest - foot;
                float len = Mathf.Sqrt(dir.x * dir.x + dir.y * dir.y + dir.z * dir.z);
                Vector3 push = new Vector3(co * r.Range(1.3f, 2.2f), r.Range(2.4f, 3.6f), si * r.Range(1.3f, 2.2f));
                Prism(m, foot, dir, len, 0.105f, 0.5f, 4, 0.55f, 0f, 0.8f, r.Next(), 0f, push, r.Range(3f, 7f), foot + dir * 0.45f, ang);
            }
            return m;
        }

        // ------------------------------------------------------------------ the mark on the map and the debug stage

        /// <summary>How many waves the debug stage shows for a tier (the numbers of the design: 3, 4, 5, 5, 6).</summary>
        public static int DebugWaves(int tier)
        {
            switch (Tier(tier))
            {
                case 1: return 3;
                case 2: return 4;
                case 5: return 6;
                default: return 5;
            }
        }

        /// <summary>The whole diamond behind the mark (u and v from -1 to 1, v up): 1 inside, 0 outside, soft at the edge.</summary>
        public static float IconBack(float u, float v)
        {
            return Mathf.Clamp01((1f - (Mathf.Abs(u) / 0.80f + Mathf.Abs(v) / 0.98f)) * 14f);
        }

        /// <summary>
        /// The torn diamond of the map mark: a tall diamond ripped down its middle along a zigzag, the two halves slipped
        /// a little against each other.
        /// </summary>
        public static float IconTorn(float u, float v)
        {
            float line = 0.15f * Zig(v * 1.4f + 0.3f);
            float side = u > line ? 1f : -1f;
            float gap = 0.05f + 0.10f * Mathf.Sqrt(Mathf.Clamp01(1f - v * v));
            float slipped = v + side * 0.09f;
            float inside = 1f - (Mathf.Abs(u) / 0.70f + Mathf.Abs(slipped) / 0.86f);
            float torn = Mathf.Abs(u - line) - gap;
            return Mathf.Clamp01(Mathf.Min(inside, torn) * 14f);
        }
    }
}
