using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>Name signs: every colour finds its lamps, and the letters always stand in front of the board.</summary>
    public class LookSignTests
    {
        [Test]
        public void EveryNeonColourFindsItself()
        {
            for (int i = 0; i < Mats.NeonColors.Length; i++) Assert.AreEqual(i, LookSign.Nearest(Mats.NeonColors[i]));
        }

        [Test]
        public void LampsKeepTheirColourAndUnknownStylesAreLamplight()
        {
            Color blue = LookSign.Lamp("neon1"), plain = LookSign.Lamp("grey");
            Assert.Greater(blue.b, blue.r);
            Assert.Greater(plain.r, plain.b);
            Assert.AreEqual(LookSign.Lamp("neon1"), LookSign.Lamp("neon" + (1 + Mats.NeonColors.Length)));
        }

        [Test]
        public void LettersStandInFrontOfTheBoard()
        {
            foreach (float height in new[] { 1.1f, 1.4f, 3.4f }) Assert.Greater(LookSign.Face(height), Mathf.Min(height, 1.5f) * 0.035f);
        }
    }
}
