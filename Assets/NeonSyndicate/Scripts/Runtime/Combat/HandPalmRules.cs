using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The numbers of the open hand pictures (palm blast, volley, clap, twin beam, giant hand), free of the engine: sizes, the
    /// run of the wave, the fall after the hard frame, how much is drawn with reduced effects and what a rarity adds.
    /// </summary>
    public static class HandPalmRules
    {
        public const float PalmSize = 1.3f, PaneWide = 1.6f, PaneHigh = 2.0f, PaneSeconds = 1.5f;
        public const float ClapPalm = 1.6f, ClapTall = 2.6f, CrowdWide = 1.6f;
        public const float StickSeconds = 0.5f, GoSeconds = 0.18f;
        public const float GiantSize = 3.2f, GripSeconds = 0.25f;
        public const float FlareSeconds = 0.05f, HardSeconds = 0.034f;

        /// <summary>How much wider a picture is in a crowd.</summary>
        public static float Wide(bool crowd) { return crowd ? CrowdWide : 1f; }

        /// <summary>The width of the twin beam: 0.15 m when it starts, 0.5 m at full power.</summary>
        public static float BeamWidth(float power) { return Mathf.Lerp(0.15f, 0.5f, Mathf.Clamp01(power)); }

        /// <summary>The half width of the stream of fire this far from the hands: 0.35 m at the hands, 1.6 m at 16 m (where it hits).</summary>
        public static float EmberHalf(float distance) { return Mathf.Lerp(0.35f, 1.6f, Mathf.Clamp01(distance / 16f)); }

        /// <summary>The radius of the dark ball of the Void beam: 0.7 m at the lowest power (0.35), 1.3 m at full power.</summary>
        public static float VoidRadius(float power) { return Mathf.Lerp(0.7f, 1.3f, Mathf.Clamp01((power - 0.35f) / 0.65f)); }

        /// <summary>How long the giant hand is for a body of this height: 1.7 times the body, at least 3.2 m.</summary>
        public static float GiantFor(float bodyHeight) { return Mathf.Max(GiantSize, bodyHeight * 1.7f); }

        public const float SplitRays = 8f, SplitTan = 0.2493f, EmberBurst = 1.5f, VoidPull = 5f, VoidBurst = 3f;

        /// <summary>How far the front line of the clap has run after age seconds: it reaches the radius exactly when the hits land.</summary>
        public static float Front(float age, float seconds, float radius)
        {
            if (seconds <= 0.0001f) return radius;
            return radius * Mathf.Clamp01(age / seconds);
        }

        /// <summary>The Void wave: nothing runs out while the implosion lasts (the first three tenths), then it runs the whole way.</summary>
        public static float VoidFront(float age, float seconds, float radius)
        {
            if (seconds <= 0.0001f) return radius;
            float u = Mathf.Clamp01(age / seconds);
            return u <= ImplodeShare ? 0f : radius * (u - ImplodeShare) / (1f - ImplodeShare);
        }

        public const float ImplodeShare = 0.3f;

        /// <summary>The light after the hard frame: 1 at the hit, falling fast to 0 within the seconds.</summary>
        public static float Fall(float since, float seconds)
        {
            if (since <= 0f) return 1f;
            if (seconds <= 0.0001f || since >= seconds) return 0f;
            float x = 1f - since / seconds;
            return x * x;
        }

        /// <summary>The flare before the hit: 0 until 0.05 s before it, 1 in the hard frame.</summary>
        public static float Flare(float untilHit)
        {
            if (untilHit <= 0f) return 1f;
            if (untilHit >= FlareSeconds) return 0f;
            return 1f - untilHit / FlareSeconds;
        }

        /// <summary>How many of something are drawn: half (rounded up) with reduced effects, never none of something that was asked for.</summary>
        public static int Amount(int full, bool calm)
        {
            if (full <= 0) return 0;
            return calm ? (full + 1) / 2 : full;
        }

        /// <summary>True from Rare up: a thin rim in the colour of the rarity.</summary>
        public static bool Rim(int rarity) { return rarity >= 2; }

        /// <summary>The extra ring of small shards: 8 for Legendary, 12 for Mythic, none below.</summary>
        public static int RingShards(int rarity) { return rarity >= 5 ? 12 : rarity >= 4 ? 8 : 0; }

        /// <summary>The half angle of a wave in radians, whether the caller gave degrees or radians.</summary>
        public static float HalfAngle(float given)
        {
            float a = Mathf.Abs(given);
            if (a > 3.2f) a *= 0.0174532924f;
            return Mathf.Clamp(a, 0.05f, 3.1415927f);
        }

        /// <summary>A fixed chance between 0 and 1 from two whole numbers: the same piece looks the same in every frame.</summary>
        public static float Hash(int seed, int n)
        {
            unchecked
            {
                uint h = (uint)seed * 374761393u + (uint)n * 668265263u + 2246822519u;
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777216f;
            }
        }

        /// <summary>The part after the point of a number: where a piece that runs round and round is now.</summary>
        public static float Loop(float x) { return x - Mathf.Floor(x); }

        /// <summary>Where a shard of the volley is: 0 at the fingertip, 1 at its end; below 0 it waits, above 1 it sticks.</summary>
        public static float Flight(float age, float delay, float fly)
        {
            if (fly <= 0.0001f) return age >= delay ? 1f : -1f;
            return (age - delay) / fly;
        }

        /// <summary>How long one shard of the volley lives in all.</summary>
        public static float ShardLife(float delay, float fly) { return delay + fly + StickSeconds + GoSeconds; }
    }
}
