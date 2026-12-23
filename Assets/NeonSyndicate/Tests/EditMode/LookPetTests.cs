using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The crystal hearts of the pets, the Link Strike and the calming of wild animals: the rules without Unity.</summary>
    public sealed class LookPetTests
    {
        private static readonly WarFamily[] All = { WarFamily.Ember, WarFamily.Storm, WarFamily.Void, WarFamily.Glass };

        private static LinkCheck Ready()
        {
            return new LinkCheck
            {
                HasPet = true,
                State = (int)CompanionState.Following,
                PetDistance = 4f,
                TargetDistance = 9f,
                Mark = ResonanceState.Kindled,
                Heart = WarFamily.Glass
            };
        }

        [Test]
        public void EveryPetIsBornWithItsOwnHeart()
        {
            Assert.AreEqual(WarFamily.Glass, PetHeartRules.Natural(BondIds.QuartzGuide));
            Assert.AreEqual(WarFamily.Ember, PetHeartRules.Natural(BondIds.AshWarden));
            Assert.AreEqual(WarFamily.Storm, PetHeartRules.Natural(BondIds.StormSkimmer));
            foreach (string id in BondIds.Archetypes)
            {
                Assert.AreEqual(PetHeartRules.Natural(id), PetHeartRules.HeartOf(id, null), id);
                Assert.AreEqual(PetHeartRules.Natural(id), PetHeartRules.HeartOf(id, new List<string>()), id);
                Assert.IsTrue(PetHeartRules.MayCarry(id, false, PetHeartRules.Natural(id), false), id);
            }
        }

        [Test]
        public void TheSentencesUseTheRightArticle()
        {
            Assert.AreEqual("an Ember", PetHeartRules.Named(WarFamily.Ember));
            Assert.AreEqual("a Storm", PetHeartRules.Named(WarFamily.Storm));
            Assert.AreEqual("a Void", PetHeartRules.Named(WarFamily.Void));
            Assert.AreEqual("a Glass", PetHeartRules.Named(WarFamily.Glass));
        }

        [Test]
        public void AHeartIsWrittenOnceAndReadBack()
        {
            List<string> aspects = new List<string> { "something:else", null, "heart:nonsense" };
            foreach (WarFamily f in All)
            {
                Assert.IsTrue(PetHeartRules.SetHeart(aspects, f));
                Assert.IsFalse(PetHeartRules.SetHeart(aspects, f), "writing the same heart again changes nothing");
                Assert.AreEqual(f, PetHeartRules.HeartOf(BondIds.QuartzGuide, aspects));
                Assert.AreEqual(1, aspects.FindAll(a => a != null && a.StartsWith("heart:")).Count);
            }
            CollectionAssert.Contains(aspects, "something:else");
            CollectionAssert.Contains(aspects, "heart:glass");
            Assert.AreEqual(WarFamily.Glass, PetHeartRules.HeartOf(BondIds.QuartzGuide, new List<string> { "heart:nonsense" }));
        }

        [Test]
        public void WonHeartsAreKeptApartFromTheWornOne()
        {
            List<string> aspects = new List<string>();
            Assert.IsFalse(PetHeartRules.HasOwned(aspects, WarFamily.Ember));
            Assert.IsTrue(PetHeartRules.AddOwned(aspects, WarFamily.Ember));
            Assert.IsFalse(PetHeartRules.AddOwned(aspects, WarFamily.Ember));
            Assert.AreEqual("owned:ember", aspects[0]);
            Assert.IsTrue(PetHeartRules.HasOwned(aspects, WarFamily.Ember));
            Assert.IsFalse(PetHeartRules.HasOwned(aspects, WarFamily.Void));
            Assert.AreEqual(WarFamily.Glass, PetHeartRules.HeartOf(BondIds.QuartzGuide, aspects), "owning a heart does not put it on");
            Assert.IsFalse(PetHeartRules.MayCarry(BondIds.QuartzGuide, false, WarFamily.Void, false));
            Assert.IsTrue(PetHeartRules.MayCarry(BondIds.QuartzGuide, true, WarFamily.Void, false));
            Assert.IsTrue(PetHeartRules.MayCarry(BondIds.QuartzGuide, false, WarFamily.Void, true), "Free Roam has all four");
        }

        [Test]
        public void EveryHeartLeavesItsOwnMark()
        {
            Assert.AreEqual(ResonanceState.Kindled, PetHeartRules.MarkOf(WarFamily.Ember));
            Assert.AreEqual(ResonanceState.Stormlit, PetHeartRules.MarkOf(WarFamily.Storm));
            Assert.AreEqual(ResonanceState.Unmoored, PetHeartRules.MarkOf(WarFamily.Void));
            Assert.AreEqual(ResonanceState.Glassbound, PetHeartRules.MarkOf(WarFamily.Glass));
            HashSet<string> words = new HashSet<string>();
            foreach (WarFamily f in All)
            {
                WarFamily back;
                Assert.IsTrue(PetHeartRules.FamilyOf(PetHeartRules.MarkOf(f), out back));
                Assert.AreEqual(f, back);
                Assert.IsTrue(PetHeartRules.TryWord(PetHeartRules.Word(f), out back));
                Assert.AreEqual(f, back);
                Assert.AreEqual(PetHeartRules.MarkOf(f).ToString(), PetHeartRules.MarkName(f));
                Assert.IsTrue(words.Add(PetHeartRules.Word(f)) && words.Add(PetHeartRules.Effect(f)));
            }
            WarFamily none;
            Assert.IsFalse(PetHeartRules.FamilyOf(ResonanceState.None, out none));
            Assert.IsFalse(PetHeartRules.TryWord("gold", out none));
        }

        [Test]
        public void HeartsCostMaterialsThatExist()
        {
            Assert.IsNotNull(MaterialDb.Get(PetHeartRules.BaseMaterial), PetHeartRules.BaseMaterial);
            HashSet<string> used = new HashSet<string>();
            foreach (WarFamily f in All)
            {
                Assert.IsNotNull(MaterialDb.Get(PetHeartRules.CostMaterial(f)), PetHeartRules.CostMaterial(f));
                Assert.Greater(PetHeartRules.CostCount(f), 0);
                Assert.IsTrue(used.Add(PetHeartRules.CostMaterial(f)));
            }
        }

        [Test]
        public void AnotherHeartChangesColourAndWordsOnly()
        {
            foreach (CompanionProfile own in CompanionArchetypes.All)
                foreach (WarFamily f in All)
                {
                    CompanionProfile p = PetHeartProfile.For(own, f);
                    HashSet<string> free = new HashSet<string> { "Accent", "CombatText", "CombatTitle" };
                    foreach (System.Reflection.FieldInfo field in typeof(CompanionProfile).GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic))
                        if (!free.Contains(field.Name)) Assert.AreEqual(field.GetValue(own), field.GetValue(p), own.Archetype + " " + field.Name);
                    Assert.AreEqual(PetHeartRules.Ink(f), p.Accent);
                    StringAssert.Contains(PetHeartRules.MarkName(f), p.CombatText);
                    StringAssert.Contains(PetHeartRules.Title(f), p.CombatTitle);
                }
        }

        [Test]
        public void HeartColoursAreFarApart()
        {
            foreach (WarFamily a in All)
                foreach (WarFamily b in All)
                {
                    if (a == b) continue;
                    Color ca = PetHeartRules.Crystal(a), cb = PetHeartRules.Crystal(b);
                    float d = Mathf.Abs(ca.r - cb.r) + Mathf.Abs(ca.g - cb.g) + Mathf.Abs(ca.b - cb.b);
                    Assert.Greater(d, 0.5f, a + " and " + b);
                }
            foreach (WarFamily f in All)
            {
                Color ink = PetHeartRules.Ink(f);
                Assert.Greater(ink.r * 0.3f + ink.g * 0.59f + ink.b * 0.11f, 0.45f, f + " text must be readable on black");
                foreach (string id in BondIds.Archetypes) Assert.That(PetHeartRules.HideShare(id, f), Is.InRange(0.2f, 1f));
            }
        }

        [Test]
        public void ThePetJoinsOnlyAMarkOfAnotherFamily()
        {
            LinkCheck c = Ready();
            Assert.AreEqual(LinkBlock.None, PetHeartRules.Link(c));
            c.Mark = ResonanceState.Glassbound;
            Assert.AreEqual(LinkBlock.SameFamily, PetHeartRules.Link(c));
            c.Mark = ResonanceState.None;
            Assert.AreEqual(LinkBlock.NoMark, PetHeartRules.Link(c));
            foreach (WarFamily heart in All)
                foreach (WarFamily mark in All)
                {
                    LinkCheck k = Ready();
                    k.Heart = heart;
                    k.Mark = PetHeartRules.MarkOf(mark);
                    Assert.AreEqual(heart == mark ? LinkBlock.SameFamily : LinkBlock.None, PetHeartRules.Link(k), heart + " on " + mark);
                }
        }

        [Test]
        public void EveryReasonKeepsThePetBack()
        {
            LinkCheck c = Ready(); c.HasPet = false;
            Assert.AreEqual(LinkBlock.NoPet, PetHeartRules.Link(c));
            c = Ready(); c.State = (int)CompanionState.Fused;
            Assert.AreEqual(LinkBlock.Fused, PetHeartRules.Link(c));
            c = Ready(); c.State = (int)CompanionState.Resting;
            Assert.AreEqual(LinkBlock.Asleep, PetHeartRules.Link(c));
            c = Ready(); c.State = (int)CompanionState.Downed;
            Assert.AreEqual(LinkBlock.Asleep, PetHeartRules.Link(c));
            c = Ready(); c.PlayerBusy = true;
            Assert.AreEqual(LinkBlock.PlayerBusy, PetHeartRules.Link(c));
            c = Ready(); c.PetBusy = true;
            Assert.AreEqual(LinkBlock.Busy, PetHeartRules.Link(c));
            c = Ready(); c.Sneaking = true;
            Assert.AreEqual(LinkBlock.Sneaking, PetHeartRules.Link(c));
            c = Ready(); c.Carrying = true;
            Assert.AreEqual(LinkBlock.Carrying, PetHeartRules.Link(c));
            c = Ready(); c.PetDistance = PetHeartRules.LinkRange + 0.1f;
            Assert.AreEqual(LinkBlock.TooFar, PetHeartRules.Link(c));
            c = Ready(); c.TargetDistance = PetHeartRules.LinkReach + 0.1f;
            Assert.AreEqual(LinkBlock.TargetTooFar, PetHeartRules.Link(c));
            c = Ready(); c.Cooldown = 0.1f;
            Assert.AreEqual(LinkBlock.Recharging, PetHeartRules.Link(c));
            c = Ready(); c.State = (int)CompanionState.Waiting;
            Assert.AreEqual(LinkBlock.None, PetHeartRules.Link(c), "a waiting pet close by still joins");
        }

        [Test]
        public void TheRingAndTheMeterFillAndStop()
        {
            Assert.AreEqual(0f, PetHeartRules.RingFill(PetHeartRules.LinkCooldown), 1e-4f);
            Assert.AreEqual(1f, PetHeartRules.RingFill(0f), 1e-4f);
            Assert.AreEqual(0.5f, PetHeartRules.RingFill(PetHeartRules.LinkCooldown * 0.5f), 1e-4f);
            float m = 0f;
            Assert.IsFalse(PetHeartRules.Full(m));
            m = PetHeartRules.Fill(m, -5f);
            Assert.AreEqual(0f, m);
            int assists = 0;
            while (!PetHeartRules.Full(m) && assists < 50) { m = PetHeartRules.Fill(m, PetHeartRules.AssistFill); assists++; }
            Assert.That(assists, Is.InRange(3, 8), "a handful of pet attacks fill the link");
            Assert.AreEqual(1f, PetHeartRules.Fill(m, 3f));
            // An ordinary fight: a mark, its burst, and a pet attack now and then.
            m = 0f;
            int rounds = 0;
            while (!PetHeartRules.Full(m) && rounds < 50) { m = PetHeartRules.Fill(m, PetHeartRules.MarkFill + PetHeartRules.BurstFill); rounds++; }
            Assert.That(rounds, Is.InRange(3, 8));
        }

        [Test]
        public void ALeapLandsInsideTheLinkWindow()
        {
            float last = 0f;
            for (float d = 0f; d <= PetHeartRules.LinkReach; d += 1f)
            {
                float t = PetHeartRules.LeapSeconds(d);
                Assert.GreaterOrEqual(t, last);
                // Half a second of waiting for a busy pet, the longest flight and the first part of the bite.
                Assert.Less(0.5f + t + 0.04f, PetHeartRules.LinkSeconds, d + " m");
                Assert.That(PetHeartRules.LeapHeight(d), Is.InRange(0.4f, 1.8f));
                last = t;
            }
        }

        [Test]
        public void TheFinisherIsStrongerAndFadesWithDistance()
        {
            Assert.Greater(PetHeartRules.LinkDamage(1f, true), PetHeartRules.LinkDamage(1f, false) * 2f);
            Assert.Greater(PetHeartRules.LinkDamage(1.8f, false), PetHeartRules.LinkDamage(1f, false));
            Assert.AreEqual(PetHeartRules.LinkDamage(3f, true), PetHeartRules.LinkDamage(99f, true), 1e-3f);
            Assert.AreEqual(0f, PetHeartRules.FinisherShare(PetHeartRules.FinisherRadius + 0.01f));
            Assert.Greater(PetHeartRules.FinisherShare(1f), PetHeartRules.FinisherShare(6f));
            Assert.Greater(PetHeartRules.FinisherShare(6.9f), 0.3f);
        }

        [Test]
        public void TheWheelPointsAtFourHearts()
        {
            Assert.AreEqual((int)WarFamily.Ember, PetHeartRules.WheelIndex(new Vector2(0f, 50f), 24f));
            Assert.AreEqual((int)WarFamily.Storm, PetHeartRules.WheelIndex(new Vector2(50f, 0f), 24f));
            Assert.AreEqual((int)WarFamily.Void, PetHeartRules.WheelIndex(new Vector2(0f, -50f), 24f));
            Assert.AreEqual((int)WarFamily.Glass, PetHeartRules.WheelIndex(new Vector2(-50f, 0f), 24f));
            Assert.AreEqual(-1, PetHeartRules.WheelIndex(new Vector2(5f, 5f), 24f));
            for (int a = 0; a < 360; a += 7)
            {
                Vector2 v = new Vector2(Mathf.Sin(a * Mathf.Deg2Rad), Mathf.Cos(a * Mathf.Deg2Rad)) * 60f;
                Assert.That(PetHeartRules.WheelIndex(v, 24f), Is.InRange(0, 3));
            }
        }

        [Test]
        public void ATapSendsThePetAndAHoldOpensTheWheel()
        {
            PetPress p = new PetPress();
            Assert.AreEqual(PetPress.Result.None, p.Update(false, false, 0.02f));
            Assert.AreEqual(PetPress.Result.None, p.Update(true, true, 0.02f));
            Assert.AreEqual(PetPress.Result.None, p.Update(false, true, 0.1f));
            Assert.AreEqual(PetPress.Result.Tap, p.Update(false, false, 0.02f));
            Assert.AreEqual(PetPress.Result.Tap, p.Update(true, false, 0.02f), "pressed and released inside one frame");

            Assert.AreEqual(PetPress.Result.None, p.Update(true, true, 0.02f));
            Assert.AreEqual(PetPress.Result.None, p.Update(false, true, 0.3f));
            Assert.IsFalse(p.Open);
            Assert.Greater(p.Progress, 0.5f);
            Assert.AreEqual(PetPress.Result.Open, p.Update(false, true, 0.1f));
            Assert.IsTrue(p.Open);
            Assert.AreEqual(PetPress.Result.None, p.Update(false, true, 5f));
            Assert.AreEqual(PetPress.Result.Close, p.Update(false, false, 0.02f));
            Assert.IsFalse(p.Open);
            Assert.AreEqual(PetPress.Result.None, p.Update(false, false, 0.02f));

            p.Update(true, true, 0.02f);
            p.Update(false, true, 1f);
            p.Reset();
            Assert.AreEqual(PetPress.Result.None, p.Update(false, true, 1f), "after a reset a held button does nothing");
        }

        [Test]
        public void OnlyWeakOrdinaryJackalsAndWyvernsCanBeCalmed()
        {
            Assert.IsTrue(PetHeartRules.CanTame("neon_jackal", 0.19f, true, false, false, false));
            Assert.IsTrue(PetHeartRules.CanTame("violet_wyvern", 0.05f, true, false, false, false));
            Assert.IsFalse(PetHeartRules.CanTame("neon_jackal", 0.35f, true, false, false, false));
            Assert.IsFalse(PetHeartRules.CanTame("neon_jackal", 0f, false, false, false, false));
            Assert.IsFalse(PetHeartRules.CanTame("neon_jackal", 0.1f, true, true, false, false), "no elites");
            Assert.IsFalse(PetHeartRules.CanTame("neon_jackal", 0.1f, true, false, true, false), "no bosses");
            Assert.IsFalse(PetHeartRules.CanTame("neon_jackal", 0.1f, true, false, false, true), "one of a kind");
            Assert.IsFalse(PetHeartRules.CanTame("hollow_stalker", 0.1f, true, false, false, false));
            float t = 0f;
            for (int i = 0; i < 100; i++) t = PetHeartRules.TameProgress(t, 0.02f, true, false, 2f);
            Assert.AreEqual(1f, t, 0.01f, "two seconds are enough, every time");
            Assert.AreEqual(0f, PetHeartRules.TameProgress(0.9f, 0.02f, true, true, 2f), "a hit interrupts it");
            Assert.AreEqual(0f, PetHeartRules.TameProgress(0.9f, 0.02f, false, false, 2f));
            Assert.AreEqual(0f, PetHeartRules.TameProgress(0.9f, 0.02f, true, false, 5f));
        }

        [Test]
        public void EverySoundIsLoudEnoughAndClean()
        {
            for (int i = 0; i < (int)PetSounds.Clip.Count; i++)
            {
                float[] b = PetSounds.Make((PetSounds.Clip)i);
                float peak = 0f;
                for (int s = 0; s < b.Length; s++)
                {
                    Assert.IsFalse(float.IsNaN(b[s]) || float.IsInfinity(b[s]), ((PetSounds.Clip)i).ToString());
                    peak = Mathf.Max(peak, Mathf.Abs(b[s]));
                }
                Assert.That(peak, Is.InRange(0.5f, 1.0f), ((PetSounds.Clip)i).ToString());
                Assert.Less(Mathf.Abs(b[b.Length - 1]), 0.12f, (PetSounds.Clip)i + " must not end in a click");
            }
        }
    }
}
