using System;
using System.Collections.Generic;

namespace NeonSyndicate
{
    /// <summary>
    /// What a save remembers of the fight over the streets. It sits inside FactionSave. The lists run side by side, one entry
    /// per land, matched by id, so lands may be added later. Only append fields; an old save starts with fresh streets.
    /// </summary>
    [Serializable]
    public sealed class TurfSave
    {
        /// <summary>Lands by id; every list below has one entry for each.</summary>
        public List<string> Ids = new List<string>();
        /// <summary>Who holds it: a Gangs id, 8 for the player, -1 for nobody.</summary>
        public List<int> Owners = new List<int>();
        /// <summary>Strength, 0 to 100.</summary>
        public List<float> Strengths = new List<float>();
        /// <summary>TurfPhase as a number.</summary>
        public List<int> Phases = new List<int>();
        /// <summary>The syndicate that is coming, or -1.</summary>
        public List<int> Pushers = new List<int>();
        /// <summary>Hours left of the warning or the push.</summary>
        public List<float> Left = new List<float>();
        /// <summary>How hard the push hits.</summary>
        public List<float> Forces = new List<float>();
        /// <summary>Hours of peace left.</summary>
        public List<float> Rests = new List<float>();
        /// <summary>Money that waits for the player.</summary>
        public float Pot;
        /// <summary>Hours until the next push, and until the player's land may be pushed again.</summary>
        public float Wait = 1.5f, Peace;
        /// <summary>Counts the pushes, so every one has its own dice.</summary>
        public int Serial;
        /// <summary>The newest lines first, with the in-game hour of each.</summary>
        public List<string> News = new List<string>();
        /// <summary>In-game hours of the news lines.</summary>
        public List<float> NewsHours = new List<float>();
        /// <summary>Lands the player ever took.</summary>
        public int Won;
    }
}
