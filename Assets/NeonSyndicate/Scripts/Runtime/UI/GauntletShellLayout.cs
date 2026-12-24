using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Where everything about loot gauntlets (shells) stands, free of the engine: sub tab SHELLS of the GAUNTLETS page (left
    /// the bag as a grid under a row of form filters, right two cards beside each other, what he wears and what he picked,
    /// over three buttons and a note), the pickup card of the HUD, and the small words both use for a worth. Nothing overlaps
    /// and nothing leaves its place, tested offline for wide, ordinary and narrow screens.
    /// </summary>
    public static class GauntletShellLayout
    {
        /// <summary>The filters: all forms, then one for each of the twelve.</summary>
        public const int Chips = 13;
        public const int Buttons = 3, TraitRows = 3;
        /// <summary>A cell of the bag is at least this wide and about this high.</summary>
        public const float CellWide = 90f, CellHigh = 104f, CellGap = 6f;
        /// <summary>How long a button is held to break a shell down, and to wear one from the pickup card.</summary>
        public const float BreakHold = 0.7f, WearHold = 0.45f;
        /// <summary>How long the pickup card stays, and how many may wait behind it.</summary>
        public const float CardSeconds = 5f;
        public const int CardQueue = 8;

        private const float HeadHigh = 30f, FootHigh = 26f, BarWide = 10f, ButtonHigh = 46f, NoteHigh = 50f, CardGap = 12f, SealHigh = 58f;

        // ------------------------------------------------------------------ words

        /// <summary>A worth as whole percent over the bare arm: 1.31 gives 31.</summary>
        public static int Percent(float worth) { return Mathf.RoundToInt((worth - 1f) * 100f); }

        /// <summary>A number with its sign and the percent mark: "+31%", "-5%", "+0%".</summary>
        public static string Signed(int percent) { return (percent < 0 ? "-" : "+") + Mathf.Abs(percent) + "%"; }

        /// <summary>The one answer of a comparison: 1 better, -1 weaker, 0 the same.</summary>
        public static int Verdict(float picked, float worn)
        {
            int d = Percent(picked) - Percent(worn);
            return d > 0 ? 1 : d < 0 ? -1 : 0;
        }

        // ------------------------------------------------------------------ SHELLS: the two halves

        /// <summary>The right half: what he wears and what he picked.</summary>
        public static Rect Compare(Rect body)
        {
            Rect r = GauntletsPageLayout.Inside(body);
            float w = Mathf.Clamp(Mathf.Floor(r.width * 0.52f), 668f, 940f);
            return new Rect(r.xMax - w, r.y, w, r.height);
        }

        /// <summary>The left half: the bag.</summary>
        public static Rect Bag(Rect body)
        {
            Rect r = GauntletsPageLayout.Inside(body), c = Compare(body);
            return new Rect(r.x, r.y, c.x - GauntletsPageLayout.Gutter - r.x, r.height);
        }

        /// <summary>The one friendly line of an empty bag, in the middle of the page.</summary>
        public static Rect Empty(Rect body)
        {
            Rect r = GauntletsPageLayout.Inside(body);
            float w = Mathf.Min(900f, r.width - 40f);
            return new Rect(r.center.x - w * 0.5f, r.center.y - 110f, w, 220f);
        }

        // ------------------------------------------------------------------ SHELLS: the bag

        /// <summary>The heading of the bag with the count ("23 of 60").</summary>
        public static Rect BagHead(Rect bag) { return new Rect(bag.x, bag.y, bag.width - 190f, HeadHigh); }

        /// <summary>The button that changes the order.</summary>
        public static Rect Sort(Rect bag) { return new Rect(bag.xMax - 182f, bag.y, 182f, HeadHigh); }

        /// <summary>One filter: 0 shows all, 1 to 12 one form.</summary>
        public static Rect Chip(Rect bag, int chip)
        {
            float s = Mathf.Min(48f, Mathf.Floor((bag.width + 4f) / Chips - 4f));
            return new Rect(bag.x + chip * (s + 4f), bag.y + HeadHigh + 6f, s, s);
        }

        /// <summary>The room of the cells.</summary>
        public static Rect Grid(Rect bag)
        {
            float top = Chip(bag, 0).yMax + 8f;
            return new Rect(bag.x, top, bag.width - BarWide - 6f, bag.yMax - FootHigh - 4f - top);
        }

        /// <summary>How many cells stand beside each other, and how many rows are seen at once.</summary>
        public static int Columns(Rect bag) { return Mathf.Max(1, Mathf.FloorToInt((Grid(bag).width + CellGap) / (CellWide + CellGap))); }
        public static int Rows(Rect bag) { return Mathf.Max(1, Mathf.FloorToInt((Grid(bag).height + CellGap) / (CellHigh + CellGap))); }

        /// <summary>The cell at a place on the screen (0 is the first one that is seen).</summary>
        public static Rect Cell(Rect bag, int place)
        {
            Rect g = Grid(bag);
            int cols = Columns(bag), rows = Rows(bag);
            float w = (g.width + CellGap) / cols - CellGap, h = (g.height + CellGap) / rows - CellGap;
            return new Rect(g.x + place % cols * (w + CellGap), g.y + place / cols * (h + CellGap), w, h);
        }

        /// <summary>How many rows a bag of this many can be moved down at most.</summary>
        public static int MostScroll(Rect bag, int count)
        {
            int cols = Columns(bag);
            return Mathf.Max(0, (count + cols - 1) / cols - Rows(bag));
        }

        /// <summary>The thin bar right of the cells that shows where he is in a long bag.</summary>
        public static Rect ScrollBar(Rect bag)
        {
            Rect g = Grid(bag);
            return new Rect(bag.xMax - BarWide, g.y, BarWide, g.height);
        }

        /// <summary>The line of keys below the bag.</summary>
        public static Rect BagFoot(Rect bag) { return new Rect(bag.x, bag.yMax - FootHigh, bag.width, FootHigh); }

        // ------------------------------------------------------------------ SHELLS: the two cards

        /// <summary>One card: 0 what the form wears now (left), 1 the picked shell (right).</summary>
        public static Rect Card(Rect compare, int side)
        {
            float w = (compare.width - CardGap) * 0.5f;
            return new Rect(compare.x + side * (w + CardGap), compare.y, w, compare.height - ButtonHigh - NoteHigh - 16f);
        }

        /// <summary>The small heading of a card.</summary>
        public static Rect CardHead(Rect card) { return new Rect(card.x + 14f, card.y + 8f, card.width - 28f, 20f); }

        /// <summary>The large icon on its plate.</summary>
        public static Rect CardIcon(Rect card) { return new Rect(card.x + 14f, card.y + 34f, 112f, 112f); }

        /// <summary>The name, up to two lines.</summary>
        public static Rect CardName(Rect card)
        {
            float x = CardIcon(card).xMax + 12f;
            return new Rect(x, card.y + 34f, card.xMax - 12f - x, 58f);
        }

        /// <summary>The word of the rarity with the level, and under it the form.</summary>
        public static Rect CardUnder(Rect card, int line)
        {
            Rect n = CardName(card);
            return new Rect(n.x, n.yMax + 4f + line * 22f, n.width, 22f);
        }

        /// <summary>The worth as one big number.</summary>
        public static Rect CardWorth(Rect card) { return new Rect(card.x + 14f, card.y + 154f, card.width < 400f ? 160f : 200f, 76f); }

        /// <summary>The difference to the other card (green or red), and under it the one answer.</summary>
        public static Rect CardDiff(Rect card, int line)
        {
            float x = CardWorth(card).xMax + 6f;
            return new Rect(x, card.y + 166f + line * 32f, card.xMax - 12f - x, 30f);
        }

        /// <summary>One of the up to three traits: icon, name and one plain line.</summary>
        public static Rect Trait(Rect card, int row)
        {
            float top = card.y + 240f, h = Mathf.Min(86f, (card.yMax - 10f - SealHigh - top) / TraitRows);
            return new Rect(card.x + 12f, top + row * h, card.width - 24f, h - 4f);
        }

        /// <summary>The icon of a trait inside its row.</summary>
        public static Rect TraitIcon(Rect trait) { return new Rect(trait.x, trait.y + 2f, 44f, 44f); }

        /// <summary>The name of a trait (line 0) and what it does (line 1) inside its row.</summary>
        public static Rect TraitWords(Rect trait, int line)
        {
            float x = trait.x + 52f;
            return line == 0 ? new Rect(x, trait.y, trait.xMax - x, 22f) : new Rect(x, trait.y + 22f, trait.xMax - x, trait.height - 22f);
        }

        /// <summary>The foot of a card: where a sealed shell says how its form is earned.</summary>
        public static Rect Seal(Rect card) { return new Rect(card.x + 12f, card.yMax - 8f - SealHigh, card.width - 24f, SealHigh); }

        /// <summary>One of the three buttons under the cards (wear, favourite, break down).</summary>
        public static Rect Button(Rect compare, int button)
        {
            float w = (compare.width - GauntletsPageLayout.Gap * (Buttons - 1)) / Buttons;
            return new Rect(compare.x + button * (w + GauntletsPageLayout.Gap), compare.yMax - NoteHigh - 8f - ButtonHigh, w, ButtonHigh);
        }

        /// <summary>The two lines under the buttons: what breaking down gives, and what just happened.</summary>
        public static Rect Note(Rect compare, int line)
        {
            return new Rect(compare.x, compare.yMax - NoteHigh + line * NoteHigh * 0.5f, compare.width, NoteHigh * 0.5f);
        }

        // ------------------------------------------------------------------ the pickup card of the HUD

        /// <summary>The width and height of the pickup card: a named gauntlet gets a larger one.</summary>
        public static Vector2 HudSize(bool named) { return named ? new Vector2(470f, 306f) : new Vector2(400f, 224f); }

        /// <summary>
        /// The pickup card: at the right edge above the middle, where neither the speech box nor the answers display stand.
        /// saidTop is the top of the speech box (0: nobody speaks); the card moves up when a tall one would reach it.
        /// </summary>
        public static Rect Hud(float w, float h, bool named, float saidTop)
        {
            Vector2 s = HudSize(named);
            float y = h * 0.30f;
            float x = w - 40f - s.x;
            // On a narrow screen the card reaches the middle: there it ends above the answers display.
            Rect answers = Answers(w, h);
            if (x < answers.xMax) y = Mathf.Min(y, answers.y - 8f - s.y);
            if (saidTop > 0f) y = Mathf.Min(y, saidTop - 12f - s.y);
            return new Rect(x, Mathf.Max(12f, y), s.x, s.y);
        }

        /// <summary>The band in the lower middle where the answers display shows a Clash and a Catch.</summary>
        public static Rect Answers(float w, float h) { return new Rect(w * 0.5f - 236f, h * 0.62f, 472f, h * 0.16f); }

        /// <summary>The icon of the pickup card.</summary>
        public static Rect HudIcon(Rect card, bool named)
        {
            float s = named ? 92f : 72f;
            return new Rect(card.x + 18f, card.y + 14f, s, s);
        }

        /// <summary>The lines right of the icon: 0 the name, 1 rarity, form and level, 2 the worth against the worn one.</summary>
        public static Rect HudLine(Rect card, bool named, int line)
        {
            float x = HudIcon(card, named).xMax + 12f, top = card.y + (named ? 14f : 10f);
            float y = line == 0 ? top : line == 1 ? top + (named ? 36f : 30f) : top + (named ? 60f : 52f);
            return new Rect(x, y, card.xMax - 12f - x, line == 0 ? (named ? 36f : 30f) : line == 1 ? 22f : 32f);
        }

        /// <summary>The rule of a named gauntlet, in gold, under the icon.</summary>
        public static Rect HudRule(Rect card) { return new Rect(card.x + 18f, card.y + 114f, card.width - 36f, 50f); }

        /// <summary>One trait of the pickup card: a small icon and its name.</summary>
        public static Rect HudTrait(Rect card, bool named, int row)
        {
            return new Rect(card.x + 18f, card.y + (named ? 168f : 94f) + row * 26f, card.width - 36f, 24f);
        }

        /// <summary>The line that says which button wears it at once.</summary>
        public static Rect HudPrompt(Rect card) { return new Rect(card.x + 18f, card.yMax - 44f, card.width - 36f, 24f); }

        /// <summary>The bar at the foot: how long the card stays, or how far the button is held.</summary>
        public static Rect HudBar(Rect card) { return new Rect(card.x + 18f, card.yMax - 16f, card.width - 36f, 6f); }
    }
}
