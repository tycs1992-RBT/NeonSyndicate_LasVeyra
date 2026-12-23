using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The outer lands (OutlandRules, OutlandPlanner) on the default world: every named place has one thing to do that pays
    /// something real, six camps and five Frostline places stand on free ground, clear of roads, quests and each other, and
    /// the rules of the small games are fair. Engine-free; how it looks and feels has to be seen in Unity.
    /// </summary>
    public sealed class LookOutlandsTests
    {
        private static CityLayout _layout;
        private static WildsPlan _wilds;
        private static OutlandPlan _plan;
        private static List<WildsLayout.Reserved> _keep;

        private static void Make()
        {
            if (_plan != null) return;
            CityLayout L = new CityLayout(61724);
            L.Generate();
            L.ApplyProfile04O(CityRevision04O.GothicCivicH5, InhabitedCityBindings04C.Select(L, InhabitedCityBindings04CTests.ReadCatalog()));
            _keep = new List<WildsLayout.Reserved>();
            foreach (Vector3 p in new[] { new Vector3(1120f, 0f, -740f), new Vector3(-1148f, 0f, -774f), new Vector3(1190f, 0f, 450f) }) _keep.Add(new WildsLayout.Reserved(p, 120f));
            foreach (Vector3 p in new[] { new Vector3(1240f, 0f, 980f), new Vector3(1456f, 0f, 584f), new Vector3(1160f, 0f, 1280f), new Vector3(-1240f, 0f, -150f), new Vector3(-1400f, 0f, 180f), new Vector3(-1180f, 0f, -450f), new Vector3(180f, 0f, -1260f), new Vector3(520f, 0f, -1400f), new Vector3(-180f, 0f, -1400f), new Vector3(-1400f, 0f, -100f), new Vector3(-1380f, 0f, 420f), new Vector3(460f, 0f, -1210f), new Vector3(1360f, 0f, 1200f) }) _keep.Add(new WildsLayout.Reserved(p, 85f));
            foreach (LootChestSite s in LootWorldLayout.Chests(L, 61724)) _keep.Add(new WildsLayout.Reserved(s.Pos, 7f));
            _layout = L;
            _wilds = WildsLayout.Plan(L, _keep);
            _plan = OutlandPlanner.Plan(L, _wilds, _keep);
        }

        [Test]
        public void EveryPlaceHasOneThingToDo()
        {
            Make();
            StringBuilder o = new StringBuilder();
            foreach (OutlandSpot s in _plan.Spots) o.AppendLine(s.Site.Name + ": " + s.Task.Kind + " at " + s.At.ToString("0") + " (" + MathUtil.FlatDistance(s.At, s.Site.Center).ToString("0") + " m from the middle), points " + s.Points.Length);
            foreach (OutlandCampSpot c in _plan.Camps) o.AppendLine(c.Name + " at " + c.At.ToString("0"));
            foreach (FrostSpot f in _plan.Frost) o.AppendLine(f.Name + " at " + f.At.ToString("0"));
            Assert.That(_plan.Spots.Count, Is.EqualTo(_wilds.Sites.Count), o.ToString());
            Assert.That(OutlandRules.Tasks.Length, Is.EqualTo(17));
            HashSet<string> titles = new HashSet<string>(), ids = new HashSet<string>();
            HashSet<OutlandKind> kinds = new HashSet<OutlandKind>();
            foreach (OutlandSpot s in _plan.Spots)
            {
                Assert.That(titles.Add(s.Task.Title), Is.True, s.Task.Title + " only once");
                Assert.That(ids.Add(s.Id), Is.True);
                kinds.Add(s.Task.Kind);
            }
            Assert.That(kinds.Count, Is.EqualTo(6));
        }

        [Test]
        public void RewardsAndCreaturesExist()
        {
            foreach (OutlandTask t in OutlandRules.Tasks)
            {
                Assert.That(MaterialDb.Get(t.Material.Length > 0 ? t.Material : "shard_chunk"), Is.Not.Null, t.Title + " " + t.Material);
                Assert.That(t.Money + t.Lumen, Is.GreaterThan(0), t.Title);
                Assert.That(t.Creature.Length == 0 || CreatureSpeciesDb.Get(t.Creature) != null, Is.True, t.Creature);
                Assert.That(t.Champion.Length == 0 || CreatureSpeciesDb.Get(t.Champion) != null, Is.True, t.Champion);
                Assert.That(t.Kind != OutlandKind.Nest || (t.Pack > 0 && t.Champion.Length > 0 && t.ChampionName.Length > 0), Is.True, t.Title);
                foreach (string s in new[] { t.Title, t.Goal, OutlandRules.HowTo(t.Kind) }) Assert.That(s.IndexOf('\u2014') < 0 && s.IndexOf('\u2013') < 0 && s.Length > 0, Is.True, s);
            }
        }

        [Test]
        public void RoadStopsAndOuterPlacesKeepApart()
        {
            Make();
            List<LookRoadStop> stops = LookRoadPlan.Plan(_layout, _wilds, _keep);
            Assert.That(stops.Count, Is.GreaterThan(5));
            foreach (LookRoadStop s in stops)
            {
                foreach (OutlandCampSpot c in _plan.Camps) Assert.That(MathUtil.FlatDistance(c.At, s.Position), Is.GreaterThan(OutlandPlanner.CampRoom + LookRoadPlan.Room), c.Name + " and road stop " + s.Position.ToString("0"));
                foreach (FrostSpot f in _plan.Frost) Assert.That(MathUtil.FlatDistance(f.At, s.Position), Is.GreaterThan(f.Radius + LookRoadPlan.Room), f.Name + " and road stop " + s.Position.ToString("0"));
                foreach (OutlandSpot o in _plan.Spots) Assert.That(MathUtil.FlatDistance(o.At, s.Position), Is.GreaterThan(OutlandPlanner.RoomOf(o.Task.Kind) + LookRoadPlan.Room), o.Site.Name + " and road stop " + s.Position.ToString("0"));
            }
        }

        [Test]
        public void SongsStayWithinReachOfTheirPrompt()
        {
            Make();
            foreach (OutlandSpot s in _plan.Spots)
            {
                if (s.Task.Kind != OutlandKind.Singer) continue;
                float h = WildsLayout.SurfaceAt(_wilds, s.At.x, s.At.z);
                foreach (Vector3 p in s.Points) Assert.That(Mathf.Abs(WildsLayout.SurfaceAt(_wilds, p.x, p.z) - h), Is.LessThan(12f), s.Site.Name + " " + p.ToString("0"));
            }
        }

        [Test]
        public void StartsStandOnFreeGround()
        {
            Make();
            OutlandPlanner.Field field = new OutlandPlanner.Field(_wilds);
            foreach (OutlandSpot s in _plan.Spots)
            {
                float room = OutlandPlanner.RoomOf(s.Task.Kind);
                Assert.That(field.Hits(s.At.x, s.At.z, room, false), Is.EqualTo(0), s.Site.Name + " start is free");
                Assert.That(field.Flat(s.At.x, s.At.z, room), Is.True, s.Site.Name + " level");
                if (s.Task.Kind == OutlandKind.SkyTrail) continue;
                foreach (Vector3 p in s.Points) Assert.That(field.Hits(p.x, p.z, 1.9f, false), Is.EqualTo(0), s.Site.Name + " point " + p);
            }
        }

        [Test]
        public void CampsAndFrostPlacesKeepTheirDistance()
        {
            Make();
            Assert.That(_plan.Camps.Count, Is.EqualTo(6), "six camps found room");
            Assert.That(_plan.Frost.Count, Is.EqualTo(5), "five places in the Frostline found room");
            OutlandPlanner.Field field = new OutlandPlanner.Field(_wilds);
            List<Vector4> all = new List<Vector4>();
            foreach (OutlandCampSpot c in _plan.Camps) all.Add(new Vector4(c.At.x, c.At.z, OutlandPlanner.CampRoom, 0f));
            foreach (FrostSpot f in _plan.Frost)
            {
                all.Add(new Vector4(f.At.x, f.At.z, f.Radius, 0f));
                Assert.That(CityLayout.IsFrostline(f.At.x, f.At.z), Is.True, f.Name);
                Assert.That(f.Material.Length == 0 || MaterialDb.Get(f.Material) != null, Is.True, f.Material);
            }
            for (int i = 0; i < all.Count; i++)
            {
                Vector3 p = new Vector3(all[i].x, 0f, all[i].y);
                Assert.That(OutlandPlanner.RoadDistance(_layout, p), Is.GreaterThan(all[i].z + 20f), "clear of the roads " + p);
                Assert.That(field.Hits(p.x, p.z, all[i].z, true), Is.EqualTo(0), "only loose scatter may stand there " + p);
                Assert.That(CityLayout.IsOnFrozenLake(p.x, p.z), Is.False);
                foreach (WildSite s in _wilds.Sites) Assert.That(MathUtil.FlatDistance(s.Center, p), Is.GreaterThan(s.Radius + all[i].z + 20f), s.Name);
                foreach (SpecialSite s in _layout.Sites) Assert.That(MathUtil.FlatDistance(s.Position, p), Is.GreaterThan(s.Radius + all[i].z * 0.5f), s.Name);
                foreach (WildsLayout.Reserved r in _keep) Assert.That(MathUtil.FlatDistance(r.Point, p), Is.GreaterThanOrEqualTo(r.Radius + all[i].z - 0.1f));
                for (int k = i + 1; k < all.Count; k++) Assert.That(MathUtil.FlatDistance(new Vector3(all[k].x, 0f, all[k].y), p), Is.GreaterThan(100f), "apart");
            }
        }

        [Test]
        public void ChimesAreFair()
        {
            int[] order = new int[OutlandRules.ChimeMost];
            for (int seed = 1; seed < 200; seed++)
                for (int round = 0; round < OutlandRules.ChimeRounds; round++)
                {
                    int n = OutlandRules.ChimeOrder(seed, round, 5, order);
                    Assert.That(n, Is.EqualTo(3 + round));
                    for (int i = 0; i < n; i++)
                    {
                        Assert.That(order[i], Is.InRange(0, 4));
                        if (i > 0) Assert.That(order[i], Is.Not.EqualTo(order[i - 1]), "never twice in a row");
                    }
                }
            for (int i = 1; i < 6; i++) Assert.That(OutlandRules.ChimePitch(i), Is.GreaterThan(OutlandRules.ChimePitch(i - 1)));
            Assert.That(OutlandRules.ChimeGap(3), Is.GreaterThan(OutlandRules.ChimeGap(0)), "slower after mistakes");
        }

        [Test]
        public void TrailsCanBeWonWithEveryWay()
        {
            Make();
            foreach (OutlandSpot s in _plan.Spots)
            {
                if (s.Task.Kind != OutlandKind.SkyTrail) continue;
                Assert.That(s.Points.Length, Is.EqualTo(OutlandRules.TrailRings));
                foreach (OutlandWay way in new[] { OutlandWay.Ground, OutlandWay.Leap, OutlandWay.Flight })
                {
                    List<Vector3> rings = new List<Vector3>();
                    for (int i = 0; i < s.Points.Length; i++) rings.Add(s.Points[i] + Vector3.up * OutlandRules.TrailHeight(way, i, s.Points.Length));
                    float length = 0f;
                    for (int i = 1; i < rings.Count; i++)
                    {
                        float leg = (rings[i] - rings[i - 1]).magnitude;
                        Assert.That(leg, Is.InRange(8f, 90f), s.Site.Name + " leg " + i);
                        length += leg;
                    }
                    float time = OutlandRules.TrailTime(rings, way);
                    Assert.That(length / time, Is.LessThan(way == OutlandWay.Flight ? 17f : way == OutlandWay.Leap ? 11f : 9f), "slower than the fair speed is enough");
                    Assert.That(time, Is.LessThan(90f));
                }
            }
            Assert.That(OutlandRules.Through(new Vector3(-10f, 2f, 0f), new Vector3(10f, 2f, 0f), new Vector3(0f, 3f, 1f), 3f), Is.True, "a fast step still counts");
            Assert.That(OutlandRules.Through(new Vector3(-10f, 2f, 0f), new Vector3(10f, 2f, 0f), new Vector3(0f, 8f, 0f), 3f), Is.False);
            Assert.That(OutlandRules.WayFor(false, false), Is.EqualTo(OutlandWay.Ground));
            Assert.That(OutlandRules.WayFor(true, true), Is.EqualTo(OutlandWay.Flight));
        }

        [Test]
        public void TheSongLeadsToTheCache()
        {
            Assert.That(OutlandRules.SongLoudness(2f), Is.EqualTo(1f).Within(0.001f));
            for (int m = 3; m < 90; m++)
            {
                Assert.That(OutlandRules.SongLoudness(m), Is.LessThanOrEqualTo(OutlandRules.SongLoudness(m - 1)), "never louder farther away");
                Assert.That(OutlandRules.SongPulse(m), Is.GreaterThanOrEqualTo(OutlandRules.SongPulse(m - 1)));
            }
            Assert.That(OutlandRules.SongLoudness(200f), Is.GreaterThan(0.05f), "never silent");
            for (int spots = 4; spots <= 10; spots++)
                for (int attempt = 0; attempt < 20; attempt++)
                {
                    HashSet<int> used = new HashSet<int>();
                    for (int find = 0; find < OutlandRules.Songs; find++) used.Add(OutlandRules.SongSpot(61, attempt, find, spots));
                    Assert.That(used.Count, Is.EqualTo(OutlandRules.Songs), "three different spots of " + spots);
                }
        }

        [Test]
        public void PiecesHoursAndCamps()
        {
            int points;
            Assert.That(OutlandRules.AddPieces(2, 1, out points), Is.EqualTo(0));
            Assert.That(points, Is.EqualTo(1));
            Assert.That(OutlandRules.AddPieces(0, 7, out points), Is.EqualTo(1));
            Assert.That(points, Is.EqualTo(2));
            Assert.That(OutlandRules.AddPieces(-5, 1, out points), Is.EqualTo(1), "a broken save does not cost pieces");
            Assert.That(OutlandRules.HoursUntil(22f, OutlandRules.Morning), Is.EqualTo(9f).Within(0.001f));
            Assert.That(OutlandRules.HoursUntil(7f, OutlandRules.Morning), Is.EqualTo(24f).Within(0.001f));
            Assert.That(OutlandRules.HoursUntil(12f, OutlandRules.Evening), Is.EqualTo(7.5f).Within(0.001f));
            Assert.That(OutlandRules.CampBlock(false, false, 0, false, false), Is.Empty);
            Assert.That(OutlandRules.CampBlock(true, false, 0, false, false), Is.Not.Empty);
            Assert.That(OutlandRules.CampBlock(false, true, 0, false, false), Is.Not.Empty);
            Assert.That(OutlandRules.CampBlock(false, false, 2, false, false), Is.Not.Empty);
            Assert.That(OutlandRules.WasCast(0f, 1.2f), Is.True);
            Assert.That(OutlandRules.WasCast(1.2f, 1.18f), Is.False);
        }

        /// <summary>The highest solid top under a point (within a step), or minus one.</summary>
        private static float Floor(List<OutBox> boxes, Vector3 p)
        {
            float best = p.y < 0.6f ? 0f : -1f;
            foreach (OutBox b in boxes)
            {
                Quaternion back = QMath.Inverse(b.Turn);
                for (float y = p.y + 0.45f; y > p.y - 0.7f; y -= 0.01f)
                {
                    Vector3 l = back * (new Vector3(p.x, y, p.z) - b.Center);
                    if (Mathf.Abs(l.x) > b.Size.x * 0.5f || Mathf.Abs(l.y) > b.Size.y * 0.5f || Mathf.Abs(l.z) > b.Size.z * 0.5f) continue;
                    best = Mathf.Max(best, y);
                    break;
                }
            }
            return best;
        }

        private static bool Hit(List<OutBox> boxes, Vector3 p, float r)
        {
            foreach (OutBox b in boxes)
            {
                Vector3 l = QMath.Inverse(b.Turn) * (p - b.Center);
                if (Mathf.Abs(l.x) < b.Size.x * 0.5f + r && Mathf.Abs(l.y) < b.Size.y * 0.5f && Mathf.Abs(l.z) < b.Size.z * 0.5f + r) return true;
            }
            return false;
        }

        [Test]
        public void TheTowerCanBeClimbedToItsChest()
        {
            List<OutBox> boxes = new List<OutBox>();
            Vector3 lamp, find;
            OutlandFrost.TowerShape(OutlandLook.Builder(), boxes, out lamp, out find);
            Assert.That(find.y, Is.EqualTo(12f).Within(0.01f));
            List<Vector3> way = new List<Vector3> { new Vector3(-4.6f, 0f, 3.2f) };
            foreach (Vector3 c in new[] { new Vector3(3.2f, 0f, 3.2f), new Vector3(3.2f, 0f, -3.2f), new Vector3(-3.2f, 0f, -3.2f), new Vector3(-3.2f, 0f, 3.2f), new Vector3(-1.4f, 0f, 3.2f), new Vector3(1.6f, 0f, -1.6f) }) way.Add(c);
            float y = 0f;
            for (int i = 1; i < way.Count; i++)
                for (float t = 0f; t <= 1f; t += 0.01f)
                {
                    Vector3 p = Vector3.Lerp(way[i - 1], way[i], t);
                    p.y = y;
                    float floor = Floor(boxes, p);
                    Assert.That(floor, Is.GreaterThanOrEqualTo(0f), "a floor under every step, leg " + i + " at " + t.ToString("0.00") + " height " + y.ToString("0.0"));
                    Assert.That(Mathf.Abs(floor - y), Is.LessThan(0.3f), "no step higher than Malik can take, leg " + i + " at " + t.ToString("0.00"));
                    y = floor;
                    for (float up = 0.55f; up < 1.9f; up += 0.25f) Assert.That(Hit(boxes, new Vector3(p.x, y + up, p.z), 0.3f), Is.False, "room to walk, leg " + i + " at " + t.ToString("0.00") + " height " + (y + up).ToString("0.0"));
                }
            Assert.That(y, Is.EqualTo(12f).Within(0.05f), "the way ends on the top floor");
        }

        [Test]
        public void TheCaveIsOpenAndHigh()
        {
            List<Vector3> mouth = new List<Vector3>();
            MeshBuilder b = OutlandLook.Builder();
            OutlandFrost.CaveShape(b, mouth);
            float left = 0f, right = 0f, top = 0f;
            foreach (Vector3 p in mouth) { left = Mathf.Min(left, p.x); right = Mathf.Max(right, p.x); top = Mathf.Max(top, p.y); }
            Assert.That(right - left, Is.GreaterThan(3f), "wide enough to walk in");
            Assert.That(top, Is.GreaterThan(2.3f), "high enough to walk in");
            Assert.That(b.VertexCount, Is.LessThan(6000));
        }

        [Test]
        public void TheWildsBlockOfASaveOnlyGrew()
        {
            foreach (string name in new[] { "Found", "RewardPaid", "Done", "Pieces", "AllDone", "Camps", "FrostFound", "FrostTaken" })
                Assert.That(typeof(WildsSave).GetField(name), Is.Not.Null, "WildsSave." + name);
            WildsSave old = new WildsSave();
            Assert.That(old.Done, Is.Not.Null);
            Assert.That(old.Camps.Count + old.FrostFound.Count + old.FrostTaken.Count + old.Pieces, Is.EqualTo(0));
        }
    }
}
