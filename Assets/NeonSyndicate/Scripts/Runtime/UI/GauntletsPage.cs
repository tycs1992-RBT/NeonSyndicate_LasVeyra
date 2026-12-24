using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The pause tab GAUNTLETS: everything about the two crystal gauntlets in one place. Sub tab ARMS shows the two arms as
    /// large crystals, the twelve forms with their mastery (or the exact place where a missing one is earned), the core, its
    /// sockets and the seventeen powers in small. Sub tab CRYSTALS is what the old CRYSTALS tab was: the core, every Strain
    /// and both facets of every power. Sub tab SHELLS is the bag of loot gauntlets. The ARTIFACT socket under the core opens the
    /// shelf of the twelve (GauntletsPage.Artifact.cs). The page owns nothing; it asks Gauntlets, the war's book and the old page's pieces.
    /// Mouse, keyboard and controller all work: every piece that can be pressed takes the focus of PadNav.
    /// </summary>
    public static partial class GauntletsPage
    {
        /// <summary>The name of the tab (MenuSystem.OpenPage).</summary>
        public const string Title = "GAUNTLETS";
        /// <summary>The lowest order of all pages: it stands first, and MenuGroups puts it right after GEAR.</summary>
        public const int PageOrder = 0;
        /// <summary>A facet is changed at a shrine; from anywhere else the page only shows it.</summary>
        public const bool FacetsOnlyAtShrine = true;
        public const float ShrineReach = 14f;

        private static readonly string[] TabNames = { "ARMS", "CRYSTALS", "SHELLS" };
        private static readonly string[] Marks = { "Kindled", "Stormlit", "Unmoored", "Glassbound" };

        private static int _tab, _form = -1;

        /// <summary>Forgets what was looked at (called through CrystalWarStatics).</summary>
        public static void ResetStatics()
        {
            _tab = 0;
            _form = -1;
            _order = null;
            ResetShells();
            ResetArtifacts();
        }

        /// <summary>The tab for the pause menu. It takes the place of the old CRYSTALS tab.</summary>
        public static MenuPage Make()
        {
            CrystalPage.FacetBlock = FacetProblem;
            return new MenuPage { Title = Title, Order = PageOrder, Draw = Draw, Visible = delegate { return Game.Player != null; } };
        }

        /// <summary>Opens the pause menu on this page (for trying it out, and for other pages that point here).</summary>
        public static void DebugOpen()
        {
            _tab = 0;
            if (Game.Menus != null) Game.Menus.OpenPage(Title);
        }

        /// <summary>Opens the page on the core, the sockets and the Strains; slot chooses a socket (-1: none).</summary>
        public static void OpenCrystals(int slot = -1)
        {
            _tab = 1;
            CrystalPage.ChooseSocket(slot);
            if (Game.Menus != null) Game.Menus.OpenPage(Title);
        }

        /// <summary>True while he stands at a shrine, where facets are changed.</summary>
        public static bool AtShrine
        {
            get
            {
                if (Game.Progress == null || Game.Player == null) return false;
                Shrine s = Game.Progress.NearestShrine(Game.PlayerPosition, false);
                return s != null && (s.Position - Game.PlayerPosition).sqrMagnitude <= ShrineReach * ShrineReach;
            }
        }

        private static string FacetProblem()
        {
            return !FacetsOnlyAtShrine || AtShrine ? null : "Facets are changed at a shrine.";
        }

        // ================================================================== small helpers

        /// <summary>A family's colour, light enough for words on dark glass.</summary>
        private static Color Ink(WarFamily f, float strength = 1f)
        {
            Color c = Color.Lerp(CrystalUi.Family(f), Color.white, 0.25f);
            c.a = strength;
            return c;
        }

        private static Color White(float a) { return new Color(1f, 1f, 1f, a); }

        private static Color Faded(Color c, float a) { return new Color(c.r, c.g, c.b, c.a * a); }

        // ================================================================== the page

        /// <summary>Draws the whole page into a rectangle (UIKit's scaled space).</summary>
        public static void Draw(Rect body)
        {
            UIKit.Rect(body, UIKit.Panel);
            WarmIcons();
            bool narrow = GauntletsPageLayout.IsNarrow(body);
            UIKit.Text(GauntletsPageLayout.Name(body), Title, 30, CrystalUi.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            for (int i = 0; i < GauntletsPageLayout.Tabs; i++)
                if (UIKit.Button(GauntletsPageLayout.Tab(body, i), TabNames[i], _tab == i, 20)) { _tab = i; _shelfOpen = false; }
            DrawPurse(GauntletsPageLayout.Purse(body), narrow);
            if (_tab == 1) DrawCrystals(body, narrow);
            else if (_tab == 2) DrawShells(body, narrow);
            else if (ShelfShown) DrawShelf(body, narrow);
            else DrawArms(body, narrow);
        }

        /// <summary>The crystals he carries, one stone and one count for each family.</summary>
        private static void DrawPurse(Rect r, bool narrow)
        {
            for (int i = 0; i < FamilyCrystals.Families; i++)
            {
                WarFamily f = (WarFamily)i;
                Rect cell = GauntletsPageLayout.PurseCell(r, i);
                LookIcons.Draw(new Rect(cell.x, cell.y + 3f, 34f, 34f), IconKind.Crystal, i, f);
                UIKit.Text(new Rect(cell.x + 38f, cell.y, 46f, cell.height), FamilyCrystals.Count(f).ToString(), 22, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
                if (cell.width >= 150f) UIKit.Text(new Rect(cell.x + 84f, cell.y + 2f, cell.width - 86f, cell.height), MarkFusionRules.FamilyName(f), 16, Ink(f), TextAnchor.MiddleLeft);
            }
        }

        // ================================================================== sub tab CRYSTALS

        private static void DrawCrystals(Rect body, bool narrow)
        {
            Rect left = GauntletsPageLayout.CrystalsLeft(body), right = GauntletsPageLayout.CrystalsRight(body), inside = GauntletsPageLayout.Inside(body);
            string note = CrystalPage.Note;
            string plain = AtShrine || !FacetsOnlyAtShrine ? "You stand at a shrine: press an open facet to wear it." : "Press a Strain to read it, then put it into a socket. Facets are changed at a shrine.";
            Rect fusions = new Rect(inside.xMax - 170f, inside.y - 2f, 170f, 26f);
            UIKit.Text(new Rect(inside.x, inside.y - 2f, inside.width - 180f, 26f), note ?? plain, narrow ? 15 : 17, note != null ? CrystalUi.Gold : White(0.85f), TextAnchor.MiddleLeft);
            if (UIKit.Button(fusions, "ALL FUSIONS", false, 15) && Game.Menus != null) { Game.Menus.OpenPage("FUSIONS"); return; }
            CrystalPage.DrawCoreColumn(left, narrow);
            CrystalPage.DrawPowerColumn(right, narrow);
        }
    }
}
