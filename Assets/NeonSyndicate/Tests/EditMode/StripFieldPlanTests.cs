using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace NeonSyndicate.Tests
{
    /// <summary>The plan of the Strip field: it keeps clear of what is there and of itself, is no grid, and grows towards the Emberbloom.</summary>
    public class StripFieldPlanTests
    {
        private const float RoadZ = -186f;

        /// <summary>A small world: a road in the south, a quest place and a lot beside the way.</summary>
        private static bool Blocked(float x, float z, float room)
        {
            if (z < RoadZ + room) return true;
            float ax = x - 25f, az = z + 90f;
            if (ax * ax + az * az < (8f + room) * (8f + room)) return true;
            return x > -70f - room && x < -40f + room && z > -140f - room && z < -100f + room;
        }

        private static StripField Plan(int seed) { return StripFieldPlan.Build(seed, -30f, -190f, 0f, 0f, 21f, Blocked); }

        [Test]
        public void SameSeedGivesTheSameField()
        {
            StripField a = Plan(61724), b = Plan(61724);
            Assert.AreEqual(a.Pieces.Count, b.Pieces.Count);
            for (int i = 0; i < a.Pieces.Count; i++)
            {
                Assert.AreEqual(a.Pieces[i].X, b.Pieces[i].X);
                Assert.AreEqual(a.Pieces[i].Z, b.Pieces[i].Z);
                Assert.AreEqual(a.Pieces[i].Kind, b.Pieces[i].Kind);
            }
        }

        [Test]
        public void KeepsClearOfRoadsQuestPlacesAndLots()
        {
            foreach (int seed in new[] { 1, 7, 61724, 99991 })
                foreach (StripPiece p in Plan(seed).Pieces)
                {
                    if (p.Kind == StripKind.Arch) continue;
                    Assert.IsFalse(Blocked(p.X, p.Z, StripFieldPlan.Room(p.Kind) * p.Scale * 0.99f), p.Kind + " stands on taken ground, seed " + seed);
                }
        }

        [Test]
        public void GrowthsKeepClearOfTheWayTheBloomAndEachOther()
        {
            foreach (int seed in new[] { 3, 61724 })
            {
                StripField f = Plan(seed);
                for (int i = 0; i < f.Pieces.Count; i++)
                {
                    StripPiece p = f.Pieces[i];
                    if (p.Kind == StripKind.Way || p.Kind == StripKind.Arch) continue;
                    float room = StripFieldPlan.Room(p.Kind) * p.Scale;
                    if (p.Kind != StripKind.Lamp)
                    {
                        Assert.Greater(StripFieldPlan.WayGap(f, p.X, p.Z), StripFieldPlan.WayWidth * 0.5f + room, p.Kind + " on the way");
                        Assert.Greater(Math.Sqrt(p.X * p.X + p.Z * p.Z), f.RingRadius + StripFieldPlan.WayWidth * 0.5f + room, p.Kind + " on the ring");
                    }
                    for (int j = 0; j < i; j++)
                    {
                        StripPiece q = f.Pieces[j];
                        if (q.Kind == StripKind.Way || q.Kind == StripKind.Arch) continue;
                        float ex = q.X - p.X, ez = q.Z - p.Z, need = room + StripFieldPlan.Room(q.Kind) * q.Scale;
                        Assert.GreaterOrEqual(ex * ex + ez * ez, need * need, p.Kind + " inside " + q.Kind);
                    }
                }
            }
        }

        [Test]
        public void LargerAndDenserTowardsTheEmberbloom()
        {
            StripField f = Plan(61724);
            int near = 0, far = 0, ember = 0, glass = 0;
            float nearHeight = 0f, farHeight = 0f;
            bool[] sizes = new bool[3];
            foreach (StripPiece p in f.Pieces)
            {
                if (!StripFieldPlan.Growth(p.Kind)) continue;
                if (StripFieldPlan.Ember(p.Kind)) ember++; else glass++;
                sizes[((int)p.Kind - (int)StripKind.EmberSmall) % 3] = true;
                float h = StripFieldPlan.Height(p.Kind) * p.Scale;
                if (Math.Sqrt(p.X * p.X + p.Z * p.Z) < 110f) { near++; nearHeight += h; } else { far++; farHeight += h; }
            }
            Assert.Greater(near, far * 2, "denser near the Emberbloom");
            Assert.Greater(nearHeight / near, farHeight / Math.Max(1, far) * 1.3f, "larger near the Emberbloom");
            Assert.Greater(ember, 30);
            Assert.Greater(glass, 30);
            Assert.IsTrue(sizes[0] && sizes[1] && sizes[2], "three sizes");
        }

        [Test]
        public void ClustersWithGapsAndNoGrid()
        {
            StripField f = Plan(61724);
            List<StripPiece> g = new List<StripPiece>();
            foreach (StripPiece p in f.Pieces) if (StripFieldPlan.Growth(p.Kind)) g.Add(p);
            // The distance to the nearest neighbour varies a lot in clusters and hardly at all in a grid.
            double sum = 0, sq = 0;
            HashSet<int> xs = new HashSet<int>();
            foreach (StripPiece p in g)
            {
                double best = double.MaxValue;
                foreach (StripPiece q in g)
                {
                    double d = Math.Sqrt((p.X - q.X) * (p.X - q.X) + (p.Z - q.Z) * (p.Z - q.Z));
                    if (d > 0.001 && d < best) best = d;
                }
                sum += best; sq += best * best;
                xs.Add((int)Math.Round(p.X * 100f));
            }
            double mean = sum / g.Count, spread = Math.Sqrt(Math.Max(0.0, sq / g.Count - mean * mean));
            Assert.Greater(spread / mean, 0.3, "nearest neighbours are too even: a grid");
            Assert.Greater(xs.Count, g.Count * 0.9, "pieces share rows");
            Assert.GreaterOrEqual(f.Clusters, 20);
            Assert.LessOrEqual(f.Blocks, 5);
        }

        [Test]
        public void OnlyTallPiecesAreSolidAndTheWayReachesTheRing()
        {
            foreach (StripKind kind in Enum.GetValues(typeof(StripKind)))
                Assert.AreEqual(StripFieldPlan.Height(kind) > StripFieldPlan.SolidFrom, StripFieldPlan.Solids(kind).Length > 0, kind.ToString());
            StripField f = Plan(61724);
            int n = f.WayX.Count, lamps = 0, ruins = 0;
            Assert.AreEqual(f.RingRadius, Math.Sqrt(f.WayX[n - 1] * f.WayX[n - 1] + f.WayZ[n - 1] * f.WayZ[n - 1]), 0.5);
            foreach (StripPiece p in f.Pieces)
            {
                if (p.Kind == StripKind.Lamp) lamps++;
                if (p.Kind >= StripKind.RuinArch && p.Kind <= StripKind.RuinStair) ruins++;
            }
            Assert.GreaterOrEqual(lamps, 8);
            Assert.AreEqual(3, ruins);
        }
    }
}
