using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The plain maths behind the looks of a crystal fight: how a sign fills up, where a point of a sign lies, where the
    /// plates of a ward float, where two forces meet and how fast crystal spreads over a beaten body. No engine calls.
    /// </summary>
    public static class BattleFxMath
    {
        /// <summary>The shapes of a sign on the ground.</summary>
        public const int Line = 0, Ring = 1, Cone = 2;

        /// <summary>How long crystal needs to cover a beaten body, how long it holds, and how long the shards live.</summary>
        public const float SpreadSeconds = 0.35f, HoldSeconds = 0.12f, ShardSeconds = 1.1f;

        /// <summary>How long a full sign flashes before it is gone.</summary>
        public const float FlashSeconds = 0.16f;

        /// <summary>How full a sign is (0 to 1). It fills evenly, so the eye can count it down.</summary>
        public static float Fill(float age, float seconds)
        {
            if (seconds <= 0.0001f) return 1f;
            return Mathf.Clamp01(age / seconds);
        }

        /// <summary>The brightness of a sign: calm while it fills, a step brighter in its last quarter, a flash when full.</summary>
        public static float Bright(float fill, float sinceFull)
        {
            if (fill >= 1f) return Mathf.Lerp(1.9f, 0f, Mathf.Clamp01(sinceFull / FlashSeconds));
            return fill > 0.75f ? 1.25f : 1f;
        }

        /// <summary>
        /// A point of a sign. U runs from the start (0) to where it lands (1), v across it (0 to 1). A is the length of a
        /// line, the radius of a ring or the reach of a cone; b is the width of a line or the half angle of a cone in degrees.
        /// The answer is x (to the right) and z (ahead) in metres from the start.
        /// </summary>
        public static void Point(int shape, float u, float v, float a, float b, out float x, out float z)
        {
            if (shape == Line)
            {
                x = (v - 0.5f) * b;
                z = u * a;
                return;
            }
            float angle = shape == Ring ? v * Mathf.PI * 2f : (v - 0.5f) * 2f * b * Mathf.Deg2Rad;
            x = Mathf.Sin(angle) * u * a;
            z = Mathf.Cos(angle) * u * a;
        }

        /// <summary>How many metres one full step of v is at this u (never less than a third of the widest place).</summary>
        public static float Across(int shape, float u, float a, float b)
        {
            if (shape == Line) return Mathf.Max(0.01f, b);
            float r = Mathf.Max(u, 0.3f) * a;
            return Mathf.Max(0.01f, shape == Ring ? r * Mathf.PI * 2f : r * 2f * b * Mathf.Deg2Rad);
        }

        /// <summary>A height read from a grid of ground samples (nu by nv, row after row); v wraps around for a ring.</summary>
        public static float Height(float[] grid, int nu, int nv, bool wrap, float u, float v)
        {
            float fu = Mathf.Clamp01(u) * (nu - 1);
            int i = Mathf.Min((int)fu, nu - 2);
            float tu = fu - i;
            float fv = wrap ? Mathf.Repeat(v, 1f) * nv : Mathf.Clamp01(v) * (nv - 1);
            int j = wrap ? (int)fv % nv : Mathf.Min((int)fv, nv - 2);
            int k = wrap ? (j + 1) % nv : j + 1;
            float tv = fv - (int)fv;
            if (!wrap && j == nv - 2 && fv >= nv - 1) tv = 1f;
            float low = Mathf.Lerp(grid[i * nv + j], grid[i * nv + k], tv);
            float high = Mathf.Lerp(grid[(i + 1) * nv + j], grid[(i + 1) * nv + k], tv);
            return Mathf.Lerp(low, high, tu);
        }

        /// <summary>How many plates of a ward still float at this share of its strength.</summary>
        public static int PlatesShown(float share, int plates)
        {
            if (share <= 0.001f) return 0;
            return Mathf.Clamp(Mathf.CeilToInt(share * plates - 0.0001f), 1, plates);
        }

        /// <summary>True when this plate is the one being worn down now, so it shows cracks.</summary>
        public static bool PlateCracked(int plate, float share, int plates)
        {
            int shown = PlatesShown(share, plates);
            if (plate != shown - 1) return false;
            return share * plates - plate < 0.6f || share < 0.34f;
        }

        /// <summary>
        /// Where a plate floats around a body: turn is the slow turn of the whole ward in radians, radius and height those
        /// of the body. Plates alternate high and low, so the ring reads as a shell and not as a hoop.
        /// </summary>
        public static Vector3 Plate(int plate, int plates, float turn, float radius, float height)
        {
            float angle = turn + plate * Mathf.PI * 2f / Mathf.Max(1, plates);
            float lift = (plate & 1) == 0 ? 0.66f : 0.40f;
            return new Vector3(Mathf.Sin(angle) * radius, height * lift, Mathf.Cos(angle) * radius);
        }

        /// <summary>Where two forces meet between my side (0) and theirs (1). Balance 1 means I am winning.</summary>
        public static float Meet(float balance)
        {
            return 0.5f + 0.36f * Mathf.Clamp(balance, -1f, 1f);
        }

        /// <summary>How far crystal has spread over a beaten body (0 at the hit, 1 everywhere): fast at first, then slower.</summary>
        public static float Spread(float age)
        {
            float t = Mathf.Clamp01(age / SpreadSeconds);
            return 1f - (1f - t) * (1f - t);
        }

        /// <summary>The size of a thing that breaks out of the ground: it shoots past its size and settles.</summary>
        public static float Rise(float age, float seconds)
        {
            if (seconds <= 0.0001f) return 1f;
            float t = Mathf.Clamp01(age / seconds);
            return t < 0.7f ? Mathf.Lerp(0f, 1.15f, t / 0.7f) : Mathf.Lerp(1.15f, 1f, (t - 0.7f) / 0.3f);
        }

        /// <summary>The size of a field of crystal over its life: out of the ground, steady, and shrinking away at the end.</summary>
        public static float Zone(float age, float seconds)
        {
            float up = Rise(age, 0.28f);
            float away = Mathf.Clamp01((seconds - age) / 0.5f);
            return up * away * (2f - away);
        }
    }
}
