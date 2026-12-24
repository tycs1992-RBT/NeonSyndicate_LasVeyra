using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The Tidegrave as plain numbers: a man goes the way of the plan over the same solid boxes the game makes its
    /// colliders from (jetty, five slabs, gate, stair, wheel room, breach room, guardian's hall, shrine, lift stone, back
    /// over the dunes), every leap is within his plain jump, every knot within his reach, the wheel of the tide stones
    /// can be solved from every state, and budgets, doors, rooms and objects are checked. Doors count as open here.
    /// </summary>
    public class PlaceTideTests
    {
        private const float Sample = 0.2f, RunSpeed = 8.2f, JumpUp = 5.3f, Gravity = 19.6f;

        private static TideSolid[] Movers(float liftTop)
        {
            TideSolid[] more = new TideSolid[PlaceTidePlan.Slabs + 1];
            for (int i = 0; i < PlaceTidePlan.Slabs; i++) more[i] = PlaceTidePlan.SlabBox(PlaceTidePlan.SlabDock(i));
            more[PlaceTidePlan.Slabs] = PlaceTidePlan.LiftBox(liftTop);
            return more;
        }

        private static Vector3 Route(int i, out int mode)
        {
            float[] r = PlaceTidePlan.RouteData;
            mode = Mathf.RoundToInt(r[i * 4 + 3]);
            return new Vector3(r[i * 4], r[i * 4 + 1], r[i * 4 + 2]);
        }

        private static float GroundAt(float x, float z, float from, TideSolid[] more, string what)
        {
            float h;
            Assert.IsTrue(PlaceTidePlan.Ground(x, z, from + PlaceTidePlan.StepHeight + 0.05f, 60f, more, out h), what + ": no floor under (" + x + ", " + from + ", " + z + ")");
            return h;
        }

        /// <summary>Walks from a to b on the floor: every step is low enough, nothing stands in the way, no gap, and he arrives at b's height.</summary>
        private static void Walk(Vector3 a, Vector3 b, TideSolid[] more, string what, float halfWidth)
        {
            float flat = Mathf.Sqrt((b.x - a.x) * (b.x - a.x) + (b.z - a.z) * (b.z - a.z));
            int n = Mathf.Max(1, Mathf.CeilToInt(flat / Sample));
            float y = a.y;
            Vector3 side = flat > 0.01f ? new Vector3(-(b.z - a.z) / flat, 0f, (b.x - a.x) / flat) : Vector3.zero;
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n, x = Mathf.Lerp(a.x, b.x, t), z = Mathf.Lerp(a.z, b.z, t);
                float h = GroundAt(x, z, y, more, what);
                Assert.LessOrEqual(Mathf.Abs(h - y), PlaceTidePlan.StepHeight, what + ": a step of " + (h - y) + " m at (" + x + ", " + z + ")");
                y = h;
                Assert.IsFalse(PlaceTidePlan.Blocked(new Vector3(x, y, z), more), what + ": stone in the way at (" + x + ", " + y + ", " + z + ")");
                if (halfWidth <= 0f) continue;
                Assert.IsFalse(PlaceTidePlan.Blocked(new Vector3(x, y, z) + side * (halfWidth - PlaceTidePlan.BodyRadius), more), what + ": narrower than " + halfWidth * 2f + " m at (" + x + ", " + z + ")");
                Assert.IsFalse(PlaceTidePlan.Blocked(new Vector3(x, y, z) - side * (halfWidth - PlaceTidePlan.BodyRadius), more), what + ": narrower than " + halfWidth * 2f + " m at (" + x + ", " + z + ")");
            }
            Assert.AreEqual(b.y, y, 0.06f, what + ": arrives at the wrong height");
        }

        [Test]
        public void AStrikeOnTheCrackedWallIsNotTakenByTheKnotBesideIt()
        {
            Vector3 knot = PlaceTidePlan.Knot(3);
            TideSolid wall = PlaceTidePlan.WallBox();
            Vector3 face = new Vector3(wall.At.x - wall.Size.x * 0.5f, wall.At.y + 0.4f, 21f);
            Assert.IsTrue(PlaceTideRules.Reaches(face, 1.6f, knot, PlaceTideRules.KnotReach), "a power on the near face of the wall also reaches the knot");
            Assert.IsTrue(PlaceTideRules.NearerToBox(face, wall, Vector3.Distance(face, knot)), "but it landed on the wall");
            Assert.IsFalse(PlaceTideRules.NearerToBox(knot, wall, 0.3f), "a strike on the knot stays with the knot");
        }

        [Test]
        public void TheWayOfThePlanCanBeGone()
        {
            int count = PlaceTidePlan.RouteData.Length / 4, mode;
            float liftTop = PlaceTidePlan.LiftFoot.y;
            TideSolid[] more = Movers(liftTop);
            Vector3 at = Route(0, out mode);
            Assert.AreEqual(at.y, GroundAt(at.x, at.z, at.y, more, "start"), 0.06f);
            float reach = PlaceTideRules.JumpReach(RunSpeed, JumpUp, Gravity);
            Assert.Greater(reach, 4f, "the plain running jump of the hero");
            int leaps = 0, doors = 0, lifts = 0;
            for (int i = 1; i < count; i++)
            {
                Vector3 to = Route(i, out mode);
                string what = "leg " + i + " (" + at + " to " + to + ")";
                switch (mode)
                {
                    case 0: Walk(at, to, more, what, 0f); break;
                    case 4: Walk(at, to, more, what, 1.5f); doors++; break;
                    case 5:
                    {
                        // A leap over open sand: level, well within the plain jump, nothing in the air, a floor where he lands.
                        leaps++;
                        float flat = Mathf.Sqrt((to.x - at.x) * (to.x - at.x) + (to.z - at.z) * (to.z - at.z));
                        Assert.LessOrEqual(flat, reach * 0.6f, what + ": too far for an easy jump");
                        Assert.AreEqual(at.y, to.y, 0.01f, what + ": a leap stays level");
                        Assert.AreEqual(to.y, GroundAt(to.x, to.z, to.y, more, what), 0.06f, what + ": nothing to land on");
                        for (float t = 0f; t <= 1f; t += 0.1f) Assert.IsFalse(PlaceTidePlan.Blocked(Vector3.Lerp(at, to, t) + Vector3.up * 0.3f, more), what + ": stone in the leap");
                        break;
                    }
                    case 6:
                    {
                        // The lift stone: he stands on it at the foot, the shaft is free all the way, and it ends level with the land.
                        lifts++;
                        Assert.IsTrue(PlaceTidePlan.OnLift(at, liftTop), what + ": he does not stand on the lift stone");
                        Assert.AreEqual(at.x, to.x, 0.01f); Assert.AreEqual(at.z, to.z, 0.01f);
                        for (float y = at.y; y <= to.y; y += 0.5f) Assert.IsFalse(PlaceTidePlan.Blocked(new Vector3(at.x, y, at.z)), what + ": the shaft is not free at " + y);
                        liftTop = PlaceTidePlan.LiftHead.y;
                        more = Movers(liftTop);
                        Assert.AreEqual(to.y, GroundAt(to.x, to.z, to.y, more, what), 0.06f, what + ": the lift stone does not end level");
                        break;
                    }
                    default: Assert.Fail(what + ": unknown way of going " + mode); break;
                }
                at = to;
            }
            Assert.AreEqual(6, leaps, "jetty to the first slab, four between slabs, the last slab to the landing");
            Assert.AreEqual(1, lifts);
            Assert.GreaterOrEqual(doors, 7, "gate, wheel door, the sand, breach door, breach exit, shrine door, the grille of the lift");
            Vector3 start = Route(0, out mode);
            Assert.Less((at - start).magnitude, 0.01f, "the way ends where it began");
        }

        [Test]
        public void EverySlabIsNeededAndEveryKnotIsInReach()
        {
            float reach = PlaceTideRules.JumpReach(RunSpeed, JumpUp, Gravity), leap = PlaceTideRules.JumpReach(9.8f, 6.6f, Gravity);
            float half = PlaceTidePlan.SlabSide * 0.5f;
            Vector3 last = new Vector3(0f, PlaceTidePlan.SlabTop, 0f);
            for (int i = 0; i < PlaceTidePlan.Slabs; i++)
            {
                Vector3 dock = PlaceTidePlan.SlabDock(i), park = PlaceTidePlan.SlabPark(i);
                Assert.AreEqual(PlaceTidePlan.SlabTop, dock.y, 0.001f);
                Assert.IsTrue(PlaceTidePlan.OverPit(dock), "slab " + i + " ends outside the pit");
                // The gap before this slab is an easy jump; without the slab the next floor is out of reach of his best leap.
                float gap = (dock.z - half) - (i == 0 ? 0f : PlaceTidePlan.SlabDock(i - 1).z + half);
                Assert.Greater(gap, 0.5f, "slab " + i);
                Assert.Less(gap, reach * 0.5f, "slab " + i);
                Assert.Greater(gap + PlaceTidePlan.SlabSide + 1f, leap, "slab " + i + " can be skipped with an edge leap");
                // Where it waits he cannot use it as a step of the way: it is far off, sunk or high up.
                bool away = Mathf.Abs(park.x - dock.x) > 7f || park.y < dock.y - 5f || park.y > dock.y + 5f;
                Assert.IsTrue(away, "slab " + i + " waits too near its place");
                Assert.AreEqual(dock, PlaceTidePlan.SlabAt(i, 1f)); Assert.AreEqual(park, PlaceTidePlan.SlabAt(i, 0f));
                // He stands at the edge before it and strikes at chest height: the knot is within the gauntlet's reach.
                Vector3 stand = i == 0 ? new Vector3(0f, PlaceTidePlan.SlabTop, -0.4f) : new Vector3(Mathf.Clamp(dock.x, last.x - half + 0.5f, last.x + half - 0.5f), PlaceTidePlan.SlabTop, last.z + half - 0.4f);
                Assert.IsTrue(PlaceTideRules.Reaches(stand + Vector3.up * 1.3f, 1.5f, PlaceTidePlan.Knot(i), PlaceTideRules.KnotReach), "knot " + i + " is out of reach from " + stand);
                Assert.IsFalse(PlaceTidePlan.Inside(PlaceTidePlan.Knot(i), 0.3f), "knot " + i + " hangs in stone");
                last = dock;
            }
            Assert.IsTrue(PlaceTideRules.Pulls(WarFamily.Void));
            Assert.IsFalse(PlaceTideRules.Pulls(WarFamily.Ember));
            // The fourth slab waits behind the cracked wall, and the wall stands between its waiting place and its own place.
            Assert.IsFalse(PlaceTideRules.SlabFree(3, true)); Assert.IsTrue(PlaceTideRules.SlabFree(3, false)); Assert.IsTrue(PlaceTideRules.SlabFree(2, true));
            TideSolid wall = PlaceTidePlan.WallBox();
            Assert.Greater(wall.At.x, PlaceTidePlan.SlabDock(3).x + half - 0.7f);
            Assert.Less(wall.At.x, PlaceTidePlan.SlabPark(3).x - half);
            Assert.AreEqual(PlaceTidePlan.SlabDock(3).z, wall.At.z, 0.01f);
            float foot;
            Assert.IsTrue(PlaceTidePlan.Ground(wall.At.x, wall.At.z, wall.At.y, 20f, out foot), "the cracked wall stands on nothing");
            Assert.AreEqual(wall.At.y - wall.Size.y * 0.5f, foot, 0.05f);
            // Standing on the third slab he reaches the wall with a Void strike.
            Assert.IsTrue(PlaceTideRules.Reaches(PlaceTidePlan.SlabDock(2) + new Vector3(1.5f, 1.3f, 2f), 1.5f, wall.At, PlaceTideRules.WallReach));
        }

        [Test]
        public void ThePitAlwaysGivesHimBack()
        {
            float floor;
            Assert.IsTrue(PlaceTidePlan.Ground(-10f, 12f, 0f, 40f, out floor), "the pit has no floor");
            Assert.AreEqual(PlaceTidePlan.PitFloor, floor, 0.01f);
            // Wherever he falls in the pit there is a floor under the sand, and from there the place sets him back.
            for (float a = 0f; a < 6.28f; a += 0.2f)
                for (float r = 0f; r < PlaceTidePlan.PitRadius - 1f; r += 3f)
                {
                    float x = r * Mathf.Cos(a), z = PlaceTidePlan.PitZ + r * Mathf.Sin(a), h;
                    if (!PlaceTidePlan.OverPit(new Vector3(x, 0f, z))) continue;
                    if (!PlaceTidePlan.Ground(x, z, PlaceTidePlan.SlabTop - PlaceTidePlan.FallDepth - 0.1f, 40f, out h)) Assert.Fail("a hole in the pit at " + x + ", " + z);
                    Assert.IsTrue(PlaceTidePlan.Fallen(new Vector3(x, h, z)), "he would stay in the sand at " + x + ", " + h + ", " + z);
                }
            Assert.IsFalse(PlaceTidePlan.Fallen(PlaceTidePlan.JettySpot));
            for (int i = 0; i < PlaceTidePlan.Slabs; i++) Assert.IsFalse(PlaceTidePlan.Fallen(PlaceTidePlan.SlabDock(i)));
            Assert.IsFalse(PlaceTidePlan.Fallen(PlaceTidePlan.WheelCentre), "the rooms are not the pit");
            for (float z = 33f; z < 60f; z += 0.5f) Assert.IsFalse(PlaceTidePlan.Fallen(new Vector3(0f, PlaceTidePlan.WheelFloor, z)), "the stair and the wheel room are not the pit, at z " + z);
            Assert.IsFalse(PlaceTidePlan.Fallen(PlaceTidePlan.WallAt), "the pier of the cracked wall is part of the way");
            Assert.IsTrue(PlaceTidePlan.Fallen(new Vector3(0f, -7f, 30f)), "the sunk arc of the ring is no place to stay");
            Assert.IsFalse(PlaceTidePlan.Fallen(PlaceTidePlan.GuardianCentre));
            Assert.IsFalse(PlaceTidePlan.Blocked(PlaceTidePlan.JettySpot));
            Assert.AreEqual(PlaceTidePlan.JettySpot.y, GroundAt(PlaceTidePlan.JettySpot.x, PlaceTidePlan.JettySpot.z, PlaceTidePlan.JettySpot.y, null, "jetty"), 0.01f);
        }

        [Test]
        public void TheWheelCanBeSolvedFromEveryState()
        {
            for (int i = 0; i < PlaceTideRules.Stones; i++)
            {
                Assert.AreEqual(PlaceTideRules.StoneFamily(i), GauntletRules.Beats(PlaceTideRules.Wakes(i)), "stone " + i + " wakes to the family that beats it");
                Assert.AreEqual(PlaceTideRules.Wakes(PlaceTideRules.Next(i)), PlaceTideRules.StoneFamily(i), "the floor points to the stone this one's family wakes");
            }
            // Every state one can get into by any strikes, the still stone and waiting.
            List<TideWheel> open = new List<TideWheel> { new TideWheel() };
            HashSet<int> seen = new HashSet<int> { 0 };
            WarFamily[] all = { WarFamily.Ember, WarFamily.Storm, WarFamily.Void, WarFamily.Glass };
            for (int n = 0; n < open.Count; n++)
            {
                TideWheel w = open[n];
                // From here: begin at the stone the run waits for (or any), go on round the wheel, four strikes at most.
                TideWheel go = w;
                int stone = PlaceTideRules.Wanted(go) < 0 ? 2 : PlaceTideRules.Wanted(go);
                for (int k = 0; k < PlaceTideRules.Stones && !go.Solved; k++)
                {
                    TideAnswer answer = PlaceTideRules.Strike(ref go, stone, PlaceTideRules.Wakes(stone));
                    Assert.AreNotEqual(TideAnswer.Nothing, answer, "a right strike did nothing in state " + Key(w));
                    stone = PlaceTideRules.Next(stone);
                }
                Assert.IsTrue(go.Solved, "state " + Key(w) + " cannot be solved");
                Assert.AreEqual(15, go.Lit);
                for (int s = 0; s < PlaceTideRules.Stones; s++)
                    for (int f = 0; f < all.Length; f++)
                    {
                        TideWheel next = w;
                        TideAnswer answer = PlaceTideRules.Strike(ref next, s, all[f]);
                        if (all[f] != PlaceTideRules.Wakes(s)) { Assert.AreEqual(TideAnswer.Nothing, answer); Assert.AreEqual(Key(w), Key(next), "a wrong family changed the wheel"); }
                        if (seen.Add(Key(next))) open.Add(next);
                    }
                TideWheel still = w;
                PlaceTideRules.Still(ref still);
                Assert.AreEqual(w.Solved, still.Solved);
                if (!w.Solved) Assert.AreEqual(0, still.Lit, "the still stone leaves a stone lit");
                if (seen.Add(Key(still))) open.Add(still);
                TideWheel wait = w;
                bool dark = PlaceTideRules.Tick(ref wait, PlaceTideRules.RunSeconds + 1f);
                Assert.AreEqual(!w.Solved && w.Count > 0, dark, "a run left alone goes dark, a solved wheel stays");
                if (seen.Add(Key(wait))) open.Add(wait);
            }
            Assert.GreaterOrEqual(seen.Count, 14, "dark, solved, and every run of one to three stones from every stone");
            // A stone out of turn begins a new run there; a run holds while he is quick.
            TideWheel run = new TideWheel();
            Assert.AreEqual(TideAnswer.Began, PlaceTideRules.Strike(ref run, 1, PlaceTideRules.Wakes(1)));
            Assert.AreEqual(TideAnswer.Began, PlaceTideRules.Strike(ref run, 3, PlaceTideRules.Wakes(3)));
            Assert.AreEqual(8, run.Lit);
            Assert.IsFalse(PlaceTideRules.Tick(ref run, PlaceTideRules.RunSeconds - 1f));
            Assert.AreEqual(TideAnswer.Lit, PlaceTideRules.Strike(ref run, 0, PlaceTideRules.Wakes(0)));
            Assert.IsFalse(PlaceTideRules.Tick(ref run, PlaceTideRules.RunSeconds - 1f), "a right strike gives the run its time again");
            Assert.IsTrue(PlaceTideRules.SolvedWheel().Solved);
        }

        private static int Key(TideWheel w) { return w.Solved ? 4096 : w.Count == 0 ? 0 : w.Lit | (w.First << 4) | (w.Count << 8); }

        [Test]
        public void RoomsHaveWholeFloorsAndFourMetresOverThem()
        {
            Round(PlaceTidePlan.WheelCentre, PlaceTidePlan.WheelRadius - 1f, PlaceTidePlan.WheelFloor, "wheel room");
            Round(PlaceTidePlan.BreachCentre, PlaceTidePlan.BreachRadius - 1f, PlaceTidePlan.BreachFloor, "breach room");
            Round(PlaceTidePlan.GuardianCentre, PlaceTidePlan.GuardianRadius - 1f, PlaceTidePlan.GuardianFloor, "guardian's hall");
            Assert.GreaterOrEqual(PlaceTidePlan.WheelRadius, 12f);
            Assert.GreaterOrEqual(PlaceTidePlan.BreachRadius, 13f);
            Assert.GreaterOrEqual(PlaceTidePlan.GuardianRadius, 16f);
            Assert.AreEqual(30f, PlaceTidePlan.PitRadius, 0.001f);
            // The four tide stones and the still stone are solid and stand in the room, each stone a quarter of the wheel from the last.
            for (int i = 0; i < PlaceTideRules.Stones; i++)
            {
                Vector3 s = PlaceTidePlan.Stone(i), next = PlaceTidePlan.Stone(PlaceTideRules.Next(i));
                Assert.IsTrue(PlaceTidePlan.Inside(s + Vector3.up * 1.5f, 0f), "tide stone " + i + " is air");
                Assert.AreEqual(PlaceTidePlan.StoneRadius, new Vector2(s.x, s.z - PlaceTidePlan.WheelZ).magnitude, 0.01f);
                Assert.Greater(s.x * (next.z - PlaceTidePlan.WheelZ) - (s.z - PlaceTidePlan.WheelZ) * next.x, 0f, "the wheel turns one way");
                Assert.IsFalse(PlaceTidePlan.Blocked(new Vector3(s.x * 0.75f, s.y, PlaceTidePlan.WheelZ + (s.z - PlaceTidePlan.WheelZ) * 0.75f)), "no room to stand before tide stone " + i);
            }
            Assert.IsTrue(PlaceTidePlan.Inside(PlaceTidePlan.StillAt - Vector3.up * 0.3f, 0f), "the still stone is air");
            Assert.Less((PlaceTidePlan.StillAt - new Vector3(0f, PlaceTidePlan.WheelFloor + 1f, PlaceTidePlan.WheelZ - PlaceTidePlan.WheelRadius)).magnitude, 5f, "the still stone stands by the door he came in through");
            // The shrine.
            for (float x = -4.5f; x <= 4.5f; x += 0.5f)
                for (float z = 142f; z <= 149f; z += 0.5f)
                {
                    if (Mathf.Abs(x) < 1.2f && Mathf.Abs(z - 145.5f) < 1.2f) continue;
                    Assert.AreEqual(PlaceTidePlan.GuardianFloor, GroundAt(x, z, PlaceTidePlan.GuardianFloor, null, "shrine"), 0.01f);
                    Assert.IsFalse(PlaceTidePlan.Blocked(new Vector3(x, PlaceTidePlan.GuardianFloor, z)), "shrine at " + x + ", " + z);
                }
        }

        private static void Round(Vector3 c, float r, float floor, string what)
        {
            int free = 0, all = 0;
            for (float x = -r; x <= r; x += 0.5f)
                for (float z = -r; z <= r; z += 0.5f)
                {
                    if (x * x + z * z > r * r) continue;
                    Vector3 p = new Vector3(c.x + x, floor, c.z + z);
                    float h = GroundAt(p.x, p.z, floor + 4f, null, what);
                    Assert.GreaterOrEqual(h, floor - 0.01f, what + ": a hole at " + p);
                    all++;
                    // Things that stand in the room (tide stones, the well, the dais, the pillars) are no gap; the rest is free four metres up.
                    if (h > floor + 0.36f) continue;
                    bool clear = !PlaceTidePlan.Blocked(new Vector3(p.x, h, p.z));
                    for (float y = 2f; y <= 4f && clear; y += 0.5f) if (PlaceTidePlan.Inside(new Vector3(p.x, h + y, p.z), 0f)) clear = false;
                    if (clear) free++;
                }
            Assert.Greater(free, all * 0.85f, what + ": not enough free floor to fight on");
        }

        [Test]
        public void DoorsAreWideAndStandOnTheirFloors()
        {
            float[] d = PlaceTidePlan.DoorData;
            Assert.AreEqual(5 * 6, d.Length);
            for (int i = 0; i < 5; i++)
            {
                float wide = Mathf.Max(d[i * 6 + 3], d[i * 6 + 5]), high = d[i * 6 + 4];
                Assert.GreaterOrEqual(wide, 3f, "door " + i);
                Assert.GreaterOrEqual(high, 2.5f, "door " + i);
                float foot = d[i * 6 + 1] - high * 0.5f;
                Assert.AreEqual(foot, GroundAt(d[i * 6], d[i * 6 + 2], foot, null, "door " + i), 0.31f, "door " + i + " does not stand on a floor");
                Assert.IsFalse(PlaceTidePlan.Inside(new Vector3(d[i * 6], d[i * 6 + 1], d[i * 6 + 2]), 0f), "door " + i + " stands in stone");
            }
            Assert.GreaterOrEqual(PlaceTidePlan.DoorHalf * 2f, 3f);
        }

        [Test]
        public void ObjectsHaveStableIdsAndStandFree()
        {
            ObjSpot[] objects = PlaceTidePlan.Objects();
            HashSet<int> ids = new HashSet<int>();
            int slabs = 0, nodes = 0, steles = 0, breakables = 0, chests = 0;
            for (int i = 0; i < objects.Length; i++)
            {
                ObjSpot o = objects[i];
                Assert.IsTrue(o.Id > 3000 && o.Id < 4000, "id " + o.Id + " is not a Tidegrave id");
                Assert.AreEqual(3001 + i, o.Id, "ids run in order and never change");
                Assert.IsTrue(ids.Add(o.Id), "id " + o.Id + " twice");
                // A pull slab is given by the middle of its top: it lies 0.6 m thick on the floor.
                float lift = o.Kind == ObjKind.PullSlab ? 0.6f : 0f;
                Assert.AreEqual(o.At.y - lift, GroundAt(o.At.x, o.At.z, o.At.y - lift, null, "object " + o.Id), 0.06f, "object " + o.Id + " hangs or is sunk");
                Assert.IsFalse(PlaceTidePlan.Inside(o.At + Vector3.up * 0.6f, 0f), "object " + o.Id + " stands in stone");
                Assert.AreEqual(-1, o.Link);
                switch (o.Kind)
                {
                    case ObjKind.PullSlab: slabs++; Assert.AreEqual(WarFamily.Void, o.Family); Assert.Less((o.At - PlaceTidePlan.GuardianCentre).magnitude, PlaceTidePlan.GuardianRadius - 4f, "the ward slabs lie in the guardian's hall"); break;
                    case ObjKind.Node: nodes++; break;
                    case ObjKind.Stele: steles++; break;
                    case ObjKind.Breakable: breakables++; break;
                    case ObjKind.EchoChest: chests++; break;
                }
            }
            Assert.AreEqual(2, slabs);
            Assert.AreEqual(PlaceTide.HallSlabA, objects[3].Id); Assert.AreEqual(ObjKind.PullSlab, objects[3].Kind);
            Assert.AreEqual(PlaceTide.HallSlabB, objects[4].Id); Assert.AreEqual(ObjKind.PullSlab, objects[4].Kind);
            Assert.AreEqual(2, nodes);
            Assert.AreEqual(1, steles);
            Assert.GreaterOrEqual(breakables, 3);
            Assert.AreEqual(1, chests);
        }

        [Test]
        public void BudgetsHold()
        {
            Assert.LessOrEqual(PlaceTidePlan.NearTriangles, 60000);
            Assert.LessOrEqual(PlaceTidePlan.FarTriangles, 2000);
            float[] l = PlaceTidePlan.LightData;
            Assert.LessOrEqual(l.Length / 6, 6, "six lights at most");
            int shadows = 0;
            for (int i = 0; i < l.Length / 6; i++)
            {
                if (l[i * 6 + 5] > 0.5f) shadows++;
                Assert.GreaterOrEqual(l[i * 6 + 3], 8f); Assert.LessOrEqual(l[i * 6 + 3], 20f);
                Assert.GreaterOrEqual(l[i * 6 + 4], 1.2f); Assert.LessOrEqual(l[i * 6 + 4], 2.5f);
                Assert.IsFalse(PlaceTidePlan.Inside(new Vector3(l[i * 6], l[i * 6 + 1], l[i * 6 + 2]), 0f), "light " + i + " hangs in stone");
            }
            Assert.AreEqual(1, shadows, "one light with shadows");
            Assert.AreEqual(3, PlaceTidePlan.LampData.Length / 3, "jetty, wheel door, guardian door");
            Assert.AreEqual(0, PlaceTidePlan.SolidData.Length % PlaceTidePlan.SolidStride);
            Assert.LessOrEqual(PlaceTidePlan.SolidCount, 320);
            Assert.AreEqual(0, PlaceTidePlan.GlowData.Length % 12);
            // The whole place fits 160 m along +z and 70 m across.
            for (int i = 0; i < PlaceTidePlan.SolidCount; i++)
            {
                TideSolid s = PlaceTidePlan.Solid(i);
                if (s.Pitch != 0f) continue;
                Assert.LessOrEqual(Mathf.Abs(s.At.x), 35.5f, "solid " + i);
                Assert.GreaterOrEqual(s.At.z, -32.5f, "solid " + i);
                Assert.LessOrEqual(s.At.z, 153.5f, "solid " + i);
            }
        }

        [Test]
        public void SpotsLieWhereTheRoomsAreAndStaticsReset()
        {
            Assert.IsFalse(PlaceTidePlan.Blocked(PlaceTidePlan.GuardianSpawn), "the guardian wakes in stone");
            Assert.AreEqual(0f, GroundAt(PlaceTidePlan.ShortCutEnd.x, PlaceTidePlan.ShortCutEnd.z, 0f, null, "short cut end"), 0.01f);
            Assert.IsFalse(PlaceTidePlan.Blocked(PlaceTidePlan.ShortCutEnd));
            float h;
            Assert.IsTrue(PlaceTidePlan.Ground(PlaceTidePlan.ShrineSpot.x, PlaceTidePlan.ShrineSpot.z, PlaceTidePlan.ShrineSpot.y + 0.2f, 1f, out h));
            Assert.AreEqual(PlaceTidePlan.ShrineSpot.y, h, 0.1f);
            for (int i = 0; i < PlaceTidePlan.LampData.Length / 3; i++)
            {
                Vector3 lamp = new Vector3(PlaceTidePlan.LampData[i * 3], PlaceTidePlan.LampData[i * 3 + 1], PlaceTidePlan.LampData[i * 3 + 2]);
                Assert.IsFalse(PlaceTidePlan.Blocked(lamp), "he would wake in stone at lamp " + i);
                Assert.AreEqual(lamp.y, GroundAt(lamp.x, lamp.z, lamp.y, null, "lamp " + i), 0.01f);
            }
            Vector3 w = PlaceTidePlan.ToWorld(new Vector3(100f, 5f, 200f), 90f, new Vector3(0f, 0f, 10f));
            Assert.AreEqual(110f, w.x, 0.001f, "a quarter turn sends +z to +x");
            Assert.AreEqual(200f, w.z, 0.001f);
            Vector3 back = PlaceTidePlan.ToLocal(new Vector3(100f, 5f, 200f), 37f, PlaceTidePlan.ToWorld(new Vector3(100f, 5f, 200f), 37f, new Vector3(3f, -2f, 44f)));
            Assert.Less((back - new Vector3(3f, -2f, 44f)).magnitude, 0.001f);
            // Under the ground or not: what the place shows hangs on it.
            Assert.IsFalse(PlaceTidePlan.Under(PlaceTidePlan.GateOutside));
            Assert.IsFalse(PlaceTidePlan.Under(PlaceTidePlan.ShortCutEnd));
            Assert.IsTrue(PlaceTidePlan.Under(PlaceTidePlan.WheelCentre));
            Assert.IsTrue(PlaceTidePlan.Under(PlaceTidePlan.LiftFoot));
            PlaceTide.ResetStatics();
            Assert.IsFalse(PlaceTide.Standing);
            Assert.AreEqual(0, PlaceTide.SlabsIn);
            Assert.AreEqual(0, PlaceTide.StonesLit);
            Assert.IsFalse(PlaceTide.Strike(WarFamily.Void, Vector3.zero, 5f), "nothing stands, nothing is struck");
        }
    }
}
