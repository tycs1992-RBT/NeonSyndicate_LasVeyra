using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The light of the powers: a flare of cut rays, never a round ball, and never plain white at its edge.</summary>
    public sealed class PowerFlareTests
    {
        [Test]
        public void TheFlareIsAStarAndNotABall()
        {
            Assert.AreEqual(1f, PowerFlareRules.Flare(0f, 0f), 0.001f);
            int lit = 0, dark = 0;
            for (int i = 0; i < 360; i++)
            {
                float a = i * Mathf.PI / 180f;
                if (PowerFlareRules.Flare(Mathf.Cos(a) * 0.4f, Mathf.Sin(a) * 0.4f) > 0.05f) lit++;
                else dark++;
                Assert.AreEqual(0f, PowerFlareRules.Flare(Mathf.Cos(a) * 0.99f, Mathf.Sin(a) * 0.99f), 0.001f, "it is cut off at the edge of its picture");
            }
            Assert.Greater(lit, 30, "no rays");
            Assert.Greater(dark, 180, "it is a ball");
        }

        [Test]
        public void APaleColourGetsDeepAndWhiteStaysWhite()
        {
            Color ice = PowerFlareRules.Deepen(new Color(0.72f, 0.92f, 1f));
            Assert.AreEqual(0.2f, ice.r, 0.01f);
            Assert.AreEqual(1f, ice.b, 0.001f);
            Assert.That(ice.g, Is.InRange(0.7f, 0.85f));
            Assert.AreEqual(Color.white, PowerFlareRules.Deepen(Color.white));
            Color ember = new Color(1f, 0.24f, 0.06f);
            Assert.AreEqual(ember, PowerFlareRules.Deepen(ember));
        }

        [Test]
        public void PaleLampsAreWeakerThanDeepOnes()
        {
            float ember = PowerFlareRules.LampShare(new Color(1f, 0.24f, 0.06f)), voids = PowerFlareRules.LampShare(new Color(0.50f, 0.22f, 0.98f));
            float storm = PowerFlareRules.LampShare(new Color(0.22f, 0.92f, 0.90f)), glass = PowerFlareRules.LampShare(new Color(0.72f, 0.90f, 1f));
            Assert.That(ember, Is.GreaterThan(0.85f));
            Assert.AreEqual(1f, voids, 0.01f);
            Assert.That(storm, Is.LessThan(0.55f));
            Assert.That(glass, Is.LessThan(storm));
            Assert.AreEqual(0.36f, PowerFlareRules.LampShare(Color.white), 0.001f);
        }

        [Test]
        public void EveryRayHasItsOwnLength()
        {
            float least = 9f, most = 0f;
            for (int i = 0; i < PowerFlareRules.Rays; i++)
            {
                float turn, length, wide;
                PowerFlareRules.Ray(i, out turn, out length, out wide);
                Assert.That(length, Is.InRange(0.4f, 0.97f));
                Assert.That(wide, Is.InRange(0.04f, 0.11f));
                least = Mathf.Min(least, length);
                most = Mathf.Max(most, length);
            }
            Assert.Greater(most - least, 0.2f);
        }

        [Test]
        public void TheEdgeKeepsTheColourOfItsFamily()
        {
            for (int f = 0; f < 4; f++)
            {
                Color edge = PowerFlareRules.FlareAt((WarFamily)f, 0.5f, 0f), line = PowerFlareRules.LineAt((WarFamily)f, 0.12f), deep = PowerFlareRules.Deep((WarFamily)f);
                Assert.Less(Mathf.Min(edge.r, Mathf.Min(edge.g, edge.b)), 0.25f, f + " is pale at its edge");
                Assert.AreEqual(deep.r, line.r, 0.01f);
                Assert.AreEqual(deep.g, line.g, 0.01f);
                Assert.AreEqual(0f, PowerFlareRules.LineAt((WarFamily)f, 0f).a, 0.001f);
                Assert.Greater(PowerFlareRules.LineAt((WarFamily)f, 0.5f).a, 0.99f);
            }
        }
    }
}
