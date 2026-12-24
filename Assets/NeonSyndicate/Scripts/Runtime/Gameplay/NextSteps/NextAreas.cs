using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The whole game in 21 areas: what each one is called, which pause page tells more about it, which card introduces it
    /// to a new player, and how many of the 100 points of the total it is worth. Engine-free, tested offline.
    /// </summary>
    public static class NextAreas
    {
        public const int Count = 21;

        /// <summary>A fair goal where the full number would ask too much: ten of the 23 lands, twenty contracts, half of the 90 skills.</summary>
        public const int LandsGoal = 10, ContractsGoal = 20, SkillsGoal = 45;

        private sealed class Row
        {
            public readonly string Name, Page, Gate;
            public readonly int Weight;

            public Row(string name, string page, string gate, int weight)
            {
                Name = name;
                Page = page;
                Gate = gate;
                Weight = weight;
            }
        }

        private static readonly Row[] Rows =
        {
            new Row("The story", "BRIEF", "", 20),
            new Row("The city below", "JOURNAL", "underheart", 10),
            new Row("Quests", "JOURNAL", "quests", 10),
            new Row("Contracts", "JOURNAL", "contracts", 3),
            new Row("Crystal keeps", "WAR", "keeps", 11),
            new Row("Your home", "WAR", "home", 6),
            new Row("Streets", "FACTIONS", "streets", 5),
            new Row("Crystal relays", "TERRITORIES", "relays", 3),
            new Row("Companions", "BONDS", "companions", 4),
            new Row("Powers", "SKILLS", "", 5),
            new Row("Guns and gear", "ARSENAL", "", 3),
            new Row("Your rides", "", "", 2),
            new Row("The outer lands", "EXPLORE", "wilds", 5),
            new Row("Ground shrines", "DISCOVERY", "wilds", 2),
            new Row("Lit doors", "", "wilds", 2),
            new Row("Chests and satchels", "", "wilds", 2),
            new Row("Races and rampages", "", "", 2),
            new Row("Street events", "", "events", 1),
            new Row("Creatures", "BESTIARY", "wilds", 1),
            new Row("Hidden finds", "STATS", "", 2),
            new Row("Businesses", "", "streets", 1)
        };

        private static Row At(NextArea a) { return Rows[Mathf.Clamp((int)a, 0, Count - 1)]; }

        /// <summary>The name on the page.</summary>
        public static string Name(NextArea a) { return At(a).Name; }

        /// <summary>The pause page that tells more about it, or "".</summary>
        public static string Page(NextArea a) { return At(a).Page; }

        /// <summary>The card that introduces it to a new player (a key of NewPlayerGateRules), or "" when it is open from the start.</summary>
        public static string Gate(NextArea a) { return At(a).Gate; }

        /// <summary>How much it counts in the total.</summary>
        public static int Weight(NextArea a) { return At(a).Weight; }

        /// <summary>How much of an area is done, 0 to 1. An area without a number gives 0.</summary>
        public static float Share(int done, int total)
        {
            return total <= 0 ? 0f : Mathf.Clamp01(done / (float)total);
        }

        /// <summary>
        /// How much of the whole game is done, 0 to 100. Areas that are not there now (the story in Free Roam) are left out.
        /// 100 comes only when everything is really done, and the first small thing already gives 1.
        /// </summary>
        public static int Percent(NextFacts f)
        {
            if (f == null) return 0;
            float sum = 0f, all = 0f;
            bool whole = true, any = false;
            for (int i = 0; i < Count; i++)
            {
                if (f.Total[i] <= 0) continue;
                sum += Rows[i].Weight * Share(f.Done[i], f.Total[i]);
                all += Rows[i].Weight;
                whole &= f.Done[i] >= f.Total[i];
                any |= f.Done[i] > 0;
            }
            if (all <= 0f) return 0;
            if (whole) return 100;
            return Mathf.Clamp(Mathf.FloorToInt(sum / all * 100f), any ? 1 : 0, 99);
        }

        /// <summary>The number beside a bar: "3 of 8", "all 8", or "" when the area is not counted.</summary>
        public static string Count01(int done, int total)
        {
            if (total <= 0) return "";
            return done >= total ? "all " + total : Math.Max(0, done) + " of " + total;
        }
    }
}
