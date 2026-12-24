using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What a strike in the gallery of Rimehollow did.</summary>
    public enum RimeAnswer
    {
        Nothing = 0,
        /// <summary>The bowl took the fire.</summary>
        Lit = 1,
        /// <summary>The last bowl took the fire: the line is whole.</summary>
        Solved = 2,
        /// <summary>A bowl further down the line was struck: the fire has not come that far.</summary>
        Skipped = 3,
        /// <summary>An ice door stands between the fire and this bowl.</summary>
        Barred = 4,
        /// <summary>The wind blows over this bowl: no fire lives in it until Storm stills the wind.</summary>
        Blown = 5,
        /// <summary>An ice door melted.</summary>
        Melted = 6,
        /// <summary>The wind lies still for a while.</summary>
        Stilled = 7,
        /// <summary>The last lit bowl was fed again: the line holds a while longer.</summary>
        Held = 8
    }

    /// <summary>What the passing of time did to the line.</summary>
    public enum RimeTick { Nothing = 0, Dark = 1, BlownOut = 2, WindBack = 3 }

    /// <summary>The line of the five bowls as it stands.</summary>
    public struct RimeLine
    {
        /// <summary>How many bowls burn, counted from the great fire (they only ever burn in a row).</summary>
        public int Lit;
        /// <summary>The ice doors that are melted, one bit for each.</summary>
        public int Melted;
        /// <summary>Seconds until the fire dies if it is not carried on.</summary>
        public float Clock;
        /// <summary>Seconds the wind still lies still (0: it blows).</summary>
        public float WindStill;
        public bool Solved;
    }

    /// <summary>
    /// The rules of Rimehollow as plain maths: a fire that must be carried. No engine calls.
    /// The great fire by the hole never goes out. Five cold bowls stand in a line behind it; Ember lights the next bowl
    /// of the line, and each must be lit within RunSeconds of the last, or the whole line goes dark. Two doors of Glass
    /// ice bar the line (Ember melts them for good), and a Void wind blows over the third bowl: Storm stills it for
    /// WindSeconds, and when it comes back it blows out the third bowl and everything behind it. With all five alight
    /// the wind dies and the way on opens. Nothing ever locks: a wrong family does nothing, a bowl out of turn only
    /// shows which one is next, and the cold stone by the hole makes the line dark at any time.
    /// </summary>
    public static class PlaceRimeRules
    {
        /// <summary>How long the fire lives in the line after the last bowl was lit.</summary>
        public const float RunSeconds = 12f;
        /// <summary>How long Storm stills the wind.</summary>
        public const float WindSeconds = 20f;
        /// <summary>How near a strike must come to a bowl, an ice door, the mouth of the wind or the cold stone (added to its own reach).</summary>
        public const float BowlReach = 1.5f, DoorReach = 2.3f, WindReach = 2.2f, StillReach = 1.2f;

        /// <summary>The family that lights a bowl and melts the ice: Ember beats Glass.</summary>
        public static bool Kindles(WarFamily family) { return family == WarFamily.Ember; }

        /// <summary>The family that stills the wind: Storm beats Void.</summary>
        public static bool Stills(WarFamily family) { return family == WarFamily.Storm; }

        /// <summary>The bowl the line waits for, or -1 when it is whole.</summary>
        public static int Wanted(RimeLine l) { return l.Solved || l.Lit >= PlaceRimePlan.Bowls ? -1 : Mathf.Max(0, l.Lit); }

        /// <summary>True while the wind blows over its bowl.</summary>
        public static bool WindBlows(RimeLine l) { return !l.Solved && l.WindStill <= 0f; }

        /// <summary>True when ice door i is melted (a whole line has melted both).</summary>
        public static bool DoorGone(RimeLine l, int door) { return l.Solved || (l.Melted & (1 << door)) != 0; }

        /// <summary>
        /// A strike on bowl i with a family. doorsBefore is how many ice doors stand between the great fire and that bowl
        /// (PlaceRimePlan.DoorsBefore), windBowl the bowl the wind blows over.
        /// </summary>
        public static RimeAnswer StrikeBowl(ref RimeLine l, int bowl, WarFamily family, int doorsBefore, int windBowl, int bowls)
        {
            if (l.Solved || bowl < 0 || bowl >= bowls || !Kindles(family)) return RimeAnswer.Nothing;
            if (bowl < l.Lit)
            {
                if (bowl != l.Lit - 1) return RimeAnswer.Nothing;
                l.Clock = RunSeconds;
                return RimeAnswer.Held;
            }
            if (bowl > l.Lit) return RimeAnswer.Skipped;
            for (int d = 0; d < doorsBefore; d++) if ((l.Melted & (1 << d)) == 0) return RimeAnswer.Barred;
            if (bowl == windBowl && l.WindStill <= 0f) return RimeAnswer.Blown;
            l.Lit++;
            l.Clock = RunSeconds;
            if (l.Lit < bowls) return RimeAnswer.Lit;
            l.Solved = true;
            l.Clock = 0f;
            l.WindStill = 0f;
            return RimeAnswer.Solved;
        }

        /// <summary>A strike on ice door i.</summary>
        public static RimeAnswer StrikeDoor(ref RimeLine l, int door, WarFamily family)
        {
            if (door < 0 || door >= PlaceRimePlan.IceDoors || !Kindles(family) || DoorGone(l, door)) return RimeAnswer.Nothing;
            l.Melted |= 1 << door;
            return RimeAnswer.Melted;
        }

        /// <summary>A strike on the mouth of the wind.</summary>
        public static RimeAnswer StrikeWind(ref RimeLine l, WarFamily family)
        {
            if (l.Solved || !Stills(family)) return RimeAnswer.Nothing;
            l.WindStill = WindSeconds;
            return RimeAnswer.Stilled;
        }

        /// <summary>Time passes: the wind comes back, the fire dies when it is not carried on.</summary>
        public static RimeTick Tick(ref RimeLine l, float dt, int windBowl)
        {
            if (l.Solved) return RimeTick.Nothing;
            RimeTick what = RimeTick.Nothing;
            if (l.WindStill > 0f)
            {
                l.WindStill -= dt;
                if (l.WindStill <= 0f)
                {
                    l.WindStill = 0f;
                    what = RimeTick.WindBack;
                    if (l.Lit > windBowl)
                    {
                        // The wind takes its bowl and every bowl behind it; what burns before it has its full time again.
                        l.Lit = windBowl;
                        l.Clock = RunSeconds;
                        return RimeTick.BlownOut;
                    }
                }
            }
            if (l.Lit <= 0) return what;
            l.Clock -= dt;
            if (l.Clock > 0f) return what;
            l.Lit = 0;
            l.Clock = 0f;
            return RimeTick.Dark;
        }

        /// <summary>The cold stone: every bowl goes dark and the wind blows again, unless the line is whole. Melted ice stays melted.</summary>
        public static void Still(ref RimeLine l)
        {
            if (l.Solved) return;
            l.Lit = 0;
            l.Clock = 0f;
            l.WindStill = 0f;
        }

        /// <summary>The line as it stands once whole (a loaded game, the debug jump).</summary>
        public static RimeLine SolvedLine() { return new RimeLine { Lit = PlaceRimePlan.Bowls, Melted = (1 << PlaceRimePlan.IceDoors) - 1, Solved = true }; }

        /// <summary>True when a strike at a point with a reach touches a thing of a size at another point.</summary>
        public static bool Reaches(Vector3 strike, float reach, Vector3 thing, float size)
        {
            float r = Mathf.Max(0f, reach) + size;
            return (strike - thing).sqrMagnitude <= r * r;
        }

        /// <summary>How far a plain leap off an edge carries before he has fallen by drop (speed over the ground, speed upward, gravity).</summary>
        public static float LeapReach(float run, float up, float gravity, float drop)
        {
            if (gravity <= 0f) return 0f;
            float t = (up + Mathf.Sqrt(up * up + 2f * gravity * Mathf.Max(0f, drop))) / gravity;
            return run * t;
        }

        /// <summary>How far the glide carries while he sinks by drop (speed forward and sink of the glide).</summary>
        public static float GlideReach(float forward, float sink, float drop) { return sink > 0f ? Mathf.Max(0f, drop) * forward / sink : 0f; }
    }
}
