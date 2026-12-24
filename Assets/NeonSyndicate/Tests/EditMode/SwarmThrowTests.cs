using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The push of a killing blow: how fast a body is thrown, how long it flies whole, when it breaks.</summary>
    public class SwarmThrowTests
    {
        [Test]
        public void AKillThrowsTheBodySixToNineMetresASecondAlongTheBlow()
        {
            for (int i = 0; i <= 20; i++)
                for (int r = 0; r <= 4; r++)
                {
                    Vector3 push = new Vector3(0.6f, 2f, -0.8f) * (0.2f + i * 0.9f);
                    Vector3 v = SwarmFeelRules.Throw(push, r / 4f);
                    Assert.AreEqual(0f, v.y, 1e-6f, "the throw is flat");
                    Assert.GreaterOrEqual(v.magnitude, SwarmFeelRules.ThrowSlow - 1e-4f);
                    Assert.LessOrEqual(v.magnitude, SwarmFeelRules.ThrowFast + 1e-4f);
                    Assert.Greater(Vector3.Dot(v.normalized, new Vector3(0.6f, 0f, -0.8f)), 0.999f, "along the blow");
                }
            Assert.AreEqual(Vector3.zero, SwarmFeelRules.Throw(Vector3.zero, 0.5f), "a blow without a direction throws nothing");
            Assert.AreEqual(Vector3.zero, SwarmFeelRules.Throw(new Vector3(float.NaN, 0f, 1f), 0.5f));
            Assert.Greater(SwarmFeelRules.Throw(Vector3.forward * 12f, 0.5f).magnitude, SwarmFeelRules.Throw(Vector3.forward * 3f, 0.5f).magnitude, "a harder blow throws faster");
        }

        [Test]
        public void ItFliesWholeForTheFirstPartAndBreaksInTheSecond()
        {
            Assert.AreEqual(0.35f, SwarmMesh.ThrownSeconds, 1e-6f);
            Assert.AreEqual(SwarmMesh.ThrownSeconds + SwarmMesh.DyingSeconds, SwarmMesh.GoneSeconds, 1e-6f);
            float last = 0f;
            for (int i = 0; i <= 100; i++)
            {
                float dying = i / 100f, flying = SwarmFeelRules.Flying(dying), breaking = SwarmFeelRules.Breaking(dying), lift = SwarmFeelRules.ThrowLift(dying);
                Assert.GreaterOrEqual(breaking, last);
                last = breaking;
                if (dying < SwarmMesh.ThrownShare - 1e-4f) Assert.AreEqual(0f, breaking, 1e-6f, "it does not break while it flies");
                else Assert.AreEqual(1f, flying, 1e-4f);
                Assert.GreaterOrEqual(lift, -1e-5f);
                Assert.LessOrEqual(lift, SwarmFeelRules.ThrowArc + 1e-5f);
            }
            Assert.AreEqual(0f, SwarmFeelRules.ThrowLift(SwarmMesh.ThrownShare), 1e-4f, "it lands as the breaking begins");
            Assert.AreEqual(1f, SwarmFeelRules.Breaking(1f), 1e-6f);
            // The longest throw stays inside what the culling allows for a dying body.
            Assert.LessOrEqual(SwarmFeelRules.ThrowFast * SwarmMesh.ThrownSeconds, 3.2f);
        }

        [Test]
        public void TheChainBoltIsThickAndStandsLongEnoughToBeSeen()
        {
            Assert.GreaterOrEqual(SwarmFeelRules.ChainWidth(0), 0.22f - 1e-5f);
            Assert.AreEqual(0.3f, SwarmFeelRules.ChainSeconds, 1e-6f);
            Assert.Less(SwarmFeelRules.ChainCore, 0.5f, "the core is the thin part");
        }

        [Test]
        public void TheBodiesHaveTheNewSizes()
        {
            Assert.AreEqual(0.85f, SwarmMesh.Tall[0], 1e-6f);
            Assert.AreEqual(0.9f, SwarmMesh.Tall[3], 1e-6f);
            Assert.AreEqual(1.4f, SwarmMesh.EyeFloats + SwarmMesh.Tall[3] * 0.5f, 1e-4f, "the middle of the Glass Eye floats at 1.4 m");
            for (int k = 0; k < SwarmMesh.Kinds; k++)
            {
                Assert.Less(SwarmFeelRules.FootLift[k], SwarmMesh.Tall[k] * 0.3f);
                Assert.Less(SwarmFeelRules.Bob[k], SwarmMesh.Tall[k] * 0.1f);
            }
        }
    }
}
