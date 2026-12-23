using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The numbers of a turf fight: how many come in how many waves, when help arrives, and who won. Engine-free, tested
    /// offline.
    /// </summary>
    public static class TurfFightRules
    {
        /// <summary>Real seconds between two turf fights, and before the first one of a session.</summary>
        public const float Gap = 360f, First = 100f;
        /// <summary>A fight never starts farther from the player than this, nor closer.</summary>
        public const float Far = 235f, Near = 75f;
        /// <summary>Seconds until help comes when nobody falls.</summary>
        public const float WaveEvery = 26f;
        /// <summary>Seconds the player has to turn on the winners and take the street himself.</summary>
        public const float ClaimSeconds = 9f;

        /// <summary>
        /// How many people one side brings in all. Two crews: 3 to 5 each, 6 to 10 together. Attackers of the player's land
        /// come alone and bring 6 to 9. Room is the number of bodies the graphics setting allows.
        /// </summary>
        public static int Total(int cityTier, float room, bool againstPlayer)
        {
            int each = Mathf.Clamp(3 + cityTier / 2, 3, room >= 14f ? 5 : room >= 9f ? 4 : 3);
            return againstPlayer ? 6 + (each - 3) + (each > 4 ? 1 : 0) : each;
        }

        /// <summary>Two waves, three when many come.</summary>
        public static int Waves(int total)
        {
            return total >= 5 ? 3 : 2;
        }

        /// <summary>How many come in one wave (0 is the first): the first is the biggest, everybody comes once.</summary>
        public static int InWave(int total, int waves, int wave)
        {
            if (wave < 0 || wave >= waves) return 0;
            int share = total / waves, rest = total % waves;
            return share + (wave < rest ? 1 : 0);
        }

        /// <summary>True when the next wave of a side comes: its people are down to one, or a while has passed.</summary>
        public static bool NextWave(int alive, int wavesLeft, float sinceLast)
        {
            return wavesLeft > 0 && (alive == 0 || (alive == 1 && sinceLast > 5f) || sinceLast > WaveEvery);
        }

        /// <summary>True when the player clearly helped the winners: he beat losers, and more of them than winners.</summary>
        public static bool Helped(int losersByPlayer, int winnersByPlayer)
        {
            return losersByPlayer > 0 && losersByPlayer > winnersByPlayer;
        }

        /// <summary>Both sides are down. The street is the player's when he had a hand in it on both sides, or beat most of them.</summary>
        public static bool TakesBoth(int firstByPlayer, int secondByPlayer, int people)
        {
            int all = firstByPlayer + secondByPlayer;
            return (firstByPlayer > 0 && secondByPlayer > 0 && all >= 2) || (people > 0 && all * 2 > people);
        }

        /// <summary>The chance that an unseen fight goes to the attackers.</summary>
        public static float UnseenChance(float strength)
        {
            return Mathf.Clamp(0.75f - strength / 130f, 0.15f, 0.7f);
        }
    }
}
