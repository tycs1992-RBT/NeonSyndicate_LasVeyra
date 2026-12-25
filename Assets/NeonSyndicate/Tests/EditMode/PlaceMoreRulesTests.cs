using NUnit.Framework;

namespace NeonSyndicate.Tests
{
    /// <summary>The plain rules of the second dressing of the hidden places.</summary>
    public class PlaceMoreRulesTests
    {
        [Test]
        public void EveryPlaceHasWholeTablesAndRoomToWalk()
        {
            for (int i = 0; i < PlaceMoreRules.Places.Length; i++)
            {
                string place = PlaceMoreRules.Places[i];
                float[] solids = PlaceMoreRules.Solids(place), path = PlaceMoreRules.Path(place);
                Assert.IsTrue(PlaceMoreRules.Known(place));
                Assert.AreEqual("place_" + place + "_more", PlaceMoreRules.PartName(place));
                Assert.Greater(solids.Length, 0, place);
                Assert.AreEqual(0, solids.Length % 7, place);
                Assert.AreEqual(0, path.Length % 2, place);
                Assert.GreaterOrEqual(PlaceMoreRules.Room(solids, path), PlaceMoreRules.LeastRoom, place);
                for (int s = 0; s + 6 < solids.Length; s += 7) Assert.Greater(solids[s + 3] * solids[s + 4] * solids[s + 5], 0f, place);
            }
            Assert.IsFalse(PlaceMoreRules.Known("kiln"));
            Assert.AreEqual(0, PlaceMoreRules.Solids("kiln").Length);
        }

        [Test]
        public void RoomSeesABoxOnTheWay()
        {
            float[] box = { 0f, 1f, 5f, 2f, 2f, 2f, 0f };
            Assert.AreEqual(0f, PlaceMoreRules.Room(box, new float[] { 0f, 0f, 0f, 10f }), 0.001f);
            Assert.AreEqual(2f, PlaceMoreRules.Room(box, new float[] { 3f, 0f, 3f, 10f }), 0.001f);
            Assert.AreEqual(99f, PlaceMoreRules.Room(new float[0], new float[] { 0f, 0f, 0f, 10f }), 0.001f);
        }

        [Test]
        public void TheArtifactIsThreeTimesAsLargeAndTurnsSlowly()
        {
            Assert.AreEqual(1.65f, PlaceMoreRules.PrizeSize(0.55f), 0.0001f);
            Assert.Less(PlaceMoreRules.PrizeTurn, 20f);
            Assert.Greater(PlaceMoreRules.PrizeLift(1f), PlaceMoreRules.PrizeLift(0f));
            Assert.AreEqual(PlaceMoreRules.PrizeLift(1f), PlaceMoreRules.PrizeLift(3f), 0.0001f);
            Assert.AreEqual(0.4f, PlaceMoreRules.FloorLine(1.2f), 0.0001f);
        }

        [Test]
        public void ThePointedWindowIsEvenAndStaysInItsFrame()
        {
            float[] p = PlaceMoreRules.Lancet(3f, 0.5f, 4.6f, 6.6f, 5);
            int n = p.Length / 2;
            Assert.AreEqual(13, n);
            for (int i = 0; i < n; i++)
            {
                int j = n - 1 - i;
                Assert.AreEqual(-p[i * 2], p[j * 2], 0.0001f);
                Assert.AreEqual(p[i * 2 + 1], p[j * 2 + 1], 0.0001f);
                Assert.LessOrEqual(System.Math.Abs(p[i * 2]), 1.5001f);
                Assert.GreaterOrEqual(p[i * 2 + 1], 0.5f);
                Assert.LessOrEqual(p[i * 2 + 1], 6.6001f);
            }
            Assert.AreEqual(6.6f, p[(n / 2) * 2 + 1], 0.0001f);
            Assert.AreEqual(4, PlaceMoreRules.Lancet(2f, 0f, 1f, 2f, 0).Length / 2 - 3);
        }

        [Test]
        public void TheWindowsStandBesideTheDoorOnEveryHall()
        {
            for (float r = 6f; r <= 20f; r += 1f)
            {
                float a = PlaceMoreRules.PaneAngle(r);
                Assert.Greater(a, 0f);
                Assert.Less(a, 1.2f);
                Assert.Greater(System.Math.Sin(a) * r - PlaceMoreRules.PaneWidth * 0.5f, 1.7f, "clear of a door 3.4 m wide");
            }
        }
    }
}
