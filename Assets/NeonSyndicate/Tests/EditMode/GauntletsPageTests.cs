using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The GAUNTLETS page and the ways the forms are earned: every form has a source and words that fit their boxes, the
    /// bosses of the table exist, the Forge's prices can be paid after an hour with one crew, and no piece of the page lies
    /// over another or leaves it, on a 1920 by 1080 and a 1280 by 720 screen and on wider and narrower ones.
    /// </summary>
    public sealed class GauntletsPageTests
    {
        private static IEnumerable<Rect> Bodies()
        {
            // The pause menu gives a page this rectangle (MenuSystem.DrawPause), with one or two rows of tabs above it.
            int[][] screens = { new[] { 1920, 1080 }, new[] { 1280, 720 }, new[] { 2560, 1080 }, new[] { 1440, 1080 }, new[] { 1680, 1050 } };
            foreach (int[] s in screens)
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

        private static void Apart(IList<Rect> all, string what)
        {
            for (int i = 0; i < all.Count; i++)
                for (int k = i + 1; k < all.Count; k++)
                {
                    Rect a = all[i], b = all[k];
                    bool over = a.xMin < b.xMax - 0.1f && b.xMin < a.xMax - 0.1f && a.yMin < b.yMax - 0.1f && b.yMin < a.yMax - 0.1f;
                    Assert.That(over, Is.False, what + ": piece " + i + " lies over piece " + k);
                }
        }

        [Test]
        public void EveryFormHasASourceAndWordsThatFit()
        {
            for (int i = 0; i < GauntletRules.Forms; i++)
            {
                ArmKind k = (ArmKind)i;
                string name = GauntletRules.Names[i];
                foreach (string text in new[] { FormEarnRules.Short(k), FormEarnRules.Where(k), FormEarnRules.Light(k), FormEarnRules.Heavy(k), FormEarnRules.Far(k) })
                {
                    Assert.That(string.IsNullOrEmpty(text), Is.False, name + " lacks a text");
                    foreach (char c in text) Assert.That(c >= ' ' && c < 127, Is.True, name + ": only plain letters, in '" + text + "'");
                }
                Assert.That(FormEarnRules.Short(k).Length, Is.LessThanOrEqualTo(FormEarnRules.ShortMax), name + ": " + FormEarnRules.Short(k));
                Assert.That(FormEarnRules.Where(k).Length, Is.LessThanOrEqualTo(FormEarnRules.WhereMax), name + ": " + FormEarnRules.Where(k));
                Assert.That(FormEarnRules.Light(k).Length, Is.LessThanOrEqualTo(FormEarnRules.WordsMax), name);
                Assert.That(FormEarnRules.Heavy(k).Length, Is.LessThanOrEqualTo(FormEarnRules.WordsMax), name);
                Assert.That(FormEarnRules.Far(k).Length, Is.LessThanOrEqualTo(FormEarnRules.WordsMax), name);
                Assert.That(GauntletRules.Where(k), Is.EqualTo(FormEarnRules.Where(k)));
                FormSource source = GauntletRules.Source(k);
                Assert.That(FormEarnRules.BossOf(k).Length > 0, Is.EqualTo(source == FormSource.Boss), name + ": a named boss for a boss form, and only for one");
                Assert.That(FormEarnRules.Price(k) != null, Is.EqualTo(source == FormSource.Forge), name + ": a price for a Forge form, and only for one");
                string where = FormEarnRules.Where(k);
                if (source == FormSource.Story) StringAssert.Contains("story", where);
                if (source == FormSource.Trial) StringAssert.Contains("Proving Ring in front of Veyra Lofts", where);
                if (source == FormSource.Captain) StringAssert.Contains("keep captain", where);
                if (source == FormSource.Forge) StringAssert.Contains("Forge", where);
            }
            // The owner's list: whip from a captain, scythe and fans from bosses, maul, spear and hook from the Forge, claws and bow from trials.
            Assert.That(GauntletRules.Source(ArmKind.StormWhip), Is.EqualTo(FormSource.Captain));
            Assert.That(GauntletRules.Source(ArmKind.VoidScythe), Is.EqualTo(FormSource.Boss));
            Assert.That(GauntletRules.Source(ArmKind.GlassFans), Is.EqualTo(FormSource.Boss));
            Assert.That(GauntletRules.Source(ArmKind.EmberClaws), Is.EqualTo(FormSource.Trial));
            Assert.That(GauntletRules.Source(ArmKind.GlassBow), Is.EqualTo(FormSource.Trial));
        }

        [Test]
        public void TheBossesOfTheTableExistAndComeEarly()
        {
            HashSet<string> seen = new HashSet<string>();
            for (int i = 0; i < GauntletRules.Forms; i++)
            {
                string id = FormEarnRules.BossOf((ArmKind)i);
                if (id.Length == 0) continue;
                BossEntry e = BossCatalog.Find(id);
                Assert.That(e, Is.Not.Null, id + " is not in the boss catalog");
                Assert.That(e.Kind, Is.EqualTo(BossKind.Arena), id + " is one of the first arena bosses");
                Assert.That(e.Index, Is.LessThan(2), id + " stands in the first half of the game");
                Assert.That(seen.Add(id), Is.True, id + " gives two forms");
                StringAssert.Contains(e.Title, FormEarnRules.Where((ArmKind)i), "the page names the boss");
                Assert.That(FormEarnRules.FormOf(id, false), Is.EqualTo(i));
            }
            Assert.That(seen.Count, Is.EqualTo(2));
            BossEntry first = BossCatalog.Find(FormEarnRules.FirstKeep);
            Assert.That(first, Is.Not.Null);
            Assert.That(first.Kind, Is.EqualTo(BossKind.Keep));
            StringAssert.Contains(first.Title, FormEarnRules.Where(ArmKind.StormWhip), "the page names the first captain");
            for (int i = BossCatalog.FirstKeep; i < BossCatalog.All.Length; i++)
                Assert.That(FormEarnRules.FormOf(BossCatalog.All[i].Id, true), Is.EqualTo((int)ArmKind.StormWhip), "every keep captain gives the whip");
            Assert.That(FormEarnRules.FormOf("nobody", false), Is.EqualTo(-1));
            Assert.That(FormEarnRules.FormOf("", true), Is.EqualTo(-1));
            Assert.That(FormEarnRules.FormOf(FormEarnRules.FirstKeep, false), Is.EqualTo(-1), "a keep's id is no named boss");
        }

        [Test]
        public void TheForgePricesCanBePaidAfterAnHourWithOneCrew()
        {
            int hour = FormEarnRules.HourOfOneCrew();
            Assert.That(hour, Is.InRange(40, 120));
            int made = 0;
            for (int i = 0; i < GauntletRules.Forms; i++)
            {
                ArmKind k = (ArmKind)i;
                CoreCost cost = FormEarnRules.Price(k);
                if (cost == null) continue;
                made++;
                Assert.That(cost.Money, Is.EqualTo(0), "crystals and finds, no money");
                Assert.That(cost.Materials[0].Key, Is.EqualTo(FamilyCrystals.Id(GauntletRules.Family(k))), "the crystals of its own family come first");
                Assert.That(cost.Materials[0].Value, Is.EqualTo(FormEarnRules.ForgeCrystals));
                Assert.That(cost.Materials[0].Value, Is.LessThanOrEqualTo(hour), "an hour with one crew pays for it");
                Assert.That(cost.Materials.Count - 1, Is.InRange(2, FormEarnRules.ForgeMaterialsMax), "two or three ordinary materials");
                for (int m = 1; m < cost.Materials.Count; m++)
                {
                    MaterialDef def = MaterialDb.Get(cost.Materials[m].Key);
                    Assert.That(def, Is.Not.Null, cost.Materials[m].Key + " is no material");
                    Assert.That(def.Rarity, Is.EqualTo(0), def.Name + " is a common find");
                    Assert.That(cost.Materials[m].Value, Is.InRange(1, 8));
                    WarFamily f;
                    Assert.That(FamilyCrystals.TryFamily(cost.Materials[m].Key, out f), Is.False, "only one kind of crystal");
                }
            }
            Assert.That(made, Is.EqualTo(3));
        }

        [Test]
        public void EveryPieceOfThePageHasItsOwnPlace()
        {
            foreach (Rect body in Bodies())
            {
                string at = " at " + body.width + " by " + body.height;
                List<Rect> head = new List<Rect> { GauntletsPageLayout.Name(body), GauntletsPageLayout.Purse(body) };
                for (int i = 0; i < GauntletsPageLayout.Tabs; i++) head.Add(GauntletsPageLayout.Tab(body, i));
                foreach (Rect r in head) Inside(r, body, "head" + at);
                Apart(head, "head" + at);
                Rect purse = GauntletsPageLayout.Purse(body);
                List<Rect> cells = new List<Rect>();
                for (int i = 0; i < GauntletsPageLayout.Families; i++) cells.Add(GauntletsPageLayout.PurseCell(purse, i));
                foreach (Rect r in cells) { Inside(r, purse, "purse" + at); Assert.That(r.width, Is.GreaterThan(84f), "a count and its stone fit" + at); }
                Apart(cells, "purse" + at);

                Rect inside = GauntletsPageLayout.Inside(body), left = GauntletsPageLayout.Left(body), middle = GauntletsPageLayout.Middle(body), right = GauntletsPageLayout.Right(body);
                Assert.That(inside.y, Is.GreaterThanOrEqualTo(GauntletsPageLayout.Tab(body, 0).yMax), "the head stands over the columns");
                foreach (Rect column in new[] { left, middle, right }) Inside(column, inside, "column" + at);
                Apart(new List<Rect> { left, middle, right }, "columns" + at);

                // The two arms.
                List<Rect> arms = new List<Rect> { GauntletsPageLayout.Arm(left, 0), GauntletsPageLayout.Arm(left, 1), GauntletsPageLayout.Swap(left) };
                foreach (Rect r in arms) Inside(r, left, "arm" + at);
                Apart(arms, "arms" + at);
                for (int hand = 0; hand < 2; hand++)
                {
                    Rect arm = GauntletsPageLayout.Arm(left, hand);
                    List<Rect> parts = new List<Rect> { GauntletsPageLayout.ArmCrystal(arm) };
                    for (int i = 0; i < 4; i++) parts.Add(GauntletsPageLayout.ArmLine(arm, i));
                    foreach (Rect r in parts) Inside(r, arm, "part of an arm" + at);
                    Apart(parts, "parts of an arm" + at);
                    Assert.That(GauntletsPageLayout.ArmLine(arm, 0).height, Is.GreaterThanOrEqualTo(50f), "a label and two lines of words" + at);
                    Assert.That(GauntletsPageLayout.ArmLine(arm, 0).width, Is.GreaterThanOrEqualTo(200f), "the words of an arm have room" + at);
                }

                // The twelve forms and the chosen one.
                List<Rect> forms = new List<Rect> { GauntletsPageLayout.Detail(middle), new Rect(middle.x, middle.y, middle.width, 24f) };
                for (int i = 0; i < GauntletsPageLayout.Families; i++) forms.Add(GauntletsPageLayout.Family(middle, i));
                for (int i = 0; i < GauntletRules.Forms; i++)
                {
                    Rect form = GauntletsPageLayout.Form(middle, i);
                    forms.Add(form);
                    Assert.That(form.width, Is.GreaterThanOrEqualTo(120f), "a form's card is wide enough" + at);
                    Assert.That(form.height, Is.GreaterThanOrEqualTo(116f), "a form's card is tall enough" + at);
                    Assert.That(form.x, Is.EqualTo(GauntletsPageLayout.Family(middle, i % 4).x).Within(0.01f), "a column is a family");
                }
                foreach (Rect r in forms) Inside(r, middle, "form" + at);
                Apart(forms, "forms" + at);
                Rect detail = GauntletsPageLayout.Detail(middle);
                Assert.That(detail.height, Is.GreaterThanOrEqualTo(240f), "the chosen form has room for its words and buttons" + at);
                List<Rect> buttons = new List<Rect>();
                for (int i = 0; i < GauntletsPageLayout.DetailButtons; i++) buttons.Add(GauntletsPageLayout.DetailButton(detail, i));
                foreach (Rect r in buttons) { Inside(r, detail, "button" + at); Assert.That(r.width, Is.GreaterThanOrEqualTo(120f), "a button holds its words" + at); }
                Apart(buttons, "buttons" + at);
                Assert.That(buttons[0].y, Is.GreaterThanOrEqualTo(detail.y + 160f), "the buttons stand below the words" + at);

                // Core, sockets, powers.
                Rect core = GauntletsPageLayout.Core(right);
                List<Rect> side = new List<Rect> { core, GauntletsPageLayout.SocketHead(right), GauntletsPageLayout.PowerHead(right), GauntletsPageLayout.PowerFoot(right) };
                for (int i = 0; i < ResonatorRules.MaxSockets; i++) side.Add(GauntletsPageLayout.Socket(right, i));
                for (int i = 0; i < GauntletsPageLayout.Powers; i++) side.Add(GauntletsPageLayout.Power(right, i));
                foreach (Rect r in side) Inside(r, right, "piece of the right column" + at);
                Apart(side, "right column" + at);
                Assert.That(GauntletsPageLayout.Power(right, 0).height, Is.GreaterThanOrEqualTo(30f), "a power and its facet are two lines" + at);
                Assert.That(GauntletsPageLayout.Socket(right, 0).width, Is.GreaterThanOrEqualTo(56f), "a socket holds its stone" + at);
                List<Rect> inCore = new List<Rect> { new Rect(core.x + 14f, core.y + 8f, core.width - 28f, 24f), GauntletsPageLayout.CoreNext(core), GauntletsPageLayout.CoreButton(core) };
                for (int i = 0; i < GauntletsPageLayout.PricePieces; i++) inCore.Add(GauntletsPageLayout.CorePrice(core, i));
                foreach (Rect r in inCore) Inside(r, core, "piece of the core" + at);
                Apart(inCore, "core" + at);
                for (int i = 0; i < ResonatorRules.MaxCore; i++)
                {
                    Rect stone = GauntletsPageLayout.CoreStone(core, i);
                    Inside(stone, core, "stone of the core" + at);
                    Assert.That(stone.yMin, Is.GreaterThanOrEqualTo(core.y + 32f), "the stones stand below the heading" + at);
                    Assert.That(stone.yMax, Is.LessThanOrEqualTo(GauntletsPageLayout.CoreNext(core).y), "and over the next level" + at);
                    if (i > 0) Assert.That(stone.height, Is.GreaterThan(GauntletsPageLayout.CoreStone(core, i - 1).height), "the stones grow");
                }

                // The CRYSTALS sub tab: the pieces of the old page keep the room they had.
                Rect cl = GauntletsPageLayout.CrystalsLeft(body), cr = GauntletsPageLayout.CrystalsRight(body);
                Inside(cl, inside, "core column" + at);
                Inside(cr, inside, "power column" + at);
                Apart(new List<Rect> { cl, cr, new Rect(inside.x, inside.y, inside.width, GauntletsPageLayout.NoteHigh - 4f) }, "crystals" + at);
                Assert.That(cl.width, Is.GreaterThanOrEqualTo(CrystalPageLayout.Middle(body).width), "the Strains have at least the room they had" + at);
                Assert.That(cr.width, Is.GreaterThanOrEqualTo(CrystalPageLayout.Right(body).width), "the powers have at least the room they had" + at);
                Assert.That(CrystalPageLayout.Details(cl).height, Is.GreaterThan(150f), "the chosen Strain keeps its words" + at);
            }
        }

        [Test]
        public void TheMomentOfANewFormFitsTheScreen()
        {
            foreach (float[] s in new[] { new[] { 1920f, 1080f }, new[] { 1440f, 1080f }, new[] { 2560f, 1080f } })
            {
                Rect screen = new Rect(0f, 0f, s[0], s[1]), panel = FormMomentLayout.Panel(s[0], s[1]);
                Inside(panel, screen, "panel");
                List<Rect> parts = new List<Rect> { FormMomentLayout.Crystal(panel), FormMomentLayout.Words(panel) };
                for (int i = 0; i < 3; i++) parts.Add(FormMomentLayout.Button(panel, i));
                foreach (Rect r in parts) Inside(r, panel, "part of the moment");
                Apart(parts, "moment");
                Assert.That(FormMomentLayout.Words(panel).height, Is.GreaterThanOrEqualTo(272f), "name, line and special fit");
            }
        }

        [Test]
        public void ThePageStandsRightAfterGear()
        {
            int rank, gear;
            Assert.That(MenuGroups.Place(GauntletsPage.Title, GauntletsPage.PageOrder, out rank), Is.EqualTo(MenuGroups.Malik));
            MenuGroups.Place("GEAR", 0, out gear);
            Assert.That(rank, Is.EqualTo(gear + 1));
        }
    }
}
