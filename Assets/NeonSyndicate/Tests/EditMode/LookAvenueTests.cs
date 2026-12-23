using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The small scenes and rows beside the streets, planned on the real city (world revision 10).</summary>
    public sealed class LookAvenueTests
    {
        private static CityLayout _city;
        private static WildsPlan _wilds;
        private static AvenuePlan _plan;

        private static CityLayout City()
        {
            if (_city != null) return _city;
            CityLayout layout = new CityLayout(61724);
            layout.Generate();
            Assert.IsTrue(layout.ApplyProfile04O(CityRevision04O.GothicCivicH5, InhabitedCityBindings04C.Select(layout, InhabitedCityBindings04CTests.ReadCatalog())));
            _wilds = WildsLayout.Plan(layout, null);
            return _city = layout;
        }

        private static AvenuePlan Plan() { CityLayout city = City(); return _plan ?? (_plan = AvenueRules.Plan(city, _wilds, null)); }

        /// <summary>Calls the check for every piece of every scene.</summary>
        private static void Each(Action<AvenueScene, AvenuePiece> check) { foreach (AvenueScene s in Plan().Scenes) for (int i = 0; i < s.Pieces.Count; i++) check(s, s.Pieces[i]); }

        private static float Apart(Vector3 p, RectF r) { float x = Mathf.Max(0f, Mathf.Max(r.X0 - p.x, p.x - r.X1)), z = Mathf.Max(0f, Mathf.Max(r.Z0 - p.z, p.z - r.Z1)); return Mathf.Sqrt(x * x + z * z); }

        [Test]
        public void EveryRingHasItsShareAndTheBudgetHolds()
        {
            AvenuePlan p = Plan();
            int[] scenes = new int[3], rows = new int[3];
            Dictionary<AvenueKind, int> kinds = new Dictionary<AvenueKind, int>();
            int copies = 0;
            foreach (AvenueScene s in p.Scenes)
            {
                copies += s.Copies;
                Assert.AreEqual(AvenueRules.RingOf(s.At, City().RealmCourt04OB), s.Ring);
                if (s.Kind == AvenueKind.Row) { rows[s.Ring]++; continue; }
                scenes[s.Ring]++;
                int n;
                kinds.TryGetValue(s.Kind, out n);
                kinds[s.Kind] = n + 1;
            }
            Assert.AreEqual(copies, p.Copies);
            Assert.LessOrEqual(p.Copies, 2500, "copies of kit parts");
            Assert.GreaterOrEqual(scenes[0], 90, "scenes near home");
            Assert.GreaterOrEqual(scenes[1], 140, "scenes in the core");
            Assert.GreaterOrEqual(scenes[2], 12, "scenes in the ring");
            Assert.GreaterOrEqual(rows[0] + rows[1], 400, "rows");
            float home = scenes[0] / (3.14f * 0.24f * 0.24f), core = scenes[1] / (1.6f * 1.6f - 0.18f), ring = scenes[2] / (4f - 2.56f);
            Assert.Greater(home, core * 2f, "densest near home");
            Assert.Greater(core, ring * 2f, "thinner outside");
            Assert.AreEqual(15, kinds.Count, "every kind of scene is used");
            foreach (KeyValuePair<AvenueKind, int> k in kinds) Assert.Less(k.Value, (scenes[0] + scenes[1] + scenes[2]) / 5, k.Key.ToString());
        }

        [Test]
        public void TheSameSeedGivesTheSamePlan()
        {
            AvenuePlan a = Plan(), b = AvenueRules.Plan(City(), _wilds, null);
            Assert.AreEqual(a.Scenes.Count, b.Scenes.Count);
            for (int s = 0; s < a.Scenes.Count; s++)
            {
                Assert.AreEqual(a.Scenes[s].Pieces.Count, b.Scenes[s].Pieces.Count);
                for (int i = 0; i < a.Scenes[s].Pieces.Count; i++)
                {
                    AvenuePiece x = a.Scenes[s].Pieces[i], y = b.Scenes[s].Pieces[i];
                    Assert.IsTrue(x.Part == y.Part && x.Style == y.Style && x.Prop == y.Prop && x.At == y.At && x.Yaw == y.Yaw && x.Scale == y.Scale && x.Look == y.Look, "scene " + s + " piece " + i);
                }
            }
        }

        [Test]
        public void RoadsAndPavedWaysStayFree()
        {
            CityLayout L = City();
            Each((s, p) =>
            {
                foreach (RoadEdge e in L.Edges)
                    Assert.GreaterOrEqual(CityLayout.SegmentDistance04OC(p.Spot, L.Nodes[e.A].Pos, L.Nodes[e.B].Pos) - p.Room - e.Width * 0.5f, 2.45f, s.Kind + " at the road " + e.Name);
                foreach (RealmRoute04OB r in L.RealmRoutes04OB)
                    for (int i = 1; i < r.Points.Count; i++)
                        Assert.GreaterOrEqual(CityLayout.SegmentDistance04OC(p.Spot, r.Points[i - 1], r.Points[i]) - p.Room - r.Width * 0.5f, 0.4f, s.Kind + " on the way " + r.Id);
            });
        }

        [Test]
        public void DoorsShopsChestsParkingAndThingsKeepSevenMetres()
        {
            CityLayout L = City();
            List<Vector3> all = new List<Vector3>();
            foreach (Block b in L.Blocks) foreach (Lot lot in b.Lots) if (lot.Buildings.Count > 0) all.Add(lot.Entrance);
            foreach (Poi p in L.Pois) all.Add(p.Position);
            foreach (PropSpot p in L.Props) all.Add(p.Pos);
            foreach (LootChestSite c in LootWorldLayout.Chests(L, L.Seed)) all.Add(c.Pos);
            foreach (LootCacheSite c in LootWorldLayout.Caches(L, L.Seed)) all.Add(c.Pos);
            foreach (InteriorSite s in InteriorRules.Select(L, null)) { all.Add(s.Door); all.Add(s.Outside); }
            all.AddRange(L.ParkingSpots); all.AddRange(L.PickupSpots); all.AddRange(L.DataChipSpots); all.AddRange(L.CrystalShardSpots);
            all.AddRange(L.SpellStoneSpots); all.AddRange(L.CreatureSpots); all.AddRange(L.StreetLampSpots); all.AddRange(L.RadioMastSpots);
            // Sorted into squares of 20 m, so each piece only looks at what is near.
            Dictionary<long, List<Vector3>> near = new Dictionary<long, List<Vector3>>();
            foreach (Vector3 v in all)
            {
                long key = Key(v.x, v.z);
                List<Vector3> list;
                if (!near.TryGetValue(key, out list)) near[key] = list = new List<Vector3>();
                list.Add(v);
            }
            Assert.Greater(all.Count, 4000);
            Each((s, p) =>
            {
                for (int x = -1; x <= 1; x++)
                    for (int z = -1; z <= 1; z++)
                    {
                        List<Vector3> list;
                        if (!near.TryGetValue(Key(p.Spot.x + x * 20f, p.Spot.z + z * 20f), out list)) continue;
                        foreach (Vector3 v in list) Assert.GreaterOrEqual(MathUtil.FlatDistance(v, p.Spot) - p.Room, 6.95f, s.Kind + " at " + p.Spot + " too near " + v);
                    }
                foreach (SpecialSite q in L.Sites) Assert.GreaterOrEqual(MathUtil.FlatDistance(q.Position, p.Spot) - p.Room - q.Radius, 6.95f, "site " + q.Name);
            });
        }

        private static long Key(float x, float z) { return (long)Mathf.FloorToInt(x / 20f) * 100000L + Mathf.FloorToInt(z / 20f); }

        [Test]
        public void HousesGardenCourtAndFortsStayFree()
        {
            CityLayout L = City();
            List<RectF> houses = new List<RectF>();
            foreach (Block b in L.Blocks) foreach (Lot lot in b.Lots) foreach (Building h in lot.Buildings) houses.Add(h.Footprint);
            Vector3[] forts = { new Vector3(1120f, 0f, -740f), new Vector3(-1148f, 0f, -774f), new Vector3(1190f, 0f, 450f), new Vector3(-908f, 0f, -1108f), new Vector3(-1072f, 0f, 480f), new Vector3(1116f, 0f, -452f) };
            Assert.Greater(L.OpenGardenR2.Width, 40f);
            Each((s, p) =>
            {
                foreach (RectF h in houses) Assert.GreaterOrEqual(Apart(p.Spot, h) - p.Room, 0.85f, s.Kind + " in a house");
                Assert.GreaterOrEqual(Apart(p.Spot, L.OpenGardenR2) - p.Room, 2.9f, "open garden");
                Assert.GreaterOrEqual(MathUtil.FlatDistance(p.Spot, L.RealmCourt04OB) - p.Room, 13.9f, "home court");
                foreach (Vector3 f in forts) Assert.GreaterOrEqual(MathUtil.FlatDistance(p.Spot, f) - p.Room, 80f, "fort");
                foreach (WildSite w in _wilds.Sites) Assert.GreaterOrEqual(MathUtil.FlatDistance(p.Spot, w.Center) - p.Room - w.Radius, 7.9f, "wild place");
                Assert.Less(Mathf.Max(Mathf.Abs(p.Spot.x), Mathf.Abs(p.Spot.z)), AvenueGround.Reach + 45f);
            });
        }

        [Test]
        public void SomethingIsInSightAlongEveryMainStreet()
        {
            AvenuePlan plan = Plan();
            List<Vector3> points = AvenueRules.CheckPoints(City(), plan.Streets);
            int bare = 0;
            foreach (Vector3 p in points) if (plan.Nearest(p) > AvenueRules.Sight) bare++;
            Assert.Greater(points.Count, 7000);
            Assert.LessOrEqual(bare, points.Count / 150, "points beside main streets with nothing within 45 m");
            Assert.LessOrEqual(bare, plan.NoRoom, "and only where nothing fits");
        }

        [Test]
        public void TheWideEmptyPlacesShrink()
        {
            List<AvenueRules.Hole> before = AvenueRules.Holes(City(), null, 20), after = AvenueRules.Holes(City(), Plan(), 20);
            RectF garden = City().OpenGardenR2.Inset(-20f);
            float a = 0f, b = 0f;
            int still = 0;
            for (int i = 0; i < 20; i++)
            {
                a += before[i].Radius;
                b += after[i].Radius;
                if (garden.Contains(after[i].At)) continue;
                Assert.Less(after[i].Radius, 40f, "empty place at " + after[i].At);
                still++;
            }
            Assert.Greater(still, 16);
            Assert.Less(b, a * 0.88f);
        }

        [Test]
        public void ScenesAreComposedAndLieInOrder()
        {
            foreach (AvenueKind k in Enum.GetValues(typeof(AvenueKind)))
            {
                if (k == AvenueKind.Row) continue;
                for (int seed = 1; seed < 12; seed++)
                {
                    AvenueScene s = AvenueScenes.Make(k, seed * 7919);
                    Assert.GreaterOrEqual(s.Pieces.Count, 6, k.ToString());
                    Assert.LessOrEqual(s.Pieces.Count, 16, k.ToString());
                    Assert.Less(s.Radius, 7.5f, k.ToString());
                    bool main = false;
                    foreach (AvenuePiece p in s.Pieces) { main |= p.Main; Assert.LessOrEqual(p.Room, AvenueGround.MostRoom); Assert.IsTrue(p.Part == null ? p.Prop != AvenueProp.None : File.Exists(Kit(p.Part)), k + " " + p.Part); }
                    Assert.IsTrue(main, k + " has a main piece");
                }
            }
        }

        private static string Kit(string part) { return "Assets/NeonSyndicate/Resources/Look/Kit/" + part + ".bytes"; }

        // ------------------------------------------------------------------ shapes and triangles

        [Test]
        public void OwnPiecesAreSoundAndStayInTheirPlace()
        {
            Dictionary<AvenueProp, int> most = new Dictionary<AvenueProp, int>();
            Each((s, p) =>
            {
                if (p.Part != null || (most.ContainsKey(p.Prop) && s.Index % 9 != 0)) return;
                MeshBuilder b = new MeshBuilder(AvenueMeshes.Surfaces);
                AvenueMeshes.Add(b, p);
                Assert.IsTrue(b.VertexCount > 0, p.Prop + " is empty");
                for (int i = 0; i < b.VertexCount; i++)
                {
                    Vector3 v = b.Vertices[i], n = b.Normals[i];
                    Assert.IsFalse(float.IsNaN(v.x + v.y + v.z), p.Prop.ToString());
                    Assert.AreEqual(1f, n.magnitude, 0.02f, p.Prop + " normal");
                    Assert.Less(MathUtil.FlatDistance(v, p.Spot), p.Room + 1.0f, p.Prop + " reaches out of its place");
                    Assert.Greater(v.y, -0.35f, p.Prop.ToString());
                }
                int t = Triangles(b), known;
                most.TryGetValue(p.Prop, out known);
                most[p.Prop] = Mathf.Max(known, t);
                Assert.Less(t, 1700, p.Prop + " triangles");
            });
            Assert.AreEqual(Enum.GetValues(typeof(AvenueProp)).Length - 1, most.Count, "every own piece is used");
        }

        private static int Triangles(MeshBuilder b) { int n = 0; for (int i = 0; i < AvenueMeshes.Surfaces; i++) n += b.Triangles(i).Count / 3; return n; }

        [Test]
        public void SolidBoxesFaceOutward()
        {
            AvenueSolids s = new AvenueSolids();
            Each((scene, p) => { if (scene.Index < 40 && p.Part == null) s.Add(p, null); });
            Assert.Greater(s.Faces.Count, 300);
            Assert.AreEqual(0, s.Faces.Count % 36, "whole boxes only");
            for (int i = 0; i < s.Faces.Count; i += 36)
            {
                float volume = 0f;
                for (int k = i; k < i + 36; k += 3) { Vector3 a = s.Points[s.Faces[k]], b = s.Points[s.Faces[k + 1]], c = s.Points[s.Faces[k + 2]], o = s.Points[s.Faces[i]]; volume += Vector3.Dot(a - o, Vector3.Cross(b - o, c - o)); }
                Assert.Greater(volume, 0f, "box " + i / 36);
            }
        }

        private static readonly Dictionary<string, int[]> Levels = new Dictionary<string, int[]>();

        private static int[] LevelsOf(string part)
        {
            int[] n;
            if (Levels.TryGetValue(part, out n)) return n;
            byte[] d = File.ReadAllBytes(Kit(part));
            int at = 8;
            n = new int[BitConverter.ToInt32(d, 4)];
            for (int l = 0; l < n.Length; l++)
            {
                int points = BitConverter.ToInt32(d, at), slots = BitConverter.ToInt32(d, at + 4), total = 0;
                at += 8;
                for (int i = 0; i < slots; i++) { at += 4 + BitConverter.ToInt32(d, at); total += BitConverter.ToInt32(d, at + 4); at += 8; }
                at += points * 24 + total * 4;
                n[l] = total / 3;
            }
            return Levels[part] = n;
        }

        [Test]
        public void FewerThanFourHundredThousandTrianglesAreClose()
        {
            // The renderer's own distances on Ultra (1.35 times): the level of each copy, and the own pieces up to 190 m.
            AvenuePlan plan = Plan();
            List<AvenuePiece> pieces = new List<AvenuePiece>();
            List<int> own = new List<int>();
            Each((s, p) => { MeshBuilder b = null; if (p.Part == null) { b = new MeshBuilder(AvenueMeshes.Surfaces); AvenueMeshes.Add(b, p); } pieces.Add(p); own.Add(b != null ? Triangles(b) : 0); });
            int worst = 0;
            Vector3 where = Vector3.zero;
            for (int v = 0; v < plan.Scenes.Count; v += 3)
            {
                if (plan.Scenes[v].Kind == AvenueKind.Row) continue;
                Vector3 eye = plan.Scenes[v].At + MathUtil.DirFromYaw(plan.Scenes[v].Yaw) * (plan.Scenes[v].Front + 1.5f);
                int sum = 0;
                for (int i = 0; i < pieces.Count; i++)
                {
                    float d = MathUtil.FlatDistance(pieces[i].Spot, eye);
                    if (pieces[i].Part == null) { if (d < 190f) sum += own[i]; continue; }
                    int level = Level(pieces[i].Part, d / 1.35f, Mathf.Max(pieces[i].Scale.x, pieces[i].Scale.y));
                    int[] n = LevelsOf(pieces[i].Part);
                    if (level >= 0) sum += n[Mathf.Min(level, n.Length - 1)];
                }
                if (sum > worst) { worst = sum; where = eye; }
            }
            Assert.Less(worst, 400000, "all around at " + where);
            Assert.Greater(worst, 40000);
        }

        private static int Level(string part, float d, float size)
        {
            string head = part.Split('_')[0];
            float near = 15f, mid = 48f, low = 1000f, cull = 1500f;
            switch (head)
            {
                case "rock": case "pebbles": near = 5f; mid = 16f; cull = 120f * Mathf.Max(0.25f, size); break;
                case "cluster": case "solo": near = 4f; mid = 14f; cull = 130f * Mathf.Max(0.25f, size); if (part == "cluster_column") { near = 12f; mid = 38f; cull = 520f; } break;
                case "tree": case "jacaranda": near = 20f; mid = 72f; low = 210f; cull = 900f; break;
                case "bush": near = 11f; mid = 38f; cull = 170f; break;
                case "spire": near = 1.2f * size; mid = 5f * size; cull = 120f * size; break;
                case "merlon": near = 9f; mid = 27f; cull = 190f; break;
                case "ivywall": case "ivyhang": near = 10f; mid = 32f; cull = 190f; break;
                case "fern": case "weed": case "celandine": case "nettle": case "periwinkle": case "shrub": near = 5f; mid = 14f; cull = 46f; break;
                case "tuft": near = 8f; mid = 24f; cull = 95f; break;
                case "hall": near = 9f; mid = 28f; cull = 260f; break;
                case "arch": near = 12f; mid = 38f; cull = 520f; break;
            }
            return d > cull ? -1 : d < near ? 0 : d < mid ? 1 : d < low ? 2 : 3;
        }
    }
}
