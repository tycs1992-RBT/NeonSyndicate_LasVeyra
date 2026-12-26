using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The three Seal Keepers of Glass Saints: each one falls to another hand move.</summary>
    public enum KeeperKind { Stone = 0, Floating = 1, Glass = 2 }

    /// <summary>
    /// The numbers and words of the story missions that are told with his hands (Crownless Mile, Glass Saints, Heat Mirrors):
    /// which hand move opens which lock, how near he must stand, how many checkpoints a mission has and what it pays in
    /// crystal instead of coin. Engine free, tested by StoryHandRulesTests.
    /// </summary>
    public static class StoryHandRules
    {
        /// <summary>The lock plates of the tribute wagon, in the order they sit on it: left side, right side, back.</summary>
        public static readonly HandMove[] PlateMoves = { HandMove.Charged, HandMove.Pound, HandMove.GiantHand };

        /// <summary>He must stand this near a plate (metres) for a hand move to rip it off.</summary>
        public const float PlateReach = 4.5f;
        /// <summary>The giant hand closes on a plate or a cage for this long before it tears (seconds).</summary>
        public const float GiantSeconds = 0.7f;
        /// <summary>Heart shards that rise from each plate of the wagon.</summary>
        public const int ShardsOfPlate = 4;
        /// <summary>A freed shard rises this high (metres) in this many seconds, then it flies home.</summary>
        public const float ShardRise = 7f, ShardRiseSeconds = 1.3f, ShardSpeed = 34f, ShardLife = 6f;
        /// <summary>The way home: seconds to shoot out, seconds of the one round about him, its radius, seconds of the stream that is seen, seconds of ribbon.</summary>
        public const float ShardOut = 0.4f, ShardCircle = 1.2f, ShardRadius = 2.2f, ShardStream = 5f, ShardRibbon = 1.3f;

        /// <summary>Valez holds the ward open this long (seconds). The old window was the same.</summary>
        public const float WardWindow = 360f;
        /// <summary>A hand move counts against a Keeper for this long after he did it (seconds), and from this far (metres).</summary>
        public const float KeeperWindow = 1.6f, KeeperReach = 18f, KeeperNear = 6.5f;
        /// <summary>A beam strikes where it burns: its hits count only while it burns and a moment after (seconds).</summary>
        public const float BeamWindow = 0.35f;

        /// <summary>
        /// True when a hit may still crack the seal for this hand move: done not too long ago and not counted before. Every hand
        /// move counts once, whatever else strikes after it; the beam counts on while it burns.
        /// </summary>
        public static bool StillCounts(HandMove move, float now, float doneAt, float countedAt)
        {
            if (now - doneAt > (move == HandMove.Beam ? BeamWindow : KeeperWindow)) return false;
            return move == HandMove.Beam || doneAt > countedAt + 0.02f;
        }

        /// <summary>The right hand move takes this share of a Keeper's life each time. Three good ones break it.</summary>
        public const float KeeperShare = 0.34f;

        /// <summary>True when this hand move, done this far from the plate, rips it off.</summary>
        public static bool Rips(HandMove plate, HandMove done, float metres)
        {
            return done == plate && metres <= PlateReach;
        }

        /// <summary>True when this hand move gets through the seal of that Keeper.</summary>
        public static bool Opens(KeeperKind keeper, HandMove done)
        {
            switch (keeper)
            {
                case KeeperKind.Stone: return done == HandMove.Pound;
                case KeeperKind.Floating: return done == HandMove.Volley;
                default: return done == HandMove.Clap || done == HandMove.Beam;
            }
        }

        /// <summary>How near he must be for that move to count against a Keeper (the pound and the clap are close moves).</summary>
        public static float Reach(HandMove done)
        {
            return done == HandMove.Pound || done == HandMove.Clap ? KeeperNear : KeeperReach;
        }

        /// <summary>
        /// True when a move done close to a Keeper counts by itself, whatever its wave has touched: near enough, and for the
        /// clap he also has to look at it (facing is 1 when he looks straight at it, 0 beside him).
        /// </summary>
        /// <summary>Rings on the seal disc of a Keeper: one for every right hand move it takes.</summary>
        public const int SealRings = 3;
        /// <summary>How much taller than a man a Seal Keeper stands (its body is tall already, the rest is scale).</summary>
        public const float KeeperScale = 1.3f, KeeperTall = 1.5f;

        /// <summary>How many times as tall as a man each Seal Keeper stands: the stone one, the drifting one, the glass one.</summary>
        public static float KeeperSize(KeeperKind kind) { return kind == KeeperKind.Stone ? 1.9f : kind == KeeperKind.Floating ? 1.75f : 1.8f; }

        /// <summary>The scale its whole body is given, for a body that was built this many times as tall as a man.</summary>
        public static float KeeperGrow(KeeperKind kind, float built) { return KeeperSize(kind) / Mathf.Clamp(built, 0.6f, 1.2f); }

        /// <summary>The reach of a hand move against a Keeper: it grows with the giant, so a move that would reach a man of its shape reaches it.</summary>
        public static float KeeperReachOf(KeeperKind kind, HandMove move) { return Reach(move) * Mathf.Max(1f, KeeperSize(kind) * 0.75f); }
        /// <summary>Seconds the trail of a freed shard lasts, and its width near the camera and far from it.</summary>
        public const float ShardTrail = 2f, TrailNear = 0.4f, TrailFar = 1.1f, TrailFarFrom = 10f;
        /// <summary>The bright core of a trail, as a share of its width, and how far the freed shards of one plate spread (metres a second to the sides).</summary>
        public const float TrailCore = 0.3f, FanSpeed = 7f;
        /// <summary>The trail while a shard circles him: a line of light, not a band (metres), and how far apart in height the circles of one plate lie.</summary>
        public const float TrailRound = 0.055f, RoundStep = 0.2f;

        /// <summary>The height of the circle of a shard beside the circles of the others (its place in the open hand, -1 to 1), so four trails never burn into one white band.</summary>
        public static float RoundLift(float fan) { return Mathf.Clamp(fan, -1f, 1f) * RoundStep * 1.5f; }

        /// <summary>Seconds the camera looks at the last freeing from the long side of the wagon.</summary>
        public const float FreeingShot = 1.6f;

        /// <summary>The width of a trail this many metres from the camera: thin close by, so no white band ever crosses the picture.</summary>
        public static float TrailWidth(float metres) { return Mathf.Lerp(TrailNear, TrailFar, Mathf.InverseLerp(TrailFarFrom * 0.5f, TrailFarFrom, metres)); }

        public static bool CloseMoveCounts(HandMove done, float metres, float facing)
        {
            if (done != HandMove.Pound && done != HandMove.Clap) return false;
            return metres <= KeeperNear && (done == HandMove.Pound || facing > 0.35f);
        }

        /// <summary>The hand move a Keeper shows on its body (the first one that opens it).</summary>
        public static HandMove Shown(KeeperKind keeper)
        {
            return keeper == KeeperKind.Stone ? HandMove.Pound : keeper == KeeperKind.Floating ? HandMove.Volley : HandMove.Clap;
        }

        /// <summary>The name over a Keeper's head.</summary>
        public static string KeeperName(KeeperKind keeper)
        {
            return keeper == KeeperKind.Stone ? "Stone Seal Keeper" : keeper == KeeperKind.Floating ? "Drifting Seal Keeper" : "Glass Seal Keeper";
        }

        /// <summary>The shape of light that tells which hand move a lock wants.</summary>
        public static HandShape Shape(HandMove move)
        {
            switch (move)
            {
                case HandMove.GiantHand: return HandShape.Grip;
                case HandMove.Volley: return HandShape.Spread;
                case HandMove.Clap:
                case HandMove.Beam:
                case HandMove.Palm: return HandShape.Palm;
                default: return HandShape.Fist;
            }
        }

        /// <summary>The colour of the sign of a hand move: deep and saturated, never white.</summary>
        public static Color Tint(HandMove move)
        {
            switch (move)
            {
                case HandMove.Charged: return new Color(1f, 0.38f, 0.06f);
                case HandMove.Pound: return new Color(0.05f, 0.78f, 0.70f);
                case HandMove.GiantHand: return new Color(0.58f, 0.24f, 1f);
                case HandMove.Volley: return new Color(0.10f, 0.80f, 0.75f);
                default: return new Color(0.20f, 0.55f, 1f);
            }
        }

        // ------------------------------------------------------------------ checkpoints and saves

        /// <summary>
        /// How many checkpoints the script of a story mission has (MissionContext.PartDone). A save only stores which mission
        /// comes next, so a save from the middle of an older version starts that mission at its beginning; a try that failed
        /// in this session goes on from the same checkpoint number.
        /// </summary>
        public static int Parts(string id)
        {
            switch (id)
            {
                case "m05_ashline_treaty": return 2;
                case "m09_crownless_mile": return 2;
                case "m10_long_switch": return 1;
                case "m11_sunrise_debt": return 2;
                default: return 0;
            }
        }

        /// <summary>The checkpoint a new try goes on from when an older try had reached this one.</summary>
        public static int Resume(string id, int kept) { return Mathf.Clamp(kept, 0, Parts(id)); }

        // ------------------------------------------------------------------ what they pay

        /// <summary>Coin a mission still pays. The three hand missions pay in crystal, mastery and a forged pair instead.</summary>
        public static int Coin(string id)
        {
            return id == "m09_crownless_mile" || id == "m07_glass_saints" || id == "m01_heat_mirrors" ? 0 : -1;
        }

        /// <summary>Mastery points for the style he wears when the mission ends.</summary>
        public static int Mastery(string id)
        {
            return id == "m09_crownless_mile" ? 400 : id == "m07_glass_saints" ? 300 : id == "m01_heat_mirrors" ? 120 : 0;
        }

        /// <summary>Metres a spawn place may lie below or above the place its people belong to (a canal bed, a roof).</summary>
        public const float GroundBelow = 1.5f, GroundAbove = 2f;

        /// <summary>True when ground at this height still belongs to a place at that height.</summary>
        public static bool SameGround(float y, float home) { return y >= home - GroundBelow && y <= home + GroundAbove; }

        /// <summary>Shard chunks he is given, and the rarity of the pair of gauntlets forged for him (-1: none).</summary>
        public static int Chunks(string id)
        {
            return id == "m09_crownless_mile" ? 12 : id == "m07_glass_saints" ? 9 : id == "m01_heat_mirrors" ? 5 : 0;
        }

        /// <summary>The rarity of the forged pair, 0 to 5, or -1 for none.</summary>
        public static int PairRarity(string id)
        {
            return id == "m09_crownless_mile" ? 3 : id == "m07_glass_saints" ? 2 : id == "m01_heat_mirrors" ? 1 : -1;
        }
    }
}
