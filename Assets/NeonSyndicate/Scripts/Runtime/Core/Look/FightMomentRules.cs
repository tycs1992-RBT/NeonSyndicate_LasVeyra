using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The plain maths of the crown of a clash: a ring of splinters of both families where the two streams meet. Both halves
    /// lean towards the one who is losing, the winner's half is the bigger one, and chevrons in the winner's colour march
    /// from the crown towards the loser, so one glance tells who wins.
    /// </summary>
    public static class ClashCrownRules
    {
        /// <summary>Splinters in one half of the crown.</summary>
        public const int Splinters = 9;

        /// <summary>The size of one half: side 1 is mine, minus one theirs; balance 1 means I am winning.</summary>
        public static float Size(float balance, int side)
        {
            return Mathf.Clamp(1f + 0.5f * Mathf.Clamp(balance, -1f, 1f) * side, 0.5f, 1.5f);
        }

        /// <summary>
        /// How far one half is swept along the way from me to them (its length along that way): above zero it leans towards
        /// them, under zero towards me. Even, each half leans a little away from its owner; decided, both lean to the loser.
        /// </summary>
        public static float Sweep(float balance, int side)
        {
            float s = 0.25f * side + 1.5f * Mathf.Clamp(balance, -1f, 1f);
            if (Mathf.Abs(s) < 0.08f) return s < 0f ? -0.08f : 0.08f;
            return s;
        }

        /// <summary>Chevrons that march towards the loser: none while it is even, three when it is all but decided.</summary>
        public static int Chevrons(float balance)
        {
            float a = Mathf.Abs(balance);
            return a < 0.12f ? 0 : a < 0.45f ? 1 : a < 0.8f ? 2 : 3;
        }

        /// <summary>Metres from the crown to chevron k on the loser's side; they march as time goes.</summary>
        public static float ChevronAt(int k, float time)
        {
            return 0.34f + 0.30f * k + 0.14f * Mathf.Repeat(time * 2.5f, 1f);
        }
    }

    /// <summary>
    /// The plain maths of a parry: a flat fan of eight long thin shards, by turns in my colour and in the enemy's, that snaps
    /// open away from the enemy and is gone after 0.35 seconds, and one thin ring.
    /// </summary>
    public static class ParryFanRules
    {
        public const int Shards = 8;
        /// <summary>Seconds the fan lives, degrees from its middle to its outermost shard, metres a shard is wide at its root.</summary>
        public const float Seconds = 0.35f, HalfAngle = 62f, Wide = 0.032f;

        /// <summary>How far the fan is open (0 to 1): it snaps open in a twentieth of a second.</summary>
        public static float Open(float t)
        {
            float u = Mathf.Clamp01(t / 0.05f);
            return 1f - (1f - u) * (1f - u) * (1f - u);
        }

        /// <summary>Degrees of shard k from the middle of the fan when it is open.</summary>
        public static float Angle(int k)
        {
            return Mathf.Lerp(-HalfAngle, HalfAngle, Mathf.Clamp01(k / (float)(Shards - 1)));
        }

        /// <summary>Metres of shard k: long in the middle, shorter outside, no two neighbours alike.</summary>
        public static float Length(int k)
        {
            float off = Mathf.Abs(2f * k / (Shards - 1) - 1f);
            return 0.66f - 0.20f * off + 0.07f * ((k * 5) % 3 - 1);
        }

        /// <summary>How much of the fan is left: all at first, nothing from 0.35 seconds on.</summary>
        public static float Alpha(float t)
        {
            if (t >= Seconds || t < 0f) return 0f;
            float u = t / Seconds;
            return 1f - u * u;
        }

        /// <summary>True when shard k carries my colour, false for the enemy's.</summary>
        public static bool Mine(int k) { return (k & 1) == 0; }

        /// <summary>The radius of the thin ring in metres.</summary>
        public static float Ring(float t)
        {
            float u = Mathf.Clamp01(t / Seconds);
            return 0.10f + 0.50f * (1f - (1f - u) * (1f - u));
        }
    }
}
