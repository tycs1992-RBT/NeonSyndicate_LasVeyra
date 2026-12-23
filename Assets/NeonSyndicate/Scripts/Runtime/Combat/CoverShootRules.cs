using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Shooting from cover as plain maths (engine-free, tested offline): blind fire, firing on the run from cover to cover,
    /// the protection during that run and how far Malik leans out at the side.
    /// </summary>
    public static class CoverShootRules
    {
        /// <summary>Times the damage Malik takes while he runs from cover to cover.</summary>
        public const float DashDamage = 0.55f;
        /// <summary>The step out at the side in metres, and how far away an end of the cover may be to be used.</summary>
        public const float LeanStep = 0.62f, LeanReach = 1.25f;

        /// <summary>The true spread of blind fire: clearly wide, and exactly what the crosshair shows.</summary>
        public static float BlindSpread(float hip) { return Mathf.Max(0f, hip) * 1.5f + 2f; }

        /// <summary>The true spread while running from cover to cover: wider than the hip, tighter than blind fire.</summary>
        public static float DashSpread(float hip) { return Mathf.Max(0f, hip) * 1.25f + 1.2f; }

        /// <summary>
        /// The side to lean out of low cover: the side Malik steers to, or else none (he rises over the top). left and
        /// right are the metres to the ends of the cover (negative when no end is within reach). A wish below 0.35 is no wish.
        /// </summary>
        public static int LowLean(float wish, float left, float right, int current)
        {
            if (wish < -0.35f && left >= 0f && left <= LeanReach) return -1;
            if (wish > 0.35f && right >= 0f && right <= LeanReach) return 1;
            // Once out, he stays out until the stick asks for the other way.
            if (current < 0 && left >= 0f && wish < 0.35f) return -1;
            if (current > 0 && right >= 0f && wish > -0.35f) return 1;
            return 0;
        }

        /// <summary>
        /// The side to lean out of high cover when its end is not right beside Malik: the nearer end within reach, the side
        /// he faces first. 0 when both ends are too far.
        /// </summary>
        public static int HighLean(float left, float right, int facing)
        {
            bool l = left >= 0f && left <= LeanReach, r = right >= 0f && right <= LeanReach;
            if (l && r) return facing < 0 ? -1 : facing > 0 ? 1 : (left <= right ? -1 : 1);
            return l ? -1 : r ? 1 : 0;
        }

        /// <summary>Metres Malik moves sideways to lean out: to the end of the cover and one step past it.</summary>
        public static float LeanOut(float toEnd) { return Mathf.Clamp(toEnd - 0.25f, 0f, LeanReach) + LeanStep * 0.75f; }
    }
}
