using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What a swarmer is doing.</summary>
    public enum SwarmDeed { None, Rise, Run, Circle, Wind, Leap, Rest, Stun, Thrown, Breaking }

    /// <summary>
    /// How swarmers move and bite, free of the engine: speeds, distances, times and how many may attack at once. HordeSwarm
    /// runs them.
    /// </summary>
    public static class SwarmRules
    {
        /// <summary>Metres a second when running, and how fast each kind turns its way (metres a second, each second).</summary>
        public static readonly float[] Speed = { 5.6f, 7.4f, 3.7f, 4.2f };
        public static readonly float[] Push = { 26f, 30f, 18f, 12f };
        /// <summary>How near each kind comes before it winds up, and where it waits when it may not.</summary>
        public static readonly float[] Strikes = { 2.6f, 5.2f, 2.2f, 10f };
        public static readonly float[] Waits = { 2.7f, 5.6f, 2.5f, 8.5f };
        /// <summary>Seconds of the wind-up everyone can read, of the leap itself, and of the rest after it.</summary>
        public static readonly float[] WindUp = { 0.45f, 0.50f, 0.60f, 0.90f };
        public static readonly float[] LeapTime = { 0.30f, 0.34f, 0.34f, 0.20f };
        public static readonly float[] Rests = { 0.9f, 1.1f, 1.4f, 3.2f };
        /// <summary>A leap starts this near at most, and carries it this far past him.</summary>
        public const float LeapPast = 1.1f, LongLeap = 5f, LongLeapChance = 1f / 6f;
        /// <summary>How near the middle of the body must pass for a bite to land.</summary>
        public const float BiteReach = 1.15f;
        /// <summary>Attacks at once by tier, and the pause between two of them.</summary>
        private static readonly int[] AtOnce = { 2, 3, 4, 4, 5 };
        private static readonly float[] Between = { 0.55f, 0.48f, 0.40f, 0.36f, 0.32f };
        /// <summary>Seconds it climbs out of the tear, and how fast it runs clear of it.</summary>
        public const float RiseTime = 0.55f, RiseSpeed = 4.5f;
        /// <summary>Seconds a hit that does not kill throws it back, and how long frozen, burning and floating ones stay so.</summary>
        public const float StunTime = 0.35f, FrozenTime = 3f, BurnTime = 3f, FloatTime = 2.5f;
        /// <summary>A thrown swarmer flies this fast and kills what it meets; below this speed it lands.</summary>
        public const float ThrownFrom = 7f;
        public const float ThrownTime = 0.8f;
        /// <summary>Room between two bodies, in shares of their radii together.</summary>
        public const float Apart = 1.25f;
        /// <summary>The Grasp holds his leg this long; the ember patch of a mite burns this long and this wide.</summary>
        public const float HoldTime = 0.6f, PatchTime = 1f, PatchReach = 1.6f;
        /// <summary>Every so many kills of the main hand mark the nearest ones, and this many of them.</summary>
        public const int KillsForMarks = 3, MarksAtOnce = 5;
        /// <summary>Steps of a chain, metres of a step, seconds between two, and its blow in shares of a light hit.</summary>
        public const int ChainHops = 12;
        public const float ChainReach = 5f, ChainStep = 0.05f, ChainBlow = 1.2f;

        public static int BitesAtOnce(int tier) { return AtOnce[Mathf.Clamp(tier, 1, AtOnce.Length) - 1]; }

        /// <summary>Seconds from the start of one attack to the next one, by tier.</summary>
        public static float BetweenBites(int tier) { return Between[Mathf.Clamp(tier, 1, Between.Length) - 1]; }

        /// <summary>The place in its ring where a waiting swarmer walks: each has its own angle that slowly turns.</summary>
        public static Vector3 RingPoint(Vector3 round, int index, int kind, float clock)
        {
            float way = (index & 1) == 0 ? 1f : -1f;
            float a = index * 2.399963f + way * clock * (kind == (int)SwarmKind.SparkHound ? 0.75f : 0.28f);
            float r = Waits[kind] + 0.35f * (index % 4);
            return new Vector3(round.x + Mathf.Sin(a) * r, round.y, round.z + Mathf.Cos(a) * r);
        }

        /// <summary>How high a leap carries it, by the share of the leap that is over.</summary>
        public static float LeapHeight(int kind, float share, float metres)
        {
            if (kind == (int)SwarmKind.GlassEye) return 0f;
            float s = Mathf.Clamp01(share);
            return 4f * s * (1f - s) * Mathf.Clamp(0.25f + metres * 0.2f, 0.35f, 1.3f);
        }

        /// <summary>The wheel of four on a swarm: the winning family always kills, the losing one needs a second blow.</summary>
        public static float Factor(WarFamily by, WarFamily kind)
        {
            if (GauntletRules.Beats(by) == kind) return 1.6f;
            return GauntletRules.Beats(kind) == by ? 0.75f : 1f;
        }

        /// <summary>The next one of a chain: the nearest living one within reach that the chain has not met, or -1.</summary>
        public static int NextOf(SwarmAgent[] all, bool[] met, bool[] alive, Vector3 from, float reach)
        {
            int best = -1;
            float least = reach * reach;
            for (int i = 0; i < all.Length; i++)
            {
                if (!alive[i] || met[i]) continue;
                float d = (all[i].Pos - from).sqrMagnitude;
                if (d < least) { least = d; best = i; }
            }
            return best;
        }
    }
}
