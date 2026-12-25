namespace NeonSyndicate
{
    /// <summary>
    /// The words of the ten hand moves, free of the engine: the MOVES page, the list at the Proving Ring and its practice all
    /// read them here, so they can never tell different things. Buttons are plain names; the pad text is shown with the signs of
    /// the connected controller.
    /// </summary>
    public static class HandMoveWords
    {
        /// <summary>The two groups on the MOVES page.</summary>
        public const string Group = "Hand moves", FamilyGroup = "Four families, four pairs of hands";

        /// <summary>The ids in the move book, in the order of HandMove.</summary>
        public static readonly string[] Ids =
        {
            "hands.fists", "hands.palm", "hands.charged", "hands.pound", "hands.slam", "hands.dash", "hands.volley", "hands.clap", "hands.beam", "hands.giant"
        };

        public static readonly string[] Names =
        {
            "Crystal Fists", "Palm Blast", "Charged Fist", "Ground Pound", "Uppercut and Slam", "Dash Punch", "Shard Volley", "Crystal Clap", "Twin Beam", "Giant Hand"
        };

        public static readonly string[] Keys =
        {
            "Left mouse, again and again", "Hold right mouse, tap left mouse", "Hold left mouse, let go", "In the air: hold left mouse", "Left mouse twice, hold it, hold it again",
            "Sprint or dodge, then left mouse", "Hold right mouse, tap R", "Tap R", "Hold right mouse, then hold left mouse", "E when an enemy sways"
        };

        public static readonly string[] Pads =
        {
            "RB, again and again", "Hold LT, tap RB", "Hold RT, let go", "In the air: RT", "RB, RB, RT, then RT again",
            "Sprint or dodge, then RB", "Hold LT, tap X", "Tap X", "Hold LT, then hold RB", "Y when an enemy sways"
        };

        /// <summary>What a move does in every family.</summary>
        public static readonly string[] Says =
        {
            "Right, left, right: every hit bursts with crystal. The last one flashes the weapon of your style.",
            "An open palm of light flies from your hand.",
            "The fist gathers light. The longer you hold it, the further its shockwave runs.",
            "You come down fist first, and crystal rises all around you.",
            "The uppercut lifts them. Hold again at once: the slam drives them into the ground.",
            "You fly at them fist first.",
            "Five spread fingers, five shards each. Every finger finds its own enemy.",
            "Your hands meet and a wave runs through the crowd. It sets off marks and changes your pair of gauntlets.",
            "A beam from both palms, as long as the crystal bar lasts.",
            "A crystal hand grabs the swaying enemy and throws him where you look. Whoever he hits falls too."
        };

        /// <summary>What each family makes of a move: Ember, Storm, Void, Glass.</summary>
        private static readonly string[,] ByFamily =
        {
            { "Every hit sets them on fire.", "Every hit jumps on to the next enemy.", "A fist pushes: every hit drives them back.", "Every hit throws splinters at those behind." },
            { "A burst of fire that keeps burning.", "Lightning that jumps on to two more.", "An open hand pulls: they come to you.", "A pane of glass stays where it stops and blocks for a moment." },
            { "An eruption runs along the ground.", "The shock jumps from one to the next.", "One great push clears the way.", "It pins everybody in its way." },
            { "Fire breaks out of the ground.", "Lightning strikes all around you.", "The ground drags them in.", "A ring of blades throws splinters." },
            { "A pillar of fire lifts them.", "A fork of lightning lifts them.", "Dark slabs lift them.", "Spikes of glass lift them." },
            { "Fire burns behind you.", "The hit jumps on to two more.", "It throws them out of your way.", "Splinters fly on behind them." },
            { "Coals that stick, then blow up together.", "The lightning of each finger jumps on.", "Every shard pulls a little.", "Needles that pin them to the spot." },
            { "A wall of fire.", "A ring of lightning that jumps on.", "The wave drags them to you.", "A fan of panes that cuts." },
            { "A stream of fire that gets wider.", "Lightning that runs on to three more.", "A dark ball that drags them in and bursts.", "A ray that splits behind the first enemy." },
            { "The hand burns him.", "Lightning strikes four more when it lets go.", "A dark hand, heavy as stone.", "A hand of glass that leaves him pinned." }
        };

        public static readonly string[] FamilyIds = { "hands.ember", "hands.storm", "hands.void", "hands.glass" };
        public static readonly string[] FamilyNames = { "Ember hands", "Storm hands", "Void hands", "Glass hands" };

        /// <summary>What a pair of hands of each family is like, in one line.</summary>
        public static readonly string[] FamilySays =
        {
            "Burning fists, eruptions, a stream of fire from the palms. Whatever they touch keeps burning.",
            "Lightning from the fingertips. It jumps from one enemy to the next.",
            "An open hand pulls, a fist pushes. The beam is a dark ball that drags them in.",
            "Panes from the palms block and cut. Needles pin, splinters fly on to those behind."
        };

        /// <summary>What this family makes of this move.</summary>
        public static string Family(HandMove m, WarFamily f)
        {
            int i = (int)m, k = (int)f;
            return i < 0 || i >= HandMoveRules.Moves || k < 0 || k > 3 ? "" : ByFamily[i, k];
        }
    }
}
