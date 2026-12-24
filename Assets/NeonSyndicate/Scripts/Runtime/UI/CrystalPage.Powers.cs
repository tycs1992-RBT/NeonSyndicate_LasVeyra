using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The right of the CRYSTALS page: the seventeen powers in their family's colour, each with its two facets. An open facet
    /// is chosen with a press, a second press goes back to the plain power. A power he does not know yet says how to get it.
    /// </summary>
    public static partial class CrystalPage
    {
        private static int _facetPower = -1, _facetNumber;

        private static bool FacetOpen(int power, int facet)
        {
            int[] open = Battle().FacetOpen;
            return open != null && power < open.Length && (open[power] & (1 << (facet - 1))) != 0;
        }

        private static int FacetChosen(int power)
        {
            int[] chosen = Battle().Facet;
            return chosen != null && power < chosen.Length && chosen[power] > 0 && FacetOpen(power, chosen[power]) ? chosen[power] : 0;
        }

        private static void DrawPowers(Rect r, bool narrow)
        {
            Abilities a = Game.Abilities;
            int known = 0, count = Mathf.Min(CrystalPageLayout.Powers, Abilities.Spells.Length);
            for (int i = 0; i < count; i++) if (a != null && i < a.Unlocked.Length && a.Unlocked[i]) known++;
            UIKit.Text(new Rect(r.x, r.y, r.width, 26f), "POWERS AND FACETS", 20, UIKit.Cyan, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Text(new Rect(r.x, r.y, r.width, 26f), known + " of " + count + " powers", 16, White(0.85f), TextAnchor.MiddleRight);
            for (int i = 0; i < count; i++) DrawPower(CrystalPageLayout.Power(r, i), i, a != null && i < a.Unlocked.Length && a.Unlocked[i], narrow);
            Rect foot = CrystalPageLayout.PowerNote(r);
            UIKit.Rect(foot, UIKit.PanelLight);
            string line = _facetNote ?? "A facet changes how a power works. Press an open one to use it, press it again for the plain power.";
            UIKit.Text(new Rect(foot.x + 12f, foot.y + 4f, foot.width - 24f, foot.height - 8f), line, narrow ? 13 : 15, White(0.9f), TextAnchor.MiddleLeft, FontStyle.Normal, true, true);
        }

        private static void DrawPower(Rect r, int power, bool known, bool narrow)
        {
            WarFamily f = CrystalPowerRules.FamilyOf(power);
            Color c = MarkFusionRules.FamilyColor(f);
            PagePanel.Row(r, false, false, false, c, known ? 0.6f : 0f, false);
            Rect first = CrystalPageLayout.Facet(r, 1);
            float sign = Mathf.Min(narrow ? 20f : 28f, r.height - 2f);
            PageIcons.Power(new Rect(r.x + 4f, r.y + (r.height - sign) * 0.5f, sign, sign), power, known ? 1f : 0.4f);
            UIKit.Text(new Rect(r.x + sign + 7f, r.y, first.x - r.x - sign - 8f, r.height), Abilities.Spells[power].Name, narrow ? 13 : 15, Ink(f, known ? 1f : 0.55f), TextAnchor.MiddleLeft, FontStyle.Bold, true, true);
            if (!known)
            {
                UIKit.Text(new Rect(first.x + 4f, r.y, r.xMax - first.x - 8f, r.height), CrystalPowerRules.HowToGet(power), narrow ? 12 : 13, White(0.6f), TextAnchor.MiddleLeft, FontStyle.Normal, true, true);
                return;
            }
            int chosen = FacetChosen(power);
            for (int facet = 1; facet <= 2; facet++)
            {
                Rect chip = CrystalPageLayout.Facet(r, facet);
                bool open = FacetOpen(power, facet), on = chosen == facet;
                string name = FacetText(power, facet) ?? "";
                // The facet's gem at the left of its chip, the name beside it. A closed one is dim and grey.
                float gem = Mathf.Min(narrow ? 20f : 26f, chip.height - 2f);
                Rect word = new Rect(chip.x + gem + 6f, chip.y, chip.width - gem - 8f, chip.height);
                if (UIKit.Button(chip, "", on, narrow ? 12 : 14)) PressFacet(power, facet, open, on, name);
                PageIcons.Facet(new Rect(chip.x + 4f, chip.y + (chip.height - gem) * 0.5f, gem, gem), power, facet, open ? 1f : 0.38f);
                UIKit.Text(word, name, narrow ? 12 : 14, on ? Color.black : White(open ? 1f : 0.42f), TextAnchor.MiddleLeft, FontStyle.Bold, !on, true);
                if (_facetPower == power && _facetNumber == facet && !on) UIKit.Frame(chip, Ink(f, 0.8f), 2f);
            }
        }

        private static void PressFacet(int power, int facet, bool open, bool on, string name)
        {
            _facetPower = power;
            _facetNumber = facet;
            string what = Abilities.Spells[power].Name, line = FacetLine(power, facet);
            if (!open)
            {
                _facetNote = "<b>" + name + "</b> (closed). " + (string.IsNullOrEmpty(line) ? "" : line + " ") + FacetHow(power, facet);
                return;
            }
            string block = FacetBlock != null ? FacetBlock() : null;
            if (block != null)
            {
                _facetNote = "<b>" + what + ": " + name + ".</b> " + line + " <color=#FFD24D>" + block + "</color>";
                return;
            }
            ChooseFacet(power, on ? 0 : facet);
            _facetNote = on ? "<b>" + what + "</b> is the plain power again." : "<b>" + what + ": " + name + ".</b> " + line;
        }
    }
}
