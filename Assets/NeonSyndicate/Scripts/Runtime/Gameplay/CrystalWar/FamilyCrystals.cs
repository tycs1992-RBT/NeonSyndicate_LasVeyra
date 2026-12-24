using System;

namespace NeonSyndicate
{
    /// <summary>
    /// The four family crystals: what crystal fighters drop and what pays for Strains and the Resonator's core. Beating
    /// Ember crews makes Malik's Ember stronger, and so on. Ids, names and amounts are engine-free and tested offline;
    /// Count, Has, Spend and Give go through the player's satchel and are safe while there is none.
    /// </summary>
    public static class FamilyCrystals
    {
        /// <summary>How many families there are (WarFamily 0 to 3).</summary>
        public const int Families = 4;
        /// <summary>Drop tiers: an ordinary enemy, an elite, a captain or champion, a boss.</summary>
        public const int Ordinary = 0, Elite = 1, Captain = 2, Boss = 3;
        /// <summary>An ordinary enemy leaves its one crystal this often.</summary>
        public const float OrdinaryChance = 0.5f;

        private static readonly string[] Ids = { "ember_crystal", "storm_crystal", "void_crystal", "glass_crystal" };
        private static readonly int[] Amounts = { 1, 2, 4, 10 };

        /// <summary>The material id of a family's crystal.</summary>
        public static string Id(WarFamily f)
        {
            return Ids[(int)f & 3];
        }

        /// <summary>The name a player reads, for example "Storm Crystal".</summary>
        public static string Name(WarFamily f)
        {
            return MaterialDb.NameOf(Id(f));
        }

        /// <summary>The family a material belongs to. False for every material that is no family crystal.</summary>
        public static bool TryFamily(string id, out WarFamily f)
        {
            int at = Array.IndexOf(Ids, id);
            f = (WarFamily)Math.Max(0, at);
            return at >= 0;
        }

        /// <summary>
        /// How many crystals a beaten enemy leaves: ordinary 0 or 1, elite 2, captain or champion 4, boss 10. Only the
        /// ordinary one needs a roll (0 to 1, evenly random); without a roll it leaves its crystal.
        /// </summary>
        public static int Drop(int tier, float roll = 0f)
        {
            if (tier <= Ordinary) return roll < OrdinaryChance ? Amounts[Ordinary] : 0;
            return Amounts[Math.Min(tier, Boss)];
        }

        /// <summary>
        /// What a keep pays in the crystal of its own family. A full siphon: as many as a boss leaves, and two more for every
        /// level above the first. A counterattack that was held: as many as a captain leaves, and one more for every level.
        /// </summary>
        public static int OfKeep(int level, bool siphon)
        {
            int above = Math.Max(1, Math.Min(SiegeBook.MaxLevel, level)) - 1;
            return siphon ? Drop(Boss) + 2 * above : Drop(Captain) + above;
        }

        /// <summary>How many crystals of a family the player carries.</summary>
        public static int Count(WarFamily f)
        {
            return Game.Materials != null ? Game.Materials.Count(Id(f)) : 0;
        }

        /// <summary>True when the player carries at least this many.</summary>
        public static bool Has(WarFamily f, int amount)
        {
            return amount <= 0 || Count(f) >= amount;
        }

        /// <summary>True when the player carries at least this many of every family.</summary>
        public static bool HasEach(int amount)
        {
            for (int i = 0; i < Families; i++) if (!Has((WarFamily)i, amount)) return false;
            return true;
        }

        /// <summary>Takes crystals out of the satchel. Takes nothing and returns false when there are too few.</summary>
        public static bool Spend(WarFamily f, int amount)
        {
            if (amount <= 0) return true;
            return Game.Materials != null && Game.Materials.Remove(Id(f), amount);
        }

        /// <summary>Puts crystals into the satchel (notify shows the pick up on the HUD).</summary>
        public static void Give(WarFamily f, int amount, bool notify = true)
        {
            if (amount > 0 && Game.Materials != null) Game.Materials.Add(Id(f), amount, notify);
        }
    }
}
