using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The pause tab FUSIONS: a grid of four by four, the mark on an enemy against the element that sets it off. Fusions the player
    /// has made show their name, their recipe and what they do; the others show a question mark and a riddle. What was
    /// found is a player setting (PlayerPrefs), not part of a save. Draw can be used by any other page.
    /// </summary>
    public static class MarkFusionPage
    {
        private const string Pref = "NSLV_markfusions_found";
        private static readonly WarFamily[] Order = { WarFamily.Ember, WarFamily.Storm, WarFamily.Void, WarFamily.Glass };

        private static int _found = -1;
        private static string[] _upper, _powers, _setters;

        /// <summary>Starts clean when Play mode begins without a domain reload.</summary>
        public static void ResetStatics()
        {
            _found = -1;
            _upper = _powers = _setters = null;
        }

        private static int Found
        {
            get
            {
                if (_found < 0) _found = Mathf.Max(0, PlayerPrefs.GetInt(Pref, 0));
                return _found;
            }
        }

        /// <summary>How many of the ten recipes the player has made.</summary>
        public static int FoundCount { get { return MarkFusionRules.CountFound(Found); } }

        /// <summary>True when the player has made this pair (the order does not matter).</summary>
        public static bool Has(WarFamily a, WarFamily b) { return MarkFusionRules.Found(Found, a, b); }

        /// <summary>Remembers a pair. True when it is new.</summary>
        public static bool Discover(WarFamily a, WarFamily b)
        {
            if (Has(a, b)) return false;
            _found = MarkFusionRules.WithFound(Found, a, b);
            PlayerPrefs.SetInt(Pref, _found);
            return true;
        }

        /// <summary>F2: finds nothing yet.</summary>
        public static void Forget()
        {
            _found = 0;
            PlayerPrefs.SetInt(Pref, 0);
        }

        /// <summary>The name of a fusion in capitals (kept, so drawing makes no garbage).</summary>
        public static string Upper(MarkFusionKind kind)
        {
            if (_upper == null)
            {
                _upper = new string[8];
                for (int i = 0; i < _upper.Length; i++) _upper[i] = MarkFusionRules.NameOf((MarkFusionKind)i).ToUpperInvariant();
            }
            return _upper[(int)kind];
        }

        /// <summary>Draws the whole page into a rectangle (UIKit's scaled space).</summary>
        public static void Draw(Rect body)
        {
            Texts();
            UIKit.Rect(new Rect(body.x - 14f, body.y - 10f, body.width + 28f, body.height + 20f), UIKit.Panel);
            float width = Mathf.Min(body.width, 1560f), x = body.x, y = body.y;
            UIKit.Text(new Rect(x, y, 420f, 34f), "FUSIONS", 28, UIKit.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Text(new Rect(x + 170f, y + 4f, 300f, 28f), FoundCount + " of " + MarkFusionRules.Recipes + " found", 19, Color.white, TextAnchor.MiddleLeft);
            UIKit.Text(new Rect(x, y + 36f, width, 26f), "Leave a mark on an enemy, then set it off with another element: your other hand, a swap, a power, your pet or a gun. The order does not matter.", 17, new Color(0.84f, 0.88f, 0.94f), TextAnchor.MiddleLeft);
            y += 74f;
            float side = Mathf.Min(230f, width * 0.17f), gap = 10f, head = 52f, wide = (width - side) / 4f - gap, high = Mathf.Clamp((body.yMax - y - head) / 4f - gap, 74f, 160f);
            UIKit.Text(new Rect(x, y, side - gap, head - 8f), "MARK  /  SET OFF BY", 15, new Color(0.60f, 0.66f, 0.74f), TextAnchor.LowerLeft, FontStyle.Bold);
            for (int g = 0; g < Order.Length; g++)
            {
                Rect r = new Rect(x + side + g * (wide + gap), y, wide, head - 8f);
                Color c = MarkFusionRules.FamilyColor(Order[g]);
                UIKit.Text(new Rect(r.x, r.y, r.width, r.height - 4f), _setters[g], 18, Color.Lerp(c, Color.white, 0.35f), TextAnchor.LowerCenter, FontStyle.Bold);
                UIKit.Rect(new Rect(r.x, r.yMax - 3f, r.width, 3f), c);
            }
            y += head;
            for (int m = 0; m < Order.Length; m++)
            {
                Rect row = new Rect(x, y + m * (high + gap), side - gap, high);
                Color c = MarkFusionRules.FamilyColor(Order[m]);
                UIKit.Rect(new Rect(row.x, row.y, 4f, row.height), c);
                UIKit.Text(new Rect(row.x + 14f, row.y + 8f, row.width - 16f, 26f), ResonanceRules.StateName(MarkFusionRules.MarkOf(Order[m])), 20, Color.Lerp(c, Color.white, 0.35f), TextAnchor.UpperLeft, FontStyle.Bold);
                UIKit.Text(new Rect(row.x + 14f, row.y + 35f, row.width - 16f, row.height - 38f), _powers[m], 14, new Color(0.78f, 0.82f, 0.88f), TextAnchor.UpperLeft, FontStyle.Normal, true, true);
                for (int g = 0; g < Order.Length; g++) Cell(new Rect(x + side + g * (wide + gap), row.y, wide, high), Order[m], Order[g]);
            }
        }

        private static void Cell(Rect r, WarFamily mark, WarFamily gun)
        {
            MarkFusionKind kind = MarkFusionRules.Of(mark, gun);
            bool has = Has(mark, gun);
            Color a = MarkFusionRules.FamilyColor(mark), b = MarkFusionRules.FamilyColor(gun);
            UIKit.Rect(r, new Color(1f, 1f, 1f, has ? 0.075f : 0.03f));
            if (!has)
            {
                Color dim = new Color(1f, 1f, 1f, 0.20f);
                UIKit.Text(new Rect(r.x, r.y + 4f, r.width, Mathf.Min(48f, r.height * 0.5f)), "?", 36, dim, TextAnchor.MiddleCenter, FontStyle.Bold);
                UIKit.Text(new Rect(r.x + 12f, r.y + r.height * 0.46f, r.width - 24f, r.height * 0.52f), MarkFusionRules.HintOf(kind), 15, new Color(0.66f, 0.71f, 0.79f), TextAnchor.UpperCenter, FontStyle.Italic, true, true);
                return;
            }
            a.a = b.a = 0.16f;
            UIKit.Rect(new Rect(r.x, r.y, r.width * 0.5f, r.height), a);
            UIKit.Rect(new Rect(r.x + r.width * 0.5f, r.y, r.width * 0.5f, r.height), b);
            a.a = b.a = 1f;
            UIKit.Rect(new Rect(r.x, r.y, r.width * 0.5f, 3f), a);
            UIKit.Rect(new Rect(r.x + r.width * 0.5f, r.y, r.width * 0.5f, 3f), b);
            UIKit.Text(new Rect(r.x + 12f, r.y + 10f, r.width - 24f, 28f), MarkFusionRules.NameOf(kind), 20, Color.white, TextAnchor.UpperLeft, FontStyle.Bold);
            UIKit.Text(new Rect(r.x + 12f, r.y + 38f, r.width - 24f, r.height - 40f), MarkFusionRules.LineOf(kind), 15, new Color(0.88f, 0.91f, 0.96f), TextAnchor.UpperLeft, FontStyle.Normal, true, true);
        }

        /// <summary>The headings: what leaves which mark, and the four elements that can set it off.</summary>
        private static void Texts()
        {
            if (_powers != null) return;
            string[] powers = new string[Order.Length], setters = new string[Order.Length];
            for (int i = 0; i < Order.Length; i++)
            {
                string list = MarkFusionRules.FamilyName(Order[i]) + " gauntlets";
                foreach (Spell s in Abilities.Spells)
                    if (ResonanceRules.StateForSpell(s.Id) == MarkFusionRules.MarkOf(Order[i])) list += ", " + s.Name;
                powers[i] = list;
                setters[i] = MarkFusionRules.FamilyName(Order[i]).ToUpperInvariant();
            }
            _setters = setters;
            _powers = powers;
        }
    }
}
