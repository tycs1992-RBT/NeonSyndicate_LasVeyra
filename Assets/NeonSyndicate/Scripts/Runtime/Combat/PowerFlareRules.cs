using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The drawing rules of the light of the crystal powers: a flare of cut rays, each its own length and with a light and a
    /// dark face, around a small six sided core, and the cross section of a bolt. A soft round ball looked like fog and burned
    /// white at night. Pure maths, no engine calls, so tests can run it.
    /// </summary>
    public static class PowerFlareRules
    {
        public const int Rays = 11;
        /// <summary>The radius of the six sided core, the picture reaches from 0 to 1.</summary>
        public const float Core = 0.17f;

        /// <summary>The deep colour of a family's light. Pale ones would turn plain white once they are brighter than a wall.</summary>
        public static Color Deep(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return new Color(1f, 0.25f, 0.04f);
                case WarFamily.Storm: return new Color(0.06f, 0.92f, 0.82f);
                case WarFamily.Void: return new Color(0.50f, 0.13f, 1f);
                default: return new Color(0.16f, 0.58f, 1f);
            }
        }

        /// <summary>
        /// The same colour with a fifth of grey in it at most: a paler one turns plain white as soon as it is brighter than a
        /// wall. White itself stays white.
        /// </summary>
        public static Color Deepen(Color c)
        {
            float most = Mathf.Max(c.r, Mathf.Max(c.g, c.b)), least = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
            if (least <= most * 0.2f || most - least < 0.02f) return c;
            float k = most * 0.8f / (most - least);
            return new Color(most - (most - c.r) * k, most - (most - c.g) * k, most - (most - c.b) * k, c.a);
        }

        /// <summary>
        /// How strong a short lamp of this colour may be so that every colour looks equally bright: 1 for a deep violet or red,
        /// under a half for pale blue, teal and white.
        /// </summary>
        public static float LampShare(Color c)
        {
            float seen = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
            return Mathf.Clamp(0.36f / Mathf.Max(0.01f, seen), 0.36f, 1f);
        }

        private static float Part(float seed) { float s = Mathf.Sin(seed * 12.9898f) * 43758.547f; return s - Mathf.Floor(s); }

        /// <summary>The direction (radians), the length and the half width at the root of one ray.</summary>
        public static void Ray(int i, out float turn, out float length, out float wide)
        {
            turn = i * Mathf.PI * 2f / Rays + 0.30f * Mathf.Sin(i * 2.7f);
            length = 0.44f + 0.52f * Part(i + 1f);
            wide = 0.050f + 0.050f * Part(i + 21f);
        }

        /// <summary>How strong the flare is at a point (x and y from -1 to 1): 0 beside the rays, 1 in the core.</summary>
        public static float Flare(float x, float y)
        {
            float best = 0f;
            for (int i = 0; i < Rays; i++)
            {
                float turn, length, wide;
                Ray(i, out turn, out length, out wide);
                float c = Mathf.Cos(turn), s = Mathf.Sin(turn), along = x * c + y * s, across = y * c - x * s;
                float left = 1f - along / length;
                if (along <= 0f || left <= 0f) continue;
                float side = 1f - Mathf.Abs(across) / (wide * left);
                if (side <= 0f) continue;
                best = Mathf.Max(best, Mathf.Clamp01(side * 3f) * Mathf.Pow(left, 0.6f) * (across > 0f ? 1f : 0.62f));
            }
            float ax = Mathf.Abs(x), ay = Mathf.Abs(y), hex = Mathf.Max(ax * 0.866f + ay * 0.5f, ay);
            return Mathf.Clamp01(Mathf.Max(best, (Core - hex) / 0.03f));
        }

        /// <summary>How white the light is this far from its middle (0 to 1): a pale heart, the full colour outside.</summary>
        public static float Heart(float far) { return 0.72f * Mathf.Exp(-far * far * 20f); }

        /// <summary>One point of the flare of a family.</summary>
        public static Color FlareAt(WarFamily f, float x, float y)
        {
            Color c = Color.Lerp(Deep(f), Color.white, Heart(Mathf.Sqrt(x * x + y * y)));
            c.a = Flare(x, y);
            return c;
        }

        /// <summary>One point of the cross section of a bolt, v from 0 to 1: a pale thread in a sheath of full colour.</summary>
        public static Color LineAt(WarFamily f, float v)
        {
            float off = Mathf.Abs(v * 2f - 1f);
            Color c = Color.Lerp(Deep(f), Color.white, 0.75f * Mathf.Clamp01(1f - off / 0.34f));
            c.a = Mathf.Clamp01((1f - off) * 2.6f);
            return c;
        }
    }
}
