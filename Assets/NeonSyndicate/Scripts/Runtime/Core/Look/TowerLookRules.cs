using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The six tops a city tower can wear.</summary>
    public enum TowerTop { Lantern = 0, Stepped = 1, Stump = 2, Terrace = 3, Needle = 4, Horns = 5 }

    /// <summary>The four middles of a city tower.</summary>
    public enum TowerMiddle { Windows = 0, Buttress = 1, Balcony = 2, Wound = 3 }

    /// <summary>The look one tower drew from its place: top, middle, quarter turns, stone tone and how far it rises over its solid block.</summary>
    public struct TowerLook
    {
        public TowerTop Top;
        public TowerMiddle Middle;
        /// <summary>Quarter turns about the up axis, 0 to 3.</summary>
        public int Turn;
        /// <summary>Stone brightness, 0.92 to 1.08.</summary>
        public float Tone;
        /// <summary>Height step 0 to 4; the landmark of a quarter has step 5.</summary>
        public int Level;
        /// <summary>Extra height as a share of the tower's own height: never below zero.</summary>
        public float Lift;
        public bool Landmark;
    }

    /// <summary>
    /// Which look a tower gets from its place, so that no two neighbours share a top or a height step. Plain numbers only,
    /// so a test can check every rule without the engine.
    /// </summary>
    public static class TowerLookRules
    {
        public const int Tops = 6, Middles = 4, Levels = 5;
        /// <summary>The tallest ordinary lift and the lift of a quarter's landmark, as shares of the tower's height.</summary>
        public const float MaxLift = 0.25f, LandmarkLift = 1f / 3f;
        public const float ToneSpan = 0.08f;
        /// <summary>Two towers are neighbours when they stand closer than this many times the larger of their nearest gaps.</summary>
        public const float NearFactor = 1.6f;
        /// <summary>A lantern storey on top of the old landing is this much slimmer than the tower.</summary>
        public const float LanternWide = 0.74f;

        public static readonly string[] TopParts = { "spire_top", "spire_top_step", "spire_top_stump", "spire_top_terrace", "spire_top_needle", "spire_top_horns" };
        /// <summary>The closed lantern storey that carries a top higher (cheap: an open storey costs twenty times as much).</summary>
        public const string LiftPart = "spire_mid_lift";
        public static readonly string[] MiddleParts = { null, "spire_mid_butt", "spire_mid_ring", null };

        /// <summary>A steady number from two whole numbers.</summary>
        public static int Hash(int a, int b)
        {
            unchecked
            {
                uint h = (uint)a * 2654435761u ^ (uint)b * 2246822519u;
                h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; h *= 3266489917u; h ^= h >> 16;
                return (int)(h & 0x7fffffffu);
            }
        }

        /// <summary>The seed of a place (to the metre): it never changes with time.</summary>
        public static int Seed(float x, float z) { return Hash(Mathf.RoundToInt(x), Mathf.RoundToInt(z)); }

        private static TowerLook Roll(int seed, int top, int level, int middle, bool landmark)
        {
            TowerLook l = new TowerLook();
            l.Top = (TowerTop)top; l.Middle = (TowerMiddle)middle; l.Level = level; l.Landmark = landmark;
            l.Turn = (seed >> 20) & 3;
            l.Tone = 1f + (((seed >> 3) % 1001) / 500f - 1f) * ToneSpan;
            l.Lift = landmark ? LandmarkLift : level * MaxLift / (Levels - 1);
            return l;
        }

        /// <summary>The look of a tower that knows no neighbours.</summary>
        public static TowerLook Single(float x, float z)
        {
            int s = Seed(x, z);
            return Roll(s, s % Tops, (s >> 8) % Levels, (s >> 16) % Middles, false);
        }

        /// <summary>True when two towers of a plan count as neighbours.</summary>
        public static bool Near(IList<float> x, IList<float> z, float[] gap, int i, int j)
        {
            float dx = x[i] - x[j], dz = z[i] - z[j], r = NearFactor * Mathf.Max(gap[i], gap[j]);
            return dx * dx + dz * dz <= r * r;
        }

        /// <summary>The distance from every tower to its nearest other tower.</summary>
        public static float[] Gaps(IList<float> x, IList<float> z)
        {
            int n = x.Count;
            float[] gap = new float[n];
            for (int i = 0; i < n; i++)
            {
                float best = float.MaxValue;
                for (int j = 0; j < n; j++)
                {
                    if (j == i) continue;
                    float dx = x[i] - x[j], dz = z[i] - z[j];
                    best = Mathf.Min(best, dx * dx + dz * dz);
                }
                gap[i] = best == float.MaxValue ? 0f : Mathf.Sqrt(best);
            }
            return gap;
        }

        /// <summary>
        /// Looks for all towers at once. The tallest tower of every quarter (quarter below zero: none) is its landmark: a
        /// lantern, a third taller. Every other tower takes the top, height step and middle of its seed and moves on until no
        /// neighbour that was decided before it wears the same.
        /// </summary>
        public static TowerLook[] Plan(IList<float> x, IList<float> z, IList<float> height, IList<int> quarter)
        {
            int n = x.Count;
            TowerLook[] look = new TowerLook[n];
            bool[] done = new bool[n];
            float[] gap = Gaps(x, z);
            for (int i = 0; i < n; i++)
            {
                if (quarter == null || quarter[i] < 0) continue;
                bool tallest = true;
                for (int j = 0; j < n && tallest; j++)
                    if (j != i && quarter[j] == quarter[i] && (height[j] > height[i] || (height[j] == height[i] && j < i))) tallest = false;
                if (!tallest) continue;
                int s = Seed(x[i], z[i]);
                look[i] = Roll(s, (int)TowerTop.Lantern, Levels, (s >> 16) % Middles, true);
                done[i] = true;
            }
            for (int i = 0; i < n; i++)
            {
                if (done[i]) continue;
                int s = Seed(x[i], z[i]);
                int top = Free(x, z, gap, look, done, i, s % Tops, Tops, 0);
                int level = Free(x, z, gap, look, done, i, (s >> 8) % Levels, Levels, 1);
                int middle = Free(x, z, gap, look, done, i, (s >> 16) % Middles, Middles, 2);
                look[i] = Roll(s, top, level, middle, false);
                done[i] = true;
            }
            return look;
        }

        private static int Value(TowerLook l, int which) { return which == 0 ? (int)l.Top : which == 1 ? l.Level : (int)l.Middle; }

        /// <summary>The first value from start on that no decided neighbour wears; when all are worn, the one whose wearer stands farthest.</summary>
        private static int Free(IList<float> x, IList<float> z, float[] gap, TowerLook[] look, bool[] done, int i, int start, int count, int which)
        {
            int best = start;
            float bestFar = -1f;
            for (int t = 0; t < count; t++)
            {
                int k = (start + t) % count;
                float nearest = float.MaxValue;
                for (int j = 0; j < look.Length; j++)
                {
                    if (j == i || !done[j] || Value(look[j], which) != k || !Near(x, z, gap, i, j)) continue;
                    float dx = x[i] - x[j], dz = z[i] - z[j];
                    nearest = Mathf.Min(nearest, dx * dx + dz * dz);
                }
                if (nearest == float.MaxValue) return k;
                if (nearest > bestFar) { bestFar = nearest; best = k; }
            }
            return best;
        }

        /// <summary>
        /// The storeys of a tower. The solid block (n storeys up to height) is today's; a lift adds slim lantern storeys on the
        /// old landing, or, when it is too small for a storey, a taller crown. Nothing ever ends lower than height.
        /// </summary>
        public static void Storeys(float width, float depth, float height, float lift, out int n, out float storey, out float crown, out int extra, out float extraStorey, out float crownRise)
        {
            float w = Mathf.Min(width, depth);
            crown = Mathf.Clamp(w * 0.62f, 7f, 15f);
            n = Mathf.Max(1, Mathf.RoundToInt((height - 0.5f) / (w * 1.08f)));
            storey = (height - crown * 0.066f) / n;
            float up = Mathf.Max(0f, lift) * height;
            extra = up < 0.45f * storey ? 0 : Mathf.Clamp(Mathf.RoundToInt(up / (storey * 0.8f)), 1, 4);
            extraStorey = extra > 0 ? up / extra : 0f;
            crownRise = extra > 0 ? 1f : 1f + Mathf.Min(0.5f, up / crown);
        }

        /// <summary>Where the top of the outline lies: the foot of the top part.</summary>
        public static float TopFoot(float height, int extra, float extraStorey) { return height + extra * extraStorey; }

        /// <summary>The storey that carries the middle: above the street storey, or -1 when the tower is too low for one.</summary>
        public static int MiddleStorey(int n) { return n < 2 ? -1 : Mathf.Clamp(n / 2, 1, n - 1); }

        /// <summary>
        /// The crystal of a top: its foot as a share of the crown's height and its size against the crystal of the lantern.
        /// False for tops of plain stone.
        /// </summary>
        public static bool CrownCrystal(string part, out float foot, out float size)
        {
            foot = 0.26f; size = 1f;
            switch (part)
            {
                case "spire_top": return true;
                case "spire_top_stump": foot = -0.25f; size = 2f; return true;
                case "spire_top_terrace": foot = 0.16f; size = 1.2f; return true;
                case "spire_top_horns": foot = 0.55f; size = 1f; return true;
                default: return false;
            }
        }
    }
}
