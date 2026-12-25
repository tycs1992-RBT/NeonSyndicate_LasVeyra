using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The far lights of the city: which storeys are lit, their colours, and the crystal of a tower's crown.</summary>
    public class LookFarLightTests
    {
        [Test]
        public void TheVeinOfATowerAlwaysFillsTheTopStoreyAndOftenAllOfThem()
        {
            int whole = 0, all = 0;
            for (int x = -30; x < 30; x++)
                for (int n = 1; n < 10; n++)
                {
                    Vector3 foot = new Vector3(x * 41.5f, 0.2f, n * 77f - x * 9f);
                    int low = LookFarLightRules.VeinEnd(foot, n);
                    Assert.That(low, Is.InRange(0, n - 1), "at least the top storey has crystal");
                    Assert.AreEqual(low, LookFarLightRules.VeinEnd(foot, n), "the same tower must look the same every time");
                    if (n < 4) continue;
                    all++;
                    if (low == 0) whole++;
                }
            Assert.That(whole / (float)all, Is.InRange(0.35f, 0.75f), "many towers are filled from the crown to the first storey");
            Assert.AreEqual(0, LookFarLightRules.VeinEnd(Vector3.zero, 0));
        }

        [Test]
        public void AboutThreeStoreysInFiveAreLitAndAlwaysTheSame()
        {
            int lit = 0, all = 0;
            for (int x = -20; x < 20; x++)
                for (int y = 0; y < 8; y++)
                {
                    Vector3 at = new Vector3(x * 37.5f, 4f + y * 11f, x * 13f - y);
                    float roll = LookFarLightRules.Roll(at, 3);
                    Assert.AreEqual(roll, LookFarLightRules.Roll(at, 3), "the same place must give the same light");
                    Assert.That(roll, Is.InRange(0f, 1f));
                    all++;
                    if (roll < LookFarLightRules.StoreyShare) lit++;
                }
            Assert.That(lit / (float)all, Is.InRange(0.48f, 0.72f), "a city with every storey lit looks like an office block, with few it looks empty");
        }

        [Test]
        public void EveryFamilyHangsInSomeCrownAndTheLandLeads()
        {
            int[] seen = new int[4];
            for (int i = 0; i < 400; i++) seen[(int)LookFarLightRules.Crown(new Vector3(i * 23.5f, 60f, i * -7.5f), WarFamily.Storm)]++;
            for (int f = 0; f < 4; f++) Assert.Greater(seen[f], 20, "family " + (WarFamily)f + " is hardly seen");
            Assert.Greater(seen[(int)WarFamily.Storm], 180, "the family of the land leads");
        }

        [Test]
        public void ACrownCrystalFitsBetweenTheRibs()
        {
            foreach (float wide in new[] { 6f, 9f, 14f, 20f, 26f })
            {
                float high = Mathf.Clamp(wide * 0.62f, 7f, 15f), tall = LookFarLightRules.CrownTall(wide, high);
                Assert.LessOrEqual(0.26f * high + tall, high * 0.98f, "it would stick out of a crown of " + wide + " m");
                Assert.GreaterOrEqual(tall, 2.5f);
            }
        }

        [Test]
        public void NoLightBurnsWhite()
        {
            for (int f = 0; f < 4; f++) Deep(LookFarLightRules.Of((WarFamily)f));
            for (int i = 0; i < 50; i++) Deep(LookFarLightRules.Warm(new Vector3(i * 11f, 7f, i * 3f)));
        }

        private static void Deep(Color c)
        {
            float low = Mathf.Min(c.r, Mathf.Min(c.g, c.b)), high = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
            Assert.Less(low, high * 0.40f, "a pale light turns to plain white at night: " + c);
        }

        [Test]
        public void TheStarsComeWithTheNight()
        {
            Assert.AreEqual(0f, LookFarLightRules.Amount(0f));
            Assert.AreEqual(1f, LookFarLightRules.Amount(1f));
            Assert.Less(LookFarLightRules.Amount(0.2f), LookFarLightRules.Amount(0.4f));
        }
    }
}
