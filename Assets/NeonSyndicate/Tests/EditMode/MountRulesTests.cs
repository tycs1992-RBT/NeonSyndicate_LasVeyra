using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The ridge round the map: which carved mountain stands where, and that nothing leaves its old footprint.</summary>
    public class MountRulesTests
    {
        [Test]
        public void NeighboursInOneLandNeverShareAPart()
        {
            foreach (string rock in new[] { "red", "pale", "dark", "grey", "frost" })
                for (int i = 0; i < 64; i++) Assert.AreNotEqual(MountRules.Part(rock, i), MountRules.Part(rock, i + 1), rock + " " + i);
            Assert.IsTrue(MountRules.Part("red", 3).StartsWith("mount_mesa"));
            Assert.IsTrue(MountRules.Part("grey", 3).StartsWith("mount_alp"));
        }

        [Test]
        public void SnowLiesInTheNorthAndTheWestOnly()
        {
            Assert.AreEqual("mount_grey", MountRules.Skin("grey", 0f));
            Assert.AreEqual("mount_snow", MountRules.Skin("grey", 0.6f));
            Assert.AreEqual("mount_redsnow", MountRules.Skin("red", 0.6f));
            Assert.AreEqual("mount_frost", MountRules.Skin("frost", 1f));
            Assert.AreEqual(0f, MountRules.SnowLine("mount_red"));
            Assert.Greater(MountRules.SnowLine("mount_far"), MountRules.SnowLine("mount_snow"));
        }

        [Test]
        public void EverySettingSeesTheRidgeFromTheMiddleOfTheMap()
        {
            // The ridge stands 80 to 300 m behind the border, in the corners up to 1.42 times as far from the middle.
            foreach (float view in new[] { 700f, 1000f, 1500f, 2200f })
            {
                Assert.GreaterOrEqual(MountRules.Horizon(view), (CityLayout.MapHalf + 300f) * 1.42f, "view distance " + view);
                Assert.Greater(MountRules.Horizon(view), view);
            }
        }

        [Test]
        public void FarRangesCloseTheHorizonOutsideTheMap()
        {
            List<MountainSpec> far = new List<MountainSpec>();
            MountRules.FarRanges(far, CityLayout.MapHalf);
            Assert.AreEqual(MountRules.FarCount, far.Count);
            for (int i = 0; i < far.Count; i++)
            {
                MountainSpec m = far[i];
                // The nearest any part of it comes to the map: its place less the reach of its short side, turned a little.
                float reach = m.Radii.z + m.Radii.x * Mathf.Sin(14f * Mathf.Deg2Rad), at = Mathf.Max(Mathf.Abs(m.Position.x), Mathf.Abs(m.Position.z));
                Assert.Greater(at - reach, CityLayout.MapHalf + 60f, "far mountain " + i);
                MountainSpec n = far[(i + 1) % far.Count];
                float gap = MathUtil.FlatDistance(m.Position, n.Position);
                Assert.Less(gap, m.Radii.x + n.Radii.x, "the chain is closed at " + i);
            }
        }

        [Test]
        public void EveryPartKeepsInsideTheFootprintAndReachesBelowTheGround()
        {
            foreach (string[] set in new[] { MountRules.Alps, MountRules.Tables })
                foreach (string name in set)
                {
                    LookPart p = LookKit.Get(name);
                    Assert.IsNotNull(p, name);
                    Assert.AreEqual(3, p.Levels.Length, name);
                    foreach (Mesh level in p.Levels)
                        foreach (Vector3 v in level.vertices)
                            Assert.LessOrEqual(v.x * v.x + v.z * v.z, 1.0001f, name + " leaves the ellipse the layout keeps free");
                    Assert.AreEqual(1f, p.Bounds.max.y, 0.02f, name);
                    Assert.Less(p.Bounds.min.y, -0.03f, name);
                    Assert.Less(p.Levels[2].triangles.Length, p.Levels[0].triangles.Length / 6, name);
                }
        }
    }
}
