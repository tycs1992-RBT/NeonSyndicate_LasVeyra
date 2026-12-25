using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The ruined hall where a new game begins: nothing of it stands where the story needs room.</summary>
    public sealed class ManorRulesTests
    {
        [Test]
        public void TheSpotsOfTheStoryStayFree()
        {
            // From the middle of the court: the start of a new game, Luma, the bike, the relic and the hunters behind it, the way out.
            Vector3 mid = new Vector3(470f, 0f, 1470f);
            Vector3 start = PrologueLayout.PlayerStart(mid) - mid, bike = PrologueLayout.BikeSpot(mid) - mid, relic = PrologueLayout.Crystal(mid) - mid, hunters = PrologueLayout.HunterCenter(mid) - mid;
            Assert.Greater(ManorRules.Clear(start.x, start.z), 8f, "start");
            Assert.Greater(ManorRules.Clear(3f, 2f), 8f, "Luma");
            Assert.Greater(ManorRules.Clear(bike.x, bike.z), 5f, "bike");
            Assert.Greater(ManorRules.Clear(relic.x, relic.z), 7f, "relic");
            Assert.Greater(ManorRules.Clear(hunters.x, hunters.z), 9f, "hunters");
            for (float z = -8f; z > -56f; z -= 1f) Assert.Greater(ManorRules.Clear(0f, z), 5f, "the way south at " + z);
            // The bike leaves the way it is parked.
            float yaw = PrologueLayout.BikeYaw * Mathf.Deg2Rad;
            for (float m = 0f; m < 60f; m += 1f) Assert.Greater(ManorRules.Clear(bike.x + Mathf.Sin(yaw) * m, bike.z + Mathf.Cos(yaw) * m), 4f, "the ride after " + m + " m");
        }

        [Test]
        public void TheMiddleIsStillAnArena()
        {
            for (int i = 0; i < 36; i++)
            {
                float a = i * 10f * Mathf.Deg2Rad;
                Assert.Greater(ManorRules.Clear(Mathf.Cos(a) * 11f, Mathf.Sin(a) * 11f), 0.3f, "angle " + i * 10);
            }
        }

        [Test]
        public void TheOldWallsVanishInTheAisles()
        {
            // The low walls of the old plan: middle, half size, height. Every point of their outline lies inside an aisle that is as high.
            float[][] walls = { new[] { 0f, 17.5f, 20f, 2.5f, 6f }, new[] { -17.5f, -2.5f, 2.5f, 17.5f, 4.5f }, new[] { 17.5f, 1.5f, 2.5f, 13.5f, 3.2f } };
            foreach (float[] w in walls)
            {
                for (int i = 0; i <= 40; i++)
                {
                    float t = i / 40f * 2f - 1f;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        bool along = w[2] > w[3];
                        float x = w[0] + (along ? t * w[2] : side * w[2]), z = w[1] + (along ? side * w[3] : t * w[3]);
                        bool inside = false;
                        foreach (ManorPiece p in ManorRules.Hall)
                            if (p.Part == "manor_aisle" && ManorRules.Distance(p, x, z) < 0.01f && ManorRules.AisleHigh - p.Sunk >= w[4] - 0.01f) inside = true;
                        Assert.IsTrue(inside, "wall " + w[0] + " at " + x + ", " + z);
                    }
                }
            }
        }

        [Test]
        public void EveryPieceIsAKnownPart()
        {
            foreach (ManorPiece p in ManorRules.Hall) Assert.Contains(p.Part, ManorRules.Parts);
        }

        [Test]
        public void DistanceTurnsWithThePiece()
        {
            // An arcade in the west looks east: its flying arch leans on a pier further west.
            ManorPiece west = new ManorPiece("manor_bay", -14.4f, 0f, 270f), east = new ManorPiece("manor_bay", 14.4f, 0f, 90f);
            Assert.AreEqual(0f, ManorRules.Distance(west, -19f, 0f), 0.001f);
            Assert.AreEqual(0f, ManorRules.Distance(east, 19f, 0f), 0.001f);
            Assert.AreEqual(4.4f - 1.1f, ManorRules.Distance(west, -10f, 0f), 0.001f);
        }
    }
}
