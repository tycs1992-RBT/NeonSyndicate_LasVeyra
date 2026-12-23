using System;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The far background: the bell counts hours, cars follow the day, wind follows height, insects follow the night.</summary>
    public class LookTownTests
    {
        [Test]
        public void TheBellRingsOncePerHourAndFourTimesAtTheGreatHours()
        {
            int one = 0, great = 0;
            float hour = 0.05f;
            for (int i = 0; i < 24 * 300; i++)
            {
                float next = hour + 1f / 300f;
                if (next >= 24f) next -= 24f;
                int s = LookTownRules.Strokes(hour, next);
                if (s == 1) one++;
                else if (s == 4) great++;
                else Assert.AreEqual(0, s);
                hour = next;
            }
            Assert.AreEqual(20, one);
            Assert.AreEqual(4, great);
            Assert.AreEqual(4, LookTownRules.Strokes(23.99f, 0.01f), "midnight");
            Assert.AreEqual(0, LookTownRules.Strokes(9f, 14f), "a clock set by hand does not ring");
            Assert.AreEqual(0, LookTownRules.Strokes(14f, 13.5f), "nor one set back");
            Assert.AreEqual(0, LookTownRules.Strokes(8f, 8f));
        }

        [Test]
        public void TheBellFadesWithDistance()
        {
            Assert.Greater(LookTownRules.Bell(0f), LookTownRules.Bell(200f));
            Assert.Greater(LookTownRules.Bell(200f), LookTownRules.Bell(1400f));
            Assert.Greater(LookTownRules.Bell(9000f), 0.05f, "a hint is left everywhere");
        }

        [Test]
        public void CarsFollowTheDay()
        {
            Assert.Less(LookTownRules.NextPass(8f, 0.5f), LookTownRules.NextPass(13f, 0.5f), "rush hour");
            Assert.Less(LookTownRules.NextPass(13f, 0.5f), LookTownRules.NextPass(3f, 0.5f), "night");
            Assert.Greater(LookTownRules.NextPass(8f, 0f), 4f, "never a row of cars");
            Assert.IsFalse(LookTownRules.IsHorn(3f, 0f), "nobody honks at night");
            Assert.IsTrue(LookTownRules.IsHorn(12f, 0.1f));
            Assert.IsFalse(LookTownRules.IsHorn(12f, 0.5f));
        }

        [Test]
        public void WindFollowsHeightAndInsectsTheNight()
        {
            Assert.AreEqual(0f, LookTownRules.RoofWind(1.5f, false));
            Assert.Greater(LookTownRules.RoofWind(30f, false), 0.1f);
            Assert.Greater(LookTownRules.RoofWind(90f, false), LookTownRules.RoofWind(30f, false));
            Assert.LessOrEqual(LookTownRules.RoofWind(1200f, false), 0.361f);
            Assert.AreEqual(0f, LookTownRules.RoofWind(90f, true), "not inside");
            Assert.Greater(LookTownRules.Insects(true, false, 1f, 0f), 0.1f);
            Assert.AreEqual(0f, LookTownRules.Insects(true, false, 0f, 0f), "not by day");
            Assert.AreEqual(0f, LookTownRules.Insects(true, true, 1f, 0f), "not in snow");
            Assert.AreEqual(0f, LookTownRules.Insects(false, false, 1f, 0f), "not in the city");
            Assert.AreEqual(0f, LookTownRules.Insects(true, false, 1f, 0.8f), "not in rain");
        }

        [Test]
        public void EverySoundIsCleanAndTheLoopsHaveNoSeam()
        {
            foreach (TownSound s in Enum.GetValues(typeof(TownSound)))
            {
                float[] b = LookTownRules.Make(s);
                if (s != TownSound.RoofWind && s != TownSound.Insects)
                {
                    float p;
                    LookStepTests.Check(b, s.ToString(), out p);
                    continue;
                }
                float peak = 0f, step = 0f;
                double sum = 0;
                for (int i = 0; i < b.Length; i++)
                {
                    peak = Mathf.Max(peak, Mathf.Abs(b[i]));
                    sum += b[i];
                    if (i > 0) step = Mathf.Max(step, Mathf.Abs(b[i] - b[i - 1]));
                }
                Assert.Less(peak, 0.98f, s + " clips");
                Assert.Less(Math.Abs(sum / b.Length), 0.001, s + " has an offset");
                Assert.LessOrEqual(Mathf.Abs(b[0] - b[b.Length - 1]), step, s + ": the seam is no bigger than any other step");
            }
        }
    }
}
