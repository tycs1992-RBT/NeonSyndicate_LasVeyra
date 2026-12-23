using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The pictures of the gun effects, painted in code: the muzzle star, the soft tail of a shot, glowing cracks, the hot
    /// rim of a fresh metal mark and one mark per surface. The marks are painted so that dark is deep and bright is high;
    /// their relief is read from that, so they catch the light like a real dent.
    /// </summary>
    public static partial class Tex
    {
        /// <summary>The picture of the muzzle star: a six pointed star on the left, a blade of light on the right.</summary>
        public static Texture2D LookGunStar()
        {
            return Edge(Make("look gun star", 256, 128, true, (x, y, u, v) =>
            {
                float g;
                if (u < 0.5f)
                {
                    Vector2 p = new Vector2(u * 4f - 1f, v * 2f - 1f);
                    float d = p.magnitude, a = Mathf.Atan2(p.y, p.x);
                    // Long and short points in turn, each a little different, so it never looks like a drawn sign.
                    float point = Mathf.Pow(Mathf.Abs(Mathf.Cos(a * 3f)), 9f) * (0.72f + 0.28f * Mathf.Cos(a * 2f + 0.7f));
                    float reach = 0.16f + 0.80f * point;
                    float ray = Mathf.Clamp01(1f - d / reach);
                    g = Mathf.Clamp01(ray * ray * 1.7f + Mathf.Exp(-d * d * 16f) * 1.1f);
                    g *= Mathf.Clamp01((1f - d) * 8f);
                }
                else
                {
                    float side = Mathf.Abs((u - 0.75f) * 4f);
                    float wide = Mathf.Lerp(0.62f, 0.04f, Mathf.Pow(v, 0.7f));
                    float across = Mathf.Clamp01(1f - side / wide);
                    g = across * across * Mathf.Clamp01(1.2f - v * 1.2f) * Mathf.Clamp01(v * 14f);
                }
                return new Color(1f, 1f, 1f, 1f) * g;
            }));
        }

        /// <summary>The soft cross section of a shot's tail: bright in the middle, nothing at the edges.</summary>
        public static Texture2D LookGunTail()
        {
            return Edge(Make("look gun tail", 8, 32, false, (x, y, u, v) =>
            {
                float s = 1f - Mathf.Abs(v * 2f - 1f);
                float g = s * s * (3f - 2f * s);
                return new Color(1f, 1f, 1f, 1f) * g;
            }));
        }

        /// <summary>Glowing cracks on black, laid over a plate that is about to break.</summary>
        public static Texture2D LookGunCracks()
        {
            return Make("look gun cracks", 128, 128, true, (x, y, u, v) =>
            {
                Vector2 p = new Vector2(u - 0.46f, v - 0.52f);
                float near = 9f;
                for (int i = 0; i < 6; i++)
                {
                    float a = (i + 0.34f * Jump(i, 61)) * Mathf.PI / 3f, len = 0.30f + 0.13f * Mathf.Abs(Jump(i, 62)), at = 0.10f + 0.09f * Mathf.Abs(Jump(i, 63));
                    Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    near = Mathf.Min(near, Break(p, dir, len, 71 + i));
                    float turn = a + (i % 2 == 0 ? 0.72f : -0.66f);
                    near = Mathf.Min(near, Break(p - dir * at, new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)), len * 0.52f, 81 + i) * 1.35f);
                }
                float line = Mathf.Clamp01(1.4f - near / 0.0095f), halo = Mathf.Exp(-near * 44f) * 0.32f;
                return new Color(1f, 1f, 1f, 1f) * Mathf.Clamp01(line + halo);
            });
        }

        /// <summary>How far a point is from a break that runs from the origin along dir and kinks; the break gets thinner towards its end.</summary>
        private static float Break(Vector2 p, Vector2 dir, float length, int seed)
        {
            float along = Vector2.Dot(p, dir);
            if (along < 0f || along > length) return 9f;
            float across = p.x * -dir.y + p.y * dir.x;
            across += (Kink(along / length * 4f, seed) * 0.030f + Kink(along / length * 9f, seed + 40) * 0.010f) * Mathf.Clamp01(along * 12f);
            return Mathf.Abs(across) * (1f + 1.1f * along / length);
        }

        /// <summary>A line of straight pieces between points that jump sideways (-1 to 1).</summary>
        private static float Kink(float t, int seed)
        {
            int i = Mathf.FloorToInt(t);
            return Mathf.Lerp(Jump(i, seed), Jump(i + 1, seed), t - i);
        }

        private static float Jump(int i, int seed) { return MathUtil.Hash01(i, seed) * 2f - 1f; }

        /// <summary>0 before an edge, 1 past it, soft over a pixel and a half, so outlines are not stepped.</summary>
        private static float Past(float x, float edge) { return Mathf.Clamp01((x - edge) / 0.034f + 0.5f); }

        /// <summary>The hot rim of a fresh metal mark.</summary>
        public static Texture2D LookGunRim()
        {
            return Edge(Make("look gun rim", 64, 64, true, (x, y, u, v) =>
            {
                float d = new Vector2(u - 0.5f, v - 0.5f).magnitude * 2f;
                float ring = Mathf.Exp(-Mathf.Pow((d - 0.42f) / 0.11f, 2f)), core = Mathf.Exp(-d * d * 14f) * 0.45f;
                return new Color(1f, 1f, 1f, 1f) * Mathf.Clamp01((ring + core) * Mathf.Clamp01((1f - d) * 5f));
            }));
        }

        /// <summary>The picture of a mark (transparent around it).</summary>
        public static Texture2D LookGunMark(GunMark m)
        {
            int size = m == GunMark.Glass || m == GunMark.Scorch || m == GunMark.Water ? 128 : 96;
            return Edge(Make("look gun mark " + (int)m, size, size, true, (x, y, u, v) => LookGunPixel(m, u, v)));
        }

        /// <summary>The relief of a mark, read from its picture.</summary>
        public static Texture2D LookGunRelief(GunMark m)
        {
            return Edge(NormalFrom(LookGunMark(m), m == GunMark.Snow || m == GunMark.Sand ? 2.4f : 3.6f));
        }

        private static Texture2D Edge(Texture2D t)
        {
            if (t != null) t.wrapMode = TextureWrapMode.Clamp;
            return t;
        }

        private static Color Grey(float l, float a) { return new Color(l, l, l, Mathf.Clamp01(a)); }

        private static Color Tinted(Color c, float l, float a) { return new Color(Mathf.Clamp01(c.r * l), Mathf.Clamp01(c.g * l), Mathf.Clamp01(c.b * l), Mathf.Clamp01(a)); }

        /// <summary>One point of a mark's picture as plain maths (0 to 1 across the picture, clear around the mark).</summary>
        public static Color LookGunPixel(GunMark m, float u, float v)
        {
            Vector2 p = new Vector2(u * 2f - 1f, v * 2f - 1f);
            float d = p.magnitude;
            Vector2 way = d > 0.0001f ? p / d : Vector2.right;
            float turn = Mathf.Atan2(p.y, p.x);
            // Uneven outline: noise walked along a circle, so it closes without a seam.
            float torn = Fbm(way.x * 0.24f + 0.5f, way.y * 0.24f + 0.5f, 5, 3, 211 + (int)m * 17) - 0.5f;
            float grain = Fbm(u, v, 9, 3, 97 + (int)m * 31) - 0.5f;
            switch (m)
            {
                case GunMark.Metal:
                {
                    float hole = 0.24f + torn * 0.10f, lip = hole + 0.15f + torn * 0.08f, past = Past(d, lip);
                    float l = Mathf.Lerp(0.03f + 0.05f * d / hole, 0.86f - 0.24f * (d - hole) / (lip - hole) + grain * 0.2f, Past(d, hole));
                    return Grey(Mathf.Lerp(l, 0.20f + grain * 0.1f, past), Mathf.Lerp(1f, (0.80f - d) * 0.9f, past));
                }
                case GunMark.Glass:
                    return GlassPixel(p, d, turn, grain);
                case GunMark.Wood:
                {
                    Vector2 q = new Vector2(p.x * 2.1f, p.y * 0.95f);
                    float e = q.magnitude, fibre = Fbm(u * 3f, v * 0.35f, 8, 3, 331) - 0.5f;
                    if (e < 0.24f + torn * 0.12f) return Tinted(new Color(0.12f, 0.07f, 0.04f), 1f, 1f);
                    if (e < 0.74f + fibre * 0.7f) return Tinted(new Color(0.76f, 0.56f, 0.34f), 0.92f + fibre * 0.7f, 1f);
                    return new Color(0.3f, 0.2f, 0.12f, Mathf.Clamp01((0.95f - e) * 0.8f));
                }
                case GunMark.Soil:
                {
                    float edge = 0.62f + torn * 0.5f, k = d / Mathf.Max(0.05f, edge);
                    float l = Mathf.Lerp(0.10f + 0.18f * k, 0.42f - 0.2f * (k - 0.62f), Past(k, 0.62f));
                    return Tinted(new Color(0.78f, 0.60f, 0.42f), l + grain * 0.28f, (1.12f - k) * 3.2f * Mathf.Clamp01((1f - d) * 9f));
                }
                case GunMark.Sand:
                {
                    float edge = 0.66f + torn * 0.24f, k = d / Mathf.Max(0.05f, edge);
                    float l = Mathf.Lerp(0.50f + 0.34f * k * k, 0.90f - 0.55f * (k - 0.7f), Past(k, 0.7f));
                    return Tinted(new Color(0.93f, 0.80f, 0.60f), l + grain * 0.12f, (1.25f - k) * 1.9f * Mathf.Clamp01((1f - d) * 7f));
                }
                case GunMark.Snow:
                {
                    float edge = 0.62f + torn * 0.32f, k = d / Mathf.Max(0.05f, edge);
                    float l = Mathf.Lerp(0.50f + 0.40f * k * k, 1.02f - 0.25f * (k - 0.66f), Past(k, 0.66f));
                    return Tinted(new Color(0.88f, 0.94f, 1f), l + grain * 0.08f, (1.24f - k) * 2.2f * Mathf.Clamp01((1f - d) * 7f));
                }
                case GunMark.Water:
                {
                    float ring = 0f;
                    for (int k = 0; k < 3; k++) ring += Mathf.Exp(-Mathf.Pow((d - (0.9f - k * 0.26f)) / 0.035f, 2f)) * (1f - 0.24f * k);
                    return new Color(0.88f, 0.96f, 1f, Mathf.Clamp01(ring * 0.75f + Mathf.Clamp01(0.2f - d) * 1.2f));
                }
                case GunMark.Crystal:
                    return CrystalPixel(p, d, way, turn);
                case GunMark.Scorch:
                {
                    // Soot thrown outward: many uneven streaks, soft at their ends, pale ash in the middle.
                    float ray = Fbm(way.x * 0.45f + 0.5f, way.y * 0.45f + 0.5f, 11, 2, 557) - 0.5f;
                    float edge = 0.60f + (torn * 0.6f + ray * 0.9f) * Mathf.SmoothStep(0f, 1f, d * 2.6f - 0.25f);
                    float a = Mathf.Clamp01((edge - d) * 2.1f + 0.1f) * Mathf.Clamp01(0.90f + grain * 0.7f) * Mathf.Clamp01((1f - d) * 5f);
                    float ash = Mathf.Lerp(0.17f + grain * 0.22f, 0.045f + grain * 0.05f, Mathf.SmoothStep(0f, 1f, d / 0.42f + torn * 0.8f));
                    return Tinted(new Color(1f, 0.94f, 0.88f), Mathf.Max(0.02f, ash), a * 0.95f);
                }
                default:
                {
                    // Stone: a dark pit, a bright broken lip and flat chips that came off around it.
                    float pit = 0.26f + torn * 0.24f, lip = pit + 0.22f + torn * 0.40f;
                    float chip = Mathf.Min(0.90f, lip + Mathf.Abs(Mathf.Sin(turn * 2.5f + 0.6f)) * 0.26f + torn * 0.5f);
                    float l = Mathf.Lerp(0.09f + 0.20f * d / Mathf.Max(0.02f, pit) + grain * 0.12f, 0.74f - 0.26f * (d - pit) / Mathf.Max(0.02f, lip - pit) + grain * 0.36f, Past(d, pit));
                    float past = Past(d, lip), flat = 1f - Past(d, chip);
                    l = Mathf.Lerp(l, Mathf.Lerp(0.14f, 0.56f + grain * 0.3f, flat), past);
                    return Grey(l, Mathf.Lerp(1f, Mathf.Lerp((0.86f - d) * 0.5f, 0.62f, flat), past));
                }
            }
        }

        /// <summary>
        /// Broken glass: straight cracks from a small hole, joined by short straight ones, with pale splinters between them.
        /// </summary>
        private static Color GlassPixel(Vector2 p, float d, float turn, float grain)
        {
            const int rays = 11;
            float line = 0f, pale = 0f;
            for (int i = 0; i < rays; i++)
            {
                float a = GlassTurn(i), b = GlassTurn(i + 1), reach = GlassReach(i), next = GlassReach((i + 1) % rays);
                Vector2 da = new Vector2(Mathf.Cos(a), Mathf.Sin(a)), db = new Vector2(Mathf.Cos(b), Mathf.Sin(b));
                float along = Vector2.Dot(p, da);
                if (along > 0f && along < reach)
                {
                    float off = Mathf.Abs(p.x * -da.y + p.y * da.x + 0.016f * Kink(along * 5f, 300 + i));
                    line = Mathf.Max(line, Mathf.Clamp01(1.3f - off / 0.013f) * Mathf.Clamp01((reach - along) * 4f + 0.25f));
                }
                for (int k = 0; k < 3; k++)
                {
                    float ra = GlassRing(i, k), rb = GlassRing((i + 1) % rays, k);
                    if (MathUtil.Hash01(i * 13 + k, 21) < 0.16f + 0.2f * k || ra > reach || rb > next) continue;
                    Vector2 from = da * ra, to = db * rb;
                    line = Mathf.Max(line, Mathf.Clamp01(1.2f - Off(p, from, to) / 0.012f) * (0.95f - 0.16f * k));
                    // The splinter inside this short crack.
                    if (k < 2 && Side(from, to, p) > 0f && Side(Vector2.zero, da, p) > 0f && Side(Vector2.zero, db, p) < 0f) pale = Mathf.Max(pale, 0.05f + 0.22f * MathUtil.Hash01(i * 5 + k, 27));
                }
            }
            float crushed = Mathf.Clamp01((0.20f - d) * 7f) * Mathf.Clamp01(0.62f + grain * 1.6f);
            Color c = new Color(0.86f, 0.94f, 1f, Mathf.Clamp01(Mathf.Max(line * Mathf.Clamp01(1.15f - d * 0.45f), Mathf.Max(pale, crushed))));
            return Color.Lerp(new Color(0.03f, 0.04f, 0.05f, 1f), c, Past(d, 0.075f + 0.02f * Mathf.Sin(turn * 5f)));
        }

        private static float GlassTurn(int i) { return (i + 0.36f * Jump(i % 11, 5)) * Mathf.PI * 2f / 11f; }

        private static float GlassReach(int i) { return 0.56f + 0.40f * MathUtil.Hash01(i, 8); }

        private static float GlassRing(int i, int k) { return 0.21f + 0.19f * k + 0.045f * Jump(i * 7 + k, 9); }

        /// <summary>Positive on the left of the line from a to b.</summary>
        private static float Side(Vector2 a, Vector2 b, Vector2 p) { return (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x); }

        /// <summary>The distance from a point to a piece of a line.</summary>
        private static float Off(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.00001f, ab.sqrMagnitude));
            return (p - a - ab * t).magnitude;
        }

        /// <summary>A chip out of crystal: an uneven hollow of flat bright faces with straight edges, and a few hair cracks.</summary>
        private static Color CrystalPixel(Vector2 p, float d, Vector2 way, float turn)
        {
            const int faces = 7;
            float at = turn < 0f ? turn + Mathf.PI * 2f : turn;
            for (int i = 0; i < faces; i++)
            {
                float a = CrystalTurn(i), b = i == faces - 1 ? CrystalTurn(0) + Mathf.PI * 2f : CrystalTurn(i + 1), t = at < CrystalTurn(0) ? at + Mathf.PI * 2f : at;
                if (t < a || t >= b) continue;
                int j = (i + 1) % faces;
                Vector2 da = new Vector2(Mathf.Cos(a), Mathf.Sin(a)), db = new Vector2(Mathf.Cos(b), Mathf.Sin(b));
                float rim = Cut(way, da * CrystalReach(i), db * CrystalReach(j)), pit = Cut(way, da * CrystalReach(i) * 0.42f, db * CrystalReach(j) * 0.34f);
                float edge = Mathf.Min(Mathf.Abs(p.x * -da.y + p.y * da.x), Mathf.Abs(p.x * -db.y + p.y * db.x));
                float face = 0.46f + 0.46f * MathUtil.Hash01(i, 37), deep = 0.13f + 0.20f * MathUtil.Hash01(i, 39);
                float l = Mathf.Lerp(deep, face, Past(d, pit));
                l = Mathf.Lerp(1f, l, Mathf.Clamp01(Mathf.Min(edge, Mathf.Abs(d - pit)) / 0.026f));
                float hair = i % 2 == 0 && d < 0.96f ? Mathf.Clamp01(1.2f - Mathf.Abs(p.x * -da.y + p.y * da.x + 0.02f * Kink(d * 6f, 400 + i)) / 0.012f) * Mathf.Clamp01((0.96f - d) * 3f) * 0.7f : 0f;
                float inside = 1f - Past(d, rim);
                return Tinted(new Color(0.80f, 0.93f, 1f), Mathf.Lerp(1f, l, inside), Mathf.Max(inside * 0.94f, hair));
            }
            return new Color(0.8f, 0.93f, 1f, 0f);
        }

        private static float CrystalTurn(int i) { return (i + 0.32f + 0.28f * Jump(i, 31)) * Mathf.PI * 2f / 7f; }

        private static float CrystalReach(int i) { return 0.42f + 0.44f * MathUtil.Hash01(i, 33); }

        /// <summary>How far a ray from the middle runs until it meets the line through a and b.</summary>
        private static float Cut(Vector2 way, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float over = way.x * ab.y - way.y * ab.x;
            return Mathf.Abs(over) < 0.0001f ? 1f : Mathf.Abs((a.x * ab.y - a.y * ab.x) / over);
        }
    }
}
