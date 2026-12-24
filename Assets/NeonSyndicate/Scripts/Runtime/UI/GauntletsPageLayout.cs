using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Where everything stands on the GAUNTLETS page, free of the engine. The head carries the title, the three sub tabs and
    /// the purse. ARMS: left the two arms, in the middle the twelve forms in four columns (a column is a family) over the
    /// words about the chosen one, right the core, its sockets and the seventeen powers in small. CRYSTALS: the core with
    /// every Strain on the left, the powers with their facets on the right. SHELLS (the bag of loot gauntlets) stands in
    /// GauntletShellLayout. Nothing overlaps and nothing leaves the page,
    /// tested offline for wide, ordinary and narrow screens.
    /// </summary>
    public static class GauntletsPageLayout
    {
        /// <summary>Space around the page, between two columns and between two pieces.</summary>
        public const float Pad = 18f, Gutter = 20f, Gap = 8f;
        /// <summary>The head of the page, and the heading of a column.</summary>
        public const float Head = 62f, Title = 28f;
        public const int Tabs = 3, Families = 4, Tiers = 3, Powers = 17, PowerRows = 9, DetailButtons = 3, PricePieces = 6;
        /// <summary>Below this width the texts get smaller.</summary>
        public const float Narrow = 1500f;

        private const float SwapHigh = 42f, FamilyHigh = 24f, DetailLeast = 270f, CoreHigh = 200f, SocketHigh = 78f, FootHigh = 30f, ArtifactHigh = 62f;
        /// <summary>The line of words over the two columns of the CRYSTALS sub tab.</summary>
        public const float NoteHigh = 30f;

        /// <summary>True for a page so narrow that texts must shrink.</summary>
        public static bool IsNarrow(Rect body) { return body.width < Narrow; }

        /// <summary>The page without its margins and its head.</summary>
        public static Rect Inside(Rect body)
        {
            return new Rect(body.x + Pad, body.y + Head, body.width - Pad * 2f, body.height - Head - 12f);
        }

        // ------------------------------------------------------------------ the head

        /// <summary>The title at the left end of the head.</summary>
        public static Rect Name(Rect body) { return new Rect(body.x + Pad, body.y + 10f, 250f, 40f); }

        /// <summary>One of the three sub tabs (0 ARMS, 1 CRYSTALS, 2 SHELLS).</summary>
        public static Rect Tab(Rect body, int tab)
        {
            return new Rect(body.x + Pad + 262f + tab * 178f, body.y + 10f, 170f, 40f);
        }

        /// <summary>The purse of family crystals, at the right end of the head.</summary>
        public static Rect Purse(Rect body)
        {
            float x = Tab(body, Tabs - 1).xMax + 24f;
            return new Rect(x, body.y + 10f, body.xMax - Pad - x, 40f);
        }

        /// <summary>The count of one family inside the purse.</summary>
        public static Rect PurseCell(Rect purse, int family)
        {
            float w = Mathf.Min(170f, purse.width / Families);
            return new Rect(purse.xMax - (Families - family) * w, purse.y, w, purse.height);
        }

        // ------------------------------------------------------------------ ARMS: the columns

        /// <summary>The column of the two arms.</summary>
        public static Rect Left(Rect body)
        {
            Rect r = Inside(body);
            return new Rect(r.x, r.y, Mathf.Clamp(Mathf.Floor(r.width * 0.25f), 330f, 440f), r.height);
        }

        /// <summary>The column of the core, the sockets and the powers.</summary>
        public static Rect Right(Rect body)
        {
            Rect r = Inside(body);
            float w = Mathf.Clamp(Mathf.Floor(r.width * 0.29f), 380f, 520f);
            return new Rect(r.xMax - w, r.y, w, r.height);
        }

        /// <summary>The column of the twelve forms.</summary>
        public static Rect Middle(Rect body)
        {
            Rect l = Left(body), r = Right(body);
            float x = l.xMax + Gutter;
            return new Rect(x, l.y, r.x - Gutter - x, l.height);
        }

        // ------------------------------------------------------------------ ARMS: the two arms

        /// <summary>The card of one arm (0 the main hand, 1 the off hand).</summary>
        public static Rect Arm(Rect left, int hand)
        {
            float h = (left.height - SwapHigh - Gap * 2f) * 0.5f;
            return new Rect(left.x, left.y + hand * (h + Gap), left.width, h);
        }

        /// <summary>The large crystal inside the card of an arm.</summary>
        public static Rect ArmCrystal(Rect arm)
        {
            float w = arm.width < 400f ? 84f : 118f;
            return new Rect(arm.x + 10f, arm.y + 12f, w, arm.height - 24f);
        }

        /// <summary>One of the four lines about an arm (light, heavy, far move, special).</summary>
        public static Rect ArmLine(Rect arm, int line)
        {
            Rect c = ArmCrystal(arm);
            float top = arm.y + 98f, h = (arm.yMax - 8f - top) / 4f, x = c.xMax + 12f;
            return new Rect(x, top + line * h, arm.xMax - 10f - x, h);
        }

        /// <summary>The button that swaps the two hands, below both arms.</summary>
        public static Rect Swap(Rect left)
        {
            return new Rect(left.x, left.yMax - SwapHigh, left.width, SwapHigh);
        }

        // ------------------------------------------------------------------ ARMS: the twelve forms

        private static float FormHigh(Rect middle)
        {
            return Mathf.Clamp(Mathf.Floor((middle.height - Title - FamilyHigh - Gap * 2f - 10f - DetailLeast) / Tiers), 116f, 150f);
        }

        /// <summary>The name of a family over its column.</summary>
        public static Rect Family(Rect middle, int family)
        {
            float w = (middle.width + Gap) / Families - Gap;
            return new Rect(middle.x + family * (w + Gap), middle.y + Title, w, FamilyHigh);
        }

        /// <summary>One of the twelve forms: the column is its family, the row its tier.</summary>
        public static Rect Form(Rect middle, int form)
        {
            Rect f = Family(middle, form % Families);
            float h = FormHigh(middle);
            return new Rect(f.x, f.yMax + form / Families * (h + Gap), f.width, h);
        }

        /// <summary>Everything about the chosen form, below them all.</summary>
        public static Rect Detail(Rect middle)
        {
            float top = Form(middle, GauntletRules.Forms - 1).yMax + 10f;
            return new Rect(middle.x, top, middle.width, middle.yMax - top);
        }

        /// <summary>One of the three buttons at the foot of the chosen form (main hand, off hand, lesson).</summary>
        public static Rect DetailButton(Rect detail, int button)
        {
            float w = Mathf.Min(230f, (detail.width - 28f - Gap * (DetailButtons - 1)) / DetailButtons);
            return new Rect(detail.x + 14f + button * (w + Gap), detail.yMax - 52f, w, 42f);
        }

        // ------------------------------------------------------------------ ARMS: core, sockets, powers

        /// <summary>The core: its level, what the next one gives and costs.</summary>
        public static Rect Core(Rect right) { return new Rect(right.x, right.y, right.width, CoreHigh); }

        /// <summary>One of the ten stones of the core's level; they grow from left to right.</summary>
        public static Rect CoreStone(Rect core, int level)
        {
            float w = (core.width - 28f + 4f) / ResonatorRules.MaxCore - 4f, h = 12f + level * 2f;
            return new Rect(core.x + 14f + level * (w + 4f), core.y + 70f - h, w, h);
        }

        /// <summary>What the next level gives.</summary>
        public static Rect CoreNext(Rect core) { return new Rect(core.x + 14f, core.y + 76f, core.width - 28f, 42f); }

        /// <summary>The button that raises the core, or shows the way to it.</summary>
        public static Rect CoreButton(Rect core)
        {
            float w = core.width < 420f ? 132f : 160f;
            return new Rect(core.xMax - 14f - w, core.y + 130f, w, 50f);
        }

        /// <summary>One piece of the price (money first, then up to five materials): two beside each other.</summary>
        public static Rect CorePrice(Rect core, int piece)
        {
            float w = (CoreButton(core).x - 10f - (core.x + 14f)) * 0.5f;
            return new Rect(core.x + 14f + piece % 2 * w, core.y + 122f + piece / 2 * 23f, w - 6f, 23f);
        }

        /// <summary>The socket of the worn Artifact: a strip under the core. On a page too low for it, the free place behind the last power.</summary>
        public static Rect Artifact(Rect right)
        {
            return Tall(right) ? new Rect(right.x, Core(right).yMax + 8f, right.width, ArtifactHigh) : Power(right, Powers);
        }

        /// <summary>True when the right column has room for the strip of the Artifact (one row of tabs over the page).</summary>
        private static bool Tall(Rect right) { return right.height >= 740f; }

        /// <summary>The heading over the sockets.</summary>
        public static Rect SocketHead(Rect right) { return new Rect(right.x, Tall(right) ? Artifact(right).yMax + 8f : Core(right).yMax + 10f, right.width, 24f); }

        /// <summary>One socket of the core.</summary>
        public static Rect Socket(Rect right, int slot)
        {
            float w = (right.width + 6f) / ResonatorRules.MaxSockets - 6f;
            return new Rect(right.x + slot * (w + 6f), SocketHead(right).yMax, w, SocketHigh);
        }

        /// <summary>The heading over the powers.</summary>
        public static Rect PowerHead(Rect right) { return new Rect(right.x, Socket(right, 0).yMax + 10f, right.width, 24f); }

        /// <summary>One power with its facet: two columns, nine rows, sorted by family.</summary>
        public static Rect Power(Rect right, int place)
        {
            float top = PowerHead(right).yMax, h = (right.yMax - FootHigh - 4f - top) / PowerRows, w = (right.width - 6f) * 0.5f;
            return new Rect(right.x + place / PowerRows * (w + 6f), top + place % PowerRows * h, w, h - 3f);
        }

        /// <summary>The line below the powers that says where facets are changed.</summary>
        public static Rect PowerFoot(Rect right) { return new Rect(right.x, right.yMax - FootHigh, right.width, FootHigh); }

        // ------------------------------------------------------------------ CRYSTALS

        /// <summary>The powers with both facets of each, on the CRYSTALS sub tab.</summary>
        public static Rect CrystalsRight(Rect body)
        {
            Rect r = Inside(body);
            float w = Mathf.Clamp(Mathf.Floor(r.width * 0.36f), 420f, 660f);
            return new Rect(r.xMax - w, r.y + NoteHigh, w, r.height - NoteHigh);
        }

        /// <summary>The core with its sockets and every Strain, on the CRYSTALS sub tab.</summary>
        public static Rect CrystalsLeft(Rect body)
        {
            Rect r = Inside(body), p = CrystalsRight(body);
            return new Rect(r.x, p.y, p.x - Gutter - r.x, p.height);
        }
    }
}
