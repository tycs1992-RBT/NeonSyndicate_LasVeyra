using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The plain rules of the ward shell, the crown of a clash and the fan of a parry.</summary>
    public class Fight3RulesTests
    {
        private static readonly WarFamily[] All = { WarFamily.Ember, WarFamily.Storm, WarFamily.Void, WarFamily.Glass };

        [Test]
        public void AShellHasSixToNinePlatesWithGapsBetweenThem()
        {
            foreach (WarFamily f in All)
            {
                int count = WardShellRules.Count(f), rows = WardShellRules.Rows(f);
                Assert.That(count, Is.InRange(6, WardShellRules.MaxPlates));
                Assert.AreEqual(0, count % rows, "every row has the same number of plates");
                float slot = Mathf.PI * 2f / (count / rows);
                Assert.Less(WardShellRules.Span(f), slot * 0.75f, "a quarter of every row stays open: " + f);
                for (int i = 0; i < count; i++) Assert.That(WardShellRules.Lift(i, rows), Is.InRange(0.2f, 0.85f));
            }
        }

        [Test]
        public void TwoPlatesAreGoneAtHalfStrengthAndAllWhenItIsEmpty()
        {
            foreach (WarFamily f in All)
            {
                int count = WardShellRules.Count(f);
                Assert.AreEqual(0, WardShellRules.Gone(1f, count));
                Assert.AreEqual(2, WardShellRules.Gone(0.5f, count));
                Assert.AreEqual(count, WardShellRules.Gone(0f, count));
                Assert.GreaterOrEqual(count - WardShellRules.Gone(0.02f, count), 3, "plates are left to burst at the break");
                int last = 0;
                for (int k = 100; k >= 1; k--)
                {
                    int gone = WardShellRules.Gone(k / 100f, count);
                    Assert.GreaterOrEqual(gone, last);
                    last = gone;
                }
            }
            Assert.IsFalse(WardShellRules.Worn(1f));
            Assert.IsTrue(WardShellRules.Worn(0.6f));
            Assert.IsFalse(WardShellRules.Worn(0.72f));
        }

        [Test]
        public void TheOrderOfLossNamesEveryPlateOnce()
        {
            for (int count = 6; count <= 9; count++)
            {
                HashSet<int> seen = new HashSet<int>();
                for (int k = 0; k < count; k++) Assert.IsTrue(seen.Add(WardShellRules.Order(k, count)), "count " + count + " step " + k);
                foreach (int i in seen) Assert.That(i, Is.InRange(0, count - 1));
            }
        }

        [Test]
        public void AHitStrikesThePlateOnItsSideAndSkipsLostOnes()
        {
            foreach (WarFamily f in All)
            {
                int count = WardShellRules.Count(f), rows = WardShellRules.Rows(f);
                for (int i = 0; i < count; i++)
                {
                    float a = WardShellRules.Angle(i, count, 1.3f), lift = WardShellRules.Lift(i, rows);
                    Assert.AreEqual(i, WardShellRules.Nearest(a + 0.05f, lift, 1.3f, f, 0));
                    Assert.AreNotEqual(i, WardShellRules.Nearest(a, lift, 1.3f, f, 1 << i));
                }
                Assert.AreEqual(-1, WardShellRules.Nearest(0f, 0.5f, 0f, f, (1 << count) - 1));
            }
            Assert.AreEqual(0f, WardShellRules.Apart(0.3f, 0.3f + Mathf.PI * 2f), 1e-4f);
        }

        [Test]
        public void APlateIsADarkFaceWithABrightRimAndNeverWhite()
        {
            foreach (WarFamily f in All)
            {
                for (float u = -1f; u <= 1.001f; u += 0.125f) Assert.Greater(WardShellRules.Top(f, u), WardShellRules.Bottom(f, u), f + " at " + u);
                for (int state = 0; state < 3; state++)
                {
                    List<Vector3> p = new List<Vector3>();
                    List<Color> c = new List<Color>();
                    List<int> t = new List<int>();
                    WardShellRules.Build(f, state, p, c, t);
                    Assert.AreEqual(p.Count, c.Count);
                    Assert.LessOrEqual(t.Count / 3, 160, "triangles of a plate");
                    float brightest = 0f;
                    for (int i = 0; i < p.Count; i++)
                    {
                        Assert.IsFalse(float.IsNaN(p[i].x + p[i].y + p[i].z));
                        float max = Mathf.Max(c[i].r, Mathf.Max(c[i].g, c[i].b)), min = Mathf.Min(c[i].r, Mathf.Min(c[i].g, c[i].b));
                        // The paint multiplies by 2.2: no channel may pass white, and the weakest stays far under the strongest.
                        Assert.LessOrEqual(max * 2.2f, 1f);
                        Assert.LessOrEqual(min, max * 0.3f + 1e-4f, "saturated: " + f);
                        brightest = Mathf.Max(brightest, max * c[i].a);
                    }
                    Assert.Greater(brightest, 0.3f, "the rim is bright");
                    // The face is the first quad of every plate: it covers less than two thirds at rest.
                    if (state != 1) Assert.Less(c[0].a, 0.6f);
                }
                Assert.IsTrue(WardShellRules.Inside(f, 0f, 0f));
                Assert.IsFalse(WardShellRules.Inside(f, 5f, 0f));
            }
        }

        [Test]
        public void ALostPlateFliesOutAndShrinksAway()
        {
            Assert.AreEqual(0f, WardShellRules.FlyOut(0f), 1e-5f);
            Assert.AreEqual(1f, WardShellRules.FlyOut(1f), 1e-5f);
            Assert.Greater(WardShellRules.FlyOut(0.5f), 0.5f);
            Assert.AreEqual(1f, WardShellRules.FlySize(0f), 1e-5f);
            Assert.AreEqual(0f, WardShellRules.FlySize(1f), 1e-5f);
        }

        [Test]
        public void TheCrownLeansToTheLoserAndTheWinnersHalfIsBigger()
        {
            Assert.Greater(ClashCrownRules.Sweep(1f, 1), 0f);
            Assert.Greater(ClashCrownRules.Sweep(1f, -1), 0f, "winning, both halves lean towards them");
            Assert.Less(ClashCrownRules.Sweep(-1f, 1), 0f);
            Assert.Less(ClashCrownRules.Sweep(-1f, -1), 0f, "losing, both halves lean towards me");
            Assert.Greater(ClashCrownRules.Sweep(0f, 1), 0f);
            Assert.Less(ClashCrownRules.Sweep(0f, -1), 0f);
            Assert.Greater(ClashCrownRules.Size(0.8f, 1), ClashCrownRules.Size(0.8f, -1));
            Assert.Greater(ClashCrownRules.Size(-0.8f, -1), ClashCrownRules.Size(-0.8f, 1));
            Assert.AreEqual(0, ClashCrownRules.Chevrons(0f));
            Assert.AreEqual(3, ClashCrownRules.Chevrons(-1f));
            Assert.Greater(ClashCrownRules.ChevronAt(1, 0.2f), ClashCrownRules.ChevronAt(0, 0.2f));
            for (float b = -1f; b <= 1f; b += 0.05f) Assert.GreaterOrEqual(Mathf.Abs(ClashCrownRules.Sweep(b, 1)), 0.08f - 1e-5f);
        }

        [Test]
        public void TheFanOfAParrySnapsOpenInBothColoursAndIsGoneInTime()
        {
            Assert.AreEqual(8, ParryFanRules.Shards);
            Assert.AreEqual(1f, ParryFanRules.Open(0.05f), 1e-4f);
            Assert.Greater(ParryFanRules.Open(0.02f), 0.7f);
            Assert.AreEqual(0f, ParryFanRules.Alpha(ParryFanRules.Seconds));
            Assert.AreEqual(1f, ParryFanRules.Alpha(0f), 1e-5f);
            int mine = 0;
            for (int k = 0; k < ParryFanRules.Shards; k++)
            {
                if (ParryFanRules.Mine(k)) mine++;
                Assert.AreEqual(-ParryFanRules.Angle(ParryFanRules.Shards - 1 - k), ParryFanRules.Angle(k), 1e-3f);
                // Long and thin: at least twelve times as long as wide.
                Assert.Greater(ParryFanRules.Length(k), ParryFanRules.Wide * 12f);
            }
            Assert.AreEqual(4, mine);
            Assert.Less(ParryFanRules.Ring(0.35f), 0.7f);
        }
    }
}
