using System;

namespace NeonSyndicate
{
    /// <summary>
    /// The letters of the game's name as straight strokes on a small grid (4 wide, 6 high, y down), so they can be drawn
    /// as cut crystal: every stroke a facet, every corner a point. Also the slow sway of the title camera. Plain maths.
    /// </summary>
    public static class TitleLetters
    {
        /// <summary>The first row of the name.</summary>
        public const string Name = "NEON SYNDICATE";
        /// <summary>The second row: the place.</summary>
        public const string Place = "LAS VEYRA";
        /// <summary>The height of the grid a letter is drawn on.</summary>
        public const float Rows = 6f;
        /// <summary>The widest turn of the title camera to one side, in degrees (2 degrees from end to end).</summary>
        public const float SwayDegrees = 1f;
        /// <summary>Seconds for one full sway there and back.</summary>
        public const float SwaySeconds = 46f;

        private static readonly float[] None = new float[0];
        private static readonly float[] A = { 0, 6, 2, 0, 2, 0, 4, 6, 1, 4, 3, 4 };
        private static readonly float[] C = { 4, 1, 3, 0, 3, 0, 1, 0, 1, 0, 0, 1, 0, 1, 0, 5, 0, 5, 1, 6, 1, 6, 3, 6, 3, 6, 4, 5 };
        private static readonly float[] D = { 0, 0, 0, 6, 0, 0, 2.6f, 0, 2.6f, 0, 4, 1.4f, 4, 1.4f, 4, 4.6f, 4, 4.6f, 2.6f, 6, 2.6f, 6, 0, 6 };
        private static readonly float[] E = { 0, 0, 0, 6, 0, 0, 4, 0, 0, 3, 3, 3, 0, 6, 4, 6 };
        private static readonly float[] I = { 0.5f, 0, 0.5f, 6 };
        private static readonly float[] L = { 0, 0, 0, 6, 0, 6, 4, 6 };
        private static readonly float[] N = { 0, 6, 0, 0, 0, 0, 4, 6, 4, 6, 4, 0 };
        private static readonly float[] O = { 1, 0, 3, 0, 3, 0, 4, 1, 4, 1, 4, 5, 4, 5, 3, 6, 3, 6, 1, 6, 1, 6, 0, 5, 0, 5, 0, 1, 0, 1, 1, 0 };
        private static readonly float[] R = { 0, 6, 0, 0, 0, 0, 3, 0, 3, 0, 4, 1, 4, 1, 4, 2, 4, 2, 3, 3, 3, 3, 0, 3, 2, 3, 4, 6 };
        private static readonly float[] S = { 4, 1, 3, 0, 3, 0, 1, 0, 1, 0, 0, 1, 0, 1, 0, 2, 0, 2, 1, 3, 1, 3, 3, 3, 3, 3, 4, 4, 4, 4, 4, 5, 4, 5, 3, 6, 3, 6, 1, 6, 1, 6, 0, 5 };
        private static readonly float[] T = { 0, 0, 4, 0, 2, 0, 2, 6 };
        private static readonly float[] V = { 0, 0, 2, 6, 2, 6, 4, 0 };
        private static readonly float[] Y = { 0, 0, 2, 3, 2, 3, 4, 0, 2, 3, 2, 6 };

        /// <summary>The strokes of a letter as x0, y0, x1, y1 one after the other; empty for a space or an unknown sign.</summary>
        public static float[] Strokes(char c)
        {
            switch (char.ToUpperInvariant(c))
            {
                case 'A': return A;
                case 'C': return C;
                case 'D': return D;
                case 'E': return E;
                case 'I': return I;
                case 'L': return L;
                case 'N': return N;
                case 'O': return O;
                case 'R': return R;
                case 'S': return S;
                case 'T': return T;
                case 'V': return V;
                case 'Y': return Y;
                default: return None;
            }
        }

        /// <summary>How wide a letter is on the grid (a space is 2.4, the I is 1).</summary>
        public static float Wide(char c)
        {
            if (c == ' ') return 2.4f;
            return char.ToUpperInvariant(c) == 'I' ? 1f : 4f;
        }

        /// <summary>The width of a line of text whose letters are height high and stand gap apart (gap in grid squares).</summary>
        public static float LineWidth(string text, float height, float gap)
        {
            if (string.IsNullOrEmpty(text)) return 0f;
            float sum = 0f;
            for (int i = 0; i < text.Length; i++) sum += Wide(text[i]) + (i > 0 ? gap : 0f);
            return sum * height / Rows;
        }

        /// <summary>The turn of the title camera now: yaw and pitch in degrees around its rest, slow and without a jump.</summary>
        public static void Sway(float clock, out float yaw, out float pitch)
        {
            float t = Math.Max(0f, clock) * 6.2831853f / SwaySeconds;
            yaw = (float)Math.Sin(t) * SwayDegrees;
            pitch = (float)Math.Sin(t * 0.63f + 0.8f) * SwayDegrees * 0.25f;
        }

        /// <summary>How bright the facet of a stroke is (0.35 to 1), lit from the upper left: dx, dy is the way the stroke runs.</summary>
        public static float Facet(float dx, float dy)
        {
            float len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len < 1e-5f) return 0.7f;
            // The normal of the stroke, turned to the side the light comes from.
            float nx = -dy / len, ny = dx / len, lit = Math.Abs(nx * -0.60f + ny * -0.80f);
            return 0.35f + 0.65f * lit;
        }
    }
}
