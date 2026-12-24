using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The pure layout of the Proving Ring: spots on the floor, free ways, opponents that never stand in each other.</summary>
    public class RingLayoutTests
    {
        private static float Flat(Vector3 a, Vector3 b)
        {
            float x = a.x - b.x, z = a.z - b.z;
            return Mathf.Sqrt(x * x + z * z);
        }

        [Test]
        public void StartAndFoesStandOnTheFloor()
        {
            Assert.Less(Flat(RingLayout.Start, Vector3.zero), RingLayout.FoeRadius);
            Assert.Less(RingLayout.Start.z, 0f, "Malik starts on the home side");
            for (int count = 1; count <= RingLayout.MostFoes; count++)
                for (int i = 0; i < count; i++)
                {
                    Vector3 p = RingLayout.FoeSpot(i, count);
                    Assert.LessOrEqual(Flat(p, Vector3.zero), RingLayout.FoeRadius + 0.001f, "foe " + i + " of " + count);
                    Assert.GreaterOrEqual(Flat(p, RingLayout.Start), 3f, "foe " + i + " of " + count + " stands on Malik");
                }
        }

        [Test]
        public void FoesNeverOverlap()
        {
            for (int count = 1; count <= RingLayout.MostFoes; count++)
                for (int i = 0; i < count; i++)
                    for (int j = i + 1; j < count; j++)
                        Assert.GreaterOrEqual(Flat(RingLayout.FoeSpot(i, count), RingLayout.FoeSpot(j, count)), 1.4f, i + " and " + j + " of " + count);
        }

        [Test]
        public void FirstTwoFoesStandAheadOfMalik()
        {
            Assert.Greater(RingLayout.FoeSpot(0, 2).z, 0f);
            Assert.Greater(RingLayout.FoeSpot(1, 2).z, 0f);
            Assert.AreNotEqual(RingLayout.FoeGate(0), RingLayout.FoeGate(1));
        }

        [Test]
        public void TheFourWaysStayFree()
        {
            RingSolid[] solids = RingLayout.Solids();
            Vector3[] ways = { new Vector3(1f, 0f, 0f), new Vector3(0f, 0f, 1f), new Vector3(-1f, 0f, 0f), new Vector3(0f, 0f, -1f) };
            for (int w = 0; w < ways.Length; w++)
            {
                Vector3 side = new Vector3(-ways[w].z, 0f, ways[w].x);
                for (float t = 0f; t <= 18f; t += 0.25f)
                    for (float s = -RingLayout.WayHalfWidth; s <= RingLayout.WayHalfWidth + 0.001f; s += 0.3f)
                        Assert.IsFalse(RingLayout.Blocked(solids, ways[w] * t + side * s, 0f), "way " + w + " at " + t + " side " + s);
            }
        }

        [Test]
        public void TheFloorItselfIsFree()
        {
            RingSolid[] solids = RingLayout.Solids();
            for (float x = -RingLayout.Radius; x <= RingLayout.Radius; x += 0.5f)
                for (float z = -RingLayout.Radius; z <= RingLayout.Radius; z += 0.5f)
                    if (x * x + z * z <= RingLayout.Radius * RingLayout.Radius)
                        Assert.IsFalse(RingLayout.Blocked(solids, new Vector3(x, 0f, z), 0.2f), "floor at " + x + ", " + z);
        }

        [Test]
        public void TheFloorIsSolidWhereOneSeesIt()
        {
            RingSolid[] solids = RingLayout.Solids();
            for (float x = -RingLayout.Radius; x <= RingLayout.Radius; x += 0.5f)
                for (float z = -RingLayout.Radius; z <= RingLayout.Radius; z += 0.5f)
                {
                    if (x * x + z * z > RingLayout.Radius * RingLayout.Radius) continue;
                    float top = -1f;
                    for (int i = 0; i < solids.Length; i++)
                    {
                        RingSolid b = solids[i];
                        float a = b.Yaw * Mathf.Deg2Rad, c = Mathf.Cos(a), q = Mathf.Sin(a), dx = x - b.At.x, dz = z - b.At.z;
                        if (Mathf.Abs(dx * c - dz * q) <= b.Size.x * 0.5f && Mathf.Abs(dx * q + dz * c) <= b.Size.z * 0.5f) top = Mathf.Max(top, b.At.y + b.Size.y * 0.5f);
                    }
                    Assert.AreEqual(RingLayout.Top, top, 0.001f, "floor at " + x + ", " + z);
                }
        }

        [Test]
        public void GatesCanBeWalkedThroughAndSolidsAreAllThere()
        {
            RingSolid[] solids = RingLayout.Solids();
            for (int i = 0; i < solids.Length; i++) Assert.Greater(solids[i].Size.y, 0f, "solid " + i + " missing");
            for (int g = 0; g < RingLayout.Gates; g++)
            {
                Assert.IsFalse(RingLayout.Blocked(solids, RingLayout.Gate(g), 0.5f), "gate " + g);
                Assert.AreEqual(g, RingLayout.NearestGate(RingLayout.Gate(g)));
            }
        }

        [Test]
        public void KeeperStandsOutsideTheRimOnTheHomeSide()
        {
            Assert.Greater(Flat(RingLayout.Keeper, Vector3.zero), RingLayout.RimOuter);
            Assert.Less(RingLayout.Keeper.z, 0f);
            RingSolid[] solids = RingLayout.Solids();
            Assert.IsFalse(RingLayout.Blocked(solids, RingLayout.Keeper, 0.25f));
            Assert.Greater(Mathf.Abs(RingLayout.Lectern.x), RingLayout.WayHalfWidth + 0.3f);
        }

        [Test]
        public void TwelveFormsHangApart()
        {
            for (int i = 1; i < RingLayout.Forms; i++) Assert.Greater(Flat(RingLayout.FormSpot(i), RingLayout.FormSpot(i - 1)), 0.45f);
        }
    }
}
