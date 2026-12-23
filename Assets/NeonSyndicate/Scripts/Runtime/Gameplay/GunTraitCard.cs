using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The lower half of a gun card: how the gun fires, one true sentence per trait, what only this named gun does and its
    /// line of flavour. The pickup card, the ARSENAL page, the shop and the offer card all draw it, so they never disagree.
    /// </summary>
    public static class GunTraitCard
    {
        /// <summary>Draws the lines from y on and returns the y below them.</summary>
        public static float Draw(float x, float y, float w, LootGun g, int size)
        {
            if (g == null) return y;
            int small = size - 2;
            y = Line(x, y, w, GunActionRules.Line(GunActionRules.Of(g.Archetype)), small, new Color(0.86f, 0.9f, 0.95f), FontStyle.Normal);
            string gold = "<color=#" + ProgressionUI.Hex(UIKit.Gold) + ">";
            for (int i = 0; i < g.Traits.Count; i++)
                y = Line(x, y, w, gold + GunTraitRules.Name(g.Traits[i]) + ":</color> " + GunTraitRules.Text(g.Traits[i], g.Archetype), small, Color.white, FontStyle.Normal);
            string own = GunUniqueRules.Line(g.Unique);
            if (own.Length > 0) y = Line(x, y, w, "<color=#" + ProgressionUI.Hex(GearSystem.RarityColor(g.Rarity)) + ">Only this gun:</color> " + own, small, Color.white, FontStyle.Normal);
            if (g.IsUnique) y = Line(x, y, w, "\"" + g.Flavor + "\"", small, new Color(0.9f, 0.85f, 0.7f), FontStyle.Italic);
            return y;
        }

        /// <summary>The height a pickup card of size 17 needs for a gun.</summary>
        public static float Height(LootGun g)
        {
            if (g == null || CrystalFocusDb.BehaviorOfUnique(g.Unique) != CrystalBehavior.None || RegionalArsenal04OE.IsWeapon(g)) return 470f + (g != null ? g.Traits.Count * 26f : 0f);
            return 470f + g.Traits.Count * 42f + (g.Unique >= 0 ? 84f : 0f);
        }

        private static float Line(float x, float y, float w, string text, int size, Color c, FontStyle style)
        {
            float rows = Mathf.Max(1f, Mathf.Ceil(UIKit.Measure(text, size).x * 1.04f / Mathf.Max(60f, w)));
            float h = rows * (size + 5f);
            UIKit.Text(new Rect(x, y + 2f, w, h), text, size, c, TextAnchor.UpperLeft, style, true, true);
            return y + h + 2f;
        }
    }
}
