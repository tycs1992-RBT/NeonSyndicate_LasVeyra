using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Legal recovery boundaries and audible weapon weight. No animation or invulnerability is skipped.</summary>
    public static class CombatResponse04G
    {
        public static void ResetStatics() { }
        public const float DodgeBuffer = 0.25f;

        public static float DefenseTime(MeleeMove move, MeleeClass style)
        {
            if (move == null) return float.PositiveInfinity;
            // Every attack can be broken off into a dodge or a guard as soon as its hit is out, whatever the weapon.
            return move.Windup + move.Active;
        }

        public static bool CanDefend(MeleeMove move, float elapsed, MeleeClass style)
        {
            return move != null && elapsed >= DefenseTime(move, style);
        }

        public static float SwingPitch(MeleeClass style)
        {
            return style == MeleeClass.Maul ? 0.65f : style == MeleeClass.Blade ? 1.4f : 1f;
        }
    }
}
