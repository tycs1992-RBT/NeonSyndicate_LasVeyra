using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The plain rules of the quest walk (no engine calls, so tests can run them): which quests are wanted, how long each
    /// kind of step may take, how fast the clock may run in it and which answer a question gets.
    /// </summary>
    public static class QuestWalkRules
    {
        /// <summary>Real seconds a step gets on top of the time it needs by itself.</summary>
        public const float Grace = 25f;

        /// <summary>Every step type the walk knows how to bring to its end.</summary>
        public static readonly string[] Types =
        {
            "GoTo", "Talk", "Interact", "Kill", "Boss", "Collect", "Survive", "Defend", "Escort", "Hunt", "CloseRift", "Scan",
            "Shift", "Wait", "Spawn", "Ally", "Prop", "SetTime", "SetWeather", "Give", "GiveGun", "AddRep", "Message",
            "Cinematic", "Choice", "Venue", "Build", "Claim", "Equip", "Rescue", "BondRank", "Care", "Assist", "Fuse", "Course",
            "Park", "Skirmish", "UBoss", "Mechanism", "Shortcut", "Decide", "Branch", "Conduit", "Flag", "Attune", "Courier",
            "CityEvent"
        };

        /// <summary>True when the walk has a way through this kind of step.</summary>
        public static bool Known(string type) { return Array.IndexOf(Types, type) >= 0; }

        /// <summary>
        /// Is this id asked for? An empty filter takes all, one word takes every id that contains it, a comma separated list
        /// takes exactly the ids in it.
        /// </summary>
        public static bool Wanted(string id, string filter)
        {
            if (string.IsNullOrEmpty(id)) return false;
            if (string.IsNullOrEmpty(filter) || filter.Trim().Length == 0) return true;
            if (filter.IndexOf(',') < 0) return id.IndexOf(filter.Trim(), StringComparison.OrdinalIgnoreCase) >= 0;
            foreach (string part in filter.Split(','))
                if (string.Equals(part.Trim(), id, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        /// <summary>
        /// Game seconds a step needs even when everything in it is done at once: its own timer, the pauses between its waves,
        /// the entrance of a boss.
        /// </summary>
        public static float OwnSeconds(QuestStep s)
        {
            if (s == null) return 1f;
            int waves = s.Waves > 0 ? s.Waves : QuestDefaults.Waves;
            switch (s.Type)
            {
                case "Survive": return Mathf.Max(5f, s.Seconds);
                case "Defend": return waves * ((s.Seconds > 0f ? s.Seconds : 5f) + 6f);
                case "Wait": return Mathf.Max(0.1f, s.Seconds);
                case "Assist": return s.Seconds > 0f ? s.Seconds : 8f;
                case "Attune": return 8f;
                case "Courier": return (s.Seconds > 0f ? s.Seconds : 3f) + 10f;
                case "Cinematic": return (s.Seconds > 0f ? s.Seconds : QuestDefaults.CinematicSeconds) + 2f;
                case "Scan": return (s.Seconds > 0f ? s.Seconds : QuestDefaults.ScanSeconds) + 4f;
                case "Kill": return 4f + Mathf.Max(1, s.Count) * 0.8f;
                case "CloseRift": return 2f + Mathf.Max(1, s.Count) * 1.5f;
                case "Boss": return 12f;
                case "UBoss": return 15f;
                case "Skirmish": return 20f;
                case "Mechanism": return 10f;
                case "Escort": return 25f;
                case "Hunt": return 10f + (s.Clues > 0 ? s.Clues : QuestDefaults.Clues);
                case "Rescue": return 40f;
                case "Venue": return 12f;
                case "Fuse": return 12f;
                case "Course": return 25f;
                case "Equip": return 10f;
                case "CityEvent": return 90f;
                default: return 3f;
            }
        }

        /// <summary>How fast the game clock may run in this kind of step (1 is normal). Only steps that wait run faster.</summary>
        public static float Speed(string type)
        {
            switch (type)
            {
                case "Survive":
                case "Defend":
                case "Wait":
                case "Assist":
                case "Cinematic": return 4f;
                case "Venue":
                case "Escort":
                case "Skirmish":
                case "UBoss":
                case "Boss":
                case "CityEvent":
                case "Courier": return 2f;
                default: return 1f;
            }
        }

        /// <summary>Real seconds before a step counts as stuck.</summary>
        public static float Limit(QuestStep s)
        {
            return OwnSeconds(s) / Speed(s != null ? s.Type : "") + Grace;
        }

        /// <summary>
        /// The answer for a question: the wanted one first, then the next one each time the same question comes back, so a way
        /// that leads in a circle is left again.
        /// </summary>
        public static int Pick(int wanted, int asked, int count)
        {
            if (count <= 1) return 0;
            int first = Mathf.Clamp(wanted, 0, count - 1);
            return (first + Mathf.Max(0, asked)) % count;
        }

        /// <summary>The right answer on the card of a room station (what the written guide beside it says).</summary>
        public static int VenueAnswer(string action)
        {
            return action == "calibrate" || action == "tune_frequency" ? 1 : 0;
        }
    }
}
