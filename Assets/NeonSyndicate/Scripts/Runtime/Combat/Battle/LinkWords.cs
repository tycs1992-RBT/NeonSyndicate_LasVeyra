namespace NeonSyndicate
{
    /// <summary>
    /// The words of the three links between hand moves, free of the engine: the MOVES page, the list at the Proving Ring and its
    /// practice read them here. In the order of LinkRules: giant hand, ground pound, dash punch.
    /// </summary>
    public static class LinkWords
    {
        /// <summary>The group on the MOVES page.</summary>
        public const string Group = "Links between hand moves";

        public static readonly string[] Ids = { "link.giant", "link.pound", "link.dash" };

        public static readonly string[] Names = { "Uppercut into Giant Hand", "Clap into Ground Pound", "Palm Blast into Dash Punch" };

        public static readonly string[] Keys = { "Uppercut, then E", "R, then hold left mouse", "Palm Blast, Shift, then left mouse" };

        public static readonly string[] Pads = { "Uppercut, then Y", "X, then RT", "Palm Blast, B, then RB" };

        /// <summary>What a link does.</summary>
        public static readonly string[] Says =
        {
            "Your uppercut sends him up. While he hangs in the air, the giant hand takes him out of the air and throws him.",
            "The clap leaves glowing seeds in the ground. A pound right after it lets them all burst: twice the reach.",
            "Whoever your palm pushed glows for a moment. Dodge or sprint and attack: you fly after him and hit twice as hard."
        };

        /// <summary>What the pet adds by itself, by the family of his hands: Ember, Storm, Void, Glass.</summary>
        private static readonly string[] PetSays =
        {
            "Ember: your pet lights the seeds.", "Storm: your pet's bolt strikes where he lands.", "Void: your pet holds the thrown one down.", "Glass: your pet's shards ride along."
        };

        /// <summary>The line of the pet for a link with hands of this family, or an empty one when it does not join there.</summary>
        public static string Pet(int link, WarFamily f)
        {
            int k = (int)f;
            return k < 0 || k > 3 || LinkRules.PetLink(f) != link ? "" : PetSays[k];
        }

        /// <summary>What a link does and which pets join it, for the MOVES page.</summary>
        public static string Whole(int link)
        {
            if (link < 0 || link >= LinkRules.Count) return "";
            string s = Says[link];
            for (int f = 0; f < 4; f++)
            {
                string pet = Pet(link, (WarFamily)f);
                if (pet.Length > 0) s += " " + pet;
            }
            return s;
        }
    }
}
