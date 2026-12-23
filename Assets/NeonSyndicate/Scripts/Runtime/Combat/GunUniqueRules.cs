using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The seventeen named guns of the first list (unique ids 0 to 16; the crystal foci and the blades after them have their
    /// own files): each does one thing of its own on top of its traits. Numbers and the sentence on the card, engine-free and
    /// tested offline; WeaponController.GunTraits makes them happen.
    /// </summary>
    public static class GunUniqueRules
    {
        /// <summary>How many named guns this table holds.</summary>
        public const int Count = 17;
        /// <summary>The ids of the named guns, in the fixed order of LootUniques.</summary>
        public const int AlleySaint = 0, LuckyStatic = 1, BrassMagistrate = 2, GutterChoir = 3, MothSwarm = 4, CanalOath = 5, DuskClock = 6,
            DoorPrize = 7, QuietLantern = 8, RooftopSermon = 9, VeilWhisper = 10, PrismRiot = 11, Hoarfrost = 12, ThousandWishes = 13,
            ForemansOrder = 14, QueensReflection = 15, SkylineRequiem = 16;

        /// <summary>Lucky Static: every so many shots one is a sure critical hit.</summary>
        public const int LuckyEvery = 7;
        /// <summary>Brass Magistrate: an ordinary enemy below this share of health falls at once.</summary>
        public const float VerdictBelow = 0.25f;
        /// <summary>Gutter Choir: shots before it overheats.</summary>
        public const int ChoirShots = 60;
        /// <summary>Dusk Clock: times the heat between eight in the evening and six in the morning.</summary>
        public const float NightHeat = 0.7f;
        /// <summary>Door Prize: how close a kill has to be, how much faster Malik runs, and for how long.</summary>
        public const float RushNear = 8f, RushSpeed = 1.25f, RushSeconds = 4f;
        /// <summary>Rooftop Sermon: times the reach of the blast.</summary>
        public const float SermonReach = 1.4f;
        /// <summary>Veil Whisper: the beam starts with this and never has to grow.</summary>
        public const float WhisperStart = 1.25f;
        /// <summary>Prism Riot: enemies the beam splits to.</summary>
        public const int RiotBeams = 4;
        /// <summary>Titan's Hoarfrost: more damage per hit in a row, how many steps, and how long a pause may be.</summary>
        public const float FrostStep = 0.1f, FrostSeconds = 4f;
        /// <summary>Titan's Hoarfrost: the most steps.</summary>
        public const int FrostMost = 3;
        /// <summary>Djinn's Thousand Wishes: kills for one wish and the health it gives.</summary>
        public const int WishKills = 4;
        /// <summary>Djinn's Thousand Wishes: health of one wish.</summary>
        public const float WishHealth = 40f;
        /// <summary>Foreman's Order: seconds to the second blast and its share.</summary>
        public const float OrderWait = 0.6f, OrderShare = 0.3f;
        /// <summary>Queen's Reflection: share of the reflected beam.</summary>
        public const float ReflectShare = 0.6f;
        /// <summary>Skyline Requiem: seconds of full spin after a kill.</summary>
        public const float RequiemSeconds = 5f;

        /// <summary>The fewest shots before an overheat of a named gun (0: no rule of its own).</summary>
        public static int LeastShots(int unique) { return unique == GutterChoir ? ChoirShots : 0; }

        /// <summary>Times the reach of a blast.</summary>
        public static float BlastReach(int unique) { return unique == RooftopSermon ? SermonReach : 1f; }

        /// <summary>Times the heat of a shot at this hour of the day.</summary>
        public static float Heat(int unique, float hours) { return unique == DuskClock && (hours >= 20f || hours < 6f) ? NightHeat : 1f; }

        /// <summary>Times the damage after so many hits in a row.</summary>
        public static float Streak(int unique, int hits) { return unique == Hoarfrost ? 1f + FrostStep * Mathf.Clamp(hits, 0, FrostMost) : 1f; }

        /// <summary>One short true sentence with its number: what only this gun does. Empty for every other gun.</summary>
        public static string Line(int unique)
        {
            switch (unique)
            {
                case AlleySaint: return "Shards that jump off a wall are critical hits, 100% of the time.";
                case LuckyStatic: return "Every 7th shot is a sure critical hit.";
                case BrassMagistrate: return "An ordinary enemy left below 25% health falls at once.";
                case GutterChoir: return "Fires 60 shots before it overheats.";
                case MothSwarm: return "Its seeking shards come twice as often: every 4th shot.";
                case CanalOath: return "Every critical hit chills and takes 30% of the enemy's balance.";
                case DuskClock: return "Runs 30% cooler from 20:00 to 6:00.";
                case DoorPrize: return "A kill within 8 m: you run 25% faster for 4 s.";
                case QuietLantern: return "Silent: nobody hears its shots, not even from 1 m away.";
                case RooftopSermon: return "Its blast reaches 40% further.";
                case VeilWhisper: return "Its beam starts at full strength: 25% stronger from the first moment.";
                case PrismRiot: return "Its beam splits to 4 enemies instead of 2.";
                case Hoarfrost: return "Every hit in a row adds 10% damage, up to 30%. A miss ends it.";
                case ThousandWishes: return "Every 4th kill grants a wish: 40 health and a cold gun.";
                case ForemansOrder: return "Every blast strikes a second time after 0.6 s for 30% damage.";
                case QueensReflection: return "The beam reflects from its target to the next enemy for 60% damage.";
                case SkylineRequiem: return "A kill brings it to full spin for 5 s.";
                default: return "";
            }
        }
    }
}
