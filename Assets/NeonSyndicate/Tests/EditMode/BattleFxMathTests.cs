using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The maths behind the looks of a crystal fight: signs, ward plates, the clash and the crystal on a beaten body.</summary>
    public class BattleFxMathTests
    {
        [Test]
        public void ASignFillsEvenlyAndIsFullExactlyWhenItLands()
        {
            Assert.AreEqual(0f, BattleFxMath.Fill(0f, 1.2f), 1e-5f);
            Assert.AreEqual(0.5f, BattleFxMath.Fill(0.6f, 1.2f), 1e-5f);
            Assert.AreEqual(1f, BattleFxMath.Fill(1.2f, 1.2f), 1e-5f);
            Assert.AreEqual(1f, BattleFxMath.Fill(5f, 1.2f), 1e-5f);
            Assert.AreEqual(1f, BattleFxMath.Fill(0f, 0f), 1e-5f, "a sign without time is full at once");
            float last = -1f;
            for (int i = 0; i <= 20; i++)
            {
                float f = BattleFxMath.Fill(i * 0.05f, 1f);
                Assert.GreaterOrEqual(f, last);
                last = f;
            }
        }

        [Test]
        public void ASignNeverFlickersWhileItFillsAndFadesOutAfterItsFlash()
        {
            Assert.AreEqual(BattleFxMath.Bright(0.1f, 0f), BattleFxMath.Bright(0.7f, 0f), 1e-5f);
            Assert.Greater(BattleFxMath.Bright(0.9f, 0f), BattleFxMath.Bright(0.5f, 0f));
            Assert.Greater(BattleFxMath.Bright(1f, 0f), BattleFxMath.Bright(0.9f, 0f));
            Assert.AreEqual(0f, BattleFxMath.Bright(1f, BattleFxMath.FlashSeconds), 1e-5f);
        }

        [Test]
        public void ThePointsOfALineARingAndAConeLieWhereTheyShould()
        {
            float x, z;
            BattleFxMath.Point(BattleFxMath.Line, 1f, 1f, 8f, 2f, out x, out z);
            Assert.AreEqual(1f, x, 1e-4f);
            Assert.AreEqual(8f, z, 1e-4f);
            BattleFxMath.Point(BattleFxMath.Ring, 1f, 0.25f, 3f, 0f, out x, out z);
            Assert.AreEqual(3f, x, 1e-4f);
            Assert.AreEqual(0f, z, 1e-4f);
            BattleFxMath.Point(BattleFxMath.Ring, 0f, 0.7f, 3f, 0f, out x, out z);
            Assert.AreEqual(0f, x * x + z * z, 1e-6f);
            BattleFxMath.Point(BattleFxMath.Cone, 1f, 0.5f, 6f, 30f, out x, out z);
            Assert.AreEqual(0f, x, 1e-4f);
            Assert.AreEqual(6f, z, 1e-4f);
            BattleFxMath.Point(BattleFxMath.Cone, 1f, 1f, 6f, 30f, out x, out z);
            Assert.AreEqual(3f, x, 1e-3f);
            Assert.AreEqual(6f, Mathf.Sqrt(x * x + z * z), 1e-3f);
            Assert.Greater(BattleFxMath.Across(BattleFxMath.Ring, 0f, 3f, 0f), 1f, "a stroke never grows without end at the centre");
        }

        [Test]
        public void TheGroundGridGivesItsOwnSamplesBackAndWrapsAroundARing()
        {
            float[] grid = { 0f, 1f, 2f, 10f, 11f, 12f };
            Assert.AreEqual(0f, BattleFxMath.Height(grid, 2, 3, false, 0f, 0f), 1e-4f);
            Assert.AreEqual(12f, BattleFxMath.Height(grid, 2, 3, false, 1f, 1f), 1e-4f);
            Assert.AreEqual(6f, BattleFxMath.Height(grid, 2, 3, false, 0.5f, 0.5f), 1e-4f);
            Assert.AreEqual(0f, BattleFxMath.Height(grid, 2, 3, true, 0f, 1f), 1e-4f, "v 1 is v 0 on a ring");
            Assert.AreEqual(1f, BattleFxMath.Height(grid, 2, 3, true, 0f, 5f / 6f), 1e-4f, "between the last and the first sample");
        }

        [Test]
        public void AWardLosesPlatesAsItFallsAndTheLastOneCracks()
        {
            Assert.AreEqual(6, BattleFxMath.PlatesShown(1f, 6));
            Assert.AreEqual(3, BattleFxMath.PlatesShown(0.5f, 6));
            Assert.AreEqual(1, BattleFxMath.PlatesShown(0.01f, 6));
            Assert.AreEqual(0, BattleFxMath.PlatesShown(0f, 6));
            int last = 7;
            for (int i = 20; i >= 0; i--)
            {
                int shown = BattleFxMath.PlatesShown(i / 20f, 6);
                Assert.LessOrEqual(shown, last);
                last = shown;
            }
            Assert.IsFalse(BattleFxMath.PlateCracked(5, 1f, 6));
            Assert.IsTrue(BattleFxMath.PlateCracked(0, 0.05f, 6));
            Assert.IsFalse(BattleFxMath.PlateCracked(0, 0.9f, 6), "only the plate being worn down cracks");
        }

        [Test]
        public void ThePlatesStandEvenlyAroundTheBody()
        {
            Vector3 sum = Vector3.zero;
            for (int i = 0; i < 6; i++)
            {
                Vector3 p = BattleFxMath.Plate(i, 6, 0.4f, 0.8f, 1.8f);
                Assert.AreEqual(0.8f, Mathf.Sqrt(p.x * p.x + p.z * p.z), 1e-4f);
                Assert.Greater(p.y, 0.5f);
                Assert.Less(p.y, 1.5f);
                sum += new Vector3(p.x, 0f, p.z);
            }
            Assert.AreEqual(0f, sum.magnitude, 1e-3f);
        }

        [Test]
        public void TheClashMovesTowardsTheLoserAndCrystalCoversABodyInTime()
        {
            Assert.AreEqual(0.5f, BattleFxMath.Meet(0f), 1e-5f);
            Assert.Greater(BattleFxMath.Meet(1f), 0.8f);
            Assert.Less(BattleFxMath.Meet(-1f), 0.2f);
            Assert.AreEqual(BattleFxMath.Meet(1f), BattleFxMath.Meet(9f), 1e-5f);
            Assert.AreEqual(0f, BattleFxMath.Spread(0f), 1e-5f);
            Assert.AreEqual(1f, BattleFxMath.Spread(BattleFxMath.SpreadSeconds), 1e-5f);
            Assert.Greater(BattleFxMath.Spread(BattleFxMath.SpreadSeconds * 0.5f), 0.5f);
            Assert.AreEqual(0f, BattleFxMath.Zone(0f, 4f), 1e-5f);
            Assert.AreEqual(1f, BattleFxMath.Zone(2f, 4f), 1e-4f);
            Assert.AreEqual(0f, BattleFxMath.Zone(4f, 4f), 1e-5f);
        }
    }
}
