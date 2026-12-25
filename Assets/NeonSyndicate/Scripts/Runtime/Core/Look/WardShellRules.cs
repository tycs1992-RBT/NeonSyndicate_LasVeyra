using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The plain maths of an enemy ward: a shell of six to nine curved plates in two or three rows that turns round a body.
    /// How many plates a family has, where each one stands, which one a hit strikes, how many are gone at a strength, and the
    /// whole drawing of one plate (a dark see-through face, a thin bright rim, the cut lines and the cracks) as corners with
    /// colours for the paint of the battle (LookTell: colour is light, the fourth value is how much it covers).
    /// </summary>
    public static class WardShellRules
    {
        /// <summary>The most plates a shell has, the radius in metres a plate is bent for and the body height it is built for.</summary>
        public const int MaxPlates = 9;
        public const float BentFor = 0.75f, BuiltFor = 1.8f;
        /// <summary>The strips a plate is cut into from side to side.</summary>
        public const int Columns = 8;
        /// <summary>Seconds a lost plate flies outwards, seconds a struck plate stays lit, and metres it flies.</summary>
        public const float FlySeconds = 0.35f, FlashSeconds = 0.16f, FlyReach = 1.5f;
        /// <summary>Metres of the bright rim and of the glow that fades inwards from it.</summary>
        public const float RimWide = 0.03f, BandWide = 0.10f;

        /// <summary>Plates of a family: heavy slabs are few, thin forks are many.</summary>
        public static int Count(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Storm: return 9;
                case WarFamily.Void: return 6;
                default: return 8;
            }
        }

        /// <summary>Rows the plates stand in, one above the other.</summary>
        public static int Rows(WarFamily f) { return f == WarFamily.Storm ? 3 : 2; }

        /// <summary>How wide a plate is, as an angle round the body in radians. The gaps of a row stay wider than a third of a plate.</summary>
        public static float Span(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return 0.96f;
                case WarFamily.Storm: return 0.84f;
                case WarFamily.Void: return 1.20f;
                default: return 0.80f;
            }
        }

        /// <summary>How tall a plate is, as a share of the body's height.</summary>
        public static float Tall(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return 0.40f;
                case WarFamily.Storm: return 0.36f;
                case WarFamily.Void: return 0.38f;
                default: return 0.46f;
            }
        }

        /// <summary>How strongly the upper and lower end of a plate fold in towards the body (Void folds most).</summary>
        public static float Fold(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return 0.10f;
                case WarFamily.Storm: return 0.06f;
                case WarFamily.Void: return 0.36f;
                default: return 0.14f;
            }
        }

        /// <summary>The angle of a plate round the body in radians (x is the sine, z the cosine).</summary>
        public static float Angle(int plate, int count, float turn)
        {
            return turn + plate * Mathf.PI * 2f / Mathf.Max(1, count);
        }

        /// <summary>The height of the middle of a plate as a share of the body's height: plate after plate changes its row.</summary>
        public static float Lift(int plate, int rows)
        {
            if (rows >= 3) return 0.78f - 0.26f * (plate % 3);
            return (plate & 1) == 0 ? 0.70f : 0.32f;
        }

        /// <summary>Plates that are gone at this strength: none when whole, two at half, three near the end, all when it is empty.</summary>
        public static int Gone(float share, int count)
        {
            if (share <= 0.001f) return count;
            int gone = Mathf.FloorToInt((1f - Mathf.Clamp01(share)) * 4f + 0.0001f);
            return Mathf.Clamp(gone, 0, Mathf.Max(0, count - 3));
        }

        /// <summary>True in the second half of the way to the next lost plate: that plate shows cracks already.</summary>
        public static bool Worn(float share)
        {
            if (share <= 0.001f || share >= 0.999f) return false;
            float x = (1f - share) * 4f;
            return x - Mathf.Floor(x) > 0.5f;
        }

        /// <summary>The plate that goes as number k when no hit has chosen one: never the neighbour of the one before.</summary>
        public static int Order(int k, int count)
        {
            if (count <= 1) return 0;
            k = ((k % count) + count) % count;
            if (count == 6) return k < 3 ? 1 + 2 * k : 2 * (k - 3);
            int step = count % 5 == 0 ? 3 : count % 2 == 0 ? 5 : count % 3 == 0 ? 4 : 3;
            return (1 + k * step) % count;
        }

        /// <summary>The difference of two angles in radians, between minus pi and pi.</summary>
        public static float Apart(float a, float b)
        {
            return Mathf.Repeat(a - b + Mathf.PI, Mathf.PI * 2f) - Mathf.PI;
        }

        /// <summary>
        /// The plate a hit strikes: the one whose middle is nearest in angle and height among those still there (a set bit in
        /// gone means that plate is lost). Minus one when none is left.
        /// </summary>
        public static int Nearest(float hitAngle, float hitLift, float turn, WarFamily f, int gone)
        {
            int count = Count(f), rows = Rows(f), best = -1;
            float near = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                if ((gone & (1 << i)) != 0) continue;
                float d = Mathf.Abs(Apart(Angle(i, count, turn), hitAngle)) + Mathf.Abs(Lift(i, rows) - hitLift) * 1.5f;
                if (d < near) { near = d; best = i; }
            }
            return best;
        }

        /// <summary>How far a lost plate has flown (0 to 1) after this share of its flight: fast at first.</summary>
        public static float FlyOut(float u)
        {
            u = Mathf.Clamp01(u);
            return 1f - (1f - u) * (1f - u);
        }

        /// <summary>The size of a lost plate over its flight: whole at first, nothing at the end.</summary>
        public static float FlySize(float u)
        {
            u = Mathf.Clamp01(u);
            return 1f - u * u;
        }

        private static float Saw(float x) { return Mathf.Abs(Mathf.Repeat(x, 1f) * 2f - 1f); }

        /// <summary>The upper edge of a plate at u (minus one is its left side, one its right), as a share of its height from its middle.</summary>
        public static float Top(WarFamily f, float u)
        {
            float a = Mathf.Abs(u);
            switch (f)
            {
                case WarFamily.Ember: return (0.20f + 0.30f * Saw(u * 1.5f + 0.25f)) * (1f - 0.35f * u * u);
                case WarFamily.Storm: return 0.02f + 0.48f * Mathf.Max(0f, 1f - Mathf.Abs(a - 0.75f) / 0.30f);
                case WarFamily.Void: return 0.5f - 0.16f * a;
                default: return 0.5f - 0.44f * Mathf.Pow(a, 1.3f);
            }
        }

        /// <summary>The lower edge of a plate at u, as a share of its height from its middle.</summary>
        public static float Bottom(WarFamily f, float u)
        {
            float a = Mathf.Abs(u);
            switch (f)
            {
                case WarFamily.Ember: return -0.5f + 0.20f * u * u + 0.07f * Saw(u * 1.5f + 0.6f);
                case WarFamily.Storm: return -0.5f + 0.52f * Mathf.Pow(a, 0.7f);
                case WarFamily.Void: return -0.5f + 0.16f * a;
                default: return -0.5f + 0.47f * Mathf.Pow(a, 0.9f);
            }
        }

        /// <summary>A point of the bent plate: x metres along its arc, y metres above its middle. The plate looks along z, away from the body.</summary>
        public static Vector3 Point(WarFamily f, float x, float y)
        {
            float a = x / BentFor;
            return new Vector3(Mathf.Sin(a) * BentFor, y, Mathf.Cos(a) * BentFor - BentFor - Fold(f) * y * y);
        }

        /// <summary>True when this place of the flat plate (metres) lies inside its outline.</summary>
        public static bool Inside(WarFamily f, float x, float y)
        {
            float half = Span(f) * 0.5f * BentFor, tall = Tall(f) * BuiltFor, u = x / half;
            if (u < -1f || u > 1f) return false;
            return y <= Top(f, u) * tall && y >= Bottom(f, u) * tall;
        }

        /// <summary>The clear light of a family (the same numbers as BattleFx.Tint).</summary>
        public static Color Tint(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return new Color(1f, 0.27f, 0.05f);
                case WarFamily.Storm: return new Color(0.20f, 0.93f, 0.86f);
                case WarFamily.Void: return new Color(0.56f, 0.22f, 1f);
                default: return new Color(0.68f, 0.90f, 1f);
            }
        }

        /// <summary>
        /// A colour for the paint: brought to full saturation and kept under white, so it stays a colour by day and at night
        /// (the same rule as the sheet of the moments). bright 1 is the brightest paint, alpha how much it covers.
        /// </summary>
        public static Color Ink(Color c, float bright, float alpha)
        {
            float max = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
            if (max <= 0.0001f) return new Color(0f, 0f, 0f, Mathf.Clamp01(alpha));
            float r = c.r / max, g = c.g / max, b = c.b / max, min = Mathf.Min(r, Mathf.Min(g, b));
            if (min > 0.1f)
            {
                float s = 0.9f / Mathf.Max(0.02f, 1f - min);
                r = Mathf.Clamp01(0.1f + (r - min) * s);
                g = Mathf.Clamp01(0.1f + (g - min) * s);
                b = Mathf.Clamp01(0.1f + (b - min) * s);
            }
            float k = Mathf.Clamp01(bright) * 0.36f;
            return new Color(r * k, g * k, b * k, Mathf.Clamp01(alpha));
        }

        private static Vector2 In(Vector2 a, Vector2 to, float metres)
        {
            Vector2 w = to - a;
            float m = w.magnitude;
            return m < 0.0001f ? a : a + w * (Mathf.Min(metres, m * 0.45f) / m);
        }

        private static void Quad(WarFamily f, List<Vector3> p, List<Color> c, List<int> t, Vector2 a, Vector2 b, Vector2 d, Vector2 e, Color ca, Color cb, Color cd, Color ce)
        {
            int o = p.Count;
            p.Add(Point(f, a.x, a.y)); p.Add(Point(f, b.x, b.y)); p.Add(Point(f, d.x, d.y)); p.Add(Point(f, e.x, e.y));
            c.Add(ca); c.Add(cb); c.Add(cd); c.Add(ce);
            t.Add(o); t.Add(o + 1); t.Add(o + 2); t.Add(o); t.Add(o + 2); t.Add(o + 3);
        }

        private static void Line(WarFamily f, List<Vector3> p, List<Color> c, List<int> t, Vector2 a, Vector2 b, float wide, Color ca, Color cb)
        {
            Vector2 w = b - a;
            if (w.sqrMagnitude < 1e-8f) return;
            w.Normalize();
            Vector2 s = new Vector2(-w.y, w.x) * (wide * 0.5f);
            Quad(f, p, c, t, a - s, a + s, b + s * 0.4f, b - s * 0.4f, ca, ca, cb, cb);
        }

        /// <summary>
        /// One plate as corners, colours and triangles. state 0 is the plate at rest (dark see-through face, bright thin rim),
        /// 1 the plate struck (lit all over), 2 the plate cracked (at rest, with bright cracks from the place of the hits).
        /// It is drawn from both sides; nothing in it is plain white.
        /// </summary>
        public static void Build(WarFamily f, int state, List<Vector3> p, List<Color> c, List<int> t)
        {
            Color tint = Tint(f);
            bool hot = state == 1;
            Color face = hot ? Ink(tint, 0.70f, 0.62f) : Ink(tint, 0.30f, 0.46f), low = hot ? Ink(tint, 0.55f, 0.66f) : Ink(tint, 0.14f, 0.56f);
            Color rim = Ink(tint, 1f, hot ? 1f : 0.96f), band = hot ? Ink(tint, 0.95f, 0.80f) : Ink(tint, 0.60f, 0.58f), cut = Ink(tint, hot ? 1f : 0.5f, 0.6f);
            float tall = Tall(f) * BuiltFor, half = Span(f) * 0.5f * BentFor;
            int n = Columns + 1;
            Vector2[] top = new Vector2[n], bot = new Vector2[n];
            for (int j = 0; j < n; j++)
            {
                float u = -1f + 2f * j / Columns;
                top[j] = new Vector2(u * half, Top(f, u) * tall);
                bot[j] = new Vector2(u * half, Bottom(f, u) * tall);
            }
            // The face: dark, and darker towards its lower edge, so the fighter behind it stays in sight.
            for (int j = 0; j < Columns; j++) Quad(f, p, c, t, top[j], top[j + 1], bot[j + 1], bot[j], face, face, low, low);
            // The outline once round, each corner with the place it leans to: the middle of its own strip, a little inwards.
            int m = n * 2;
            Vector2[] ring = new Vector2[m], goal = new Vector2[m];
            for (int j = 0; j < n; j++)
            {
                Vector2 mid = new Vector2(top[j].x * 0.7f, (top[j].y + bot[j].y) * 0.5f);
                ring[j] = top[j]; goal[j] = mid;
                ring[m - 1 - j] = bot[j]; goal[m - 1 - j] = mid;
            }
            Color clear = new Color(face.r, face.g, face.b, 0f);
            for (int k = 0; k < m; k++)
            {
                int j = (k + 1) % m;
                Vector2 a1 = In(ring[k], goal[k], RimWide), b1 = In(ring[j], goal[j], RimWide), a2 = In(ring[k], goal[k], RimWide + BandWide), b2 = In(ring[j], goal[j], RimWide + BandWide);
                Quad(f, p, c, t, a1, b1, b2, a2, band, band, clear, clear);
                Quad(f, p, c, t, ring[k], ring[j], b1, a1, rim, rim, rim, rim);
            }
            // The cuts of the stone: one down the middle, two to the lower corners.
            int h = Columns / 2;
            Line(f, p, c, t, top[h], bot[h], 0.012f, cut, cut);
            Line(f, p, c, t, new Vector2(0f, (top[h].y + bot[h].y) * 0.5f), In(bot[1], goal[1], RimWide), 0.010f, cut, clear);
            Line(f, p, c, t, new Vector2(0f, (top[h].y + bot[h].y) * 0.5f), In(bot[n - 2], goal[n - 2], RimWide), 0.010f, cut, clear);
            if (state != 2) return;
            // The cracks: five broken lines from the place of the hits, each as long as the plate lets it be.
            Color crack = Ink(tint, 1f, 1f);
            Vector2 from = new Vector2(half * 0.08f, (top[h].y + bot[h].y) * 0.5f + tall * 0.04f);
            for (int k = 0; k < 5; k++)
            {
                float a = k * 1.31f + 0.4f, reach = 0f;
                Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                while (reach < 0.6f && Inside(f, from.x + d.x * (reach + 0.05f), from.y + d.y * (reach + 0.05f))) reach += 0.02f;
                if (reach < 0.06f) continue;
                Vector2 side = new Vector2(-d.y, d.x), was = from;
                for (int s = 1; s <= 3; s++)
                {
                    float jog = s == 3 ? 0f : ((k * 3 + s) % 2 == 0 ? 0.12f : -0.12f) * reach;
                    Vector2 at = from + d * (reach * s / 3f) + side * jog;
                    Line(f, p, c, t, was, at, 0.020f - 0.004f * s, crack, crack);
                    was = at;
                }
            }
        }
    }
}
