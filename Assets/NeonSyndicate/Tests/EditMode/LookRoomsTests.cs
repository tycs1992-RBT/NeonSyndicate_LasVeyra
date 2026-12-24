using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The new walls, lamps and furniture of the rooms behind the street doors: they stay inside the room, stand only where
    /// the plan is solid (or flat on a wall, the floor or high above the head), hide only pieces they draw, and stay cheap.
    /// </summary>
    public sealed class LookRoomsTests
    {
        private static readonly int[] Seeds = { 1, 77, 4211, 90125, 33333 };
        private const int Most = 45000;

        private static IEnumerable<InteriorKind> Kinds() { return (InteriorKind[])Enum.GetValues(typeof(InteriorKind)); }

        private static InteriorMesh[] Meshes(InteriorPlan plan, InteriorKind kind, int seed)
        {
            return new[] { InteriorShell.Build(plan, kind, seed, new Color(0.5f, 0.45f, 0.4f)), InteriorShell.Lamps(plan, kind), InteriorFurnish.Build(plan, kind, seed) };
        }

        [Test]
        public void EverythingStaysInsideTheRoomsOuterBox()
        {
            foreach (InteriorKind kind in Kinds())
                foreach (int seed in Seeds)
                {
                    InteriorPlan plan = InteriorRooms.Plan(kind, seed);
                    float w = plan.Size.x * 0.5f, t = InteriorRooms.Wall + 0.001f;
                    foreach (InteriorMesh m in Meshes(plan, kind, seed))
                        foreach (Vector3 p in m.Mesh.Vertices)
                        {
                            Assert.IsFalse(float.IsNaN(p.x) || float.IsNaN(p.y) || float.IsNaN(p.z), kind + " " + seed + " has a broken point");
                            Assert.IsTrue(Mathf.Abs(p.x) <= w + t && p.y >= -t && p.y <= plan.Size.y + t && p.z >= -t && p.z <= plan.Size.z + t, kind + " " + seed + " leaves the room at " + p);
                        }
                }
        }

        [Test]
        public void RoomsStayCheap()
        {
            foreach (InteriorKind kind in Kinds())
                foreach (int seed in Seeds)
                {
                    InteriorPlan plan = InteriorRooms.Plan(kind, seed);
                    int points = 0;
                    foreach (InteriorMesh m in Meshes(plan, kind, seed))
                    {
                        points += m.Count;
                        Assert.AreEqual(m.Count, m.Tones.Count, kind + ": every point has a tone");
                    }
                    Console.WriteLine("rooms: " + kind + " seed " + seed + " points " + points);
                    Assert.Less(points, Most, kind + " " + seed + " has " + points + " points");
                    Assert.Greater(points, 4000, kind + " " + seed + " is almost empty");
                }
        }

        [Test]
        public void HiddenPiecesAreDrawnAgainAndTheRestStays()
        {
            HashSet<string> seen = new HashSet<string>();
            foreach (InteriorKind kind in Kinds())
                foreach (InteriorPiece p in InteriorRooms.Plan(kind, 5).Pieces)
                {
                    seen.Add(p.Name);
                    if (p.Name == "Shelf back" || p.Name == "Shelf item") Assert.IsFalse(InteriorShell.Redraws(p), "the shelves belong to InteriorGoods");
                    else Assert.IsTrue(InteriorShell.Redraws(p), kind + ": " + p.Name + " still shows its plain box");
                }
            foreach (string name in new[] { "Floor", "Ceiling", "Back wall", "Door", "Door frame top", "Counter", "Stool seat", "Lantern", "Cushion", "Paper screen", "Garment", "Mannequin", "Cage", "Ring floor", "Barbell", "Pew back", "Altar", "Window", "Cabinet", "Floor strip" })
                Assert.IsTrue(seen.Contains(name), name + " is not in any plan");
        }

        [Test]
        public void NothingSolidLookingStandsWhereThePlanIsEmpty()
        {
            foreach (InteriorKind kind in Kinds())
                foreach (int seed in Seeds)
                {
                    InteriorPlan plan = InteriorRooms.Plan(kind, seed);
                    foreach (InteriorMesh m in Meshes(plan, kind, seed))
                        foreach (Vector3 p in m.Mesh.Vertices)
                            Assert.IsTrue(Allowed(plan, p), kind + " " + seed + ": something stands in the open at " + p.ToString("F2"));
                }
        }

        /// <summary>Flat on the floor, high above the head, flat on a wall, in the door opening, or over a piece of the plan that stops a walker.</summary>
        private static bool Allowed(InteriorPlan plan, Vector3 p)
        {
            float w = plan.Size.x * 0.5f;
            if (p.y < 0.035f || p.y > 2.6f) return true;
            float wall = Mathf.Min(w - Mathf.Abs(p.x), Mathf.Min(p.z, plan.Size.z - p.z));
            if (wall < 0.245f) return true;
            foreach (InteriorPiece q in plan.Pieces)
            {
                // The shelves have always carried their boards in front of their box; everything else gets a hand's breadth.
                bool shelf = q.Name == "Shelf back";
                if (!q.Collider && q.Name != "Rope" && q.Name != "Cushion" && q.Name != "Rack bar" && q.Name != "Garment" && q.Name != "Barbell") continue;
                float more = shelf ? 0.56f : q.Name == "Garment" ? 0.03f : 0.13f;
                float x = (q.Cylinder && q.Name != "Barbell" ? q.Size.x : q.Name == "Barbell" ? 1.8f : q.Size.x) * 0.5f + more, z = (q.Cylinder && q.Name != "Barbell" ? q.Size.x : q.Name == "Barbell" ? 0.3f : q.Size.z) * 0.5f + more;
                if (Mathf.Abs(p.x - q.Center.x) <= x && Mathf.Abs(p.z - q.Center.z) <= z) return true;
            }
            return false;
        }

        [Test]
        public void TheWayOutStaysFree()
        {
            foreach (InteriorKind kind in Kinds())
                foreach (int seed in Seeds)
                {
                    InteriorPlan plan = InteriorRooms.Plan(kind, seed);
                    foreach (InteriorMesh m in Meshes(plan, kind, seed))
                        foreach (Vector3 p in m.Mesh.Vertices)
                        {
                            if (p.y < 0.035f || p.y > 2.6f || p.z > InteriorRooms.DoorClear) continue;
                            float wall = Mathf.Min(plan.Size.x * 0.5f - Mathf.Abs(p.x), p.z);
                            if (wall < 0.245f || Mathf.Abs(p.x) > 1.6f) continue;
                            Assert.Fail(kind + " " + seed + ": the door is not free at " + p.ToString("F2"));
                        }
                }
        }

        [Test]
        public void LampsHangAboveTheHeadAndLightTheRoom()
        {
            foreach (InteriorKind kind in Kinds())
            {
                InteriorPlan plan = InteriorRooms.Plan(kind, 9);
                float low = float.MaxValue;
                InteriorMesh lamps = InteriorShell.Lamps(plan, kind);
                foreach (Vector3 p in lamps.Mesh.Vertices) low = Mathf.Min(low, p.y);
                Assert.Greater(low, 2.55f, kind + ": a lamp hangs at " + low);
                Assert.IsTrue(lamps.Mesh.HasGeometry(InteriorPalette.Lamp) || lamps.Mesh.HasGeometry(InteriorPalette.Paper), kind + " has no lit glass");
                Assert.LessOrEqual(InteriorFurnish.WallLamps(plan, kind).Count, 2, kind + ": at most two more lights");
                Assert.Less(InteriorShell.LampHeight(plan), plan.Size.y - 0.5f);
            }
        }

        [Test]
        public void PointedArchesEndInAPoint()
        {
            foreach (Vector2 shape in new[] { new Vector2(0.5f, 0.8f), new Vector2(1f, 0.6f), new Vector2(5.5f, 3.3f) })
            {
                Vector2[] line = InteriorMesh.Pointed(0f, 0f, shape.x, shape.y, 8);
                Assert.AreEqual(17, line.Length);
                Assert.AreEqual(-shape.x, line[0].x, 0.001f);
                Assert.AreEqual(shape.y, line[8].y, 0.001f);
                Assert.AreEqual(0f, line[8].x, 0.001f);
                for (int i = 0; i < 8; i++) Assert.Less(line[i].y, line[i + 1].y, "the arch climbs to its tip");
            }
        }
    }
}
