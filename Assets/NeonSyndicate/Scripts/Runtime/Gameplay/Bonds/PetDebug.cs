using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Shortcuts for pictures and tests in Play mode (F2, page Pets, or one line of code each): all hearts, a heart for the
    /// pet that is out, the wheel, its attack, a Link Strike on the nearest enemy, the strike together, a full link meter, a
    /// wounded wild animal.
    /// </summary>
    public static class PetDebug
    {
        private static string _said = "";

        /// <summary>Forgets the last answer.</summary>
        public static void ResetStatics() { _said = ""; }

        /// <summary>Wins all four crystal hearts.</summary>
        public static string GiveAllHearts() { return Game.Bonds != null ? Game.Bonds.DebugAllHearts() : "No bonds."; }

        /// <summary>Gives the pet that is out this heart ("ember", "storm", "void", "glass"), won or not.</summary>
        public static string SetHeart(string family)
        {
            WarFamily f;
            BondSystem b = Game.Bonds;
            if (b == null || b.Active == null) return "No pet.";
            if (!PetHeartRules.TryWord(family, out f)) return "Unknown heart: " + family;
            b.GiveHeart(f, "debug");
            string said;
            b.SetHeart(b.Active.Uid, f, out said);
            return said;
        }

        /// <summary>Marks the nearest enemy and sends the pet into a Link Strike at once.</summary>
        public static string LinkNow() { return Game.Bonds != null ? Game.Bonds.DebugLink() : "No bonds."; }

        /// <summary>The pet's normal leap attack on the nearest enemy, without a button.</summary>
        public static string Attack() { return Game.Bonds != null ? Game.Bonds.DebugAttack() : "No bonds."; }

        /// <summary>Malik and the pet strike the nearest enemy together, whatever the meter says.</summary>
        public static string StrikeTogether() { return Game.Bonds != null ? Game.Bonds.DebugTogether() : "No bonds."; }

        /// <summary>Opens the heart wheel for some seconds without a button.</summary>
        public static string Wheel(float seconds = 4f) { return Game.Bonds != null ? Game.Bonds.DebugWheel(seconds) : "No bonds."; }

        /// <summary>Fills the link meter: the next assist press near an enemy lets both strike.</summary>
        public static string FillMeter() { return Game.Bonds != null ? Game.Bonds.DebugFillLink() : "No bonds."; }

        /// <summary>Puts a wild animal with 15 percent health four metres in front of the player ("neon_jackal" or "violet_wyvern").</summary>
        public static string SpawnTameable(string species = "neon_jackal")
        {
            PlayerController pl = Game.Player;
            if (pl == null || Game.Creatures == null) return "Not in the world.";
            Vector3 at = pl.transform.position + MathUtil.Flat(pl.transform.forward).normalized * 4f;
            CharacterBase c = Game.Creatures.Spawn(species, at, pl.transform.eulerAngles.y + 180f, new CreatureSpawnOptions { Tag = "pet_debug", CalmUntilProvoked = true });
            if (c == null || c.Health == null) return "It did not appear.";
            c.Health.Health = c.Health.MaxHealth * 0.15f;
            return "A weak wild one stands in front of you.";
        }

        /// <summary>The F2 page.</summary>
        public static void Draw(Rect r)
        {
            BondSystem b = Game.Bonds;
            float x = r.x + 20f, y = r.y + 16f, w = 300f;
            if (b == null)
            {
                UIKit.Text(new Rect(x, y, 600f, 30f), "The bonds are not running.", 20, Color.white, TextAnchor.UpperLeft);
                return;
            }
            CompanionRecord a = b.Active;
            string line = a == null ? "No pet." : BondSystem.NameOf(a) + ": " + PetHeartRules.Title(BondSystem.HeartOf(a)) + " heart, link " + Mathf.RoundToInt(b.LinkMeter * 100f) + "%, next Link Strike in " + b.LinkCooldownLeft.ToString("0.0") + " s";
            UIKit.Text(new Rect(x, y, r.width - 40f, 26f), line, 19, Color.white, TextAnchor.UpperLeft, FontStyle.Bold);
            y += 36f;
            for (int i = 0; i < PetHeartRules.Families; i++)
                if (UIKit.Button(new Rect(x + i * (w * 0.6f + 10f), y, w * 0.6f, 36f), PetHeartRules.Title((WarFamily)i), a != null && BondSystem.HeartOf(a) == (WarFamily)i, 18)) _said = SetHeart(PetHeartRules.Word((WarFamily)i));
            y += 46f;
            if (UIKit.Button(new Rect(x, y, w, 36f), "Give all hearts", false, 18)) _said = GiveAllHearts();
            if (UIKit.Button(new Rect(x + w + 10f, y, w, 36f), "Show the heart wheel", false, 18)) _said = Wheel();
            y += 46f;
            if (UIKit.Button(new Rect(x, y, w, 36f), "Pet attack", false, 18)) _said = Attack();
            if (UIKit.Button(new Rect(x + w + 10f, y, w, 36f), "Link Strike now", false, 18)) _said = LinkNow();
            y += 46f;
            if (UIKit.Button(new Rect(x, y, w, 36f), "Strike together now", false, 18)) _said = StrikeTogether();
            if (UIKit.Button(new Rect(x + w + 10f, y, w, 36f), "Fill the link", false, 18)) _said = FillMeter();
            y += 46f;
            if (UIKit.Button(new Rect(x, y, w, 36f), "Weak wild jackal", false, 18)) _said = SpawnTameable();
            _said = TamingDebug.Buttons(x + w + 10f, y, w, _said);
            y += 46f;
            if (UIKit.Button(new Rect(x, y, w, 36f), "Bond Form now", false, 18)) _said = b.DebugForm();
            if (UIKit.Button(new Rect(x + w + 10f, y, w, 36f), "Tag move now", false, 18)) _said = b.DebugTag();
            y += 50f;
            UIKit.Text(new Rect(x, y, r.width - 40f, 26f), _said, 17, UIKit.Cyan, TextAnchor.UpperLeft);
        }
    }
}
