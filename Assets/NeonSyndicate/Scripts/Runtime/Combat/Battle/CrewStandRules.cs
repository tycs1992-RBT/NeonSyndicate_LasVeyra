using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// How a crew holds out against the hands, free of the engine. While several of them stand they cover each other: a plain blow
    /// is worth less on each one, and more again with everyone who falls. An answer (a counter, a won clash, a bolt thrown back, a
    /// broken plate) always keeps its full worth, so answering is the quick way through a crew.
    /// </summary>
    public static class CrewStandRules
    {
        /// <summary>What each further fighter on his feet adds to the cover, and how many of them count.</summary>
        public const float PerFriend = 0.22f;
        public const int MostFriends = 4;
        /// <summary>Fighters further from the player than this cover nobody.</summary>
        public const float Near = 26f;
        /// <summary>The linked giant hand takes a hanging ordinary enemy who does not sway yet: this share of his full health.</summary>
        public const float LinkedHand = 0.6f;

        /// <summary>The share of a plain blow that goes through while so many of the crew stand (1 = he is alone).</summary>
        public static float Worth(int standing)
        {
            return 1f / (1f + PerFriend * Mathf.Clamp(standing - 1, 0, MostFriends));
        }
    }
}
