using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The eight Strains that answer the battle, the four family crystals that pay for them, the core levels 6 to 10 and the
    /// places on the CRYSTALS page, all without the engine. The effects themselves are not covered here.
    /// </summary>
    public sealed class BattleStrainTests
    {
        private static readonly WarFamily[] Families = { WarFamily.Ember, WarFamily.Storm, WarFamily.Void, WarFamily.Glass };

        private static SiegeBook Book() { return new SiegeBook(CrystalWarSiegeBookTests.ReadCatalog(), 61724); }

        // ================================================================== the family crystals

        [Test]
        public void EveryFamilyHasItsCrystalAllOfOneWorth()
        {
            Assert.That(FamilyCrystals.Families, Is.EqualTo(Families.Length));
            MaterialDef ember = MaterialDb.Get(FamilyCrystals.Id(WarFamily.Ember));
            Assert.That(FamilyCrystals.Id(WarFamily.Ember), Is.EqualTo("ember_crystal"), "saves hold this one already");
            HashSet<string> names = new HashSet<string>();
            foreach (WarFamily f in Families)
            {
                MaterialDef m = MaterialDb.Get(FamilyCrystals.Id(f));
                Assert.That(m, Is.Not.Null, f.ToString());
                Assert.That(m.Rarity, Is.EqualTo(ember.Rarity), m.Name);
                Assert.That(m.Value, Is.EqualTo(ember.Value), m.Name);
                Assert.That(m.Name, Is.EqualTo(f + " Crystal"));
                Assert.That(FamilyCrystals.Name(f), Is.EqualTo(m.Name));
                Assert.That(names.Add(m.Name), Is.True);
                WarFamily back;
                Assert.That(FamilyCrystals.TryFamily(m.Id, out back) && back == f, Is.True);
            }
            WarFamily none;
            Assert.That(FamilyCrystals.TryFamily("rift_shard", out none), Is.False);
            Assert.That(FamilyCrystals.TryFamily(null, out none), Is.False);
        }

        [Test]
        public void StrongerEnemiesLeaveMoreCrystals()
        {
            Assert.That(FamilyCrystals.Drop(FamilyCrystals.Ordinary, 0.2f), Is.EqualTo(1));
            Assert.That(FamilyCrystals.Drop(FamilyCrystals.Ordinary, 0.8f), Is.EqualTo(0));
            Assert.That(FamilyCrystals.Drop(FamilyCrystals.Elite, 0.99f), Is.EqualTo(2));
            Assert.That(FamilyCrystals.Drop(FamilyCrystals.Captain, 0.99f), Is.EqualTo(4));
            Assert.That(FamilyCrystals.Drop(FamilyCrystals.Boss, 0.99f), Is.EqualTo(10));
            Assert.That(FamilyCrystals.Drop(-3, 0f), Is.EqualTo(1), "an unknown tier counts as ordinary");
            Assert.That(FamilyCrystals.Drop(9, 0f), Is.EqualTo(10), "nothing is above a boss");
        }

        // ================================================================== the eight Strains

        [Test]
        public void EveryFamilyHasFourStrainsTwoOfThemForTheBattle()
        {
            int[] keeps = new int[4], battle = new int[4];
            for (int i = 0; i < StrainRules.All.Length; i++)
            {
                string id = StrainRules.All[i];
                bool answers = StrainBattleRules.Answers(id);
                Assert.That(answers, Is.EqualTo(i >= StrainRules.KeepStrains), id);
                Assert.That((int)StrainRules.FamilyOf(id), Is.EqualTo(i % 4), id + " stands in its family's column on the page");
                (answers ? battle : keeps)[(int)StrainRules.FamilyOf(id)]++;
                if (answers) Assert.That(StrainMoreRules.OnBurst(id), Is.False, id + " answers a move, not a mark");
            }
            Assert.That(keeps, Is.EqualTo(new[] { 2, 2, 2, 2 }));
            Assert.That(battle, Is.EqualTo(new[] { 2, 2, 2, 2 }));
            Assert.That(StrainBattleRules.Answers("nothing"), Is.False);
            Assert.That(StrainBattleRules.Answers(null), Is.False);
            Assert.That(StrainBattleRules.Of(StrainRules.Chainflare).Name, Is.Empty);
        }

        [Test]
        public void EachBattleStrainIsPaidInItsOwnFamilysCrystals()
        {
            HashSet<string> triggers = new HashSet<string>();
            int[] seen = new int[4];
            for (int i = 0; i < StrainRules.All.Length; i++)
            {
                string id = StrainRules.All[i];
                CoreCost price = StrainBattleRules.Price(id);
                if (i < StrainRules.KeepStrains) { Assert.That(price, Is.Null, id + " is a keep's echo and never for sale"); continue; }
                WarFamily f = StrainRules.FamilyOf(id);
                Assert.That(price, Is.Not.Null, id);
                Assert.That(price.Materials.Count, Is.EqualTo(1), id);
                Assert.That(price.Materials[0].Key, Is.EqualTo(FamilyCrystals.Id(f)), id);
                bool second = seen[(int)f]++ > 0;
                Assert.That(price.Materials[0].Value, Is.EqualTo(second ? 16 : 10), id);
                Assert.That(price.Money, Is.EqualTo(second ? 3000 : 1500), id);
                Assert.That(triggers.Add(StrainMoreRules.PowerOf(id)), Is.True, id + " shares its move with another");
                Assert.That(StrainBattleRules.Gap(id), Is.InRange(0f, 6f), id);
            }
            Assert.That(StrainBattleRules.Price("nothing"), Is.Null);
        }

        [Test]
        public void EchoesComeOneByOneAndNeverTwice()
        {
            List<string> owned = new List<string>(), carried = new List<string>(), order = new List<string>();
            for (int i = 0; i < 20; i++)
            {
                string next = StrainBattleRules.NextEcho(owned, carried, null);
                if (next == null) break;
                order.Add(next);
                if (i % 2 == 0) owned.Add(next); else carried.Add(next);
            }
            Assert.That(order.Count, Is.EqualTo(StrainRules.All.Length - StrainRules.KeepStrains));
            Assert.That(new HashSet<string>(order).Count, Is.EqualTo(order.Count));
            foreach (WarFamily f in Families)
            {
                string first = StrainBattleRules.NextEcho(null, null, f);
                Assert.That(StrainRules.FamilyOf(first), Is.EqualTo(f));
                string second = StrainBattleRules.NextEcho(new[] { first }, null, f);
                Assert.That(StrainRules.FamilyOf(second), Is.EqualTo(f));
                Assert.That(second, Is.Not.EqualTo(first));
                Assert.That(StrainBattleRules.NextEcho(new[] { first }, new[] { second }, f), Is.Null, "a family has two");
            }
        }

        [Test]
        public void TheBellRingsOnTheThirdMarkWithinTenSeconds()
        {
            StrainBattleRules.Bell bell = new StrainBattleRules.Bell();
            Assert.That(bell.Add(1f), Is.False);
            Assert.That(bell.Add(4f), Is.False);
            Assert.That(bell.Count(5f), Is.EqualTo(2));
            Assert.That(bell.Add(9f), Is.True, "three within ten seconds");
            Assert.That(bell.Count(9f), Is.EqualTo(0), "then it counts anew");
            Assert.That(bell.Add(20f), Is.False);
            Assert.That(bell.Add(29f), Is.False);
            Assert.That(bell.Add(31f), Is.False, "the first of them is too old");
            Assert.That(bell.Add(32f), Is.True);
            bell.Add(40f);
            bell.Add(41f);
            bell.Clear();
            Assert.That(bell.Add(42f), Is.False);
            Assert.That(bell.Add(1f), Is.False, "a clock that starts again never rings by itself");
            Assert.That(bell.Count(1f), Is.EqualTo(1));
        }

        [Test]
        public void TheNumbersOfTheEightStayInsideTheFight()
        {
            foreach (float damage in new[]
                     {
                         StrainBattleRules.RingDamage, StrainBattleRules.KilnDamage, StrainBattleRules.CurrentDamage, StrainBattleRules.SplitDamage,
                         StrainBattleRules.StoneDamage, StrainBattleRules.TollDamage
                     }) Assert.That(damage, Is.InRange(30f, 90f));
            // Every answer is seen within a second of its move.
            foreach (float wait in new[] { StrainBattleRules.KilnDelay, StrainBattleRules.StoneFall }) Assert.That(wait, Is.InRange(0f, 0.6f));
            Assert.That(StrainBattleRules.SplitReach / StrainBattleRules.SplitSpeed, Is.LessThan(1f));
            Assert.That(StrainBattleRules.RingReach, Is.GreaterThan(StrainBattleRules.RingRadius));
            Assert.That(StrainBattleRules.RingSeconds / StrainBattleRules.RingTick, Is.EqualTo(6f).Within(0.01f));
            Assert.That(StrainBattleRules.KinHero * StrainBattleRules.KinForm, Is.LessThan(0.25f), "a help, not a second life");
            Assert.That(StrainBattleRules.Leap(0), Is.EqualTo(1f));
            Assert.That(StrainBattleRules.Leap(1), Is.LessThan(1f));
            Assert.That(StrainBattleRules.Leap(99), Is.EqualTo(0.4f).Within(1e-4f));
            Assert.That(StrainBattleRules.Leap(-2), Is.EqualTo(1f));
        }

        [Test]
        public void EventHorizonAlsoWorksWithoutAGun()
        {
            Assert.That(StrainRules.HorizonHit(0f, 1f), Is.EqualTo(StrainRules.HorizonHandHit));
            Assert.That(StrainRules.HorizonHit(0f, 1.5f), Is.EqualTo(StrainRules.HorizonHandHit * 1.5f).Within(0.01f));
            Assert.That(StrainRules.HorizonHit(900f, 1f), Is.EqualTo(900f), "a heavy gun still counts for more");
            Assert.That(StrainRules.HorizonHit(float.NaN, float.NaN), Is.EqualTo(StrainRules.HorizonHandHit));
        }

        // ================================================================== the book

        [Test]
        public void AnotherEchoIsCarriedHomeLikeTheFirst()
        {
            SiegeBook b = Book();
            string echo = b.NextEcho(WarFamily.Storm);
            Assert.That(echo, Is.EqualTo(StrainRules.Crosscurrent));
            Assert.That(b.AddEcho(echo), Is.True);
            Assert.That(b.AddEcho(echo), Is.False, "never carried twice");
            Assert.That(b.AddEcho("nothing"), Is.False);
            Assert.That(b.AddEcho(null), Is.False);
            Assert.That(b.NextEcho(WarFamily.Storm), Is.EqualTo(StrainRules.Splitbolt));
            Assert.That(b.Owns(echo), Is.False, "not before it is infused");
            Assert.That(b.InfuseEcho(echo, true), Is.True);
            Assert.That(b.Owns(echo) && b.IsSocketed(echo), Is.True, "it takes a free socket");
            Assert.That(b.AddEcho(echo), Is.False, "never brought again once owned");
        }

        [Test]
        public void AStrainGrowsOnlyAtHomeAndNeverAKeeps()
        {
            SiegeBook b = Book();
            Assert.That(b.Grow(StrainRules.CinderRing, false), Is.False, "only at the core");
            Assert.That(b.Grow(StrainRules.Chainflare, true), Is.False, "a keep's echo is won, not bought");
            Assert.That(b.Grow("nothing", true), Is.False);
            Assert.That(b.StrainsOwned, Is.Empty);
            Assert.That(b.PendingEchoes, Is.Empty);
            int before = b.Revision;
            Assert.That(b.Grow(StrainRules.CinderRing, true), Is.True);
            Assert.That(b.Revision, Is.GreaterThan(before), "the page and the save hear of it");
            Assert.That(b.Owns(StrainRules.CinderRing) && b.IsSocketed(StrainRules.CinderRing), Is.True);
            Assert.That(b.PendingEchoes, Is.Empty);
            Assert.That(b.Grow(StrainRules.CinderRing, true), Is.False, "once is enough");
        }

        [Test]
        public void ASaveWithSixSocketsComesBackWhole()
        {
            SiegeBook a = Book();
            string[] six = { StrainRules.Kinlight, StrainRules.ThirdToll, StrainRules.CinderRing, StrainRules.Splitbolt, StrainRules.GlassTwin, StrainRules.Chainflare };
            foreach (string id in StrainRules.All) if (id != StrainRules.Fallstone) a.DebugGrantStrain(id);
            a.AddEcho(StrainRules.Fallstone);
            a.DebugSetCore(ResonatorRules.MaxCore);
            for (int i = 0; i < six.Length; i++) a.Socket(i, six[i]);
            SiegeBook b = Book();
            b.Restore(a.Capture());
            Assert.That(b.CoreLevel, Is.EqualTo(10));
            Assert.That(b.Sockets, Is.EqualTo(six));
            Assert.That(b.StrainsOwned.Count, Is.EqualTo(15));
            Assert.That(b.PendingEchoes, Is.EqualTo(new[] { StrainRules.Fallstone }));
        }

        // ================================================================== the core, levels 6 to 10

        [Test]
        public void TheFirstFiveLevelsAreWhatOldSavesPaidFor()
        {
            int[] money = { 1500, 3500, 7000, 12000 };
            float[] strength = { 1f, 1.15f, 1.15f, 1.3f, 1.3f };
            for (int level = 1; level <= 5; level++)
            {
                if (level < 5) Assert.That(ResonatorRules.CostFrom(level).Money, Is.EqualTo(money[level - 1]));
                Assert.That(ResonatorRules.StrengthFor(level), Is.EqualTo(strength[level - 1]).Within(1e-5f));
                Assert.That(ResonatorRules.MarkPower(level), Is.EqualTo(1f));
                Assert.That(ResonatorRules.BondRate(level), Is.EqualTo(1f));
                Assert.That(ResonatorRules.AnswerWindow(level), Is.EqualTo(1f));
                Assert.That(ResonatorRules.PowerEnergy(level), Is.EqualTo(0f));
            }
        }

        [Test]
        public void TheLastFiveLevelsArePaidWithAllFourFamilies()
        {
            int last = 0;
            for (int level = 5; level < ResonatorRules.MaxCore; level++)
            {
                CoreCost c = ResonatorRules.CostFrom(level);
                int each = c.Materials[0].Value;
                Assert.That(each, Is.GreaterThan(last), "level " + level);
                last = each;
                for (int i = 0; i < FamilyCrystals.Families; i++)
                {
                    Assert.That(c.Materials[i].Key, Is.EqualTo(FamilyCrystals.Id((WarFamily)i)));
                    Assert.That(c.Materials[i].Value, Is.EqualTo(each), "every family alike");
                }
                WarFamily none;
                Assert.That(c.Materials.Count, Is.EqualTo(FamilyCrystals.Families + 1));
                Assert.That(FamilyCrystals.TryFamily(c.Materials[FamilyCrystals.Families].Key, out none), Is.False, "and one rare find");
            }
            Assert.That(ResonatorRules.MarkPower(6), Is.EqualTo(1.1f).Within(1e-5f));
            Assert.That(ResonatorRules.PowerEnergy(7), Is.EqualTo(15f));
            Assert.That(ResonatorRules.BondRate(8), Is.EqualTo(1.2f).Within(1e-5f));
            Assert.That(ResonatorRules.AnswerWindow(9), Is.EqualTo(1.15f).Within(1e-5f));
            Assert.That(ResonatorRules.MarkPower(10), Is.EqualTo(1.2f).Within(1e-5f));
            for (int level = 1; level < ResonatorRules.MaxCore; level++)
            {
                Assert.That(ResonatorRules.MarkPower(level + 1), Is.GreaterThanOrEqualTo(ResonatorRules.MarkPower(level)));
                Assert.That(ResonatorRules.BondRate(level + 1), Is.GreaterThanOrEqualTo(ResonatorRules.BondRate(level)));
                Assert.That(ResonatorRules.AnswerWindow(level + 1), Is.GreaterThanOrEqualTo(ResonatorRules.AnswerWindow(level)));
                Assert.That(ResonatorRules.PowerEnergy(level + 1), Is.GreaterThanOrEqualTo(ResonatorRules.PowerEnergy(level)));
            }
        }

        // ================================================================== the page

        /// <summary>The pause body on wide, ordinary and narrow screens (UIKit's scaled space), once with a second row of tabs above it.</summary>
        private static readonly Rect[] Bodies =
        {
            new Rect(60f, 190f, 2320f, 820f), new Rect(60f, 190f, 1800f, 820f), new Rect(60f, 234f, 1800f, 776f), new Rect(60f, 190f, 1608f, 820f), new Rect(60f, 190f, 1320f, 820f)
        };

        private static void Inside(Rect inner, Rect outer, string what)
        {
            Assert.That(inner.width > 0f && inner.height > 0f, Is.True, what + " has a size");
            Assert.That(inner.xMin >= outer.xMin - 0.1f && inner.xMax <= outer.xMax + 0.1f && inner.yMin >= outer.yMin - 0.1f && inner.yMax <= outer.yMax + 0.1f, Is.True, what + ": " + inner + " in " + outer);
        }

        private static void Apart(List<Rect> all, string what)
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
        public void EveryPieceOfThePageHasItsOwnPlace()
        {
            foreach (Rect body in Bodies)
            {
                string at = " at " + body.width;
                Rect left = CrystalPageLayout.Left(body), middle = CrystalPageLayout.Middle(body), right = CrystalPageLayout.Right(body);
                foreach (Rect column in new[] { left, middle, right }) Inside(column, body, "column" + at);
                Apart(new List<Rect> { left, middle, right }, "columns" + at);
                Assert.That(middle.width, Is.GreaterThan(500f), "the core has room" + at);

                List<Rect> cells = new List<Rect> { CrystalPageLayout.Hand(left, 0), CrystalPageLayout.Hand(left, 1), CrystalPageLayout.FormNote(left) };
                Assert.That(CrystalPageLayout.FormNote(left).height, Is.GreaterThan(120f), "the chosen form has room for its words" + at);
                for (int i = 0; i < GauntletRules.Forms; i++)
                {
                    Rect form = CrystalPageLayout.Form(left, i);
                    Assert.That(form.height, Is.GreaterThan(84f), "a form has room for its lines" + at);
                    cells.Add(form);
                }
                foreach (Rect r in cells) Inside(r, left, "left" + at);
                Apart(cells, "left" + at);

                cells = new List<Rect> { CrystalPageLayout.Core(middle), CrystalPageLayout.Details(middle) };
                for (int i = 0; i < ResonatorRules.MaxSockets; i++) cells.Add(CrystalPageLayout.Socket(middle, i));
                for (int i = 0; i < StrainRules.All.Length; i++) cells.Add(CrystalPageLayout.Strain(middle, i));
                foreach (Rect r in cells) Inside(r, middle, "middle" + at);
                Apart(cells, "middle" + at);
                Assert.That(CrystalPageLayout.Details(middle).height, Is.GreaterThan(200f), "the chosen Strain has room for its words" + at);
                cells = new List<Rect> { CrystalPageLayout.CoreButton(middle) };
                for (int i = 0; i < 6; i++) cells.Add(CrystalPageLayout.Price(middle, i));
                foreach (Rect r in cells) Inside(r, CrystalPageLayout.Core(middle), "price" + at);
                Apart(cells, "price" + at);

                cells = new List<Rect> { CrystalPageLayout.PowerNote(right) };
                for (int i = 0; i < CrystalPageLayout.Powers; i++)
                {
                    Rect row = CrystalPageLayout.Power(right, i), one = CrystalPageLayout.Facet(row, 1), two = CrystalPageLayout.Facet(row, 2);
                    Assert.That(row.height, Is.GreaterThan(28f), "a power's row" + at);
                    Inside(one, row, "facet 1" + at);
                    Inside(two, row, "facet 2" + at);
                    Apart(new List<Rect> { one, two }, "facets" + at);
                    cells.Add(row);
                }
                foreach (Rect r in cells) Inside(r, right, "right" + at);
                Apart(cells, "right" + at);
            }
        }

        [Test]
        public void ThePageCountsWhatTheGameHas()
        {
            Assert.That(CrystalPageLayout.Powers, Is.EqualTo(CrystalPowerRules.Count));
            Assert.That(CrystalPageLayout.Powers, Is.EqualTo(new BattleSave().Facet.Length));
            Assert.That(CrystalPageLayout.Families * CrystalPageLayout.FormColumns, Is.EqualTo(GauntletRules.Forms));
            Assert.That(CrystalPageLayout.Families * CrystalPageLayout.StrainRows, Is.EqualTo(StrainRules.All.Length));
            foreach (FormSource s in (FormSource[])Enum.GetValues(typeof(FormSource)))
            {
                string how = CrystalPageLayout.HowToEarn(s);
                Assert.That(how.Length, Is.InRange(15, 60), how);
                foreach (char ch in how) Assert.That(ch < 128 && ch >= ' ', Is.True, how);
            }
        }

        [Test]
        public void ThePlainAnswersOfThePageSwapTheHandsAndKnowTheStory()
        {
            CrystalPage.ResetStatics();
            try
            {
                BattleSave b = new BattleSave();
                CrystalPage.Battle = delegate { return b; };
                Assert.That(CrystalPage.InHand(true), Is.EqualTo(ArmKind.Ember));
                Assert.That(CrystalPage.InHand(false), Is.EqualTo(ArmKind.Storm));
                CrystalPage.Wear(ArmKind.Storm, true);
                Assert.That(b.Main, Is.EqualTo((int)ArmKind.Storm));
                Assert.That(b.Off, Is.EqualTo((int)ArmKind.Ember), "the two change places");
                CrystalPage.Wear(ArmKind.Glass, false);
                Assert.That(b.Main, Is.EqualTo((int)ArmKind.Storm));
                Assert.That(b.Off, Is.EqualTo((int)ArmKind.Glass));
                CrystalPage.Wear(ArmKind.Glass, false);
                Assert.That(b.Main, Is.EqualTo((int)ArmKind.Storm), "the same form again changes nothing");
                Assert.That(CrystalPage.OwnsForm((ArmKind)9), Is.False);
                b.Forms = 1 << 9;
                Assert.That(CrystalPage.OwnsForm((ArmKind)9), Is.True, "a form that was earned");
                CrystalPage.ChooseFacet(3, 2);
                Assert.That(b.Facet[3], Is.EqualTo(2));
                CrystalPage.ChooseFacet(99, 1);
                Assert.That(CrystalPage.FacetText(0, 1), Is.EqualTo("Facet 1"));
            }
            finally { CrystalPage.ResetStatics(); }
            Assert.That(CrystalPage.Battle(), Is.Not.Null, "without a game the page still opens");
        }
    }
}
