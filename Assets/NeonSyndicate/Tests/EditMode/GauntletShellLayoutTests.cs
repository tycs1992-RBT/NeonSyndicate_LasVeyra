using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// Sub tab SHELLS of the GAUNTLETS page and the pickup card of the HUD: no piece lies over another or leaves its place,
    /// on a 1920 by 1080 and a 1280 by 720 screen and on wider and narrower ones; the card keeps clear of the speech box and
    /// the answers display; and a worth reads as percent with a sign.
    /// </summary>
    public sealed class GauntletShellLayoutTests
    {
        private static readonly int[][] Screens = { new[] { 1920, 1080 }, new[] { 1280, 720 }, new[] { 2560, 1080 }, new[] { 1440, 1080 }, new[] { 1680, 1050 } };

        private static IEnumerable<Rect> Bodies()
        {
            // The pause menu gives a page this rectangle (MenuSystem.DrawPause), with one or two rows of tabs above it.
            foreach (int[] s in Screens)
            {
                float scale = s[1] / 1080f, w = s[0] / scale, h = s[1] / scale;
                foreach (float top in new[] { 190f, 234f }) yield return new Rect(60f, top, w - 120f, h - 70f - top);
            }
        }

        private static void Inside(Rect piece, Rect whole, string what)
        {
            Assert.That(piece.width, Is.GreaterThan(1f), what + " has no width");
            Assert.That(piece.height, Is.GreaterThan(1f), what + " has no height");
            Assert.That(piece.xMin >= whole.xMin - 0.1f && piece.xMax <= whole.xMax + 0.1f && piece.yMin >= whole.yMin - 0.1f && piece.yMax <= whole.yMax + 0.1f, Is.True, what + " leaves its place: " + piece + " in " + whole);
        }

        private static bool Over(Rect a, Rect b)
        {
            return a.xMin < b.xMax - 0.1f && b.xMin < a.xMax - 0.1f && a.yMin < b.yMax - 0.1f && b.yMin < a.yMax - 0.1f;
        }

        private static void Apart(IList<Rect> all, string what)
        {
            for (int i = 0; i < all.Count; i++)
                for (int k = i + 1; k < all.Count; k++)
                    Assert.That(Over(all[i], all[k]), Is.False, what + ": piece " + i + " lies over piece " + k + ": " + all[i] + " and " + all[k]);
        }

        [Test]
        public void ThePageHasThreeTabsAndThePurseStillFits()
        {
            Assert.That(GauntletsPageLayout.Tabs, Is.EqualTo(3));
            foreach (Rect body in Bodies())
            {
                Rect purse = GauntletsPageLayout.Purse(body);
                Assert.That(purse.x, Is.GreaterThanOrEqualTo(GauntletsPageLayout.Tab(body, 2).xMax));
                Assert.That(GauntletsPageLayout.PurseCell(purse, 0).width, Is.GreaterThan(84f));
            }
        }

        [Test]
        public void EveryPieceOfTheBagHasItsOwnPlace()
        {
            foreach (Rect body in Bodies())
            {
                string at = " at " + body.width + " by " + body.height;
                Rect inside = GauntletsPageLayout.Inside(body), bag = GauntletShellLayout.Bag(body), compare = GauntletShellLayout.Compare(body);
                Inside(bag, inside, "bag" + at);
                Inside(compare, inside, "compare" + at);
                Inside(GauntletShellLayout.Empty(body), inside, "empty line" + at);
                Apart(new List<Rect> { bag, compare }, "halves" + at);
                Assert.That(bag.width, Is.GreaterThanOrEqualTo(560f), "the bag has room" + at);

                Rect grid = GauntletShellLayout.Grid(bag);
                List<Rect> pieces = new List<Rect> { GauntletShellLayout.BagHead(bag), GauntletShellLayout.Sort(bag), grid, GauntletShellLayout.ScrollBar(bag), GauntletShellLayout.BagFoot(bag) };
                for (int i = 0; i < GauntletShellLayout.Chips; i++)
                {
                    Rect chip = GauntletShellLayout.Chip(bag, i);
                    Assert.That(chip.width, Is.GreaterThanOrEqualTo(40f), "an icon of a form can be read" + at);
                    pieces.Add(chip);
                }
                foreach (Rect r in pieces) Inside(r, bag, "bag piece" + at);
                Apart(pieces, "bag" + at);

                int cols = GauntletShellLayout.Columns(bag), rows = GauntletShellLayout.Rows(bag);
                Assert.That(cols * rows, Is.GreaterThanOrEqualTo(24), "at least two dozen shells are seen at once" + at);
                List<Rect> cells = new List<Rect>();
                for (int i = 0; i < cols * rows; i++)
                {
                    Rect cell = GauntletShellLayout.Cell(bag, i);
                    Inside(cell, grid, "cell " + i + at);
                    Assert.That(cell.width, Is.GreaterThanOrEqualTo(GauntletShellLayout.CellWide - 0.1f), "a cell is wide enough" + at);
                    Assert.That(cell.height, Is.GreaterThanOrEqualTo(GauntletShellLayout.CellHigh - 0.1f), "a cell is high enough" + at);
                    cells.Add(cell);
                }
                Apart(cells, "cells" + at);
                Assert.That(GauntletShellLayout.MostScroll(bag, 0), Is.EqualTo(0));
                Assert.That(GauntletShellLayout.MostScroll(bag, cols * rows), Is.EqualTo(0), "a bag that fits does not move" + at);
                Assert.That(GauntletShellLayout.MostScroll(bag, cols * rows + 1), Is.EqualTo(1), "one more shell is one more row" + at);
                int most = GauntletShellLayout.MostScroll(bag, LootGauntletRules.MostInBag);
                Assert.That((most + rows) * cols, Is.GreaterThanOrEqualTo(LootGauntletRules.MostInBag), "the last shell of a full bag can be reached" + at);
            }
        }

        [Test]
        public void EveryPieceOfTheTwoCardsHasItsOwnPlace()
        {
            foreach (Rect body in Bodies())
            {
                string at = " at " + body.width + " by " + body.height;
                Rect compare = GauntletShellLayout.Compare(body);
                List<Rect> blocks = new List<Rect> { GauntletShellLayout.Card(compare, 0), GauntletShellLayout.Card(compare, 1), GauntletShellLayout.Note(compare, 0), GauntletShellLayout.Note(compare, 1) };
                for (int i = 0; i < GauntletShellLayout.Buttons; i++)
                {
                    Rect b = GauntletShellLayout.Button(compare, i);
                    Assert.That(b.width, Is.GreaterThanOrEqualTo(200f), "a button holds its words and its key" + at);
                    blocks.Add(b);
                }
                foreach (Rect r in blocks) Inside(r, compare, "block" + at);
                Apart(blocks, "blocks" + at);
                for (int side = 0; side < 2; side++)
                {
                    Rect card = GauntletShellLayout.Card(compare, side);
                    Assert.That(card.width, Is.GreaterThanOrEqualTo(320f), "a card is wide enough for a trait line" + at);
                    List<Rect> pieces = new List<Rect>
                    {
                        GauntletShellLayout.CardHead(card), GauntletShellLayout.CardIcon(card), GauntletShellLayout.CardName(card), GauntletShellLayout.CardUnder(card, 0),
                        GauntletShellLayout.CardUnder(card, 1), GauntletShellLayout.CardWorth(card), GauntletShellLayout.CardDiff(card, 0), GauntletShellLayout.CardDiff(card, 1),
                        GauntletShellLayout.Seal(card)
                    };
                    for (int row = 0; row < GauntletShellLayout.TraitRows; row++)
                    {
                        Rect t = GauntletShellLayout.Trait(card, row);
                        Assert.That(t.height, Is.GreaterThanOrEqualTo(76f), "a trait has room for its name and three lines" + at);
                        Rect icon = GauntletShellLayout.TraitIcon(t), name = GauntletShellLayout.TraitWords(t, 0), line = GauntletShellLayout.TraitWords(t, 1);
                        Inside(icon, t, "trait icon" + at);
                        Inside(name, t, "trait name" + at);
                        Inside(line, t, "trait line" + at);
                        Apart(new List<Rect> { icon, name, line }, "trait " + row + at);
                        Assert.That(line.width, Is.GreaterThanOrEqualTo(240f), "a trait line is wide enough" + at);
                        pieces.Add(t);
                    }
                    foreach (Rect r in pieces) Inside(r, card, "card piece" + at);
                    Apart(pieces, "card " + side + at);
                }
            }
        }

        [Test]
        public void ThePickupCardKeepsClearOfSpeechAndAnswers()
        {
            foreach (int[] s in Screens)
                foreach (float ui in new[] { 0.8f, 1f, 1.25f })
                {
                    float scale = s[1] / 1080f * ui, w = s[0] / scale, h = s[1] / scale;
                    Rect screen = new Rect(0f, 0f, w, h), answers = GauntletShellLayout.Answers(w, h);
                    foreach (bool named in new[] { false, true })
                    {
                        // Nobody speaks, a short line, and the tallest speech box there is (230 high over the cover panel).
                        foreach (float saidTop in new[] { 0f, h - 72f - 64f - 8f, h - 72f - 44f * 1.6f - 230f - 8f })
                        {
                            string at = " at " + w + " by " + h + (named ? " named" : "") + " said " + saidTop;
                            Rect card = GauntletShellLayout.Hud(w, h, named, saidTop);
                            Inside(card, screen, "pickup card" + at);
                            Assert.That(Over(card, answers), Is.False, "the card lies over the answers display" + at);
                            if (saidTop > 0f) Assert.That(card.yMax, Is.LessThanOrEqualTo(saidTop + 0.1f), "the card lies over the speech box" + at);
                            Assert.That(card.x, Is.GreaterThan(w * 0.5f + 60f), "the card stays out of the middle" + at);
                            List<Rect> pieces = new List<Rect>
                            {
                                GauntletShellLayout.HudIcon(card, named), GauntletShellLayout.HudLine(card, named, 0), GauntletShellLayout.HudLine(card, named, 1),
                                GauntletShellLayout.HudLine(card, named, 2), GauntletShellLayout.HudPrompt(card), GauntletShellLayout.HudBar(card)
                            };
                            if (named) pieces.Add(GauntletShellLayout.HudRule(card));
                            for (int i = 0; i < (named ? 2 : GauntletShellLayout.TraitRows); i++) pieces.Add(GauntletShellLayout.HudTrait(card, named, i));
                            foreach (Rect r in pieces) Inside(r, card, "card piece" + at);
                            Apart(pieces, "pickup card" + at);
                        }
                    }
                }
        }

        [Test]
        public void AWorthReadsAsPercentWithASign()
        {
            Assert.That(GauntletShellLayout.Percent(1f), Is.EqualTo(0));
            Assert.That(GauntletShellLayout.Percent(1.31f), Is.EqualTo(31));
            Assert.That(GauntletShellLayout.Signed(31), Is.EqualTo("+31%"));
            Assert.That(GauntletShellLayout.Signed(-5), Is.EqualTo("-5%"));
            Assert.That(GauntletShellLayout.Signed(0), Is.EqualTo("+0%"));
            Assert.That(GauntletShellLayout.Verdict(1.31f, 1.19f), Is.EqualTo(1));
            Assert.That(GauntletShellLayout.Verdict(1.19f, 1.31f), Is.EqualTo(-1));
            Assert.That(GauntletShellLayout.Verdict(1.312f, 1.31f), Is.EqualTo(0), "less than a whole percent is the same");
            // The numbers of the design page: level 20 Rare, level 40 Epic, level 60 Mythic.
            LootGauntletSave rare = LootGauntletRules.Make(1, ArmKind.Ember, Rarity.Rare, 20, false);
            LootGauntletSave epic = LootGauntletRules.Make(2, ArmKind.Ember, Rarity.Epic, 40, false);
            LootGauntletSave mythic = LootGauntletRules.Make(3, ArmKind.Ember, Rarity.Mythic, 60, false);
            Assert.That(GauntletShellLayout.Signed(GauntletShellLayout.Percent(LootGauntletRules.Worth(rare))), Is.EqualTo("+31%"));
            Assert.That(GauntletShellLayout.Signed(GauntletShellLayout.Percent(LootGauntletRules.Worth(epic))), Is.EqualTo("+60%"));
            Assert.That(GauntletShellLayout.Signed(GauntletShellLayout.Percent(LootGauntletRules.Worth(mythic))), Is.EqualTo("+97%"));
            Assert.That(GauntletShellLayout.Verdict(LootGauntletRules.Worth(epic), LootGauntletRules.Worth(null)), Is.EqualTo(1), "any shell beats a bare arm");
        }

        [Test]
        public void TheWordsOfEveryTraitAndRuleArePlainAndFit()
        {
            for (int i = 0; i < LootGauntletRules.Traits.Length; i++)
            {
                ShellTrait t = LootGauntletRules.Traits[i];
                foreach (string text in new[] { t.Name, t.Line })
                    foreach (char c in text) Assert.That(c >= ' ' && c < 127, Is.True, t.Name + ": only plain letters");
                Assert.That(t.Name.Length, Is.LessThanOrEqualTo(14), t.Name + " fits beside its icon");
                // Three lines of about 38 letters in the narrowest card.
                Assert.That(t.Line.Length, Is.LessThanOrEqualTo(110), t.Name + ": " + t.Line);
            }
            for (int i = 0; i < LootGauntletRules.Named.Length; i++)
            {
                NamedShell n = LootGauntletRules.Named[i];
                foreach (char c in n.Name + n.Rule) Assert.That(c >= ' ' && c < 127, Is.True, n.Name + ": only plain letters");
                Assert.That(n.Rule.Length, Is.LessThanOrEqualTo(80), n.Name + ": its rule fits two lines of the pickup card");
            }
        }
    }
}
