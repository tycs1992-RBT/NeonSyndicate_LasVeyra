using System;

namespace NeonSyndicate
{
    /// <summary>
    /// The War Clock: when a syndicate comes back for a claimed keep, how far ahead it is announced, the aftershock ward
    /// after any attack, the 25 percent loss cap, tribute per in-game day with a cap, and the rebuild after a Shatter.
    /// Times are absolute in-game hours (day one starts at hour 0; one in-game hour is two real minutes). Engine-free
    /// and tested offline.
    /// </summary>
    public static class WarClockRules
    {
        /// <summary>Every attack is announced at least this many in-game hours before it starts.</summary>
        public const float AnnounceLeadHours = 2f;
        /// <summary>The counterattack after a claim comes this many in-game hours later (seeded inside the range).</summary>
        public const float FirstAttackMinHours = 8f;
        public const float FirstAttackMaxHours = 14f;
        /// <summary>A due attack that may not start (story mission, another siege) waits this long and asks again.</summary>
        public const float PostponeHours = 0.5f;
        /// <summary>No attack within one in-game day after any attack ended.</summary>
        public const float AftershockHours = 24f;
        /// <summary>A lost or unattended attack takes at most this share of the tribute stored at that keep.</summary>
        public const float LossCap = 0.25f;
        /// <summary>Tribute piles up at a claimed keep for at most this many in-game days before it stops growing.</summary>
        public const float TributeCapDays = 3f;
        /// <summary>A held defense adds this much stored tribute (in-game days), never past the cap.</summary>
        public const float DefendBonusDays = 0.5f;
        /// <summary>A counterattack lasts this many seconds of active play at the keep.</summary>
        public const float CounterattackSeconds = 120f;
        /// <summary>A defense waits this long (active play seconds) for a player who stepped away before it counts as lost.</summary>
        public const float CounterattackGraceSeconds = 10f;
        /// <summary>A shattered keep lies in ruins for one in-game day, then the syndicate starts rebuilding.</summary>
        public const float RuinHours = 24f;
        /// <summary>A shattered keep is whole again seven in-game days after the Shatter.</summary>
        public const float RebuildHours = 7f * 24f;

        /// <summary>Absolute in-game hours from the atmosphere's day counter (day one is the first) and clock.</summary>
        public static float AbsoluteHours(int day, float hours)
        {
            if (float.IsNaN(hours) || float.IsInfinity(hours)) hours = 0f;
            return Math.Max(0, day - 1) * 24f + Math.Max(0f, Math.Min(24f, hours));
        }

        /// <summary>When the one counterattack after a claim comes (seeded, never sooner than the announcement lead).</summary>
        public static float FirstAttackAt(float claimedAt, WarRandom rng)
        {
            float delay = rng != null ? rng.Range(FirstAttackMinHours, FirstAttackMaxHours) : FirstAttackMinHours;
            return claimedAt + Math.Max(AnnounceLeadHours, delay);
        }

        /// <summary>When an attack at this hour is announced.</summary>
        public static float AnnounceAt(float attackAt)
        {
            return attackAt - AnnounceLeadHours;
        }

        /// <summary>True when an attack at this hour may start now.</summary>
        public static bool MayStart(float now, float attackAt, bool storyMission, bool otherSiege, float aftershockUntil)
        {
            if (attackAt < 0f || now < attackAt) return false;
            if (storyMission || otherSiege) return false;
            return now >= aftershockUntil;
        }

        /// <summary>The hour a due but blocked attack asks again.</summary>
        public static float Postponed(float now)
        {
            return now + PostponeHours;
        }

        /// <summary>Stored tribute (in-game days) after dtHours of in-game time, never past the cap.</summary>
        public static float Accrue(float storedDays, float dtHours)
        {
            if (float.IsNaN(dtHours) || float.IsInfinity(dtHours) || dtHours <= 0f) return Clamp(storedDays);
            return Clamp(storedDays + dtHours / 24f);
        }

        /// <summary>Tribute days a lost or unattended attack takes: at most 25 percent of what is stored.</summary>
        public static float LossDays(float storedDays)
        {
            return Clamp(storedDays) * LossCap;
        }

        /// <summary>Whole money a number of tribute days is worth.</summary>
        public static int Money(float days, int perDay)
        {
            if (perDay <= 0) return 0;
            return (int)Math.Floor(Clamp(days) * perDay + 0.0001f);
        }

        /// <summary>Whole material pieces a number of tribute days is worth.</summary>
        public static int Material(float days, int perDay)
        {
            if (perDay <= 0) return 0;
            return (int)Math.Floor(Clamp(days) * perDay + 0.0001f);
        }

        /// <summary>The hour a shattered keep starts rebuilding.</summary>
        public static float RuinEnds(float shatteredAt) { return shatteredAt + RuinHours; }

        /// <summary>The hour a shattered keep stands again.</summary>
        public static float RebuildEnds(float shatteredAt) { return shatteredAt + RebuildHours; }

        private static float Clamp(float days)
        {
            if (float.IsNaN(days) || float.IsInfinity(days) || days < 0f) return 0f;
            return Math.Min(TributeCapDays, days);
        }
    }
}
