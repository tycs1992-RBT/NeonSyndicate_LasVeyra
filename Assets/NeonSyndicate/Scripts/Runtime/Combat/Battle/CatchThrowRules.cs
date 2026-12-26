using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The numbers of catch and throw, free of the engine: when an open palm takes a crystal bolt out of the air, which hand takes
    /// it, how long it sits there and what it is worth when it goes back.
    /// </summary>
    public static class CatchThrowRules
    {
        /// <summary>One bolt in each hand: the right one is hand 0, the left one hand 1.</summary>
        public const int Hands = 2;
        /// <summary>A bolt has to come from the front: at most this many degrees beside the way he looks.</summary>
        public const float FrontHalf = 55f;
        /// <summary>A bolt bursts in his hand after this many seconds, without harm. For the last part of it the bolt trembles.</summary>
        public const float HoldSeconds = 3f, LastWarning = 0.7f;
        /// <summary>What a bolt is worth when it goes back, times its own damage, and the least that must be (a splinter of a fan is small).</summary>
        public const float Worth = 1.7f, Least = 14f;
        /// <summary>Metres in front of his chest where the palm meets it, and how far beside his chest it may pass and still be reached.</summary>
        public const float Reach = 1.1f, Aside = 0.95f;
        /// <summary>Thrown back: metres a second, metres it flies, how fast it turns after its target (radians a second), half the angle he may look beside it.</summary>
        public const float Speed = 34f, Far = 45f, Homing = 7f, LookHalf = 22f;
        /// <summary>So long everybody can see it fly, however near its target stands (seconds), and the least way it has for that (m).</summary>
        public const float Seen = 0.17f, Room = 0.6f;

        /// <summary>How fast it starts for a target so many metres away: at its full speed, or slower when it would be there before one has seen it.</summary>
        public static float Pace(float far) { return Mathf.Min(Speed, Mathf.Max(0.35f, far) / Seen); }

        /// <summary>Seconds from the point where it was met into the middle of the palm.</summary>
        public const float Settle = 0.12f;
        /// <summary>Metres from the middle of his body to a bolt in his hand, so it is seen past his shoulders from behind.</summary>
        public const float Wide = 0.58f;
        /// <summary>The ball in his palm, metres across: three times as wide as the hand in its glove.</summary>
        public const float Ball = 0.40f;
        /// <summary>For at least this long everybody sees it in his palm: a quicker throw waits for it (seconds).</summary>
        public const float Shows = 0.34f;

        /// <summary>When a throw he asked for at one moment may begin with a bolt he has held since another.</summary>
        public static float ThrowsAt(float asked, float since) { return Mathf.Max(asked, since + Shows); }
        /// <summary>How hard it hits their balance.</summary>
        public const float Poise = 46f;

        /// <summary>For how long after the palms opened a bolt can still be caught: always on Story, less on the harder two (0 Story, 1 Balanced, 2 hard).</summary>
        public static float Window(int difficulty) { return difficulty <= 0 ? float.PositiveInfinity : difficulty == 1 ? 1.2f : 0.6f; }

        /// <summary>True when palms that have been open for so long still catch.</summary>
        public static bool InTime(int difficulty, float openFor) { return openFor >= 0f && openFor <= Window(difficulty); }

        /// <summary>True when a bolt that flies this way comes at him from the front. Seen from above.</summary>
        public static bool InFront(Vector3 look, Vector3 flight)
        {
            float a = look.x * look.x + look.z * look.z, b = flight.x * flight.x + flight.z * flight.z;
            // Straight down on him or no way to look: nothing to compare, so it does not count as the front.
            if (a < 0.0001f || b < 0.0001f) return false;
            float dot = -(look.x * flight.x + look.z * flight.z) / Mathf.Sqrt(a * b);
            return dot >= Mathf.Cos(FrontHalf * Mathf.Deg2Rad) - 0.0001f;
        }

        /// <summary>True when a bolt comes within reach of his palms in this step and would strike him or fly close by him.</summary>
        public static bool Arrives(Vector3 chest, Vector3 at, Vector3 way, float step, float radius)
        {
            Vector3 to = chest - at;
            float along = to.x * way.x + to.y * way.y + to.z * way.z;
            if (along < -0.15f || along - step > Reach) return false;
            Vector3 off = to - way * along;
            float most = Aside + radius;
            return off.x * off.x + off.y * off.y + off.z * off.z <= most * most;
        }

        /// <summary>The hand that takes it: the one on the side it comes from (side above 0 is his right), else the other one, -1 when both are full.</summary>
        public static int HandFor(float side, bool rightFull, bool leftFull)
        {
            if (rightFull && leftFull) return -1;
            if (rightFull) return 1;
            if (leftFull) return 0;
            return side < 0f ? 1 : 0;
        }

        /// <summary>The hand that throws first: the one that has held its bolt longest. -1 when both are empty.</summary>
        public static int ThrowsFirst(bool rightFull, float rightSince, bool leftFull, float leftSince)
        {
            if (rightFull && leftFull) return leftSince < rightSince ? 1 : 0;
            return rightFull ? 0 : leftFull ? 1 : -1;
        }

        /// <summary>True once a bolt has been in the hand too long.</summary>
        public static bool Bursts(float held) { return held >= HoldSeconds; }

        /// <summary>0 while it sits calmly, up to 1 when it is about to burst.</summary>
        public static float Trembles(float held) { return Mathf.Clamp01((held - (HoldSeconds - LastWarning)) / LastWarning); }

        /// <summary>What it is worth when it goes back.</summary>
        public static float Damage(float bolt) { return Mathf.Max(Least, bolt * Worth); }
    }
}
