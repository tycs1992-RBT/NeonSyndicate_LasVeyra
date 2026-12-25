using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The looks of the city towers and of the rows of gables: no equal neighbours, never lower than today.</summary>
    public class TowerLookRulesTests
    {
        private static void Grid(int columns, int rows, float step, List<float> x, List<float> z, List<float> h, List<int> q)
        {
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < columns; c++) { x.Add(-300f + c * step); z.Add(120f + r * step * 1.5f); h.Add(88f); q.Add(c < columns / 2 ? 0 : 1); }
        }

        [Test]
        public void NeighboursNeverShareATopOrAHeightStep()
        {
            List<float> x = new List<float>(), z = new List<float>(), h = new List<float>();
            List<int> q = new List<int>();
            Grid(10, 2, 70f, x, z, h, q);
            TowerLook[] look = TowerLookRules.Plan(x, z, h, q);
            float[] gap = TowerLookRules.Gaps(x, z);
            HashSet<TowerTop> tops = new HashSet<TowerTop>();
            for (int i = 0; i < look.Length; i++)
            {
                tops.Add(look[i].Top);
                for (int j = i + 1; j < look.Length; j++)
                {
                    if (!TowerLookRules.Near(x, z, gap, i, j) || (look[i].Landmark && look[j].Landmark)) continue;
                    Assert.AreNotEqual(look[i].Top, look[j].Top, "tops of neighbours " + i + " and " + j);
                    Assert.AreNotEqual(look[i].Level, look[j].Level, "height steps of neighbours " + i + " and " + j);
                }
            }
            Assert.GreaterOrEqual(tops.Count, 4, "a skyline of twenty towers shows at least four tops");
        }

        [Test]
        public void EveryQuarterHasOneLandmarkAThirdTaller()
        {
            List<float> x = new List<float>(), z = new List<float>(), h = new List<float>();
            List<int> q = new List<int>();
            Grid(10, 2, 70f, x, z, h, q);
            h[3] = 96f; h[17] = 99f;
            TowerLook[] look = TowerLookRules.Plan(x, z, h, q);
            int[] marks = new int[2];
            for (int i = 0; i < look.Length; i++)
            {
                Assert.GreaterOrEqual(look[i].Lift, 0f);
                Assert.That(look[i].Turn, Is.InRange(0, 3));
                Assert.That(look[i].Tone, Is.InRange(1f - TowerLookRules.ToneSpan - 1e-4f, 1f + TowerLookRules.ToneSpan + 1e-4f));
                if (!look[i].Landmark) { Assert.LessOrEqual(look[i].Lift, TowerLookRules.MaxLift + 1e-5f); continue; }
                marks[q[i]]++;
                Assert.AreEqual(TowerTop.Lantern, look[i].Top);
                Assert.AreEqual(TowerLookRules.LandmarkLift, look[i].Lift, 1e-5f);
            }
            Assert.AreEqual(1, marks[0]);
            Assert.AreEqual(1, marks[1]);
            Assert.IsTrue(look[3].Landmark && look[17].Landmark, "the tallest tower of a quarter is its landmark");
        }

        [Test]
        public void ThePlanIsTheSameEveryTime()
        {
            List<float> x = new List<float>(), z = new List<float>(), h = new List<float>();
            List<int> q = new List<int>();
            Grid(6, 3, 64f, x, z, h, q);
            TowerLook[] a = TowerLookRules.Plan(x, z, h, q), b = TowerLookRules.Plan(x, z, h, q);
            for (int i = 0; i < a.Length; i++) { Assert.AreEqual(a[i].Top, b[i].Top); Assert.AreEqual(a[i].Middle, b[i].Middle); Assert.AreEqual(a[i].Level, b[i].Level); Assert.AreEqual(a[i].Turn, b[i].Turn); }
        }

        [Test]
        public void ATowerNeverEndsLowerThanItsSolidBlock()
        {
            for (int level = 0; level <= TowerLookRules.Levels; level++)
            {
                float lift = level == TowerLookRules.Levels ? TowerLookRules.LandmarkLift : level * TowerLookRules.MaxLift / (TowerLookRules.Levels - 1);
                foreach (float height in new[] { 22f, 60f, 88f, 140f })
                {
                    int n, extra, n0, extra0;
                    float storey, crown, extraStorey, rise, storey0, crown0, extraStorey0, rise0;
                    TowerLookRules.Storeys(18f, 20f, height, lift, out n, out storey, out crown, out extra, out extraStorey, out rise);
                    TowerLookRules.Storeys(18f, 20f, height, 0f, out n0, out storey0, out crown0, out extra0, out extraStorey0, out rise0);
                    Assert.AreEqual(n0, n, "the solid block keeps its storeys");
                    Assert.AreEqual(storey0, storey, 1e-5f);
                    Assert.AreEqual(0, extra0);
                    Assert.AreEqual(1f, rise0, 1e-5f);
                    Assert.GreaterOrEqual(rise, 1f);
                    float foot = TowerLookRules.TopFoot(height, extra, extraStorey);
                    Assert.GreaterOrEqual(foot, height - 1e-4f);
                    Assert.LessOrEqual(foot, height * (1f + lift) + 1e-3f, "the outline rises by no more than the lift");
                }
            }
        }

        [Test]
        public void ARowOfGablesIsNotTheSameGableSevenTimes()
        {
            List<OutPiece> p = new List<OutPiece>();
            int n = LookOutlandRules.Roofs(new OutRect(100f, 40f, 198f, 56f, 4f), "out_roof", p);
            Assert.AreEqual(7, n);
            LookRowRules.Vary(p, 0, true, true);
            Assert.GreaterOrEqual(p.Count, 7);
            for (int i = 0; i < 7; i++)
            {
                float k = p[i].Sy / p[i].Sz;
                Assert.That(k, Is.InRange(0.799f, 1.201f), "ridge within a fifth");
                Assert.IsTrue(p[i].Part == "out_roof" || p[i].Part == "out_roof_step" || p[i].Part == "out_roof_tall" || p[i].Part == "out_roof_broken");
                if (i > 0) Assert.Greater(Mathf.Abs(k - p[i - 1].Sy / p[i - 1].Sz), 0.05f, "two neighbours never have the same ridge");
            }
            int before = p.Count;
            Assert.AreEqual(0, LookRowRules.Vary(p, before, true, true), "a second call from the end changes nothing");
            List<OutPiece> one = new List<OutPiece>();
            LookOutlandRules.Roofs(new OutRect(0f, 0f, 30f, 10f, 4f), "out_roof", one);
            Assert.AreEqual(0, LookRowRules.Vary(one, 0, true, true), "a single roof stays as it is");
        }
    }
}
