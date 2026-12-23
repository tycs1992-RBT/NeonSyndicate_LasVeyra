using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The numbers of the fight over the streets: how strong a land can get, how hard a push hits, who is picked for one,
    /// what the player's fists and guns change, and what land pays. The more land somebody holds, the thinner he is spread
    /// and the more often he is attacked, so nobody runs away with the city. Engine-free, tested offline.
    /// </summary>
    public static class TurfRules
    {
        /// <summary>Owner numbers beside the eight Gangs ids.</summary>
        public const int Nobody = -1, Player = 8;
        /// <summary>Owners that are syndicates: 0 to 7.</summary>
        public const int Gangs = 8;

        /// <summary>In-game hours a push on the player's land is announced ahead (one hour is two real minutes).</summary>
        public const float WarnHours = 2f;
        /// <summary>In-game hours a push lasts when nobody interferes.</summary>
        public const float PushHours = 3f;
        /// <summary>Hours between two pushes somewhere in the city.</summary>
        public const float WaitMin = 2f, WaitMax = 4.5f;
        /// <summary>Hours a land has peace after a broken push, and after it changed hands.</summary>
        public const float RestHeld = 8f, RestTaken = 10f;
        /// <summary>Hours between two pushes on the player's land, whichever land it is.</summary>
        public const float PlayerPeace = 12f;
        /// <summary>No syndicate holding this many lands starts a push.</summary>
        public const int MaxLands = 5;
        /// <summary>Pushes running at the same time in the whole city.</summary>
        public const int MaxPushes = 2;

        /// <summary>Strength of empty land, of land just taken, and of land the player just took.</summary>
        public const float EmptyStrength = 18f, TakenStrength = 30f, PlayerTakes = 40f;
        /// <summary>Strength that grows back in one quiet hour, and that crumbles when a land is above what its owner can hold.</summary>
        public const float Regrow = 2.5f, Crumble = 4f;
        /// <summary>What one beaten person of the owner costs the land, and what one beaten attacker costs the push.</summary>
        public const float KillOwner = 5f, KillPusher = 3f;

        /// <summary>The most all streets together pay on one game day, and the most that waits at the Collector's.</summary>
        public const int DayCap = 4000, PotCap = 8000;

        private static readonly float[] GangHold = { 85f, 85f, 78f, 66f, 54f, 42f, 35f };
        private static readonly float[] PlayerHold = { 90f, 90f, 82f, 74f, 66f, 58f, 52f, 45f };

        /// <summary>The strength a land grows to when its owner holds this many: thinner crews with every land.</summary>
        public static float HoldCap(int owner, int lands)
        {
            if (owner == Nobody) return EmptyStrength;
            float[] t = owner == Player ? PlayerHold : GangHold;
            return t[Mathf.Clamp(lands, 0, t.Length - 1)];
        }

        /// <summary>Strength after some quiet hours: towards what the owner can hold.</summary>
        public static float Settle(float strength, float cap, float hours)
        {
            return strength < cap ? Mathf.Min(cap, strength + Regrow * hours) : Mathf.Max(cap, strength - Crumble * hours);
        }

        /// <summary>What a push takes off the land's strength in an hour. Dice from 0 to 1; a syndicate on its last street fights harder.</summary>
        public static float PushForce(float dice, int landsOfPusher)
        {
            return 12f + 12f * Mathf.Clamp01(dice) + (landsOfPusher <= 1 ? 4f : 0f);
        }

        /// <summary>How likely a syndicate starts the next push: small ones are hungry, the biggest one rests on its streets.</summary>
        public static float PusherWeight(int lands, bool leads)
        {
            if (lands >= MaxLands) return 0f;
            return (leads ? 0.4f : 1f) / (1f + Mathf.Max(0, lands));
        }

        /// <summary>How inviting a land is: weak ones, empty ones, those of a rival, and above all those of whoever holds the most.</summary>
        public static float TargetWeight(float strength, int owner, int landsOfOwner, bool rival)
        {
            float w = (110f - Mathf.Clamp(strength, 0f, 100f)) / 100f;
            w *= 1f + 0.5f * Mathf.Max(0, landsOfOwner - 2);
            if (owner == Nobody) w *= 1.4f;
            // A new power among eight old ones gets visitors; PlayerPeace keeps them half a day apart.
            if (owner == Player) w *= 5f;
            if (rival) w *= 1.5f;
            return w;
        }

        /// <summary>What a land pays its owner for one full game day: half of its income when weak, all of it when strong.</summary>
        public static float DayIncome(int income, float strength)
        {
            return income * (0.5f + 0.5f * Mathf.Clamp01(strength / 80f));
        }

        /// <summary>How much a beaten person counts: ordinary people 1, elites 2, champions 3.</summary>
        public static int KillWeight(bool elite, bool champion)
        {
            return champion ? 3 : elite ? 2 : 1;
        }

        /// <summary>One word for a strength.</summary>
        public static string Word(float strength)
        {
            if (strength >= 70f) return "strong";
            if (strength >= 45f) return "steady";
            return strength >= 25f ? "shaky" : "weak";
        }

        /// <summary>How the people of a land feel about the player, in a few words.</summary>
        public static string Mood(FactionRank rank, bool attacksOnSight)
        {
            if (attacksOnSight) return "They shoot on sight.";
            switch (rank)
            {
                case FactionRank.Hunted: return "They hunt you.";
                case FactionRank.Hostile: return "They do not like you.";
                case FactionRank.Friendly: return "They nod at you.";
                case FactionRank.Trusted: return "They trust you.";
                case FactionRank.Family: return "You are family here.";
                default: return "They watch you.";
            }
        }

        private static readonly GangDef Open = new GangDef { Id = Nobody, Name = "Nobody" };

        /// <summary>Stands in for a gang where no gang has its home but every gang may move in (Old Silver); null elsewhere.</summary>
        public static GangDef OpenGround(District d)
        {
            return d == District.OldSilver ? Open : null;
        }
    }
}
