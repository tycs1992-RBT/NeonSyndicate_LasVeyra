using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The six Fusions and Overtone: every pair of families, the numbers and their limits, the list of found ones and the first gun with an element.</summary>
    public class LookMarkFusionTests
    {
        private static readonly WarFamily[] All = { WarFamily.Ember, WarFamily.Storm, WarFamily.Void, WarFamily.Glass };
        private static readonly MarkFusionKind[] Six =
        {
            MarkFusionKind.PlasmaArc, MarkFusionKind.Shatterburst, MarkFusionKind.CinderVortex, MarkFusionKind.Railpull, MarkFusionKind.FlashFreeze, MarkFusionKind.CrystalPrison
        };

        [TestCase(WarFamily.Ember, WarFamily.Storm, MarkFusionKind.PlasmaArc)]
        [TestCase(WarFamily.Ember, WarFamily.Glass, MarkFusionKind.Shatterburst)]
        [TestCase(WarFamily.Ember, WarFamily.Void, MarkFusionKind.CinderVortex)]
        [TestCase(WarFamily.Storm, WarFamily.Void, MarkFusionKind.Railpull)]
        [TestCase(WarFamily.Storm, WarFamily.Glass, MarkFusionKind.FlashFreeze)]
        [TestCase(WarFamily.Void, WarFamily.Glass, MarkFusionKind.CrystalPrison)]
        public void EveryPairMakesItsFusionInBothOrders(WarFamily a, WarFamily b, MarkFusionKind kind)
        {
            Assert.AreEqual(kind, MarkFusionRules.Of(a, b));
            Assert.AreEqual(kind, MarkFusionRules.Of(b, a));
            WarFamily x, y;
            Assert.IsTrue(MarkFusionRules.Parents(kind, out x, out y));
            Assert.AreEqual(MarkFusionRules.Recipe(a, b), MarkFusionRules.Recipe(x, y));
        }

        [Test]
        public void TheSameFamilyTwiceIsOvertone()
        {
            foreach (WarFamily f in All)
            {
                Assert.AreEqual(MarkFusionKind.Overtone, MarkFusionRules.Of(f, f));
                Assert.AreEqual(MarkFusionKind.Overtone, MarkFusionRules.Of(MarkFusionRules.MarkOf(f), MarkFusionRules.ElementOf(f)));
            }
            WarFamily a, b;
            Assert.IsFalse(MarkFusionRules.Parents(MarkFusionKind.Overtone, out a, out b));
            Assert.IsFalse(MarkFusionRules.Parents(MarkFusionKind.None, out a, out b));
        }

        [Test]
        public void MarksAndGunsMapToTheSameFourFamilies()
        {
            Assert.AreEqual(MarkFusionKind.PlasmaArc, MarkFusionRules.Of(ResonanceState.Kindled, Element.Volt));
            Assert.AreEqual(MarkFusionKind.PlasmaArc, MarkFusionRules.Of(ResonanceState.Stormlit, Element.Ember));
            Assert.AreEqual(MarkFusionKind.Shatterburst, MarkFusionRules.Of(ResonanceState.Kindled, Element.Frost));
            Assert.AreEqual(MarkFusionKind.CinderVortex, MarkFusionRules.Of(ResonanceState.Unmoored, Element.Ember));
            Assert.AreEqual(MarkFusionKind.Railpull, MarkFusionRules.Of(ResonanceState.Unmoored, Element.Volt));
            Assert.AreEqual(MarkFusionKind.FlashFreeze, MarkFusionRules.Of(ResonanceState.Glassbound, Element.Volt));
            Assert.AreEqual(MarkFusionKind.CrystalPrison, MarkFusionRules.Of(ResonanceState.Glassbound, Element.Void));
            foreach (WarFamily f in All)
            {
                WarFamily m, g;
                Assert.IsTrue(MarkFusionRules.FamilyOf(MarkFusionRules.MarkOf(f), out m));
                Assert.IsTrue(MarkFusionRules.FamilyOf(MarkFusionRules.ElementOf(f), out g));
                Assert.AreEqual(f, m);
                Assert.AreEqual(f, g);
                Assert.AreEqual(WarFamilies.MarkName(f), ResonanceRules.StateName(MarkFusionRules.MarkOf(f)));
            }
        }

        [Test]
        public void WithoutAnElementOrAMarkThePlainBurstStays()
        {
            foreach (ResonanceState s in Enum.GetValues(typeof(ResonanceState)))
            {
                Assert.AreEqual(MarkFusionKind.None, MarkFusionRules.Of(s, Element.None));
                Assert.AreEqual(1f, MarkFusionRules.OvertoneFactor(s, Element.None));
            }
            foreach (Element e in Enum.GetValues(typeof(Element))) Assert.AreEqual(MarkFusionKind.None, MarkFusionRules.Of(ResonanceState.None, e));
            Assert.AreEqual(MarkFusionKind.None, MarkFusionRules.Of((WarFamily)7, WarFamily.Ember));
        }

        [Test]
        public void OvertoneIsAQuarterBiggerAndOnlyForTheSameFamily()
        {
            Assert.AreEqual(1.25f, MarkFusionRules.OvertoneFactor(ResonanceState.Kindled, Element.Ember), 1e-5f);
            Assert.AreEqual(1f, MarkFusionRules.OvertoneFactor(ResonanceState.Kindled, Element.Volt));
            Assert.AreEqual(2.5f * 1.25f, ResonanceRules.BurstDamageMultiplier(false) * MarkFusionRules.OvertoneFactor(ResonanceState.Stormlit, Element.Volt), 1e-4f);
        }

        [Test]
        public void ReachAndTargetsAreAsDesigned()
        {
            Assert.AreEqual(3, MarkFusionRules.Numbers(MarkFusionKind.PlasmaArc).Targets, "three more enemies");
            Assert.AreEqual(4, MarkFusionRules.Numbers(MarkFusionKind.Railpull).Targets, "five in line with the marked one");
            Assert.AreEqual(3, MarkFusionRules.Numbers(MarkFusionKind.FlashFreeze).Targets, "four with the marked one");
            Assert.AreEqual(8f, MarkFusionRules.Numbers(MarkFusionKind.CinderVortex).Reach);
            Assert.AreEqual(1.5f, MarkFusionRules.Numbers(MarkFusionKind.CinderVortex).Seconds);
            Assert.AreEqual(4f, MarkFusionRules.Numbers(MarkFusionKind.FlashFreeze).Seconds);
            Assert.AreEqual(4f, MarkFusionRules.Numbers(MarkFusionKind.CrystalPrison).Seconds);
            Assert.AreEqual(4, MarkFusionRules.MaxLive);
            Assert.LessOrEqual(MarkFusionRules.CalloutSeconds, 1.2f);
            foreach (MarkFusionKind k in Six)
            {
                MarkFusionNumbers n = MarkFusionRules.Numbers(k);
                Assert.Greater(n.Main, 0f, k.ToString());
                Assert.Greater(n.Others, 0f, k.ToString());
                Assert.LessOrEqual(n.Others, 0.7f, k + " never does more to a bystander than the burst did to the marked one");
                Assert.LessOrEqual(n.Targets, 8, k.ToString());
                Assert.LessOrEqual(n.Reach, 12f, k.ToString());
            }
        }

        [Test]
        public void BossesTakeDamageOnlyAndLessOfIt()
        {
            foreach (MarkFusionKind k in Six)
            {
                Assert.AreEqual(0f, MarkFusionRules.ControlSeconds(k, true, false), k + " never holds a boss");
                Assert.AreEqual(0f, MarkFusionRules.ControlSeconds(k, true, true));
                float main = MarkFusionRules.Numbers(k).Main;
                float boss = MarkFusionRules.Damage(200f, main, true);
                Assert.Greater(boss, 0f);
                Assert.Less(boss, MarkFusionRules.Damage(200f, main, false));
                Assert.LessOrEqual(boss, 200f * MarkFusionRules.BossShare + 0.01f, k + " on a boss stays below one burst hit");
            }
            Assert.Less(MarkFusionRules.ControlSeconds(MarkFusionKind.CrystalPrison, false, true), MarkFusionRules.ControlSeconds(MarkFusionKind.CrystalPrison, false, false));
        }

        [Test]
        public void DamageHasAFloorAndACeiling()
        {
            Assert.AreEqual(MarkFusionRules.Damage(MarkFusionRules.MinBase, 0.5f, false), MarkFusionRules.Damage(0f, 0.5f, false));
            Assert.AreEqual(MarkFusionRules.Damage(MarkFusionRules.MinBase, 0.5f, false), MarkFusionRules.Damage(float.NaN, 0.5f, false));
            Assert.AreEqual(MarkFusionRules.Damage(MarkFusionRules.MaxBase, 0.5f, false), MarkFusionRules.Damage(99999f, 0.5f, false));
            Assert.AreEqual(0f, MarkFusionRules.Damage(100f, -1f, false));
            Assert.AreEqual(60f, MarkFusionRules.Damage(100f, 0.6f, false), 0.001f);
        }

        [Test]
        public void OnlyCriticalHitsHurtAFrozenEnemyMore()
        {
            Assert.AreEqual(1f, MarkFusionRules.FrozenFactor(true, false, false));
            Assert.AreEqual(1f, MarkFusionRules.FrozenFactor(false, true, true));
            Assert.AreEqual(MarkFusionRules.FrozenCrit, MarkFusionRules.FrozenFactor(true, true, false));
            Assert.AreEqual(MarkFusionRules.FrozenCrit, MarkFusionRules.FrozenFactor(true, false, true));
            Assert.Greater(MarkFusionRules.FrozenCrit, 1f);
            Assert.Less(MarkFusionRules.StatueSeconds, MarkFusionRules.Numbers(MarkFusionKind.FlashFreeze).Seconds);
        }

        [Test]
        public void TheFoundListKeepsTenDifferentRecipes()
        {
            HashSet<int> seen = new HashSet<int>();
            int found = 0;
            for (int i = 0; i < 4; i++)
                for (int j = i; j < 4; j++)
                {
                    int r = MarkFusionRules.Recipe(All[i], All[j]);
                    Assert.IsTrue(seen.Add(r), All[i] + " and " + All[j] + " share a place");
                    Assert.AreEqual(r, MarkFusionRules.Recipe(All[j], All[i]));
                    Assert.GreaterOrEqual(r, 0);
                    Assert.Less(r, MarkFusionRules.Recipes);
                    Assert.IsFalse(MarkFusionRules.Found(found, All[i], All[j]));
                    found = MarkFusionRules.WithFound(found, All[j], All[i]);
                    Assert.IsTrue(MarkFusionRules.Found(found, All[i], All[j]));
                    Assert.AreEqual(seen.Count, MarkFusionRules.CountFound(found));
                }
            Assert.AreEqual(MarkFusionRules.Recipes, MarkFusionRules.CountFound(found));
            Assert.AreEqual(MarkFusionRules.Recipes, MarkFusionRules.CountFound(MarkFusionRules.WithFound(-1, WarFamily.Ember, WarFamily.Ember)));
        }

        [Test]
        public void EveryFusionHasAShortNameTextAndHint()
        {
            HashSet<string> names = new HashSet<string>();
            foreach (MarkFusionKind k in Enum.GetValues(typeof(MarkFusionKind)))
            {
                if (k == MarkFusionKind.None) continue;
                Assert.IsTrue(names.Add(MarkFusionRules.NameOf(k)));
                Assert.Greater(MarkFusionRules.NameOf(k).Length, 3);
                Assert.LessOrEqual(MarkFusionRules.LineOf(k).Length, 80, k.ToString());
                Assert.LessOrEqual(MarkFusionRules.HintOf(k).Length, 50, k.ToString());
                Assert.IsFalse(MarkFusionRules.HintOf(k).Contains(MarkFusionRules.NameOf(k)), "the hint must not give it away");
            }
            foreach (WarFamily f in All) Assert.AreEqual(LookPower.Light(MarkFusionRules.StyleOf(f)), MarkFusionRules.FamilyColor(f), "one light per family everywhere");
        }

        [Test]
        public void TheFirstGunFoundCarriesAnElementAndLaterOnesStayAsTheyRolled()
        {
            Assert.IsTrue(MarkFusionRules.NeedsElement(false, Element.None, false));
            Assert.IsFalse(MarkFusionRules.NeedsElement(true, Element.None, false), "only until the player owns one");
            Assert.IsFalse(MarkFusionRules.NeedsElement(false, Element.Void, false), "it already has one");
            Assert.IsFalse(MarkFusionRules.NeedsElement(false, Element.None, true), "named guns keep what they are");
        }

        [Test]
        public void TheFirstElementIsAnotherFamilyThanThePowersAlreadyMark()
        {
            for (int marks = 0; marks < 16; marks++)
            {
                HashSet<Element> seen = new HashSet<Element>();
                for (int seed = -40; seed < 40; seed++)
                {
                    Element e = MarkFusionRules.StarterElement(seed, marks);
                    WarFamily f;
                    Assert.IsTrue(MarkFusionRules.FamilyOf(e, out f), "never none");
                    if (marks != 15) Assert.AreEqual(0, marks & (1 << (int)f), "marks " + marks + " seed " + seed);
                    seen.Add(e);
                }
                int free = 4;
                for (int f = 0; f < 4; f++) if (marks != 15 && (marks & (1 << f)) != 0) free--;
                Assert.AreEqual(free, seen.Count, "every free element turns up");
            }
        }

        [Test]
        public void AGunThatGetsAnElementKeepsItsSeedPartsAndRarity()
        {
            int plain = 0;
            for (int seed = 1; seed < 400; seed++)
            {
                LootGun g = LootGenerator.Generate(seed, 1, Rarity.Common);
                if (g.Element != Element.None) continue;
                plain++;
                LootGun n = LootForgeMath.Infused(g, MarkFusionRules.StarterElement(seed, 1));
                Assert.AreNotEqual(Element.None, n.Element);
                Assert.AreEqual(g.Seed, n.Seed);
                Assert.AreEqual(g.Rarity, n.Rarity);
                Assert.AreEqual(g.Archetype, n.Archetype);
                CollectionAssert.AreEqual(g.Parts, n.Parts);
                LootGun back = LootRecords.FromSave(LootRecords.ToSave(n));
                Assert.AreEqual(n.Element, back.Element, "the element survives a save");
            }
            Assert.Greater(plain, 200, "most common guns have no element, which is why the first one is given one");
        }

        [Test]
        public void EverySoundHitsFadesAndNeverClips()
        {
            for (int i = 0; i < (int)MarkFusionSounds.Clip.Count; i++)
            {
                MarkFusionSounds.Clip c = (MarkFusionSounds.Clip)i;
                float[] b = MarkFusionSounds.Make(c);
                float seconds = b.Length / (float)AudioSynth.Rate, peak = 0f, end = 0f;
                for (int k = 0; k < b.Length; k++)
                {
                    Assert.IsFalse(float.IsNaN(b[k]) || float.IsInfinity(b[k]), c + " has a broken sample");
                    peak = Mathf.Max(peak, Mathf.Abs(b[k]));
                    if (k > b.Length - AudioSynth.Rate / 50) end = Mathf.Max(end, Mathf.Abs(b[k]));
                }
                Assert.That(seconds, Is.InRange(0.8f, 3.5f), c.ToString());
                Assert.That(peak, Is.InRange(0.8f, 1f), c.ToString());
                Assert.That(end, Is.LessThan(0.09f), c + " ends with a click");
            }
        }

        [Test]
        public void HitsAreLoudAtOnce()
        {
            foreach (MarkFusionSounds.Clip c in new[] { MarkFusionSounds.Clip.PlasmaArc, MarkFusionSounds.Clip.Shatterburst, MarkFusionSounds.Clip.VortexBlast, MarkFusionSounds.Clip.RailBolt, MarkFusionSounds.Clip.PrisonShatter, MarkFusionSounds.Clip.Overtone })
            {
                float[] b = MarkFusionSounds.Make(c);
                float early = 0f;
                for (int k = 0; k < AudioSynth.Rate * 0.06f; k++) early = Mathf.Max(early, Mathf.Abs(b[k]));
                Assert.That(early, Is.GreaterThan(0.6f), c.ToString());
            }
        }
    }
}
