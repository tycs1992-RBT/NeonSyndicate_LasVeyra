using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The three links between two hand moves, free of the engine: an uppercut opens the giant hand, a clap opens the ground
    /// pound, a palm blast opens the dash punch. Which move opens which, how long the door stands open, how far and how strong
    /// the second move becomes, how the sign flashes, where the seeds of a clap lie, and which link the pet joins by itself.
    /// </summary>
    public static class LinkRules
    {
        /// <summary>The links, and no link at all.</summary>
        public const int None = -1, Giant = 0, Pound = 1, Dash = 2, Count = 3;

        /// <summary>Seconds a press made a moment too early is kept for a link that is about to open.</summary>
        public const float Early = 0.3f;

        // ------------------------------------------------------------------ uppercut into giant hand

        /// <summary>Seconds an enemy hangs in the air after the uppercut, how high his hips go (metres above the ground), and the least room he needs.</summary>
        public const float HangSeconds = 1.25f, HangHeight = 2.15f, HangRoom = 1.4f;
        /// <summary>At most so many enemies hang at once; the hand reaches this far for one (metres).</summary>
        public const int HangMost = 4;
        public const float GiantReach = 6f;
        /// <summary>The linked giant hand is this much faster, throws and hits this much harder, and lifts him only a little more.</summary>
        public const float GiantRate = 1.35f, GiantPower = 1.3f, GiantLift = 0.5f;

        // ------------------------------------------------------------------ clap into ground pound

        /// <summary>Seconds the seeds of a clap lie in the ground, how much further the pound reaches with them, its hits, and the most it may reach (metres).</summary>
        public const float SeedSeconds = 1.6f, PoundTimes = 2f, PoundPower = 1.25f, PoundMost = 14f;
        /// <summary>The hop into a linked pound (metres a second) and how long he rises: he needs no jump of his own.</summary>
        public const float PoundHop = 7.5f, PoundRise = 0.17f;
        /// <summary>The nearest and the furthest row of seeds (metres), and how far from them he may pound.</summary>
        public const float SeedNear = 2.3f, SeedFar = 8.2f, SeedLeash = 7f;

        // ------------------------------------------------------------------ palm blast into dash punch

        /// <summary>Seconds the pushed enemy glows, how far he flies after him (metres), how fast (metres a second) and how much harder he hits.</summary>
        public const float GlowSeconds = 1.4f, DashReach = 9f, DashSpeed = 30f, DashPower = 2f;
        /// <summary>The flight never takes longer than this; it ends this close to the skin of the enemy (metres).</summary>
        public const float FlyMost = 0.5f, FlyNear = 1.35f;
        /// <summary>A dodge under an open link is cut short after this many seconds, as soon as he asks for the blow.</summary>
        public const float DodgeLeast = 0.11f;

        // ------------------------------------------------------------------ the pet

        /// <summary>The pet joins when it is this near to him (metres), and rests this long before it joins again (seconds).</summary>
        public const float PetNear = 14f, PetRest = 6f;

        /// <summary>The move that opens a link and the one it leads to.</summary>
        public static HandMove First(int link) { return link == Giant ? HandMove.UpperSlam : link == Pound ? HandMove.Clap : link == Dash ? HandMove.Palm : HandMove.Count; }
        public static HandMove Second(int link) { return link == Giant ? HandMove.GiantHand : link == Pound ? HandMove.Pound : link == Dash ? HandMove.Dash : HandMove.Count; }

        /// <summary>The link a move opens, or None.</summary>
        public static int OpenedBy(HandMove m)
        {
            for (int i = 0; i < Count; i++) if (First(i) == m) return i;
            return None;
        }

        /// <summary>Seconds a link stays open.</summary>
        public static float Window(int link) { return link == Giant ? HangSeconds : link == Pound ? SeedSeconds : link == Dash ? GlowSeconds : 0f; }

        /// <summary>The one link the pet joins by itself with hands of this family.</summary>
        public static int PetLink(WarFamily f) { return f == WarFamily.Ember ? Pound : f == WarFamily.Storm ? Dash : Giant; }

        /// <summary>True when the pet joins this link now.</summary>
        public static bool PetJoins(int link, WarFamily hands, float petAway, float rested) { return link == PetLink(hands) && petAway <= PetNear && rested >= PetRest; }

        /// <summary>How far a linked pound reaches.</summary>
        public static float PoundReach(float plain) { return Mathf.Max(plain, Mathf.Min(plain * PoundTimes, PoundMost)); }

        /// <summary>Seconds he needs to fly this gap, never more than FlyMost.</summary>
        public static float FlyTime(float gap) { return Mathf.Clamp(gap / DashSpeed, 0f, FlyMost); }

        /// <summary>True when the pushed enemy is near enough to fly after him.</summary>
        public static bool InFlight(float gap, float up) { return gap <= DashReach && Mathf.Abs(up) <= 2.6f; }

        /// <summary>
        /// The speed the hips of a hanging enemy want at this height: up fast, still at the top, and down again in the last
        /// moment. Top is how high he may go here (a low roof makes it less).
        /// </summary>
        public static float HangSpeed(float height, float top, float age)
        {
            float left = HangSeconds - age;
            if (left < 0.22f) return -2.4f;
            return Mathf.Clamp((top - height) * 7f, -2f, 7.5f);
        }

        // ------------------------------------------------------------------ the signs

        /// <summary>The hand that does the next move flashes twice: how bright at this many seconds after the link opened (0 to 1).</summary>
        public const float FlashSeconds = 0.46f;
        public static float HandFlash(float age)
        {
            if (age < 0f || age >= FlashSeconds) return 0f;
            float half = FlashSeconds * 0.5f, t = age % half / half;
            return t < 0.18f ? t / 0.18f : (1f - (t - 0.18f) / 0.82f) * (1f - (t - 0.18f) / 0.82f);
        }

        /// <summary>How much of the ring round the target is still there: it runs out with the time that is left (1 to 0).</summary>
        public static float RingLeft(float age, float window) { return window <= 0f ? 0f : Mathf.Clamp01(1f - age / window); }

        /// <summary>How many seeds a clap leaves, and the most there can be.</summary>
        public const int SeedMost = 9;
        public static int Seeds(bool calm) { return calm ? 5 : SeedMost; }

        /// <summary>
        /// Where seed i lies in the fan of the clap: degrees from straight ahead and metres away. Rows of two, three and four, each a
        /// little out of line, so they never look drawn with a ruler.
        /// </summary>
        public static void Seed(int i, bool calm, float half, out float degrees, out float metres)
        {
            int row = i < 2 ? 0 : i < 5 ? 1 : 2, at = i - (row == 0 ? 0 : row == 1 ? 2 : 5), wide = row + 2, rows = calm ? 2 : 3;
            float side = (at + 0.5f) / wide * 2f - 1f, odd = ((i * 7) % 5 - 2) * 0.5f;
            degrees = side * half * 0.92f + odd * 5f;
            metres = Mathf.Lerp(SeedNear, SeedFar, rows <= 1 ? 0f : row / (float)(rows - 1)) + odd * 0.45f;
        }
    }
}
