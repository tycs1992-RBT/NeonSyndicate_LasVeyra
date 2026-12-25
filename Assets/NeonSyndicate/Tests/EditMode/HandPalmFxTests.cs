using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The numbers of the open hand pictures: they must match what the rules hit.</summary>
    public class HandPalmFxTests
    {
        [Test]
        public void TheFrontOfTheClapArrivesWithTheHits()
        {
            Assert.AreEqual(0f, HandPalmRules.Front(0f, 0.35f, 9f), 1e-4f);
            Assert.AreEqual(4.5f, HandPalmRules.Front(0.175f, 0.35f, 9f), 1e-3f);
            Assert.AreEqual(9f, HandPalmRules.Front(0.35f, 0.35f, 9f), 1e-4f);
            Assert.AreEqual(9f, HandPalmRules.Front(2f, 0.35f, 9f), 1e-4f);
            Assert.AreEqual(9f, HandPalmRules.Front(0.1f, 0f, 9f), 1e-4f);
        }

        [Test]
        public void TheVoidWaveImplodesFirstAndStillEndsInTime()
        {
            Assert.AreEqual(0f, HandPalmRules.VoidFront(0.35f * HandPalmRules.ImplodeShare, 0.35f, 9f), 1e-4f);
            Assert.AreEqual(9f, HandPalmRules.VoidFront(0.35f, 0.35f, 9f), 1e-3f);
            float last = 0f;
            for (int i = 0; i <= 20; i++)
            {
                float d = HandPalmRules.VoidFront(0.35f * i / 20f, 0.35f, 9f);
                Assert.GreaterOrEqual(d, last);
                last = d;
            }
        }

        [Test]
        public void TheBeamIsAsWideAsItHits()
        {
            Assert.AreEqual(0.15f, HandPalmRules.BeamWidth(0f), 1e-4f);
            Assert.AreEqual(0.5f, HandPalmRules.BeamWidth(1f), 1e-4f);
            Assert.AreEqual(0.35f, HandPalmRules.EmberHalf(0f), 1e-4f);
            Assert.AreEqual(1.6f, HandPalmRules.EmberHalf(16f), 1e-4f);
            Assert.AreEqual(1.6f, HandPalmRules.EmberHalf(40f), 1e-4f);
            Assert.AreEqual(0.7f, HandPalmRules.VoidRadius(0.35f), 1e-4f);
            Assert.AreEqual(1.3f, HandPalmRules.VoidRadius(1f), 1e-4f);
            Assert.AreEqual(0.7f, HandPalmRules.VoidRadius(0f), 1e-4f);
            Assert.AreEqual(14f, Mathf.Atan(HandPalmRules.SplitTan) * Mathf.Rad2Deg, 0.05f);
        }

        [Test]
        public void TheGiantHandGrowsWithTheBody()
        {
            Assert.AreEqual(3.2f, HandPalmRules.GiantFor(1.8f), 1e-4f);
            Assert.AreEqual(6.8f, HandPalmRules.GiantFor(4f), 1e-4f);
        }

        [Test]
        public void TheLightFallsFastAfterTheHardFrame()
        {
            Assert.AreEqual(1f, HandPalmRules.Fall(0f, 0.3f), 1e-4f);
            Assert.AreEqual(1f, HandPalmRules.Fall(-1f, 0.3f), 1e-4f);
            Assert.Less(HandPalmRules.Fall(0.15f, 0.3f), 0.3f);
            Assert.AreEqual(0f, HandPalmRules.Fall(0.3f, 0.3f), 1e-4f);
            Assert.AreEqual(0f, HandPalmRules.Flare(0.06f), 1e-4f);
            Assert.AreEqual(1f, HandPalmRules.Flare(0f), 1e-4f);
            Assert.Greater(HandPalmRules.Flare(0.02f), HandPalmRules.Flare(0.04f));
        }

        [Test]
        public void ReducedEffectsHalveTheAmountButNeverToNothing()
        {
            Assert.AreEqual(26, HandPalmRules.Amount(26, false));
            Assert.AreEqual(13, HandPalmRules.Amount(26, true));
            Assert.AreEqual(1, HandPalmRules.Amount(1, true));
            Assert.AreEqual(0, HandPalmRules.Amount(0, true));
        }

        [Test]
        public void RarityAddsARimFromRareAndARingFromLegendary()
        {
            Assert.IsFalse(HandPalmRules.Rim(1));
            Assert.IsTrue(HandPalmRules.Rim(2));
            Assert.AreEqual(0, HandPalmRules.RingShards(3));
            Assert.AreEqual(8, HandPalmRules.RingShards(4));
            Assert.AreEqual(12, HandPalmRules.RingShards(5));
            Assert.AreEqual(1.6f, HandPalmRules.Wide(true), 1e-4f);
            Assert.AreEqual(1f, HandPalmRules.Wide(false), 1e-4f);
        }

        [Test]
        public void TheHalfAngleTakesDegreesOrRadians()
        {
            Assert.AreEqual(0.9599f, HandPalmRules.HalfAngle(55f), 1e-3f);
            Assert.AreEqual(0.9599f, HandPalmRules.HalfAngle(0.9599f), 1e-4f);
            Assert.AreEqual(1.5359f, HandPalmRules.HalfAngle(88f), 1e-3f);
        }

        [Test]
        public void AShardWaitsFliesSticksAndGoes()
        {
            Assert.Less(HandPalmRules.Flight(0.01f, 0.05f, 0.2f), 0f);
            Assert.AreEqual(0.5f, HandPalmRules.Flight(0.15f, 0.05f, 0.2f), 1e-4f);
            Assert.Greater(HandPalmRules.Flight(0.3f, 0.05f, 0.2f), 1f);
            Assert.AreEqual(0.05f + 0.2f + HandPalmRules.StickSeconds + HandPalmRules.GoSeconds, HandPalmRules.ShardLife(0.05f, 0.2f), 1e-4f);
        }

        [Test]
        public void TheHashIsSteadyAndSpread()
        {
            float sum = 0f;
            for (int i = 0; i < 400; i++)
            {
                float h = HandPalmRules.Hash(17, i);
                Assert.GreaterOrEqual(h, 0f);
                Assert.Less(h, 1f);
                Assert.AreEqual(h, HandPalmRules.Hash(17, i));
                sum += h;
            }
            Assert.AreEqual(0.5f, sum / 400f, 0.06f);
            Assert.AreEqual(0.25f, HandPalmRules.Loop(3.25f), 1e-4f);
        }
    }
}
