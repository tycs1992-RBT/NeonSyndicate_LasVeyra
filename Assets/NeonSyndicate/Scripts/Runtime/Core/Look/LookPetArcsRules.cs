using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The shape of the pet's lightning as plain maths: how many points and arcs a span gets, where every point of a
    /// jagged arc stands, where the fork leaves, and what it all costs in triangles. No engine calls, so it is tested
    /// offline and a picture tool can run the very same numbers (Builds/LookTools/fable/pets_arcs_render.py).
    /// </summary>
    public static class LookPetArcsRules
    {
        /// <summary>Seconds between two rolls: every arc jumps to a new shape this often.</summary>
        public const float Step = 0.05f;
        /// <summary>The longest piece an arc may have, in metres. No straight run is ever longer.</summary>
        public const float MostPiece = 0.6f;
        /// <summary>The triangles all living arcs share.</summary>
        public const int MostTriangles = 400;
        /// <summary>Width of the white hot core in metres.</summary>
        public const float Core = 0.03f;
        /// <summary>Width of the whole ribbon (the teal halo) in metres.</summary>
        public const float Halo = 0.22f;
        /// <summary>The spacing the points aim for along the span.</summary>
        public const float AxisStep = 0.36f;
        /// <summary>The widest spacing along the span after the points were shaken.</summary>
        public const float AxisMost = 0.40f;
        /// <summary>How far a big kink may stand off the bowed line.</summary>
        public const float Kink = 0.13f;
        /// <summary>How far the small shake of every point may add to that.</summary>
        public const float Fine = 0.06f;
        /// <summary>The big kinks of one arc are spread over this many stretches.</summary>
        public const int Kinks = 10;
        /// <summary>Every inner point stands off the line between its neighbours by this share of that line.</summary>
        public const float StandOff = 0.12f;
        /// <summary>The most points a fork has (it has 4 or 5).</summary>
        public const int ForkMost = 5;
        /// <summary>How many arcs of one strike carry a fork.</summary>
        public const int ForkArcs = 2;
        /// <summary>Points of one spark.</summary>
        public const int SparkPoints = 3;
        /// <summary>The most points one arc may have; a longer span is not drawn.</summary>
        public const int MostPoints = 192;
        /// <summary>A span shorter than this gives no arc.</summary>
        public const float Least = 0.05f;
        /// <summary>The share of the ribbon's width that is the hot core (0.03 of 0.22 m).</summary>
        public const float CoreShare = 0.14f;

        private const float Tau = 6.2831853f;

        /// <summary>How many points an arc over this length has: 8 at least, more so that no step along the span is over 0.40 m.</summary>
        public static int Points(float length)
        {
            if (!(length > 0f)) return 8;
            int n = Mathf.CeilToInt(length / AxisStep) + 1;
            return n < 8 ? 8 : n;
        }

        /// <summary>What a strike costs: two triangles a piece, for the arcs, the forks of the first two arcs and the sparks.</summary>
        public static int Triangles(int arcs, int points, bool forks, int sparks)
        {
            if (arcs < 0) arcs = 0;
            if (points < 2) points = 2;
            if (sparks < 0) sparks = 0;
            int t = arcs * (points - 1) * 2;
            if (forks) t += (arcs < ForkArcs ? arcs : ForkArcs) * (ForkMost - 1) * 2;
            t += sparks * (SparkPoints - 1) * 2;
            return t;
        }

        /// <summary>
        /// How many arcs a span gets: 5 when short, 4 in the middle, 3 when long, and fewer when the free triangles do
        /// not pay for that many with forks and eight sparks. 0 when not even one arc fits.
        /// </summary>
        public static int Arcs(float length, int free)
        {
            if (!(length >= Least)) return 0;
            int points = Points(length);
            if (points > MostPoints) return 0;
            int budget = free < MostTriangles ? free : MostTriangles;
            int n = length <= 4f ? 5 : length <= 10f ? 4 : 3;
            while (n > 0 && Triangles(n, points, true, 8) > budget) n--;
            return n;
        }

        /// <summary>The number of the roll at this time: it goes up by one every 0.05 s.</summary>
        public static int Frame(float time)
        {
            return Mathf.FloorToInt(time / Step);
        }

        /// <summary>How bright an arc is at this age: full for the first 70 percent of its life, then a quick drop to nothing.</summary>
        public static float Fade(float age, float seconds)
        {
            if (!(seconds > 0f)) return 0f;
            if (age <= 0f) return 1f;
            float k = age / seconds;
            if (k >= 1f) return 0f;
            if (k <= 0.7f) return 1f;
            float d = (k - 0.7f) / 0.3f;
            return 1f - d * d;
        }

        /// <summary>One arc at full size. See the longer form.</summary>
        public static int Roll(Vector3 from, Vector3 to, int seed, int arc, Vector3[] into)
        {
            return Roll(from, to, seed, arc, into, 1f);
        }

        /// <summary>
        /// Fills the points of one jagged arc and returns how many. The first point is exactly from, the last exactly to.
        /// Each arc bows slowly to its own side, so the arcs of one strike part and meet again at the ends, and carries
        /// big kinks with a small shake on top. Size scales the bow and the kinks (0.5 for the thin idle arcs).
        /// Every piece is at most 0.6 m and no two neighbouring pieces lie in one line. Same input, same points.
        /// </summary>
        public static int Roll(Vector3 from, Vector3 to, int seed, int arc, Vector3[] into, float size)
        {
            if (into == null) return 0;
            Vector3 span = to - from;
            float len = span.magnitude;
            if (!(len >= Least)) return 0;
            int n = Points(len);
            if (n > into.Length || n > MostPoints) return 0;
            Vector3 ax = span / len;
            Vector3 u, v;
            Basis(ax, out u, out v);
            size = Mathf.Clamp(size, 0.1f, 2f);
            float step = len / (n - 1);
            float shake = Mathf.Min(0.25f, (AxisMost / step - 1f) * 0.5f);
            float s = Mathf.Clamp(len / 3.5f, 0.08f, 1f) * size;

            float bowAngle = arc * 2.399963f + Rand(seed, arc, 0, 1) * Tau;
            float bowSize = Mathf.Min(len * (0.04f + 0.05f * Rand(seed, arc, 0, 2)), 0.45f) * size;
            float bowSecond = (Rand(seed, arc, 0, 3) * 2f - 1f) * 0.4f;
            Vector3 bowDir = u * Mathf.Cos(bowAngle) + v * Mathf.Sin(bowAngle);
            float kinkBase = Rand(seed, arc, 0, 6) * Tau;

            into[0] = from;
            into[n - 1] = to;
            for (int i = 1; i < n - 1; i++)
            {
                float t = (i + (Rand(seed, arc, i, 7) * 2f - 1f) * shake) / (n - 1);
                float x = t * Kinks;
                int j = Mathf.FloorToInt(x);
                if (j < 0) j = 0;
                if (j > Kinks - 1) j = Kinks - 1;
                float f = x - j;
                Vector3 big = Vector3.Lerp(BigKink(seed, arc, j, kinkBase, s, u, v), BigKink(seed, arc, j + 1, kinkBase, s, u, v), f);
                float fineAngle = Rand(seed, arc, i, 8) * Tau + i * 3.1415927f;
                float fineSize = Fine * s * (0.3f + 0.7f * Rand(seed, arc, i, 9));
                Vector3 fine = (u * Mathf.Cos(fineAngle) + v * Mathf.Sin(fineAngle)) * fineSize;
                float bow = bowSize * (Mathf.Sin(3.1415927f * t) + bowSecond * Mathf.Sin(Tau * t));
                into[i] = from + ax * (t * len) + bowDir * bow + big + fine;
            }
            if (!Repair(into, n, seed * 31 + arc))
            {
                // The sure shape: an even zigzag. It keeps both rules whatever the numbers were.
                for (int i = 1; i < n - 1; i++)
                    into[i] = from + ax * (step * i) + u * (((i & 1) == 1 ? 0.3f : -0.3f) * step);
            }
            return n;
        }

        /// <summary>One big kink: each one points roughly against the one before, so the arc goes zig and zag. The two ends have none.</summary>
        private static Vector3 BigKink(int seed, int arc, int j, float kinkBase, float s, Vector3 u, Vector3 v)
        {
            if (j <= 0 || j >= Kinks) return Vector3.zero;
            float angle = kinkBase + j * 3.1415927f + (Rand(seed, arc, j, 4) - 0.5f) * 2.2f;
            float r = Kink * s * (0.35f + 0.65f * Rand(seed, arc, j, 5));
            return (u * Mathf.Cos(angle) + v * Mathf.Sin(angle)) * r;
        }

        /// <summary>
        /// A side branch of 4 or 5 points. It leaves the arc at about half length, runs onward and outward for 25 to 40
        /// percent of the span (never more than its few short pieces can reach) and ends in the air.
        /// </summary>
        public static int Fork(Vector3[] main, int count, int seed, Vector3[] into)
        {
            if (main == null || into == null || count < 4 || count > main.Length || into.Length < 4) return 0;
            Vector3 from = main[0];
            Vector3 span = main[count - 1] - from;
            float len = span.magnitude;
            if (!(len >= Least)) return 0;
            Vector3 ax = span / len;
            Vector3 u, v;
            Basis(ax, out u, out v);
            int at = Mathf.RoundToInt((0.42f + 0.16f * Rand(seed, 0, 0, 21)) * (count - 1));
            if (at < 1) at = 1;
            if (at > count - 2) at = count - 2;
            int n = Rand(seed, 0, 0, 22) < 0.5f ? 4 : 5;
            if (n > into.Length) n = 4;
            Vector3 start = main[at];
            Vector3 off = start - (from + ax * Vector3.Dot(start - from, ax));
            float offLen = off.magnitude;
            Vector3 outward = offLen > 0.01f ? off / offLen : u;
            float turn = (Rand(seed, 0, 0, 23) * 2f - 1f) * 0.9f;
            outward = outward * Mathf.Cos(turn) + Vector3.Cross(ax, outward) * Mathf.Sin(turn);
            float run = Mathf.Min(len * (0.25f + 0.15f * Rand(seed, 0, 0, 24)), (n - 1) * 0.45f);
            Vector3 dir = (ax * 0.8f + outward * (0.45f + 0.25f * Rand(seed, 0, 0, 25))).normalized;
            Vector3 e, g;
            Basis(dir, out e, out g);
            float step = run / (n - 1);
            float sideBase = Rand(seed, 0, 0, 26) * Tau;
            into[0] = start;
            for (int k = 1; k < n; k++)
            {
                float angle = sideBase + k * 3.1415927f + (Rand(seed, 0, k, 27) - 0.5f) * 1.6f;
                float r = step * (0.18f + 0.17f * Rand(seed, 0, k, 28));
                into[k] = start + dir * (step * k) + (e * Mathf.Cos(angle) + g * Mathf.Sin(angle)) * r;
            }
            if (!Repair(into, n, seed * 31 + 977))
            {
                for (int k = 1; k < n; k++)
                    into[k] = start + dir * (step * k) + e * (((k & 1) == 1 ? 0.3f : -0.3f) * step);
            }
            return n;
        }

        /// <summary>
        /// One small spark at a landing point: three points, 0.10 to 0.25 m long, thrown out to any side but more
        /// back toward where the strike came from. Returns 3, or 0 when the array is too small.
        /// </summary>
        public static int Spark(Vector3 at, Vector3 back, int seed, int k, Vector3[] into)
        {
            if (into == null || into.Length < SparkPoints) return 0;
            float z = Rand(seed, k, 0, 31) * 2f - 1f;
            float a = Rand(seed, k, 0, 32) * Tau;
            float ring = Mathf.Sqrt(Mathf.Max(0f, 1f - z * z));
            Vector3 dir = new Vector3(ring * Mathf.Cos(a), z, ring * Mathf.Sin(a));
            float backLen = back.magnitude;
            if (backLen > 0.0001f) dir += back * (0.7f / backLen);
            float dirLen = dir.magnitude;
            dir = dirLen > 0.05f ? dir / dirLen : Vector3.up;
            Vector3 e, g;
            Basis(dir, out e, out g);
            float len = 0.10f + 0.15f * Rand(seed, k, 0, 33);
            float side = Rand(seed, k, 0, 34) * Tau;
            into[0] = at + dir * 0.02f;
            into[1] = at + dir * (len * (0.4f + 0.2f * Rand(seed, k, 0, 35))) + (e * Mathf.Cos(side) + g * Mathf.Sin(side)) * (len * 0.2f);
            into[2] = at + dir * len;
            return SparkPoints;
        }

        /// <summary>True when every piece is short enough and every inner point stands far enough off the line between its neighbours.</summary>
        public static bool Valid(Vector3[] p, int count)
        {
            if (p == null || count < 2 || count > p.Length) return false;
            for (int i = 1; i < count; i++)
                if ((p[i] - p[i - 1]).magnitude > MostPiece * 0.995f) return false;
            for (int i = 1; i < count - 1; i++)
            {
                float chord;
                if (Off(p[i - 1], p[i], p[i + 1], out chord) < StandOff * 1.03f * chord) return false;
            }
            return true;
        }

        /// <summary>How far b stands off the line from a to c; chord is the length of that line.</summary>
        public static float Off(Vector3 a, Vector3 b, Vector3 c, out float chord)
        {
            Vector3 ac = c - a;
            chord = ac.magnitude;
            if (chord < 0.00001f) return (b - a).magnitude;
            float k = Vector3.Dot(b - a, ac) / (chord * chord);
            return (b - (a + ac * k)).magnitude;
        }

        /// <summary>Pushes every inner point that lies too close to the line of its neighbours out to the side. True when the arc keeps both rules afterwards.</summary>
        private static bool Repair(Vector3[] p, int n, int seed)
        {
            for (int pass = 0; pass < 6; pass++)
            {
                bool moved = false;
                for (int i = 1; i < n - 1; i++)
                {
                    Vector3 a = p[i - 1];
                    Vector3 ac = p[i + 1] - a;
                    float chord = ac.magnitude;
                    if (chord < 0.00001f) continue;
                    float k = Vector3.Dot(p[i] - a, ac) / (chord * chord);
                    Vector3 off = p[i] - (a + ac * k);
                    float h = off.magnitude;
                    if (h >= StandOff * 1.2f * chord) continue;
                    Vector3 dir;
                    if (h > 0.00001f) dir = off / h;
                    else
                    {
                        Vector3 e, g;
                        Basis(ac / chord, out e, out g);
                        float angle = Rand(seed, i, pass, 11) * Tau;
                        dir = e * Mathf.Cos(angle) + g * Mathf.Sin(angle);
                    }
                    k = Mathf.Clamp(k, 0.25f, 0.75f);
                    p[i] = a + ac * k + dir * (StandOff * 1.5f * chord);
                    moved = true;
                }
                if (!moved) break;
            }
            return Valid(p, n);
        }

        /// <summary>
        /// The picture across the ribbon: x is 0 in the middle and 1 at the edge. In the middle 14 percent the white hot
        /// core, round it the deep teal halo, and at the outside a thin dark navy rim so it reads against a bright sky.
        /// </summary>
        public static Color Profile(float x)
        {
            x = Mathf.Clamp01(x);
            float core = 1f - Smooth(CoreShare * 0.8f, CoreShare * 1.25f, x);
            float halo = 0.55f * Mathf.Pow(1f - Mathf.Clamp01((x - CoreShare) / (0.84f - CoreShare)), 2.4f);
            float rim = 0.16f * Smooth(0.52f, 0.80f, x) * (1f - Smooth(0.84f, 1f, x));
            float soft = halo + rim;
            float d = Mathf.Max(soft, 0.0001f);
            float r = 0.82f * core + (0.18f * halo + 0.02f * rim) / d * (1f - core);
            float g = 1.00f * core + (0.837f * halo + 0.05f * rim) / d * (1f - core);
            float b = 0.98f * core + (0.774f * halo + 0.14f * rim) / d * (1f - core);
            return new Color(r, g, b, core + (1f - core) * soft);
        }

        private static float Smooth(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        /// <summary>Two directions at right angles to an axis and to each other.</summary>
        public static void Basis(Vector3 ax, out Vector3 u, out Vector3 v)
        {
            Vector3 other = Mathf.Abs(ax.y) < 0.9f ? new Vector3(0f, 1f, 0f) : new Vector3(1f, 0f, 0f);
            u = Vector3.Cross(other, ax);
            float m = u.magnitude;
            u = m > 0.000001f ? u / m : new Vector3(1f, 0f, 0f);
            v = Vector3.Cross(ax, u);
        }

        private static uint Mix(uint x)
        {
            unchecked
            {
                x ^= x >> 16;
                x *= 0x7feb352dU;
                x ^= x >> 15;
                x *= 0x846ca68bU;
                x ^= x >> 16;
                return x;
            }
        }

        /// <summary>A number from 0 up to (not including) 1 that depends only on the four whole numbers given.</summary>
        public static float Rand(int seed, int a, int b, int salt)
        {
            unchecked
            {
                uint h = Mix((uint)seed * 0x9E3779B1U + 0x7F4A7C15U);
                h = Mix(h ^ ((uint)a * 0x85EBCA6BU));
                h = Mix(h ^ ((uint)b * 0xC2B2AE35U));
                h = Mix(h ^ ((uint)salt * 0x27D4EB2FU));
                return (h >> 8) * (1f / 16777216f);
            }
        }
    }
}
