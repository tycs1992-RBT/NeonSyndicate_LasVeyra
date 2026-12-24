using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The shapes of the crystal interface as plain sums, free of the engine. For one point of a small picture (x from the
    /// left, y from the top, in points) each gives how bright it is (x, 0 to 1) and how solid (y, 0 to 1). CrystalUi turns
    /// them into textures once, and the tests check that every shape stays inside its picture.
    /// </summary>
    public static class CrystalShapes
    {
        /// <summary>Picture size and unstretched border of the large and the small panel.</summary>
        public const int PanelSize = 64, PanelEdge = 22, SmallSize = 32, SmallEdge = 9;
        /// <summary>Picture of a bar: its two pointed ends keep their length, the middle is stretched.</summary>
        public const int BarWidth = 48, BarHeight = 16, BarEnd = 9;
        /// <summary>The frame of the map and its border.</summary>
        public const int FrameSize = 128, FrameEdge = 58;
        /// <summary>Steps of a filling ring.</summary>
        public const int RingSteps = 32;
        /// <summary>Radius of the map's own round corners, so that they end below the frame.</summary>
        public const float MapCorner = 44f, MapInset = 5f;

        private const float Diagonal = 0.70710678f;

        /// <summary>Dark glass over a bright picture lets more light through than its number says: this evens it out.</summary>
        public static float Dense(float body)
        {
            float open = 1f - Mathf.Clamp01(body);
            return 1f - open * Mathf.Sqrt(open);
        }

        private static float Step01(float d) { return Mathf.Clamp01(d + 0.5f); }

        private static float Line(float d, float at, float half) { return Mathf.Clamp01(half + 0.5f - Mathf.Abs(d - at)); }

        /// <summary>How far a point lies inside a box with cut corners (negative outside). big cuts top left and bottom right.</summary>
        public static float Cut(float x, float y, float w, float h, float big, float small)
        {
            float d = Mathf.Min(Mathf.Min(x, w - x), Mathf.Min(y, h - y));
            d = Mathf.Min(d, (x + y - big) * Diagonal);
            d = Mathf.Min(d, (w - x + h - y - big) * Diagonal);
            d = Mathf.Min(d, (w - x + y - small) * Diagonal);
            return Mathf.Min(d, (x + h - y - small) * Diagonal);
        }

        /// <summary>The dark glass of a panel: lighter at the top, with a ground facet along the two large cuts.</summary>
        public static Vector2 PanelBody(float x, float y, bool small)
        {
            float s = small ? SmallSize : PanelSize, big = small ? 6f : 14f, little = small ? 3f : 6f, bevel = small ? 3f : 7f;
            float d = Cut(x, y, s, s, big, little);
            float bright = Mathf.Lerp(0.92f, 0.62f, y / s);
            if ((x + y - big) * Diagonal < bevel) bright = 1f;
            else if ((s - x + s - y - big) * Diagonal < bevel) bright = 0.50f;
            return new Vector2(bright, Step01(d));
        }

        /// <summary>The lit edge of a panel: a thin line, a soft glow inside it, the seam of the ground facet and a sheen at the top.</summary>
        public static Vector2 PanelLight(float x, float y, bool small)
        {
            float s = small ? SmallSize : PanelSize, big = small ? 6f : 14f, little = small ? 3f : 6f, bevel = small ? 3f : 7f;
            float d = Cut(x, y, s, s, big, little);
            if (d < -0.5f) return Vector2.zero;
            float side = 1f - 0.5f * (x + y) / (2f * s);
            float a = Line(d, 0.9f, 0.55f) * side + (small ? 0.16f : 0.20f) * Mathf.Exp(-Mathf.Max(0f, d) / (small ? 2.2f : 4.2f)) * side;
            float top = (x + y - big) * Diagonal, foot = (2f * s - x - y - big) * Diagonal;
            if (d > 1f) a += 0.34f * Line(top, bevel, 0.4f) + 0.16f * Line(foot, bevel, 0.4f);
            if (top < bevel) a += 0.10f;
            float t = 1f - y / s;
            a += 0.075f * t * t;
            return new Vector2(1f, Mathf.Clamp01(a) * Step01(d));
        }

        private static float BarInside(float x, float y, float cut)
        {
            float half = BarHeight * 0.5f, side = Mathf.Min(x, BarWidth - x), up = half - Mathf.Abs(y - half);
            // Pointed ends: the box closes toward its middle line.
            float point = (side - (1f - up / half) * cut) * 0.8f;
            return Mathf.Min(up, point);
        }

        /// <summary>The empty setting of a bar: dark, with a faint rim.</summary>
        public static Vector2 BarBack(float x, float y)
        {
            float d = BarInside(x, y, BarEnd - 1f);
            float rim = Line(d, 1f, 0.8f);
            return new Vector2(Mathf.Lerp(0.16f, 0.62f, rim), Step01(d));
        }

        /// <summary>The filled part of a bar: a long cut stone, bright on its upper face, deep below its edge.</summary>
        public static Vector2 BarFill(float x, float y)
        {
            float d = BarInside(x, y, BarEnd - 1f), v = y / BarHeight;
            float bright = v < 0.16f ? 0.82f : v < 0.44f ? 1f : v < 0.56f ? 0.80f : v < 0.86f ? 0.62f : 0.46f;
            // The two end faces: the left one catches the light.
            float end = BarEnd - 1f;
            if (x < end * 0.9f) bright = Mathf.Min(1f, bright * 1.12f);
            else if (BarWidth - x < end * 0.9f) bright = Mathf.Min(1f, bright * 1.25f);
            return new Vector2(bright, Step01(d));
        }

        /// <summary>Slanting faces for a tall bar, one picture beside the other without a seam. Width 48, height 16.</summary>
        public static Vector2 BarCuts(float x, float y)
        {
            float v = y / BarHeight, up = v < 0.5f ? 1f : -1f, k = Mathf.Repeat(x + up * (v - 0.5f) * 14f, 24f);
            float a = Line(k, 12f, 0.35f) * 0.55f;
            if (k < 12f) a += 0.14f;
            return new Vector2(1f, a * (v < 0.5f ? 1f : 0.55f));
        }

        /// <summary>A tall six-sided stone. Coordinates from -1 to 1, v up. Gives brightness and body.</summary>
        public static Vector2 Gem(float u, float v)
        {
            float au = Mathf.Abs(u), av = Mathf.Abs(v);
            float w = av < 0.42f ? 0.74f : Mathf.Lerp(0.74f, 0f, (av - 0.42f) / 0.54f);
            float d = w - au;
            if (d < -0.05f) return Vector2.zero;
            float bright;
            // The flat face in the middle, and six faces around it.
            float tw = av < 0.30f ? 0.36f : Mathf.Lerp(0.36f, 0f, (av - 0.30f) / 0.30f);
            if (au < tw) bright = u + v * 0.6f > 0.02f ? 0.88f : 1f;
            else if (v > 0.30f) bright = u < 0f ? 1f : 0.72f;
            else if (v < -0.30f) bright = u < 0f ? 0.60f : 0.42f;
            else bright = u < 0f ? 0.86f : 0.54f;
            return new Vector2(bright, Mathf.Clamp01(d * 18f + 0.3f));
        }

        /// <summary>The setting of a stone: its outline and a breath of glass inside.</summary>
        public static Vector2 GemRim(float u, float v)
        {
            float au = Mathf.Abs(u), av = Mathf.Abs(v);
            float w = av < 0.42f ? 0.74f : Mathf.Lerp(0.74f, 0f, (av - 0.42f) / 0.54f);
            float d = w - au;
            if (d < -0.06f) return Vector2.zero;
            return new Vector2(1f, Mathf.Clamp01((0.07f - Mathf.Abs(d - 0.05f)) * 20f) + (d > 0.05f ? 0.13f : 0f));
        }

        /// <summary>A ring of 24 small faces. fill lights it clockwise from the top; a negative fill gives the empty setting.</summary>
        public static Vector2 RingFace(float u, float v, float fill)
        {
            float r = Mathf.Sqrt(u * u + v * v);
            float band = Mathf.Clamp01((0.115f - Mathf.Abs(r - 0.85f)) * 42f);
            if (band <= 0f) return Vector2.zero;
            float turn = Mathf.Repeat(Mathf.Atan2(u, v) / (Mathf.PI * 2f), 1f);
            float face = Mathf.Repeat(turn * 24f, 1f);
            float bright = r > 0.86f ? 0.78f : 1f;
            if (((int)(turn * 24f) & 1) == 0) bright *= 0.86f;
            if (face < 0.06f) bright *= 0.7f;
            if (fill < 0f) return new Vector2(Mathf.Lerp(0.3f, 0.6f, Mathf.Clamp01((r - 0.91f) * 30f)), band * 0.85f);
            float edge = Mathf.Clamp01((fill - turn) * 60f + 0.5f);
            if (fill <= 0f) edge = 0f;
            else if (fill >= 1f) edge = 1f;
            return new Vector2(bright, band * edge);
        }

        /// <summary>An eight-sided setting for a picture: dark ground, bevelled rim.</summary>
        public static Vector2 Socket(float u, float v)
        {
            float au = Mathf.Abs(u), av = Mathf.Abs(v);
            float d = 0.97f - Mathf.Max(Mathf.Max(au, av), (au + av) * Diagonal);
            if (d < -0.03f) return Vector2.zero;
            float rim = Mathf.Clamp01((0.055f - Mathf.Abs(d - 0.055f)) * 26f);
            float light = 0.72f + 0.28f * Mathf.Clamp01((v - u) * 0.7f + 0.5f);
            return new Vector2(Mathf.Lerp(0.20f - 0.07f * v * -1f, light, rim), Mathf.Clamp01(d * 26f + 0.4f));
        }

        /// <summary>A soft round light.</summary>
        public static Vector2 Glow(float u, float v)
        {
            float d = Mathf.Clamp01(1f - Mathf.Sqrt(u * u + v * v));
            return new Vector2(1f, d * d * (0.6f + 0.4f * d));
        }

        /// <summary>The iron of a hanging lantern: ring, roof, two posts, foot. Coordinates from -1 to 1, v up, half as wide as tall.</summary>
        public static Vector2 LanternFrame(float u, float v)
        {
            float au = Mathf.Abs(u), a = 0f, bright = 0.8f;
            // The ring it hangs from.
            float ring = Mathf.Sqrt(u * u + (v - 0.86f) * (v - 0.86f) * 1.6f);
            a = Mathf.Max(a, Mathf.Clamp01((0.055f - Mathf.Abs(ring - 0.14f)) * 24f));
            // The roof widens downward, the foot closes again.
            if (v <= 0.74f && v >= 0.40f)
            {
                float w = Mathf.Lerp(0.14f, 0.74f, (0.74f - v) / 0.30f);
                a = Mathf.Max(a, Mathf.Clamp01((Mathf.Min(w, 0.74f) - au) * 16f + 0.4f));
                bright = u < 0f ? 1f : 0.70f;
                if (v < 0.47f) bright *= 0.8f;
            }
            if (v < 0.42f && v > -0.62f)
            {
                float w = Mathf.Lerp(0.60f, 0.50f, (0.42f - v) / 1.04f);
                a = Mathf.Max(a, Mathf.Clamp01((0.065f - Mathf.Abs(au - w)) * 26f));
                if (u < 0f) bright = 1f;
            }
            if (v <= -0.58f && v >= -0.94f)
            {
                float w = v > -0.72f ? 0.66f : Mathf.Lerp(0.52f, 0.16f, (-0.72f - v) / 0.22f);
                a = Mathf.Max(a, Mathf.Clamp01((w - au) * 16f + 0.4f));
                bright = u < 0f ? 0.94f : 0.62f;
            }
            return new Vector2(bright, a);
        }

        /// <summary>The light in a lantern: a small crystal and the glow behind its glass.</summary>
        public static Vector2 LanternLight(float u, float v)
        {
            float w = Mathf.Lerp(0.60f, 0.50f, (0.42f - v) / 1.04f);
            float glass = v < 0.42f && v > -0.60f && Mathf.Abs(u) < w ? 1f : 0f;
            float du = u * 1.2f, dv = v + 0.08f, r = Mathf.Sqrt(du * du + dv * dv);
            float glow = glass * Mathf.Clamp01(0.62f - r * 0.40f);
            float d = 1f - (Mathf.Abs(u) / 0.27f + Mathf.Abs(v + 0.08f) / 0.40f);
            float stone = Mathf.Clamp01(d * 8f);
            float bright = u < 0f ? 1f : 0.86f;
            return new Vector2(Mathf.Lerp(0.80f, bright, stone), Mathf.Max(glow, stone));
        }

        /// <summary>The map's setting: an eight-sided frame of dark stone with a gold line outside and a pale one inside.
        /// Gives the ground's brightness, how solid it is, and in edge the gold (x) and the pale line (y).</summary>
        public static Vector2 MapFrame(float x, float y, out Vector2 edge)
        {
            const float outer = 34f, band = 8f;
            float s = FrameSize, d = Cut(x, y, s, s, outer, outer), inner = d - band;
            edge = Vector2.zero;
            if (d < -0.5f || inner > 1.5f) return Vector2.zero;
            // Which of the eight sides this is decides how much light it takes.
            float cx = Mathf.Min(x, s - x), cy = Mathf.Min(y, s - y);
            bool corner = (cx + cy - outer) * Diagonal <= Mathf.Min(cx, cy) + 0.5f && cx + cy < outer + band * 2f + 6f;
            bool left = x < s * 0.5f, top = y < s * 0.5f;
            float light;
            if (corner) light = left && top ? 1f : !left && !top ? 0.34f : top ? 0.80f : 0.52f;
            else if (cy < cx) light = top ? 0.74f : 0.38f;
            else light = left ? 0.62f : 0.46f;
            // A bevel: the outer half of the band is a little brighter than the inner half.
            light *= d < band * 0.5f ? 1f : 0.72f;
            edge = new Vector2(Line(d, 0.9f, 0.6f), Line(inner, -0.6f, 0.35f) * 0.8f);
            return new Vector2(light, Step01(d) * Mathf.Clamp01(0.9f - inner));
        }

        /// <summary>The city's coin: a gold rim, eight-sided, with a violet stone set in it. Gives the colour, how solid it is in a.</summary>
        public static Color Coin(float u, float v)
        {
            float au = Mathf.Abs(u), av = Mathf.Abs(v);
            float r = Mathf.Lerp(Mathf.Sqrt(u * u + v * v), Mathf.Max(Mathf.Max(au, av), (au + av) * Diagonal), 0.6f);
            float d = 0.95f - r;
            if (d < -0.05f) return new Color(0f, 0f, 0f, 0f);
            float light = Mathf.Clamp01((v - u) * 0.35f + 0.55f);
            Color gold = Color.Lerp(new Color(0.56f, 0.36f, 0.12f), new Color(1f, 0.86f, 0.48f), light);
            if (d > 0.13f && d < 0.20f) gold = Color.Lerp(gold, new Color(0.40f, 0.24f, 0.08f), 0.65f);
            Vector2 stone = Gem(u * 1.75f, v * 1.65f);
            Color violet = Color.Lerp(new Color(0.26f, 0.10f, 0.50f), new Color(0.84f, 0.72f, 1f), stone.x * stone.x);
            Color c = Color.Lerp(gold, violet, stone.y);
            c.a = Mathf.Clamp01(d * 16f + 0.4f);
            return c;
        }
    }
}
