using System.Collections.Generic;

namespace NeonSyndicate
{
    /// <summary>
    /// Which world events may happen inside the protected starter court. Attacks stay out of it (AmbientEncounterRules);
    /// a talk, some lamps to light or a lost bag to catch are welcome there. Pure rules, no state.
    /// </summary>
    public static class PeacefulEvents
    {
        /// <summary>True when the event brings no creature, no crew and no fight with it.</summary>
        public static bool Allows(EventTemplate t)
        {
            if (t == null || t.ManualOnly) return false;
            if (t.Kind != "Talk" && t.Kind != "Relight" && t.Kind != "Pickup") return false;
            return Empty(t.Species) && Empty(t.Species2) && Empty(t.FactionA) && Empty(t.FactionB) && t.Guards <= 0;
        }

        /// <summary>Adds the id of every event that is not peaceful to the list of blocked ids, so the picker passes them over.</summary>
        public static void BlockOthers(IList<EventTemplate> templates, ICollection<string> blocked)
        {
            if (templates == null || blocked == null) return;
            for (int i = 0; i < templates.Count; i++)
                if (templates[i] != null && !Allows(templates[i]) && !blocked.Contains(templates[i].Id)) blocked.Add(templates[i].Id);
        }

        private static bool Empty(string s)
        {
            return string.IsNullOrEmpty(s);
        }
    }
}
