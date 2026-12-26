using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>A crew covers each other: how much of the player's plain blow goes through (the numbers are CrewStandRules).</summary>
    public sealed partial class CrewBattle
    {
        private static float _countAt = -1f;
        private static int _standing;
        private static bool _fullWorth;

        /// <summary>Attacks of crystal fighters on the player that came to their end, and those he broke off before they landed (the fight tester reads them).</summary>
        public static int Landed { get; private set; }
        public static int BrokenOff { get; private set; }

        /// <summary>An attack on the player is over: it came to its end, or it was broken off before.</summary>
        internal static void AttackOver(NpcController n, bool landed)
        {
            if (n == null || n.Target == null || !n.Target.IsPlayer) return;
            if (landed) Landed++;
            else BrokenOff++;
        }

        /// <summary>How many crystal fighters stand against the player near him now.</summary>
        public static int Standing
        {
            get
            {
                if (_countAt >= 0f && Time.time >= _countAt && Time.time - _countAt < 0.2f) return _standing;
                _countAt = Time.time;
                _standing = 0;
                Vector3 at = Game.PlayerPosition;
                for (int i = 0; i < NpcController.All.Count; i++)
                {
                    NpcController n = NpcController.All[i];
                    if (n == null || n.IsDead || !n.FightsWithCrystal || n.Target == null || !n.Target.IsPlayer) continue;
                    if ((n.transform.position - at).sqrMagnitude < CrewStandRules.Near * CrewStandRules.Near) _standing++;
                }
                return _standing;
            }
        }

        /// <summary>The next hits are an answer of the player (his thrown bolt): they keep their full worth until this is false again.</summary>
        internal static void FullWorth(bool on) { _fullWorth = on; }

        /// <summary>The share of a plain hit of the player that goes through to this fighter.</summary>
        internal static float Cover(NpcController n)
        {
            if (_fullWorth || n == null || n.ReadOpen || n.CanBeRiposted || HordeSystem.InBreach) return 1f;
            return CrewStandRules.Worth(Standing);
        }

        private static void ResetStand()
        {
            _countAt = -1f;
            _standing = 0;
            _fullWorth = false;
            Landed = BrokenOff = 0;
        }
    }
}
