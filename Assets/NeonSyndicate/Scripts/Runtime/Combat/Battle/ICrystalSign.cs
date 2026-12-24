using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Somebody whose crystal attack is announced: over his head a ring closes on the letter of the best answer
    /// (Hud.DrawExchange). Crystal fighters and bosses both are one, and the fight tester reads them the same way.
    /// </summary>
    public interface ICrystalSign
    {
        /// <summary>The attack he is winding up: its best answer, how far the sign has run (0 to 1) and the seconds until it lands. False when there is none.</summary>
        bool CrystalSign(out BattleAnswer best, out float run, out float left);
        /// <summary>Where the ring stands: a little above his head.</summary>
        Vector3 SignHead { get; }
        /// <summary>The middle of his body: where the ring stands when his head is out of the picture.</summary>
        Vector3 SignChest { get; }
    }

    public sealed partial class NpcController : ICrystalSign
    {
        bool ICrystalSign.CrystalSign(out BattleAnswer best, out float run, out float left) { return CrewSign(out best, out run, out left); }

        Vector3 ICrystalSign.SignHead { get { return HeadPosition + Vector3.up * 0.42f; } }

        Vector3 ICrystalSign.SignChest { get { return ChestPosition; } }

        /// <summary>What he winds up leaves his hand and flies: it arrives later than his sign says.</summary>
        internal bool SignFlies { get { return _crewNow >= 0 && _crewMoves != null && (_crewMoves[_crewNow].Act == CrewAct.Bolts || _crewMoves[_crewNow].Act == CrewAct.Fan); } }

        /// <summary>Seconds between the end of his sign and the blow for somebody this far away: in a rush he has to get there first.</summary>
        internal float SignTravel(float distance)
        {
            if (_crewNow < 0 || _crewMoves == null || _crewMoves[_crewNow].Act != CrewAct.Rush) return 0f;
            return Mathf.Max(0f, distance - 1.5f) * Mathf.Max(0.05f, _crewMoves[_crewNow].Live) / Mathf.Max(1f, _crewReach - 1f);
        }
    }
}
