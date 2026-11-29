using System;

namespace NeonSyndicate
{
    /// <summary>The four Heartshard families. Each family has one Resonance mark and one gun element.</summary>
    public enum WarFamily
    {
        /// <summary>Mark Kindled, gun element Ember.</summary>
        Ember = 0,
        /// <summary>Mark Stormlit, gun element Volt.</summary>
        Storm = 1,
        /// <summary>Mark Unmoored, gun element Void.</summary>
        Void = 2,
        /// <summary>Mark Glassbound, gun element Frost.</summary>
        Glass = 3
    }

    /// <summary>Where one keep's siege stands. The numbers are saved: never renumber, only append.</summary>
    public enum SiegeState
    {
        /// <summary>Ward up, garrison home, no siege.</summary>
        Dormant = 0,
        /// <summary>The player came close: the garrison is awake and the ward pylons can be broken.</summary>
        Alerted = 1,
        /// <summary>Every pylon is down and the dome is gone: the shard ring is open.</summary>
        WardDown = 2,
        /// <summary>The player has started the siphon in the shard ring (it may be full and waiting for the choice).</summary>
        Siphoning = 3,
        /// <summary>The player claimed the keep: it flies his colours and pays tribute.</summary>
        Claimed = 4,
        /// <summary>The player shattered the shard: the keep lies in ruins for a day.</summary>
        Shattered = 5,
        /// <summary>The syndicate is rebuilding after a Shatter.</summary>
        Rebuilding = 6
    }

    /// <summary>The choice at a full siphon.</summary>
    public enum SiegeChoice
    {
        Claim = 0,
        Shatter = 1
    }

    /// <summary>What one siphon step did.</summary>
    public enum SiphonResult
    {
        /// <summary>Refused: not open, not in the ring, already full or a bad step.</summary>
        None = 0,
        /// <summary>The siphon moved on.</summary>
        Progress = 1,
        /// <summary>The siphon just filled (a repeat siphon: no new echo).</summary>
        Completed = 2,
        /// <summary>The siphon just filled for the first time at this keep: the Strain echo and the guaranteed gun are due.</summary>
        CompletedFirst = 3
    }

    /// <summary>Something the war book's clock did that the game shows the player.</summary>
    public enum WarEventKind
    {
        /// <summary>The player stayed away long enough: the keep's ward stands again (a siege costs nothing).</summary>
        WardReturned = 0,
        /// <summary>The syndicate's counterattack on a claimed keep is announced (at least two in-game hours ahead).</summary>
        AttackAnnounced = 1,
        /// <summary>A due attack waits (story mission, another siege, or the aftershock ward).</summary>
        AttackPostponed = 2,
        /// <summary>The player is at the keep: the counterattack is fought there now.</summary>
        AttackStarted = 3,
        /// <summary>The player held the keep through the counterattack.</summary>
        AttackHeld = 4,
        /// <summary>The counterattack was lost or the player stayed away: at most a quarter of the stored tribute is gone.</summary>
        AttackLost = 5,
        /// <summary>A shattered keep's ruins are being rebuilt.</summary>
        RebuildStarted = 6,
        /// <summary>A shattered keep stands again with its ward up (one level higher).</summary>
        Rebuilt = 7,
        /// <summary>A claimed keep's tribute reached its cap.</summary>
        TributeFull = 8
    }

    /// <summary>One clock event: what happened, where, and for a lost attack how many tribute days went.</summary>
    public struct WarEvent
    {
        public WarEventKind Kind;
        public string KeepId;
        public float TributeDaysLost;

        public WarEvent(WarEventKind kind, string keepId, float lost)
        {
            Kind = kind;
            KeepId = keepId;
            TributeDaysLost = lost;
        }
    }

    /// <summary>Names of the families, their marks and their gun elements. Pure, tested offline.</summary>
    public static class WarFamilies
    {
        public static bool TryParse(string text, out WarFamily family)
        {
            family = WarFamily.Ember;
            if (string.IsNullOrEmpty(text)) return false;
            foreach (WarFamily f in (WarFamily[])Enum.GetValues(typeof(WarFamily)))
                if (string.Equals(f.ToString(), text, StringComparison.Ordinal)) { family = f; return true; }
            return false;
        }

        /// <summary>The Resonance mark a family's power leaves.</summary>
        public static string MarkName(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return "Kindled";
                case WarFamily.Storm: return "Stormlit";
                case WarFamily.Void: return "Unmoored";
                default: return "Glassbound";
            }
        }

        /// <summary>The gun element that matches a family.</summary>
        public static string ElementName(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return "Ember";
                case WarFamily.Storm: return "Volt";
                case WarFamily.Void: return "Void";
                default: return "Frost";
            }
        }
    }
}
