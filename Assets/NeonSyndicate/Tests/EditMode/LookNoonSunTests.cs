using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The noon sun is nearly white, morning and evening keep their gold.</summary>
    public class LookNoonSunTests
    {
        private static readonly Color Gold = new Color(1f, 0.78f, 0.48f, 0.5f);

        private static float Light(Color c)
        {
            Color l = c.linear;
            return l.r * 0.30f + l.g * 0.59f + l.b * 0.11f;
        }

        private static float Warmth(Color c)
        {
            Color l = c.linear;
            return l.r / l.b;
        }

        [Test]
        public void TheLastSunIsRoseAndNeverBloodRed()
        {
            Color last = new Color(2.7f, 0.62f, 0f, 0.5f), soft = Atmosphere.LookLowSun(last, 0.02f, 1f), l = soft.linear;
            Assert.AreEqual(Light(last), Light(soft), 0.03f, "the same brightness");
            Assert.Less(l.r / l.g, 4f, "not only red is left");
            Assert.Greater(l.r / l.g, 1.4f, "still a warm light");
            Assert.AreEqual(last.a, soft.a, 1e-5f);
            Assert.AreEqual(Gold, Atmosphere.LookLowSun(Gold, 0.33f, 1f), "a higher sun stays as it is");
            Assert.AreEqual(last, Atmosphere.LookLowSun(last, 0.02f, 0f), "switched off (another world, underground)");
        }

        [Test]
        public void TheRimOfTheSkyBurnsAfterSunsetAndBeforeSunrise()
        {
            Assert.AreEqual(0f, Atmosphere.LookAfterglow(12f), 1e-4f);
            Assert.AreEqual(0f, Atmosphere.LookAfterglow(16.8f), 1e-4f);
            Assert.AreEqual(0f, Atmosphere.LookAfterglow(0f), 1e-4f);
            Assert.AreEqual(0f, Atmosphere.LookAfterglow(20f), 1e-4f);
            Assert.Greater(Atmosphere.LookAfterglow(18.3f), 0.95f);
            Assert.Greater(Atmosphere.LookAfterglow(18.8f), 0.25f, "dusk lasts");
            Assert.AreEqual(Atmosphere.LookAfterglow(18.4f), Atmosphere.LookAfterglow(5.6f), 1e-3f, "the morning is its mirror");
        }

        [Test]
        public void ALowSunKeepsItsGold()
        {
            Assert.AreEqual(Gold, Atmosphere.LookNoonSun(Gold, 0.05f, 1f));
            Assert.AreEqual(Gold, Atmosphere.LookNoonSun(Gold, 0.25f, 1f));
        }

        [Test]
        public void AHighSunIsPalerButJustAsBright()
        {
            Color noon = Atmosphere.LookNoonSun(Gold, 0.9f, 1f);
            Assert.Less(Warmth(noon), Warmth(Gold) * 0.75f, "less orange");
            Assert.Greater(Warmth(noon), 1f, "still warmer than the sky");
            Assert.AreEqual(Light(Gold), Light(noon), 0.01f, "the same brightness");
            Assert.AreEqual(Gold.a, noon.a, 1e-5f);
        }

        [Test]
        public void TheGoldFadesStepByStepAndNotUnderOtherSkies()
        {
            float before = Warmth(Gold);
            for (float height = 0.3f; height <= 0.71f; height += 0.05f)
            {
                float now = Warmth(Atmosphere.LookNoonSun(Gold, height, 1f));
                Assert.Less(now, before, "at height " + height);
                before = now;
            }
            Assert.AreEqual(Gold, Atmosphere.LookNoonSun(Gold, 0.9f, 0f), "switched off (another world, underground)");
        }
    }
}
