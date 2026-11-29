using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The Heartshard keep's shape (KeepGeometry): the plan puts three or four pylons inside the walls and outside the
    /// ward dome, the gate stays open at walking height, the garrison posts are in the court, every piece is finite with
    /// unit normals and outward faces, and the triangle and collider counts stay inside the budget the sprint page
    /// states. Engine-free; Unity NOT RUN here.
    /// </summary>
    public sealed class CrystalWarKeepGeometryTests
    {
        private static int Tris(MeshBuilder m)
        {
            int n = 0;
            for (int s = 0; s < m.SubmeshCount; s++) n += m.Triangles(s).Count / 3;
            return n;
        }

        /// <summary>The volume a closed mesh encloses: positive when its faces point out, negative when inside out.</summary>
        private static float SignedVolume(MeshBuilder m)
        {
            double v = 0;
            for (int s = 0; s < m.SubmeshCount; s++)
            {
                IReadOnlyList<int> t = m.Triangles(s);
                for (int i = 0; i < t.Count; i += 3)
                    v += Vector3.Dot(m.Vertices[t[i]], Vector3.Cross(m.Vertices[t[i + 1]], m.Vertices[t[i + 2]])) / 6.0;
            }
            return (float)v;
        }

        private static void Finite(MeshBuilder m, string what)
        {
            Assert.That(m.VertexCount, Is.GreaterThan(0), what + " builds");
            foreach (Vector3 v in m.Vertices) Assert.That(float.IsNaN(v.x + v.y + v.z) || float.IsInfinity(v.x + v.y + v.z), Is.False, what + " finite");
            foreach (Vector3 n in m.Normals) Assert.That(n.magnitude, Is.EqualTo(1f).Within(0.02f), what + " unit normals");
        }

        [Test]
        public void ThePylonsStandInsideTheWallsAndOutsideTheDome()
        {
            foreach (int pylons in new[] { 3, 4 })
            {
                KeepPlan p = KeepGeometry.Plan(pylons, 2);
                Assert.That(p.Pylons.Count, Is.EqualTo(pylons));
                foreach (Vector3 q in p.Pylons)
                {
                    float d = new Vector2(q.x, q.z).magnitude;
                    Assert.That(d, Is.EqualTo(KeepGeometry.PylonRadius).Within(1e-3f));
                    Assert.That(d, Is.GreaterThan(KeepGeometry.DomeRadius + 2f), "outside the dome");
                    Assert.That(Mathf.Max(Mathf.Abs(q.x), Mathf.Abs(q.z)), Is.LessThan(KeepGeometry.Half - 2f), "inside the walls");
                }
                Vector3 first = p.Pylons[0];
                foreach (Vector3 q in p.Pylons) Assert.That(first.z, Is.LessThanOrEqualTo(q.z + 1e-3f), "the first pylon is on the gate side");
            }
            Assert.That(KeepGeometry.Plan(9, 2).Pylons.Count, Is.EqualTo(4), "clamped to the catalog's 3 or 4");
        }

        [Test]
        public void TheGateStaysOpenAtWalkingHeight()
        {
            KeepPlan p = KeepGeometry.Plan(3, 2);
            Vector3 lo = new Vector3(-KeepGeometry.GateHalfWidth + 0.3f, KeepGeometry.FloorTop + 0.1f, -KeepGeometry.Half - 2f);
            Vector3 hi = new Vector3(KeepGeometry.GateHalfWidth - 0.3f, 2.4f, -KeepGeometry.Half + 2f);
            foreach (KeepSolid s in p.Solids)
            {
                if (s.Label == "court floor") continue;
                Vector3 a = s.Center - s.Size * 0.5f, b = s.Center + s.Size * 0.5f;
                bool overlaps = a.x < hi.x && b.x > lo.x && a.y < hi.y && b.y > lo.y && a.z < hi.z && b.z > lo.z;
                Assert.That(overlaps, Is.False, s.Label + " blocks the gate");
            }
        }

        [Test]
        public void TheGarrisonDoorsAndTurretsHaveTheirPlaces()
        {
            KeepPlan p = KeepGeometry.Plan(4, 3);
            Assert.That(p.Posts.Count, Is.GreaterThanOrEqualTo(12), "room for the largest garrison");
            foreach (Vector3 q in p.Posts)
            {
                Assert.That(Mathf.Max(Mathf.Abs(q.x), Mathf.Abs(q.z)), Is.LessThan(KeepGeometry.Half - 2f), "in the court");
                Assert.That(new Vector2(q.x, q.z).magnitude, Is.GreaterThan(KeepGeometry.DomeRadius + 0.5f), "outside the dome");
            }
            Assert.That(new Vector2(p.Captain.x, p.Captain.z).magnitude, Is.GreaterThan(KeepGeometry.DomeRadius));
            Assert.That(p.Doors.Count, Is.EqualTo(5), "the gate and four corners");
            Assert.That(p.TurretMounts.Count, Is.EqualTo(3));
            foreach (Vector3 t in p.TurretMounts) Assert.That(t.y, Is.EqualTo(KeepGeometry.TowerHeight), "on a tower top");
            Assert.That(KeepGeometry.Plan(3, 9).TurretMounts.Count, Is.EqualTo(4));
            Assert.That(p.Banners.Count, Is.EqualTo(6));
            foreach (int i in p.Banners) Assert.That(p.Kit[i].Model, Is.EqualTo("banner"));
            Assert.That(KeepGeometry.RingRadius, Is.LessThan(KeepGeometry.DomeRadius - 1f), "the ring is under the dome");
        }

        [Test]
        public void EveryPieceIsFiniteWithOutwardFaces()
        {
            MeshBuilder shell = new MeshBuilder(KeepGeometry.ShellMats);
            KeepGeometry.BuildShell(shell);
            Finite(shell, "shell");
            foreach (WarFamily f in new[] { WarFamily.Ember, WarFamily.Storm, WarFamily.Void, WarFamily.Glass })
            {
                MeshBuilder heart = new MeshBuilder(1);
                KeepGeometry.BuildHeartshard(heart, f, 61724);
                Finite(heart, "Heartshard " + f);
                MeshBuilder core = new MeshBuilder(1);
                KeepGeometry.BuildCore(core, f);
                Finite(core, "core " + f);
                IReadOnlyList<int> t = core.Triangles(0);
                for (int i = 0; i < t.Count; i += 3)
                {
                    Vector3 a = core.Vertices[t[i]], b = core.Vertices[t[i + 1]], c = core.Vertices[t[i + 2]];
                    Assert.That(Vector3.Dot(Vector3.Cross(b - a, c - a), (a + b + c) / 3f), Is.GreaterThan(0f), "the core is a convex gem facing out");
                }
                Assert.That(SignedVolume(heart), Is.GreaterThan(0.5f), "closed shards facing out enclose a positive volume");
                Assert.That(SignedVolume(core), Is.GreaterThan(0.5f));
            }
            MeshBuilder ring = new MeshBuilder(1);
            KeepGeometry.BuildRing(ring);
            foreach (Vector3 n in ring.Normals) Assert.That(n.y, Is.GreaterThan(0.99f), "the ring faces up");
            foreach (System.Action<MeshBuilder> part in new System.Action<MeshBuilder>[] { KeepGeometry.BuildPylon, KeepGeometry.BuildWeakPoint, KeepGeometry.BuildDome, m => KeepGeometry.BuildBeacon(m, 60f), KeepGeometry.BuildScaffold, m => KeepGeometry.BuildRubble(m, 3) })
            {
                MeshBuilder m = new MeshBuilder(2);
                part(m);
                Finite(m, part.Method.Name);
            }
        }

        [Test]
        public void TheKeepStaysInsideItsTriangleAndColliderBudget()
        {
            MeshBuilder shell = new MeshBuilder(KeepGeometry.ShellMats);
            KeepGeometry.BuildShell(shell);
            int shellTris = Tris(shell);
            int heart = 0;
            foreach (WarFamily f in new[] { WarFamily.Ember, WarFamily.Storm, WarFamily.Void })
            {
                MeshBuilder m = new MeshBuilder(1);
                KeepGeometry.BuildHeartshard(m, f, 61724);
                heart = Mathf.Max(heart, Tris(m));
            }
            MeshBuilder pylon = new MeshBuilder(2), dome = new MeshBuilder(1), ring = new MeshBuilder(1);
            KeepGeometry.BuildPylon(pylon);
            KeepGeometry.BuildDome(dome);
            KeepGeometry.BuildRing(ring);
            KeepPlan p = KeepGeometry.Plan(4, 3);
            int kit = 0;
            foreach (KeepKitPart part in p.Kit) kit += CitadelGeometry03A2.Build(part.Model, false).GetTriangles(0).Length / 3;
            int total = shellTris + heart + 4 * Tris(pylon) + Tris(dome) + Tris(ring) + kit;
            TestContext.WriteLine("Keep triangles: shell " + shellTris + ", Heartshard up to " + heart + ", pylon " + Tris(pylon) + ", dome " + Tris(dome) + ", ring " + Tris(ring) + ", kit pieces " + kit + ", total up to " + total);
            Assert.That(shellTris, Is.LessThan(6000));
            Assert.That(total, Is.LessThan(40000), "a keep is one landmark, not a city block");
            // Colliders: 14 boxes from the plan (five wall runs, six towers, the lintel, the floor, the plinth), the dome
            // sphere and one box per pylon.
            Assert.That(p.Solids.Count, Is.EqualTo(14));
            foreach (KeepSolid s in p.Solids)
            {
                Assert.That(s.Size.x > 0f && s.Size.y > 0f && s.Size.z > 0f, Is.True, s.Label);
                Assert.That(Mathf.Abs(s.Center.x) + s.Size.x * 0.5f, Is.LessThanOrEqualTo(KeepGeometry.Half + KeepGeometry.TowerSize * 0.5f + 0.01f), s.Label + " stays on the plot");
                Assert.That(Mathf.Abs(s.Center.z) + s.Size.z * 0.5f, Is.LessThanOrEqualTo(KeepGeometry.Half + KeepGeometry.TowerSize * 0.5f + 0.01f), s.Label + " stays on the plot");
            }
            Assert.That(KeepGeometry.Half + KeepGeometry.TowerSize * 0.5f, Is.LessThanOrEqualTo(KeepPlacementRules.KeepHalf), "the keep fits the probed plot");
        }
    }
}
