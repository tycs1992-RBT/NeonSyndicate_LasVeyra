using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The old viaduct of the Strip: where its piers stand and where it is broken.</summary>
    public sealed class ViaductRulesTests
    {
        private static readonly Func<float, bool> Trees = z => Mathf.Abs(z + 306f) < 2f || Mathf.Abs(z + 270f) < 2f || Mathf.Abs(z + 126f) < 2f;

        private static bool Foot(ViaductKind k) { return k != ViaductKind.Drift; }

        [Test]
        public void ThePlanIsAlwaysTheSame()
        {
            List<ViaductPiece> a = ViaductRules.Plan(61724, Trees), b = ViaductRules.Plan(61724, Trees);
            Assert.AreEqual(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++) Assert.IsTrue(a[i].Kind == b[i].Kind && a[i].Z == b[i].Z && a[i].Turned == b[i].Turned);
        }

        [Test]
        public void NoPierStandsWhereSomethingIsAlready()
        {
            foreach (ViaductPiece p in ViaductRules.Plan(61724, Trees)) if (Foot(p.Kind)) Assert.IsFalse(Trees(p.Z), p.Kind + " at " + p.Z);
        }

        [Test]
        public void EveryStandingArchHasTwoFeet()
        {
            foreach (int seed in new[] { 61724, 1, 2016, 77231 })
            {
                Dictionary<float, ViaductPiece> stands = new Dictionary<float, ViaductPiece>();
                foreach (ViaductPiece p in ViaductRules.Plan(seed, Trees)) if (p.Kind <= ViaductKind.End) stands[p.Z] = p;
                foreach (ViaductPiece p in stands.Values)
                {
                    // An End keeps its whole side to the north unless it is turned.
                    bool north = p.Kind != ViaductKind.End || !p.Turned, south = p.Kind != ViaductKind.End || p.Turned;
                    ViaductPiece q;
                    Assert.AreEqual(north, stands.TryGetValue(p.Z + ViaductRules.Bay, out q) && (q.Kind != ViaductKind.End || q.Turned), "north of " + p.Z);
                    Assert.AreEqual(south, stands.TryGetValue(p.Z - ViaductRules.Bay, out q) && (q.Kind != ViaductKind.End || !q.Turned), "south of " + p.Z);
                }
            }
        }

        [Test]
        public void ItIsARuinButMostOfItStands()
        {
            foreach (int seed in new[] { 61724, 1, 2016, 77231 })
            {
                int gone = 0;
                bool[] g = ViaductRules.Gone(seed, null);
                foreach (bool b in g) if (b) gone++;
                Assert.GreaterOrEqual(gone, 5);
                Assert.Less(gone, g.Length / 4);
                Assert.IsFalse(g[0] || g[g.Length - 1], "both ends stand");
                // No gap that nothing forced is wider than two piers, and whole stretches lie between the gaps.
                int run = 0, whole = Whole(g);
                foreach (bool b in g) { run = b ? run + 1 : 0; Assert.LessOrEqual(run, 2, "seed " + seed); }
                Assert.GreaterOrEqual(whole, ViaductRules.Whole, "seed " + seed);
            }
        }

        /// <summary>The shortest row of standing piers.</summary>
        private static int Whole(bool[] gone)
        {
            int least = int.MaxValue, run = 0;
            for (int i = 0; i <= gone.Length; i++)
            {
                if (i < gone.Length && !gone[i]) { run++; continue; }
                if (run > 0) least = Math.Min(least, run);
                run = 0;
            }
            return least;
        }

        [Test]
        public void PalmsOfTheOldMedianStandInTheMiddleOfABay()
        {
            // The planner sets them every 24 m from the south edge (CityLayout.Graph, "Strip median").
            for (float z = -CityLayout.CoreHalf + 20f; z < CityLayout.CoreHalf - 20f; z += 24f)
            {
                if (z < ViaductRules.South || z > ViaductRules.North) continue;
                float from = Mathf.Repeat(z - ViaductRules.South, ViaductRules.Bay);
                Assert.AreEqual(ViaductRules.Bay * 0.5f, from, 0.01f);
            }
        }
    }
}
