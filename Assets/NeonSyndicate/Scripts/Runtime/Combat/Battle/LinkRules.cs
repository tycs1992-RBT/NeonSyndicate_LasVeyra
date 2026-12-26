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
        /// <summary>
        /// At the top he floats a little up and down (metres a second, and how quick): he does not look nailed to the air, and he never
        /// counts as a body that has come to rest, which would set him on his feet on the ground in the middle of the hang.
        /// </summary>
        public const float HangSway = 0.5f, HangBeat = 8f;
        /// <summary>At most so many enemies hang at once; the hand reaches this far for one (metres).</summary>
        public const int HangMost = 4;
        public const float GiantReach = 6f;
        /// <summary>The linked giant hand is this much faster, throws and hits this much harder, and lifts him only a little more.</summary>
        public const float GiantRate = 1.35f, GiantPower = 1.3f, GiantLift = 0.5f;
        /// <summary>Once the hand reaches for him he hangs on at least this long (seconds), so it always closes round somebody in the air; the last moment of a hang he sinks.</summary>
        public const float GiantHold = 0.5f, SinkSeconds = 0.22f;
        /// <summary>When his own slam comes down instead, they are torn down with it at this speed (metres a second).</summary>
        public const float SlamDrop = 11f;

        // ------------------------------------------------------------------ clap into ground pound

        /// <summary>Seconds the seeds of a clap lie in the ground, how much further the pound reaches with them, its hits, and the most it may reach (metres).</summary>
        public const float SeedSeconds = 1.6f, PoundTimes = 2f, PoundPower = 1.25f, PoundMost = 14f;
        /// <summary>The hop into a linked pound (metres a second) and how long he rises: he needs no jump of his own.</summary>
        public const float PoundHop = 7.5f, PoundRise = 0.17f;
        /// <summary>The nearest and the furthest row of seeds (metres), and how long they wait for him once he has jumped (seconds).</summary>
        public const float SeedNear = 2.3f, SeedFar = 8.2f, SeedWait = 1.2f;

        // ------------------------------------------------------------------ palm blast into dash punch

        /// <summary>Seconds the pushed enemy glows, how far he flies after him (metres), how fast (metres a second) and how much harder he hits.</summary>
        public const float GlowSeconds = 1.4f, DashReach = 9f, DashSpeed = 30f, DashPower = 2f;
        /// <summary>The flight never takes longer than this; it ends this close to the skin of the enemy (metres).</summary>
        public const float FlyMost = 0.5f, FlyNear = 1.35f;
        /// <summary>A dodge under an open link is cut short after this many seconds, as soon as he asks for the blow.</summary>
        public const float DodgeLeast = 0.11f;
        /// <summary>The linked punch throws him on: this fast along the way and up (metres a second).</summary>
        public const float DashThrow = 8.5f, DashLift = 3.6f;

        // ------------------------------------------------------------------ the pet

        /// <summary>The pet joins when it is this near to him (metres), and rests this long before it joins again (seconds).</summary>
        public const float PetNear = 14f, PetRest = 6f;
        /// <summary>What its part is worth, as a share of one of its own hits: the bolt and the hold in full, fire and shards (they meet many) less. Seconds the hold lasts.</summary>
        public const float PetShare = 1.1f, PetSide = 0.6f, PetPin = 1.1f;
        /// <summary>How wide its part goes round the place it is about (metres): the hold, the shards, the bolt. The fire takes the whole field of seeds.</summary>
        public const float HoldWide = 2.6f, ShardsWide = 2.4f, BoltWide = 3.2f;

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

        /// <summary>
        /// The hands the pet follows in a link that two pairs share (a clap uses both and changes the pair in front): the one
        /// whose link this is, else the pair in front.
        /// </summary>
        public static WarFamily PetHands(int link, WarFamily front, WarFamily other) { return PetLink(front) != link && PetLink(other) == link ? other : front; }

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
            if (left < SinkSeconds) return -2.4f;
            return Mathf.Clamp((top - height) * 7f, -2f, 7.5f) + HangSway * Mathf.Sin(age * HangBeat);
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

        /// <summary>
        /// The ring round the target closes in on him with the time that is left: this many times as wide as he is at the start,
        /// and at his skin when the link runs out. Quicker at the end, so that the last moment is felt.
        /// </summary>
        public const float RingStarts = 2f;
        public static float RingWide(float left)
        {
            left = Mathf.Clamp01(left);
            return Mathf.Lerp(1f, RingStarts, 1f - (1f - left) * (1f - left));
        }

        /// <summary>
        /// Only one enemy wears the sign: the one of the link that opened last. Open tells which links have a target now, since
        /// when each of them does. The number of the link, or None.
        /// </summary>
        public static int Shown(bool[] open, float[] since)
        {
            int best = None;
            for (int i = 0; i < open.Length; i++) if (open[i] && (best < 0 || since[i] > since[best])) best = i;
            return best;
        }

        /// <summary>Seconds the ribbon of light needs to reach his hand, and to run into it when the second move begins.</summary>
        public const float RibbonGrows = 0.16f, RibbonGoes = 0.26f;

        /// <summary>The pet in its one link: how large it is drawn, how fast it grows, how long it stays so and how fast it shrinks again.</summary>
        public const float PetBig = 1.85f, PetGrows = 0.1f, PetStays = 0.95f, PetShrinks = 0.3f;

        /// <summary>It leaps into the picture from so far to the side, and at most so far (m).</summary>
        public const float PetSideways = 2.6f, PetLeap = 4.5f;

        /// <summary>How much of its light is there so long after it joined: 0 none, 1 all of it.</summary>
        public static float PetLight(float age)
        {
            if (age <= 0f) return 0f;
            return Mathf.Min(Mathf.Clamp01(age / PetGrows), Mathf.Clamp01((PetGrows + PetStays + PetShrinks - age) / PetShrinks));
        }

        /// <summary>How large it is drawn with so much light (1 its own size). Reduced Effects: it grows less.</summary>
        public static float PetSize(float light, bool calm) { return 1f + (calm ? 0.5f : 1f) * (PetBig - 1f) * Mathf.SmoothStep(0f, 1f, light); }

        /// <summary>The same for a pet of this height in metres: a small one nearly doubles, a senior or a master is seen without it and hardly grows.</summary>
        public static float PetSize(float light, bool calm, float high) { return Mathf.Lerp(PetSize(light, calm), 1f + 0.06f * Mathf.Clamp01(light), PetGrown(high)); }

        /// <summary>0 for a pet up to his hip, 1 for one as tall as he is: how far its own skin stays in a link and only its edge takes the light.</summary>
        public static float PetGrown(float high) { return Mathf.Clamp01((high - 1.4f) / 0.6f); }

        /// <summary>The streak from the first blow into the second one: how long it is seen, how broad it is in the middle, and how long it is at least on the picture (m).</summary>
        public const float StreakSeconds = 0.34f, StreakWide = 0.38f, StreakLong = 2.4f;

        /// <summary>How broad the streak is along what is left of it (0 its tail, 1 its head): pointed at both ends, broad for most of its length.</summary>
        public static float StreakBroad(float along) { return StreakWide * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.Clamp01(along) * Mathf.PI)), 0.6f); }

        /// <summary>Where its tail is (0 at the first blow). It stands whole from the first frame on, and runs after its head at the end.</summary>
        public static float StreakTail(float age) { float k = Mathf.Clamp01((age - 0.21f) / (StreakSeconds - 0.21f)); return 0.75f * k * k; }

        /// <summary>How much of it is there: all of it at once, gone at the end.</summary>
        public static float StreakFade(float age) { return age < 0f ? 0f : 1f - Mathf.Clamp01((age - 0.25f) / (StreakSeconds - 0.25f)); }

        /// <summary>
        /// Which part of the ribbon is there, from the place where the first move ended (0) to his hand (1): it shoots into the hand,
        /// stands as long as the link is open, and when it is used its tail runs after it into the hand. Gone is below zero while it is open.
        /// </summary>
        public static void Ribbon(float age, float gone, out float tail, out float head)
        {
            head = Mathf.Clamp01(age / RibbonGrows);
            head = 1f - (1f - head) * (1f - head);
            tail = gone < 0f ? 0f : Mathf.Clamp01(gone / RibbonGoes);
            tail *= tail;
        }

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
