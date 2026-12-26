using System;

namespace NeonSyndicate
{
    /// <summary>The sizes of the picture of a clash: the white hot core where the fists meet, the shock rings, the burst at the end. Engine-free.</summary>
    public static class ClashCoreRules
    {
        /// <summary>Blades of each colour ring of the core, and how long its white heart is against its size.</summary>
        public const int Blades = 8;
        public const float White = 0.62f;
        /// <summary>The old knot was about 0.16 m; the core is three times that.</summary>
        public const float Base = 0.48f;
        /// <summary>The burst of the end is as wide as two men (metres across), and the slow time lasts this long at this speed.</summary>
        public const float Burst = 3.6f, SlowSeconds = 0.5f, Slow = 0.3f;

        /// <summary>The reach of the core's blades in metres: it grows with each good beat (more for beams, whose knot is far away), jumps with a beat, and is smaller with Reduced Effects.</summary>
        public static float Size(int goodBeats, bool beam, float kick, bool calm)
        {
            int g = Math.Max(0, Math.Min(3, goodBeats));
            float s = Base * (1f + (beam ? 0.45f : 0.18f) * g) * (beam ? 1.5f : 1f) * (1f + 0.3f * Math.Max(0f, Math.Min(1f, kick)));
            return calm ? s * 0.7f : s;
        }

        /// <summary>Needles of light round the heart, how often they flicker each second, and how far the soft glow reaches (metres).</summary>
        public const int Needles = 14;
        public const float Flicker = 10f, Glow = 0.35f, Chin = 0.13f;

        /// <summary>The radius of the white hot ball: 11 cm, swelling to 16 cm on a good beat (kick 1 to 0).</summary>
        public static float Heart(float kick) { return 0.11f + 0.05f * Math.Max(0f, Math.Min(1f, kick)); }

        /// <summary>How much bigger heart and needles are: the knot of two beams grows with every good beat, up to twice.</summary>
        public static float Bigger(int goodBeats, bool beam) { return beam ? 1f + Math.Max(0, Math.Min(3, goodBeats)) / 3f : 1f; }

        /// <summary>
        /// How long a needle is (0.2 to 0.55 m by its dice 0 to 1). With chins set, one that points upwards (up is the share
        /// of its direction that goes up, 0 to 1) ends under the chins, 13 cm over the point.
        /// </summary>
        public static float Needle(float dice, float up, bool chins)
        {
            float len = 0.2f + 0.35f * Math.Max(0f, Math.Min(1f, dice));
            if (chins && up > 0.01f) len = Math.Min(len, Chin / up);
            return Math.Max(0.06f, len);
        }

        /// <summary>The strength of the added light: above 1 by day so it blooms on bright sand, less as the eye opens at night (eye 1 to 3.5).</summary>
        public static float Strength(float eye) { return 2.6f * (float)Math.Pow(Math.Max(eye, 1f), -0.8); }

        /// <summary>Long and short blades by turns, so it is a star and not a wheel.</summary>
        public static float Blade(int k) { return (k & 1) == 0 ? 1f : 0.62f; }

        /// <summary>How far the shock ring of good beat number n (1 to 3) runs over the ground: small, larger, largest.</summary>
        public static float Shock(int goodBeat, bool calm)
        {
            int g = Math.Max(1, Math.Min(3, goodBeat));
            float r = g == 1 ? 1.4f : g == 2 ? 2.4f : 3.6f;
            return calm ? r * 0.6f : r;
        }

        /// <summary>
        /// How fast he steps (metres a second, plus is towards the enemy) so that the two fists press on each other: gap is
        /// how far the enemy's fist is in front of his own along the line between the two.
        /// </summary>
        public static float Close(float gap, float bodies)
        {
            if (bodies < 0.9f) return -1.5f;
            float v = (gap - 0.1f) * 5f;
            return Math.Max(-1.5f, Math.Min(2.5f, v));
        }

        /// <summary>The two stand this far apart (feet to feet) so that both right fists reach one point with bent elbows.</summary>
        public const float Apart = 1.15f;
        /// <summary>The point where the fists meet is this high, wanders this far toward the loser with the score, and is shoved this far at a beat.</summary>
        public const float PointHigh = 1.35f, Wander = 0.25f, Shove = 0.04f;

        /// <summary>How fast he steps (metres a second, plus is towards the enemy) to stand Apart from him.</summary>
        public static float Stand(float bodies) { return Math.Max(-1.5f, Math.Min(2.5f, (bodies - Apart) * 4f)); }

        /// <summary>How far from the middle between the two the point stands, toward the enemy (minus: toward him): score is minus 1 to 1, shove the fading push of the last beat.</summary>
        public static float PointAlong(float score, float shove) { return Wander * Math.Max(-1f, Math.Min(1f, score)) + shove; }

        /// <summary>The shove of a beat after dt more seconds: it swings back to nothing in about a quarter of a second.</summary>
        public static float ShoveAfter(float shove, float dt) { return shove * (float)Math.Exp(-9f * dt); }
    }
}
