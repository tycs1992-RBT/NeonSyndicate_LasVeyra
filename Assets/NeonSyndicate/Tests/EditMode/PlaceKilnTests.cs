using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The Cinderthroat Kiln as plain numbers: a man walks the way of the plan over the same solid boxes the game makes
    /// its colliders from (gate, ledges, wall run, chimney mouth, throat, wheel hall, breach, guardian, shrine, stair out),
    /// and the budgets, doors, ledges and objects are checked. Doors count as open here: they are not part of the table.
    /// </summary>
    public class PlaceKilnTests
    {
        private const float Sample = 0.2f, SafeFall = 32f, ClimbReach = 1.15f, WallRunFar = 9.4f, WallRunSide = 0.95f, MantleMost = 2.45f;

        private static Vector3 Route(int i, out int mode)
        {
            float[] r = PlaceKilnPlan.RouteData;
            mode = Mathf.RoundToInt(r[i * 4 + 3]);
            return new Vector3(r[i * 4], r[i * 4 + 1], r[i * 4 + 2]);
        }

        private static float GroundAt(float x, float z, float from, string what)
        {
            float h;
            Assert.IsTrue(PlaceKilnPlan.Ground(x, z, from + PlaceKilnPlan.StepHeight + 0.05f, 60f, out h), what + ": no floor under (" + x + ", " + from + ", " + z + ")");
            return h;
        }

        /// <summary>Walks from a to b on the floor: every step is low enough, nothing stands in the way, and he arrives at b's height.</summary>
        private static void Walk(Vector3 a, Vector3 b, string what, float halfWidth)
        {
            float flat = Mathf.Sqrt((b.x - a.x) * (b.x - a.x) + (b.z - a.z) * (b.z - a.z));
            int n = Mathf.Max(1, Mathf.CeilToInt(flat / Sample));
            float y = a.y;
            Vector3 side = flat > 0.01f ? new Vector3(-(b.z - a.z) / flat, 0f, (b.x - a.x) / flat) : Vector3.zero;
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n, x = Mathf.Lerp(a.x, b.x, t), z = Mathf.Lerp(a.z, b.z, t);
                float h = GroundAt(x, z, y, what);
                Assert.LessOrEqual(Mathf.Abs(h - y), PlaceKilnPlan.StepHeight, what + ": a step of " + (h - y) + " m at (" + x + ", " + z + ")");
                y = h;
                Assert.IsFalse(PlaceKilnPlan.Blocked(new Vector3(x, y, z)), what + ": rock in the way at (" + x + ", " + y + ", " + z + ")");
                if (halfWidth > 0f)
                {
                    Assert.IsFalse(PlaceKilnPlan.Blocked(new Vector3(x, y, z) + side * (halfWidth - PlaceKilnPlan.BodyRadius)), what + ": narrower than " + halfWidth * 2f + " m at (" + x + ", " + z + ")");
                    Assert.IsFalse(PlaceKilnPlan.Blocked(new Vector3(x, y, z) - side * (halfWidth - PlaceKilnPlan.BodyRadius)), what + ": narrower than " + halfWidth * 2f + " m at (" + x + ", " + z + ")");
                }
            }
            Assert.AreEqual(b.y, y, 0.06f, what + ": arrives at the wrong height");
        }

        [Test]
        public void TheWayOfThePlanCanBeGone()
        {
            int count = PlaceKilnPlan.RouteData.Length / 4, mode;
            Vector3 at = Route(0, out mode);
            Assert.AreEqual(at.y, GroundAt(at.x, at.z, at.y, "start"), 0.06f);
            int climbs = 0, runs = 0, drops = 0, doors = 0;
            for (int i = 1; i < count; i++)
            {
                Vector3 to = Route(i, out mode);
                string what = "leg " + i + " (" + at + " to " + to + ")";
                switch (mode)
                {
                    case 0: Walk(at, to, what, 0f); break;
                    case 4: Walk(at, to, what, 1.5f); doors++; break;
                    case 1:
                    {
                        // A wall right ahead (towards +z), unbroken up to its edge, free air before it, a floor on top to step onto.
                        climbs++;
                        Assert.Less(Mathf.Abs(to.x - at.x), 0.05f, what + ": a climb goes straight up");
                        float face = at.z;
                        bool found = false;
                        for (float d = 0.3f; d <= ClimbReach && !found; d += 0.05f)
                        {
                            if (!PlaceKilnPlan.Inside(new Vector3(at.x, at.y + 1f, at.z + d), 0f)) continue;
                            face = at.z + d;
                            found = true;
                        }
                        Assert.IsTrue(found, what + ": no wall within reach");
                        for (float y = at.y + 0.3f; y < to.y - 0.05f; y += 0.25f)
                        {
                            Assert.IsTrue(PlaceKilnPlan.Inside(new Vector3(at.x, y, face + 0.15f), 0f), what + ": the wall is broken at " + y);
                            Assert.IsFalse(PlaceKilnPlan.Inside(new Vector3(at.x, y, face - 0.4f), 0f), what + ": no room to climb at " + y);
                        }
                        Assert.AreEqual(to.y, GroundAt(to.x, to.z, to.y, what), 0.06f, what + ": no ledge on top");
                        Assert.IsFalse(PlaceKilnPlan.Blocked(to), what + ": no room to stand on top");
                        Assert.GreaterOrEqual(to.z - face, 0.55f, what + ": he must land well on the ledge");
                        break;
                    }
                    case 2:
                    {
                        // A wall beside him all the way, air under him, short enough, and a floor where he lands.
                        runs++;
                        float far = Mathf.Abs(to.x - at.x);
                        Assert.LessOrEqual(far, WallRunFar, what + ": too far for a wall run");
                        Assert.GreaterOrEqual(far, 6.5f, what + ": the plan asks for a run of about 7 m");
                        Assert.LessOrEqual(at.y - to.y, 2f, what);
                        Assert.GreaterOrEqual(at.y - to.y, 0f, what + ": a wall run does not climb");
                        for (float t = 0f; t <= 1f; t += 0.02f)
                        {
                            Vector3 p = Vector3.Lerp(at, to, t);
                            Assert.IsTrue(PlaceKilnPlan.Inside(new Vector3(p.x, p.y + 1f, p.z + WallRunSide), 0f), what + ": the wall ends at x " + p.x);
                            Assert.IsFalse(PlaceKilnPlan.Blocked(new Vector3(p.x, p.y + 0.05f, p.z)), what + ": rock in the run at x " + p.x);
                        }
                        Assert.AreEqual(to.y, GroundAt(to.x, to.z, to.y, what), 0.06f, what + ": nothing to land on");
                        break;
                    }
                    case 3:
                    {
                        // He steps off an edge: a short way out, a fall he lives through, a floor exactly where the plan says.
                        drops++;
                        float flat = Mathf.Sqrt((to.x - at.x) * (to.x - at.x) + (to.z - at.z) * (to.z - at.z));
                        Assert.LessOrEqual(flat, 4.5f, what + ": too far out for a drop");
                        Assert.LessOrEqual(at.y - to.y, SafeFall, what + ": the fall is too long");
                        float h;
                        Assert.IsTrue(PlaceKilnPlan.Ground(to.x, to.z, at.y + 0.1f, 80f, out h), what + ": nothing below");
                        Assert.AreEqual(to.y, h, 0.06f, what + ": he lands somewhere else");
                        for (float y = to.y; y < at.y - 0.4f; y += 0.5f) Assert.IsFalse(PlaceKilnPlan.Blocked(new Vector3(to.x, y, to.z)), what + ": the shaft is not free at " + y);
                        break;
                    }
                    default: Assert.Fail(what + ": unknown way of going " + mode); break;
                }
                at = to;
            }
            Assert.AreEqual(5, climbs, "four ledges and the shoulder");
            Assert.AreEqual(1, runs);
            Assert.AreEqual(6, drops, "the mouth and the five grates");
            Assert.GreaterOrEqual(doors, 8, "gate passage, three slag gates, hall exit, breach exit, shrine door, short cut");
        }

        [Test]
        public void FourLedgesDeepEnoughAtTheHeightsOfThePlan()
        {
            float[] want = { 9f, 18f, 30f, 42f };
            Assert.AreEqual(want.Length, PlaceKilnPlan.Ledges.Length);
            for (int i = 0; i < want.Length; i++)
            {
                Assert.AreEqual(want[i], PlaceKilnPlan.Ledges[i], 0.001f);
                float back = i + 1 < want.Length ? PlaceKilnPlan.TierFace[i + 1] : 0f, deep = back - PlaceKilnPlan.TierFace[i];
                Assert.GreaterOrEqual(deep, 1.2f, "ledge " + i);
                // The whole ledge is a floor, from its lip to the wall behind it, on the left buttress.
                for (float x = -15f + 0.5f * i + 0.6f; x <= -3.9f; x += 0.5f)
                    for (float z = PlaceKilnPlan.TierFace[i] + 0.1f; z < back - 0.05f; z += 0.3f)
                    {
                        float h;
                        Assert.IsTrue(PlaceKilnPlan.Ground(x, z, want[i] + 0.3f, 3f, out h), "ledge " + i + " has a hole at " + x + ", " + z);
                        Assert.AreEqual(want[i], h, 0.01f);
                    }
            }
        }

        [Test]
        public void RoomsHaveWholeFloorsAndRoomToFight()
        {
            Round(PlaceKilnPlan.BreachCentre, PlaceKilnPlan.BreachRadius - 1f, "breach room", false);
            Round(PlaceKilnPlan.GuardianCentre, PlaceKilnPlan.GuardianRadius - 1f, "guardian's hall", true);
            Assert.GreaterOrEqual(PlaceKilnPlan.BreachRadius, 13f);
            Assert.GreaterOrEqual(PlaceKilnPlan.GuardianRadius, 15f);
            Assert.GreaterOrEqual(PlaceKilnPlan.GuardianHigh, 16f);
            // The wheel hall and the throat.
            for (float x = -8.5f; x <= 8.5f; x += 0.5f)
                for (float z = 14.4f; z <= 43.6f; z += 0.4f)
                {
                    // The three gate walls stand across the hall; only their doorways are floor.
                    bool wall = false;
                    for (int g = 0; g < PlaceKilnPlan.GateWalls.Length; g++) if (Mathf.Abs(z - PlaceKilnPlan.GateWalls[g]) < 0.9f && Mathf.Abs(x) > PlaceKilnPlan.DoorHalf - 0.1f) wall = true;
                    if (!wall) Assert.AreEqual(0f, GroundAt(x, z, 0f, "wheel hall"), 0.01f, "wheel hall at " + x + ", " + z);
                }
            for (float x = -3.5f; x <= 3.5f; x += 0.5f)
                for (float z = 2.5f; z <= 11.5f; z += 0.5f) Assert.AreEqual(0f, GroundAt(x, z, 0f, "throat"), 0.01f);
            // The shrine floor lies three metres up.
            for (float x = -4.5f; x <= 4.5f; x += 0.5f)
                for (float z = 108.4f; z <= 112f; z += 0.4f) Assert.AreEqual(PlaceKilnPlan.ShrineFloor, GroundAt(x, z, PlaceKilnPlan.ShrineFloor, "shrine"), 0.01f);
        }

        private static void Round(Vector3 c, float r, string what, bool stair)
        {
            for (float x = -r; x <= r; x += 0.5f)
                for (float z = -r; z <= r; z += 0.5f)
                {
                    if (x * x + z * z > r * r) continue;
                    // The stair to the shrine door stands in the back of the guardian's hall.
                    if (stair && c.z + z > 100.9f && Mathf.Abs(x) < 3.6f) continue;
                    Vector3 p = new Vector3(c.x + x, 0f, c.z + z);
                    Assert.AreEqual(0f, GroundAt(p.x, p.z, 0f, what), 0.01f, what);
                    Assert.IsFalse(PlaceKilnPlan.Blocked(p), what + ": something stands at " + p);
                }
        }

        [Test]
        public void TheRampsLeadDownToTheLand()
        {
            // In front of the gate and at the end of the short cut: a slope a man walks, no step in it.
            Vector3 a = new Vector3(0f, 0f, -16.5f), b = new Vector3(0f, -9.3f, -36.6f);
            float last = 0f;
            for (float t = 0f; t <= 1f; t += 0.01f)
            {
                Vector3 p = Vector3.Lerp(a, b, t);
                float h = GroundAt(p.x, p.z, last, "gate ramp");
                Assert.LessOrEqual(Mathf.Abs(h - last), PlaceKilnPlan.StepHeight, "gate ramp at " + p.z);
                last = h;
            }
            Assert.Less(last, -9f);
            a = new Vector3(25.5f, 0f, 112.7f); b = new Vector3(43.6f, -9.3f, 112.7f);
            last = 0f;
            for (float t = 0f; t <= 1f; t += 0.01f)
            {
                Vector3 p = Vector3.Lerp(a, b, t);
                float h = GroundAt(p.x, p.z, last, "short cut ramp");
                Assert.LessOrEqual(Mathf.Abs(h - last), PlaceKilnPlan.StepHeight, "short cut ramp at " + p.x);
                last = h;
            }
            Assert.Less(last, -9f);
        }

        [Test]
        public void DoorsAreWideAndStandOnTheirFloors()
        {
            float[] d = PlaceKilnPlan.DoorData;
            Assert.AreEqual(5 * 6, d.Length);
            for (int i = 0; i < 5; i++)
            {
                float wide = Mathf.Max(d[i * 6 + 3], d[i * 6 + 5]), high = d[i * 6 + 4];
                Assert.GreaterOrEqual(wide, 3f, "door " + i);
                Assert.GreaterOrEqual(high, 2.5f, "door " + i);
                float foot = d[i * 6 + 1] - high * 0.5f;
                Assert.AreEqual(foot, GroundAt(d[i * 6], d[i * 6 + 2], foot, "door " + i), 0.31f, "door " + i + " does not stand on a floor");
                Assert.IsFalse(PlaceKilnPlan.Inside(new Vector3(d[i * 6], d[i * 6 + 1], d[i * 6 + 2]), 0f), "door " + i + " stands in rock");
            }
            Assert.GreaterOrEqual(PlaceKilnPlan.DoorHalf * 2f, 3f);
        }

        [Test]
        public void ObjectsHaveStableIdsAndStandFree()
        {
            ObjSpot[] objects = PlaceKilnPlan.Objects();
            HashSet<int> ids = new HashSet<int>();
            int cold = 0, glass = 0, dampers = 0, nodes = 0, steles = 0, breakables = 0, chests = 0;
            for (int i = 0; i < objects.Length; i++)
            {
                ObjSpot o = objects[i];
                Assert.IsTrue(o.Id > 1000 && o.Id < 2000, "id " + o.Id + " is not a Kiln id");
                Assert.IsTrue(ids.Add(o.Id), "id " + o.Id + " twice");
                Assert.AreEqual(o.At.y, GroundAt(o.At.x, o.At.z, o.At.y, "object " + o.Id), 0.06f, "object " + o.Id + " hangs or is sunk");
                Assert.IsFalse(PlaceKilnPlan.Inside(o.At + Vector3.up * 0.6f, 0f), "object " + o.Id + " stands in rock");
                switch (o.Kind)
                {
                    case ObjKind.ColdBrazier: cold++; break;
                    case ObjKind.GlassDoor: glass++; Assert.AreEqual(WarFamily.Ember, o.Family); break;
                    case ObjKind.WheelLock: dampers++; break;
                    case ObjKind.Node: nodes++; break;
                    case ObjKind.Stele: steles++; break;
                    case ObjKind.Breakable: breakables++; break;
                    case ObjKind.EchoChest: chests++; break;
                }
            }
            for (int i = 0; i < objects.Length; i++) if (objects[i].Link >= 0) Assert.IsTrue(ids.Contains(objects[i].Link), "object " + objects[i].Id + " is linked to nothing");
            Assert.AreEqual(1001, objects[0].Id, "the cold brazier before the gate");
            Assert.AreEqual(ObjKind.ColdBrazier, objects[0].Kind);
            Assert.Less(objects[0].At.z, 0f);
            Assert.AreEqual(5, cold, "one before the gate, four in the guardian's hall");
            Assert.AreEqual(3, glass);
            Assert.GreaterOrEqual(dampers, 1);
            Assert.AreEqual(1, nodes);
            Assert.AreEqual(1, steles);
            Assert.GreaterOrEqual(breakables, 3);
            Assert.AreEqual(1, chests);
            // The three glass gates stand in their frames, the damper before the second one and linked to it.
            for (int i = 0; i < objects.Length; i++)
            {
                if (objects[i].Kind == ObjKind.WheelLock && objects[i].Family == WarFamily.Void)
                {
                    Assert.AreEqual(1004, objects[i].Link);
                    Assert.Less(objects[i].At.z, PlaceKilnPlan.GateWalls[1]);
                    Assert.Greater(objects[i].At.z, PlaceKilnPlan.GateWalls[0]);
                }
            }
        }

        [Test]
        public void BudgetsHold()
        {
            Assert.LessOrEqual(PlaceKilnPlan.NearTriangles, 60000);
            Assert.LessOrEqual(PlaceKilnPlan.FarTriangles, 2000);
            Assert.LessOrEqual(PlaceKilnPlan.NearDraws, 24, "each surface of the place is drawn once");
            float[] l = PlaceKilnPlan.LightData;
            Assert.LessOrEqual(l.Length / 6, 6, "six lights at most");
            int shadows = 0;
            for (int i = 0; i < l.Length / 6; i++) if (l[i * 6 + 5] > 0.5f) shadows++;
            Assert.AreEqual(1, shadows, "one light with shadows");
            Assert.AreEqual(3, PlaceKilnPlan.LampData.Length / 3, "gate, wheel hall exit, guardian door");
            Assert.AreEqual(0, PlaceKilnPlan.SolidData.Length % PlaceKilnPlan.SolidStride);
            Assert.LessOrEqual(PlaceKilnPlan.SolidCount, 260);
        }

        [Test]
        public void LightsAndFiresStandInFreeAir()
        {
            float[] l = PlaceKilnPlan.LightData;
            for (int i = 0; i < l.Length / 6; i++)
            {
                Vector3 at = new Vector3(l[i * 6], l[i * 6 + 1], l[i * 6 + 2]);
                Assert.IsFalse(PlaceKilnPlan.Inside(at, 0.2f), "light " + i + " is buried in a solid box");
                Assert.Greater(l[i * 6 + 3], 10f, "light " + i + " must reach the walls of its room");
                // By day the rooms are read by these lights: over the floor, not under it.
                if (i > 0) Assert.Greater(at.y, 2f, "light " + i + " lies too low to show the walls");
            }
            // The flame stands in the middle of the hearth and rises through its grate; the sheaf hangs over the pedestal.
            Assert.AreEqual(PlaceKilnPlan.HearthAt.x, PlaceKilnPlan.FireAt.x, 0.01f);
            Assert.AreEqual(PlaceKilnPlan.HearthAt.z, PlaceKilnPlan.FireAt.z, 0.01f);
            Assert.Less(PlaceKilnPlan.FireAt.y, PlaceKilnPlan.HearthAt.y);
            Assert.AreEqual(PlaceKilnPlan.ShrineSpot.x, PlaceKilnPlan.SheafAt.x, 0.01f);
            Assert.AreEqual(PlaceKilnPlan.ShrineSpot.z, PlaceKilnPlan.SheafAt.z, 0.01f);
            // The sheaf is 2.7 m long times 1.5: its point must stay well over the Artifact on the pedestal.
            Assert.Greater(PlaceKilnPlan.SheafAt.y - 2.7f * 1.5f, PlaceKilnPlan.ShrineSpot.y + 1f);
            Assert.Greater(PlaceKilnPlan.SmokeAt.y, PlaceKilnPlan.MouthHigh, "the smoke starts over the mouth");
        }

        [Test]
        public void SpotsLieWhereTheRoomsAre()
        {
            Assert.IsFalse(PlaceKilnPlan.Blocked(PlaceKilnPlan.GuardianSpawn), "the guardian wakes in rock");
            Assert.AreEqual(0f, GroundAt(PlaceKilnPlan.ShortCutEnd.x, PlaceKilnPlan.ShortCutEnd.z, 0f, "short cut end"), 0.01f);
            Assert.IsFalse(PlaceKilnPlan.Blocked(PlaceKilnPlan.ShortCutEnd));
            // The Artifact lies on the pedestal: something solid right under it.
            float h;
            Assert.IsTrue(PlaceKilnPlan.Ground(PlaceKilnPlan.ShrineSpot.x, PlaceKilnPlan.ShrineSpot.z, PlaceKilnPlan.ShrineSpot.y + 0.2f, 1f, out h));
            Assert.AreEqual(PlaceKilnPlan.ShrineSpot.y, h, 0.1f);
            for (int i = 0; i < PlaceKilnPlan.LampData.Length / 3; i++)
            {
                Vector3 lamp = new Vector3(PlaceKilnPlan.LampData[i * 3], PlaceKilnPlan.LampData[i * 3 + 1], PlaceKilnPlan.LampData[i * 3 + 2]);
                Assert.IsFalse(PlaceKilnPlan.Blocked(lamp), "he would wake in rock at lamp " + i);
                Assert.AreEqual(lamp.y, GroundAt(lamp.x, lamp.z, lamp.y, "lamp " + i), 0.01f);
            }
            Vector3 w = PlaceKilnPlan.ToWorld(new Vector3(100f, 5f, 200f), 90f, new Vector3(0f, 0f, 10f));
            Assert.AreEqual(110f, w.x, 0.001f, "a quarter turn sends +z to +x");
            Assert.AreEqual(200f, w.z, 0.001f);
        }
    }
}
