using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>Where the crystal conduits of the played city lie, and the shapes they are built from.</summary>
    public sealed class ConduitPlanTests
    {
        private static CityLayout _world;
        private static ConduitLayout _plan;

        private static CityLayout World()
        {
            if (_world != null) return _world;
            CityLayout w = new CityLayout(61724);
            w.Generate();
            List<VenueBinding04C> venues = InhabitedCityBindings04C.Select(w, InhabitedCityBindings04CTests.ReadCatalog());
            Assert.That(w.ApplyProfile04O(CityRevision04O.GothicCivicH5, venues), Is.True);
            _world = w;
            return w;
        }

        private static ConduitLayout Plan()
        {
            if (_plan == null) _plan = ConduitPlan.Plan(World(), null);
            return _plan;
        }

        /// <summary>A point every metre along each channel, the ends included.</summary>
        private static IEnumerable<Vector3> Samples(ConduitRun run)
        {
            float length = MathUtil.FlatDistance(run.A, run.B);
            int steps = Mathf.Max(1, Mathf.CeilToInt(length));
            for (int i = 0; i <= steps; i++) yield return Vector3.Lerp(run.A, run.B, i / (float)steps);
        }

        [Test]
        public void TheCityHasConduitsAndThePlanIsAlwaysTheSame()
        {
            ConduitLayout a = Plan(), b = ConduitPlan.Plan(World(), null);
            Assert.That(a.Runs.Count, Is.GreaterThan(40));
            Assert.That(a.Length, Is.GreaterThan(2000f));
            Assert.That(a.Roses.Count, Is.GreaterThan(3));
            Assert.That(a.Sights.Count, Is.EqualTo(3));
            Assert.That(b.Runs.Count, Is.EqualTo(a.Runs.Count));
            Assert.That(b.Roses.Count, Is.EqualTo(a.Roses.Count));
            Assert.That(b.Risers.Count, Is.EqualTo(a.Risers.Count));
            for (int i = 0; i < a.Runs.Count; i++)
            {
                Assert.That(b.Runs[i].A, Is.EqualTo(a.Runs[i].A));
                Assert.That(b.Runs[i].B, Is.EqualTo(a.Runs[i].B));
            }
        }

        [Test]
        public void TheCapsOfThePageHold()
        {
            ConduitLayout p = Plan();
            Assert.That(p.Roses.Count, Is.LessThanOrEqualTo(ConduitPlan.MostRoses));
            Assert.That(p.Risers.Count, Is.LessThanOrEqualTo(ConduitPlan.MostRisers));
            List<ConduitMesh> meshes = ConduitShapes.Build(p);
            Assert.That(ConduitShapes.Triangles(meshes), Is.LessThanOrEqualTo(ConduitPlan.MostTriangles));
            foreach (ConduitMesh m in meshes)
            {
                Assert.That(m.Vertices.Count, Is.LessThan(65000), "one square fits a mesh with short indices");
                Assert.That(m.Normals.Count, Is.EqualTo(m.Vertices.Count));
                Assert.That(m.Uv.Count, Is.EqualTo(m.Vertices.Count));
                Assert.That(m.Flow.Count, Is.EqualTo(m.Vertices.Count));
                Assert.That(m.Colors.Count, Is.EqualTo(m.Vertices.Count));
            }
            foreach (ConduitRose rose in p.Roses) Assert.That(rose.Radius, Is.InRange(2f, 3.5f), "a rose is 4 to 7 m across");
            for (int i = 0; i < p.Roses.Count; i++)
                for (int j = i + 1; j < p.Roses.Count; j++)
                    Assert.That(MathUtil.FlatDistance(p.Roses[i].Centre, p.Roses[j].Centre), Is.GreaterThanOrEqualTo(ConduitPlan.RoseApart));
        }

        [Test]
        public void NoChannelLiesInARoadCrossingOrOnABridge()
        {
            CityLayout w = World();
            foreach (ConduitRun run in Plan().Runs)
                foreach (Vector3 p in Samples(run))
                {
                    foreach (RoadNode n in w.Nodes)
                        if (n.Edges.Count > 0)
                            Assert.That(Mathf.Abs(p.x - n.Pos.x) < n.HalfX + 0.2f && Mathf.Abs(p.z - n.Pos.z) < n.HalfZ + 0.2f, Is.False, "in a crossing at " + p);
                    foreach (RoadEdge e in w.Edges)
                    {
                        if (e == null || !e.HasBridge) continue;
                        Vector3 a = w.Nodes[e.A].Pos, b = w.Nodes[e.B].Pos;
                        if (CityLayout.SegmentDistance04OC(p, a, b) > e.Width * 0.5f + 0.5f) continue;
                        bool onDeck = e.AlongX || e.BridgeZ1 <= e.BridgeZ0 || (p.z > e.BridgeZ0 - 3f && p.z < e.BridgeZ1 + 3f);
                        Assert.That(onDeck, Is.False, "on a bridge at " + p);
                    }
                    Assert.That(Mathf.Abs(p.z - CityLayout.CanalZ), Is.GreaterThan(CityLayout.CanalBandHalf), "over the canal at " + p);
                }
        }

        [Test]
        public void NoChannelCrossesADoorADriveOrAParkingPlace()
        {
            CityLayout w = World();
            List<Vector3> doors = new List<Vector3>();
            List<Lot> lots = new List<Lot>();
            foreach (Block b in w.Blocks) lots.AddRange(b.Lots);
            lots.AddRange(w.DesertLots);
            foreach (Poi poi in w.Pois) doors.Add(poi.Position);
            foreach (InteriorSite s in InteriorRules.Select(w, null)) doors.Add(s.Door);
            foreach (ConduitRun run in Plan().Runs)
                foreach (Vector3 p in Samples(run))
                {
                    foreach (Vector3 d in doors) if (MathUtil.FlatDistance(d, p) <= 2f) Assert.Fail("at a door " + p);
                    foreach (Lot lot in lots)
                    {
                        if (lot.Buildings.Count == 0 && lot.Poi == PoiType.None && lot.Use != LotUse.Parking) continue;
                        if (MathUtil.FlatDistance(lot.Entrance, p) <= 2f) Assert.Fail("at the way in of a lot " + p);
                        Vector3 f = MathUtil.Flat(lot.Facing);
                        if (f.sqrMagnitude < 0.01f) continue;
                        float half = lot.Use == LotUse.Parking ? 3.2f : 1.4f;
                        if (CityLayout.SegmentDistance04OC(p, lot.Entrance, lot.Entrance + f.normalized * 12f) <= half) Assert.Fail("across the way in of a lot " + p);
                    }
                    foreach (Vector3 spot in w.ParkingSpots) if (MathUtil.FlatDistance(spot, p) <= 2.6f) Assert.Fail("under a parked car " + p);
                    if (w.IsInsideBuilding(p, 0.3f)) Assert.Fail("in a house " + p);
                }
        }

        [Test]
        public void NoChannelRunsUnderAPropOrOverAStair()
        {
            CityLayout w = World();
            LookStreetPlan.CourtPlaces court = LookStreetPlan.Court(w);
            foreach (ConduitRun run in Plan().Runs)
                foreach (Vector3 p in Samples(run))
                {
                    foreach (PropSpot prop in w.Props) if (MathUtil.FlatDistance(prop.Pos, p) <= 0.8f) Assert.Fail(prop.Kind + " at " + p);
                    foreach (Vector3 lamp in w.StreetLampSpots) if (MathUtil.FlatDistance(lamp, p) <= 0.6f) Assert.Fail("lamp at " + p);
                    foreach (Vector3 tree in w.TreeSpots) if (MathUtil.FlatDistance(tree, p) <= 1f) Assert.Fail("tree at " + p);
                    foreach (RealmRoute04OB r in w.RealmRoutes04OB)
                        for (int i = 1; i < r.Points.Count; i++)
                        {
                            bool level = Mathf.Abs(r.Points[i].y - r.Points[i - 1].y) <= 0.05f && Mathf.Abs(r.Points[i].y - CityLayout.CurbHeight) <= 0.05f;
                            if (!level) if (CityLayout.SegmentDistance04OC(p, r.Points[i - 1], r.Points[i]) <= r.Width * 0.5f + 1f) Assert.Fail("on a stair or ramp at " + p);
                        }
                    if (court != null && court.HasStall) if (MathUtil.FlatDistance(court.Stall, p) <= 2.4f) Assert.Fail("under the stall");
                    if (court != null && court.HasBench) if (MathUtil.FlatDistance(court.Bench, p) <= 1.4f) Assert.Fail("under the bench");
                }
        }

        [Test]
        public void OtherMakersPlacesAreKeptFree()
        {
            ConduitLayout open = Plan();
            ConduitRun run = open.Runs[open.Runs.Count / 2];
            Vector3 mid = (run.A + run.B) * 0.5f;
            List<WildsLayout.Reserved> keep = new List<WildsLayout.Reserved> { new WildsLayout.Reserved(mid, 6f) };
            foreach (ConduitRun r in ConduitPlan.Plan(World(), keep).Runs)
                foreach (Vector3 p in Samples(r)) Assert.That(MathUtil.FlatDistance(p, mid), Is.GreaterThan(6f));
        }

        [Test]
        public void EveryPieceOnTheGroundIsAtMostFourCentimetresHigh()
        {
            ConduitLayout flat = new ConduitLayout();
            flat.Runs.AddRange(Plan().Runs);
            flat.Roses.AddRange(Plan().Roses);
            Assert.That(ConduitPlan.Rise, Is.LessThanOrEqualTo(ConduitPlan.MostRise));
            Assert.That(ConduitPlan.MostRise, Is.LessThanOrEqualTo(0.04f));
            foreach (ConduitMesh m in ConduitShapes.Build(flat))
                foreach (Vector3 v in m.Vertices)
                {
                    bool onRoad = v.y >= -0.02f && v.y <= ConduitPlan.MostRise + 0.0001f;
                    bool onWay = v.y >= ConduitPlan.WayHeight - 0.02f && v.y <= ConduitPlan.WayHeight + ConduitPlan.MostRise + 0.0001f;
                    Assert.That(onRoad || onWay, Is.True, "a point at height " + v.y);
                }
            foreach (ConduitRun run in flat.Runs)
            {
                Assert.That(run.A.y, Is.EqualTo(run.Road ? 0f : ConduitPlan.WayHeight).Within(0.0001f));
                Assert.That(MathUtil.FlatDistance(run.A, run.B), Is.InRange(2.4f, ConduitPlan.Longest + 0.01f));
            }
        }

        [Test]
        public void EveryFaceLooksTheWayItsNormalSaysAndNoGroundFaceLooksDown()
        {
            ConduitLayout flat = new ConduitLayout();
            flat.Runs.AddRange(Plan().Runs);
            flat.Roses.AddRange(Plan().Roses);
            foreach (ConduitMesh m in ConduitShapes.Build(flat))
                foreach (Vector3 n in m.Normals) Assert.That(n.y, Is.GreaterThan(-0.001f), "a face on the ground looks down");
            foreach (ConduitMesh m in ConduitShapes.Build(Plan()))
                for (int i = 0; i < m.Triangles.Count; i += 3)
                {
                    Vector3 a = m.Vertices[m.Triangles[i]], b = m.Vertices[m.Triangles[i + 1]], c = m.Vertices[m.Triangles[i + 2]];
                    Vector3 face = Vector3.Cross(b - a, c - a);
                    if (face.sqrMagnitude < 1e-10f) continue;
                    // Unity shows the side from which the corners run clockwise: the cross product points that way.
                    Assert.That(Vector3.Dot(face.normalized, m.Normals[m.Triangles[i]]), Is.GreaterThan(0.5f));
                    Assert.That(m.Normals[m.Triangles[i]].magnitude, Is.EqualTo(1f).Within(0.01f));
                }
        }

        [Test]
        public void RisersStandOnHouseFrontsAwayFromDoors()
        {
            CityLayout w = World();
            ConduitLayout p = Plan();
            for (int i = 0; i < p.Risers.Count; i++)
            {
                ConduitRiser r = p.Risers[i];
                Assert.That(r.Height, Is.InRange(3.2f, 5.2f));
                Assert.That(r.Out.magnitude, Is.EqualTo(1f).Within(0.001f));
                Assert.That(w.IsInsideBuilding(r.Foot + r.Out * 1.2f, 0.2f), Is.False, "the riser faces open ground");
                Assert.That(w.IsInsideBuilding(r.Foot - r.Out * 1f, 0f), Is.True, "the riser has a house behind it");
                foreach (Poi poi in w.Pois) Assert.That(MathUtil.FlatDistance(poi.Position, r.Foot), Is.GreaterThan(3f), poi.Name);
                for (int j = i + 1; j < p.Risers.Count; j++) Assert.That(MathUtil.FlatDistance(r.Foot, p.Risers[j].Foot), Is.GreaterThanOrEqualTo(26f));
            }
        }

        [Test]
        public void EveryDistrictCarriesTheColourOfItsFamily()
        {
            Assert.That(ConduitPlan.FamilyAt(new Vector3(0f, 0f, 20f)), Is.EqualTo(WarFamily.Glass), "home is ice blue");
            HashSet<WarFamily> seen = new HashSet<WarFamily>();
            foreach (ConduitRun run in Plan().Runs) seen.Add(run.Family);
            Assert.That(seen.Count, Is.GreaterThanOrEqualTo(3), "the city shows several families");
            foreach (WarFamily f in seen)
            {
                Color c = ConduitShapes.Tint(f);
                float most = Mathf.Max(c.r, Mathf.Max(c.g, c.b)), least = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
                Assert.That(most - least, Is.GreaterThan(0.6f), f + " is a saturated colour, never white");
            }
        }
    }
}
