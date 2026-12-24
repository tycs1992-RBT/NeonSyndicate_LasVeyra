using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The plan of the Reliquary and the table of the twelve Artifacts: plain numbers, checked without the engine.</summary>
    public class ReliquaryTests
    {
        [Test]
        public void PlinthsStandThirtyDegreesApartInsideTheWall()
        {
            for (int i = 0; i < ReliquaryLayout.Count; i++)
            {
                Vector3 a = ReliquaryLayout.PlinthAt(i), b = ReliquaryLayout.PlinthAt((i + 1) % ReliquaryLayout.Count);
                Assert.AreEqual(ReliquaryLayout.PlinthRing, new Vector2(a.x, a.z).magnitude, 0.001f);
                Assert.Less(new Vector2(a.x, a.z).magnitude + 0.6f, ReliquaryLayout.Radius, "plinth " + i + " touches the wall");
                Assert.AreEqual(30f, Vector3.Angle(a, b), 0.01f, "plinths " + i + " and the next");
            }
        }

        [Test]
        public void TheDoorWayIsThreeMetresWideAndFree()
        {
            List<ReliquarySolid> solids = ReliquaryLayout.Solids();
            for (float z = -12.5f; z <= -6.5f; z += 0.25f)
                for (float x = -1.4f; x <= 1.41f; x += 0.2f)
                    for (float y = 0.1f; y <= 2.1f; y += 0.5f)
                        Assert.IsFalse(ReliquaryLayout.Blocked(solids, new Vector3(x, y, z)), "the way in is blocked at " + x + ", " + y + ", " + z);
            Assert.AreEqual(3f, 2f * ReliquaryLayout.DoorHalf, 0.001f);
            Assert.IsTrue(ReliquaryLayout.Blocked(solids, new Vector3(1.7f, 1f, ReliquaryLayout.DoorZ)), "the right pier is not solid");
            Assert.IsTrue(ReliquaryLayout.Blocked(solids, new Vector3(-1.7f, 1f, ReliquaryLayout.DoorZ)), "the left pier is not solid");
        }

        [Test]
        public void TheWallIsSolidAllRoundExceptTheDoor()
        {
            List<ReliquarySolid> solids = ReliquaryLayout.Solids();
            float mid = ReliquaryLayout.Radius + ReliquaryLayout.Wall * 0.5f;
            for (float a = 270f + ReliquaryLayout.GapHalf + 0.5f; a < 630f - ReliquaryLayout.GapHalf; a += 1f)
                for (float y = 0.2f; y < ReliquaryLayout.WallHeight; y += 1.4f)
                    Assert.IsTrue(ReliquaryLayout.Blocked(solids, ReliquaryLayout.Polar(mid, a, y)), "a hole in the wall at " + a + " degrees, height " + y);
        }

        [Test]
        public void StandingSpotsAndTheFloorAreRight()
        {
            List<ReliquarySolid> solids = ReliquaryLayout.Solids();
            for (int i = 0; i < ReliquaryLayout.Count; i++)
            {
                Vector3 s = ReliquaryLayout.Stand(i);
                for (float y = 0.1f; y <= 2f; y += 0.3f) Assert.IsFalse(ReliquaryLayout.Blocked(solids, s + Vector3.up * y), "the spot before plinth " + i + " is blocked");
                Assert.IsTrue(ReliquaryLayout.Blocked(solids, s + Vector3.down * 0.1f), "no floor under the spot before plinth " + i);
                Assert.IsTrue(ReliquaryLayout.Blocked(solids, ReliquaryLayout.PlinthAt(i) + Vector3.up * 0.5f), "plinth " + i + " is not solid");
                Assert.AreEqual(i, ReliquaryLayout.Nearest(s, 1f));
            }
            for (float a = 0f; a < 360f; a += 5f)
                for (float r = 0f; r <= ReliquaryLayout.Radius; r += 0.5f)
                    Assert.IsTrue(ReliquaryLayout.Blocked(solids, ReliquaryLayout.Polar(r, a, -0.1f)), "a hole in the floor at " + r + " m, " + a + " degrees");
            Assert.AreEqual(-1, ReliquaryLayout.Nearest(Vector3.zero, 1f));
        }

        [Test]
        public void TheRoofIsClosedFromAbove()
        {
            List<ReliquarySolid> solids = ReliquaryLayout.Solids();
            for (float a = 0f; a < 360f; a += 3f)
            {
                for (float r = 0f; r <= ReliquaryLayout.Radius + 0.5f; r += 0.3f)
                {
                    bool hit = false;
                    for (float y = 13f; y > 5.5f && !hit; y -= 0.1f) hit = ReliquaryLayout.Blocked(solids, ReliquaryLayout.Polar(r, a, y));
                    Assert.IsTrue(hit, "one can fall through the roof at " + r + " m, " + a + " degrees");
                }
            }
        }

        [Test]
        public void TheTableOfTheTwelveIsWhole()
        {
            Assert.AreEqual(ArtifactTable.Count, ArtifactTable.Names.Length);
            Assert.AreEqual(ArtifactTable.Count, ArtifactTable.Lies.Length);
            Assert.AreEqual(ArtifactTable.Count, ArtifactTable.Rows.Length);
            int[] family = { 0, 3, 2, 1, 3, 2, 0, 2, 3, 0, 1, 1 };
            for (int i = 0; i < ArtifactTable.Count; i++)
            {
                ArtifactRow row = ArtifactTable.Rows[i];
                Assert.AreEqual(family[i], row.Family, ArtifactTable.Names[i]);
                Assert.Greater(row.Span, 0.15f);
                Assert.Less(row.Span, 0.5f);
                Assert.AreEqual(1f, row.Axis.magnitude, 0.01f);
                Assert.IsTrue(ArtifactTable.Lies[i].StartsWith("Said to "));
                for (float t = 0f; t < 20f; t += 0.37f)
                {
                    float v = ArtifactTable.Motion(row, t), b = ArtifactTable.Breath(i, t);
                    if (row.Move == ArtifactMove.Beat) Assert.IsTrue(v >= 1f && v < 1.15f);
                    else if (row.Move == ArtifactMove.Sway) Assert.LessOrEqual(Mathf.Abs(v), row.Speed + 0.001f);
                    else Assert.IsTrue(v >= 0f && v <= 360f);
                    Assert.IsTrue(b > 0.6f && b < 1.4f);
                }
            }
            Assert.IsFalse(ArtifactTable.Valid(-1));
            Assert.IsFalse(ArtifactTable.Valid(12));
        }
    }
}
