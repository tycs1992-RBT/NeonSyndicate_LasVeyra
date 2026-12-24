using System;
using System.Collections.Generic;

namespace NeonSyndicate
{
    /// <summary>What raising the Resonator's core to one level costs: money and crafting materials (ids with counts).</summary>
    public sealed class CoreCost
    {
        /// <summary>Dollars.</summary>
        public int Money;
        /// <summary>Material ids with how many of each.</summary>
        public readonly List<KeyValuePair<string, int>> Materials = new List<KeyValuePair<string, int>>();

        /// <summary>Money first, then pairs of material id and count.</summary>
        public CoreCost(int money, params object[] idsAndCounts)
        {
            Money = money;
            for (int i = 0; i + 1 < idsAndCounts.Length; i += 2) Materials.Add(new KeyValuePair<string, int>((string)idsAndCounts[i], (int)idsAndCounts[i + 1]));
        }
    }

    /// <summary>
    /// The full Resonator, the core of both gauntlets: ten levels, and the level decides how many Strains act at once (2, 2,
    /// 3, 3, 4, 4, 5, 5, 5, 6 sockets). The levels that bring no socket give a small step instead. Levels 2 to 5 are paid
    /// with what claimed keeps send as tribute, levels 6 to 10 with crystals of all four families and one rare find.
    /// MarkPower, BondRate, AnswerWindow and PowerEnergy are plain numbers any part of the fight can read (level is
    /// HearthCore.Level()). Engine-free and tested offline.
    /// </summary>
    public static class ResonatorRules
    {
        /// <summary>The highest core level.</summary>
        public const int MaxCore = 10;
        /// <summary>The most sockets the Resonator ever has (the CRYSTALS page always shows this many).</summary>
        public const int MaxSockets = 6;
        // Levels 1 to 5 never change: saves were made with them.
        private static readonly int[] SocketsAt = { 2, 2, 3, 3, 4, 4, 5, 5, 5, 6 };
        private static readonly float[] StrengthAt = { 1f, 1.15f, 1.15f, 1.3f, 1.3f, 1.3f, 1.3f, 1.3f, 1.3f, 1.3f };
        private static readonly float[] MarkAt = { 1f, 1f, 1f, 1f, 1f, 1.1f, 1.1f, 1.1f, 1.1f, 1.2f };
        private static readonly float[] BondAt = { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1.2f, 1.2f, 1.2f };
        private static readonly float[] AnswerAt = { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1.15f, 1.15f };
        private static readonly float[] EnergyAt = { 0f, 0f, 0f, 0f, 0f, 0f, 15f, 15f, 15f, 30f };
        private static readonly CoreCost[] Costs =
        {
            new CoreCost(1500, "ember_crystal", 4, "regulator_cog", 2),
            new CoreCost(3500, "regulator_cog", 4, "void_thread", 3),
            new CoreCost(7000, "void_thread", 4, "mirror_glass", 3, "ember_crystal", 6),
            new CoreCost(12000, "mirror_glass", 4, "shade_essence", 6, "basilisk_scale", 4),
            Four(16000, 6, "golem_core", 2),
            Four(20000, 9, "rift_shard", 5),
            Four(25000, 12, "drake_plate", 3),
            Four(30000, 16, "glacier_shard", 3),
            Four(40000, 20, "titan_heart", 1)
        };

        /// <summary>A price in crystals of all four families and one rare find.</summary>
        private static CoreCost Four(int money, int each, string find, int count)
        {
            return new CoreCost(money, FamilyCrystals.Id(WarFamily.Ember), each, FamilyCrystals.Id(WarFamily.Storm), each,
                                FamilyCrystals.Id(WarFamily.Void), each, FamilyCrystals.Id(WarFamily.Glass), each, find, count);
        }

        /// <summary>A saved or requested level kept inside 1 to 10.</summary>
        public static int Clamp(int level)
        {
            return Math.Max(1, Math.Min(MaxCore, level));
        }

        /// <summary>Open sockets at a core level.</summary>
        public static int SocketsFor(int level)
        {
            return SocketsAt[Clamp(level) - 1];
        }

        /// <summary>How hard Strains hit and heal at a core level (1 is the plain strength).</summary>
        public static float StrengthFor(int level)
        {
            return StrengthAt[Clamp(level) - 1];
        }

        /// <summary>How hard a mark hits when it is set off (1 up to level 5, then 1.1 and at the top 1.2).</summary>
        public static float MarkPower(int level) { return MarkAt[Clamp(level) - 1]; }

        /// <summary>How fast the Bond bar fills (1 up to level 7, then 1.2).</summary>
        public static float BondRate(int level) { return BondAt[Clamp(level) - 1]; }

        /// <summary>How long the player has to answer an attack: a factor on every answer's time (1 up to level 8, then 1.15).</summary>
        public static float AnswerWindow(int level) { return AnswerAt[Clamp(level) - 1]; }

        /// <summary>Crystal energy the bar holds on top (0 up to level 6, then 15 and at the top 30).</summary>
        public static float PowerEnergy(int level) { return EnergyAt[Clamp(level) - 1]; }

        /// <summary>The core level that opens a socket (counted from 0).</summary>
        public static int LevelForSocket(int slot)
        {
            for (int level = 1; level <= MaxCore; level++) if (SocketsFor(level) > slot) return level;
            return MaxCore + 1;
        }

        /// <summary>The price of going from this level to the next one, or null at the top.</summary>
        public static CoreCost CostFrom(int level)
        {
            int at = Clamp(level) - 1;
            return at < Costs.Length ? Costs[at] : null;
        }

        /// <summary>What the next level gives, in a few plain words.</summary>
        public static string NextGives(int level)
        {
            int now = Clamp(level);
            if (now >= MaxCore) return "The core is complete.";
            switch (now + 1)
            {
                case 3: return "A third socket.";
                case 5: return "A fourth socket.";
                case 6: return "Marks you set off hit " + Percent(MarkPower(6)) + " percent harder.";
                case 7: return "A fifth socket and " + (int)PowerEnergy(7) + " more crystal energy.";
                case 8: return "The Bond bar fills " + Percent(BondRate(8)) + " percent faster.";
                case 9: return "You have " + Percent(AnswerWindow(9)) + " percent more time to answer an attack.";
                case 10: return "The sixth socket. Marks hit " + Percent(MarkPower(10)) + " percent harder.";
                default: return "Strains hit and heal " + Percent(StrengthFor(now + 1)) + " percent harder.";
            }
        }

        private static int Percent(float factor) { return (int)Math.Round((factor - 1f) * 100f); }
    }
}
