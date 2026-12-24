using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What a strike on an engine of the wheel did.</summary>
    public enum CageAnswer { Nothing, Woke, Solved, Soft, Wrong }

    /// <summary>The wheel of the three dead engines: which run (one bit each), and the pulse a wrong strike has armed.</summary>
    public struct CageWheel
    {
        public int Lit;
        /// <summary>Seconds until the armed pulse goes off; 0 when none is armed.</summary>
        public float Pulse;
        /// <summary>The engine the armed pulse comes from.</summary>
        public int PulseAt;
        public bool Solved { get { return Lit == PlaceCageRules.AllLit; } }
    }

    /// <summary>
    /// The rules of the Stormcage Spire as plain maths: the wheel of four on three engines, what wakes the lift, what an
    /// anchor ring answers to, where the hoist goes next, and when the lightning comes. No engine calls.
    /// </summary>
    public static class PlaceCageRules
    {
        public const int Engines = 3, AllLit = 7;
        /// <summary>A wrong strike is seen coming for this long, then it hurts whoever still stands this near.</summary>
        public const float PulseSeconds = 0.8f, PulseDamage = 20f, PulseRadius = 5f;
        /// <summary>How near a strike must come to each thing (the reach of the strike itself is added).</summary>
        public const float SocketReach = 3.5f, EngineReach = 2.6f, BreakerReach = 2.2f, RingReach = 13f, RingStand = 4.5f, CoilReach = 2.6f;
        /// <summary>The runners: how long he stands before one leaves, and how fast each goes (metres a second).</summary>
        public const float RideWait = 0.7f, LiftSpeed = 5f, HoistSpeed = 6.5f, SledSpeed = 16f, PullSpeed = 15f;
        /// <summary>The lightning: every so many seconds, and how long the ring of light runs down the cages after it.</summary>
        public const float StrikeEvery = 20f, BoltSeconds = 0.4f, RingSeconds = 2.6f;

        /// <summary>The family that beats the one shown: Ember beats Glass, Glass beats Storm, Storm beats Void, Void beats Ember.</summary>
        public static WarFamily Beater(WarFamily shown)
        {
            switch (shown)
            {
                case WarFamily.Glass: return WarFamily.Ember;
                case WarFamily.Storm: return WarFamily.Glass;
                case WarFamily.Void: return WarFamily.Storm;
                default: return WarFamily.Void;
            }
        }

        /// <summary>Only Storm wakes dead iron: the socket of the lift, the coils on the top ring.</summary>
        public static bool Wakes(WarFamily f) { return f == WarFamily.Storm; }

        /// <summary>An anchor ring answers to Void (it pulls) and to Storm (the charged ring draws him).</summary>
        public static bool Pulls(WarFamily f) { return f == WarFamily.Void || f == WarFamily.Storm; }

        /// <summary>The engine that must be woken next (they run one after the other along the bus), or -1 when all run.</summary>
        public static int Next(CageWheel w)
        {
            for (int i = 0; i < Engines; i++) if ((w.Lit & (1 << i)) == 0) return i;
            return -1;
        }

        /// <summary>
        /// A strike on engine i that shows a family. The family that beats it wakes it when it is the next on the bus
        /// (Soft when it is not its turn: a spark and nothing else); any other family arms a pulse, unless one is armed.
        /// </summary>
        public static CageAnswer Strike(ref CageWheel w, int engine, WarFamily family, WarFamily shown)
        {
            if (engine < 0 || engine >= Engines || w.Solved || (w.Lit & (1 << engine)) != 0) return CageAnswer.Nothing;
            if (family != Beater(shown))
            {
                if (w.Pulse > 0f) return CageAnswer.Nothing;
                w.Pulse = PulseSeconds;
                w.PulseAt = engine;
                return CageAnswer.Wrong;
            }
            if (engine != Next(w)) return CageAnswer.Soft;
            w.Lit |= 1 << engine;
            return w.Solved ? CageAnswer.Solved : CageAnswer.Woke;
        }

        /// <summary>Lets time pass. True in the moment the armed pulse goes off (w.PulseAt says where).</summary>
        public static bool Tick(ref CageWheel w, float dt)
        {
            if (w.Pulse <= 0f) return false;
            w.Pulse -= dt;
            if (w.Pulse > 0f) return false;
            w.Pulse = 0f;
            return true;
        }

        /// <summary>The breaker: every engine stops and no pulse is armed, unless the wheel is solved.</summary>
        public static void Still(ref CageWheel w)
        {
            if (w.Solved) return;
            w.Lit = 0;
            w.Pulse = 0f;
        }

        public static CageWheel SolvedWheel() { return new CageWheel { Lit = AllLit }; }

        /// <summary>True when a strike at a point with a reach comes within own metres of a target.</summary>
        public static bool Reaches(Vector3 strike, float reach, Vector3 target, float own)
        {
            float r = Mathf.Max(0f, reach) + own;
            return (strike - target).sqrMagnitude <= r * r;
        }

        /// <summary>
        /// Where the hoist goes when he has stood on it (stops: 0 the breach room, 1 the wheel room, 2 the top ring).
        /// Up to the top ring only once the breach room is won.
        /// </summary>
        public static int HoistNext(int at, bool breachWon)
        {
            if (at == 2) return 1;
            if (breachWon) return 2;
            return at == 1 ? 0 : 1;
        }

        /// <summary>The stop of a two stop runner he rides to from stop at.</summary>
        public static int Other(int at) { return at == 0 ? 1 : 0; }

        /// <summary>How far the ring of light has run down after a strike: 0 at the crown, 1 at the ground, -1 when none runs.</summary>
        public static float RingDown(float sinceStrike)
        {
            float t = (sinceStrike - BoltSeconds) / RingSeconds;
            return t < 0f || t > 1f ? -1f : t;
        }

        /// <summary>How far a plain jump carries at a run when he lands this much higher (negative: lower); 0 when he cannot get that high.</summary>
        public static float JumpReach(float rise, float runSpeed, float jumpUp, float gravity)
        {
            float disc = jumpUp * jumpUp - 2f * gravity * rise;
            return disc < 0f ? 0f : runSpeed * (jumpUp + Mathf.Sqrt(disc)) / gravity;
        }
    }
}
