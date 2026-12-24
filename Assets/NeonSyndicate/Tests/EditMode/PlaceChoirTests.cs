using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The pure plan of the Hanging Choir: every stone of the way up can be reached with the hero's real leap, the last gap
    /// needs the glide and the glide is enough, the wheel can be solved from every state, the walking way stands on solid
    /// boxes without a hole, and the place stays inside its budget.
    /// </summary>
    public class PlaceChoirTests
    {
        private const float Gravity = 19.6f, JumpUp = 5.3f;
        private static readonly float[] Rises = { 30f, 47f, 60f, 78f, 95f, 111f, 130f };

        [Test]
        public void EveryStoneIsReachedByTheRealLeap()
        {
            for (float rise = PlaceChoirPlan.LeastRise; rise <= PlaceChoirPlan.MostRise; rise += 2.5f)
            {
                ChoirStone[] stones = PlaceChoirPlan.Stones(rise);
                Assert.AreEqual(PlaceChoirPlan.StoneCount(rise), stones.Length);
                // The face he lands on reaches from the top of the next stone down to this far below where he leaves.
                float faceBelow = PlaceChoirPlan.StoneDeep - PlaceChoirPlan.StoneStep;
                for (int k = stones.Length - 1; k >= 1; k--)
                {
                    string what = "rise " + rise + ", stone " + k + " to " + (k - 1);
                    float gap = PlaceChoirPlan.Gap(stones[k], stones[k - 1]);
                    Assert.Greater(gap, 0.5f, what + ": the stones touch");
                    Assert.LessOrEqual(gap, PlaceChoirPlan.MostGap, what + ": too far to leap");
                    Assert.AreEqual(PlaceChoirPlan.StoneStep, stones[k - 1].Top.y - stones[k].Top.y, 0.001f, what);
                    float leap = PlaceChoirPlan.LeapHeight(gap, FreeRunRules.EdgeLeapSpeed, FreeRunRules.EdgeLeapUp, Gravity);
                    float jump = PlaceChoirPlan.LeapHeight(gap, TravelMath.SprintSpeed, JumpUp, Gravity);
                    Assert.Greater(leap, -faceBelow + 0.5f, what + ": the edge leap falls under the climbing face");
                    Assert.Greater(jump, -faceBelow + 0.5f, what + ": a running jump falls under the climbing face");
                    Assert.Less(leap, PlaceChoirPlan.StoneStep, what + ": he would fly over the stone");
                }
                ChoirStone foot = stones[stones.Length - 1];
                float over = foot.Top.y + rise;
                Assert.GreaterOrEqual(over, 0.4f, "rise " + rise + ": the first stone is buried");
                Assert.LessOrEqual(over, 6.6f, "rise " + rise + ": the first stone is too high to climb from the quay");
                Assert.AreEqual(over, foot.Deep, 0.001f, "the first stone stands on the quay");
                Assert.AreEqual(PlaceChoirPlan.StoneShift - PlaceChoirPlan.StoneRadius, foot.Top.x, 0.01f, "the first stone stands on the near quay");
                Assert.AreEqual(0f, stones[0].Top.x, 0.01f, "the last stone looks straight at the gate");
                Assert.AreEqual(PlaceChoirPlan.StoneTop, stones[0].Top.y, 0.001f);
            }
        }

        [Test]
        public void TheLastGapNeedsTheGlideAndTheGlideIsEnough()
        {
            float distance, drop;
            PlaceChoirPlan.LastGap(out distance, out drop);
            Assert.AreEqual(22f, distance, 0.01f);
            Assert.AreEqual(11f, drop, 0.01f);
            Assert.Less(PlaceChoirPlan.LeapReach(drop, FreeRunRules.EdgeLeapSpeed, FreeRunRules.EdgeLeapUp, Gravity), distance - 3f, "a plain leap must not reach the porch");
            Assert.Greater(drop * TravelMath.GlideForward / TravelMath.GlideSink, distance + 8f, "the glide must reach the porch with room to spare");
            // Whoever falls short comes down over the canal or its quay, where the first stone stands again.
            ChoirStone[] stones = PlaceChoirPlan.Stones(PlaceChoirPlan.Nominal);
            Assert.Less(Mathf.Abs(stones[0].Top.x), CityLayout.CanalHalfWidth);
        }

        [Test]
        public void TheWheelCanBeSolvedFromEveryState()
        {
            for (int b = 0; b < PlaceChoirPlan.Bells; b++)
                Assert.AreEqual(PlaceChoirPlan.BellShows[b], GauntletRules.Beats(PlaceChoirPlan.Asked(b)), "bell " + b);
            for (int state = 0; state <= PlaceChoirPlan.AllRung; state++)
            {
                int now = state;
                for (int b = 0; b < PlaceChoirPlan.Bells; b++)
                    for (int f = 0; f < 4; f++)
                    {
                        int after = PlaceChoirPlan.Strike(now, b, (WarFamily)f);
                        // A strike never takes a bell away, and only the right family adds one.
                        Assert.AreEqual(now, after & now, "state " + state);
                        if ((WarFamily)f != PlaceChoirPlan.Asked(b)) Assert.AreEqual(now, after, "a wrong strike changed the wheel");
                    }
                int strikes = 0;
                for (int b = 0; b < PlaceChoirPlan.Bells; b++)
                {
                    if ((now & (1 << b)) != 0) continue;
                    now = PlaceChoirPlan.Strike(now, b, PlaceChoirPlan.Asked(b));
                    strikes++;
                }
                Assert.IsTrue(PlaceChoirPlan.Solved(now), "state " + state + " cannot be solved");
                Assert.AreEqual(PlaceChoirPlan.Bells - PlaceChoirPlan.Count(state), strikes);
            }
            Assert.IsFalse(PlaceChoirPlan.Solved(0));
            Assert.AreEqual(63, PlaceChoirPlan.Strike(63, 9, WarFamily.Ember), "a strike at no bell changes nothing");
        }

        [Test]
        public void EveryChimeStandsInReachOnTheWalk()
        {
            float[] solids = PlaceChoirPlan.Solids(PlaceChoirPlan.Nominal);
            for (int b = 0; b < PlaceChoirPlan.Bells; b++)
            {
                Vector3 stand = PlaceChoirPlan.Polar(PlaceChoirPlan.WalkRadius, PlaceChoirPlan.BellAngle[b], 0f);
                Assert.AreEqual(0f, PlaceChoirPlan.Ground(solids, stand + Vector3.up * 0.45f), 0.05f, "no floor before chime " + b);
                Assert.AreEqual(b, PlaceChoirPlan.ChimeNear(stand + Vector3.up, 2f), "chime " + b + " is out of reach from the walk");
            }
            Assert.AreEqual(-1, PlaceChoirPlan.ChimeNear(PlaceChoirPlan.Centre, 2f), "the prism is no chime");
        }

        [Test]
        public void TheWalkingWayHasGroundUnderEveryStep()
        {
            for (int i = 0; i < Rises.Length; i++)
            {
                float[] solids = PlaceChoirPlan.Solids(Rises[i]);
                Assert.AreEqual(0, solids.Length % PlaceChoirPlan.SolidStride);
                List<Vector3> way = PlaceChoirPlan.Route(Rises[i]);
                float hole, step;
                Vector3 where;
                PlaceChoirPlan.Walk(solids, way, 0.25f, out hole, out step, out where);
                Assert.LessOrEqual(hole, 0.5f, "rise " + Rises[i] + ": a hole in the way at " + where);
                Assert.LessOrEqual(step, 0.401f, "rise " + Rises[i] + ": a step too high at " + where);
                // The way ends on the far quay, on the ground.
                Vector3 end = way[way.Count - 1];
                Assert.AreEqual(-Rises[i], end.y, 0.05f, "the ribbon must end on the quay");
                Assert.Greater(end.x, CityLayout.CanalHalfWidth, "the ribbon must end on the quay, not over the water");
                Assert.Less((PlaceChoirPlan.ShortCutEnd(Rises[i]) - end).magnitude, 2f);
            }
        }

        [Test]
        public void NothingStandsInTheWalkingWay()
        {
            float[] solids = PlaceChoirPlan.Solids(PlaceChoirPlan.Nominal);
            List<Vector3> way = PlaceChoirPlan.Route(PlaceChoirPlan.Nominal);
            for (int i = 0; i + 1 < way.Count; i++)
            {
                int n = Mathf.Max(1, Mathf.CeilToInt((way[i + 1] - way[i]).magnitude / 0.25f));
                for (int k = 0; k <= n; k++)
                {
                    Vector3 p = Vector3.Lerp(way[i], way[i + 1], k / (float)n);
                    // A fall from the height of his chest and of his head must come down to his feet, not onto a wall.
                    Assert.Less(PlaceChoirPlan.Ground(solids, p + Vector3.up * 1.2f), p.y + 0.6f, "a solid stands in the way at " + p);
                    Assert.Less(PlaceChoirPlan.Ground(solids, p + Vector3.up * 1.9f), p.y + 0.6f, "a solid hangs too low at " + p);
                }
            }
        }

        [Test]
        public void TheRibbonIsOneUnbrokenSlopeHeCanWalk()
        {
            for (int i = 0; i < Rises.Length; i++)
            {
                ChoirPiece[] pieces = PlaceChoirPlan.Ribbon(Rises[i]);
                Vector3 last = PlaceChoirPlan.Balcony;
                for (int k = 0; k < pieces.Length; k++)
                {
                    Assert.LessOrEqual(pieces[k].Tilt, 46f, "rise " + Rises[i] + ": too steep to walk");
                    Assert.GreaterOrEqual(pieces[k].Tilt, 0f);
                    float t = pieces[k].Tilt * Mathf.Deg2Rad, a = pieces[k].Yaw * Mathf.Deg2Rad;
                    Vector3 along = new Vector3(Mathf.Sin(a) * Mathf.Cos(t), -Mathf.Sin(t), Mathf.Cos(a) * Mathf.Cos(t)) * (pieces[k].Length * 0.5f);
                    if (k > 0) Assert.Less((pieces[k].At - along - last).magnitude, 0.05f, "the ribbon is broken at piece " + k);
                    last = pieces[k].At + along;
                }
                Assert.AreEqual(PlaceChoirPlan.HallFloor, (pieces[0].At.y + pieces[0].Length * 0.5f * Mathf.Sin(pieces[0].Tilt * Mathf.Deg2Rad)), 0.01f, "the ribbon begins at the balcony");
            }
        }

        [Test]
        public void DoorsAndRoomsAreWideAndHighEnough()
        {
            float[] d = PlaceChoirPlan.DoorData;
            Assert.AreEqual(5 * 6, d.Length);
            for (int i = 0; i < 5; i++)
            {
                Assert.GreaterOrEqual(d[i * 6 + 4], 3f, "door " + i + " is narrower than 3 m");
                Assert.GreaterOrEqual(d[i * 6 + 5], 4f, "door " + i + " is lower than 4 m");
            }
            Assert.GreaterOrEqual(PlaceChoirPlan.HallTop - PlaceChoirPlan.HallFloor, 4f, "the hall is too low for the camera");
            Assert.GreaterOrEqual(PlaceChoirPlan.ShrineTop - PlaceChoirPlan.HallFloor, 4f, "the shrine is too low for the camera");
            Assert.LessOrEqual(PlaceChoirPlan.StairRise, 0.4f);
            Assert.AreEqual(-PlaceChoirPlan.HallFloor, PlaceChoirPlan.StairRise * PlaceChoirPlan.StairSteps, 0.001f, "the stair must end on the hall floor");
            // The guardian stands on the floor of his hall, the pedestal in the shrine.
            float[] solids = PlaceChoirPlan.Solids(PlaceChoirPlan.Nominal);
            Assert.AreEqual(PlaceChoirPlan.HallFloor, PlaceChoirPlan.Ground(solids, PlaceChoirPlan.GuardianSpawn + Vector3.up * 0.45f), 0.05f);
            Assert.AreEqual(PlaceChoirPlan.HallFloor, PlaceChoirPlan.Ground(solids, PlaceChoirPlan.GuardianCentre + Vector3.up * 0.45f), 0.05f);
            Assert.AreEqual(0f, PlaceChoirPlan.Ground(solids, PlaceChoirPlan.GateOutside + Vector3.up * 0.45f), 0.05f, "the porch he lands on");
        }

        [Test]
        public void ObjectsKeepTheirIds()
        {
            ObjSpot[] spots = PlaceChoirPlan.Objects();
            HashSet<int> ids = new HashSet<int>();
            int bells = 0;
            for (int i = 0; i < spots.Length; i++)
            {
                Assert.IsTrue(spots[i].Id > 2000 && spots[i].Id < 3000, "id " + spots[i].Id + " is not one of the Choir");
                Assert.IsTrue(ids.Add(spots[i].Id), "id " + spots[i].Id + " is used twice");
                if (spots[i].Kind != ObjKind.WheelLock) continue;
                int b = spots[i].Id - PlaceChoirPlan.FirstBellId;
                Assert.IsTrue(b >= 0 && b < PlaceChoirPlan.Bells);
                Assert.AreEqual(PlaceChoirPlan.BellShows[b], spots[i].Family, "wheel lock " + b + " shows another family than its bell");
                Assert.Less((spots[i].At - PlaceChoirPlan.Chime(b)).magnitude, 2f, "wheel lock " + b + " does not stand at its chime");
                bells++;
            }
            Assert.AreEqual(PlaceChoirPlan.Bells, bells);
            for (int i = 0; i < spots.Length; i++)
                if (spots[i].Link >= 0) Assert.IsTrue(ids.Contains(spots[i].Link), "object " + spots[i].Id + " works on an object that is not there");
        }

        [Test]
        public void ThePlaceStaysInsideItsBudget()
        {
            int[] t = PlaceChoirPlan.Triangles;
            Assert.AreEqual(8, t.Length);
            int stones = PlaceChoirPlan.StoneCount(PlaceChoirPlan.MostRise), pieces = PlaceChoirPlan.Ribbon(PlaceChoirPlan.MostRise).Length;
            int near = t[0] + t[1] + t[2] + PlaceChoirPlan.Bells * t[3] + stones * t[4] + pieces * t[5] + 5 * t[6];
            Assert.LessOrEqual(near, 60000 - 6000, "near triangles (6000 are kept for the painted light)");
            Assert.LessOrEqual(t[7] + 1200, 6000, "far triangles with the ring of light");
            Assert.LessOrEqual(PlaceChoirPlan.LightData.Length / 5, 2, "no more than two real lights");
        }

        [Test]
        public void StaticsReset()
        {
            PlaceChoir.ResetStatics();
            Assert.IsFalse(PlaceChoir.Standing);
            Assert.AreEqual(0, PlaceChoir.Rung);
            Assert.IsFalse(PlaceChoir.Strike(WarFamily.Ember, Vector3.zero, 2f), "no place, no strike");
            PlaceChoir.Still();
            PlaceChoir.ArtifactMoment();
            PlaceChoir.ResetStatics();
            Assert.IsFalse(PlaceChoir.Standing);
        }
    }
}
