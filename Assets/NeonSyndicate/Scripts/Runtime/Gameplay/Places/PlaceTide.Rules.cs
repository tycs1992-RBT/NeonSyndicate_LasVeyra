using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What a strike on a tide stone did.</summary>
    public enum TideAnswer { Nothing = 0, Lit = 1, Began = 2, Solved = 3 }

    /// <summary>The wheel of the tide stones as it stands: which stones are lit, where the run began, how long it still holds.</summary>
    public struct TideWheel
    {
        /// <summary>One bit for each lit stone.</summary>
        public int Lit;
        /// <summary>The stone the run began with, and how many are lit in a row from there.</summary>
        public int First, Count;
        /// <summary>Seconds until a run that is not finished goes dark.</summary>
        public float Clock;
        public bool Solved;
    }

    /// <summary>
    /// The rules of the Tidegrave as plain maths: the four tide stones and what a strike reaches. No engine calls.
    /// The stones stand in the order of the wheel (Ember, Glass, Storm, Void: each beats the next, the last beats the
    /// first). A stone wakes when it is struck with the family that beats it. Begin at any stone and go on round the
    /// wheel, the way the lit floor points; with all four awake the sand runs upward and the way opens. Nothing ever
    /// locks: a wrong family does nothing, a stone out of turn begins a new run there, and a run left alone goes dark.
    /// </summary>
    public static class PlaceTideRules
    {
        public const int Stones = 4;
        /// <summary>How long a run holds after the last right strike.</summary>
        public const float RunSeconds = 20f;
        /// <summary>How near a strike must come to a knot, a tide stone, the cracked wall or the still stone (added to its own reach).</summary>
        public const float KnotReach = 1.6f, StoneReach = 1.7f, WallReach = 3.2f, StillReach = 1.2f;
        /// <summary>How long a slab takes to come, and how long the sand keeps him before the place sets him back on the jetty.</summary>
        public const float SlabSeconds = 2.4f, PitSeconds = 1.1f;

        private static readonly WarFamily[] Wheel = { WarFamily.Ember, WarFamily.Glass, WarFamily.Storm, WarFamily.Void };

        /// <summary>The family whose crystal stone i wears.</summary>
        public static WarFamily StoneFamily(int stone) { return Wheel[((stone % Stones) + Stones) % Stones]; }

        /// <summary>The family that wakes stone i: the one that beats the family it wears.</summary>
        public static WarFamily Wakes(int stone) { return Wheel[(((stone - 1) % Stones) + Stones) % Stones]; }

        /// <summary>The stone that follows stone i round the wheel.</summary>
        public static int Next(int stone) { return (stone + 1) % Stones; }

        /// <summary>The stone a run waits for now, or -1 when any stone may begin (or all is solved).</summary>
        public static int Wanted(TideWheel w) { return w.Solved || w.Count <= 0 ? -1 : (w.First + w.Count) % Stones; }

        /// <summary>A strike on a stone with a family.</summary>
        public static TideAnswer Strike(ref TideWheel w, int stone, WarFamily family)
        {
            if (w.Solved || stone < 0 || stone >= Stones || family != Wakes(stone)) return TideAnswer.Nothing;
            if (w.Count > 0 && (w.Lit & (1 << stone)) != 0)
            {
                // A lit stone struck again holds the run a while longer.
                w.Clock = RunSeconds;
                return TideAnswer.Nothing;
            }
            if (w.Count > 0 && stone == Wanted(w))
            {
                w.Lit |= 1 << stone;
                w.Count++;
                w.Clock = RunSeconds;
                if (w.Count < Stones) return TideAnswer.Lit;
                w.Solved = true;
                w.Lit = (1 << Stones) - 1;
                return TideAnswer.Solved;
            }
            // The first stone of a run, or one out of turn: the run begins here.
            w.Lit = 1 << stone;
            w.First = stone;
            w.Count = 1;
            w.Clock = RunSeconds;
            return TideAnswer.Began;
        }

        /// <summary>Time passes. True when a run that was not finished went dark just now.</summary>
        public static bool Tick(ref TideWheel w, float dt)
        {
            if (w.Solved || w.Count <= 0) return false;
            w.Clock -= dt;
            if (w.Clock > 0f) return false;
            Still(ref w);
            return true;
        }

        /// <summary>The still stone: every stone goes dark, unless the wheel is solved.</summary>
        public static void Still(ref TideWheel w)
        {
            if (w.Solved) return;
            w.Lit = 0;
            w.Count = 0;
            w.Clock = 0f;
        }

        /// <summary>The wheel as it stands once solved (a loaded game, the debug jump).</summary>
        public static TideWheel SolvedWheel() { return new TideWheel { Lit = (1 << Stones) - 1, Count = Stones, Solved = true }; }

        /// <summary>True when the pull slabs come to this family: Void pulls.</summary>
        public static bool Pulls(WarFamily family) { return family == WarFamily.Void; }

        /// <summary>True when slab i may come: the fourth waits behind the cracked wall until that is burst.</summary>
        public static bool SlabFree(int slab, bool wallStands) { return slab != 3 || !wallStands; }

        /// <summary>True when a point lies nearer to the skin of an upright box than the given distance.</summary>
        public static bool NearerToBox(Vector3 p, TideSolid box, float than)
        {
            float x = Mathf.Max(0f, Mathf.Abs(p.x - box.At.x) - box.Size.x * 0.5f), y = Mathf.Max(0f, Mathf.Abs(p.y - box.At.y) - box.Size.y * 0.5f), z = Mathf.Max(0f, Mathf.Abs(p.z - box.At.z) - box.Size.z * 0.5f);
            return x * x + y * y + z * z < than * than;
        }

        /// <summary>True when a strike at a point with a reach touches a thing of a size at another point.</summary>
        public static bool Reaches(Vector3 strike, float reach, Vector3 thing, float size)
        {
            float r = Mathf.Max(0f, reach) + size;
            return (strike - thing).sqrMagnitude <= r * r;
        }

        /// <summary>How far a plain running jump carries on the level (speed over the ground, speed upward, gravity).</summary>
        public static float JumpReach(float run, float up, float gravity) { return gravity > 0f ? run * 2f * up / gravity : 0f; }
    }
}
