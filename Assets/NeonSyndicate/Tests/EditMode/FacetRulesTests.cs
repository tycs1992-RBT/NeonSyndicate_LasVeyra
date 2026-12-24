using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>Run 3: the two facets of every crystal power, how they open, which one is chosen, and the sums they use.</summary>
    public sealed class FacetRulesTests
    {
        private static bool[] Every(bool on)
        {
            bool[] known = new bool[FacetRules.Powers];
            for (int i = 0; i < known.Length; i++) known[i] = on;
            return known;
        }

        [Test]
        public void EveryPowerHasTwoFacetsThatSayWhatTheyDo()
        {
            Assert.That(FacetRules.Powers, Is.EqualTo(Abilities.Spells.Length));
            Assert.That(FacetRules.Count, Is.EqualTo(34));
            HashSet<string> names = new HashSet<string>(), ids = new HashSet<string>();
            foreach (Spell s in Abilities.Spells) names.Add(s.Name);
            foreach (string strain in StrainRules.All) names.Add(StrainRules.NameOf(strain));
            foreach (SkillNode n in SkillDb.All) names.Add(n.Name);
            for (int p = 0; p < FacetRules.Powers; p++)
            {
                for (int f = 1; f <= FacetRules.PerPower; f++)
                {
                    FacetDef d = FacetRules.Of(p, f);
                    Assert.That(d, Is.Not.Null, p + "/" + f);
                    Assert.That(d.Power, Is.EqualTo(p), d.Id);
                    Assert.That(d.Facet, Is.EqualTo(f), d.Id);
                    Assert.That(ids.Add(d.Id), d.Id + " stands twice");
                    Assert.That(names.Add(d.Name), d.Name + " is already the name of a power, a skill, a Strain or a facet");
                    Assert.That(d.Name.Length, Is.InRange(4, 18), d.Name);
                    Assert.That(d.Line.Length, Is.InRange(20, FacetRules.LineLength), d.Name);
                    Assert.That(d.Line.EndsWith("."), d.Name);
                    foreach (char c in d.Name + d.Line) Assert.That((int)c, Is.InRange(32, 126), d.Name + " has a letter the font may not have");
                    Assert.That(FacetRules.Name(p, f), Is.EqualTo(d.Name));
                    Assert.That(FacetRules.Line(p, f), Is.EqualTo(d.Line));
                }
            }
        }

        [Test]
        public void ThereIsNothingOutsideTheTable()
        {
            Assert.That(FacetRules.Of(-1, 1), Is.Null);
            Assert.That(FacetRules.Of(FacetRules.Powers, 1), Is.Null);
            Assert.That(FacetRules.Of(0, 0), Is.Null);
            Assert.That(FacetRules.Of(0, 3), Is.Null);
            Assert.That(FacetRules.Name(3, 0), Is.Empty);
            Assert.That(FacetRules.Line(99, 1), Is.Empty);
            BattleSave b = new BattleSave();
            Assert.That(FacetRules.OpenByUse(b, 17), Is.EqualTo(0));
            Assert.That(FacetRules.Choose(b, -1, 1), Is.False);
            Assert.That(FacetRules.Chosen(b, 40), Is.EqualTo(0));
            Assert.That(FacetRules.Opened(null, 0, 1), Is.False);
            Assert.That(FacetRules.OpenByUse(null, 0), Is.EqualTo(0));
            Assert.That(FacetRules.Uses(null, 0), Is.EqualTo(0));
        }

        [Test]
        public void NumbersStayWithinTheLimits()
        {
            for (int p = 0; p < FacetRules.Powers; p++)
            {
                for (int f = 1; f <= FacetRules.PerPower; f++)
                {
                    FacetDef d = FacetRules.Of(p, f);
                    Assert.That(d.Many, Is.InRange(1, 14), d.Name + " puts too much on screen");
                    Assert.That(d.Reach, Is.GreaterThan(0f), d.Name);
                    Assert.That(d.Seconds, Is.InRange(0f, 12f), d.Name);
                    Assert.That(d.Share, Is.InRange(0f, 1.3f), d.Name);
                    Assert.That(d.End, Is.InRange(0f, 3f), d.Name);
                    // Nothing that lasts may ask for foes more often than four times a second (the gaze follows its own beat).
                    if (d.Seconds > 1f && d.Beat > 0f) Assert.That(d.Beat, Is.GreaterThanOrEqualTo(0.17f), d.Name);
                }
            }
        }

        [Test]
        public void UsingAPowerOpensItsFacetsOnce()
        {
            BattleSave b = new BattleSave();
            for (int i = 1; i <= 60; i++)
            {
                int opened = FacetRules.OpenByUse(b, CrystalPowerRules.VoltDash);
                Assert.That(opened, Is.EqualTo(i == FacetRules.FirstCasts ? 1 : i == FacetRules.SecondCasts ? 2 : 0), "cast " + i);
            }
            Assert.That(FacetRules.Uses(b, CrystalPowerRules.VoltDash), Is.EqualTo(60));
            Assert.That(FacetRules.Uses(b, CrystalPowerRules.NullDart), Is.EqualTo(0));
            Assert.That(FacetRules.Opened(b, CrystalPowerRules.VoltDash, 1) && FacetRules.Opened(b, CrystalPowerRules.VoltDash, 2));
            Assert.That(FacetRules.Opened(b, CrystalPowerRules.NullDart, 1), Is.False);
            // Opening one never chooses it: the power keeps working as the player knows it.
            Assert.That(FacetRules.Chosen(b, CrystalPowerRules.VoltDash), Is.EqualTo(0));
        }

        [Test]
        public void AStoneFoundBeforeTakesNothingAway()
        {
            BattleSave b = new BattleSave();
            Assert.That(FacetRules.Open(b, 4, 2));
            Assert.That(FacetRules.Open(b, 4, 2), Is.False, "a second time changes nothing");
            int first = 0, second = 0;
            for (int i = 1; i <= FacetRules.SecondCasts + 5; i++)
            {
                int opened = FacetRules.OpenByUse(b, 4);
                if (opened == 1) first = i;
                if (opened == 2) second = i;
            }
            Assert.That(first, Is.EqualTo(FacetRules.FirstCasts));
            Assert.That(second, Is.EqualTo(0));
        }

        [Test]
        public void OnlyAnOpenFacetCanBeChosen()
        {
            BattleSave b = new BattleSave();
            Assert.That(FacetRules.Choose(b, 0, 1), Is.False);
            Assert.That(FacetRules.Chosen(b, 0), Is.EqualTo(0));
            FacetRules.Open(b, 0, 1);
            Assert.That(FacetRules.Choose(b, 0, 2), Is.False);
            Assert.That(FacetRules.Choose(b, 0, 1));
            Assert.That(FacetRules.Choose(b, 0, 1), Is.False, "already chosen");
            Assert.That(FacetRules.Chosen(b, 0), Is.EqualTo(1));
            Assert.That(FacetRules.Choose(b, 0, 0), "back to the plain power");
            Assert.That(FacetRules.Chosen(b, 0), Is.EqualTo(0));
            // One facet for each power, each for itself.
            FacetRules.Open(b, 1, 2);
            FacetRules.Choose(b, 0, 1);
            FacetRules.Choose(b, 1, 2);
            Assert.That(FacetRules.Chosen(b, 0), Is.EqualTo(1));
            Assert.That(FacetRules.Chosen(b, 1), Is.EqualTo(2));
        }

        [Test]
        public void ABrokenSaveIsMended()
        {
            BattleSave b = new BattleSave { Facet = null, FacetOpen = new[] { 1, 7 }, PowerUse = new[] { -4, 50, 3 } };
            Assert.That(FacetRules.Chosen(b, 0), Is.EqualTo(0));
            Assert.That(FacetRules.Opened(b, 9, 1), Is.False);
            Assert.That(FacetRules.Uses(b, 9), Is.EqualTo(0));
            Assert.That(FacetRules.Fix(b));
            Assert.That(b.Facet.Length, Is.EqualTo(FacetRules.Powers));
            Assert.That(b.FacetOpen.Length, Is.EqualTo(FacetRules.Powers));
            Assert.That(b.PowerUse.Length, Is.EqualTo(FacetRules.Powers));
            Assert.That(b.FacetOpen[0], Is.EqualTo(1));
            Assert.That(b.FacetOpen[1], Is.EqualTo(3), "bits that mean nothing are dropped");
            Assert.That(b.PowerUse[0], Is.EqualTo(0));
            Assert.That(b.PowerUse[1], Is.EqualTo(50));
            // A chosen facet that is not open counts as none.
            b.Facet[5] = 2;
            Assert.That(FacetRules.Chosen(b, 5), Is.EqualTo(0));
            FacetRules.Fix(b);
            Assert.That(b.Facet[5], Is.EqualTo(0));
            Assert.That(FacetRules.Fix(null), Is.False);
        }

        [Test]
        public void ProgressIsSaidInPlainWords()
        {
            BattleSave b = new BattleSave();
            Assert.That(FacetRules.HowToOpen(b, 3, 1), Is.EqualTo("Use this power 12 times (0 of 12)"));
            for (int i = 0; i < 7; i++) FacetRules.OpenByUse(b, 3);
            Assert.That(FacetRules.HowToOpen(b, 3, 1), Is.EqualTo("Use this power 12 times (7 of 12)"));
            Assert.That(FacetRules.HowToOpen(b, 3, 2), Is.EqualTo("Use this power 40 times (7 of 40)"));
            Assert.That(FacetRules.Progress(b, 3, 2), Is.EqualTo(7f / 40f).Within(0.001f));
            FacetRules.Open(b, 3, 2);
            Assert.That(FacetRules.Progress(b, 3, 2), Is.EqualTo(1f));
        }

        [Test]
        public void AStoneOpensAClosedFacetOfAKnownPower()
        {
            BattleSave b = new BattleSave();
            bool[] known = Every(false);
            int power, facet;
            Assert.That(FacetRules.OpenByStone(b, known, 0.5f, out power, out facet), Is.False, "no power, no facet");
            known[2] = known[8] = true;
            Assert.That(FacetRules.Closed(b, known), Is.EqualTo(4));
            Assert.That(FacetRules.OpenByStone(b, known, 0f, out power, out facet));
            Assert.That(power * 10 + facet, Is.EqualTo(21));
            Assert.That(FacetRules.OpenByStone(b, known, 1f, out power, out facet));
            Assert.That(power * 10 + facet, Is.EqualTo(82));
            Assert.That(FacetRules.OpenByStone(b, known, 0.49f, out power, out facet));
            Assert.That(power * 10 + facet, Is.EqualTo(22));
            Assert.That(FacetRules.OpenByStone(b, known, 0.49f, out power, out facet));
            Assert.That(power * 10 + facet, Is.EqualTo(81));
            Assert.That(FacetRules.Closed(b, known), Is.EqualTo(0));
            Assert.That(FacetRules.OpenByStone(b, known, 0.2f, out power, out facet), Is.False, "nothing is left");
            for (int i = 0; i < FacetRules.Powers; i++) if (i != 2 && i != 8) Assert.That(b.FacetOpen[i], Is.EqualTo(0));
        }

        [Test]
        public void StonesReachEveryFacetInTheEnd()
        {
            BattleSave b = new BattleSave();
            bool[] known = Every(true);
            int power, facet, found = 0;
            while (FacetRules.OpenByStone(b, known, (found * 0.37f) % 1f, out power, out facet)) found++;
            Assert.That(found, Is.EqualTo(FacetRules.Count));
            Assert.That(FacetRules.ChampionStone, Is.LessThan(FacetRules.BossStone));
            Assert.That(FacetRules.VaultStone, Is.LessThan(0.5f), "a stone is a rare find");
        }

        [Test]
        public void EveryFacetLeavesTheMarkOfItsFamily()
        {
            for (int p = 0; p < FacetRules.Powers; p++)
            {
                int like = FacetRules.MarksLike(p);
                ResonanceState mark = ResonanceRules.StateForSpell(Abilities.Spells[like].Id);
                Assert.That(mark, Is.EqualTo(MarkFusionRules.MarkOf(CrystalPowerRules.FamilyOf(p))), Abilities.Spells[p].Name);
                Assert.That(FacetRules.Worth(p, true), Is.GreaterThanOrEqualTo(FacetRules.Worth(p, false)));
                Assert.That(FacetRules.Worth(p, false), Is.InRange(10f, 210f));
            }
        }

        [Test]
        public void TheRingAndTheRainSpreadEvenly()
        {
            Vector3 sum = Vector3.zero;
            for (int i = 0; i < 12; i++)
            {
                Vector3 way = FacetRules.RingWay(i, 12, 17f);
                Assert.That(way.magnitude, Is.EqualTo(1f).Within(0.001f));
                Assert.That(way.y, Is.EqualTo(0f));
                sum += way;
            }
            Assert.That(sum.magnitude, Is.LessThan(0.001f));
            Assert.That(FacetRules.RainPlace(0, 5, 6f, 40f), Is.EqualTo(Vector3.zero));
            for (int i = 1; i < 5; i++) Assert.That(FacetRules.RainPlace(i, 5, 6f, 40f).magnitude, Is.EqualTo(6f).Within(0.001f));
            Assert.That(Vector3.Distance(FacetRules.RainPlace(1, 5, 6f, 40f), FacetRules.RainPlace(3, 5, 6f, 40f)), Is.EqualTo(12f).Within(0.01f));
        }

        [Test]
        public void AWellDragsFromOutsideAndLetsGoInTheMiddle()
        {
            Assert.That(FacetRules.Drag(0.5f, 9f, 4f), Is.EqualTo(0f));
            Assert.That(FacetRules.Drag(9.5f, 9f, 4f), Is.EqualTo(0f));
            Assert.That(FacetRules.Drag(8f, 9f, 4f), Is.EqualTo(4f).Within(0.001f));
            Assert.That(FacetRules.Drag(2f, 9f, 4f), Is.InRange(1.4f, 3.9f));
            Assert.That(FacetRules.Charge(0f, 3f, 0.5f), Is.EqualTo(0.5f));
            Assert.That(FacetRules.Charge(1.5f, 3f, 0.5f), Is.EqualTo(0.75f).Within(0.001f));
            Assert.That(FacetRules.Charge(9f, 3f, 0.5f), Is.EqualTo(1f));
        }

        [Test]
        public void ANeedleLeavesTheWallItSkipsOff()
        {
            Vector3 off = FacetRules.Skip(new Vector3(1f, 0f, 1f).normalized, Vector3.back);
            Assert.That(off.x, Is.EqualTo(0.707f).Within(0.01f));
            Assert.That(off.z, Is.EqualTo(-0.707f).Within(0.01f));
            // Along the wall it is still turned a little away from it.
            Assert.That(Vector3.Dot(FacetRules.Skip(Vector3.right, Vector3.up), Vector3.up), Is.GreaterThan(0.1f));
            Assert.That(FacetRules.Skip(Vector3.forward, Vector3.zero).magnitude, Is.EqualTo(1f).Within(0.001f));
        }

        [Test]
        public void ALineKnowsWhoStandsOnIt()
        {
            Vector3 a = new Vector3(0f, 1f, 0f), b = new Vector3(0f, 1f, 10f);
            Assert.That(FacetRules.FromLine(new Vector3(0.5f, 1f, 5f), a, b), Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(FacetRules.FromLine(new Vector3(0f, 1f, 13f), a, b), Is.EqualTo(3f).Within(0.001f));
            Assert.That(FacetRules.FromLine(new Vector3(3f, 5f, 0f), a, a), Is.EqualTo(5f).Within(0.001f));
        }

        [Test]
        public void TheRocMeetsItsFoeHalfWay()
        {
            Vector3 from = new Vector3(0f, 9f, 0f), foe = new Vector3(6f, 1f, 2f), end = new Vector3(12f, 9f, 4f);
            Assert.That(FacetRules.Dive(from, foe, end, 0f), Is.EqualTo(from));
            Assert.That(Vector3.Distance(FacetRules.Dive(from, foe, end, 0.5f), foe), Is.LessThan(0.01f));
            Assert.That(Vector3.Distance(FacetRules.Dive(from, foe, end, 1f), end), Is.LessThan(0.01f));
        }
    }
}
