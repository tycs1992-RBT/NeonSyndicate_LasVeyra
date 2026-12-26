using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The light of his gloves: a breath at rest, half in a fight, a charge that climbs to the elbow, a flare on a blow, never dark between two moves.</summary>
    public class GloveGlowRulesTests
    {
        private static GloveGlow Fighting(float charge = 0f, float sinceHit = 99f) { return new GloveGlow(true, charge, sinceHit, 0f); }

        [Test]
        public void AtRestItOnlyBreathes()
        {
            for (float t = 0f; t < 8f; t += 0.13f)
                for (int z = 0; z < GloveGlowRules.Zones; z++)
                {
                    float level = GloveGlowRules.Level(z, false, GloveGlow.AtRest, t, false);
                    Assert.Greater(level, 0.05f);
                    Assert.Less(level, 0.2f);
                }
            Assert.AreEqual(1f, GloveGlowRules.Shine(GloveGlowRules.Rest), 0.1f, "at rest the light is what it was before");
        }

        [Test]
        public void InAFightTheHandIsNeverDark()
        {
            for (float t = 0f; t < 6f; t += 0.07f)
            {
                Assert.GreaterOrEqual(GloveGlowRules.Level(GloveGlowRules.Fingers, false, Fighting(), t, false), GloveGlowRules.Fight - 1e-4f, "knuckles and fingertips at half");
                Assert.GreaterOrEqual(GloveGlowRules.Level(GloveGlowRules.Cuff, true, Fighting(), t, false), 0.44f, "the gaps glow up to the elbow");
                Assert.Less(GloveGlowRules.Level(GloveGlowRules.Fingers, false, Fighting(), t, false), 0.62f, "about half, the pulse is small");
            }
            Assert.Greater(GloveGlowRules.Shine(GloveGlowRules.Fight), 2f * GloveGlowRules.Shine(GloveGlowRules.Rest), "a fight reads at once");
        }

        [Test]
        public void TheChargeClimbsFromTheKnucklesToTheElbow()
        {
            Assert.AreEqual(1f, GloveGlowRules.Climbed(GloveGlowRules.Fingers, 0.05f), 1e-4f);
            Assert.Less(GloveGlowRules.Climbed(GloveGlowRules.Cuff, 0.4f), 0.01f, "the cuff waits");
            Assert.Greater(GloveGlowRules.Climbed(GloveGlowRules.Hand, 0.4f), 0.99f);
            Assert.AreEqual(1f, GloveGlowRules.Climbed(GloveGlowRules.Cuff, 1f), 1e-4f);
            float last = 0f;
            for (float c = 0f; c <= 1.001f; c += 0.05f)
            {
                float cuff = GloveGlowRules.Level(GloveGlowRules.Cuff, false, Fighting(c), 0f, true);
                Assert.GreaterOrEqual(cuff, last - 1e-4f, "it only brightens");
                last = cuff;
            }
            for (int z = 0; z < GloveGlowRules.Zones; z++) Assert.AreEqual(1f, GloveGlowRules.Level(z, false, Fighting(1f), 0f, true), 1e-4f, "full at a full charge");
            Assert.AreEqual(1f, GloveGlowRules.Awake(new GloveGlow(false, 0.3f, 99f, 99f)), "a charge wakes them outside a fight too");
        }

        [Test]
        public void ABlowFlaresAndRunsBackUpTheArm()
        {
            Assert.AreEqual(GloveGlowRules.Flare, GloveGlowRules.Level(GloveGlowRules.Fingers, false, Fighting(0f, 0f), 0f, false), 1e-4f);
            Assert.LessOrEqual(GloveGlowRules.FlareSeconds, 0.15f);
            Assert.LessOrEqual(GloveGlowRules.RunSeconds, 0.25f);
            float early = GloveGlowRules.FlareSeconds + 0.02f, late = GloveGlowRules.FlareSeconds + GloveGlowRules.RunSeconds * 0.75f;
            float calmCuff = GloveGlowRules.Level(GloveGlowRules.Cuff, false, Fighting(), 0f, true);
            Assert.Greater(GloveGlowRules.Level(GloveGlowRules.Fingers, false, Fighting(0f, early), 0f, true), GloveGlowRules.Level(GloveGlowRules.Fingers, false, Fighting(0f, late), 0f, true), "the wave leaves the knuckles");
            Assert.Greater(GloveGlowRules.Level(GloveGlowRules.Cuff, false, Fighting(0f, late), 0f, true), calmCuff + 0.1f, "and reaches the elbow");
            Assert.AreEqual(calmCuff, GloveGlowRules.Level(GloveGlowRules.Cuff, false, Fighting(0f, 0.5f), 0f, true), 1e-4f, "then the fight level again");
            Assert.Less(GloveGlowRules.Level(GloveGlowRules.Fingers, false, Fighting(0f, 0f), 0f, true), GloveGlowRules.Flare, "reduced effects: a smaller flare");
        }

        [Test]
        public void ItFadesOverTwoSecondsAfterTheFight()
        {
            Assert.AreEqual(1f, GloveGlowRules.Awake(new GloveGlow(false, 0f, 99f, 0f)), 1e-4f);
            Assert.AreEqual(0.5f, GloveGlowRules.Awake(new GloveGlow(false, 0f, 99f, 1f)), 1e-4f);
            Assert.AreEqual(0f, GloveGlowRules.Awake(new GloveGlow(false, 0f, 99f, GloveGlowRules.FadeSeconds)), 1e-4f);
            Assert.Greater(GloveGlowRules.Level(GloveGlowRules.Fingers, false, new GloveGlow(false, 0f, 99f, 0.4f), 0f, true), 0.4f, "no dark hand right after a move");
        }

        [Test]
        public void AtNightTheLightIsTurnedDownButStaysAboveRest()
        {
            float full = GloveGlowRules.Shine(1f);
            Assert.AreEqual(full, GloveGlowRules.Seen(full, 1f), 1e-5f);
            Assert.Less(GloveGlowRules.Seen(full, 3.5f), full * 0.75f);
            Assert.Greater(GloveGlowRules.Seen(GloveGlowRules.Shine(GloveGlowRules.Fight), 3.5f), 1.5f);
            Assert.AreEqual(0.9f, GloveGlowRules.Seen(0.9f, 3.5f), 1e-5f);
        }
    }
}
