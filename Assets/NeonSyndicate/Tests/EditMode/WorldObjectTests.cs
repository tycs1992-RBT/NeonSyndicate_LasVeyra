using System.Collections.Generic;
using System.Diagnostics;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>Where the things of the open world stand, measured on the real map: free ground, distances, links, and that everything high up can be reached.</summary>
    public sealed class WorldObjectTests
    {
        private static WorldObjectPlan _plan;
        private static List<WildsLayout.Reserved> _named;
        private static RectF _stair;
        private static long _ms;

        private static WorldObjectAsk Ask
        {
            get
            {
                CityLayout city = LookKeepsWorld.City;
                if (_named == null)
                {
                    _named = new List<WildsLayout.Reserved>();
                    List<QuestFile> files = new List<QuestFile>();
                    foreach (KeyValuePair<string, QuestFile> f in QuestTestData.Load<QuestFile>("Quests", new List<string>(), new QuestJsonTrace())) files.Add(f.Value);
                    WorldObjectPlanner.QuestPoints(city, files, _named);
                    foreach (VenueBinding04C v in InhabitedCityBindings04C.Select(city, InhabitedCityBindings04CTests.ReadCatalog()))
                        if (v.Building != null && v.Definition.Id == VenueIds04E.Pressure)
                            _stair = new UnderheartFrame(v.Origin.x, v.Origin.z, v.Yaw).RectToWorld(VenueIds04E.StairX0, VenueIds04E.StairZ0, VenueIds04E.StairX1, VenueIds04E.StairZ1);
                }
                return new WorldObjectAsk { City = city, Wilds = LookKeepsWorld.Wilds, Reserved = PlaceTests.Kept, Named = _named, Places = PlaceTests.Plan, Stair = _stair };
            }
        }

        internal static WorldObjectPlan Plan
        {
            get
            {
                if (_plan != null) return _plan;
                WorldObjectAsk ask = Ask;
                Stopwatch w = Stopwatch.StartNew();
                _plan = WorldObjectPlanner.Plan(ask);
                _ms = w.ElapsedMilliseconds;
                return _plan;
            }
        }

        private static ObjSpot Find(int id)
        {
            foreach (ObjPlace p in Plan.All) if (p.Spot.Id == id) return p.Spot;
            Assert.Fail("Nothing has the number " + id);
            return new ObjSpot();
        }

        private static string Say(ObjSpot s) { return WorldObjectTable.Name(s.Kind) + " " + s.Id + " at " + s.At; }

        // ------------------------------------------------------------------ the plan

        [Test]
        public void TheMapIsFull()
        {
            WorldObjectPlan plan = Plan;
            Stopwatch w = Stopwatch.StartNew();
            WorldObjectPlanner.Plan(Ask);
            System.Console.WriteLine("planned in " + _ms + " ms, again in " + w.ElapsedMilliseconds + " ms, " + _named.Count + " quest points, stair " + _stair.Center(0f));
            System.Console.WriteLine(WorldObjectPlanner.Describe(plan));
            int[] n = new int[WorldObjectTable.Kinds];
            foreach (ObjPlace p in plan.All) n[(int)p.Spot.Kind]++;
            for (int k = 0; k < n.Length; k++) Assert.That(n[k], Is.GreaterThanOrEqualTo(Mathf.FloorToInt(WorldObjectPlanner.Wants[k] * 0.85f)), WorldObjectTable.Name((ObjKind)k));
            Assert.That(plan.All.Count, Is.GreaterThan(500));
            Assert.That(n[(int)ObjKind.Stele], Is.EqualTo(SteleText.Count), "every text can be read");
            Find(WorldObjectPlanner.Deepcoil);
            int[] family = new int[4];
            foreach (ObjPlace p in plan.All) if (p.Spot.Kind == ObjKind.Node) family[(int)p.Spot.Family]++;
            System.Console.WriteLine("crystal nodes: Ember " + family[0] + ", Storm " + family[1] + ", Void " + family[2] + ", Glass " + family[3]);
            foreach (int f in family) Assert.That(f, Is.InRange(15, 28), "every crystal grows somewhere");
        }

        [Test]
        public void TheSameCityGivesTheSameThings()
        {
            WorldObjectPlan again = WorldObjectPlanner.Plan(Ask);
            Assert.That(again.All.Count, Is.EqualTo(Plan.All.Count));
            for (int i = 0; i < again.All.Count; i++)
            {
                Assert.That(again.All[i].Spot.Id, Is.EqualTo(Plan.All[i].Spot.Id));
                Assert.That(again.All[i].Spot.At, Is.EqualTo(Plan.All[i].Spot.At));
                Assert.That(again.All[i].Spot.Yaw, Is.EqualTo(Plan.All[i].Spot.Yaw));
            }
        }

        [Test]
        public void EveryNumberSaysWhatItIsAndLeadsSomewhere()
        {
            HashSet<int> ids = new HashSet<int>();
            Dictionary<int, int> held = new Dictionary<int, int>();
            foreach (ObjPlace p in Plan.All)
            {
                ObjSpot s = p.Spot;
                Assert.That(ids.Add(s.Id), Is.True, "twice: " + Say(s));
                Assert.That(s.Id, Is.InRange(1, WorldObjectTable.WorldIds - 1));
                Assert.That(WorldObjectPlanner.KindOf(s.Id), Is.EqualTo(s.Kind), Say(s));
                WarFamily own;
                if (WorldObjectTable.FamilyOf(s.Kind, out own)) Assert.That(s.Family, Is.EqualTo(own), Say(s));
                Assert.That(MathUtil.IsFinite(s.At) && s.Yaw >= 0f && s.Yaw < 360f, Is.True, Say(s));
                if (s.Link >= 0 && WorldObjectTable.Holds(s.Kind)) held[s.Link] = s.Id;
            }
            foreach (ObjPlace p in Plan.All)
            {
                ObjSpot s = p.Spot;
                if (s.Link >= 0) Assert.That(ids.Contains(s.Link), Is.True, "leads nowhere: " + Say(s));
                if (s.Kind == ObjKind.EchoChest) Assert.That(held.ContainsKey(s.Id), Is.True, "nothing holds " + Say(s));
                if (s.Kind == ObjKind.DeadLift || s.Kind == ObjKind.PullSlab || s.Kind == ObjKind.Prism || s.Kind == ObjKind.HollowBoulder) Assert.That(s.Link, Is.GreaterThan(0), Say(s));
                if (p.Veil) Assert.That(s.Kind == ObjKind.LightCage || s.Kind == ObjKind.EchoChest, Is.True, Say(s));
            }
            int row = 0;
            for (int k = 0; k < WorldObjectTable.Kinds; k++)
            {
                Assert.That(WorldObjectPlanner.FirstOf((ObjKind)k), Is.EqualTo(row + 1), "the rows of numbers lie end to end");
                Assert.That(WorldObjectPlanner.Wants[k], Is.LessThanOrEqualTo(WorldObjectPlanner.RoomFor((ObjKind)k)));
                row += WorldObjectPlanner.RoomFor((ObjKind)k);
            }
            Assert.That(row, Is.EqualTo(WorldObjectTable.WorldIds - 1));
        }

        [Test]
        public void ARiteStoneStandsInTheLandOfEachCrystal()
        {
            Assert.That(Plan.Stones.Count, Is.EqualTo(4));
            Vector3 home = LookKeepsWorld.City.RealmCourt04OB;
            float nearest = float.MaxValue;
            for (int i = 0; i < 4; i++)
            {
                RiteStoneSpot s = Plan.Stones[i];
                Assert.That((int)s.Family, Is.EqualTo(i), "one for each crystal");
                Assert.That(WildsLayout.InWilds(s.At.x, s.At.z), Is.True, s.Family + " stands in the lands");
                float far = MathUtil.FlatDistance(s.At, home);
                nearest = Mathf.Min(nearest, far);
                System.Console.WriteLine("rite stone " + s.Family + " at " + s.At + " yaw " + s.Yaw + ", " + far + " m from home, land " + WorldObjectPlanner.Lands[WorldObjectPlanner.LandOf(s.At)]);
                for (int k = 0; k < i; k++) Assert.That(MathUtil.FlatDistance(s.At, Plan.Stones[k].At), Is.GreaterThan(250f), "not two at one place");
                foreach (ObjPlace p in Plan.All) Assert.That(MathUtil.FlatDistance(p.Spot.At, s.At), Is.GreaterThan(WorldObjectPlanner.StoneFoot + 2f), "too near: " + Say(p.Spot));
                foreach (WildSite w in LookKeepsWorld.Wilds.Sites) Assert.That(MathUtil.FlatDistance(w.Center, s.At), Is.GreaterThan(60f), "a named place");
                foreach (WildsLayout.Reserved q in _named) Assert.That(MathUtil.FlatDistance(q.Point, s.At), Is.GreaterThan(24f), "a quest point");
            }
            Assert.That(nearest, Is.LessThan(900f), "the lands begin 850 m from the middle: the nearest one is a minute's ride away");
        }

        // ------------------------------------------------------------------ the rule of standing

        [Test]
        public void NothingStandsWhereSomethingIs()
        {
            CityLayout city = LookKeepsWorld.City;
            foreach (ObjPlace p in Plan.All)
            {
                ObjSpot s = p.Spot;
                foreach (LootChestSite c in LookKeepsWorld.Chests) Assert.That(MathUtil.FlatDistance(c.Pos, s.At), Is.GreaterThan(27f), Say(s) + " by a chest");
                foreach (WildsLayout.Reserved q in Ask.Named) Assert.That(MathUtil.FlatDistance(q.Point, s.At), Is.GreaterThan(27f), Say(s) + " by a quest point");
                foreach (Poi q in city.Pois) Assert.That(MathUtil.FlatDistance(q.Position, s.At), Is.GreaterThan(27f), Say(s) + " by " + q.Name);
                foreach (Vector3 k in PlacePlanner.Keeps) Assert.That(MathUtil.FlatDistance(k, s.At), Is.GreaterThan(PlacePlanner.KeepEdge), Say(s) + " in a keep");
                foreach (WildSite q in LookKeepsWorld.Wilds.Sites) Assert.That(MathUtil.FlatDistance(q.Center, s.At), Is.GreaterThan(80f), Say(s) + " in " + q.Name);
                foreach (Vector3 q in LookKeepsWorld.Territories) Assert.That(MathUtil.FlatDistance(q, s.At), Is.GreaterThan(85f), Say(s) + " in a territory");
                foreach (Vector3 q in LookKeepsWorld.Courts) Assert.That(MathUtil.FlatDistance(q, s.At), Is.GreaterThan(90f), Say(s) + " in a court");
                Assert.That(MathUtil.FlatDistance(city.RealmCourt04OB, s.At), Is.GreaterThan(90f), Say(s) + " at home");
                Assert.That(MathUtil.FlatDistance(Vector3.zero, s.At), Is.GreaterThan(60f), Say(s) + " in the Proving Ring");
                for (int i = 0; i < PlacePlanner.Count; i++) Assert.That(PlacePlanner.Outside(PlaceTests.Plan.Sites[i], s.At), Is.GreaterThan(5f), Say(s) + " in " + PlacePlanner.Names[i]);
                if (s.At.y < -1f) continue;
                Assert.That(city.IsInsideBuilding(s.At, 0.5f), Is.False, Say(s) + " in a house");
                foreach (RoadEdge e in city.Edges)
                    Assert.That(CityLayout.SegmentDistance04OC(s.At, city.Nodes[e.A].Pos, city.Nodes[e.B].Pos), Is.GreaterThan(e.Width * 0.5f + 0.8f), Say(s) + " on " + e.Name);
            }
        }

        [Test]
        public void NothingStandsUnderAGiantCrystal()
        {
            // They choose their ground later and may move up to 80 m from their wish.
            List<WildsLayout.Reserved> kept = WorldObjectPlanner.GiantsKeep(PlaceTests.Kept);
            Vector3[] giants = WorldObjectPlanner.Giants(LookKeepsWorld.City, LookKeepsWorld.Wilds, kept);
            Assert.That(giants.Length, Is.EqualTo(LandmarkRules.Count));
            kept.AddRange(Plan.Feet);
            WorldObjectPlanner.PlaceGround(PlaceTests.Plan, 4f, kept);
            Vector3[] told = WorldObjectPlanner.Giants(LookKeepsWorld.City, LookKeepsWorld.Wilds, kept);
            for (int i = 0; i < giants.Length; i++) Assert.That(told[i], Is.EqualTo(giants[i]), LandmarkRules.Get(i).Name + " moves when it is told of the things");
            for (int i = 0; i < giants.Length; i++)
            {
                LandmarkSpec l = LandmarkRules.Get(i);
                foreach (WildsLayout.Reserved r in Plan.Feet) Assert.That(MathUtil.FlatDistance(r.Point, giants[i]), Is.GreaterThan(r.Radius + l.Room + 15f), l.Name);
                foreach (PlaceSite s in PlaceTests.Plan.Sites) Assert.That(PlacePlanner.Outside(s, giants[i]), Is.GreaterThan(l.Room + 40f), l.Name + " and " + s.Name);
            }
        }

        [Test]
        public void LaterPlannersStillFindTheirGround()
        {
            CityLayout city = LookKeepsWorld.City;
            WildsPlan wilds = LookKeepsWorld.Wilds;
            List<WildsLayout.Reserved> mine = new List<WildsLayout.Reserved>(Plan.Feet), both = new List<WildsLayout.Reserved>(PlaceTests.Kept);
            WorldObjectPlanner.PlaceGround(PlaceTests.Plan, 4f, mine);
            both.AddRange(mine);
            OutlandPlan before = OutlandPlanner.Plan(city, wilds, PlaceTests.Kept), after = OutlandPlanner.Plan(city, wilds, both);
            Assert.That(after.Spots.Count, Is.EqualTo(before.Spots.Count));
            Assert.That(after.Camps.Count, Is.EqualTo(before.Camps.Count));
            Assert.That(after.Frost.Count, Is.EqualTo(before.Frost.Count));
            for (int i = 0; i < after.Camps.Count; i++) Assert.That(after.Camps[i].At, Is.EqualTo(before.Camps[i].At), before.Camps[i].Name + " moved");
            for (int i = 0; i < after.Frost.Count; i++) Assert.That(after.Frost[i].At, Is.EqualTo(before.Frost[i].At), before.Frost[i].Name + " moved");
            Assert.That(LookRoadPlan.Plan(city, wilds, both).Count, Is.EqualTo(LookRoadPlan.Plan(city, wilds, PlaceTests.Kept).Count), "stops at the roads");
            AvenuePlan bare = AvenueRules.Plan(city, wilds, new List<WildsLayout.Reserved>()), full = AvenueRules.Plan(city, wilds, mine);
            System.Console.WriteLine("avenue scenes " + bare.Scenes.Count + " without the things, " + full.Scenes.Count + " with them; points with something near " + bare.Covered + " and " + full.Covered + " of " + full.Points);
            Assert.That(full.Covered, Is.GreaterThanOrEqualTo(bare.Covered - full.Points / 100), "the avenues stay full");
            foreach (AvenueScene a in full.Scenes)
                foreach (WildsLayout.Reserved r in Plan.Feet) Assert.That(MathUtil.FlatDistance(a.At, r.Point), Is.GreaterThan(r.Radius), a.Kind + " at " + a.At);
        }

        [Test]
        public void NoTwoOfAKindStandTogether()
        {
            List<ObjPlace> all = Plan.All;
            for (int i = 0; i < all.Count; i++)
                for (int k = i + 1; k < all.Count; k++)
                    if (all[i].Spot.Kind == all[k].Spot.Kind) Assert.That(MathUtil.FlatDistance(all[i].Spot.At, all[k].Spot.At), Is.GreaterThanOrEqualTo(WorldObjectPlanner.KindGap - 0.01f), Say(all[i].Spot) + " and " + Say(all[k].Spot));
        }

        [Test]
        public void OnlyOpenScatterMakesRoom()
        {
            WildsPlan wilds = LookKeepsWorld.Wilds;
            int carved, open = 0;
            Stopwatch w = Stopwatch.StartNew();
            WildsPlan made = WorldObjectPlanner.Carve(wilds, Plan, out carved);
            System.Console.WriteLine(carved + " pieces of open scatter make room in " + w.ElapsedMilliseconds + " ms");
            Assert.That(made.Pieces.Count, Is.EqualTo(wilds.Pieces.Count));
            Assert.That(made.Sites.Count, Is.EqualTo(wilds.Sites.Count));
            for (int i = 0; i < made.Pieces.Count; i++)
            {
                WildPiece a = wilds.Pieces[i], b = made.Pieces[i];
                Assert.That(b.Position, Is.EqualTo(a.Position));
                if (a.Kind == b.Kind) continue;
                open++;
                Assert.That(b.Kind, Is.EqualTo(PlacePlanner.Nothing));
                Assert.That(a.Site, Is.LessThan(0), "a named place keeps every stone");
                Assert.That(Mathf.Max(a.Size.x, a.Size.z), Is.LessThanOrEqualTo(4f), "no landform goes");
            }
            Assert.That(open, Is.EqualTo(carved));
            Assert.That(carved, Is.LessThan(wilds.Pieces.Count / 12));
        }

        // ------------------------------------------------------------------ high up

        /// <summary>The slab a point lies on, true when there is one at this height.</summary>
        private static bool OnSlab(Vector3 p, float edge = 0.06f)
        {
            foreach (ObjRock r in Plan.Rocks)
            {
                if (r.Kind != ObjRockKind.Slab || Mathf.Abs(p.y - r.At.y) > 0.07f) continue;
                Vector3 l = PlacePlanner.ToLocal(r.At, r.Yaw, p);
                if (Mathf.Abs(l.x) <= WorldObjectRock.SlabHalf + edge && Mathf.Abs(l.z) <= WorldObjectRock.SlabHalf + edge) return true;
            }
            return false;
        }

        [Test]
        public void EveryWayUpAndAcrossEndsOnStone()
        {
            foreach (ObjPlace p in Plan.All)
            {
                ObjSpot s = p.Spot;
                switch (s.Kind)
                {
                    case ObjKind.DeadLift:
                        float top = Find(s.Link).At.y;
                        Assert.That(top - s.At.y, Is.InRange(11f, 17f), Say(s));
                        Assert.That(OnSlab(new Vector3(0f, top, 0f) + MathUtil.Flat(PlacePlanner.ToWorld(s.At, s.Yaw, new Vector3(0f, 0f, -2.4f)))), Is.True, "the lift ends beside its tower: " + Say(s));
                        break;
                    case ObjKind.MirrorStair:
                        Assert.That(OnSlab(PlacePlanner.ToWorld(s.At, s.Yaw, new Vector3(11.75f, WorldObjectTable.StairHigh, 0.72f))), Is.True, Say(s));
                        break;
                    case ObjKind.AnchorRing:
                        Assert.That(OnSlab(PlacePlanner.ToWorld(s.At, s.Yaw, new Vector3(0f, 2f, -1.5f))), Is.True, "he lands behind the edge: " + Say(s));
                        Assert.That(OnSlab(PlacePlanner.ToWorld(s.At, s.Yaw, new Vector3(0f, 2f, 0.2f))), Is.False, "it hangs outside: " + Say(s));
                        break;
                    case ObjKind.BridgeSeed:
                        Assert.That(OnSlab(PlacePlanner.ToWorld(s.At, s.Yaw, new Vector3(0f, 0f, -0.4f))), Is.True, Say(s));
                        Assert.That(OnSlab(PlacePlanner.ToWorld(s.At, s.Yaw, new Vector3(0f, 0f, 6f))), Is.False, "a gap to cross: " + Say(s));
                        Assert.That(OnSlab(PlacePlanner.ToWorld(s.At, s.Yaw, new Vector3(0f, 0f, WorldObjectTable.BridgeLong - 0.5f))), Is.True, "the bridge reaches: " + Say(s));
                        break;
                    case ObjKind.PullSlab:
                        ObjSpot to = Find(s.Link);
                        Vector3 link = PlacePlanner.ToLocal(s.At, s.Yaw, to.At);
                        float far = link.z - 5f;
                        Assert.That(Mathf.Abs(link.x) < 0.05f && Mathf.Abs(link.y) < 0.05f && far >= 11.9f && far <= 18.1f, Is.True, "it comes along its rail: " + Say(s) + " " + link);
                        Assert.That(OnSlab(PlacePlanner.ToWorld(s.At, s.Yaw, new Vector3(0f, 0f, -2.75f))), Is.True, "one bank: " + Say(s));
                        Assert.That(OnSlab(PlacePlanner.ToWorld(s.At, s.Yaw, new Vector3(0f, 0f, far + 2.75f))), Is.True, "the other bank: " + Say(s));
                        Assert.That(OnSlab(PlacePlanner.ToWorld(s.At, s.Yaw, new Vector3(0f, 0f, far * 0.5f))), Is.False, "a gap between them: " + Say(s));
                        Assert.That(OnSlab(to.At), Is.True, Say(to));
                        break;
                    case ObjKind.Keystone:
                        Assert.That(OnSlab(PlacePlanner.ToWorld(s.At, s.Yaw, new Vector3(0f, WorldObjectTable.RampHigh, -5.1f))), Is.True, Say(s));
                        break;
                }
            }
        }

        [Test]
        public void WhatStandsHighStandsOnATower()
        {
            CityLayout city = LookKeepsWorld.City;
            int high = 0, rooms = 0, towers = 0;
            foreach (ObjPlace p in Plan.All)
            {
                ObjSpot s = p.Spot;
                if (s.At.y < -1f) { Assert.That(s.At.y, Is.EqualTo(-CityLayout.CanalDepth).Within(0.01f), Say(s)); Assert.That(p.Wild, Is.False); continue; }
                float ground = WildsLayout.InWilds(s.At.x, s.At.z) ? LookRoadPlan.GroundAt(city, LookKeepsWorld.Wilds, s.At) : 0f;
                if (s.At.y - ground < 1.2f) continue;
                high++;
                Assert.That(p.Wild, Is.False, Say(s));
                if (s.Kind != ObjKind.AnchorRing && s.Kind != ObjKind.PullSlab) Assert.That(OnSlab(s.At), Is.True, "in the air: " + Say(s));
            }
            foreach (ObjRock r in Plan.Rocks)
            {
                if (r.Kind == ObjRockKind.Room) rooms++;
                if (r.Kind != ObjRockKind.Tower) continue;
                towers++;
                Assert.That(r.High, Is.InRange(5f, 18.5f));
                float lo = float.MaxValue, hi = float.MinValue;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 q = r.At + MathUtil.DirFromYaw(i * 45f) * 6f;
                    float y = WildsLayout.InWilds(q.x, q.z) ? LookRoadPlan.GroundAt(city, LookKeepsWorld.Wilds, q) : 0f;
                    lo = Mathf.Min(lo, y);
                    hi = Mathf.Max(hi, y);
                }
                Assert.That(r.At.y, Is.LessThan(lo), "a tower grows out of the ground at " + r.At);
                Assert.That(hi - r.At.y, Is.LessThan(2.8f), "a tower is not buried at " + r.At);
            }
            System.Console.WriteLine(high + " things stand on " + towers + " towers, " + rooms + " stone rooms");
            Assert.That(rooms, Is.EqualTo(79));
        }

        [Test]
        public void ARoomHoldsWhatIsInItAndNothingElseStandsInTheWay()
        {
            List<ObjPlace> all = Plan.All;
            foreach (ObjRock r in Plan.Rocks)
            {
                if (r.Kind != ObjRockKind.Room) continue;
                int inside = 0;
                foreach (ObjPlace p in all)
                {
                    Vector3 l = PlacePlanner.ToLocal(r.At, r.Yaw, p.Spot.At);
                    if (Mathf.Abs(l.x) > 6f || l.z > 6f || l.z < -9f) continue;
                    if (p.Spot.At == r.At) continue;
                    inside++;
                    Assert.That(l.z, Is.InRange(-WorldObjectRock.RoomDeep, -3.5f), Say(p.Spot));
                    Assert.That(Mathf.Abs(l.x), Is.LessThan(0.1f), Say(p.Spot));
                }
                Assert.That(inside, Is.EqualTo(1), "one thing behind the door at " + r.At);
            }
            foreach (Bounds b in WorldObjectRock.RoomBoxes())
            {
                // The boxes leave the inside free, 4.6 wide, 4.4 high, open to the front.
                foreach (Vector3 free in new[] { new Vector3(0f, 1f, -2.5f), new Vector3(2.2f, 4.3f, -4.5f), new Vector3(-2.2f, 0.2f, -0.2f) })
                    Assert.That(free.x > b.min.x && free.x < b.max.x && free.y > b.min.y && free.y < b.max.y && free.z > b.min.z && free.z < b.max.z, Is.False, "a wall at " + free);
                Assert.That(b.max.z, Is.LessThanOrEqualTo(0.01f), "the door stands before the walls");
            }
        }

        [Test]
        public void EveryBeamCanReachItsLock()
        {
            int beams = 0;
            foreach (ObjPlace p in Plan.All)
            {
                if (p.Spot.Kind != ObjKind.Prism) continue;
                beams++;
                ObjSpot to = Find(p.Spot.Link);
                Assert.That(to.Kind, Is.EqualTo(ObjKind.BeamLock));
                int turns = WorldObjectTable.Turns(p.Spot, to.At);
                Assert.That(turns, Is.InRange(1, 4), Say(p.Spot));
                float off = Mathf.DeltaAngle(p.Spot.Yaw - 45f * turns, MathUtil.YawOf(MathUtil.Flat(to.At - p.Spot.At)));
                Assert.That(Mathf.Abs(off), Is.LessThan(2f), "the beam meets the eye: " + Say(p.Spot));
                Assert.That(Vector3.Dot(MathUtil.DirFromYaw(to.Yaw), MathUtil.Flat(p.Spot.At - to.At).normalized), Is.GreaterThan(0.7f), "it shines on its face: " + Say(p.Spot));
                Assert.That(Mathf.Abs(p.Spot.At.y - to.At.y), Is.LessThan(1f));
            }
            Assert.That(beams, Is.GreaterThan(9));
        }

        // ------------------------------------------------------------------ the texts

        [Test]
        public void TheSteles()
        {
            HashSet<string> seen = new HashSet<string>();
            for (int i = 0; i < SteleText.Count; i++)
            {
                string title = SteleText.Title(i), text = SteleText.Text(i);
                Assert.That(seen.Add(title) && seen.Add(text), Is.True);
                Assert.That(text.Split(' ').Length, Is.InRange(6, 40), title);
                foreach (char c in title + text) Assert.That((int)c, Is.InRange(32, 126), title);
                Assert.That(SteleText.Of(Find(WorldObjectPlanner.FirstOf(ObjKind.Stele) + i)), Is.EqualTo(i));
            }
            Assert.That(SteleText.Of(new ObjSpot { Kind = ObjKind.Stele, Family = WarFamily.Glass, Id = 2003 }), Is.EqualTo(4), "a stele in the Choir speaks of Glass");
            Assert.That(SteleText.Read(0), Is.EqualTo(0));
            Assert.That(SteleText.Read((1 << SteleText.Count) - 1), Is.EqualTo(SteleText.Count));
        }

        // ------------------------------------------------------------------ the table

        [Test]
        public void EveryNumberHasItsOwnBit()
        {
            HashSet<int> bits = new HashSet<int>();
            for (int id = 1; id < WorldObjectTable.WorldIds; id++) { Assert.That(WorldObjectTable.Bit(id), Is.EqualTo(id)); bits.Add(id); }
            for (int place = 0; place < PlacePlanner.Count; place++)
                for (int n = 1; n < WorldObjectTable.PlaceIds; n++)
                {
                    int bit = WorldObjectTable.Bit((place + 1) * 1000 + n);
                    Assert.That(bit, Is.EqualTo(640 + place * 64 + n), "saves are read with this");
                    Assert.That(bits.Add(bit), Is.True);
                    Assert.That(bit, Is.LessThan(WorldObjectTable.Bits));
                }
            foreach (int id in new[] { 0, -3, 640, 999, 1000, 1064, 7001 }) Assert.That(WorldObjectTable.Bit(id), Is.EqualTo(-1), id.ToString());
            int[] words = new int[WorldObjectTable.Bits / 32];
            Assert.That(WorldObjectTable.Write(words, 1023, true), Is.True);
            Assert.That(WorldObjectTable.Read(words, 1023), Is.True);
            Assert.That(WorldObjectTable.Write(words, 1023, true), Is.False, "nothing changed");
            Assert.That(WorldObjectTable.Write(words, 1024, true), Is.False);
            Assert.That(WorldObjectTable.Read(null, 5), Is.False);
        }

        [Test]
        public void TheWheelAndWhatOpensWhat()
        {
            Assert.That(WorldObjectTable.Better(WarFamily.Glass), Is.EqualTo(WarFamily.Ember));
            Assert.That(WorldObjectTable.Better(WarFamily.Storm), Is.EqualTo(WarFamily.Glass));
            Assert.That(WorldObjectTable.Better(WarFamily.Void), Is.EqualTo(WarFamily.Storm));
            Assert.That(WorldObjectTable.Better(WarFamily.Ember), Is.EqualTo(WarFamily.Void));
            for (int k = 0; k < WorldObjectTable.Kinds; k++)
            {
                WarFamily f, own;
                bool needs = WorldObjectTable.Needs(new ObjSpot { Kind = (ObjKind)k, Family = WarFamily.Storm }, out f);
                if (WorldObjectTable.FamilyOf((ObjKind)k, out own)) Assert.That(needs && f == own, Is.True);
                Assert.That(needs, Is.EqualTo(!WorldObjectTable.AnyHit((ObjKind)k) && !WorldObjectTable.ByHand((ObjKind)k)), ((ObjKind)k).ToString());
                Assert.That(WorldObjectTable.Name((ObjKind)k), Is.Not.Empty);
            }
            WarFamily opens;
            WorldObjectTable.Needs(new ObjSpot { Kind = ObjKind.WheelLock, Family = WarFamily.Storm }, out opens);
            Assert.That(opens, Is.EqualTo(WarFamily.Glass), "a wheel lock wants what beats it");
        }

        [Test]
        public void WhatItPays()
        {
            int gear = 0, chests = 0;
            foreach (ObjPlace p in Plan.All)
            {
                int id = p.Spot.Id;
                ObjPay a = WorldObjectTable.Pays(p.Spot.Kind, id, false, false), b = WorldObjectTable.Pays(p.Spot.Kind, id, false, false);
                Assert.That(a.Crystals == b.Crystals && a.Coins == b.Coins && a.Chunks == b.Chunks && a.Gear == b.Gear, Is.True);
                switch (p.Spot.Kind)
                {
                    case ObjKind.Node: Assert.That(a.Crystals, Is.InRange(4, 6)); Assert.That(WorldObjectTable.Pays(ObjKind.Node, id, true, false).Crystals, Is.EqualTo(8)); break;
                    case ObjKind.Breakable: Assert.That(a.Crystals >= 1 && a.Crystals <= 3 || a.Coins >= 40 && a.Coins <= 120, Is.True); break;
                    case ObjKind.WaxSeal: Assert.That(a.Chunks, Is.EqualTo(1)); break;
                    case ObjKind.EchoChest:
                        chests++;
                        if (a.Gear) gear++;
                        Assert.That(a.Gear || a.Crystals == 10, Is.True);
                        Assert.That(WorldObjectTable.Pays(ObjKind.EchoChest, id, false, true).Crystals, Is.EqualTo(6));
                        break;
                }
            }
            Assert.That(gear, Is.InRange(chests / 3, chests * 4 / 5), "a good part of the chests holds a piece of gear");
        }

        [Test]
        public void ReachPostsAndLessons()
        {
            ObjSpot s = new ObjSpot { Kind = ObjKind.GlassDoor, At = new Vector3(100f, 2f, 50f), Yaw = 90f };
            Vector3 size = new Vector3(4f, 6f, 1f);
            Assert.That(WorldObjectTable.Gap(s, size, new Vector3(100f, 3f, 51.9f)), Is.EqualTo(0f).Within(0.001f), "the wide side runs along z when it looks to +x");
            Assert.That(WorldObjectTable.Gap(s, size, new Vector3(103.5f, 3f, 50f)), Is.EqualTo(3f).Within(0.001f));
            Assert.That(WorldObjectTable.Meets(s, size, new Vector3(110f, 3f, 50f), new Vector3(90f, 3f, 50f), 0.5f), Is.InRange(0.4f, 0.52f));
            Assert.That(WorldObjectTable.Meets(s, size, new Vector3(110f, 3f, 60f), new Vector3(90f, 3f, 60f), 0.5f), Is.LessThan(0f));
            ObjSpot posts = new ObjSpot { Kind = ObjKind.ChainPosts, At = Vector3.zero, Yaw = 0f };
            Assert.That(WorldObjectTable.PostsHit(posts, new Vector3(-2.2f, 1f, 1f), 1.2f, 0), Is.EqualTo(1));
            Assert.That(WorldObjectTable.PostsHit(posts, new Vector3(0f, 1f, 1f), 1.2f, 1), Is.EqualTo(2));
            Assert.That(WorldObjectTable.PostsHit(posts, new Vector3(0f, 1f, 0f), 3f, 0), Is.EqualTo(7), "one wide strike lights all three");
            Assert.That(WorldObjectTable.PostsHit(posts, new Vector3(0f, 1f, 6f), 1.2f, 0), Is.EqualTo(0));
            int taught = 0;
            for (int i = 0; i < 5; i++) taught = WorldObjectTable.Teach(taught, WarFamily.Void);
            Assert.That(WorldObjectTable.Taught(taught, WarFamily.Void), Is.EqualTo(3));
            Assert.That(WorldObjectTable.Taught(taught, WarFamily.Glass), Is.EqualTo(0));
            ObjSpot prism = new ObjSpot { Kind = ObjKind.Prism, At = Vector3.zero, Yaw = 90f };
            Assert.That(WorldObjectTable.Turns(prism, new Vector3(0f, 0f, 10f)), Is.EqualTo(2), "two strikes to its left");
            Assert.That(WorldObjectTable.Turns(prism, new Vector3(10f, 0f, 0f)), Is.EqualTo(0));
        }
    }
}
