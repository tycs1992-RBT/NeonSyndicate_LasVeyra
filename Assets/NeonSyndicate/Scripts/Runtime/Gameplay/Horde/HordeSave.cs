using System;
using System.Collections.Generic;

namespace NeonSyndicate
{
    /// <summary>
    /// One loot gauntlet in the save: the shell of one form. Everything else about it (name, worth, look) is worked out from
    /// these numbers by LootGauntletRules. Append fields only.
    /// </summary>
    [Serializable]
    public sealed class LootGauntletSave
    {
        public int Uid;
        public int Seed;
        /// <summary>An ArmKind number, a Rarity number, and the level it dropped at.</summary>
        public int Form;
        public int Rarity;
        public int Level = 1;
        /// <summary>Numbers of its traits (LootGauntletRules.Traits).</summary>
        public List<int> Traits = new List<int>();
        /// <summary>-1 for an ordinary shell, else the number of the named one (the same as its form).</summary>
        public int Named = -1;
        public bool Favorite;
        /// <summary>False until he looked at it on the page.</summary>
        public bool Seen;
    }

    /// <summary>One breach on the map.</summary>
    [Serializable]
    public sealed class HordeMarkSave
    {
        public float X, Y, Z;
        /// <summary>A WarFamily number, the tier 1 to 5, a HordeRegion number and the in-game day it opened.</summary>
        public int Family;
        public int Tier = 1;
        public int Region;
        public int Day;
    }

    /// <summary>What the breaches remember (CrystalWarSave.Horde). Append fields only.</summary>
    [Serializable]
    public sealed class HordeSave
    {
        /// <summary>Breaches closed at each tier, and one bit for each tier whose first win was paid.</summary>
        public int[] WinsByTier = new int[HordeRules.Tiers];
        public int FirstWins;
        public int BestStreak;
        public int Kills;
        /// <summary>The best wave of the endless breach in the Proving Ring.</summary>
        public int EndlessBest;
        /// <summary>Counts the marks opened so far (keeps the seeds unique) and the marks that stand now.</summary>
        public int MarkSerial;
        public List<HordeMarkSave> Marks = new List<HordeMarkSave>();
        /// <summary>The number of the last breach in each region, so every region gets its turn.</summary>
        public int[] LastIn = new int[HordeRules.Regions];
        /// <summary>Bits of the lessons already shown.</summary>
        public int Taught;

        /// <summary>A copy with every list at its right length and every number in its range; a missing block gives a fresh one.</summary>
        public static HordeSave Fixed(HordeSave from)
        {
            HordeSave s = new HordeSave();
            if (from == null) return s;
            for (int i = 0; from.WinsByTier != null && i < Math.Min(s.WinsByTier.Length, from.WinsByTier.Length); i++) s.WinsByTier[i] = Math.Max(0, from.WinsByTier[i]);
            s.FirstWins = from.FirstWins & 0x1f;
            s.BestStreak = Math.Max(0, from.BestStreak);
            s.Kills = Math.Max(0, from.Kills);
            s.EndlessBest = Math.Max(0, from.EndlessBest);
            s.MarkSerial = Math.Max(0, from.MarkSerial);
            for (int i = 0; from.Marks != null && i < from.Marks.Count && s.Marks.Count < HordeRules.MostMarks; i++)
            {
                HordeMarkSave m = from.Marks[i];
                if (m == null || float.IsNaN(m.X) || float.IsNaN(m.Y) || float.IsNaN(m.Z)) continue;
                s.Marks.Add(new HordeMarkSave
                {
                    X = m.X, Y = m.Y, Z = m.Z, Day = m.Day,
                    Family = Math.Max(0, Math.Min(3, m.Family)),
                    Tier = Math.Max(1, Math.Min(HordeRules.Tiers, m.Tier)),
                    Region = Math.Max(0, Math.Min(HordeRules.Regions - 1, m.Region))
                });
            }
            for (int i = 0; from.LastIn != null && i < Math.Min(s.LastIn.Length, from.LastIn.Length); i++) s.LastIn[i] = Math.Max(0, from.LastIn[i]);
            s.Taught = from.Taught;
            return s;
        }
    }
}
