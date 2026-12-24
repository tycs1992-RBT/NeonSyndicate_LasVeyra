using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The Veilwell as plain numbers: a man goes the way of the plan over the same solid boxes the game makes its
    /// colliders from, in the Veil and outside it (ramp, gate, shift, tower door, three mirror stairs, the wheel in
    /// both worlds, the hub down the well, hall door, breach hall, guardian's hall, shrine, side door, back round the
    /// plinth). Every step is low enough, every door 3 m wide, no shift drops him, the wheel can be solved from every
    /// state, and budgets, doors, rooms and objects are checked. Doors count as open here.
    /// </summary>
    public class PlaceWellTests
    {
        private const float Sample = 0.2f, RunSpeed = 8.2f, JumpUp = 5.3f, Gravity = 19.6f;

        private static Vector3 Route(int i, out int mode)
        {
            float[] r = PlaceWellPlan.RouteData;
            mode = Mathf.RoundToInt(r[i * 4 + 3]);
            return new Vector3(r[i * 4], r[i * 4 + 1], r[i * 4 + 2]);
        }

        private static float GroundAt(float x, float z, float from, WellState s, string what)
        {
            float h;
            Assert.IsTrue(PlaceWellPlan.Ground(x, z, from + PlaceWellPlan.StepHeight + 0.05f, 60f, s, out h), what + ": no floor under (" + x + ", " + from + ", " + z + ")");
            return h;
        }

        /// <summary>Walks from a to b on the floor: every step is low enough, nothing stands in the way, no gap, and he arrives at b's height.</summary>
        private static void Walk(Vector3 a, Vector3 b, WellState s, string what, float halfWidth)
        {
            float flat = Mathf.Sqrt((b.x - a.x) * (b.x - a.x) + (b.z - a.z) * (b.z - a.z));
            int n = Mathf.Max(1, Mathf.CeilToInt(flat / Sample));
            float y = a.y;
            Vector3 side = flat > 0.01f ? new Vector3(-(b.z - a.z) / flat, 0f, (b.x - a.x) / flat) : Vector3.zero;
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n, x = Mathf.Lerp(a.x, b.x, t), z = Mathf.Lerp(a.z, b.z, t);
                float h = GroundAt(x, z, y, s, what);
                Assert.LessOrEqual(Mathf.Abs(h - y), PlaceWellPlan.StepHeight, what + ": a step of " + (h - y) + " m at (" + x + ", " + z + ")");
                y = h;
                Assert.IsFalse(PlaceWellPlan.Blocked(new Vector3(x, y, z), s), what + ": stone in the way at (" + x + ", " + y + ", " + z + ")");
                if (halfWidth <= 0f) continue;
                Assert.IsFalse(PlaceWellPlan.Blocked(new Vector3(x, y, z) + side * (halfWidth - PlaceWellPlan.BodyRadius), s), what + ": narrower than " + halfWidth * 2f + " m at (" + x + ", " + z + ")");
                Assert.IsFalse(PlaceWellPlan.Blocked(new Vector3(x, y, z) - side * (halfWidth - PlaceWellPlan.BodyRadius), s), what + ": narrower than " + halfWidth * 2f + " m at (" + x + ", " + z + ")");
            }
            Assert.AreEqual(b.y, y, 0.06f, what + ": arrives at the wrong height");
        }

        [Test]
        public void TheWholeWayCanBeGoneInBothWorlds()
        {
            WellState s = PlaceWellPlan.Start();
            int legs = PlaceWellPlan.RouteData.Length / 4, mode;
            Vector3 at = Route(0, out mode);
            int shifts = 0, stairs = 0, rides = 0, doors = 0;
            for (int i = 1; i < legs; i++)
            {
                Vector3 to = Route(i, out mode);
                string what = "leg " + i;
                if (mode == 7 || mode == 8)
                {
                    // A shift where he stands: the plan only asks for it where the other world has a floor too.
                    s.Inner = mode == 7;
                    Assert.IsFalse(PlaceWellPlan.MustSetDown(to, s), what + ": the shift of the plan would set him down");
                    shifts++;
                }
                else if (mode == 6)
                {
                    Assert.IsFalse(s.Inner, what + ": the hub is only there outside the Veil");
                    Assert.IsTrue(PlaceWellPlan.OnHub(at, s.Hub), what + ": he does not stand on the hub");
                    s.Hub = to.y;
                    Assert.IsTrue(PlaceWellPlan.OnHub(to, s.Hub), what + ": the hub does not arrive under him");
                    rides++;
                }
                else
                {
                    Walk(at, to, s, what, mode == 4 ? 1.5f : 0f);
                    if (mode == 4) doors++;
                    if (mode >= 9 && mode <= 11)
                    {
                        // He stands at the foot of a stair: its mirror is within the reach of a strike, and Glass makes it grow.
                        int stair = mode - 9;
                        Assert.IsTrue(s.Inner, what + ": a mirror is only there in the Veil");
                        Assert.IsTrue(PlaceWellRules.Reaches(to + new Vector3(0f, 1.2f, 0f), 1.5f, PlaceWellPlan.Mirror(stair), PlaceWellRules.MirrorReach), what + ": the mirror is out of reach");
                        s.Grown |= 1 << stair;
                        stairs++;
                    }
                }
                at = to;
            }
            Assert.AreEqual(2, shifts, "one shift in at the foot, one shift back on the wheel");
            Assert.AreEqual(PlaceWellPlan.Stairs, stairs);
            Assert.AreEqual(1, rides);
            Assert.GreaterOrEqual(doors, 6, "the gate, the tower door and the four door stones are walked at 3 m width");
            Assert.Greater(PlaceWellRules.JumpReach(RunSpeed, JumpUp, Gravity), 3f, "the way never asks for more than a plain jump");
        }

        [Test]
        public void EveryStairStepIsLowAndDeepEnough()
        {
            Assert.LessOrEqual(PlaceWellPlan.StairRise, PlaceWellPlan.StepHeight);
            Assert.AreEqual(9f, PlaceWellPlan.StairRise * PlaceWellPlan.StairSteps, 0.001f, "a stair climbs one floor of 9 m");
            float mid = (PlaceWellPlan.StairInner + PlaceWellPlan.StairOuter) * 0.5f;
            Assert.GreaterOrEqual(PlaceWellPlan.StairDegrees * Mathf.Deg2Rad * mid, 0.5f, "a tread is at least half a metre deep where he walks");
            Assert.GreaterOrEqual(PlaceWellPlan.StairOuter - PlaceWellPlan.StairInner, 1.2f, "a tread is at least 1.2 m wide");
        }

        [Test]
        public void TheTowerIsOnlySolidInTheVeil()
        {
            WellState outside = PlaceWellPlan.Start(), inner = PlaceWellPlan.Start();
            inner.Inner = true;
            Vector3 wall = PlaceWellPlan.Round(0f, (PlaceWellPlan.TowerInner + PlaceWellPlan.TowerOuter) * 0.5f, 4f);
            Assert.IsTrue(PlaceWellPlan.Inside(wall, 0f, inner), "in the Veil the wall of the tower is stone");
            Assert.IsFalse(PlaceWellPlan.Inside(wall, 0f, outside), "outside the Veil there is no tower");
            float h;
            Vector3 first = PlaceWellPlan.Round(200f, 4.2f, 9f);
            Assert.IsTrue(PlaceWellPlan.Ground(first.x, first.z, 10f, 3f, inner, out h) && Mathf.Abs(h - 9f) < 0.05f, "the first floor is there in the Veil");
            Assert.IsFalse(PlaceWellPlan.Ground(first.x, first.z, 10f, 3f, outside, out h), "the first floor is not there outside");
            // The hub of the wheel is the floor that is only real outside.
            Assert.IsTrue(PlaceWellPlan.Ground(PlaceWellPlan.LiftHead.x, PlaceWellPlan.LiftHead.z, 28f, 3f, outside, out h) && Mathf.Abs(h - 27f) < 0.05f);
            Assert.IsFalse(PlaceWellPlan.Ground(PlaceWellPlan.LiftHead.x, PlaceWellPlan.LiftHead.z, 28f, 3f, inner, out h));
            // A stair is air until it has grown.
            Vector3 tread = PlaceWellPlan.Round(PlaceWellPlan.StairData[0] + 10.5f * PlaceWellPlan.StairDegrees, 6.7f, PlaceWellPlan.StairData[1]);
            Assert.IsFalse(PlaceWellPlan.Ground(tread.x, tread.z, 4f, 3.5f, inner, out h));
            inner.Grown = 1;
            Assert.IsTrue(PlaceWellPlan.Ground(tread.x, tread.z, 4f, 3.5f, inner, out h));
        }

        [Test]
        public void AShiftNeverDropsHim()
        {
            // Everywhere a man can stand in one world, the other world either holds him within 1.6 m or the place sets him down.
            int checkedSpots = 0, setDown = 0;
            for (int world = 0; world < 2; world++)
            {
                WellState here = new WellState { Inner = world == 1, Grown = PlaceWellPlan.AllStairs, Hub = PlaceWellPlan.LiftHead.y };
                WellState there = here;
                there.Inner = !here.Inner;
                for (float y = 0f; y <= 27.01f; y += 0.9f)
                    for (float deg = 0f; deg < 360f; deg += 15f)
                        for (float r = 0.5f; r < 19f; r += 0.9f)
                        {
                            Vector3 p = PlaceWellPlan.Round(deg, r, y);
                            float h;
                            if (!PlaceWellPlan.Ground(p.x, p.z, y + 0.45f, 0.9f, here, out h)) continue;
                            Vector3 feet = new Vector3(p.x, h, p.z);
                            if (PlaceWellPlan.Blocked(feet, here)) continue;
                            checkedSpots++;
                            if (PlaceWellPlan.MustSetDown(feet, there)) { setDown++; continue; }
                            float under;
                            Assert.IsTrue(PlaceWellPlan.Ground(feet.x, feet.z, feet.y + 0.45f, PlaceWellPlan.DropAllowed + 0.45f, there, out under), "a shift at " + feet + " would drop him");
                            Assert.IsFalse(PlaceWellPlan.Blocked(feet, there), "a shift at " + feet + " would leave him in stone");
                        }
            }
            Assert.Greater(checkedSpots, 500);
            Assert.Greater(setDown, 20, "the floors of the tower and the hub are places where he is set down");
            // The spot he is set down on is free and has a floor in both worlds.
            for (int world = 0; world < 2; world++)
            {
                WellState s = new WellState { Inner = world == 1, Grown = 0, Hub = PlaceWellPlan.LiftHead.y };
                Assert.IsFalse(PlaceWellPlan.MustSetDown(PlaceWellPlan.FootSpot, s));
                Assert.IsFalse(PlaceWellPlan.Blocked(PlaceWellPlan.FootSpot, s));
            }
        }

        [Test]
        public void TheWheelOpensWithTheFamilyThatBeatsEachCrystal()
        {
            for (int i = 0; i < PlaceWellRules.Sockets; i++)
            {
                Assert.AreEqual(PlaceWellRules.SocketFamily(i), GauntletRules.Beats(PlaceWellRules.Wakes(i)), "socket " + i + " opens with the family that beats it");
                Assert.AreNotEqual(PlaceWellRules.SocketFamily(i), PlaceWellRules.Wakes(i));
            }
            int veil = 0;
            for (int i = 0; i < PlaceWellRules.Sockets; i++) if (PlaceWellRules.VeilOnly(i)) veil++;
            Assert.AreEqual(2, veil, "two sockets are seen only in the Veil");
        }

        [Test]
        public void TheWheelCanBeSolvedFromEveryStateAndNeverLocks()
        {
            WarFamily[] all = { WarFamily.Ember, WarFamily.Storm, WarFamily.Void, WarFamily.Glass };
            for (int start = 0; start < PlaceWellRules.AllLit; start++)
                for (int world = 0; world < 2; world++)
                {
                    // Breadth first over (lit, world): every state reaches the solved wheel.
                    Queue<int> open = new Queue<int>();
                    HashSet<int> seen = new HashSet<int>();
                    open.Enqueue(start * 2 + world);
                    seen.Add(start * 2 + world);
                    bool solved = false;
                    while (open.Count > 0 && !solved)
                    {
                        int state = open.Dequeue(), lit = state / 2;
                        bool inner = state % 2 == 1;
                        if (seen.Add(lit * 2 + (inner ? 0 : 1))) open.Enqueue(lit * 2 + (inner ? 0 : 1));
                        for (int s = 0; s < PlaceWellRules.Sockets && !solved; s++)
                            for (int f = 0; f < all.Length; f++)
                            {
                                int next = lit;
                                WellAnswer answer = PlaceWellRules.Strike(ref next, s, all[f], inner);
                                if (answer == WellAnswer.Wrong || answer == WellAnswer.Nothing) Assert.AreEqual(lit, next, "a wrong strike changes nothing");
                                if (answer == WellAnswer.Solved) { solved = true; break; }
                                if (seen.Add(next * 2 + (inner ? 1 : 0))) open.Enqueue(next * 2 + (inner ? 1 : 0));
                            }
                    }
                    Assert.IsTrue(solved, "from lit " + start + " in world " + world + " the wheel cannot be solved");
                    // The reset is always there, and from the dark wheel it can be solved too.
                    int dark = start;
                    PlaceWellRules.Still(ref dark);
                    Assert.AreEqual(0, dark);
                }
            int done = PlaceWellRules.AllLit;
            Assert.IsFalse(PlaceWellRules.Still(ref done), "a solved wheel stays solved");
            Assert.AreEqual(PlaceWellRules.AllLit, done);
            // A crystal of the other world cannot be struck: he must shift.
            int none = 0;
            Assert.AreEqual(WellAnswer.Nothing, PlaceWellRules.Strike(ref none, 1, PlaceWellRules.Wakes(1), false));
            Assert.AreEqual(WellAnswer.Lit, PlaceWellRules.Strike(ref none, 1, PlaceWellRules.Wakes(1), true));
        }

        [Test]
        public void TheResetAndEverySocketAreInReachOnTheWheelFloor()
        {
            for (int world = 0; world < 2; world++)
            {
                WellState s = new WellState { Inner = world == 1, Grown = PlaceWellPlan.AllStairs, Hub = PlaceWellPlan.LiftHead.y };
                for (int i = 0; i < PlaceWellRules.Sockets; i++)
                {
                    Vector3 stand = PlaceWellPlan.Round(PlaceWellPlan.SocketDegrees(i), 5.1f, PlaceWellPlan.WheelFloor);
                    Assert.IsFalse(PlaceWellPlan.Blocked(stand, s), "no room to stand before socket " + i);
                    Assert.IsTrue(PlaceWellRules.Reaches(stand + new Vector3(0f, 1.2f, 0f), 1.5f, PlaceWellPlan.Socket(i) + new Vector3(0f, 1.6f, 0f), PlaceWellRules.SocketReach), "socket " + i + " is out of reach");
                }
                Vector3 still = PlaceWellPlan.Round(22.5f, 5.3f, PlaceWellPlan.WheelFloor);
                Assert.IsFalse(PlaceWellPlan.Blocked(still, s));
                Assert.IsTrue(PlaceWellRules.Reaches(still + new Vector3(0f, 1.2f, 0f), 1.5f, PlaceWellPlan.StillAt, PlaceWellRules.StillReach), "the still stone is out of reach");
            }
        }

        [Test]
        public void TheStonesHumWhenHeShouldShift()
        {
            Vector3 foot = PlaceWellPlan.FootSpot, wheel = PlaceWellPlan.Round(200f, 5f, PlaceWellPlan.WheelFloor);
            Assert.IsTrue(PlaceWellRules.ShouldShift(foot, false, 0), "outside at the foot of the tower that is not there");
            Assert.IsFalse(PlaceWellRules.ShouldShift(foot, true, 0), "in the Veil the tower stands: climb it");
            Assert.IsFalse(PlaceWellRules.ShouldShift(wheel, true, 0), "in the Veil on the wheel two crystals wait");
            Assert.IsTrue(PlaceWellRules.ShouldShift(wheel, true, 2 | 8), "both Veil sockets are open: the rest is outside");
            Assert.IsTrue(PlaceWellRules.ShouldShift(wheel, false, 1 | 4), "both outside sockets are open: the rest is in the Veil");
            Assert.IsFalse(PlaceWellRules.ShouldShift(wheel, false, PlaceWellRules.AllLit));
            Assert.IsFalse(PlaceWellRules.ShouldShift(new Vector3(0f, 0f, -30f), false, 0), "far from the ring nothing hums");
        }

        [Test]
        public void BudgetsDoorsRoomsAndObjectsAreAsOrdered()
        {
            Assert.LessOrEqual(PlaceWellPlan.NearTriangles, 60000);
            Assert.LessOrEqual(PlaceWellPlan.OutsideTriangles, PlaceWellPlan.NearTriangles);
            Assert.LessOrEqual(PlaceWellPlan.FarTriangles, 2000);
            Assert.AreEqual(6, PlaceWellPlan.LightData.Length / 6, "six lamps");
            int shadows = 0;
            for (int i = 0; i < 6; i++)
            {
                if (PlaceWellPlan.LightData[i * 6 + 5] > 0.5f) shadows++;
                Assert.That(PlaceWellPlan.LightData[i * 6 + 4], Is.InRange(1.2f, 2.5f));
                Assert.That(PlaceWellPlan.LightData[i * 6 + 3], Is.InRange(8f, 20f));
            }
            Assert.AreEqual(1, shadows, "one lamp with shadows");
            Assert.AreEqual(5, PlaceWellPlan.DoorData.Length / 6);
            for (int i = 1; i < 5; i++) Assert.GreaterOrEqual(Mathf.Max(PlaceWellPlan.DoorData[i * 6 + 3], PlaceWellPlan.DoorData[i * 6 + 5]), 3f, "door " + i + " is 3 m wide");
            // Ceilings: 4 m and more of air over the middle of every room and over every floor of the tower.
            WellState inner = new WellState { Inner = true, Grown = PlaceWellPlan.AllStairs, Hub = PlaceWellPlan.LiftHead.y };
            Vector3[] rooms = { PlaceWellPlan.BreachCentre + new Vector3(4f, 0f, 0f), PlaceWellPlan.GuardianCentre + new Vector3(5f, 0f, 0f), new Vector3(2.5f, 0f, 116f), PlaceWellPlan.Round(200f, 4.2f, 0f), PlaceWellPlan.Round(200f, 4.2f, 9f), PlaceWellPlan.Round(100f, 4.2f, 18f) };
            for (int i = 0; i < rooms.Length; i++)
                for (float y = 0.6f; y < 4f; y += 0.4f) Assert.IsFalse(PlaceWellPlan.Inside(rooms[i] + new Vector3(0f, y, 0f), 0f, inner), "room " + i + " is lower than 4 m");
            // Nothing of the place lies under its plinth top, which stands on the highest ground: no hole in the land is needed.
            for (int i = 0; i < PlaceWellPlan.RouteData.Length / 4; i++) Assert.GreaterOrEqual(PlaceWellPlan.RouteData[i * 4 + 1], -10f);
            // The whole place fits 160 m along and 70 m across.
            float lo = float.MaxValue, hi = float.MinValue, wide = 0f;
            for (int i = 0; i < PlaceWellPlan.SolidCount; i++)
            {
                WellSolid s = PlaceWellPlan.Solid(i);
                float reach = Mathf.Max(s.Size.x, s.Size.z) * 0.5f;
                lo = Mathf.Min(lo, s.At.z - reach); hi = Mathf.Max(hi, s.At.z + reach);
                wide = Mathf.Max(wide, Mathf.Abs(s.At.x) + Mathf.Min(reach, 25f));
            }
            Assert.LessOrEqual(hi - lo, 160f);
            Assert.LessOrEqual(wide * 2f, 70f);
            HashSet<int> ids = new HashSet<int>();
            ObjSpot[] objects = PlaceWellPlan.Objects();
            for (int i = 0; i < objects.Length; i++)
            {
                Assert.That(objects[i].Id, Is.InRange(6000, 6999));
                Assert.IsTrue(ids.Add(objects[i].Id), "object id " + objects[i].Id + " twice");
            }
        }

        [Test]
        public void SpotsTurnWithThePlaceAndStaticsReset()
        {
            Vector3 origin = new Vector3(760f, 12f, 1440f);
            for (float yaw = 0f; yaw < 360f; yaw += 77f)
            {
                Vector3 world = PlaceWellPlan.ToWorld(origin, yaw, PlaceWellPlan.GuardianCentre);
                Vector3 back = PlaceWellPlan.ToLocal(origin, yaw, world);
                Assert.Less((back - PlaceWellPlan.GuardianCentre).magnitude, 0.001f);
            }
            PlaceSite site = new PlaceSite { Id = PlaceId.Well, Name = "The Veilwell", Family = WarFamily.Glass, Origin = origin, Yaw = 30f, Done = false };
            PlaceParts parts = new PlaceParts();
            PlaceWell.FillSpots(site, parts);
            Assert.Less((parts.BreachCentre - PlaceWellPlan.ToWorld(origin, 30f, PlaceWellPlan.BreachCentre)).magnitude, 0.001f);
            Assert.AreEqual(PlaceWellPlan.Objects().Length, parts.Objects.Count);
            Assert.AreEqual(3, parts.Lamps.Length);
            int heard = 0;
            PlaceWell.WheelSolved += () => heard++;
            PlaceWell.StairGrown += stair => heard++;
            PlaceWell.SetDown += () => heard++;
            PlaceWell.ResetStatics();
            Assert.AreEqual(0, heard);
            Assert.IsFalse(PlaceWell.Standing);
            Assert.AreEqual(0, PlaceWell.SocketsLit);
        }
    }
}
