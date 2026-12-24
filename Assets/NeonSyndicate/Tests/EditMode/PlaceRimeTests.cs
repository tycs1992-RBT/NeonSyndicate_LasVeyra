using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// Rimehollow as plain numbers: a man goes the way of the plan over the same solid boxes the game makes its
    /// colliders from (up the four ice ledges of the butte, the glide through the hole in the fall, the gallery of the
    /// five bowls, the long stair, the hollow, the guardian's hall, the shrine and out through the foot of the fall),
    /// every climb is one the hero can do, the glide needs the glide, the fire can be carried from every state, and
    /// budgets, doors, rooms and objects are checked. Doors count as open here.
    /// </summary>
    public class PlaceRimeTests
    {
        private const float Sample = 0.2f, RunSpeed = 8.2f, Gravity = 19.6f, EdgeLeapSpeed = 9.8f, EdgeLeapUp = 6.6f, GlideForward = 14f, GlideSink = 3.5f;

        private static Vector3 Route(int i, out int mode)
        {
            float[] r = PlaceRimePlan.RouteData;
            mode = Mathf.RoundToInt(r[i * 4 + 3]);
            return new Vector3(r[i * 4], r[i * 4 + 1], r[i * 4 + 2]);
        }

        private static float GroundAt(float x, float z, float from, string what)
        {
            float h;
            Assert.IsTrue(PlaceRimePlan.Ground(x, z, from + PlaceRimePlan.StepHeight + 0.05f, 60f, out h), what + ": no floor under (" + x + ", " + from + ", " + z + ")");
            return h;
        }

        /// <summary>Walks from a to b on the floor: every step is low enough, nothing stands in the way, no gap, and he arrives at b's height.</summary>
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
                Assert.LessOrEqual(Mathf.Abs(h - y), PlaceRimePlan.StepHeight, what + ": a step of " + (h - y) + " m at (" + x + ", " + z + ")");
                y = h;
                Assert.IsFalse(PlaceRimePlan.Blocked(new Vector3(x, y, z)), what + ": stone in the way at (" + x + ", " + y + ", " + z + ")");
                if (halfWidth <= 0f) continue;
                Assert.IsFalse(PlaceRimePlan.Blocked(new Vector3(x, y, z) + side * (halfWidth - PlaceRimePlan.BodyRadius)), what + ": narrower than " + halfWidth * 2f + " m at (" + x + ", " + z + ")");
                Assert.IsFalse(PlaceRimePlan.Blocked(new Vector3(x, y, z) - side * (halfWidth - PlaceRimePlan.BodyRadius)), what + ": narrower than " + halfWidth * 2f + " m at (" + x + ", " + z + ")");
            }
            Assert.AreEqual(b.y, y, 0.06f, what + ": arrives at the wrong height");
        }

        /// <summary>A climb straight up: a wall 0.3 to 1.15 m ahead, unbroken to the top, free air before it, and a ledge at least 0.55 m deep to stand on.</summary>
        private static float Climb(Vector3 at, Vector3 to, string what)
        {
            float face = float.NaN;
            for (float d = 0.3f; d < 1.16f && float.IsNaN(face); d += 0.05f)
                if (PlaceRimePlan.Inside(new Vector3(at.x, at.y + 1f, at.z + d), 0f)) face = at.z + d;
            Assert.IsFalse(float.IsNaN(face), what + ": no wall within his reach");
            for (float y = at.y + 0.3f; y < to.y - 0.05f; y += 0.25f)
            {
                Assert.IsTrue(PlaceRimePlan.Inside(new Vector3(at.x, y, face + 0.15f), 0f), what + ": the wall is broken at " + y);
                Assert.IsFalse(PlaceRimePlan.Inside(new Vector3(at.x, y, face - 0.4f), 0f), what + ": no free air before the wall at " + y);
            }
            float h;
            Assert.IsTrue(PlaceRimePlan.Ground(to.x, to.z, to.y + 0.45f, 2f, out h), what + ": no ledge on top");
            Assert.AreEqual(to.y, h, 0.06f, what + ": the ledge lies at the wrong height");
            Assert.IsFalse(PlaceRimePlan.Blocked(to), what + ": no room to stand on the ledge");
            Assert.GreaterOrEqual(to.z - face, 0.549f, what + ": the ledge is too shallow");
            return to.y - at.y;
        }

        [Test]
        public void TheWayOfThePlanCanBeGone()
        {
            int count = PlaceRimePlan.RouteData.Length / 4, mode;
            Vector3 at = Route(0, out mode);
            Assert.AreEqual(at.y, GroundAt(at.x, at.z, at.y, "start"), 0.06f);
            int climbs = 0, glides = 0, doors = 0;
            float climbed = 0f;
            for (int i = 1; i < count; i++)
            {
                Vector3 to = Route(i, out mode);
                string what = "leg " + i + " (" + at + " to " + to + ")";
                switch (mode)
                {
                    case 0: Walk(at, to, what, 0f); break;
                    case 4: Walk(at, to, what, 1.5f); doors++; break;
                    case 1: climbs++; climbed += Climb(at, to, what); break;
                    case 7:
                    {
                        // The glide: it carries far enough with eight metres to spare, a plain leap off the edge falls three metres short, the air is free, there is a floor to land on.
                        glides++;
                        float flat = Mathf.Sqrt((to.x - at.x) * (to.x - at.x) + (to.z - at.z) * (to.z - at.z)), drop = at.y - to.y;
                        Assert.GreaterOrEqual(flat, 40f, what + ": the glide is 40 m");
                        Assert.Greater(PlaceRimeRules.GlideReach(GlideForward, GlideSink, drop), flat + 8f, what + ": the glide falls short");
                        Assert.Less(PlaceRimeRules.LeapReach(EdgeLeapSpeed, EdgeLeapUp, Gravity, drop), flat - 3f, what + ": a plain leap reaches the hole");
                        for (int k = 1; k <= 40; k++)
                        {
                            float t = k / 40f;
                            Vector3 q = Vector3.Lerp(at, to, t);
                            q.y = Mathf.Max(to.y, at.y - flat * t * GlideSink / GlideForward) + 0.1f;
                            Assert.IsFalse(PlaceRimePlan.Blocked(q), what + ": stone in the glide at " + q);
                        }
                        float h;
                        Assert.IsTrue(PlaceRimePlan.Ground(to.x, to.z, to.y + 0.45f, 2f, out h), what + ": nothing to land on");
                        Assert.AreEqual(to.y, h, 0.06f, what + ": he lands at the wrong height");
                        // The hole is wide and high enough to fly through.
                        Assert.GreaterOrEqual(PlaceRimePlan.HoleHalf * 2f, 6f);
                        Assert.GreaterOrEqual(PlaceRimePlan.HoleTop - PlaceRimePlan.HoleSill, 6f);
                        break;
                    }
                    default: Assert.Fail(what + ": unknown way of going " + mode); break;
                }
                at = to;
            }
            Assert.AreEqual(4, climbs, "four ice ledges up the butte");
            Assert.GreaterOrEqual(climbed, 30f, "thirty metres of ledges");
            Assert.AreEqual(1, glides);
            Assert.GreaterOrEqual(doors, 5, "two ice doors, the gallery door, the guardian door, the shrine door, the melted fall");
            Vector3 start = Route(0, out mode);
            Assert.Less((at - start).magnitude, 0.01f, "the way ends where it began");
            bool outside = false;
            for (int i = 1; i < count; i++)
            {
                Vector3 a = Route(i - 1, out mode), b = Route(i, out mode), ab = b - a;
                float t = Mathf.Clamp01(Vector3.Dot(PlaceRimePlan.ShortCutEnd - a, ab) / Mathf.Max(0.001f, ab.sqrMagnitude));
                if (mode == 0 && (a + ab * t - PlaceRimePlan.ShortCutEnd).magnitude < 0.5f) outside = true;
            }
            Assert.IsTrue(outside, "the way goes out through the foot of the fall");
        }

        private static int Key(RimeLine l) { return l.Solved ? 4096 : l.Lit | (l.Melted << 3) | (l.WindStill > 0f ? 32 : 0); }

        private static RimeAnswer Bowl(ref RimeLine l, int bowl, WarFamily family)
        {
            return PlaceRimeRules.StrikeBowl(ref l, bowl, family, PlaceRimePlan.DoorsBefore(bowl), PlaceRimePlan.WindBowl, PlaceRimePlan.Bowls);
        }

        [Test]
        public void TheFireCanBeCarriedFromEveryState()
        {
            Assert.AreEqual(WarFamily.Glass, GauntletRules.Beats(WarFamily.Ember), "Ember melts the Glass ice");
            Assert.AreEqual(WarFamily.Void, GauntletRules.Beats(WarFamily.Storm), "Storm stills the Void wind");
            Assert.AreEqual(12f, PlaceRimeRules.RunSeconds, 0.001f);
            Assert.AreEqual(5, PlaceRimePlan.Bowls);
            Assert.AreEqual(2, PlaceRimePlan.IceDoors);
            WarFamily[] all = { WarFamily.Ember, WarFamily.Storm, WarFamily.Void, WarFamily.Glass };
            // Every state one can get into by any strike, the cold stone and waiting.
            List<RimeLine> open = new List<RimeLine> { new RimeLine() };
            HashSet<int> seen = new HashSet<int> { 0 };
            for (int n = 0; n < open.Count; n++)
            {
                RimeLine w = open[n];
                // From here: melt what stands, still the wind, light what is next, one after the other.
                RimeLine go = w;
                for (int d = 0; d < PlaceRimePlan.IceDoors; d++) PlaceRimeRules.StrikeDoor(ref go, d, WarFamily.Ember);
                for (int guard = 0; guard < 12 && !go.Solved; guard++)
                {
                    int next = PlaceRimeRules.Wanted(go);
                    Assert.GreaterOrEqual(next, 0, "state " + Key(w) + " asks for nothing and is not solved");
                    if (next == PlaceRimePlan.WindBowl) Assert.AreEqual(RimeAnswer.Stilled, PlaceRimeRules.StrikeWind(ref go, WarFamily.Storm));
                    RimeAnswer answer = Bowl(ref go, next, WarFamily.Ember);
                    Assert.IsTrue(answer == RimeAnswer.Lit || answer == RimeAnswer.Solved, "the right strike on bowl " + next + " answered " + answer + " in state " + Key(w));
                    Assert.AreEqual(RimeTick.Nothing, PlaceRimeRules.Tick(ref go, 3f, PlaceRimePlan.WindBowl), "three seconds between bowls lose nothing");
                }
                Assert.IsTrue(go.Solved, "state " + Key(w) + " cannot be solved");
                Assert.AreEqual(PlaceRimePlan.Bowls, go.Lit);
                Assert.IsFalse(PlaceRimeRules.WindBlows(go), "the wind dies with the last bowl");
                for (int f = 0; f < all.Length; f++)
                {
                    for (int b = 0; b < PlaceRimePlan.Bowls; b++)
                    {
                        RimeLine next = w;
                        RimeAnswer answer = Bowl(ref next, b, all[f]);
                        if (all[f] != WarFamily.Ember) { Assert.AreEqual(RimeAnswer.Nothing, answer); Assert.AreEqual(Key(w), Key(next), "a wrong family changed the line"); }
                        if (answer == RimeAnswer.Skipped || answer == RimeAnswer.Barred || answer == RimeAnswer.Blown) Assert.AreEqual(Key(w), Key(next), "a refusal changed the line");
                        Assert.GreaterOrEqual(next.Lit, w.Lit, "a strike put a bowl out");
                        if (seen.Add(Key(next))) open.Add(next);
                    }
                    for (int d = 0; d < PlaceRimePlan.IceDoors; d++)
                    {
                        RimeLine next = w;
                        RimeAnswer answer = PlaceRimeRules.StrikeDoor(ref next, d, all[f]);
                        if (all[f] != WarFamily.Ember) Assert.AreEqual(RimeAnswer.Nothing, answer);
                        Assert.AreEqual(w.Melted, next.Melted & w.Melted, "melted ice came back");
                        if (seen.Add(Key(next))) open.Add(next);
                    }
                    RimeLine wind = w;
                    RimeAnswer stilled = PlaceRimeRules.StrikeWind(ref wind, all[f]);
                    Assert.AreEqual(all[f] == WarFamily.Storm && !w.Solved ? RimeAnswer.Stilled : RimeAnswer.Nothing, stilled);
                    if (seen.Add(Key(wind))) open.Add(wind);
                }
                RimeLine still = w;
                PlaceRimeRules.Still(ref still);
                Assert.AreEqual(w.Solved, still.Solved);
                Assert.AreEqual(w.Melted, still.Melted, "the cold stone brings no ice back");
                if (!w.Solved) { Assert.AreEqual(0, still.Lit, "the cold stone leaves a bowl lit"); Assert.IsTrue(PlaceRimeRules.WindBlows(still)); }
                if (seen.Add(Key(still))) open.Add(still);
                RimeLine wait = w;
                PlaceRimeRules.Tick(ref wait, PlaceRimeRules.WindSeconds + PlaceRimeRules.RunSeconds + 1f, PlaceRimePlan.WindBowl);
                PlaceRimeRules.Tick(ref wait, PlaceRimeRules.RunSeconds + 1f, PlaceRimePlan.WindBowl);
                if (!w.Solved) { Assert.AreEqual(0, wait.Lit, "a line left alone goes dark"); Assert.IsTrue(PlaceRimeRules.WindBlows(wait), "a wind left alone blows again"); }
                else Assert.AreEqual(Key(w), Key(wait), "a whole line stays whole");
                if (seen.Add(Key(wait))) open.Add(wait);
            }
            Assert.GreaterOrEqual(seen.Count, 20, "dark, whole, and the runs between, with the ice and the wind as they may stand");
        }

        [Test]
        public void TheLineAsksWhatTheDesignAsks()
        {
            RimeLine l = new RimeLine();
            Assert.AreEqual(0, PlaceRimeRules.Wanted(l));
            Assert.AreEqual(RimeAnswer.Skipped, Bowl(ref l, 1, WarFamily.Ember), "bowls burn in a row only");
            Assert.AreEqual(RimeAnswer.Lit, Bowl(ref l, 0, WarFamily.Ember));
            Assert.AreEqual(RimeAnswer.Barred, Bowl(ref l, 1, WarFamily.Ember), "the first ice door stands before the second bowl");
            Assert.AreEqual(RimeAnswer.Nothing, PlaceRimeRules.StrikeDoor(ref l, 0, WarFamily.Storm));
            Assert.AreEqual(RimeAnswer.Melted, PlaceRimeRules.StrikeDoor(ref l, 0, WarFamily.Ember));
            Assert.AreEqual(RimeTick.Nothing, PlaceRimeRules.Tick(ref l, PlaceRimeRules.RunSeconds - 1f, PlaceRimePlan.WindBowl));
            Assert.AreEqual(RimeAnswer.Held, Bowl(ref l, 0, WarFamily.Ember), "the last bowl that burns can be fed");
            Assert.AreEqual(RimeTick.Nothing, PlaceRimeRules.Tick(ref l, PlaceRimeRules.RunSeconds - 1f, PlaceRimePlan.WindBowl));
            Assert.AreEqual(RimeAnswer.Lit, Bowl(ref l, 1, WarFamily.Ember));
            Assert.AreEqual(RimeAnswer.Blown, Bowl(ref l, 2, WarFamily.Ember), "the wind blows over the third bowl");
            Assert.AreEqual(RimeAnswer.Stilled, PlaceRimeRules.StrikeWind(ref l, WarFamily.Storm));
            Assert.AreEqual(RimeAnswer.Lit, Bowl(ref l, 2, WarFamily.Ember));
            Assert.AreEqual(RimeAnswer.Barred, Bowl(ref l, 3, WarFamily.Ember));
            Assert.AreEqual(RimeAnswer.Melted, PlaceRimeRules.StrikeDoor(ref l, 1, WarFamily.Ember));
            Assert.AreEqual(RimeAnswer.Lit, Bowl(ref l, 3, WarFamily.Ember));
            // He dawdles: the wind comes back and takes its bowl and the one behind it, the two before it burn on.
            RimeLine slow = l;
            slow.Clock = 100f;
            Assert.AreEqual(RimeTick.BlownOut, PlaceRimeRules.Tick(ref slow, PlaceRimeRules.WindSeconds + 0.1f, PlaceRimePlan.WindBowl));
            Assert.AreEqual(PlaceRimePlan.WindBowl, slow.Lit);
            Assert.AreEqual(PlaceRimeRules.RunSeconds, slow.Clock, 0.001f, "what still burns has its full time again");
            Assert.AreEqual(RimeTick.Dark, PlaceRimeRules.Tick(ref slow, PlaceRimeRules.RunSeconds + 0.1f, PlaceRimePlan.WindBowl));
            Assert.AreEqual(0, slow.Lit);
            Assert.AreEqual(3, slow.Melted, "melted ice never comes back");
            // He is quick: the last bowl makes the line whole.
            Assert.AreEqual(RimeAnswer.Solved, Bowl(ref l, 4, WarFamily.Ember));
            Assert.IsTrue(l.Solved);
            Assert.AreEqual(RimeTick.Nothing, PlaceRimeRules.Tick(ref l, 1000f, PlaceRimePlan.WindBowl));
            Assert.AreEqual(PlaceRimePlan.Bowls, l.Lit);
            Assert.IsTrue(PlaceRimeRules.SolvedLine().Solved);
            Assert.IsTrue(PlaceRimeRules.DoorGone(PlaceRimeRules.SolvedLine(), 1));
        }

        [Test]
        public void EveryBowlIsInReachAndInTime()
        {
            float last = PlaceRimePlan.SourceAt.z;
            Vector3 before = new Vector3(PlaceRimePlan.SourceAt.x, PlaceRimePlan.TerraceA, PlaceRimePlan.SourceAt.z);
            int doors = 0;
            for (int i = 0; i < PlaceRimePlan.Bowls; i++)
            {
                Vector3 b = PlaceRimePlan.Bowl(i);
                Assert.Greater(b.z, last, "the bowls stand in a line going in");
                Assert.AreEqual(PlaceRimePlan.GalleryFloor(b.z), b.y, 0.01f, "bowl " + i + " does not stand on its terrace");
                Assert.IsTrue(PlaceRimePlan.Inside(b + Vector3.up * 0.4f, 0f), "bowl " + i + " is air");
                Assert.IsTrue(PlaceRimePlan.InGallery(PlaceRimePlan.BowlFire(i)));
                // He stands beside it and strikes at chest height.
                Vector3 stand = new Vector3(b.x + 1.3f, b.y, b.z);
                Assert.IsFalse(PlaceRimePlan.Blocked(stand), "no room to stand beside bowl " + i);
                Assert.IsTrue(PlaceRimeRules.Reaches(stand + Vector3.up * 1.3f, 1.5f, PlaceRimePlan.BowlFire(i), PlaceRimeRules.BowlReach), "bowl " + i + " is out of reach");
                // From the last bowl to this one at a run takes less than half the twelve seconds.
                Assert.Less(((b - before).magnitude + 3f) / RunSpeed, PlaceRimeRules.RunSeconds * 0.5f, "bowl " + i + " is too far from the last");
                int d = PlaceRimePlan.DoorsBefore(i);
                Assert.GreaterOrEqual(d, doors, "bowl " + i);
                doors = d;
                last = b.z;
                before = b;
            }
            Assert.AreEqual(0, PlaceRimePlan.DoorsBefore(0), "the first bowl stands free, so the first strike teaches the rule");
            Assert.AreEqual(PlaceRimePlan.IceDoors, doors, "both ice doors bar the line");
            // The three bowls from the wind on can be lit while Storm holds it.
            float run = (PlaceRimePlan.Bowl(PlaceRimePlan.Bowls - 1) - PlaceRimePlan.Bowl(PlaceRimePlan.WindBowl)).magnitude;
            Assert.Less((run + 8f) / RunSpeed, PlaceRimeRules.WindSeconds * 0.5f);
            Assert.AreEqual(PlaceRimeRules.WindSeconds, PlaceRimePlan.WindSeconds, 0.001f);
            Assert.AreEqual(PlaceRimePlan.Bowl(PlaceRimePlan.WindBowl).z, PlaceRimePlan.WindAt.z, 0.01f, "the wind blows over its bowl");
            Assert.Less(Mathf.Abs(PlaceRimePlan.WindAt.x), PlaceRimePlan.GalleryHalf, "the mouth of the wind is in the gallery");
            Assert.IsTrue(PlaceRimeRules.Reaches(PlaceRimePlan.Bowl(PlaceRimePlan.WindBowl) + new Vector3(-1.4f, 1.3f, 0f), 1.5f, PlaceRimePlan.WindAt, PlaceRimeRules.WindReach), "the mouth of the wind is out of reach");
            // The ice doors: wide, on their floor, shut they bar the way, and a strike from before them reaches them.
            for (int i = 0; i < PlaceRimePlan.IceDoors; i++)
            {
                RimeSolid ice = PlaceRimePlan.IceBox(i);
                Assert.GreaterOrEqual(ice.Size.x, 3f);
                float foot = ice.At.y - ice.Size.y * 0.5f;
                Assert.AreEqual(PlaceRimePlan.GalleryFloor(ice.At.z - 0.01f), foot, 0.01f, "ice door " + i + " does not stand on its terrace");
                Vector3 mid = new Vector3(ice.At.x, foot, ice.At.z);
                Assert.IsFalse(PlaceRimePlan.Blocked(mid), "ice door " + i + " melted leaves stone in the way");
                Assert.IsTrue(PlaceRimePlan.Blocked(mid, new[] { ice }), "ice door " + i + " does not bar the way");
                Assert.IsTrue(PlaceRimeRules.Reaches(mid + new Vector3(0f, 1.3f, -1.6f), 1.5f, ice.At, PlaceRimeRules.DoorReach));
            }
            // The cold stone stands by the hole he came in through, solid, and in reach: the reset is always at hand.
            Assert.Less((PlaceRimePlan.StillAt - PlaceRimePlan.PorchSpot).magnitude, 8f);
            Assert.IsTrue(PlaceRimePlan.Inside(PlaceRimePlan.StillAt - Vector3.up * 0.5f, 0f), "the cold stone is air");
            Vector3 by = new Vector3(PlaceRimePlan.StillAt.x + 1.2f, PlaceRimePlan.TerraceA, PlaceRimePlan.StillAt.z);
            Assert.IsFalse(PlaceRimePlan.Blocked(by), "no room to stand by the cold stone");
            Assert.IsTrue(PlaceRimeRules.Reaches(by + Vector3.up * 1.3f, 1.5f, PlaceRimePlan.StillAt, PlaceRimeRules.StillReach));
            Assert.IsTrue(PlaceRimePlan.Inside(new Vector3(PlaceRimePlan.SourceAt.x, PlaceRimePlan.TerraceA + 0.4f, PlaceRimePlan.SourceAt.z), 0f), "the great fire has no bowl");
        }

        private static void Round(Vector3 centre, float radius, float floor, string what)
        {
            int free = 0, all = 0;
            for (float x = -radius; x <= radius + 0.01f; x += 1f)
                for (float z = -radius; z <= radius + 0.01f; z += 1f)
                {
                    if (x * x + z * z > radius * radius) continue;
                    all++;
                    float h;
                    Assert.IsTrue(PlaceRimePlan.Ground(centre.x + x, centre.z + z, floor + 4f, 12f, out h), what + ": a hole at " + (centre.x + x) + ", " + (centre.z + z));
                    Assert.GreaterOrEqual(h, floor - 0.01f, what + ": a pit at " + (centre.x + x) + ", " + (centre.z + z));
                    Vector3 feet = new Vector3(centre.x + x, h, centre.z + z);
                    if (h > floor + 0.36f || PlaceRimePlan.Blocked(feet)) continue;
                    if (PlaceRimePlan.Inside(feet + Vector3.up * 2f, 0f) || PlaceRimePlan.Inside(feet + Vector3.up * 3f, 0f) || PlaceRimePlan.Inside(feet + Vector3.up * 4f, 0f)) continue;
                    free++;
                }
            Assert.GreaterOrEqual(free, all * 0.85f, what + ": only " + free + " of " + all + " places are free floor with four metres over them");
        }

        [Test]
        public void RoomsHaveWholeFloorsAndFourMetresOverThem()
        {
            Round(PlaceRimePlan.HollowCentre, PlaceRimePlan.HollowRadius - 1f, 0f, "the hollow");
            Round(PlaceRimePlan.GuardianCentre, PlaceRimePlan.GuardianRadius - 1f, 0f, "the guardian's hall");
            Assert.GreaterOrEqual(PlaceRimePlan.HollowRadius, 14f, "the breach room is the hollow, r 14");
            Assert.GreaterOrEqual(PlaceRimePlan.HollowTop, 12f, "the hollow is 12 m high");
            Assert.GreaterOrEqual(PlaceRimePlan.GuardianRadius, 14f);
            Assert.AreEqual(PlaceRimePlan.HollowCentre, PlaceRimePlan.BreachCentre);
            // The gallery: a whole floor on three terraces, four metres of air over it, no gap wider than half a metre.
            for (float z = PlaceRimePlan.GalleryFrom + 0.33f; z < PlaceRimePlan.GalleryTo - 0.2f; z += 0.25f)
                for (float x = -3.5f; x <= 3.5f; x += 1.75f)
                {
                    float floor = PlaceRimePlan.GalleryFloor(z), h;
                    if (PlaceRimePlan.Inside(new Vector3(x, floor + 0.6f, z), 0f)) continue;   // a wall, a bowl or the great fire stands here
                    Assert.IsTrue(PlaceRimePlan.Ground(x, z, floor + 0.45f, 3f, out h), "the gallery has a hole at " + x + ", " + z);
                    Assert.AreEqual(floor, h, 0.01f, "the gallery floor at " + x + ", " + z);
                    for (float up = 2f; up <= 4f; up += 1f) Assert.IsFalse(PlaceRimePlan.Inside(new Vector3(x, floor + up, z), 0f), "a low roof in the gallery at " + x + ", " + z);
                }
            Assert.Greater(PlaceRimePlan.TerraceA, PlaceRimePlan.TerraceB);
            Assert.Greater(PlaceRimePlan.TerraceB, PlaceRimePlan.TerraceC);
            Assert.LessOrEqual(PlaceRimePlan.StepRise, PlaceRimePlan.StepHeight);
            Assert.AreEqual(PlaceRimePlan.HoleSill, PlaceRimePlan.TerraceA, 0.001f, "he lands level with the gallery");
            // The shrine and the frozen floor.
            float top;
            Assert.IsTrue(PlaceRimePlan.Ground(PlaceRimePlan.ShrineSpot.x, PlaceRimePlan.ShrineSpot.z, PlaceRimePlan.ShrineSpot.y + 0.2f, 1f, out top), "the pedestal is air");
            Assert.AreEqual(PlaceRimePlan.ShrineSpot.y, top, 0.1f);
            Assert.Greater(PlaceRimePlan.ShrineSpot.z, PlaceRimePlan.ShrineFrom);
            Assert.Less(PlaceRimePlan.ShrineSpot.z, PlaceRimePlan.ShrineTo);
            Assert.IsFalse(PlaceRimePlan.Blocked(PlaceRimePlan.GuardianSpawn), "the guardian wakes in stone");
            Assert.Less((PlaceRimePlan.GuardianSpawn - PlaceRimePlan.GuardianCentre).magnitude, PlaceRimePlan.GuardianRadius - 2f);
        }

        [Test]
        public void DoorsAreWideStandOnFloorsAndShut()
        {
            Assert.AreEqual(30, PlaceRimePlan.DoorData.Length);
            Assert.GreaterOrEqual(PlaceRimePlan.DoorHalf * 2f, 3f);
            for (int i = 0; i < 5; i++)
            {
                RimeSolid d = PlaceRimePlan.DoorBox(i);
                Assert.GreaterOrEqual(d.Size.x, 3f, "door " + i + " is narrower than 3 m");
                Assert.GreaterOrEqual(d.Size.y, 4f, "door " + i + " is low");
                float foot = d.At.y - d.Size.y * 0.5f;
                Assert.AreEqual(foot, GroundAt(d.At.x, d.At.z, foot, "door " + i), 0.31f, "door " + i + " does not stand on a floor");
                Vector3 mid = new Vector3(d.At.x, GroundAt(d.At.x, d.At.z, foot, "door " + i), d.At.z);
                Assert.IsFalse(PlaceRimePlan.Blocked(mid), "door " + i + " open leaves stone in the way");
                Assert.IsTrue(PlaceRimePlan.Blocked(mid, new[] { d }), "door " + i + " shut does not bar the way");
                // Shut, it fills its opening: no way round at either side.
                Assert.IsTrue(PlaceRimePlan.Blocked(mid + new Vector3(d.Size.x * 0.5f + 0.1f, 0f, 0f), new[] { d }), "a way round door " + i);
                Assert.IsTrue(PlaceRimePlan.Blocked(mid - new Vector3(d.Size.x * 0.5f + 0.1f, 0f, 0f), new[] { d }), "a way round door " + i);
            }
            // The short cut is the two sheets of ice at the foot of the fall, one behind the other, on the ground.
            Assert.AreEqual(PlaceRimePlan.DoorBox(0).At.x, PlaceRimePlan.DoorBox(4).At.x, 0.001f);
            Assert.Less(PlaceRimePlan.DoorBox(0).At.z, PlaceRimePlan.DoorBox(4).At.z);
            Assert.Less(PlaceRimePlan.DoorBox(4).At.z, PlaceRimePlan.HollowZ - PlaceRimePlan.HollowRadius + 3f);
            Assert.Less(PlaceRimePlan.ShortCutEnd.z, PlaceRimePlan.DoorBox(0).At.z, "the short cut ends outside");
        }

        [Test]
        public void ObjectsHaveStableIdsAndStandFree()
        {
            ObjSpot[] objects = PlaceRimePlan.Objects();
            HashSet<int> ids = new HashSet<int>();
            int braziers = 0, nodes = 0, steles = 0, breakables = 0, chests = 0;
            for (int i = 0; i < objects.Length; i++)
            {
                ObjSpot o = objects[i];
                Assert.AreEqual(5001 + i, o.Id, "ids are 5000 + n, run in order and never change");
                Assert.IsTrue(ids.Add(o.Id), "id " + o.Id + " twice");
                Assert.AreEqual(o.At.y, GroundAt(o.At.x, o.At.z, o.At.y, "object " + o.Id), 0.06f, "object " + o.Id + " hangs or is sunk");
                Assert.IsFalse(PlaceRimePlan.Inside(o.At + Vector3.up * 0.6f, 0f), "object " + o.Id + " stands in stone");
                Assert.AreEqual(-1, o.Link);
                switch (o.Kind)
                {
                    case ObjKind.ColdBrazier: braziers++; Assert.AreEqual(WarFamily.Ember, o.Family); break;
                    case ObjKind.Node: nodes++; break;
                    case ObjKind.Stele: steles++; break;
                    case ObjKind.Breakable: breakables++; break;
                    case ObjKind.EchoChest: chests++; break;
                }
            }
            Assert.AreEqual(3, braziers);
            // The two braziers of the guardian's hall: the lesson of the place, used once, lifts his ward.
            for (int k = 0; k < 2; k++)
            {
                ObjSpot hall = objects[(k == 0 ? PlaceRime.HallBrazierA : PlaceRime.HallBrazierB) - 5001];
                Assert.AreEqual(ObjKind.ColdBrazier, hall.Kind);
                Assert.Less((hall.At - PlaceRimePlan.GuardianCentre).magnitude, PlaceRimePlan.GuardianRadius - 2f, "the ward braziers stand in the guardian's hall");
            }
            Assert.AreEqual(2, nodes);
            Assert.AreEqual(1, steles);
            Assert.GreaterOrEqual(breakables, 3);
            Assert.AreEqual(1, chests);
        }

        [Test]
        public void BudgetsHold()
        {
            Assert.LessOrEqual(PlaceRimePlan.NearTriangles, 60000);
            Assert.LessOrEqual(PlaceRimePlan.FarTriangles, 2000);
            float[] l = PlaceRimePlan.LightData;
            Assert.LessOrEqual(l.Length / 6, 6, "six lights at most");
            int shadows = 0;
            for (int i = 0; i < l.Length / 6; i++)
            {
                if (l[i * 6 + 5] > 0.5f) shadows++;
                Assert.GreaterOrEqual(l[i * 6 + 3], 8f); Assert.LessOrEqual(l[i * 6 + 3], 20f);
                Assert.GreaterOrEqual(l[i * 6 + 4], 1.2f); Assert.LessOrEqual(l[i * 6 + 4], 2.5f);
                Assert.IsFalse(PlaceRimePlan.Inside(new Vector3(l[i * 6], l[i * 6 + 1], l[i * 6 + 2]), 0f), "light " + i + " hangs in stone");
            }
            Assert.AreEqual(1, shadows, "one light with shadows");
            Assert.AreEqual(0, PlaceRimePlan.SolidData.Length % PlaceRimePlan.SolidStride);
            Assert.LessOrEqual(PlaceRimePlan.SolidCount, 320);
            Assert.AreEqual(0, PlaceRimePlan.GlowData.Length % 12);
            Assert.AreEqual(0, PlaceRimePlan.BareData.Length % 3);
            Assert.AreEqual(PlaceRimePlan.Bowls * 3, PlaceRimePlan.BowlData.Length);
            Assert.AreEqual(PlaceRimePlan.IceDoors * 6, PlaceRimePlan.IceData.Length);
            Assert.AreEqual(12, PlaceRime.StepCount, "the build is spread over twelve frames");
            // The whole place fits 160 m along +z and 70 m across.
            for (int i = 0; i < PlaceRimePlan.SolidCount; i++)
            {
                RimeSolid s = PlaceRimePlan.Solid(i);
                float reach = s.Yaw == 0f ? s.Size.x * 0.5f : 0.5f * Mathf.Sqrt(s.Size.x * s.Size.x + s.Size.z * s.Size.z);
                float deep = s.Yaw == 0f && s.Pitch == 0f ? s.Size.z * 0.5f : 0.5f * Mathf.Sqrt(s.Size.x * s.Size.x + s.Size.y * s.Size.y + s.Size.z * s.Size.z);
                Assert.LessOrEqual(Mathf.Abs(s.At.x) + reach, 35.01f, "solid " + i + " is wider than the place");
                Assert.GreaterOrEqual(s.At.z - deep, -1.01f, "solid " + i + " lies before the place");
                Assert.LessOrEqual(s.At.z + deep, 159.01f, "solid " + i + " lies behind the place");
            }
            // The fall is 50 m high and the ribbon hangs over it.
            Assert.GreaterOrEqual(PlaceRimePlan.FallTop.y, 48f);
            Assert.Greater(PlaceRimePlan.RibbonAt.y, PlaceRimePlan.FallTop.y + 8f);
        }

        [Test]
        public void SpotsLieWhereTheRoomsAreAndStaticsReset()
        {
            Assert.AreEqual(0f, GroundAt(PlaceRimePlan.ShortCutEnd.x, PlaceRimePlan.ShortCutEnd.z, 0f, "short cut end"), 0.01f);
            Assert.IsFalse(PlaceRimePlan.Blocked(PlaceRimePlan.ShortCutEnd));
            Assert.IsFalse(PlaceRimePlan.Blocked(PlaceRimePlan.TakeOff), "no room to stand on the top of the butte");
            Assert.AreEqual(PlaceRimePlan.ButteTop, GroundAt(PlaceRimePlan.TakeOff.x, PlaceRimePlan.TakeOff.z, PlaceRimePlan.ButteTop, "take off"), 0.01f);
            Assert.AreEqual(PlaceRimePlan.TierRise * 4f, PlaceRimePlan.ButteTop, 0.001f);
            Assert.IsFalse(PlaceRimePlan.Blocked(PlaceRimePlan.PorchSpot));
            for (int i = 0; i < PlaceRimePlan.LampData.Length / 3; i++)
            {
                Vector3 lamp = new Vector3(PlaceRimePlan.LampData[i * 3], PlaceRimePlan.LampData[i * 3 + 1], PlaceRimePlan.LampData[i * 3 + 2]);
                Assert.IsFalse(PlaceRimePlan.Blocked(lamp), "he would wake in stone at lamp " + i);
                Assert.AreEqual(lamp.y, GroundAt(lamp.x, lamp.z, lamp.y, "lamp " + i), 0.01f);
            }
            Vector3 w = PlaceRimePlan.ToWorld(new Vector3(100f, 5f, 200f), 90f, new Vector3(0f, 0f, 10f));
            Assert.AreEqual(110f, w.x, 0.001f, "a quarter turn sends +z to +x");
            Assert.AreEqual(200f, w.z, 0.001f);
            Vector3 back = PlaceRimePlan.ToLocal(new Vector3(100f, 5f, 200f), 37f, PlaceRimePlan.ToWorld(new Vector3(100f, 5f, 200f), 37f, new Vector3(3f, -2f, 44f)));
            Assert.Less((back - new Vector3(3f, -2f, 44f)).magnitude, 0.001f);
            // Inside the rock or not: what the place shows hangs on it.
            Assert.IsFalse(PlaceRimePlan.Under(PlaceRimePlan.GateOutside));
            Assert.IsFalse(PlaceRimePlan.Under(PlaceRimePlan.ShortCutEnd));
            Assert.IsFalse(PlaceRimePlan.Under(PlaceRimePlan.TakeOff));
            Assert.IsTrue(PlaceRimePlan.Under(PlaceRimePlan.HollowCentre));
            Assert.IsTrue(PlaceRimePlan.Under(PlaceRimePlan.GuardianCentre));
            Assert.IsTrue(PlaceRimePlan.Under(PlaceRimePlan.JunctionSpot));
            Assert.IsTrue(PlaceRimePlan.InGallery(PlaceRimePlan.GalleryEnd));
            Assert.IsFalse(PlaceRimePlan.InGallery(PlaceRimePlan.HollowCentre));
            Assert.IsTrue(PlaceRimeRules.Reaches(Vector3.zero, 1f, new Vector3(1.9f, 0f, 0f), 1f));
            Assert.IsFalse(PlaceRimeRules.Reaches(Vector3.zero, 1f, new Vector3(2.1f, 0f, 0f), 1f));
            PlaceRime.ResetStatics();
            Assert.IsFalse(PlaceRime.Standing);
            Assert.AreEqual(0, PlaceRime.BowlsLit);
            Assert.IsFalse(PlaceRime.Strike(WarFamily.Ember, Vector3.zero, 5f), "nothing stands, nothing is struck");
            Assert.IsFalse(PlaceRime.OnFrozenFloor(Vector3.zero));
        }
    }
}
