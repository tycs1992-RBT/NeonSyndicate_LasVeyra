using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The pause tab CRYSTALS: everything about the crystals on one page. Left the two hands and the twelve forms with their
    /// mastery, in the middle the core with its sockets and the sixteen Strains (CrystalPage.Core.cs), right the seventeen
    /// powers with their two facets (CrystalPage.Powers.cs). It owns nothing: it reads the war's book and the battle's save
    /// block and asks the existing rules to change them. What other systems own reaches it through the small functions below,
    /// each with a plain answer of its own until it is filled in.
    /// </summary>
    public static partial class CrystalPage
    {
        /// <summary>The name of the tab (MenuSystem.OpenPage).</summary>
        public const string Title = "CRYSTALS";
        public const int PageOrder = 8;

        /// <summary>The save block of the battle.</summary>
        public static Func<BattleSave> Battle;
        /// <summary>True for a form he may wear.</summary>
        public static Func<ArmKind, bool> OwnsForm;
        /// <summary>The form in the main hand (true) or in the off hand (false).</summary>
        public static Func<bool, ArmKind> InHand;
        /// <summary>Puts a form into the main hand (true) or the off hand (false).</summary>
        public static Action<ArmKind, bool> Wear;
        /// <summary>The name of a facet (power, 1 or 2).</summary>
        public static Func<int, int, string> FacetText;
        /// <summary>What a facet does, one line (power, 1 or 2).</summary>
        public static Func<int, int, string> FacetLine;
        /// <summary>How a closed facet opens (power, 1 or 2).</summary>
        public static Func<int, int, string> FacetHow;
        /// <summary>Chooses a facet of a power (0 is the plain power).</summary>
        public static Action<int, int> ChooseFacet;

        private static BattleSave _blank;
        private static string _note, _strain, _facetNote;
        private static float _noteUntil;
        private static int _socket, _hand;
        private static ArmKind _form;
        private static bool _formChosen;

        static CrystalPage() { ResetStatics(); }

        /// <summary>Puts every link back to its plain answer (called through CrystalWarStatics).</summary>
        public static void ResetStatics()
        {
            _blank = null;
            _note = _strain = _facetNote = null;
            _noteUntil = 0f;
            _socket = -1;
            _hand = 0;
            _form = ArmKind.Ember;
            _formChosen = false;
            Battle = delegate { return _blank ?? (_blank = new BattleSave()); };
            OwnsForm = PlainOwns;
            InHand = delegate(bool main) { return PlainHand(main); };
            Wear = PlainWear;
            FacetText = delegate(int power, int facet) { return "Facet " + facet; };
            FacetLine = delegate { return ""; };
            FacetHow = delegate { return "Use this power more often to open it."; };
            ChooseFacet = PlainFacet;
            FacetBlock = null;
        }

        /// <summary>The tab for the pause menu.</summary>
        public static MenuPage Make()
        {
            return new MenuPage { Title = Title, Order = PageOrder, Draw = Draw, Visible = delegate { return Game.Player != null; } };
        }

        // ================================================================== the plain answers

        private static bool PlainOwns(ArmKind k)
        {
            int story = Game.Missions != null ? Game.Missions.StoryProgress : 0;
            bool free = Game.Root != null && Game.Root.FreeRoam;
            return (int)k < ArmRules.Count && ArmRules.Unlocked(k, story, free) || (Battle().Forms & (1 << (int)k)) != 0;
        }

        private static ArmKind PlainHand(bool main)
        {
            BattleSave b = Battle();
            return (ArmKind)Mathf.Clamp(main ? b.Main : b.Off, 0, GauntletRules.Forms - 1);
        }

        /// <summary>A form that already sits in the other hand changes places with this one.</summary>
        private static void PlainWear(ArmKind k, bool main)
        {
            BattleSave b = Battle();
            int other = main ? b.Off : b.Main, now = main ? b.Main : b.Off;
            if (other == (int)k) other = now;
            b.Main = main ? (int)k : other;
            b.Off = main ? other : (int)k;
        }

        private static void PlainFacet(int power, int facet)
        {
            BattleSave b = Battle();
            if (b.Facet != null && power < b.Facet.Length) b.Facet[power] = facet;
        }

        // ================================================================== the page

        private static void Say(string text)
        {
            _note = text;
            _noteUntil = Time.unscaledTime + 7f;
        }

        /// <summary>A family's colour, light enough for words on dark glass.</summary>
        private static Color Ink(WarFamily f, float strength = 1f)
        {
            Color c = Color.Lerp(MarkFusionRules.FamilyColor(f), Color.white, 0.4f);
            c.a = strength;
            return c;
        }

        private static Color White(float a) { return new Color(1f, 1f, 1f, a); }

        private static string Paint(string text, bool good)
        {
            return "<color=" + (good ? "#8DF5A8" : "#FF9A8A") + ">" + text + "</color>";
        }

        /// <summary>A button with a bar in its family's colour at the left end.</summary>
        private static bool Cell(Rect r, bool chosen, WarFamily f, float strength)
        {
            bool pressed = UIKit.Button(r, "", chosen, 14);
            Color c = MarkFusionRules.FamilyColor(f);
            c.a = strength;
            UIKit.Rect(new Rect(r.x, r.y, 5f, r.height), c);
            return pressed;
        }

        /// <summary>Draws the whole page into a rectangle (UIKit's scaled space).</summary>
        public static void Draw(Rect body)
        {
            UIKit.Rect(body, UIKit.Panel);
            bool narrow = body.width < CrystalPageLayout.Narrow;
            float x = body.x + CrystalPageLayout.Pad, w = body.width - CrystalPageLayout.Pad * 2f;
            UIKit.Text(new Rect(x, body.y + 6f, 300f, 34f), Title, 28, UIKit.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            bool told = _note != null && Time.unscaledTime < _noteUntil;
            UIKit.Text(new Rect(x, body.y + 38f, w, 24f), told ? _note : "Your hits leave a mark. Your other hand, a swap, a power or your pet sets it off, and your Strains answer.",
                       16, told ? UIKit.Gold : White(0.85f), TextAnchor.MiddleLeft);
            DrawPurse(new Rect(x + 190f, body.y + 8f, w - 190f - 220f, 30f), narrow);
            if (UIKit.Button(new Rect(x + w - 208f, body.y + 6f, 208f, 34f), "ALL FUSIONS", false, 17) && Game.Menus != null) { Game.Menus.OpenPage("FUSIONS"); return; }
            DrawHands(CrystalPageLayout.Left(body), narrow);
            DrawCore(CrystalPageLayout.Middle(body), narrow);
            DrawPowers(CrystalPageLayout.Right(body), narrow);
        }

        /// <summary>The crystals he carries, one count for each family.</summary>
        private static void DrawPurse(Rect r, bool narrow)
        {
            float step = Mathf.Min(narrow ? 118f : 190f, r.width / FamilyCrystals.Families), x = r.xMax - step * FamilyCrystals.Families;
            for (int i = 0; i < FamilyCrystals.Families; i++)
            {
                WarFamily f = (WarFamily)i;
                Rect stone = new Rect(x + i * step, r.y + 5f, 14f, 20f);
                UIKit.Rect(stone, MarkFusionRules.FamilyColor(f));
                UIKit.Frame(stone, White(0.6f), 1f);
                UIKit.Text(new Rect(stone.xMax + 8f, r.y, step - 26f, r.height), (narrow ? MarkFusionRules.FamilyName(f) : FamilyCrystals.Name(f)) + "  " + FamilyCrystals.Count(f), narrow ? 15 : 17, Ink(f), TextAnchor.MiddleLeft, FontStyle.Bold);
            }
        }

        // ================================================================== the hands and the forms

        private static void DrawHands(Rect r, bool narrow)
        {
            int owned = 0;
            for (int i = 0; i < GauntletRules.Forms; i++) if (OwnsForm((ArmKind)i)) owned++;
            UIKit.Text(new Rect(r.x, r.y, r.width, 26f), "YOUR TWO HANDS", 20, UIKit.Cyan, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Text(new Rect(r.x, r.y, r.width, 26f), owned + " of " + GauntletRules.Forms + " forms", 16, White(0.85f), TextAnchor.MiddleRight);
            ArmKind main = InHand(true), off = InHand(false);
            DrawHand(CrystalPageLayout.Hand(r, 0), 0, main, narrow);
            DrawHand(CrystalPageLayout.Hand(r, 1), 1, off, narrow);
            for (int i = 0; i < GauntletRules.Forms; i++) DrawForm(CrystalPageLayout.Form(r, i), (ArmKind)i, main, off, narrow);
            DrawFormNote(CrystalPageLayout.FormNote(r), _formChosen ? _form : (_hand == 0 ? main : off), main, off, narrow);
        }

        private static int Points(ArmKind k)
        {
            int[] use = Battle().FormUse;
            return use != null && (int)k < use.Length ? use[(int)k] : 0;
        }

        /// <summary>One hand. The chosen one takes the next form he presses.</summary>
        private static void DrawHand(Rect r, int hand, ArmKind form, bool narrow)
        {
            bool chosen = _hand == hand;
            WarFamily f = GauntletRules.Family(form);
            if (Cell(r, chosen, f, 1f)) { _hand = hand; _formChosen = false; }
            Color ink = chosen ? Color.black : Color.white;
            UIKit.Text(new Rect(r.x + 14f, r.y + 6f, r.width - 20f, 22f), hand == 0 ? "MAIN HAND" : "OFF HAND", 14, chosen ? ink : White(0.75f), TextAnchor.MiddleLeft, FontStyle.Bold, !chosen);
            UIKit.Text(new Rect(r.x + 14f, r.y + 26f, r.width - 20f, 26f), GauntletRules.Names[(int)form], narrow ? 17 : 20, chosen ? ink : Ink(f), TextAnchor.MiddleLeft, FontStyle.Bold, !chosen);
            UIKit.Text(new Rect(r.x + 14f, r.y + 50f, r.width - 20f, 18f), hand == 0 ? "attacks and leaves the mark" : "guards and sets it off", narrow ? 12 : 13, chosen ? ink : White(0.75f), TextAnchor.MiddleLeft, FontStyle.Normal, !chosen);
        }

        /// <summary>One form: its mastery when he owns it (a press puts it on), else where it is earned.</summary>
        private static void DrawForm(Rect r, ArmKind k, ArmKind main, ArmKind off, bool narrow)
        {
            int i = (int)k, points = Points(k), level = GauntletRules.Level(points);
            bool owned = OwnsForm(k), worn = owned && (k == main || k == off);
            WarFamily f = GauntletRules.Family(k);
            Color full = MarkFusionRules.FamilyColor(f);
            float x = r.x + 12f, w = r.width - 18f;
            if (Cell(r, false, f, owned ? 1f : 0.3f))
            {
                _form = k;
                _formChosen = true;
                if (owned)
                {
                    Wear(k, _hand == 0);
                    Say(GauntletRules.Names[i] + " is in your " + (_hand == 0 ? "main hand." : "off hand."));
                }
            }
            if (_formChosen && _form == k) UIKit.Frame(r, White(0.85f), 2f);
            else if (worn) UIKit.Frame(r, full, 2f);
            UIKit.Text(new Rect(x, r.y + 5f, w, 24f), GauntletRules.Names[i], narrow ? 13 : 16, Ink(f, owned ? 1f : 0.6f), TextAnchor.MiddleLeft, FontStyle.Bold);
            if (!owned)
            {
                UIKit.Text(new Rect(x, r.y + 31f, w, r.height - 34f), CrystalPageLayout.HowToEarn(GauntletRules.Source(k)), narrow ? 12 : 13, White(0.62f), TextAnchor.UpperLeft, FontStyle.Normal, true, true);
                return;
            }
            // Five stones for five levels of mastery; the bar below runs to the next one.
            float pip = Mathf.Min(24f, (w - 16f) / GauntletRules.MasteryLevels);
            for (int l = 0; l < GauntletRules.MasteryLevels; l++)
            {
                Rect stone = new Rect(x + l * (pip + 4f), r.y + 33f, pip, 10f);
                UIKit.Rect(stone, l < level ? full : new Color(0f, 0f, 0f, 0.55f));
                UIKit.Frame(stone, White(l < level ? 0.7f : 0.3f), 1f);
            }
            UIKit.Bar(new Rect(x, r.y + 48f, w, 5f), GauntletRules.Progress(points), Ink(f), new Color(0f, 0f, 0f, 0.55f));
            UIKit.Text(new Rect(x, r.y + 56f, w, 20f), level >= GauntletRules.MasteryLevels ? "mastered" : points + " of " + GauntletRules.PointsFor(level + 1), narrow ? 12 : 13, White(0.8f), TextAnchor.MiddleLeft);
            if (worn) UIKit.Text(new Rect(x, r.yMax - 23f, w, 18f), k == main ? "MAIN HAND" : "OFF HAND", 12, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
        }

        /// <summary>What the form pressed last does, and how it grows or where it is earned.</summary>
        private static void DrawFormNote(Rect r, ArmKind k, ArmKind main, ArmKind off, bool narrow)
        {
            WarFamily f = GauntletRules.Family(k);
            bool owned = OwnsForm(k);
            int points = Points(k), level = GauntletRules.Level(points), size = narrow ? 14 : 16;
            float x = r.x + 14f, w = r.width - 24f;
            UIKit.Rect(r, UIKit.PanelLight);
            UIKit.Rect(new Rect(r.x, r.y, 5f, r.height), MarkFusionRules.FamilyColor(f));
            UIKit.Text(new Rect(x, r.y + 7f, w, 24f), GauntletRules.Names[(int)k], narrow ? 18 : 20, Ink(f), TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Text(new Rect(x, r.y + 7f, w, 24f), !owned ? "not yours yet" : (k == main ? "main hand" : (k == off ? "off hand" : "yours")), narrow ? 13 : 15, White(0.8f), TextAnchor.MiddleRight);
            string grows = !owned ? CrystalPageLayout.HowToEarn(GauntletRules.Source(k))
                         : level >= GauntletRules.MasteryLevels ? "You have mastered this form."
                         : "Level " + level + " of " + GauntletRules.MasteryLevels + ". Hits make it grow, heavy ones faster, marks you set off most.";
            UIKit.Text(new Rect(x, r.y + 35f, w, r.height - 41f), GauntletRules.Blurbs[(int)k] + "\n" + (owned ? "" : "<color=#FFD24D>") + grows + (owned ? "" : "</color>"), size, White(0.9f), TextAnchor.UpperLeft, FontStyle.Normal, true, true);
        }
    }
}
