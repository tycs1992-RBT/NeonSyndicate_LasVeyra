using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The pure rules of the foe rim (F5): strength by hour, hall and Veil, width by distance, the bits of a body.</summary>
    public class LookFoeTests
    {
        [Test]
        public void ByDayInTheOpenThereIsNoRimAndTheNightHallAndVeilHaveTheirStrength()
        {
            Assert.AreEqual(0f, LookFoeRules.Strength(0f, 0f, 0f, 0f), 1e-6f);
            Assert.AreEqual(0f, LookFoeRules.Strength(0f, 1f, 0f, 0f), 1e-6f, "rain by day changes nothing");
            Assert.AreEqual(0.6f, LookFoeRules.Strength(1f, 0f, 0f, 0f), 1e-5f);
            Assert.AreEqual(0.7f, LookFoeRules.Strength(1f, 1f, 0f, 0f), 1e-5f);
            Assert.AreEqual(0.5f, LookFoeRules.Strength(0f, 0f, 1f, 0f), 1e-5f);
            Assert.AreEqual(0.6f, LookFoeRules.Strength(1f, 0f, 1f, 0f), 1e-5f, "a hall at night is not weaker than the street");
            Assert.AreEqual(1f, LookFoeRules.Strength(0f, 0f, 0f, 1f), 1e-5f);
            Assert.AreEqual(1f, LookFoeRules.Strength(1f, 1f, 1f, 1f), 1e-5f);
            Assert.That(LookFoeRules.Strength(0.5f, 0f, 0f, 0.5f), Is.InRange(0.6f, 0.7f));
        }

        [Test]
        public void TheStrengthArrivesInHalfASecondAndNeverOvershoots()
        {
            float s = 0f;
            for (int i = 0; i < 30; i++)
            {
                float next = LookFoeRules.Ease(s, 1f, 1f / 60f);
                Assert.GreaterOrEqual(next, s);
                Assert.LessOrEqual(next, 1f);
                s = next;
            }
            Assert.Greater(s, 0.94f);
            Assert.AreEqual(0.4f, LookFoeRules.Ease(0.4f, 1f, 0f), 1e-6f);
            for (int i = 0; i < 120; i++) s = LookFoeRules.Ease(s, 0f, 1f / 60f);
            Assert.AreEqual(0f, s, 1e-6f, "it comes to rest exactly, so the day costs nothing");
        }

        [Test]
        public void AtTwentyFiveMetresTheRimIsStillTwoPixelsWide()
        {
            // A chest is 0.4 m across. Counted are the pixels on each side where the rim keeps a quarter of its light or more.
            float chest = LookFoeRules.RimPixels(25f, 0.2f, 1080f, 60f, 0.25f);
            Assert.GreaterOrEqual(chest, 2f, "chest at 25 m");
            Assert.Less(LookFoeRules.RimPixels(25f, 0.2f, 1080f, 60f, 0.3f) / (0.2f * 1080f / (2f * 25f * Mathf.Tan(30f * Mathf.Deg2Rad))), 0.6f, "it stays an edge, not a fill");
            float near = LookFoeRules.RimPixels(3f, 0.2f, 1080f, 60f, 0.3f);
            Assert.That(near, Is.InRange(2f, 12f), "thin close by");
            Assert.AreEqual(LookFoeRules.NearPower, LookFoeRules.Power(0f), 1e-5f);
            Assert.Less(LookFoeRules.Near(2f), 0.7f, "a body two metres away keeps its own colours");
            Assert.AreEqual(1f, LookFoeRules.Near(12f), 1e-5f);
            Assert.Less(LookFoeRules.Power(25f), 1.3f);
            Assert.AreEqual(LookFoeRules.Power(25f), LookFoeRules.Power(70f), 1e-6f);
            Assert.AreEqual(1f, LookFoeRules.Fade(60f), 1e-6f);
            Assert.AreEqual(0f, LookFoeRules.Fade(80f), 1e-6f);
            Assert.That(LookFoeRules.Fade(70f), Is.InRange(0.4f, 0.6f));
            Assert.AreEqual(0f, LookFoeRules.Edge(1f, 10f), 1e-6f, "a face turned to the eye has none");
            Assert.AreEqual(1f, LookFoeRules.Edge(0f, 10f), 1e-6f);
        }

        [Test]
        public void TheWordKeepsEveryOtherBitAndComesOffWhole()
        {
            uint theirs = 0x00FFFFFFu | (1u << 31);
            for (int f = -1; f < 5; f++)
            {
                int code = LookFoeRules.Code(f);
                Assert.That(code, Is.InRange(1, 5));
                uint word = LookFoeRules.Word(code, true, 3, true);
                Assert.AreEqual(0u, word & ~LookFoeRules.AllBits, "only its own bits");
                uint mask = LookFoeRules.Apply(theirs, word);
                Assert.AreEqual(theirs, mask & ~LookFoeRules.AllBits, "light layers and decals keep their bits");
                Assert.AreEqual((uint)code, (mask >> LookFoeRules.Shift) & 7u);
                Assert.AreEqual(theirs, LookFoeRules.Apply(mask, 0u), "unmarking gives the old mask back");
            }
            Assert.AreEqual(LookFoeRules.Neutral, LookFoeRules.Code(9));
            Assert.AreEqual(0u, LookFoeRules.Word(0, true, 3, true), "no code, no bits");
            Assert.AreEqual(0u, LookFoeRules.AllBits & 0x80FFFFFFu, "the low 24 bits and the top bit are never taken");
        }

        [Test]
        public void TheLockedTargetTheWoundUpBlowAndTheSwarmHaveTheirGain()
        {
            Assert.AreEqual(1f, LookFoeRules.Gain(LookFoeRules.Word(1, false, 0, false)), 1e-5f);
            Assert.AreEqual(1.5f, LookFoeRules.Gain(LookFoeRules.Word(2, true, 0, false)), 1e-5f);
            Assert.AreEqual(2f, LookFoeRules.Gain(LookFoeRules.Word(3, false, 3, false)), 1e-5f);
            Assert.AreEqual(0.5f, LookFoeRules.Gain(LookFoeRules.Word(4, false, 0, true)), 1e-5f);
            Assert.AreEqual(0, LookFoeRules.WindLevel(0f));
            Assert.AreEqual(1, LookFoeRules.WindLevel(0.1f));
            Assert.AreEqual(3, LookFoeRules.WindLevel(1f));
            for (int kind = 0; kind < 4; kind++)
            {
                uint word = (uint)(LookFoeRules.SwarmFoe(kind) + 0.5f) << LookFoeRules.Shift;
                Assert.AreEqual((uint)(kind + 1), (word >> LookFoeRules.Shift) & 7u);
                Assert.AreEqual(0.5f, LookFoeRules.Gain(word), 1e-5f);
            }
            for (int code = 1; code <= 5; code++)
            {
                Vector3 t = LookFoeRules.Tint(code);
                Assert.Greater(Mathf.Max(t.x, Mathf.Max(t.y, t.z)), 0.9f, "a clear colour");
                Assert.Greater(Mathf.Max(t.x, Mathf.Max(t.y, t.z)) - Mathf.Min(t.x, Mathf.Min(t.y, t.z)), 0.45f, "never plain white");
            }
            Assert.AreEqual(Vector3.zero, LookFoeRules.Tint(0));
        }
    }
}
