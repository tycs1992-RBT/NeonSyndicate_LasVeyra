using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Which tailored pieces Malik wears for the gear he has on (pure, no engine calls): the nine named sets, cut into four
    /// parts for the four gear slots that show, and his own clothes in the same parts for the slots without a set.
    /// </summary>
    public static class LookGearRules
    {
        /// <summary>The file names of the sets, in the order of GearSystem.SetNames (saves store that index).</summary>
        public static readonly string[] Keys = { "revenant", "frostline", "rift", "longsight", "stoneward", "gearwright", "resonant", "alley", "vanta" };

        /// <summary>The four parts, in the order of the first four gear slots (visor, shell, gauntlets, striders).</summary>
        public static readonly string[] Parts = { "helm", "shell", "hands", "legs" };

        /// <summary>The outfit file of one part, or null when nothing is worn there (no visor, or no set piece at all).</summary>
        public static string File(int part, int[] sets)
        {
            if (sets == null || part < 0 || part >= Parts.Length || sets.Length < Parts.Length) return null;
            if (Known(sets[part])) return "malik_" + Keys[sets[part]] + "_" + Parts[part];
            if (part == 0 || !Any(sets)) return null;
            // His own coat has wide sleeves; under the bracers of a set it wears close ones.
            return "malik_" + (part == 1 && Known(sets[2]) ? "slim" : "base") + "_" + Parts[part];
        }

        /// <summary>True when at least one of the four slots carries a piece of a named set.</summary>
        public static bool Any(int[] sets)
        {
            for (int i = 0; sets != null && i < sets.Length && i < Parts.Length; i++) if (Known(sets[i])) return true;
            return false;
        }

        public static bool Known(int set) { return set >= 0 && set < Keys.Length; }

        /// <summary>The light in the cracks and stones of each set, in the order of Keys.</summary>
        private static readonly string[] Lights = { "ff1fb4", "27b4ff", "8a4dff", "2a9dff", "ff8a14", "ff8210", "0fdccb", "ffb45a", "6a3cff" };

        /// <summary>The light of a set as a picture colour. Unknown sets give plain grey.</summary>
        public static Color Light(int set)
        {
            string cloth;
            Color colour;
            Split(Known(set) ? "glow#" + Lights[set] : "", out cloth, out colour);
            return colour;
        }

        /// <summary>
        /// How big the crystals of a rarity grow on a slot, 1 = as on plain gear. They would bury the plates of a named set, so
        /// there they stay away up to Epic and stay small on Legendary and Mythic pieces.
        /// </summary>
        public static float Growth(int set, int rarity) { return !Known(set) ? 1f : rarity < 4 ? 0f : rarity == 4 ? 0.45f : 0.65f; }

        /// <summary>
        /// Reads a slot name such as "leather2#33271f": the kind of cloth before the sign, the picture colour behind it. A name
        /// without a colour (his own clothes) gives false.
        /// </summary>
        public static bool Split(string slot, out string cloth, out Color colour)
        {
            cloth = slot ?? "";
            colour = new Color(0.4f, 0.4f, 0.4f, 1f);
            int at = cloth.IndexOf('#');
            if (at < 0) return false;
            string hex = cloth.Substring(at + 1);
            cloth = cloth.Substring(0, at);
            int r, g, b;
            if (hex.Length != 6 || !Two(hex, 0, out r) || !Two(hex, 2, out g) || !Two(hex, 4, out b)) return false;
            colour = new Color(r / 255f, g / 255f, b / 255f, 1f);
            return true;
        }

        private static bool Two(string hex, int at, out int value)
        {
            int a = Digit(hex[at]), b = Digit(hex[at + 1]);
            value = a * 16 + b;
            return a >= 0 && b >= 0;
        }

        private static int Digit(char c)
        {
            if (c >= '0' && c <= '9') return c - '0';
            char low = char.ToLowerInvariant(c);
            return low >= 'a' && low <= 'f' ? low - 'a' + 10 : -1;
        }
    }
}
