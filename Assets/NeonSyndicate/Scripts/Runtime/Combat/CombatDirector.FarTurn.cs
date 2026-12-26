using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The far turn of a crystal crew: while three or more of them stand, one caster may throw at the player although somebody
    /// else presses him close already. So a bolt to catch comes in the middle of a fight, and never two casters at once.
    /// </summary>
    public sealed partial class CombatDirector
    {
        private static NpcController _far;
        private static float _farSince;

        /// <summary>Whether this caster has the far turn, or gets it now.</summary>
        private static bool TryFarTurn(NpcController n)
        {
            if (_far != null && (_far.IsDead || _far.IsRagdolled || _far.State != NpcState.Fight || _far.Target == null || !_far.Target.IsPlayer || Time.time - _farSince > CrewStandRules.FarSeconds)) _far = null;
            if (n == null) return false;
            if (_far == n) return true;
            if (_far != null || !n.FightsWithCrystal || n.CrewKind != CrewKind.Caster || !CrewStandRules.FarTurn(CrewBattle.Standing)) return false;
            for (int i = 0; i < _melee.Count; i++) if (_melee[i] != null && _melee[i].FightsWithCrystal && _melee[i].CrewKind == CrewKind.Caster) return false;
            _far = n;
            _farSince = Time.time;
            return true;
        }

        private static void ResetFar()
        {
            _far = null;
            _farSince = 0f;
        }
    }
}
