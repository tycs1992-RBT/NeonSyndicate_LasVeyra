using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The Stormcage Spire as plain numbers: a man goes the way of the plan over the same solid boxes the game makes its
    /// colliders from (gate, lift, porch, ladders, ledges, two anchor rings, wheel room, hoist, breach room, top ring,
    /// shrine bay, sled, ground). Every climb is within his reach, every ride ends level, every pull is free of iron,
    /// the wheel of the engines can be solved from every state, and budgets, doors, rooms and objects are checked.
    /// Doors count as open here.
    /// </summary>
    public class PlaceCageTests
    {
        private const float Sample = 0.2f, RunSpeed = 8.2f, JumpUp = 5.3f, Gravity = 19.6f;

        private static CageSolid[] Movers(int lift, int hoist, int sled)
        {
            int[] stop = { lift, hoist, sled };
            CageSolid[] more = new CageSolid[PlaceCagePlan.Movers * 3];
            for (int m = 0; m < PlaceCagePlan.Movers; m++)
            {
                Vector3 top = PlaceCagePlan.Stop(m, stop[m]);
                more[m * 3] = PlaceCagePlan.MoverFloor(top);
                more[m * 3 + 1] = PlaceCagePlan.MoverRailBox(m, top, 0);
                more[m * 3 + 2] = PlaceCagePlan.MoverRailBox(m, top, 1);
            }
            return more;
        }

        private static Vector3 Route(int i, out int mode)
        {
            float[] r = PlaceCagePlan.RouteData;
            mode = Mathf.RoundToInt(r[i * 4 + 3]);
            return new Vector3(r[i * 4], r[i * 4 + 1], r[i * 4 + 2]);
        }

        private static float GroundAt(float x, float z, float from, CageSolid[] more, string what)
        {
            float h;
            Assert.IsTrue(PlaceCagePlan.Ground(x, z, from + PlaceCagePlan.StepHeight + 0.05f, 60f, more, out h), what + ": no floor under (" + x + ", " + from + ", " + z + ")");
            return h;
        }

        /// <summary>Walks from a to b on the floor: every step is low enough, nothing stands in the way, no gap, and he arrives at b's height.</summary>
        private static void Walk(Vector3 a, Vector3 b, CageSolid[] more, string what, float halfWidth)
        {
            float flat = Mathf.Sqrt((b.x - a.x) * (b.x - a.x) + (b.z - a.z) * (b.z - a.z));
            int n = Mathf.Max(1, Mathf.CeilToInt(flat / Sample));
            float y = a.y;
            Vector3 side = flat > 0.01f ? new Vector3(-(b.z - a.z) / flat, 0f, (b.x - a.x) / flat) : Vector3.zero;
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n, x = Mathf.Lerp(a.x, b.x, t), z = Mathf.Lerp(a.z, b.z, t);
                float h = GroundAt(x, z, y, more, what);
                Assert.LessOrEqual(Mathf.Abs(h - y), PlaceCagePlan.StepHeight, what + ": a step or a gap of " + (h - y) + " m at (" + x + ", " + z + ")");
                y = h;
                Assert.IsFalse(PlaceCagePlan.Blocked(new Vector3(x, y, z), more), what + ": iron in the way at (" + x + ", " + y + ", " + z + ")");
                if (halfWidth <= 0f) continue;
                Assert.IsFalse(PlaceCagePlan.Blocked(new Vector3(x, y, z) + side * (halfWidth - PlaceCagePlan.BodyRadius), more), what + ": narrower than " + halfWidth * 2f + " m at (" + x + ", " + z + ")");
                Assert.IsFalse(PlaceCagePlan.Blocked(new Vector3(x, y, z) - side * (halfWidth - PlaceCagePlan.BodyRadius), more), what + ": narrower than " + halfWidth * 2f + " m at (" + x + ", " + z + ")");
            }
            Assert.AreEqual(b.y, y, 0.06f, what + ": arrives at the wrong height");
        }

        /// <summary>
        /// A climb as the hero really climbs: the wall is within his reach from where he stands, it is unbroken up to its
        /// edge, the air before it is free all the way up (no roof juts out over him), and the ledge on top is deep
        /// enough to mantle onto.
        /// </summary>
        private static void Climb(Vector3 a, Vector3 b, CageSolid[] more, string what)
        {
            Assert.AreEqual(a.y, GroundAt(a.x, a.z, a.y, more, what), 0.06f, what + ": he does not stand at the foot");
            Vector3 flat = new Vector3(b.x - a.x, 0f, b.z - a.z);
            float far = flat.magnitude;
            Assert.Greater(far, 0.3f, what);
            Assert.LessOrEqual(far, FreeRunRules.ClimbReach + FreeRunRules.MantleInset + 0.05f, what + ": the top is too far in");
            Vector3 dir = flat / far;
            for (float y = a.y + 0.6f; y < b.y - 0.15f; y += 0.25f)
            {
                float face = -1f;
                for (float d = PlaceCagePlan.BodyRadius; d <= FreeRunRules.ClimbReach + 0.01f && face < 0f; d += 0.05f)
                    if (PlaceCagePlan.Inside(new Vector3(a.x, y, a.z) + dir * d, 0f, more)) face = d;
                Assert.GreaterOrEqual(face, 0f, what + ": the wall is broken or out of reach at height " + y);
                Assert.GreaterOrEqual(face, 0.4f, what + ": no free air before the wall at height " + y);
            }
            for (float y = a.y + 0.1f; y < b.y + 0.2f; y += 0.25f)
                Assert.IsFalse(PlaceCagePlan.Blocked(new Vector3(a.x, y, a.z), more), what + ": iron over his head at height " + y);
            Assert.AreEqual(b.y, GroundAt(b.x, b.z, b.y, more, what), 0.06f, what + ": no ledge on top");
            Assert.IsFalse(PlaceCagePlan.Blocked(b, more), what + ": no room on the ledge");
            Vector3 deep = b + dir * 0.3f;
            Assert.AreEqual(b.y, GroundAt(deep.x, deep.z, b.y, more, what), 0.06f, what + ": the ledge is not deep enough");
        }

        [Test]
        public void TheWayOfThePlanCanBeGone()
        {
            int count = PlaceCagePlan.RouteCount, mode;
            int[] stop = { 0, 1, 0 };
            CageSolid[] more = Movers(stop[0], stop[1], stop[2]);
            Vector3 at = Route(0, out mode);
            Assert.AreEqual(at.y, GroundAt(at.x, at.z, at.y, more, "start"), 0.06f);
            int climbs = 0, rides = 0, pulls = 0, doors = 0;
            bool breachSeen = false;
            for (int i = 1; i < count; i++)
            {
                Vector3 to = Route(i, out mode);
                string what = "leg " + i + " (" + at + " to " + to + ")";
                switch (mode)
                {
                    case 0: Walk(at, to, more, what, 0f); break;
                    case 4: Walk(at, to, more, what, 1.1f); doors++; break;
                    case 1: Climb(at, to, more, what); climbs++; break;
                    case 2:
                    {
                        // A ride: he stands on a runner at its stop, the way to its next stop is free, and it ends level.
                        rides++;
                        int m = -1;
                        for (int k = 0; k < PlaceCagePlan.Movers; k++) if (PlaceCagePlan.OnMover(at, PlaceCagePlan.Stop(k, stop[k]))) m = k;
                        Assert.GreaterOrEqual(m, 0, what + ": he does not stand on a runner");
                        int next = m == PlaceCagePlan.Hoist ? PlaceCageRules.HoistNext(stop[m], breachSeen) : PlaceCageRules.Other(stop[m]);
                        Vector3 from = PlaceCagePlan.Stop(m, stop[m]), end = PlaceCagePlan.Stop(m, next);
                        Assert.Less((end - from - (to - at)).magnitude, 0.01f, what + ": the runner does not go there by its own rule");
                        float far = (end - from).magnitude;
                        for (float d = 0f; d <= far; d += 0.4f)
                        {
                            Vector3 top = Vector3.MoveTowards(from, end, d), feet = top + (at - from);
                            Assert.IsFalse(PlaceCagePlan.Blocked(feet, null), what + ": iron in the way of the ride at " + feet);
                            Assert.IsFalse(PlaceCagePlan.Inside(top + new Vector3(0f, -0.15f, 0f), -0.02f, null), what + ": the runner goes through iron at " + top);
                        }
                        stop[m] = next;
                        more = Movers(stop[0], stop[1], stop[2]);
                        Assert.AreEqual(to.y, GroundAt(to.x, to.z, to.y, more, what), 0.06f, what + ": the ride does not end level");
                        break;
                    }
                    case 3:
                    {
                        // The pull of an anchor ring: he stands under it within its reach, nothing is in the way, and it sets him on the porch.
                        pulls++;
                        int ring = (to - PlaceCagePlan.Ring(0, 3)).magnitude < 0.01f ? 0 : 1;
                        Assert.Less((to - PlaceCagePlan.Ring(ring, 3)).magnitude, 0.01f, what + ": no ring pulls there");
                        Assert.Less((at - PlaceCagePlan.Ring(ring, 0)).magnitude, PlaceCageRules.RingStand, what + ": he does not stand under the ring");
                        Assert.IsTrue(PlaceCageRules.Reaches(at + Vector3.up * 1.3f, 1.5f, PlaceCagePlan.Ring(ring, 4), PlaceCageRules.RingReach), what + ": the ring is out of reach");
                        Assert.IsFalse(PlaceCagePlan.Inside(PlaceCagePlan.Ring(ring, 4), 0.2f, null), what + ": the ring hangs in iron");
                        float length = PlaceCagePlan.PullLength(ring, at);
                        for (float d = 0f; d <= length; d += 0.25f)
                            Assert.IsFalse(PlaceCagePlan.Blocked(PlaceCagePlan.PullAt(ring, at, d), more), what + ": iron in the pull at " + PlaceCagePlan.PullAt(ring, at, d));
                        Assert.Less((PlaceCagePlan.PullAt(ring, at, length) - to).magnitude, 0.001f);
                        float land = GroundAt(to.x, to.z, to.y, more, what);
                        Assert.LessOrEqual(to.y - land, 0.12f, what + ": he is dropped from too high");
                        to.y = land;
                        break;
                    }
                    default: Assert.Fail(what + ": unknown way of going " + mode); break;
                }
                at = to;
                if ((at - PlaceCagePlan.BreachCentre).magnitude < 0.1f) breachSeen = true;
            }
            Assert.AreEqual(6, climbs, "two ladders, and two ledges of each collar");
            Assert.AreEqual(4, rides, "lift, hoist down, hoist up, sled");
            Assert.AreEqual(2, pulls);
            Assert.GreaterOrEqual(doors, 5, "gate, wheel door, dock, shrine door, sled gate");
            Assert.IsTrue(breachSeen);
            Assert.Less((at - PlaceCagePlan.ShortCutEnd).magnitude, 0.01f, "the way ends at the foot of the sled");
            // The plain running jump of the hero: the way never asks for more than a step.
            Assert.Greater(PlaceCageRules.JumpReach(0f, RunSpeed, JumpUp, Gravity), 4f);
            Assert.AreEqual(0f, PlaceCageRules.JumpReach(2f, RunSpeed, JumpUp, Gravity), 0.001f, "he cannot jump two metres up: the ledges are climbs");
        }

        [Test]
        public void TheWheelCanBeSolvedFromEveryState()
        {
            WarFamily[] all = { WarFamily.Ember, WarFamily.Glass, WarFamily.Storm, WarFamily.Void };
            WarFamily[] shows = { WarFamily.Void, WarFamily.Glass, WarFamily.Void }, wants = { WarFamily.Storm, WarFamily.Ember, WarFamily.Storm };
            for (int i = 0; i < PlaceCageRules.Engines; i++)
            {
                Assert.AreEqual(shows[i], PlaceCagePlan.EngineShows(i), "engine " + i);
                Assert.AreEqual(wants[i], PlaceCagePlan.EngineWants(i), "engine " + i);
                Assert.AreEqual(PlaceCagePlan.EngineWants(i), PlaceCageRules.Beater(PlaceCagePlan.EngineShows(i)), "engine " + i + " wants the family that beats what it shows");
                Assert.AreEqual(PlaceCagePlan.EngineShows(i), GauntletRules.Beats(PlaceCagePlan.EngineWants(i)), "the same rule as the battle");
            }
            // Every state one can get into by any strikes, the breaker and waiting.
            List<CageWheel> open = new List<CageWheel> { new CageWheel() };
            HashSet<int> seen = new HashSet<int> { 0 };
            for (int n = 0; n < open.Count; n++)
            {
                CageWheel w = open[n];
                // From here: strike the engine whose turn it is with what it asks for, three strikes at most, no reset needed.
                CageWheel go = w;
                for (int k = 0; k < PlaceCageRules.Engines && !go.Solved; k++)
                {
                    int next = PlaceCageRules.Next(go);
                    CageAnswer answer = PlaceCageRules.Strike(ref go, next, PlaceCagePlan.EngineWants(next), PlaceCagePlan.EngineShows(next));
                    Assert.IsTrue(answer == CageAnswer.Woke || answer == CageAnswer.Solved, "state " + w.Lit + ": the right strike did nothing");
                }
                Assert.IsTrue(go.Solved, "state " + w.Lit + " cannot be solved");
                Assert.AreEqual(-1, PlaceCageRules.Next(go));
                // The breaker always makes it dark again, and an armed pulse goes with it.
                CageWheel still = w;
                PlaceCageRules.Still(ref still);
                Assert.AreEqual(w.Solved ? PlaceCageRules.AllLit : 0, still.Lit);
                if (!w.Solved) Assert.AreEqual(0f, still.Pulse);
                for (int e = -1; e <= PlaceCageRules.Engines; e++)
                    for (int f = 0; f < all.Length; f++)
                    {
                        CageWheel t = w;
                        CageAnswer answer = e < 0 ? CageAnswer.Nothing : e == PlaceCageRules.Engines ? CageAnswer.Nothing : PlaceCageRules.Strike(ref t, e, all[f], PlaceCagePlan.EngineShows(e));
                        if (e < 0) PlaceCageRules.Still(ref t);
                        if (e == PlaceCageRules.Engines) PlaceCageRules.Tick(ref t, 1f);
                        if (answer == CageAnswer.Wrong)
                        {
                            // A wrong strike is seen coming for 0.8 s, lands once, and takes nothing that was won.
                            Assert.AreEqual(w.Lit, t.Lit);
                            Assert.AreEqual(PlaceCageRules.PulseSeconds, t.Pulse, 0.001f);
                            CageWheel p = t;
                            Assert.IsFalse(PlaceCageRules.Tick(ref p, 0.79f));
                            Assert.IsTrue(PlaceCageRules.Tick(ref p, 0.02f));
                            Assert.IsFalse(PlaceCageRules.Tick(ref p, 5f));
                        }
                        if (answer == CageAnswer.Soft) Assert.AreEqual(w.Lit, t.Lit, "a strike out of turn changes nothing");
                        Assert.GreaterOrEqual(t.Lit, w.Solved ? PlaceCageRules.AllLit : 0);
                        int key = t.Lit | (t.Pulse > 0f ? 8 | (t.PulseAt << 4) : 0);
                        if (seen.Add(key)) open.Add(t);
                    }
            }
            Assert.GreaterOrEqual(seen.Count, 8, "dark, one, two, solved, each with and without an armed pulse");
            Assert.AreEqual(0.8f, PlaceCageRules.PulseSeconds, 0.001f);
            Assert.AreEqual(20f, PlaceCageRules.PulseDamage, 0.001f);
            // Every engine and the breaker can be struck from a free spot on the floor of the wheel room.
            float floor = PlaceCagePlan.Floors[2];
            for (int i = 0; i < PlaceCageRules.Engines; i++)
            {
                Vector3 stand = PlaceCagePlan.EngineFoot(i) + PlaceCagePlan.EngineOut(i) * 3.2f;
                Assert.AreEqual(floor, GroundAt(stand.x, stand.z, floor, null, "before engine " + i), 0.01f);
                Assert.IsFalse(PlaceCagePlan.Blocked(stand, null), "no room before engine " + i);
                Assert.IsTrue(PlaceCageRules.Reaches(stand + Vector3.up * 1.3f, 1.5f, PlaceCagePlan.EngineHub(i), PlaceCageRules.EngineReach), "engine " + i + " is out of reach");
                Assert.IsFalse(PlaceCageRules.Reaches(stand + Vector3.up * 1.3f, 1.5f, PlaceCagePlan.BreakerAt, PlaceCageRules.BreakerReach), "a strike on engine " + i + " also hits the breaker");
                for (int j = 0; j < i; j++) Assert.Greater((PlaceCagePlan.EngineHub(i) - PlaceCagePlan.EngineHub(j)).magnitude, 2f * PlaceCageRules.EngineReach, "engines " + i + " and " + j + " stand too close");
            }
            Vector3 lamp = new Vector3(PlaceCagePlan.LampData[6], PlaceCagePlan.LampData[7], PlaceCagePlan.LampData[8]);
            Assert.IsTrue(PlaceCageRules.Reaches(lamp + Vector3.up * 1.3f, 1.5f, PlaceCagePlan.BreakerAt, PlaceCageRules.BreakerReach + 2.5f), "the breaker stands by the way in");
            Vector3 hand = PlaceCagePlan.BreakerAt + (new Vector3(0f, PlaceCagePlan.BreakerAt.y, PlaceCagePlan.Axis.z) - PlaceCagePlan.BreakerAt).normalized * 1.3f;
            hand.y = floor;
            Assert.IsFalse(PlaceCagePlan.Blocked(hand, null), "no room at the breaker");
            Assert.IsTrue(PlaceCageRules.Reaches(hand + Vector3.up * 1.3f, 1.5f, PlaceCagePlan.BreakerAt, PlaceCageRules.BreakerReach));
        }

        [Test]
        public void RulesOfTheMachineHold()
        {
            Assert.IsTrue(PlaceCageRules.Wakes(WarFamily.Storm));
            Assert.IsFalse(PlaceCageRules.Wakes(WarFamily.Void));
            Assert.IsTrue(PlaceCageRules.Pulls(WarFamily.Void)); Assert.IsTrue(PlaceCageRules.Pulls(WarFamily.Storm));
            Assert.IsFalse(PlaceCageRules.Pulls(WarFamily.Ember)); Assert.IsFalse(PlaceCageRules.Pulls(WarFamily.Glass));
            // The hoist: wheel room to breach room and back; the top ring only once the breach room is won; from the top always down.
            Assert.AreEqual(0, PlaceCageRules.HoistNext(1, false)); Assert.AreEqual(1, PlaceCageRules.HoistNext(0, false));
            Assert.AreEqual(2, PlaceCageRules.HoistNext(0, true)); Assert.AreEqual(2, PlaceCageRules.HoistNext(1, true));
            Assert.AreEqual(1, PlaceCageRules.HoistNext(2, true)); Assert.AreEqual(1, PlaceCageRules.HoistNext(2, false));
            // Lightning every twenty seconds; the ring runs down after the bolt and is gone before the next.
            Assert.AreEqual(20f, PlaceCageRules.StrikeEvery, 0.001f);
            Assert.AreEqual(-1f, PlaceCageRules.RingDown(0.1f));
            Assert.AreEqual(0f, PlaceCageRules.RingDown(PlaceCageRules.BoltSeconds), 0.001f);
            Assert.AreEqual(1f, PlaceCageRules.RingDown(PlaceCageRules.BoltSeconds + PlaceCageRules.RingSeconds), 0.001f);
            Assert.AreEqual(-1f, PlaceCageRules.RingDown(10f));
            // The socket is struck from before the gate; the coils from the floor of the top ring.
            Assert.IsTrue(PlaceCageRules.Reaches(new Vector3(1.5f, 1.3f, 1.5f), 1.5f, PlaceCagePlan.SocketAt, PlaceCageRules.SocketReach));
            Assert.IsFalse(PlaceCagePlan.Blocked(new Vector3(1.5f, 0f, 1.5f), null));
            Vector3[] coils = { PlaceCagePlan.CoilA, PlaceCagePlan.CoilB };
            for (int i = 0; i < 2; i++)
            {
                Vector3 stand = coils[i] + (PlaceCagePlan.GuardianCentre - coils[i]).normalized * 1.4f;
                Assert.IsFalse(PlaceCagePlan.Blocked(stand, null), "no room at coil " + i);
                Assert.IsTrue(PlaceCageRules.Reaches(stand + Vector3.up * 1.3f, 1.5f, coils[i] + new Vector3(0f, 1.4f, 0f), PlaceCageRules.CoilReach));
                Assert.Less((coils[i] - PlaceCagePlan.GuardianCentre).magnitude, PlaceCagePlan.Radii[3] - 1.5f, "coil " + i + " stands outside the guardian's ring");
            }
            // Runners: where each waits is a stop, and the pull of a ring is one unbroken way.
            Assert.AreEqual(PlaceCagePlan.LiftFoot, PlaceCagePlan.Stop(PlaceCagePlan.Lift, 0)); Assert.AreEqual(PlaceCagePlan.SledFoot, PlaceCagePlan.Stop(PlaceCagePlan.Sled, 1));
            Assert.AreEqual(PlaceCagePlan.Floors[2], PlaceCagePlan.Stop(PlaceCagePlan.Hoist, 1).y, 0.001f);
            for (int i = 0; i < 2; i++)
            {
                Vector3 from = PlaceCagePlan.Ring(i, 0);
                float length = PlaceCagePlan.PullLength(i, from);
                Assert.Less(length / PlaceCageRules.PullSpeed, 1.6f, "the pull of ring " + i + " takes too long");
                Assert.AreEqual(from, PlaceCagePlan.PullAt(i, from, 0f));
                for (float d = 0.25f; d <= length; d += 0.25f) Assert.Less((PlaceCagePlan.PullAt(i, from, d) - PlaceCagePlan.PullAt(i, from, d - 0.25f)).magnitude, 0.2501f);
            }
        }

        [Test]
        public void RoomsHaveWholeFloorsAndFourMetresOverThem()
        {
            for (int c = 0; c < PlaceCagePlan.Floors.Length; c++)
            {
                float floor = PlaceCagePlan.Floors[c], radius = PlaceCagePlan.Radii[c] - 1f;
                int free = 0;
                for (float x = -radius; x <= radius; x += 0.5f)
                    for (float z = -radius; z <= radius; z += 0.5f)
                    {
                        if (x * x + z * z > radius * radius) continue;
                        Vector3 feet = new Vector3(PlaceCagePlan.Axis.x + x, floor, PlaceCagePlan.Axis.z + z);
                        // Where the shaft, a post, an engine or a coil stands there is no floor to ask for.
                        if (PlaceCagePlan.Blocked(feet, null)) continue;
                        free++;
                        float h;
                        Assert.IsTrue(PlaceCagePlan.Ground(feet.x, feet.z, floor + 0.3f, 3f, null, out h), "cage " + c + ": a hole in the floor at " + feet);
                        Assert.AreEqual(floor, h, 0.05f, "cage " + c + ": the floor is not level at " + feet);
                        for (float y = floor + PlaceCagePlan.BodyHeight; y <= floor + 4f; y += 0.25f)
                            Assert.IsFalse(PlaceCagePlan.Inside(new Vector3(feet.x, y, feet.z), 0f, null), "cage " + c + ": less than four metres of room at " + feet + ", iron at " + y);
                    }
                Assert.Greater(free, 1000, "cage " + c + " has too little free floor");
            }
            // The breach room and the guardian's ring are wide and nearly empty: a fight has room.
            Assert.GreaterOrEqual(PlaceCagePlan.Radii[1], 12f);
            Assert.AreEqual(14f, PlaceCagePlan.Radii[3], 0.001f);
            // The shrine bay behind the top ring.
            for (float z = PlaceCagePlan.ShrineSpot.z - 3.5f; z <= PlaceCagePlan.ShrineSpot.z + 4f; z += 0.5f)
                for (float x = -1.5f; x <= 1.5f; x += 0.5f)
                {
                    Vector3 feet = new Vector3(x, PlaceCagePlan.Floors[3], z);
                    if (PlaceCagePlan.Blocked(feet, null)) continue;
                    Assert.AreEqual(feet.y, GroundAt(x, z, feet.y, null, "shrine bay"), 0.05f);
                    for (float y = feet.y + PlaceCagePlan.BodyHeight; y <= feet.y + 4f; y += 0.25f)
                        Assert.IsFalse(PlaceCagePlan.Inside(new Vector3(x, y, z), 0f, null), "shrine bay: less than four metres of room at " + feet);
                }
        }

        [Test]
        public void DoorsAreWideAndStandOnTheirFloors()
        {
            Assert.AreEqual(5, PlaceCagePlan.DoorData.Length / 6);
            for (int i = 0; i < 5; i++)
            {
                CageSolid d = PlaceCagePlan.Door(i);
                bool alongX = d.Size.x > d.Size.z;
                Assert.GreaterOrEqual(alongX ? d.Size.x : d.Size.z, 3.4f, "door " + i + " is narrow");
                Assert.GreaterOrEqual(d.Size.y, 3.2f, "door " + i + " is low");
                float bottom = d.At.y - d.Size.y * 0.5f;
                Vector3 feet = new Vector3(d.At.x, bottom, d.At.z);
                float h;
                bool floor = false;
                for (int side = -1; side <= 1; side++)
                {
                    Vector3 at = feet + (alongX ? new Vector3(0f, 0f, side * 0.45f) : new Vector3(side * 0.45f, 0f, 0f));
                    if (PlaceCagePlan.Ground(at.x, at.z, bottom + 0.3f, 1f, null, out h) && Mathf.Abs(h - bottom) < 0.06f) floor = true;
                }
                Assert.IsTrue(floor, "door " + i + " stands on nothing");
                Assert.IsFalse(PlaceCagePlan.Inside(feet + Vector3.up * 1f, 0f, null), "the opening of door " + i + " is walled up");
                Assert.IsTrue(PlaceCagePlan.Blocked(feet, new[] { d }), "door " + i + " shuts nothing");
            }
        }

        [Test]
        public void ObjectsHaveStableIdsAndStandFree()
        {
            ObjSpot[] o = PlaceCagePlan.Objects();
            Assert.AreEqual(14, o.Length);
            int rings = 0, locks = 0;
            for (int i = 0; i < o.Length; i++)
            {
                Assert.AreEqual(4001 + i, o[i].Id, "ids never change");
                if (o[i].Kind == ObjKind.AnchorRing) rings++;
                if (o[i].Kind == ObjKind.WheelLock) locks++;
                for (int j = 0; j < i; j++) Assert.Greater((o[i].At - o[j].At).magnitude, 1f, "objects " + i + " and " + j + " stand in each other");
                if (o[i].Kind == ObjKind.AnchorRing) continue;
                float h;
                Assert.IsTrue(PlaceCagePlan.Ground(o[i].At.x, o[i].At.z, o[i].At.y + 3f, 4f, null, out h), "object " + o[i].Id + " stands over nothing");
            }
            Assert.AreEqual(ObjKind.DeadLift, o[0].Kind);
            Assert.AreEqual(2, rings); Assert.AreEqual(3, locks);
            Assert.AreEqual(PlaceCage.CoilA, o[7].Id); Assert.AreEqual(ObjKind.DeadBeacon, o[7].Kind);
            Assert.AreEqual(PlaceCage.CoilB, o[8].Id); Assert.AreEqual(ObjKind.DeadBeacon, o[8].Kind);
            for (int i = 3; i < 6; i++) Assert.AreEqual(PlaceCagePlan.EngineShows(i - 3), o[i].Family, "a wheel lock shows what its engine shows");
        }

        [Test]
        public void BudgetsHold()
        {
            Assert.LessOrEqual(PlaceCagePlan.NearTriangles, 60000);
            Assert.LessOrEqual(PlaceCagePlan.FarTriangles, 2000);
            float[] l = PlaceCagePlan.LightData;
            Assert.LessOrEqual(l.Length / 6, 6, "six lights at most");
            int shadows = 0;
            for (int i = 0; i < l.Length / 6; i++)
            {
                if (l[i * 6 + 5] > 0.5f) shadows++;
                Assert.GreaterOrEqual(l[i * 6 + 3], 8f); Assert.LessOrEqual(l[i * 6 + 3], 20f);
                Assert.GreaterOrEqual(l[i * 6 + 4], 1.2f); Assert.LessOrEqual(l[i * 6 + 4], 2.5f);
                Assert.IsFalse(PlaceCagePlan.Inside(new Vector3(l[i * 6], l[i * 6 + 1], l[i * 6 + 2]), 0f, null), "light " + i + " hangs in iron");
            }
            Assert.AreEqual(1, shadows, "one light with shadows");
            Assert.AreEqual(0, PlaceCagePlan.SolidData.Length % PlaceCagePlan.SolidStride);
            Assert.AreEqual(0, PlaceCagePlan.PieceData.Length % PlaceCagePlan.PieceStride);
            Assert.LessOrEqual(PlaceCagePlan.SolidCount, 320);
            Assert.AreEqual(0, PlaceCagePlan.GlowData.Length % 12);
            Assert.AreEqual(0, PlaceCagePlan.RouteData.Length % 4);
            // Seven surfaces of standing iron, three runners, five doors, the hoop, two meshes of painted light, the bolt, the ring: under 25 draw calls.
            Assert.LessOrEqual(7 + PlaceCagePlan.Movers + 5 + 1 + 2 + 2, 25);
            for (int i = 0; i < PlaceCagePlan.PieceCount; i++)
            {
                CagePiece q = PlaceCagePlan.Piece(i);
                Assert.IsTrue(q.Part.StartsWith("place_cage_"), "piece " + i);
                Assert.IsTrue(q.Family >= -1 && q.Family <= 3, "piece " + i);
            }
            // The whole place fits 160 m along +z and 70 m across, and is 80 m of tower under its crown.
            for (int i = 0; i < PlaceCagePlan.SolidCount; i++)
            {
                CageSolid s = PlaceCagePlan.Solid(i);
                Assert.LessOrEqual(Mathf.Abs(s.At.x) + (s.Pitch == 0f && s.Yaw == 0f ? s.Size.x * 0.5f : 0f), 35f, "solid " + i);
                Assert.GreaterOrEqual(s.At.z, -8f, "solid " + i);
                Assert.LessOrEqual(s.At.z, 150f, "solid " + i);
            }
            Assert.LessOrEqual(PlaceCagePlan.PlinthRadius, 35f);
            Assert.AreEqual(78f, PlaceCagePlan.Floors[3], 0.001f);
            Assert.Greater(PlaceCagePlan.CrownTip.y, 100f);
        }

        [Test]
        public void SpotsLieWhereTheRoomsAreAndStaticsReset()
        {
            Assert.IsFalse(PlaceCagePlan.Blocked(PlaceCagePlan.GuardianSpawn, null), "the guardian wakes in iron");
            Assert.IsFalse(PlaceCagePlan.Blocked(PlaceCagePlan.BreachCentre, null));
            Assert.AreEqual(PlaceCagePlan.Floors[1], PlaceCagePlan.BreachCentre.y, 0.001f);
            Assert.AreEqual(PlaceCagePlan.Floors[3], PlaceCagePlan.GuardianCentre.y, 0.001f);
            Assert.AreEqual(0f, GroundAt(PlaceCagePlan.ShortCutEnd.x, PlaceCagePlan.ShortCutEnd.z, 0f, null, "short cut end"), 0.01f);
            Assert.IsFalse(PlaceCagePlan.Blocked(PlaceCagePlan.ShortCutEnd, null));
            float h;
            Assert.IsTrue(PlaceCagePlan.Ground(PlaceCagePlan.ShrineSpot.x, PlaceCagePlan.ShrineSpot.z, PlaceCagePlan.ShrineSpot.y + 0.2f, 1f, null, out h));
            Assert.AreEqual(PlaceCagePlan.ShrineSpot.y, h, 0.1f, "the Artifact rests on its pedestal");
            Assert.AreEqual(4, PlaceCagePlan.LampData.Length / 3, "gate, porch of the lift, wheel room, top ring");
            for (int i = 0; i < PlaceCagePlan.LampData.Length / 3; i++)
            {
                Vector3 lamp = new Vector3(PlaceCagePlan.LampData[i * 3], PlaceCagePlan.LampData[i * 3 + 1], PlaceCagePlan.LampData[i * 3 + 2]);
                Assert.IsFalse(PlaceCagePlan.Blocked(lamp, null), "he would wake in iron at lamp " + i);
                Assert.AreEqual(lamp.y, GroundAt(lamp.x, lamp.z, lamp.y, null, "lamp " + i), 0.01f);
            }
            Vector3 w = PlaceCagePlan.ToWorld(new Vector3(100f, 5f, 200f), 90f, new Vector3(0f, 0f, 10f));
            Assert.AreEqual(110f, w.x, 0.001f, "a quarter turn sends +z to +x");
            Assert.AreEqual(200f, w.z, 0.001f);
            Vector3 back = PlaceCagePlan.ToLocal(new Vector3(100f, 5f, 200f), 37f, PlaceCagePlan.ToWorld(new Vector3(100f, 5f, 200f), 37f, new Vector3(3f, -2f, 44f)));
            Assert.Less((back - new Vector3(3f, -2f, 44f)).magnitude, 0.001f);
            PlaceCage.ResetStatics();
            Assert.IsFalse(PlaceCage.Standing);
            Assert.AreEqual(0, PlaceCage.EnginesLit);
            Assert.IsFalse(PlaceCage.Strike(WarFamily.Storm, Vector3.zero, 5f), "nothing stands, nothing is struck");
        }
    }
}
