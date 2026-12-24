using System;
using System.Collections.Generic;

namespace NeonSyndicate
{
    /// <summary>
    /// The pause menu in six groups (engine-free, tested offline). One table says which page stands in which group and in
    /// which order. A page the table does not know still gets a place behind the known ones: by a word in its name, else
    /// WORLD for pages of the game (order below 100) and SYSTEM for the rest. So no page can disappear.
    /// </summary>
    public static class MenuGroups
    {
        public const int Count = 6;
        public const int Now = 0;
        public const int Malik = 1;
        public const int Weapons = 2;
        public const int World = 3;
        public const int Bonds = 4;
        public const int Machine = 5;

        /// <summary>Rank of the first page that is not in the table (known pages come first inside a group).</summary>
        public const int UnknownRank = 100;

        private static readonly string[] Names = { "NOW", "MALIK", "WEAPONS", "WORLD", "BONDS", "SYSTEM" };

        private static readonly string[][] Table =
        {
            new[] { "MAP", "NEXT", "BRIEF", "JOURNAL", "PLACES" },
            new[] { "GEAR", "GAUNTLETS", "SKILLS", "BUILD", "MOVES", "STATS" },
            new[] { "ARSENAL", "CRYSTALS", "GADGETS", "FUSIONS", "COMBAT", "RESONANCE" },
            new[] { "WAR", "FACTIONS", "TERRITORIES", "STRONGHOLDS", "EXPLORE", "DISCOVERY", "FIELDWORK" },
            new[] { "BONDS", "BESTIARY", "TAMING", "GARAGE" },
            new[] { "SAVE / LOAD", "SETTINGS", "CONTROLS", "ACCESS", "CREDITS", "STATUS", "WORLD" }
        };

        /// <summary>Words that place a page the table does not know (the start of a word in its title).</summary>
        private static readonly string[][] Hints =
        {
            new[] { "QUEST", "MISSION", "STORY" },
            new[] { "MALIK", "OUTFIT", "TALENT" },
            new[] { "GUN", "WEAPON", "AMMO", "BLADE" },
            new[] { "GUILD", "DISTRICT", "REGION" },
            new[] { "PET", "BOND", "TAM", "CREATURE", "GARAGE", "VEHICLE" },
            new[] { "SAVE", "SETTING", "HELP", "CREDIT", "DEBUG" }
        };

        /// <summary>The name on the button of a group.</summary>
        public static string Name(int group)
        {
            return group >= 0 && group < Count ? Names[group] : "";
        }

        /// <summary>The titles the table puts into a group, in order (for tests and the debug lines).</summary>
        public static IList<string> Known(int group)
        {
            return group >= 0 && group < Count ? Array.AsReadOnly(Table[group]) : Array.AsReadOnly(new string[0]);
        }

        /// <summary>The group of a page, and its rank inside the group. Every title gets both.</summary>
        public static int Place(string title, int order, out int rank)
        {
            string t = (title ?? "").Trim();
            for (int g = 0; g < Count; g++)
                for (int i = 0; i < Table[g].Length; i++)
                    if (string.Equals(Table[g][i], t, StringComparison.OrdinalIgnoreCase)) { rank = i; return g; }
            rank = UnknownRank;
            string[] words = t.Split(new[] { ' ', '/', '-', ':' }, StringSplitOptions.RemoveEmptyEntries);
            for (int g = 0; g < Count; g++)
                for (int h = 0; h < Hints[g].Length; h++)
                    for (int w = 0; w < words.Length; w++)
                        if (words[w].StartsWith(Hints[g][h], StringComparison.OrdinalIgnoreCase)) return g;
            return order < 100 ? World : Machine;
        }

        /// <summary>The next tab (dir 1) or the one before (dir -1) inside the group of the current tab, around the end.
        /// groupOf holds the group of every tab. Returns the current tab when it is alone.</summary>
        public static int Step(IList<int> groupOf, int current, int dir)
        {
            if (groupOf == null || current < 0 || current >= groupOf.Count || dir == 0) return current;
            int n = groupOf.Count, g = groupOf[current], step = dir > 0 ? 1 : n - 1;
            for (int k = 1, i = (current + step) % n; k <= n; k++, i = (i + step) % n)
                if (groupOf[i] == g) return i;
            return current;
        }

        /// <summary>The next group (dir 1) or the one before (dir -1) that has at least one tab, around the end.</summary>
        public static int StepGroup(IList<int> groupOf, int group, int dir)
        {
            if (groupOf == null || dir == 0) return group;
            int step = dir > 0 ? 1 : Count - 1;
            for (int k = 1, g = (group + step) % Count; k <= Count; k++, g = (g + step) % Count)
                if (First(groupOf, g) >= 0) return g;
            return group;
        }

        /// <summary>The first tab of a group, or -1 when the group has none now.</summary>
        public static int First(IList<int> groupOf, int group)
        {
            if (groupOf != null) for (int i = 0; i < groupOf.Count; i++) if (groupOf[i] == group) return i;
            return -1;
        }
    }
}
