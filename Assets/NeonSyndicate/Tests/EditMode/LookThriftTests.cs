using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>What may be left out of the picture: only things nobody can make out from where the eye is.</summary>
    public sealed class LookThriftTests
    {
        private const float Pixels = 935f; // points of light for one radian: 60 degrees over 1080 lines

        [Test]
        public void WhatIsLeftOutIsOnlyAFewPointsHigh()
        {
            Assert.That(LookThriftRules.SmallHeight / LookThriftRules.Reach(LookThriftRules.Kind.Small, 2f, 1f) * Pixels, Is.LessThan(6.5f), "a signal at the edge");
            for (float above = 1f; above < 60f; above += 1f)
            {
                float near = LookThriftRules.Reach(LookThriftRules.Kind.Flat, above, 1f), far = near + 160f;
                Assert.That((above / near - above / far) * Pixels, Is.LessThan(5.5f), "a road chunk of 160 m from " + above + " m up");
            }
        }

        [Test]
        public void HousesAndTowersAreNeverLeftOut()
        {
            Assert.That(LookThriftRules.KindOf(new Vector3(40f, 12f, 40f)), Is.EqualTo(LookThriftRules.Kind.Big));
            Assert.That(LookThriftRules.Drawn(LookThriftRules.Kind.Big, 1400f, 0f, 12f, 2f, 1f, false), Is.True);
            Assert.That(LookThriftRules.ShadowReach(new Vector3(8f, 6f, 8f)), Is.GreaterThan(1000f));
        }

        [Test]
        public void RoomsUnderTheGroundGoOnlyWhileTheEyeIsAboveAndFarOff()
        {
            Assert.That(LookThriftRules.Drawn(LookThriftRules.Kind.Big, 120f, 9f, -6f, 1.8f, 1f, true), Is.False, "far below his feet");
            Assert.That(LookThriftRules.Drawn(LookThriftRules.Kind.Big, 30f, 9f, -6f, 1.8f, 1f, false), Is.True, "down the stairs in front of him");
            Assert.That(LookThriftRules.Drawn(LookThriftRules.Kind.Big, 120f, 0f, -6f, -8f, 1f, false), Is.True, "he is down there himself");
        }

        [Test]
        public void NothingFlickersAtTheEdge()
        {
            float edge = LookThriftRules.Reach(LookThriftRules.Kind.Small, 2f, 1f) * 1.02f;
            Assert.That(LookThriftRules.Drawn(LookThriftRules.Kind.Small, edge, 2f, 2f, 2f, 1f, true), Is.True, "what is drawn stays a little");
            Assert.That(LookThriftRules.Drawn(LookThriftRules.Kind.Small, edge, 2f, 2f, 2f, 1f, false), Is.False, "what is not drawn waits a little");
        }

        [Test]
        public void SmallThingsCastTheirShadowNearByOnly()
        {
            Assert.That(LookThriftRules.ShadowReach(new Vector3(0.4f, 0.3f, 0.4f)), Is.InRange(25f, 50f));
            Assert.That(LookThriftRules.ShadowReach(new Vector3(1.2f, 1f, 0.8f)), Is.InRange(50f, 90f));
            Assert.That(LookThriftRules.Share(GraphicsPreset.Low), Is.LessThan(LookThriftRules.Share(GraphicsPreset.High)));
            Assert.That(LookThriftRules.Distance(new Vector3(0f, 0f, 0f), new Vector3(3f, -1f, 4f), new Vector3(5f, 1f, 6f)), Is.EqualTo(5f).Within(0.001f));
        }
    }
}
