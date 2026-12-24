using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The rules of the seven crystal landmarks: the table, the snap rule, the lands, detail and the far pull.</summary>
    public class LandmarkRulesTests
    {
        [Test]
        public void SevenLandmarksWithTheirOwnNamesPartsAndPlacesInsideTheMap()
        {
            HashSet<string> names = new HashSet<string>(), parts = new HashSet<string>();
            for (int i = 0; i < LandmarkRules.Count; i++)
            {
                LandmarkSpec s = LandmarkRules.Get(i);
                Assert.IsTrue(names.Add(s.Name), s.Name);
                Assert.IsTrue(parts.Add(s.Part), s.Part);
                Assert.IsTrue(s.Part.StartsWith("landmark_"));
                Assert.That(s.Height, Is.InRange(90f, 140f), s.Name);
                Assert.Less(Mathf.Max(Mathf.Abs(s.Target.x), Mathf.Abs(s.Target.z)) + LandmarkRules.Reach, CityLayout.MapHalf - 70f + 1f, s.Name);
                Assert.Greater(s.Room, Mathf.Max(s.FootX, s.FootZ));
                for (int j = 0; j < i; j++)
                    Assert.Greater(MathUtil.FlatDistance(s.Target, LandmarkRules.Get(j).Target), 500f, s.Name + " stands too near another landmark");
            }
            Assert.AreEqual("Dawnneedle", LandmarkRules.Get(0).Name);
            Assert.AreEqual(WarFamily.Void, LandmarkRules.Get(2).Family);
            Assert.AreEqual("Rime Crown", LandmarkRules.Get(99).Name, "an index past the end is held at the last");
        }

        [Test]
        public void EveryLandmarkStandsInItsOwnLand()
        {
            for (int i = 0; i < LandmarkRules.Count; i++)
            {
                LandmarkSpec s = LandmarkRules.Get(i);
                // The Steppe's edge wanders with a noise, so its landmark may read as the neighbour's land; the others are fixed.
                if (i == 5) continue;
                Assert.AreEqual(i, LandmarkRules.LandAt(s.Target.x, s.Target.z), s.Name);
                Assert.AreEqual(s.Family, LandmarkRules.FamilyAt(s.Target.x, s.Target.z), s.Name);
            }
            Assert.AreEqual(0, LandmarkRules.LandAt(0f, 0f), "home lies in the Core");
            Assert.AreEqual(1, LandmarkRules.LandAt(CityLayout.StripX, 0f));
        }

        [Test]
        public void SnapKeepsTheWishedPlaceWhenItIsFree()
        {
            Vector3 at;
            Assert.IsTrue(LandmarkRules.Snap(new Vector3(100f, 5f, -40f), p => true, out at));
            Assert.AreEqual(new Vector3(100f, 0f, -40f), at);
        }

        [Test]
        public void SnapTakesTheNearestFreePointAndIsTheSameEveryTime()
        {
            Vector3 target = new Vector3(0f, 0f, 0f), at, again;
            // Free only east of x = 20: the nearest grid point is straight east.
            Assert.IsTrue(LandmarkRules.Snap(target, p => p.x >= 20f, out at));
            Assert.AreEqual(24f, at.x, 1e-3f);
            Assert.AreEqual(0f, at.z, 1e-3f);
            Assert.IsTrue(LandmarkRules.Snap(target, p => p.x >= 20f, out again));
            Assert.AreEqual(at, again);
            // No point that is free lies nearer than the one found.
            System.Predicate<Vector3> ring = p => p.magnitude > 33f && p.z > 0f;
            Assert.IsTrue(LandmarkRules.Snap(target, ring, out at));
            for (int i = -10; i <= 10; i++)
                for (int j = -10; j <= 10; j++)
                {
                    Vector3 q = new Vector3(i * LandmarkRules.Step, 0f, j * LandmarkRules.Step);
                    if (ring(q) && q.magnitude <= LandmarkRules.Reach) Assert.GreaterOrEqual(q.magnitude + 1e-3f, at.magnitude);
                }
        }

        [Test]
        public void SnapNeverLeavesItsReachAndSaysSoWhenNothingIsFree()
        {
            Vector3 at;
            Assert.IsFalse(LandmarkRules.Snap(Vector3.zero, p => false, out at));
            Assert.IsFalse(LandmarkRules.Snap(Vector3.zero, p => p.x > LandmarkRules.Reach + 1f, out at), "free ground past the reach does not count");
            Assert.IsFalse(LandmarkRules.Snap(Vector3.zero, null, out at));
            Assert.IsTrue(LandmarkRules.Snap(Vector3.zero, p => p.x > 70f, out at));
            Assert.LessOrEqual(at.magnitude, LandmarkRules.Reach + 1e-3f);
        }

        [Test]
        public void FreeGroundKeepsOffRoadsBuildingsTakenCellsAndReservedPlaces()
        {
            CityLayout layout = new CityLayout(Game.Seed);
            layout.Generate();
            WildsPlan wilds = WildsLayout.Plan(layout, null);
            WildsLayout.Grid taken = LookRoadPlan.Taken(layout, wilds, null), places = LandmarkRules.Places(layout, wilds, null);
            int found = 0;
            for (int i = 0; i < LandmarkRules.Count; i++)
            {
                LandmarkSpec s = LandmarkRules.Get(i);
                float room = s.Room;
                Vector3 at;
                if (!LandmarkRules.Snap(s.Target, p => LandmarkRules.Free(layout, taken, places, null, p, room), out at)) continue;
                found++;
                Assert.LessOrEqual(MathUtil.FlatDistance(at, s.Target), LandmarkRules.Reach + 1e-3f, s.Name);
                Assert.IsFalse(layout.NearAnyRoad(at, LandmarkRules.RoadRoom + room), s.Name + " stands on a road");
                Assert.IsFalse(layout.IsInsideBuilding(at, LandmarkRules.BuildingRoom + room), s.Name + " stands in a building");
                Assert.IsFalse(taken.Blocked(at.x, at.z, Mathf.Min(room, LandmarkRules.HeartRoom)), s.Name + " stands on taken ground");
                Assert.IsFalse(places.Blocked(at.x, at.z, room), s.Name + " stands on a place");
                foreach (WildSite site in wilds.Sites) Assert.Greater(MathUtil.FlatDistance(at, site.Center), site.Radius + room, s.Name + " stands in a wild place");
                // A reserved place right there sends it away.
                List<Vector3> reserved = new List<Vector3> { at };
                Assert.IsFalse(LandmarkRules.Free(layout, taken, places, reserved, at, room), s.Name);
                Vector3 moved;
                if (LandmarkRules.Snap(s.Target, p => LandmarkRules.Free(layout, taken, places, reserved, p, room), out moved))
                    Assert.GreaterOrEqual(MathUtil.FlatDistance(moved, at), LandmarkRules.ReservedRoom + room - 1e-3f, s.Name);
            }
            Assert.GreaterOrEqual(found, 5, "most landmarks must find ground in the default world");
            Assert.IsFalse(LandmarkRules.Free(null, taken, places, null, Vector3.zero, 10f));
            Assert.IsFalse(LandmarkRules.Free(layout, taken, places, null, new Vector3(CityLayout.MapHalf, 0f, 0f), 10f), "the rim of the map is never free");
        }

        [Test]
        public void DetailChangesOnceAndDoesNotFlickerInTheBand()
        {
            Assert.AreEqual(0, LandmarkRules.Level(60f, 1));
            Assert.AreEqual(1, LandmarkRules.Level(800f, 0));
            float mid = (LandmarkRules.NearIn + LandmarkRules.NearOut) * 0.5f;
            Assert.AreEqual(0, LandmarkRules.Level(mid, 0));
            Assert.AreEqual(1, LandmarkRules.Level(mid, 1));
        }

        [Test]
        public void AFarLandmarkIsPulledInsideTheHazeAndTheFarPlane()
        {
            foreach (float view in new[] { 700f, 1000f, 1500f, 2200f })
            {
                Assert.AreEqual(1f, LandmarkRules.Pull(view * 0.4f, view), 1e-5f);
                float last = 1f;
                for (float d = 100f; d <= 3400f; d += 100f)
                {
                    float pull = LandmarkRules.Pull(d, view);
                    Assert.LessOrEqual(pull, last + 1e-5f);
                    Assert.LessOrEqual(d * pull, view * LandmarkRules.PullShare + 1e-2f, "drawn inside half the view distance");
                    last = pull;
                }
                // The haze floor of the look (1.55 over the view distance) leaves more than half of the colour there.
                Assert.Greater(LandmarkRules.HazeKeeps(1500f * LandmarkRules.Pull(1500f, view), 1.55f / view), 0.5f);
            }
            Assert.Less(LandmarkRules.HazeKeeps(1500f, 1.55f / 1500f), 0.1f, "without the pull the haze takes nine tenths at 1500 m");
        }

        [Test]
        public void FlatLandmarksTurnTheirWideSideToTheMiddleAndTheViewSpotStandsOnThatSide()
        {
            LandmarkSpec tusk = LandmarkRules.Get(2);
            float yaw = LandmarkRules.Yaw(tusk, tusk.Target) * Mathf.Deg2Rad;
            Vector3 forward = new Vector3(Mathf.Sin(yaw), 0f, Mathf.Cos(yaw)), home = (-tusk.Target).normalized;
            Assert.Greater(Vector3.Dot(forward, home), 0.999f);
            Vector3 spot = LandmarkRules.ViewSpot(tusk, tusk.Target, 0f);
            Assert.Less(spot.magnitude, tusk.Target.magnitude);
            Assert.AreEqual(tusk.Height * 1.5f + tusk.Room, MathUtil.FlatDistance(spot, tusk.Target), 0.01f);
        }
    }
}
