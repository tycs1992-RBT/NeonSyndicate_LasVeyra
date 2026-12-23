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
    /// The full Resonator: its core has five levels, and the level decides how many Strains act at once (2, 2, 3, 3, 4
    /// sockets). The levels that bring no socket make the Strains stronger instead. The prices are paid with what claimed
    /// keeps send as tribute, a little later in the war each time. Engine-free and tested offline.
    /// </summary>
    public static class ResonatorRules
    {
        /// <summary>The highest core level.</summary>
        public const int MaxCore = 5;
        /// <summary>The most sockets the Resonator ever has (the WAR page always shows this many).</summary>
        public const int MaxSockets = 4;
        private static readonly int[] SocketsAt = { 2, 2, 3, 3, 4 };
        private static readonly float[] StrengthAt = { 1f, 1.15f, 1.15f, 1.3f, 1.3f };
        private static readonly CoreCost[] Costs =
        {
            new CoreCost(1500, "ember_crystal", 4, "regulator_cog", 2),
            new CoreCost(3500, "regulator_cog", 4, "void_thread", 3),
            new CoreCost(7000, "void_thread", 4, "mirror_glass", 3, "ember_crystal", 6),
            new CoreCost(12000, "mirror_glass", 4, "shade_essence", 6, "basilisk_scale", 4)
        };

        /// <summary>A saved or requested level kept inside 1 to 5.</summary>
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
            if (SocketsFor(now + 1) > SocketsFor(now)) return SocketsFor(now + 1) == 3 ? "A third socket." : "A fourth socket.";
            return "Strains hit and heal " + (int)Math.Round((StrengthFor(now + 1) - 1f) * 100f) + " percent harder.";
        }
    }
}
