using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The door the crystal powers ask for their facets: which facet a power wears now, that a cast hit or helped (facets open
    /// by use), and a facet stone that was found. The rules are in FacetRules, what each facet does is in the
    /// Abilities.Facets files, and the choice is made at a shrine (FacetsPage). Safe before any save exists: every power
    /// then simply works as it always did.
    /// </summary>
    public static class PowerFacets
    {
        private const string MoveId = "power.facets";
        private static BattleSave _plain;

        /// <summary>The block that is saved with the crystal war, or an empty one before that system is up.</summary>
        public static BattleSave Save
        {
            get
            {
                CrystalWarSystem war = CrystalWarSystem.Instance;
                if (war != null && war.Book != null && war.Book.Battle != null) return war.Book.Battle;
                return _plain ?? (_plain = new BattleSave());
            }
        }

        /// <summary>Forgets the empty block and the page's state (called from Abilities.ResetStatics, which Game.ResetStatics calls).</summary>
        public static void ResetStatics()
        {
            _plain = null;
            FacetsPage.ResetStatics();
        }

        /// <summary>The facet a power uses now: 0 for the plain power, else 1 or 2.</summary>
        public static int Of(int power)
        {
            return FacetRules.Chosen(Save, power);
        }

        /// <summary>The numbers of the facet a power uses now, or null for the plain power.</summary>
        public static FacetDef Worn(int power)
        {
            return FacetRules.Of(power, Of(power));
        }

        /// <summary>A power was cast. It only counts when it hit someone or helped.</summary>
        public static void Used(int power, bool helped)
        {
            if (!helped) return;
            int opened = FacetRules.OpenByUse(Save, power);
            if (opened == 0) return;
            string name = FacetRules.Name(power, opened);
            if (Game.Hud != null) Game.Hud.Notify("Facet opened: " + name + " for " + PowerName(power) + ". Choose it at a shrine.", 5f);
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.CrystalChime, 0.6f);
            Log.Info("[FACETS] " + FacetRules.Of(power, opened).Id + " opened by use.");
            MoveBook.Teach(MoveId);
        }

        /// <summary>Puts the facets into the book of moves, after the cards of the powers (from the wheel's boot step).</summary>
        public static void AddMove()
        {
            MoveBook.Add(MoveId, "Crystal powers", "Facets", "E at a shrine, then FACETS", "Y at a shrine, then FACETS",
                "Every crystal power has two facets that change how it works. They open as you use the power, or with a facet stone. Wear one for each power, and change it at any shrine.");
        }

        /// <summary>The player chose a facet, so the card about them can go.</summary>
        public static void Chose()
        {
            MoveBook.Used(MoveId);
        }

        private static string PowerName(int power)
        {
            return power >= 0 && power < Abilities.Spells.Length ? Abilities.Spells[power].Name : "a power";
        }

        // ================================================================== facet stones

        /// <summary>
        /// A champion, a boss or a Veil Vault may hold a facet stone: with this chance it opens one closed facet of a power
        /// the player knows, there and then. True when a stone was found.
        /// </summary>
        public static bool RollStone(float chance, Vector3 at)
        {
            return Random.value < chance && FindStone(at);
        }

        /// <summary>Opens a random closed facet of a known power and shows the stone. False when none is left to open.</summary>
        public static bool FindStone(Vector3 at)
        {
            Abilities a = Game.Abilities;
            if (a == null) return false;
            int power, facet;
            if (!FacetRules.OpenByStone(Save, a.Unlocked, Random.value, out power, out facet)) return false;
            string name = FacetRules.Name(power, facet);
            if (Game.Hud != null)
            {
                Game.Hud.Notify("Facet stone: " + name + " opened for " + PowerName(power) + ". Choose it at a shrine.", 6f);
                Game.Hud.CombatText("Facet stone: " + name, PowerFx.LightOf(CrystalPowerRules.FamilyOf(power)));
            }
            if (Game.Audio != null) Game.Audio.PlayAt(SfxId.CrystalChime, at, 0.9f, 1.25f, 60f);
            a.ShowStone(at, CrystalPowerRules.FamilyOf(power));
            Log.Info("[FACETS] " + FacetRules.Of(power, facet).Id + " opened by a stone.");
            MoveBook.Teach(MoveId);
            return true;
        }

        // ================================================================== for testing in Play mode

        /// <summary>Opens and wears a facet at once (0 takes it off again). For trying things out.</summary>
        public static void DebugWear(int power, int facet)
        {
            FacetRules.Open(Save, power, facet);
            FacetRules.Choose(Save, power, facet);
        }

        /// <summary>Wears a facet, fills the energy and casts the power at once. For trying things out.</summary>
        public static bool DebugCast(int power, int facet)
        {
            DebugWear(power, facet);
            return Abilities.DebugCastPower(power);
        }
    }
}
