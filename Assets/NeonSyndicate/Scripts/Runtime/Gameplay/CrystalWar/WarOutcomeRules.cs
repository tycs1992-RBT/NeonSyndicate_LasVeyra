using System;

namespace NeonSyndicate
{
    /// <summary>
    /// What the choice at a full siphon gives and costs, beyond what the book decides (the book owns the states and the
    /// War Clock). Shatter: one large loot burst now (guns, money and the keep's material, more at higher keep levels), a
    /// large reputation loss with the keep's syndicate and a gain with its rival. Claim changes no reputation: its price
    /// is the counterattack. Engine-free, tested offline.
    /// </summary>
    public static class WarOutcomeRules
    {
        public const int ShatterRepLoss = 35;
        public const int ShatterRivalGain = 20;

        private static int Level(int level) { return Math.Max(1, Math.Min(SiegeBook.MaxLevel, level)); }

        /// <summary>Guns in a Shatter burst: two, three from keep level 3.</summary>
        public static int ShatterGuns(int level)
        {
            return Level(level) >= 3 ? 3 : 2;
        }

        /// <summary>Money in a Shatter burst: the keep's daily tribute times two plus its level.</summary>
        public static int ShatterMoney(int level, int tributeMoneyPerDay)
        {
            return Math.Max(0, tributeMoneyPerDay) * (2 + Level(level));
        }

        /// <summary>Pieces of the keep's material in a Shatter burst: its daily tribute times two plus its level.</summary>
        public static int ShatterMaterial(int level, int tributeMaterialPerDay)
        {
            return Math.Max(0, tributeMaterialPerDay) * (2 + Level(level));
        }
    }
}
