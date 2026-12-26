using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The city holds its breath while he fights: building one more passer-by, car or person of the story takes up to a twentieth
    /// of a second in a single frame, and in a fight that is a stumble. Nobody new comes in the first part of a fight, later only
    /// one at a time. A person a running quest needs is never held back (the caller says so).
    /// </summary>
    public static class FightHush
    {
        private static float _since = -1f, _came = -99f;

        /// <summary>Seconds he has been fighting, 0 in peace.</summary>
        public static float Seconds
        {
            get
            {
                if (!CombatDirector.InCombat) { _since = -1f; return 0f; }
                if (_since < 0f) _since = Time.time;
                return Mathf.Max(0.001f, Time.time - _since);
            }
        }

        /// <summary>True when one more body may be built now; the caller builds at most one for each yes.</summary>
        public static bool MayCome()
        {
            float fight = Seconds;
            if (fight <= 0f) return true;
            if (!FightHushRules.MayCome(fight, Time.time - _came)) return false;
            _came = Time.time;
            return true;
        }

        public static void ResetStatics()
        {
            _since = -1f;
            _came = -99f;
        }
    }
}
