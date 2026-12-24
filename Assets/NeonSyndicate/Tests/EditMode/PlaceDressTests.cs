using NUnit.Framework;

namespace NeonSyndicate.Tests
{
    /// <summary>The plain numbers of the hall dressing: names, light that neither burns nor goes out, colours in range.</summary>
    public class PlaceDressTests
    {
        [Test]
        public void EveryPlaceHasItsOwnPartName()
        {
            Assert.AreEqual(4, PlaceDressRules.Places.Length);
            foreach (string place in PlaceDressRules.Places)
            {
                Assert.IsTrue(PlaceDressRules.Known(place));
                Assert.AreEqual("place_" + place + "_halls", PlaceDressRules.PartName(place));
            }
            Assert.IsFalse(PlaceDressRules.Known("nowhere"));
            Assert.AreNotEqual("place_kiln_dress", PlaceDressRules.PartName("kiln"));
        }

        [Test]
        public void PaintedLightFollowsTheNightRules()
        {
            foreach (string place in PlaceDressRules.Places)
            {
                Assert.GreaterOrEqual(PlaceDressRules.EyeShare(place), 0.7f, place);
                Assert.LessOrEqual(PlaceDressRules.EyeShare(place), 0.85f, place);
                Assert.Greater(PlaceDressRules.LightGain(place), 0.9f, place);
                Assert.LessOrEqual(PlaceDressRules.LightGain(place), 2f, place);
            }
            Assert.Less(PlaceDressRules.LightGain("tide"), PlaceDressRules.LightGain("choir"));
            Assert.Less(PlaceDressRules.LightGain("rime"), PlaceDressRules.LightGain("choir"));
        }

        [Test]
        public void NoSurfaceIsPlainWhiteOrBlack()
        {
            foreach (string place in PlaceDressRules.Places)
            {
                foreach (string slot in new string[] { "stone", "dark", "pale" })
                {
                    float[] t = PlaceDressRules.Tint(place, slot);
                    Assert.AreEqual(3, t.Length);
                    float most = System.Math.Max(t[0], System.Math.Max(t[1], t[2]));
                    Assert.Less(most, 0.8f, place + " " + slot);
                    Assert.Greater(most, 0.03f, place + " " + slot);
                }
            }
        }

        [Test]
        public void FamiliesMatchThePlaces()
        {
            Assert.AreEqual("ember", PlaceDressRules.Family("kiln"));
            Assert.AreEqual("glass", PlaceDressRules.Family("choir"));
            Assert.AreEqual("void", PlaceDressRules.Family("tide"));
            Assert.AreEqual("glass", PlaceDressRules.Family("rime"));
        }
    }
}
