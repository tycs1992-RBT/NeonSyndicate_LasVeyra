using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The plain maths of the breach floors and of the bolts between Spark Hounds.</summary>
    public class BreachFloorRulesTests
    {
        [Test]
        public void PatternRepeatsWithoutASeamAndStaysInRange()
        {
            for (int i = 0; i < 40; i++)
            {
                float v = (i + 0.5f) / 40f;
                Vector4 a = BreachFloorRules.Dot(0.0005f, v), b = BreachFloorRules.Dot(0.9995f, v);
                Assert.Less(Mathf.Abs(a.z - b.z), 0.05f, "noise must meet across the edge");
                Assert.IsTrue(a.x >= 0f && a.x <= 1f && a.y >= 0f && a.y <= 1f && a.w >= 0f && a.w <= 1f);
            }
            Assert.AreEqual(BreachFloorRules.Size * BreachFloorRules.Size * 4, BreachFloorRules.Pattern().Length);
        }

        [Test]
        public void EdgeIsWholeInsideGoneOutsideAndNeverGrowsOutwards()
        {
            Assert.AreEqual(1f, BreachFloorRules.Edge(0.1f, 0.5f), 1e-5f);
            Assert.AreEqual(0f, BreachFloorRules.Edge(1.3f, 0.5f), 1e-5f);
            float last = 1f;
            for (int i = 0; i <= 30; i++)
            {
                float e = BreachFloorRules.Edge(i / 20f, 0.3f);
                Assert.LessOrEqual(e, last + 1e-6f);
                last = e;
            }
        }

        [Test]
        public void RingsGrowAndTheLastCoversTheReach()
        {
            for (int r = 1; r <= BreachFloorRules.Rings; r++) Assert.Greater(BreachFloorRules.RingAt(r), BreachFloorRules.RingAt(r - 1));
            Assert.GreaterOrEqual(BreachFloorRules.RingAt(BreachFloorRules.Rings), BreachFloorRules.Radius);
        }

        [Test]
        public void ArcsJoinOnlyNearHoundsAndNeverMoreThanEight()
        {
            Vector3[] at = new Vector3[40];
            bool[] hound = new bool[40];
            for (int i = 0; i < 40; i++) { at[i] = new Vector3(i % 8, 0f, i / 8); hound[i] = i % 5 != 0; }
            at[39] = new Vector3(500f, 0f, 0f);
            int[] a = new int[16], b = new int[16];
            int seen = 0;
            for (int tick = 0; tick < 9; tick++)
            {
                int n = SwarmArcRules.Pick(at, hound, 40, tick, a, b);
                Assert.LessOrEqual(n, SwarmArcRules.Most);
                seen += n;
                for (int k = 0; k < n; k++)
                {
                    Assert.IsTrue(hound[a[k]] && hound[b[k]] && a[k] != b[k] && a[k] != 39 && b[k] != 39);
                    Assert.LessOrEqual((at[a[k]] - at[b[k]]).magnitude, SwarmArcRules.Within + 1e-4f);
                }
            }
            Assert.Greater(seen, 0);
            Assert.AreEqual(0, SwarmArcRules.Pick(null, hound, 40, 0, a, b));
        }
    }
}
