using System.Collections.Generic;

namespace NeonSyndicate
{
    /// <summary>
    /// The War Clock that keeps running: after every counterattack the syndicate plans the next one, 24 to 48 in-game hours
    /// later and never close to an attack on another keep. Once a day two rival syndicates also clash in the street and a
    /// Veil surge may open in a district; this class says at which hours. Engine-free, tested offline (LookHearthTests).
    /// </summary>
    public static class WarRepeatRules
    {
        /// <summary>The next attack comes at the earliest this many in-game hours after the last one.</summary>
        public const float MinHours = 24f;
        /// <summary>And at the latest this many.</summary>
        public const float MaxHours = 48f;
        /// <summary>Attacks on two keeps are planned at least this far apart.</summary>
        public const float ApartHours = 3f;
        /// <summary>The street fight of the day and the Veil surge start inside these hours.</summary>
        public const float SkirmishFrom = 10f, SkirmishUntil = 17f;
        /// <summary>The hours in which a Veil surge may open.</summary>
        public const float SurgeFrom = 13f, SurgeUntil = 18f;
        /// <summary>A Veil surge comes every second day.</summary>
        public const int SurgeEveryDays = 2;

        /// <summary>Up to this many keeps the hours above hold; every further keep makes all pauses longer.</summary>
        public const int CalmKeeps = 4;
        /// <summary>In-game hours added per further keep, so a ruler of eight keeps is not called every few minutes.</summary>
        public const float HoursPerKeep = 8f;

        /// <summary>
        /// The absolute in-game hour of the next attack on a keep. Others: the planned attacks on the other claimed keeps
        /// (they keep apart from this one, and many of them make the pause longer).
        /// </summary>
        public static float NextAttackAt(float now, WarRandom rng, IList<float> others)
        {
            int held = 1;
            for (int i = 0; others != null && i < others.Count; i++) if (others[i] >= 0f) held++;
            float from = now + HoursPerKeep * System.Math.Max(0, held - CalmKeeps);
            float at = from + (rng != null ? rng.Range(MinHours, MaxHours) : MinHours);
            for (int i = 0; rng != null && i < 16 && Crowded(at, others); i++) at = from + rng.Range(MinHours, MaxHours);
            for (int i = 0; i < 16 && Crowded(at, others); i++) at += ApartHours;
            return at;
        }

        private static bool Crowded(float at, IList<float> others)
        {
            if (others == null) return false;
            for (int i = 0; i < others.Count; i++)
                if (others[i] >= 0f && System.Math.Abs(others[i] - at) < ApartHours) return true;
            return false;
        }

        /// <summary>True when the street fight of this day may start now.</summary>
        public static bool SkirmishDue(int day, float hour, int lastDay)
        {
            return day != lastDay && hour >= SkirmishFrom && hour < SkirmishUntil;
        }

        /// <summary>True when a Veil surge may open now.</summary>
        public static bool SurgeDue(int day, float hour, int lastDay)
        {
            return (lastDay < 0 || day - lastDay >= SurgeEveryDays) && hour >= SurgeFrom && hour < SurgeUntil;
        }
    }
}
