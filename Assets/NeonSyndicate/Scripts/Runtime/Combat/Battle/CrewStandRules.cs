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
        public const float PerFriend = 0.55f;
        public const int MostFriends = 4;
        /// <summary>Fighters further from the player than this cover nobody.</summary>
        public const float Near = 26f;
        /// <summary>The linked giant hand takes a hanging ordinary enemy who does not sway yet: this share of his full health.</summary>
        public const float LinkedHand = 0.6f;

        /// <summary>From so many standing on, one caster may throw at him although somebody else presses him close; his turn runs out after so many seconds.</summary>
        public const int FarFrom = 3;
        public const float FarSeconds = 4.5f;

        /// <summary>True when the crew is big enough for a far turn beside the near one.</summary>
        public static bool FarTurn(int standing) { return standing >= FarFrom; }

        /// <summary>The share of a plain blow that goes through while so many of the crew stand (1 = he is alone).</summary>
        public static float Worth(int standing)
        {
            return 1f / (1f + PerFriend * Mathf.Clamp(standing - 1, 0, MostFriends));
        }

        /// <summary>The share of a plain blow's push that reaches his balance: friends steady him too, but less than they cover him.</summary>
        public static float Balance(float worth) { return Mathf.Sqrt(Mathf.Clamp01(worth)); }
    }
}
