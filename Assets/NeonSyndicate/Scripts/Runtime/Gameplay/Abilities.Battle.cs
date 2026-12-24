using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What the exchange needs from the powers: which crystal family the last cast carried (wards and balance ask for it),
    /// and the attack caught in the off hand, which makes the next power free and stronger.
    /// </summary>
    public sealed partial class Abilities
    {
        /// <summary>Hits of a power belong to its family for this long, and a caught attack strengthens it this long (seconds).</summary>
        private const float FamilyStays = 4f, CaughtStays = 2.5f;

        private static int _lastCast = -1;
        private static float _lastCastAt = -99f, _caughtUntil = -99f;

        /// <summary>What a caught attack makes of the power cast with it (part of PowerScale).</summary>
        private static float CaughtScale { get { return Time.time < _caughtUntil ? PlayerCombat.CaughtPower : 1f; } }

        /// <summary>The family of the power he cast a moment ago. False when there was none.</summary>
        public static bool LastFamily(out WarFamily f)
        {
            f = WarFamily.Ember;
            if (_lastCast < 0 || Time.time - _lastCastAt > FamilyStays) return false;
            f = CrystalPowerRules.FamilyOf(_lastCast);
            return true;
        }

        private static void NoteCast(int index, bool caught)
        {
            _lastCast = index;
            _lastCastAt = Time.time;
            _caughtUntil = caught ? Time.time + CaughtStays : -99f;
        }

        private static void CastFailed() { _caughtUntil = -99f; }

        /// <summary>The cast went out: the caught attack is spent on it. True when there was one.</summary>
        private static bool CaughtCast(PlayerController p) { return p.Combat != null && p.Combat.SpendCaught(); }

        private static void ResetBattleStatics()
        {
            _lastCast = -1;
            _lastCastAt = -99f;
            _caughtUntil = -99f;
        }
    }
}
