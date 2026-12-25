using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The old ward round the map: it shows in time, only near the border, and nobody flies over it.</summary>
    public sealed class EdgeWardRulesTests
    {
        [Test]
        public void TheWallsEndAboveTheHighestFlight()
        {
            Assert.Greater(EdgeWardRules.Top, TravelMath.SoftCeiling + 10f);
            Assert.Less(EdgeWardRules.Top, EdgeWardRules.Highest, "rooms high above the map stay outside");
        }

        [Test]
        public void NearestFindsTheRightWall()
        {
            float d;
            Assert.AreEqual(new Vector3(-1600f, 5f, 40f), EdgeWardRules.Nearest(new Vector3(-1590f, 5f, 40f), 1600f, 0, out d));
            Assert.AreEqual(10f, d, 0.001f);
            Assert.AreEqual(new Vector3(-1590f, 5f, 1600f), EdgeWardRules.Nearest(new Vector3(-1590f, 5f, 40f), 1600f, 1, out d));
            Assert.AreEqual(1560f, d, 0.001f);
        }

        [Test]
        public void ItShowsOnlyNearTheBorder()
        {
            Assert.AreEqual(0f, EdgeWardRules.Show(200f, 0f));
            Assert.AreEqual(0f, EdgeWardRules.Show(EdgeWardRules.Reach, 0f));
            Assert.AreEqual(1f, EdgeWardRules.Show(EdgeWardRules.Full, 0f));
            Assert.AreEqual(1f, EdgeWardRules.Show(0f, 0f));
            Assert.Greater(EdgeWardRules.Show(12f, 0f), EdgeWardRules.Show(20f, 0f));
        }

        [Test]
        public void AFastDriverSeesItInTime()
        {
            // 60 metres a second straight at it: it begins about 95 m before the wall and stands whole 70 m before it.
            Assert.Greater(EdgeWardRules.Show(90f, 60f), 0f);
            Assert.AreEqual(1f, EdgeWardRules.Show(70f, 60f), 0.001f);
            Assert.AreEqual(0f, EdgeWardRules.Towards(new Vector3(1500f, 0f, 0f), new Vector3(-30f, 0f, 0f), 0), "away from it");
            Assert.AreEqual(30f, EdgeWardRules.Towards(new Vector3(-1500f, 0f, 0f), new Vector3(-30f, 0f, 9f), 0));
        }
    }
}
