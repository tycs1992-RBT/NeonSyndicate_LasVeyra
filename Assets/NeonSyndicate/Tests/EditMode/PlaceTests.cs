using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The six hidden places on the real map data of the default city: all six find free ground, they keep clear of
    /// everything that exists or is planned after them, nothing of the wilds moves, and the rules of the storm, the beats
    /// and the saved bits hold.
    /// </summary>
    public sealed class PlaceTests
    {
        private static List<WildsLayout.Reserved> _kept;
        private static PlacePlan _plan;

        /// <summary>The same reserved list the game makes: forts, courts, territories and chests.</summary>
        internal static List<WildsLayout.Reserved> Kept
        {
            get
            {
                if (_kept != null) return _kept;
                _kept = new List<WildsLayout.Reserved>();
                foreach (Vector3 p in new[] { LookKeepsWorld.Hearthspire, LookKeepsWorld.Galehook, LookKeepsWorld.Sunscar }) _kept.Add(new WildsLayout.Reserved(p, 120f));
                foreach (Vector3 p in LookKeepsWorld.Courts) _kept.Add(new WildsLayout.Reserved(p, 90f));
                foreach (Vector3 p in LookKeepsWorld.Territories) _kept.Add(new WildsLayout.Reserved(p, 85f));
                foreach (LootChestSite s in LookKeepsWorld.Chests) _kept.Add(new WildsLayout.Reserved(s.Pos, 7f));
                return _kept;
            }
        }

        internal static PlacePlan Plan { get { return _plan ?? (_plan = PlacePlanner.Plan(LookKeepsWorld.City, LookKeepsWorld.Wilds, Kept)); } }

        // ------------------------------------------------------------------ the six spots

        [Test]
        public void AllSixPlacesFindTheirGround()
        {
            System.Console.WriteLine(PlacePlanner.Describe(Plan, LookKeepsWorld.Wilds, Kept));
            Assert.That(Plan.Found, Is.EqualTo(PlacePlanner.Count));
            for (int i = 0; i < PlacePlanner.Count; i++)
            {
                PlaceSite s = Plan.Sites[i];
                Assert.That((int)s.Id, Is.EqualTo(i));
                Assert.That(s.Name, Is.EqualTo(PlacePlanner.Names[i]));
                Assert.That(Plan.Notes[i], Is.EqualTo("the wished spot"), s.Name + ": the wish table holds the spot that is free, so the search costs nothing at the start of the game");
            }
            Assert.That(Plan.Sites[1].Origin.y, Is.EqualTo(PlacePlanner.ChoirHeight));
            Assert.That(Plan.Sites[1].Origin.z, Is.EqualTo(CityLayout.CanalZ), "the Choir hangs over the middle of the canal");
            Assert.That(Plan.Sites[1].Yaw, Is.EqualTo(90f), "and runs along it");
        }

        [Test]
        public void ThePlacesKeepAwayFromEverythingNamed()
        {
            List<Vector3> wild = new List<Vector3>();
            foreach (WildSite w in LookKeepsWorld.Wilds.Sites) wild.Add(w.Center);
            Assert.That(wild.Count, Is.EqualTo(17));
            foreach (PlaceSite s in Plan.Sites)
            {
                foreach (Vector3 w in wild) Assert.That(PlacePlanner.Nearest(s, w), Is.GreaterThanOrEqualTo(150f), s.Name + " and the wild place at " + w);
                foreach (Vector3 k in PlacePlanner.Keeps) Assert.That(PlacePlanner.Nearest(s, k), Is.GreaterThanOrEqualTo(150f), s.Name + " and the keep at " + k);
                foreach (PlaceSite o in Plan.Sites) if (o != s) Assert.That(MathUtil.FlatDistance(o.Origin, s.Origin), Is.GreaterThan(PlacePlanner.Between - 1f), s.Name + " and " + o.Name);
                if (s.Id == PlaceId.Choir) continue;
                foreach (WildsLayout.Reserved r in Kept) Assert.That(PlacePlanner.Outside(s, r.Point), Is.GreaterThan(r.Radius), s.Name + " stands on a fort, court, territory or chest at " + r.Point);
                Assert.That(Mathf.Max(Mathf.Abs(s.Origin.x), Mathf.Abs(s.Origin.z)), Is.LessThan(WildsLayout.Outer), s.Name);
            }
        }

        [Test]
        public void ThePlacesStandOnNothingThatIsPlannedLater()
        {
            CityLayout city = LookKeepsWorld.City;
            WildsPlan wilds = LookKeepsWorld.Wilds;
            Dictionary<string, Vector3> later = new Dictionary<string, Vector3>();
            OutlandPlan o = OutlandPlanner.Plan(city, wilds, Kept);
            foreach (OutlandCampSpot c in o.Camps) later["camp " + c.Name] = c.At;
            foreach (FrostSpot f in o.Frost) later["frost place " + f.Name] = f.At;
            foreach (OutlandSpot s in o.Spots) later["task " + s.Task.Title] = s.At;
            foreach (LookRoadStop s in LookRoadPlan.Plan(city, wilds, Kept)) later["stop " + s.Index] = s.Position;
            Assert.That(later.Count, Is.GreaterThan(35));
            for (int i = 0; i < LandmarkRules.Count; i++) later["landmark " + LandmarkRules.Get(i).Name] = LandmarkRules.Get(i).Target;
            foreach (PlaceSite s in Plan.Sites)
                foreach (KeyValuePair<string, Vector3> k in later)
                    Assert.That(PlacePlanner.Outside(s, k.Value), Is.GreaterThan(k.Key.StartsWith("landmark") ? 70f : 30f), s.Name + " and the " + k.Key + " at " + k.Value);
        }

        [Test]
        public void TheKeptPointsOfTheKeepsAreTheRealOnes()
        {
            List<Vector3> found = LookKeepsWorld.Places(CrystalWarSiegeBookTests.ReadCatalog());
            Assert.That(found.Count, Is.EqualTo(PlacePlanner.Keeps.Length));
            for (int i = 0; i < found.Count; i++) Assert.That(MathUtil.FlatDistance(found[i], PlacePlanner.Keeps[i]), Is.LessThan(1f), "keep " + i + " stands at " + found[i]);
        }

        [Test]
        public void TheSameWorldGivesTheSamePlaces()
        {
            PlacePlan again = PlacePlanner.Plan(LookKeepsWorld.City, LookKeepsWorld.Wilds, Kept);
            for (int i = 0; i < PlacePlanner.Count; i++)
            {
                Assert.That(again.Sites[i].Origin, Is.EqualTo(Plan.Sites[i].Origin));
                Assert.That(again.Sites[i].Yaw, Is.EqualTo(Plan.Sites[i].Yaw));
            }
        }

        [Test]
        public void AWishOnTakenGroundIsMovedAndSaysWhy()
        {
            Vector3 was = PlacePlanner.Wishes[0];
            try
            {
                PlacePlanner.Wishes[0] = new Vector3(-1400f, -100f, 90f);
                PlacePlan moved = PlacePlanner.Plan(LookKeepsWorld.City, LookKeepsWorld.Wilds, Kept);
                System.Console.WriteLine(PlacePlanner.Describe(moved, LookKeepsWorld.Wilds, Kept));
                Assert.That(moved.Sites[0], Is.Not.Null);
                Assert.That(moved.Notes[0], Does.StartWith("wish refused"));
                foreach (WildsLayout.Reserved r in Kept) Assert.That(PlacePlanner.Outside(moved.Sites[0], r.Point), Is.GreaterThan(r.Radius));
            }
            finally { PlacePlanner.Wishes[0] = was; }
        }

        [Test]
        public void TheFloorLiesOverTheHighestGround()
        {
            foreach (PlaceSite s in Plan.Sites)
            {
                if (s.Id == PlaceId.Choir) continue;
                bool sinks = PlacePlanner.Sinks(s.Id);
                PlaceRoom r = PlacePlanner.Rooms[(int)s.Id];
                for (float x = r.X0; x <= r.X1; x += 4f)
                    for (float z = r.Z0; z <= r.Z1; z += 4f)
                    {
                        Vector3 p = PlacePlanner.ToWorld(s.Origin, s.Yaw, new Vector3(x, 0f, z));
                        // The land of the sunk place is the desert itself: no dune may lie over it.
                        Assert.That(WildsLayout.SurfaceAt(LookKeepsWorld.Wilds, p.x, p.z), Is.LessThan(sinks ? 0.05f : s.Origin.y - 0.15f), s.Name + " at " + x + ", " + z);
                    }
            }
        }

        [Test]
        public void TheDesertOpensExactlyWhereTheTidegraveStands()
        {
            PlaceSite s = Plan.Sites[(int)PlaceId.Tide];
            Assert.That(s.Origin.y, Is.EqualTo(0f), "its sand is the sand of the desert");
            Assert.That(Mathf.Repeat(s.Yaw, 90f), Is.EqualTo(0f), "so the opening is a plain rectangle");
            Assert.That(PlacePlanner.SunkFits(LookKeepsWorld.City), Is.True, "no road and no lot lies on it");
            RectF r = PlacePlanner.Opening();
            Assert.That(Mathf.Max(Mathf.Max(-r.X0, r.X1), Mathf.Max(-r.Z0, r.Z1)), Is.LessThan(CityLayout.MapHalf - 60f));
            for (float x = -34f; x <= 34f; x += 4f)
                for (float z = -11f; z <= 152f; z += 4f)
                    Assert.That(r.Contains(PlacePlanner.ToWorld(s.Origin, s.Yaw, new Vector3(x, 0f, z))), Is.True, "the land the place brings, at " + x + ", " + z);
            foreach (Vector3 out_ in new[] { new Vector3(-35.5f, 0f, 20f), new Vector3(35.5f, 0f, 20f), new Vector3(0f, 0f, -12.5f), new Vector3(0f, 0f, 153.5f) })
                Assert.That(r.Contains(PlacePlanner.ToWorld(s.Origin, s.Yaw, out_)), Is.False, "the desert goes on at " + out_);
            foreach (WildPiece p in LookKeepsWorld.Wilds.Pieces)
                if (p.Kind == WildPieceKind.Swell) Assert.That(p.Position.x + p.Size.x < r.X0 || p.Position.x - p.Size.x > r.X1 || p.Position.z + p.Size.z < r.Z0 || p.Position.z - p.Size.z > r.Z1
                    || WildsLayout.SurfaceAt(LookKeepsWorld.Wilds, r.CenterX, r.CenterZ) < 0.05f, Is.True, "a dune over the opening at " + p.Position);
        }

        // ------------------------------------------------------------------ making room

        [Test]
        public void CarvingTakesOnlyOpenScatterAndLeavesThePlanAlone()
        {
            WildsPlan plan = LookKeepsWorld.Wilds;
            List<WildPiece> before = new List<WildPiece>(plan.Pieces);
            int carved, seen = 0;
            WildsPlan made = PlacePlanner.Carve(plan, Plan, out carved);
            Assert.That(made, Is.Not.SameAs(plan));
            Assert.That(made.Pieces.Count, Is.EqualTo(before.Count), "every piece keeps its number");
            Assert.That(made.Sites.Count, Is.EqualTo(plan.Sites.Count));
            Assert.That(made.Swells.Count, Is.EqualTo(plan.Swells.Count));
            for (int i = 0; i < before.Count; i++)
            {
                Assert.That(plan.Pieces[i].Kind, Is.EqualTo(before[i].Kind), "the plan of the others is not touched");
                WildPiece was = before[i], now = made.Pieces[i];
                bool under = false;
                foreach (PlaceSite s in Plan.Sites) if (s.Id != PlaceId.Choir && PlacePlanner.Outside(s, was.Position) <= 0f) under = true;
                if (now.Kind == PlacePlanner.Nothing)
                {
                    seen++;
                    Assert.That(was.Site, Is.LessThan(0), "nothing of a named place goes away");
                    Assert.That(now.Solid, Is.False);
                }
                else
                {
                    Assert.That(now.Kind, Is.EqualTo(was.Kind));
                    Assert.That(now.Position, Is.EqualTo(was.Position));
                    if (under) Assert.That(was.Kind == WildPieceKind.Swell || was.Kind == WildPieceKind.GroundPatch, Is.True, was.Kind + " is left standing in a place at " + was.Position);
                }
            }
            Assert.That(seen, Is.EqualTo(carved));
            Assert.That(carved, Is.InRange(20, 600), "only the ground of five places is cleared");
            System.Console.WriteLine("carved " + carved + " of " + before.Count + " pieces");
            int none;
            Assert.That(PlacePlanner.Carve(plan, new PlacePlan(), out none), Is.SameAs(plan), "without a place the plan goes on as it is");
        }

        // ------------------------------------------------------------------ frames and the storm

        [Test]
        public void AFrameGoesThereAndBack()
        {
            GRand random = new GRand(5);
            for (int i = 0; i < 60; i++)
            {
                Vector3 origin = new Vector3(random.Range(-900f, 900f), random.Range(-5f, 95f), random.Range(-900f, 900f)), local = new Vector3(random.Range(-40f, 40f), random.Range(-20f, 40f), random.Range(-40f, 120f));
                float yaw = random.Range(0f, 360f);
                Assert.That(Vector3.Distance(PlacePlanner.ToLocal(origin, yaw, PlacePlanner.ToWorld(origin, yaw, local)), local), Is.LessThan(0.01f));
            }
            Assert.That(Vector3.Distance(PlacePlanner.ToWorld(Vector3.zero, 90f, new Vector3(0f, 0f, 10f)), new Vector3(10f, 0f, 0f)), Is.LessThan(0.001f), "yaw 90 looks along x, as in Unity");
        }

        [Test]
        public void TheStormLiesRoundTheWholePlaceAndNotOverTheCity()
        {
            foreach (PlaceSite s in Plan.Sites)
            {
                PlaceRoom r = PlacePlanner.Rooms[(int)s.Id];
                Assert.That(PlacePlanner.Storm(s, s.Origin), Is.GreaterThan(0.4f), s.Name + " at its gate");
                Assert.That(PlacePlanner.Storm(s, PlacePlanner.ToWorld(s.Origin, s.Yaw, new Vector3(0f, 20f, r.StormTo))), Is.GreaterThan(0.9f), s.Name + " over its last hall");
                Assert.That(PlacePlanner.Storm(s, PlacePlanner.ToWorld(s.Origin, s.Yaw, new Vector3(74f, 0f, 20f))), Is.GreaterThan(0f));
                Assert.That(PlacePlanner.Storm(s, PlacePlanner.ToWorld(s.Origin, s.Yaw, new Vector3(76f, 0f, 20f))), Is.EqualTo(0f));
                Assert.That(PlacePlanner.Storm(s, s.Origin + Vector3.up * 400f), Is.EqualTo(0f), "far above it he may fly over");
                foreach (Vector3 k in PlacePlanner.Keeps) Assert.That(PlacePlanner.Storm(s, k), Is.EqualTo(0f), "no storm over a keep");
                Assert.That(PlacePlanner.Storm(s, Vector3.zero), Is.EqualTo(0f));
            }
            Assert.That(PlacePlanner.Storm(null, Vector3.zero), Is.EqualTo(0f));
        }

        // ------------------------------------------------------------------ the rules of a visit

        [Test]
        public void EveryBeatHasItsBitsAndTheBitsTheirBeat()
        {
            for (int b = 0; b < PlaceRules.Beats; b++) Assert.That(PlaceRules.Beat(PlaceRules.BitsFor(b)), Is.EqualTo(b));
            Assert.That(PlaceRules.Done(PlaceRules.BitsFor(5)), Is.False);
            Assert.That(PlaceRules.Done(PlaceRules.BitsFor(6)), Is.True);
            Assert.That(PlaceRules.All & PlaceRules.Regrow, Is.EqualTo(0), "the day of the nodes is no beat");
            Assert.That(PlaceRules.Beat(PlaceRules.BitsFor(3) | PlaceRules.Regrow), Is.EqualTo(3));
        }

        [Test]
        public void ADoorIsShutBehindHimOnlyWhileAFightRuns()
        {
            for (int i = 0; i < PlacePlanner.Count; i++)
            {
                PlaceId id = (PlaceId)i;
                for (int beat = 1; beat < PlaceRules.Beats; beat++)
                {
                    int bits = PlaceRules.BitsFor(beat);
                    // The rooms he has reached: 0 before the gate, 1 the hall, 2 the breach room, 3 the keeper's hall, 4 the shrine.
                    int rooms = beat <= 1 ? (PlaceRules.GateWaits(id) ? 0 : 1) : beat == 2 ? 1 : beat == 3 ? 2 : beat == 4 ? 3 : 4;
                    for (int door = 0; door < rooms; door++) Assert.That(PlaceRules.DoorOpen(id, door, bits, PlaceFight.None), Is.True, id + " beat " + beat + " door " + door + ": he can always go back out");
                    for (int door = rooms; door < 4; door++) Assert.That(PlaceRules.DoorOpen(id, door, bits, PlaceFight.None), Is.False, id + " beat " + beat + " door " + door + " still waits");
                }
                int breach = PlaceRules.BitsFor(3), keeper = PlaceRules.BitsFor(4);
                Assert.That(PlaceRules.DoorOpen(id, 1, breach, PlaceFight.Breach), Is.False);
                Assert.That(PlaceRules.DoorOpen(id, 2, breach, PlaceFight.Breach), Is.False);
                Assert.That(PlaceRules.DoorOpen(id, 2, keeper, PlaceFight.Guardian), Is.False);
                Assert.That(PlaceRules.DoorOpen(id, 3, keeper, PlaceFight.Guardian), Is.False);
                Assert.That(PlaceRules.DoorOpen(id, 1, keeper, PlaceFight.Guardian), Is.True, "only the doors of the room he fights in");
                for (int door = 0; door < 5; door++) Assert.That(PlaceRules.DoorOpen(id, door, PlaceRules.All, PlaceFight.None), Is.True, "a place that is done stands open for good");
                Assert.That(PlaceRules.DoorOpen(id, 0, PlaceRules.Found, PlaceFight.None), Is.False);
            }
        }

        [Test]
        public void TheGateOpensForWhoeverFoundTheWayIn()
        {
            Vector3 behind = new Vector3(0f, 0f, 4f), before = new Vector3(0f, 0f, -4f), above = new Vector3(0f, 46f, 4f);
            foreach (PlaceId id in new[] { PlaceId.Kiln, PlaceId.Choir, PlaceId.Cage, PlaceId.Rime, PlaceId.Well })
            {
                Assert.That(PlaceRules.GateOpens(id, false, behind, 0), Is.True);
                Assert.That(PlaceRules.GateOpens(id, false, before, 31), Is.False);
                Assert.That(PlaceRules.GateOpens(id, false, above, 0), Is.False, "on the roof he has not found it yet");
            }
            for (int slabs = 0; slabs < 32; slabs++) Assert.That(PlaceRules.GateOpens(PlaceId.Tide, false, before, slabs), Is.EqualTo(slabs == 31), "the five slabs of the Tidegrave");
            Assert.That(PlaceRules.GateOpens(PlaceId.Tide, true, behind, 0), Is.True, "its plain rooms have no slabs");
        }

        [Test]
        public void HeWakesByTheLastLamp()
        {
            Assert.That(PlaceRules.Lamp(PlaceRules.BitsFor(1), 3), Is.EqualTo(0));
            Assert.That(PlaceRules.Lamp(PlaceRules.BitsFor(2), 3), Is.EqualTo(0));
            Assert.That(PlaceRules.Lamp(PlaceRules.BitsFor(3), 3), Is.EqualTo(1));
            Assert.That(PlaceRules.Lamp(PlaceRules.BitsFor(4), 3), Is.EqualTo(2));
            Assert.That(PlaceRules.Lamp(PlaceRules.All, 3), Is.EqualTo(2));
            Assert.That(PlaceRules.Lamp(PlaceRules.All, 1), Is.EqualTo(0), "never a lamp the place does not have");
            Assert.That(PlaceRules.Lamp(PlaceRules.All, 0), Is.EqualTo(0));
            Assert.That(PlaceRules.Tier(1), Is.EqualTo(2));
            Assert.That(PlaceRules.Tier(9), Is.EqualTo(PlaceRules.MostTier));
        }

        [Test]
        public void TheKilnTellsItsWheelAndItsLesson()
        {
            ObjSpot[] all = PlaceKilnPlan.Objects();
            List<int> needs = new List<int>(), lessons = new List<int>();
            PlaceRules.WheelNeeds(all, needs);
            Assert.That(needs, Is.EquivalentTo(new[] { 1003, 1004, 1005, 1006 }), "three glass doors and the wheel lock; the lock of the chest is a treat beside the way");
            PlaceRules.Lessons(all, new Vector3(0f, 0f, 92f), 14f, lessons);
            Assert.That(lessons, Is.EquivalentTo(new[] { 1007, 1008, 1009, 1010 }), "the four cold braziers of the last hall");
            foreach (ObjSpot s in all)
            {
                Assert.That(PlaceRules.PlaceOf(s.Id), Is.EqualTo((int)PlaceId.Kiln));
                Assert.That(WorldObjectTable.Bit(s.Id), Is.InRange(WorldObjectTable.WorldIds + 1, WorldObjectTable.WorldIds + WorldObjectTable.PlaceIds - 1));
            }
        }

        [Test]
        public void NoStepOfTheKilnsThroatIsAPit()
        {
            float[] r = PlaceKilnPlan.RouteData;
            int drops = 0;
            for (int i = 4; i < r.Length; i += 4)
            {
                if (Mathf.RoundToInt(r[i + 3]) != 3) continue;
                drops++;
                Assert.That(PlaceRules.Pit(r[i - 3] - r[i + 1]), Is.False, "the drop to " + r[i + 1] + " m would put him back up");
            }
            Assert.That(drops, Is.GreaterThan(3));
            Assert.That(PlaceRules.Pit(PlaceRules.PitFall + 1f), Is.True);
        }

        [Test]
        public void ADuneOverTheTidegraveGoesAndWhatStoodOnItComesDown()
        {
            WildsPlan own = new WildsPlan();
            own.Sites.AddRange(LookKeepsWorld.Wilds.Sites);
            own.Pieces.AddRange(LookKeepsWorld.Wilds.Pieces);
            own.Swells.AddRange(LookKeepsWorld.Wilds.Swells);
            PlacePlanner.Level(own);
            Vector3 w = PlacePlanner.Wishes[(int)PlaceId.Tide];
            WildPiece dune = new WildPiece { Kind = WildPieceKind.Swell, Position = new Vector3(w.x, 0f, w.y), Size = new Vector3(60f, 3f, 50f), Seed = 4711, Solid = true, Site = -1 };
            WildPiece far = dune;
            far.Position = new Vector3(w.x + 9000f, 0f, w.y);
            far.Seed = 4712;
            foreach (WildPiece s in new[] { dune, far }) { own.Pieces.Add(s); own.Swells.Add(s); }
            Vector3 at = new Vector3(w.x + 2f, WildsLayout.SurfaceAt(own, w.x + 2f, w.y), w.y);
            Assert.That(at.y, Is.GreaterThan(2f), "the dune lifts what stands on it");
            own.Pieces.Add(new WildPiece { Kind = WildPieceKind.Boulder, Position = at, Size = Vector3.one, Seed = 99, Solid = true, Site = -1 });
            Assert.That(PlacePlanner.Plan(LookKeepsWorld.City, own, Kept).Sites[(int)PlaceId.Tide], Is.Null, "a dune of this height takes its ground");
            Assert.That(PlacePlanner.Level(own), Is.EqualTo(1));
            Assert.That(WildsLayout.SurfaceAt(own, w.x, w.y), Is.EqualTo(0f));
            Assert.That(own.Pieces.Exists(p => p.Seed == 4711), Is.False, "the dune is gone from the drawn land too");
            Assert.That(own.Pieces.Exists(p => p.Seed == 4712) && own.Swells.Exists(p => p.Seed == 4712), Is.True, "a far dune stays");
            Assert.That(own.Pieces.Find(p => p.Seed == 99 && p.Kind == WildPieceKind.Boulder).Position.y, Is.EqualTo(0f).Within(0.01f), "the stone came down");
            Assert.That(PlacePlanner.Plan(LookKeepsWorld.City, own, Kept).Sites[(int)PlaceId.Tide], Is.Not.Null, "and the Tidegrave stands");
            Assert.That(PlacePlanner.Level(own), Is.EqualTo(0), "nothing left to take away");
        }

        [Test]
        public void AFightNeedsHimWellInsideTheRoom()
        {
            Vector3 centre = new Vector3(10f, -12f, 60f);
            Assert.That(PlaceRules.InRoom(centre, centre, 12f), Is.True);
            Assert.That(PlaceRules.InRoom(centre + new Vector3(9f, 0f, 0f), centre, 12f), Is.True);
            Assert.That(PlaceRules.InRoom(centre + new Vector3(11f, 0f, 0f), centre, 12f), Is.False, "in the door way");
            Assert.That(PlaceRules.InRoom(centre + Vector3.up * 12f, centre, 12f), Is.False, "on the desert over it");
        }
    }
}
