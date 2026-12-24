using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The FACETS part of a Resonance Shrine: every crystal power with its two facets, sorted by family. An open facet says
    /// what it changes and is worn with one press (again takes it off), a closed one is grey and shows how far it is. The
    /// panel at the bottom explains the facet under the mouse or the controller focus in larger words.
    /// </summary>
    public static class FacetsPage
    {
        private const float HeadHeight = 28f;

        private static int _power, _facet;
        private static string _status = "";
        private static bool _good;
        private static float _until;

        private static readonly Color Pale = new Color(0.86f, 0.86f, 0.9f), Gone = new Color(0.52f, 0.52f, 0.56f);

        /// <summary>Forgets what was looked at (called from PowerFacets.ResetStatics).</summary>
        public static void ResetStatics()
        {
            _power = _facet = 0;
            _status = "";
            _until = 0f;
        }

        /// <summary>Draws the page into the body of the shrine screen.</summary>
        public static void Draw(Rect r)
        {
            Abilities a = Game.Abilities;
            if (a == null)
            {
                UIKit.Text(new Rect(r.x + 40f, r.y + 40f, r.width - 80f, 40f), "The crystal powers are not awake yet.", 24, Color.white, TextAnchor.UpperLeft);
                return;
            }
            BattleSave b = PowerFacets.Save;
            // Narrow screens (5:4, small windows) keep only the names in the cells; the panel below has the words.
            bool narrow = r.width < 1500f;
            float pad = narrow ? 14f : 24f;
            int open = 0;
            for (int i = 0; i < FacetRules.Count; i++) if (FacetRules.Opened(b, i / FacetRules.PerPower, i % FacetRules.PerPower + 1)) open++;
            UIKit.Text(new Rect(r.x + pad, r.y + 10f, 700f, 40f), "FACETS  " + open + " of " + FacetRules.Count + " open", 32, UIKit.Gold, TextAnchor.UpperLeft, FontStyle.Bold);
            UIKit.Text(new Rect(r.x + pad, r.y + 50f, r.width - pad * 2f, 26f), "A facet changes how a power works. Each power wears one at a time. Facets open as you use the power, or with a facet stone.", narrow ? 15 : 18, Pale, TextAnchor.UpperLeft);

            Rect words = new Rect(r.x + pad, r.yMax - 114f, r.width - pad * 2f, 102f);
            float top = r.y + 78f, half = (r.width - pad * 3f) * 0.5f;
            // Nine powers stand in the left half, eight in the right one.
            float row = (words.y - 8f - top - HeadHeight * 2f) / 9f;
            float y = Family(WarFamily.Ember, new Rect(r.x + pad, top, half, row), a, b, narrow);
            Family(WarFamily.Storm, new Rect(r.x + pad, y, half, row), a, b, narrow);
            y = Family(WarFamily.Void, new Rect(r.x + pad * 2f + half, top, half, row), a, b, narrow);
            Family(WarFamily.Glass, new Rect(r.x + pad * 2f + half, y, half, row), a, b, narrow);
            Words(words, a, b);
        }

        private static Color Bright(WarFamily f)
        {
            return Color.Lerp(PowerFx.LightOf(f), Color.white, 0.3f);
        }

        /// <summary>One family: its name and a row for each of its powers. Returns where the next one starts.</summary>
        private static float Family(WarFamily f, Rect at, Abilities a, BattleSave b, bool narrow)
        {
            Color light = Bright(f);
            UIKit.Text(new Rect(at.x, at.y, at.width, HeadHeight - 4f), CrystalPowerRules.FamilyName(f).ToUpperInvariant(), 18, light, TextAnchor.LowerLeft, FontStyle.Bold);
            UIKit.Rect(new Rect(at.x, at.y + HeadHeight - 3f, at.width, 1f), new Color(light.r, light.g, light.b, 0.5f));
            int[] powers = PowerWheelRules.Quarter(f);
            float name = narrow ? 138f : 196f, cell = (at.width - name - 8f) * 0.5f;
            for (int i = 0; i < powers.Length; i++)
            {
                int p = powers[i];
                float y = at.y + HeadHeight + i * at.height;
                bool known = p < a.Unlocked.Length && a.Unlocked[p];
                UIKit.Text(new Rect(at.x, y, name - 8f, at.height - 6f), Abilities.Spells[p].Name, narrow ? 15 : 18, known ? Color.white : Gone, TextAnchor.MiddleLeft, FontStyle.Bold, true, true);
                for (int k = 1; k <= FacetRules.PerPower; k++)
                    Cell(new Rect(at.x + name + (k - 1) * (cell + 8f), y + 2f, cell, at.height - 7f), p, k, known, light, b, narrow);
            }
            return at.y + HeadHeight + powers.Length * at.height;
        }

        private static void Cell(Rect c, int power, int facet, bool known, Color light, BattleSave b, bool narrow)
        {
            bool hot, focused;
            bool click = ProgressionUI.Hotspot(c, out hot, out focused);
            bool open = FacetRules.Opened(b, power, facet), worn = FacetRules.Chosen(b, power) == facet;
            if (hot)
            {
                _power = power;
                _facet = facet;
            }
            UIKit.Rect(c, worn ? new Color(light.r * 0.5f, light.g * 0.5f, light.b * 0.5f, 0.62f) : hot ? new Color(1f, 1f, 1f, 0.18f) : new Color(0f, 0f, 0f, open ? 0.5f : 0.32f));
            if (worn) UIKit.Frame(c, light, 2f);
            if (focused) UIKit.Frame(new Rect(c.x - 3f, c.y - 3f, c.width + 6f, c.height + 6f), UIKit.Cyan, 3f);
            Rect line = new Rect(c.x + 10f, c.y + 1f, c.width - 20f, 24f);
            UIKit.Text(line, FacetRules.Name(power, facet), narrow ? 16 : 18, !open ? Gone : worn ? Color.white : light, TextAnchor.UpperLeft, FontStyle.Bold);
            if (worn && !narrow) UIKit.Text(line, "WORN", 14, Color.white, TextAnchor.UpperRight, FontStyle.Bold);
            Rect under = new Rect(c.x + 10f, c.y + 22f, c.width - 20f, c.height - 22f);
            if (open) UIKit.Text(under, narrow ? (worn ? "Worn" : "Open") : FacetRules.Line(power, facet), 14, Pale, TextAnchor.UpperLeft, FontStyle.Normal, false, true);
            else
            {
                int need = FacetRules.CastsNeeded(facet);
                UIKit.Text(under, known ? "Use this power " + need + " times" : "Not your power yet", 14, Gone, TextAnchor.UpperLeft, FontStyle.Normal, false);
                UIKit.Text(under, Mathf.Min(FacetRules.Uses(b, power), need) + " / " + need, 14, Gone, TextAnchor.UpperRight, FontStyle.Normal, false);
                UIKit.Bar(new Rect(c.x + 10f, c.yMax - 8f, c.width - 20f, 4f), FacetRules.Progress(b, power, facet), new Color(light.r, light.g, light.b, 0.75f), new Color(1f, 1f, 1f, 0.12f));
            }
            if (click) Press(power, facet, known, open, worn, b);
        }

        private static void Press(int power, int facet, bool known, bool open, bool worn, BattleSave b)
        {
            string name = FacetRules.Name(power, facet), of = Abilities.Spells[power].Name;
            if (!open) Tell(known ? name + " is still closed. " + FacetRules.HowToOpen(b, power, facet) + ", or find a facet stone." : of + " is not yours yet. " + CrystalPowerRules.HowToGet(power), false);
            else if (FacetRules.Choose(b, power, worn ? 0 : facet))
            {
                PowerFacets.Chose();
                Tell(worn ? of + " is back to its plain form." : of + " now wears " + name + ".", true);
                if (Game.Audio != null) Game.Audio.Play2D(SfxId.CrystalChime, 0.45f);
            }
        }

        private static void Tell(string text, bool good)
        {
            _status = text;
            _good = good;
            _until = Time.unscaledTime + 4f;
        }

        /// <summary>The words about one facet, large enough to read from the couch.</summary>
        private static void Words(Rect r, Abilities a, BattleSave b)
        {
            UIKit.Rect(r, new Color(0f, 0f, 0f, 0.45f));
            Rect hint = new Rect(r.x + 18f, r.yMax - 32f, r.width - 36f, 26f);
            if (Time.unscaledTime < _until) UIKit.Text(hint, _status, 18, _good ? ProgressionUI.Good : ProgressionUI.Bad, TextAnchor.MiddleLeft, FontStyle.Bold);
            else
            {
                bool gamepad = Pad.Connected && Pad.LastUsed;
                UIKit.Text(hint, gamepad ? "D-pad or stick: move     " + Pad.Tag(PadButton.South) + ": wear it, or take it off     " + Pad.Tag(PadButton.East) + ": back" : "Mouse or arrow keys: choose     Click or Enter: wear it, or take it off     Esc: back", 16, Pale, TextAnchor.MiddleLeft);
            }
            Rect head = new Rect(r.x + 18f, r.y + 8f, r.width - 36f, 32f), line = new Rect(r.x + 18f, r.y + 41f, r.width - 36f, 28f);
            if (_facet == 0)
            {
                UIKit.Text(head, "Point at a facet to read what it changes.", 22, Color.white, TextAnchor.UpperLeft, FontStyle.Bold);
                return;
            }
            Color light = Bright(CrystalPowerRules.FamilyOf(_power));
            bool known = _power < a.Unlocked.Length && a.Unlocked[_power], open = FacetRules.Opened(b, _power, _facet);
            UIKit.Text(head, FacetRules.Name(_power, _facet) + "   " + ProgressionUI.Colored(Abilities.Spells[_power].Name, Pale), 24, light, TextAnchor.UpperLeft, FontStyle.Bold);
            string state = open ? (FacetRules.Chosen(b, _power) == _facet ? "Worn now" : "Open") : known ? FacetRules.HowToOpen(b, _power, _facet) : CrystalPowerRules.HowToGet(_power);
            UIKit.Text(head, state, 18, open ? ProgressionUI.Good : UIKit.Gold, TextAnchor.UpperRight, FontStyle.Bold);
            UIKit.Text(line, FacetRules.Line(_power, _facet), 21, Color.white, TextAnchor.UpperLeft);
        }
    }
}
