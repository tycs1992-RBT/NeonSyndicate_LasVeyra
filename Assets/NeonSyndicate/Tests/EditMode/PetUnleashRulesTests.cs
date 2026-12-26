using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The clock, the reach and the numbers of an Unleash.</summary>
    public sealed class PetUnleashRulesTests
    {
        [Test]
        public void EverythingHappensInTenSecondsAndInOrder()
        {
            Assert.AreEqual(10f, PetStageRules.UnleashSeconds, 0.001f);
            Assert.LessOrEqual(PetUnleashRules.Grown, PetUnleashRules.RoarAt + 0.001f, "it has its size when it roars");
            Assert.Less(PetUnleashRules.RoarAt, PetUnleashRules.FieldOne);
            Assert.Less(PetUnleashRules.FieldOne + PetUnleashRules.FieldSeconds, PetUnleashRules.FieldTwo);
            Assert.Less(PetUnleashRules.FieldTwo + PetUnleashRules.FieldSeconds, PetUnleashRules.LiftAt);
            Assert.Less(PetUnleashRules.LiftAt, PetStageRules.UnleashSeconds);
            float last = 0f;
            for (int i = 0; i < PetUnleashRules.BlowCount; i++)
            {
                float at = PetUnleashRules.BlowAt(i);
                Assert.Greater(at, last + 0.5f, "a blow has time to be seen");
                last = at;
                bool one = at > PetUnleashRules.FieldOne - 0.1f && at < PetUnleashRules.FieldOne + PetUnleashRules.FieldSeconds + PetUnleashRules.BlowLead - 0.01f;
                bool two = at > PetUnleashRules.FieldTwo - 0.1f && at < PetUnleashRules.FieldTwo + PetUnleashRules.FieldSeconds + PetUnleashRules.BlowLead - 0.01f;
                Assert.IsFalse(one || two, "no blow in the middle of a field attack: " + at);
                Assert.Less(at, PetUnleashRules.LiftAt);
            }
        }

        [Test]
        public void ItGrowsFromTheMasterToThreeTimesItsSize()
        {
            Assert.AreEqual(1f / 3f, PetUnleashRules.Size(0f), 0.001f);
            Assert.AreEqual(1f, PetUnleashRules.Size(PetUnleashRules.Grown), 0.001f);
            Assert.AreEqual(1f, PetUnleashRules.Size(9f), 0.001f);
            float was = 0f;
            for (float t = 0f; t < 2f; t += 0.1f)
            {
                float s = PetUnleashRules.Size(t);
                Assert.GreaterOrEqual(s, was);
                was = s;
            }
        }

        [Test]
        public void TheAttackOfEachSireFillsTheField()
        {
            for (int pet = 0; pet < 5; pet++)
            {
                float reach = PetUnleashRules.Reach(pet);
                Assert.GreaterOrEqual(reach, 12f);
                Vector3 middle = new Vector3(4f, 1f, -7f), way = new Vector3(0f, 0f, 2f);
                Assert.IsTrue(PetUnleashRules.Inside(pet, middle, way, middle + Vector3.forward * (reach - 1f)));
                Assert.IsFalse(PetUnleashRules.Inside(pet, middle, way, middle + Vector3.forward * (reach + 2f)));
                Assert.AreEqual(pet != 3, PetUnleashRules.Inside(pet, middle, way, middle - Vector3.forward * 8f), "only the howl has a direction");
                Assert.IsTrue(PetUnleashRules.Inside(pet, middle, way, middle + new Vector3(4f, 5f, 8f)));
                for (float share = 0f; share <= 1f; share += 0.25f)
                    for (float roll = 0f; roll <= 1f; roll += 0.5f)
                    {
                        float at = PetUnleashRules.HitAt(pet, share, roll);
                        Assert.Greater(at, 0.05f);
                        Assert.Less(at, PetUnleashRules.FieldSeconds);
                    }
            }
            Assert.Less(PetUnleashRules.HitAt(1, 0.1f, 0f), PetUnleashRules.HitAt(1, 0.9f, 0f), "the quake runs outward");
            Assert.Less(PetUnleashRules.HitAt(3, 0.1f, 0f), PetUnleashRules.HitAt(3, 0.9f, 0f), "the howl runs outward");
        }

        [Test]
        public void ABossNeverLosesMoreThanItsShare()
        {
            float taken = 0f;
            for (int i = 0; i < 20; i++) taken += PetUnleashRules.BossDamage(900f, 10000f, taken);
            Assert.AreEqual(1200f, taken, 0.01f);
            Assert.AreEqual(0f, PetUnleashRules.BossDamage(50f, 10000f, 5000f), 0.001f);
            Assert.AreEqual(50f, PetUnleashRules.BossDamage(50f, 10000f, 0f), 0.001f);
        }

        [Test]
        public void WhatABossLostOverItsShareGoesBack()
        {
            Assert.AreEqual(0f, PetUnleashRules.BossOver(10000f, 1100f), 0.001f);
            Assert.AreEqual(600f, PetUnleashRules.BossOver(10000f, 1800f), 0.01f, "a glowing core took half more than was sent");
            Assert.AreEqual(0f, PetUnleashRules.BossDamage(500f, 10000f, 1800f - 600f), 0.001f, "after that nothing more is taken");
        }

        [Test]
        public void ItGoesEarlyOnlyWhenNobodyIsLeft()
        {
            Assert.IsFalse(PetUnleashRules.Done(2f, 2f), "its first field attack is always seen");
            Assert.IsFalse(PetUnleashRules.Done(6f, 0.5f), "it waits a moment for the next enemy");
            Assert.IsTrue(PetUnleashRules.Done(6f, PetUnleashRules.DoneAfter + 0.1f));
            Assert.Greater(PetUnleashRules.DoneFrom, PetUnleashRules.FieldOne + PetUnleashRules.FieldSeconds * 0.8f);
        }

        [Test]
        public void HisBlowsAreStrongerNearAMasterOfTheSameCrystal()
        {
            Assert.AreEqual(1.2f, PetUnleashRules.NearWorth(PetStageRules.Master, true, false, false, 6f), 0.001f);
            Assert.AreEqual(1f, PetUnleashRules.NearWorth(PetStageRules.Master, true, false, false, 40f), 0.001f);
            Assert.AreEqual(1.4f, PetUnleashRules.NearWorth(PetStageRules.Master, true, true, false, 40f), 0.001f);
            Assert.AreEqual(1f, PetUnleashRules.NearWorth(PetStageRules.Master, false, true, false, 2f), 0.001f);
            Assert.AreEqual(1f, PetUnleashRules.NearWorth(PetStageRules.Master, true, false, true, 2f), 0.001f, "not while it rests");
            Assert.AreEqual(1f, PetUnleashRules.NearWorth(PetStageRules.Senior, true, false, false, 2f), 0.001f);
        }

        [Test]
        public void ItRestsLongInTheStoryAndShortInFreeRoam()
        {
            Assert.AreEqual(45f, PetUnleashRules.Rest(false), 0.001f);
            Assert.AreEqual(10f, PetUnleashRules.Rest(true), 0.001f);
        }

        [Test]
        public void TheSireStandsBehindTheFightAndInThePicture()
        {
            foreach (string pet in new[] { BondIds.QuartzGuide, BondIds.AshWarden, BondIds.StormSkimmer, BondIds.NeonJackal, BondIds.VioletWyvern })
            {
                PetSize size = PetStageRules.Size(pet, PetStageRules.Master);
                bool flies = pet == BondIds.StormSkimmer || pet == BondIds.VioletWyvern;
                float front = size.Front * PetStageRules.UnleashSize, high = size.High * PetStageRules.UnleashSize + (flies ? PetUnleashRules.FlyerTop : 0f);
                foreach (float turn in new[] { 0f, 70f, 215f })
                    foreach (float keep in new[] { 0f, 9f, 16f })
                        for (int side = -1; side <= 1; side += 2)
                            for (int i = 0; i < PetUnleashRules.Places; i++)
                            {
                                float a = turn * Mathf.Deg2Rad;
                                Vector3 look = new Vector3(Mathf.Sin(a), -0.2f, Mathf.Cos(a)), hero = new Vector3(12f, 3f, -5f);
                                Vector3 flat = new Vector3(look.x, 0f, look.z), camera = hero - flat * 9f;
                                Vector3 at = PetUnleashRules.Place(i, look, hero, front, high, keep, side), to = at - camera;
                                float deep = to.x * flat.x + to.z * flat.z, aside = Mathf.Abs(to.x * flat.z - to.z * flat.x);
                                string where = pet + ", place " + i + ", keep " + keep + ", turn " + turn;
                                Assert.Less(aside, deep * 0.62f, "in the picture: " + where);
                                Assert.Less((at - hero).magnitude, 32f, "still in the fight: " + where);
                                if (i >= 9) continue;
                                Assert.Greater((at - hero).magnitude, front * 0.95f, "its head is not over him: " + where);
                                if (i < 2) Assert.Less(high - 3f, deep * 0.62f, "all of it is under the top of the picture: " + where);
                            }
            }
        }

        [Test]
        public void TheSireGoesRoundHimToItsPlaceAndDoesNotFidget()
        {
            Vector3 hero = new Vector3(5f, 2f, -3f), now = hero + new Vector3(0f, 0f, 20f);
            foreach (float turn in new[] { 0.6f, 1.57f, 3f, -2.4f })
            {
                Vector3 want = hero + new Vector3(Mathf.Sin(turn), 0f, Mathf.Cos(turn)) * 18f, at = now;
                float t = 0f;
                while (t < 4f && (new Vector3(want.x, at.y, want.z) - at).magnitude > PetUnleashRules.Arrives)
                {
                    Vector3 next = PetUnleashRules.Step(at, want, hero, 0.02f);
                    Assert.Less((next - at).magnitude, 0.75f, "no jumps");
                    Assert.Greater(new Vector3(next.x - hero.x, 0f, next.z - hero.z).magnitude, 17f, "never through him");
                    Assert.AreEqual(now.y, next.y, 0.001f);
                    at = next;
                    t += 0.02f;
                }
                Assert.Less(t, 3.6f, "it is there in time, turn " + turn);
            }
            Assert.IsFalse(PetUnleashRules.Walks(false, 3f), "a small turn of the camera moves nobody");
            Assert.IsTrue(PetUnleashRules.Walks(false, 6f));
            Assert.IsTrue(PetUnleashRules.Walks(true, 3f), "once it walks it goes all the way");
            Assert.IsFalse(PetUnleashRules.Walks(true, 0.3f));
        }

        [Test]
        public void GreatPiecesLeaveHimAndTheLensFree()
        {
            Assert.AreEqual(1f, PetUnleashRules.LensShare(14f, 0f, 10f, 26f, 3f), 0.001f, "behind him everything is whole");
            Assert.AreEqual(0f, PetUnleashRules.LensShare(5f, 0f, 10f, 5f, 1f), 0.001f, "nothing stands between the camera and him");
            Assert.AreEqual(0f, PetUnleashRules.LensShare(0.5f, 6f, 10f, 5f, 1f), 0.001f, "nothing right before the lens");
            float edge = PetUnleashRules.LensShare(6f, 6f, 10f, 5f, 1f);
            Assert.Greater(edge, 0.1f, "low ones may stand at the edge");
            Assert.Less(edge * 5f, 1.6f);
            float was = 0f;
            for (float deep = 8f; deep < 13f; deep += 0.25f)
            {
                float now = PetUnleashRules.LensShare(deep, 0f, 10f, 5f, 1f);
                Assert.GreaterOrEqual(now, was, "it grows evenly on its way past him");
                was = now;
            }
        }

        [Test]
        public void TheGreatPiecesFallAheadOfHim()
        {
            Vector3 hero = new Vector3(1f, 0f, 2f), look = Vector3.forward;
            for (int pet = 0; pet < 5; pet++)
                foreach (float far in new[] { -6f, 0f, 2f, 6f, 14f })
                {
                    Vector3 foes = hero + Vector3.forward * far, middle = PetUnleashRules.Middle(pet, look, hero, foes);
                    Assert.GreaterOrEqual(middle.z - hero.z, PetUnleashRules.Reach(pet) * 0.5f - 2.01f, "pet " + pet + ", enemies at " + far);
                    if (far >= 0f) Assert.IsTrue(pet == 3 || PetUnleashRules.Inside(pet, middle, look, foes), "and still on the enemies: " + pet + ", " + far);
                }
        }

        [Test]
        public void ABossLosesItsShareAndNoMoreHoweverMuchItTakesPerHit()
        {
            foreach (float rate in new[] { 0.6f, 1f, 1.35f, 2f })
            {
                float whole = 4862f, took = 0f, known = 1f;
                for (int i = 0; i < 40; i++)
                {
                    float sent = PetUnleashRules.BossDamage(180f, whole, took, known);
                    Assert.GreaterOrEqual(sent, 0f);
                    float lost = sent * rate;
                    took += lost;
                    if (sent > 1f) known = lost / sent;
                }
                Assert.AreEqual(whole * PetUnleashRules.BossShare, took, 3f, "a boss that loses " + rate + " for every point");
            }
        }
    }
}
