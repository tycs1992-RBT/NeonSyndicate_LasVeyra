using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The hover bike tricks.</summary>
    public enum BikeTrick
    {
        /// <summary>No trick.</summary>
        None,
        /// <summary>The bike turns flat, like a plate.</summary>
        Spin,
        /// <summary>Over the front.</summary>
        FrontFlip,
        /// <summary>Over the back.</summary>
        BackFlip,
        /// <summary>Around its own nose.</summary>
        Roll
    }

    /// <summary>One finished trick: what it was and how many whole turns.</summary>
    public struct BikeTrickDone
    {
        /// <summary>The trick.</summary>
        public BikeTrick Kind;
        /// <summary>Whole turns, 1 or more.</summary>
        public int Turns;
    }

    /// <summary>
    /// The pure rules of hover bike tricks: which stick direction starts what, how fast the bike turns, what a landing is
    /// worth, the names, the reward for the first time and the short boost. No engine calls.
    /// </summary>
    public static class BikeTrickRules
    {
        /// <summary>Air time in seconds before a trick can start.</summary>
        public const float MinAir = 0.18f;
        /// <summary>How far from upright (degrees) a landing still counts as clean.</summary>
        public const float CleanMiss = 45f;
        /// <summary>Degrees per second with which a released trick finishes its turn.</summary>
        public const float Settle = 420f;
        /// <summary>The most speed a landing adds, in metres per second.</summary>
        public const float MaxBoost = 7f;

        /// <summary>The trick a stick direction asks for (x right, y forward).</summary>
        public static BikeTrick Choose(float x, float y)
        {
            float ax = Mathf.Abs(x), ay = Mathf.Abs(y);
            if (ax < 0.4f && ay < 0.4f) return BikeTrick.None;
            if (ax > 0.42f && ay > 0.42f) return BikeTrick.Roll;
            if (ax >= ay) return BikeTrick.Spin;
            return y > 0f ? BikeTrick.FrontFlip : BikeTrick.BackFlip;
        }

        /// <summary>Degrees per second while the stick is held.</summary>
        public static float Rate(BikeTrick t)
        {
            switch (t)
            {
                case BikeTrick.Spin: return 430f;
                case BikeTrick.FrontFlip: return 390f;
                case BikeTrick.BackFlip: return 390f;
                case BikeTrick.Roll: return 460f;
                default: return 0f;
            }
        }

        /// <summary>The bike model's turn for a trick (side: 1 right, -1 left; flips ignore it).</summary>
        public static Quaternion Turn(BikeTrick t, float side, float angle)
        {
            switch (t)
            {
                case BikeTrick.Spin: return QMath.AY(angle * side);
                case BikeTrick.FrontFlip: return QMath.AX(angle);
                case BikeTrick.BackFlip: return QMath.AX(-angle);
                case BikeTrick.Roll: return QMath.AZ(-angle * side);
                default: return QMath.Identity;
            }
        }

        /// <summary>The whole turn nearest to an angle, in degrees.</summary>
        public static float Whole(float angle) { return Mathf.Round(angle / 360f) * 360f; }

        /// <summary>The plain name of a trick.</summary>
        public static string Name(BikeTrick t)
        {
            switch (t)
            {
                case BikeTrick.Spin: return "Flat spin";
                case BikeTrick.FrontFlip: return "Front flip";
                case BikeTrick.BackFlip: return "Back flip";
                case BikeTrick.Roll: return "Barrel roll";
                default: return "";
            }
        }

        /// <summary>The name with the number of turns: "Back flip", "Double back flip", "Triple back flip", "4x back flip".</summary>
        public static string Name(BikeTrickDone d)
        {
            string n = Name(d.Kind);
            if (d.Turns <= 1 || n.Length == 0) return n;
            string low = n.ToLowerInvariant();
            return d.Turns == 2 ? "Double " + low : d.Turns == 3 ? "Triple " + low : d.Turns + "x " + low;
        }

        /// <summary>Points of one trick. More turns are worth more than twice the one.</summary>
        public static int Points(BikeTrickDone d)
        {
            if (d.Kind == BikeTrick.None || d.Turns < 1) return 0;
            int one = d.Kind == BikeTrick.Spin ? 100 : d.Kind == BikeTrick.Roll ? 250 : 200;
            return Mathf.RoundToInt(one * d.Turns * (1f + 0.25f * (d.Turns - 1)) / 10f) * 10;
        }

        /// <summary>Points of a whole jump: every different trick in it adds a quarter.</summary>
        public static int Points(List<BikeTrickDone> all)
        {
            int sum = 0, kinds = 0, seen = 0;
            foreach (BikeTrickDone d in all)
            {
                sum += Points(d);
                int bit = 1 << (int)d.Kind;
                if ((seen & bit) == 0) kinds++;
                seen |= bit;
            }
            return Mathf.RoundToInt(sum * (1f + 0.25f * Mathf.Max(0, kinds - 1)) / 10f) * 10;
        }

        /// <summary>The name of a whole jump, at most three tricks long.</summary>
        public static string Name(List<BikeTrickDone> all)
        {
            string s = "";
            for (int i = 0; i < all.Count && i < 3; i++) s += (i > 0 ? " + " : "") + Name(all[i]);
            return all.Count > 3 ? s + " and more" : s;
        }

        /// <summary>The save id of a trick (up to three turns count as different tricks).</summary>
        public static string Id(BikeTrickDone d) { return d.Kind + Mathf.Clamp(d.Turns, 1, 3).ToString(); }

        /// <summary>The money for landing a trick for the first time.</summary>
        public static int FirstPrize(BikeTrickDone d)
        {
            if (d.Kind == BikeTrick.None || d.Turns < 1) return 0;
            int one = d.Kind == BikeTrick.Spin ? 150 : d.Kind == BikeTrick.Roll ? 350 : 250;
            return one * Mathf.Clamp(d.Turns, 1, 3);
        }

        /// <summary>The speed a clean landing adds, in metres per second.</summary>
        public static float Boost(int points)
        {
            return points <= 0 ? 0f : Mathf.Min(MaxBoost, 3f + points / 200f);
        }
    }

    /// <summary>The tricks of one jump while it runs: turns while the stick is held, finishes the turn when it is let go.</summary>
    public sealed class BikeTrickRun
    {
        /// <summary>The trick that turns now.</summary>
        public BikeTrick Kind { get; private set; }
        /// <summary>1 to the right, -1 to the left.</summary>
        public float Side { get; private set; }
        /// <summary>How far it has turned, in degrees.</summary>
        public float Angle { get; private set; }
        /// <summary>The finished tricks of this jump.</summary>
        public readonly List<BikeTrickDone> Done = new List<BikeTrickDone>();

        /// <summary>True when something turned in this jump.</summary>
        public bool Any { get { return Kind != BikeTrick.None || Done.Count > 0; } }

        /// <summary>Starts again (a new jump).</summary>
        public void Reset()
        {
            Kind = BikeTrick.None;
            Angle = 0f;
            Side = 1f;
            Done.Clear();
        }

        /// <summary>One frame in the air. want is what the stick asks for now (None when nothing is held).</summary>
        public void Step(BikeTrick want, float side, float dt)
        {
            if (dt <= 0f) return;
            side = side < 0f ? -1f : 1f;
            if (Kind == BikeTrick.None)
            {
                if (want == BikeTrick.None) return;
                Kind = want;
                Side = side;
                Angle = 0f;
            }
            bool sideCounts = Kind == BikeTrick.Spin || Kind == BikeTrick.Roll;
            if (want == Kind && (!sideCounts || side == Side))
            {
                Angle += BikeTrickRules.Rate(Kind) * dt;
                return;
            }
            float whole = BikeTrickRules.Whole(Angle);
            Angle = Mathf.MoveTowards(Angle, whole, BikeTrickRules.Settle * dt);
            if (Mathf.Abs(Angle - whole) > 0.01f) return;
            Bank(whole);
            Kind = BikeTrick.None;
            Angle = 0f;
        }

        /// <summary>The wheels touch: true when the bike was near enough to upright. miss is how far it was off, in degrees.</summary>
        public bool Land(out float miss)
        {
            miss = 0f;
            if (Kind == BikeTrick.None) return true;
            float whole = BikeTrickRules.Whole(Angle);
            miss = Angle - whole;
            bool clean = Mathf.Abs(miss) <= BikeTrickRules.CleanMiss;
            if (clean) Bank(whole);
            else Done.Clear();
            return clean;
        }

        private void Bank(float whole)
        {
            int turns = Mathf.RoundToInt(whole / 360f);
            if (turns < 1) return;
            // The same trick again in one jump counts as more turns of it.
            int last = Done.Count - 1;
            if (last >= 0 && Done[last].Kind == Kind)
            {
                BikeTrickDone d = Done[last];
                d.Turns += turns;
                Done[last] = d;
                return;
            }
            Done.Add(new BikeTrickDone { Kind = Kind, Turns = turns });
        }
    }
}
