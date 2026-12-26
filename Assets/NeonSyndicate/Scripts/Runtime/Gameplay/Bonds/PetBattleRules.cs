using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The numbers of the pet as a partner in a fight, free of the engine: how often it attacks on its own, its tag move,
    /// when it takes a mark, when it steps in front of a blow, how it gets up again, the Bond Form, and the levels a pet
    /// and a crystal heart earn by fighting.
    /// </summary>
    public static class PetBattleRules
    {
        /// <summary>Levels of a pet and of a crystal heart.</summary>
        public const int MostLevel = 5;
        /// <summary>The player's own set off comes first: the pet leaves his fresh mark alone for this long.</summary>
        public const float HeroFirst = 1.6f;
        /// <summary>Seconds between two marks the pet sets off by itself.</summary>
        public const float OwnGap = 5f;
        /// <summary>How far from the player the pet looks for somebody to bite.</summary>
        public const float FightReach = 13f;
        /// <summary>A fallen pet gets up after this long, or when the player stands by it for a moment.</summary>
        public const float GetUpSeconds = 20f, StandBySeconds = 2f, StandByReach = 2.8f;
        /// <summary>From this far it can still throw itself in front of him.</summary>
        public const float StepInReach = 11f;
        /// <summary>The Bond Form: how long it lasts, and what his gauntlets are worth more in it.</summary>
        public const float FormSeconds = 15f, FormPower = 1.25f;
        /// <summary>In Hob's form this share of every hit still comes through.</summary>
        public const float KilnTakes = 0.45f;
        /// <summary>A taunted enemy goes for the pet for this long, and the pet's shell lets this share of the hits through.</summary>
        public const float TauntSeconds = 5f, TauntTakes = 0.35f, HuntedTakes = 0.6f;
        /// <summary>How long Glint's lances hold a light enemy in the air, and how high above the ground.</summary>
        public const float HoldSeconds = 1.5f, HoldHeight = 2.2f;
        /// <summary>Reach of Skein's chain from one enemy to the next, and where the pull ends in front of the target.</summary>
        public const float ChainReach = 9f, PullStop = 1.7f, PullReach = 17f;

        private static readonly int[] PetSteps = { 0, 90, 260, 560, 1000 };
        private static readonly int[] HeartSteps = { 0, 120, 340, 720, 1300 };

        // ------------------------------------------------------------------ levels

        /// <summary>The place of a pet in BattleSave.PetXp (-1 for a kind that is not a pet).</summary>
        public static int Index(string archetype)
        {
            switch (archetype)
            {
                case BondIds.QuartzGuide: return 0;
                case BondIds.AshWarden: return 1;
                case BondIds.StormSkimmer: return 2;
                case BondIds.NeonJackal: return 3;
                case BondIds.VioletWyvern: return 4;
                default: return -1;
            }
        }

        /// <summary>The level (1 to 5) of a pet with this much experience.</summary>
        public static int PetLevel(int xp) { return LevelOf(PetSteps, xp); }

        /// <summary>The level (1 to 5) of a crystal heart with this much experience.</summary>
        public static int HeartLevel(int xp) { return LevelOf(HeartSteps, xp); }

        /// <summary>The experience at which a pet or a heart reaches this level.</summary>
        public static int PetXpAt(int level) { return PetSteps[Limit(level) - 1]; }
        public static int HeartXpAt(int level) { return HeartSteps[Limit(level) - 1]; }

        /// <summary>How far it is on its way to the next level, 0 to 1 (1 at the top).</summary>
        public static float PetProgress(int xp) { return Progress(PetSteps, xp); }
        public static float HeartProgress(int xp) { return Progress(HeartSteps, xp); }

        private static int LevelOf(int[] steps, int xp)
        {
            int l = 1;
            for (int i = 1; i < steps.Length; i++) if (xp >= steps[i]) l = i + 1;
            return l;
        }

        private static float Progress(int[] steps, int xp)
        {
            int l = LevelOf(steps, xp);
            if (l >= steps.Length) return 1f;
            return Mathf.Clamp01((xp - steps[l - 1]) / (float)(steps[l] - steps[l - 1]));
        }

        /// <summary>Experience for a beaten enemy while the pet fights: ordinary, elite, champion or captain, boss.</summary>
        public static int XpForWin(int tier) { return tier >= 3 ? 60 : tier == 2 ? 30 : tier == 1 ? 15 : 6; }

        public const int XpOwnHit = 1, XpTagHit = 2, XpSetOff = 5, XpForm = 10;

        /// <summary>What a level of the pet adds to its damage.</summary>
        public static float PetPower(int level) { return 1f + 0.10f * (Limit(level) - 1); }

        /// <summary>What a level of the heart adds to its damage.</summary>
        public static float HeartPower(int level) { return 1f + 0.06f * (Limit(level) - 1); }

        /// <summary>What a level of the heart adds to what the heart does (burning, dragging, slowing).</summary>
        public static float HeartReach(int level) { return 1f + 0.22f * (Limit(level) - 1); }

        /// <summary>To how many more enemies the Storm heart runs on.</summary>
        public static int StormHops(int level) { return 1 + (Limit(level) >= 3 ? 1 : 0) + (Limit(level) >= 5 ? 1 : 0); }

        /// <summary>One line about what the next level of a heart brings.</summary>
        public static string HeartNext(WarFamily f, int level)
        {
            if (level >= MostLevel) return "Fully grown.";
            switch (f)
            {
                case WarFamily.Ember: return "Next: burns longer and hits harder.";
                case WarFamily.Storm: return level == 2 || level == 4 ? "Next: jumps to one more enemy." : "Next: hits harder.";
                case WarFamily.Void: return "Next: drags enemies further.";
                default: return "Next: frost holds longer.";
            }
        }

        private static int Limit(int level) { return Mathf.Clamp(level, 1, MostLevel); }

        // ------------------------------------------------------------------ fighting on its own

        /// <summary>Seconds until its next own attack.</summary>
        public static float Pause(int petLevel, int foes)
        {
            float p = 2.6f - 0.2f * (Limit(petLevel) - 1);
            return foes >= 4 ? p * 0.85f : p;
        }

        /// <summary>The damage of one own hit before rank, tuning and levels.</summary>
        public static float OwnDamage(string archetype)
        {
            switch (archetype)
            {
                case BondIds.AshWarden: return 16f;
                case BondIds.StormSkimmer: return 10f;
                case BondIds.NeonJackal: return 12f;
                default: return 13f;
            }
        }

        /// <summary>Every third own attack goes out from where it stands; a hurt pet keeps its distance.</summary>
        public static bool FromAfar(int count, float health01) { return health01 < 0.3f || count % 3 == 2; }

        /// <summary>
        /// True when the pet's next hit sets the mark off: it is not the player's fresh one, the enemy is not spent, and the
        /// last mark the pet took is a while ago. A mark of its own crystal it leaves to the player.
        /// </summary>
        public static bool TakesMark(bool own, float markAge, bool spent, float sinceLast)
        {
            return !own && !spent && markAge >= HeroFirst && sinceLast >= OwnGap;
        }

        // ------------------------------------------------------------------ the tag move

        /// <summary>Seconds until the next tag move.</summary>
        public static float TagCooldown(string archetype, int rank, int petLevel)
        {
            float b = archetype == BondIds.AshWarden ? 14f : 9f;
            b -= 0.6f * Mathf.Max(0, rank - BondIds.RankBonded);
            return Mathf.Max(5f, b * (1f - 0.05f * (Limit(petLevel) - 1)));
        }

        /// <summary>The name of the tag move of a pet.</summary>
        public static string TagName(string archetype)
        {
            switch (archetype)
            {
                case BondIds.AshWarden: return "Kiln taunt";
                case BondIds.StormSkimmer: return "Storm chain";
                case BondIds.NeonJackal: return "Pack run";
                case BondIds.VioletWyvern: return "Talon lift";
                default: return "Lance dance";
            }
        }

        /// <summary>What the tag move of a pet does, in one line.</summary>
        public static string TagText(string archetype)
        {
            switch (archetype)
            {
                case BondIds.AshWarden: return "It slams down in front of you, every enemy near goes for it, and you share its armour.";
                case BondIds.StormSkimmer: return "Lightning runs through the marked enemies around, then pulls you to your target.";
                case BondIds.NeonJackal: return "It runs from enemy to enemy, up to four bites in a row.";
                case BondIds.VioletWyvern: return "It drags the light enemies together, lifts them and drops them.";
                default: return "It throws a light enemy into the air and holds him there with lances. A strong one it pins.";
            }
        }

        /// <summary>Lances of Glint's tag move, bites of the jackal's run.</summary>
        public static int Lances(int petLevel) { return 3 + (Limit(petLevel) >= 3 ? 1 : 0) + (Limit(petLevel) >= 5 ? 1 : 0); }
        public static int PackBites(int petLevel) { return Limit(petLevel) >= 4 ? 4 : 3; }

        /// <summary>Armour Hob shares with the player.</summary>
        public static float SharedArmor(int rank, int petLevel) { return 18f + 4f * Mathf.Max(0, rank - BondIds.RankBonded) + 2f * (Limit(petLevel) - 1); }

        // ------------------------------------------------------------------ stepping in

        /// <summary>Seconds until it can throw itself in front of him again, shorter with a higher bond.</summary>
        public static float StepInCooldown(int rank)
        {
            return rank >= BondIds.RankAwakened ? 22f : rank == BondIds.RankHarmonized ? 28f : rank == BondIds.RankAttuned ? 34f : 40f;
        }

        /// <summary>The blow is worth it: it would throw him down, or take most of what he has left.</summary>
        public static bool WorthStepping(bool knockdown, bool heavy, float amount, float healthLeft)
        {
            if (amount <= 0f) return knockdown;
            return knockdown || (heavy && amount >= 14f) || amount >= healthLeft * 0.6f;
        }

        // ------------------------------------------------------------------ the Bond Form

        /// <summary>Which look and moves the form has: 0 Glint's wings, 1 Hob's kiln armour, 2 Skein's storm coil.</summary>
        public static int FormOf(string archetype)
        {
            switch (archetype)
            {
                case BondIds.AshWarden: return 1;
                case BondIds.StormSkimmer:
                case BondIds.NeonJackal: return 2;
                default: return 0;
            }
        }

        public static readonly string[] FormNames = { "WINGS OF QUARTZ", "KILN ARMOUR", "STORM COIL" };
        public static readonly string[] FormTexts =
        {
            "Dodge in the air to dash. Your blows send lances.",
            "Nothing shakes you. Every heavy blow erupts.",
            "Strike and you blink to your enemy. Lightning runs on."
        };

        /// <summary>Seconds between two volleys of lances, two eruptions and two blinks.</summary>
        public const float VolleyGap = 1.6f, EruptGap = 0.35f, BlinkGap = 0.55f;
        /// <summary>A blink goes to an enemy between these two distances.</summary>
        public const float BlinkFrom = 2.6f, BlinkTo = 13f;
        /// <summary>Metres a second and seconds of an air dash.</summary>
        public const float DashSpeed = 17f, DashSeconds = 0.26f, DashGap = 0.45f;
    }
}
