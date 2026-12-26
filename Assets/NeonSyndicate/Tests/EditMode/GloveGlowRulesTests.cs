using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The light of his gloves: a deep ember at rest, lit fists in a fight, brighter step by step with a charge, a flash on a blow, never dark between two moves.</summary>
    public class GloveGlowRulesTests
    {
        private static GloveGlow Fighting(float charge = 0f, float sinceHit = 99f) { return new GloveGlow(true, charge, sinceHit, 0f); }

        [Test]
        public void EveryPartGoesRestFightHalfFullFlareInThatOrder()
        {
            for (int z = 0; z < GloveGlowRules.Zones; z++)
                for (int gap = 0; gap < 2; gap++)
                    for (int calm = 0; calm < 2; calm++)
                        for (float t = 0f; t < 5f; t += 0.11f)
                        {
                            bool g = gap == 1, c = calm == 1;
                            float rest = GloveGlowRules.Level(z, g, GloveGlow.AtRest, t, c), fight = GloveGlowRules.Level(z, g, Fighting(), t, c);
                            float half = GloveGlowRules.Level(z, g, Fighting(0.5f), t, c), full = GloveGlowRules.Level(z, g, Fighting(1f), t, c);
                            float flare = GloveGlowRules.Level(z, g, Fighting(0f, 0f), t, c), flareFull = GloveGlowRules.Level(z, g, Fighting(1f, 0f), t, c);
                            Assert.Less(rest * 1.5f, fight, "rest is clearly under a fight (rest is twice the old glow, to read from far by day)");
                            Assert.Less(rest * 2.4f, half, "and far under half a charge");
                            Assert.Less(fight * 1.3f, half, "half a charge is clearly over a fight");
                            Assert.Less(half * 1.6f, full, "a full charge is clearly over half");
                            Assert.Less(full, flareFull, "a blow out of a full charge still flashes");
                            Assert.Less(fight * 2f, flare, "nobody can miss the flash");
                            if (!c) Assert.Less(full * 1.9f, flare, "the flash is twice a full charge");
                        }
        }

        [Test]
        public void TheStrengthsAreAboutOneThirdOneTwoFourEight()
        {
            Assert.AreEqual(GloveGlowRules.Rest, GloveGlowRules.Level(GloveGlowRules.Hand, false, GloveGlow.AtRest, 0f, true), 1e-4f);
            Assert.AreEqual(0.6f, GloveGlowRules.Rest, 1e-4f, "rest is twice the old 0.3, so the family reads from far by day");
            Assert.AreEqual(1f, GloveGlowRules.Level(GloveGlowRules.Fingers, false, Fighting(), 0f, true), 1e-4f);
            Assert.AreEqual(2f, GloveGlowRules.Level(GloveGlowRules.Fingers, false, Fighting(0.5f), 0f, true), 0.02f);
            for (int z = 0; z < GloveGlowRules.Zones; z++)
            {
                Assert.AreEqual(4f, GloveGlowRules.Level(z, false, Fighting(1f), 0f, true), 1e-4f);
                Assert.AreEqual(8f, GloveGlowRules.Level(z, true, Fighting(0f, 0f), 0f, false), 1e-4f);
                Assert.AreEqual(8f, GloveGlowRules.Level(z, false, Fighting(0f, GloveGlowRules.FlareSeconds), 0f, false), 1e-4f, "it holds 0.15 s");
            }
            Assert.AreEqual(4.5f, GloveGlowRules.Level(GloveGlowRules.Hand, false, Fighting(0f, 0f), 0f, true), 1e-4f, "reduced effects: half the flare");
        }

        [Test]
        public void InAFightTheHandIsNeverDarkAndTheChargeOnlyBrightens()
        {
            for (float t = 0f; t < 6f; t += 0.07f)
                for (int z = 0; z < GloveGlowRules.Zones; z++)
                {
                    Assert.GreaterOrEqual(GloveGlowRules.Level(z, false, Fighting(), t, false), GloveGlowRules.Fight - 1e-4f);
                    Assert.Less(GloveGlowRules.Level(z, false, Fighting(), t, false), 1.1f, "the pulse is small");
                    float rest = GloveGlowRules.Level(z, false, GloveGlow.AtRest, t, false);
                    Assert.That(rest, Is.InRange(0.55f, 0.65f), "a breath");
                }
            for (int z = 0; z < GloveGlowRules.Zones; z++)
            {
                float last = 0f;
                for (float c = 0f; c <= 1.001f; c += 0.05f)
                {
                    float now = GloveGlowRules.Level(z, false, Fighting(c), 0f, true);
                    Assert.GreaterOrEqual(now, last - 1e-4f);
                    last = now;
                }
            }
            Assert.Greater(GloveGlowRules.Climbed(GloveGlowRules.Fingers, 0.3f), GloveGlowRules.Climbed(GloveGlowRules.Cuff, 0.3f), "the light reaches the knuckles first");
            Assert.AreEqual(1f, GloveGlowRules.Awake(new GloveGlow(false, 0.3f, 99f, 99f)), "a charge wakes them outside a fight too");
        }

        [Test]
        public void ABlowFallsBackWithinAThirdOfASecond()
        {
            float fight = GloveGlowRules.Level(GloveGlowRules.Hand, false, Fighting(), 0f, true);
            float mid = GloveGlowRules.Level(GloveGlowRules.Hand, false, Fighting(0f, GloveGlowRules.FlareSeconds + GloveGlowRules.BackSeconds * 0.5f), 0f, true);
            Assert.Greater(mid, fight);
            Assert.Less(mid, GloveGlowRules.Flare);
            Assert.AreEqual(fight, GloveGlowRules.Level(GloveGlowRules.Hand, false, Fighting(0f, GloveGlowRules.FlareSeconds + GloveGlowRules.BackSeconds), 0f, true), 1e-4f);
            Assert.LessOrEqual(GloveGlowRules.FlareSeconds, 0.15f);
            Assert.LessOrEqual(GloveGlowRules.BackSeconds, 0.3f);
            Assert.Greater(GloveGlowRules.Level(GloveGlowRules.Hand, false, new GloveGlow(false, 0f, 0f, 0f), 0f, false), 7.9f, "a blow outside a fight flashes too");
        }

        [Test]
        public void ItFadesOverTwoSecondsAfterTheFight()
        {
            Assert.AreEqual(1f, GloveGlowRules.Awake(new GloveGlow(false, 0f, 99f, 0f)), 1e-4f);
            Assert.AreEqual(0.5f, GloveGlowRules.Awake(new GloveGlow(false, 0f, 99f, 1f)), 1e-4f);
            Assert.AreEqual(0f, GloveGlowRules.Awake(new GloveGlow(false, 0f, 99f, GloveGlowRules.FadeSeconds)), 1e-4f);
            Assert.Greater(GloveGlowRules.Level(GloveGlowRules.Fingers, false, new GloveGlow(false, 0f, 99f, 0.4f), 0f, true), 0.85f, "no dark hand right after a move");
        }

        [Test]
        public void TheColourGoesFromTheFamilyColourToNearlyWhite()
        {
            Assert.AreEqual(0f, GloveGlowRules.White(GloveGlowRules.Rest));
            Assert.AreEqual(0f, GloveGlowRules.White(GloveGlowRules.Fight));
            Assert.That(GloveGlowRules.White(2f), Is.InRange(0.2f, 0.35f));
            Assert.AreEqual(0.8f, GloveGlowRules.White(GloveGlowRules.Full), 1e-4f);
            Assert.AreEqual(0.95f, GloveGlowRules.White(GloveGlowRules.Flare), 1e-4f);
            Assert.Less(GloveGlowRules.White(99f), 1f, "never plain white");
        }

        [Test]
        public void TheLightRoundTheFistReachesTheCoatAndTheGround()
        {
            Assert.AreEqual(0f, GloveGlowRules.Reach(0.34f), "off at rest, also at the top of the breath");
            Assert.AreEqual(0f, GloveGlowRules.Halo(0.34f));
            Assert.AreEqual(0f, GloveGlowRules.Lamp(0.34f, 1f));
            Assert.AreEqual(1.5f, GloveGlowRules.Reach(GloveGlowRules.Fight), 1e-4f);
            Assert.AreEqual(3f, GloveGlowRules.Reach(GloveGlowRules.Full), 1e-4f);
            Assert.AreEqual(5f, GloveGlowRules.Reach(GloveGlowRules.Flare), 1e-4f);
            Assert.Less(GloveGlowRules.Halo(GloveGlowRules.Fight), 0.25f, "small in a fight");
            Assert.Greater(GloveGlowRules.Halo(GloveGlowRules.Flare), 0.7f, "big in a flare");
            float last = 0f;
            for (float l = 0.3f; l <= 8f; l += 0.1f)
            {
                Assert.GreaterOrEqual(GloveGlowRules.Lamp(l, 1f), last - 1e-4f);
                last = GloveGlowRules.Lamp(l, 1f);
            }
            Assert.Less(GloveGlowRules.Lamp(GloveGlowRules.Full, 3.5f), GloveGlowRules.Lamp(GloveGlowRules.Full, 1f) * 0.5f, "at night it must not blind");
        }

        [Test]
        public void AtNightTheGlowIsTurnedDownButKeepsItsOrder()
        {
            Assert.AreEqual(4f, GloveGlowRules.Seen(4f, 1f), 1e-5f);
            Assert.Less(GloveGlowRules.Seen(4f, 3.5f), 3f);
            Assert.AreEqual(0.3f, GloveGlowRules.Seen(GloveGlowRules.Rest, 3.5f), 0.01f, "by night the rest glow is about the old one");
            Assert.AreEqual(GloveGlowRules.Rest, GloveGlowRules.Seen(GloveGlowRules.Rest, 1f), 1e-5f);
            Assert.AreEqual(1f, GloveGlowRules.Seen(1f, 3.5f), 1e-5f);
            Assert.Less(GloveGlowRules.Seen(1f, 3.5f), GloveGlowRules.Seen(2f, 3.5f));
            Assert.Less(GloveGlowRules.Seen(2f, 3.5f) * 1.4f, GloveGlowRules.Seen(4f, 3.5f));
            Assert.Less(GloveGlowRules.Seen(4f, 3.5f) * 1.5f, GloveGlowRules.Seen(8f, 3.5f));
        }

        [Test]
        public void TheGlintIsRaysAndAHeartNotABall()
        {
            Assert.AreEqual(1f, HandLightRules.Glint(0f, 0f), 1e-4f);
            Assert.AreEqual(0f, HandLightRules.Glint(1f, 0.2f));
            Assert.Greater(HandLightRules.Glint(0.5f, 0f), 0.4f, "on a long ray");
            Assert.Less(HandLightRules.Glint(0.46f, 0.19f), 0.1f, "between the rays it is nearly clear");
            Assert.Greater(HandLightRules.Glint(0.25f, 0.25f), HandLightRules.Glint(0.33f, 0.14f), "a short ray between two long ones");
            Assert.Less(HandLightRules.Glint(0.55f, 0.55f), 0.1f, "the short rays end early");
        }
    }
}
