using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The street life planner and the name plate rules: spacing, sides, free way, clear circles, the cap, small capitals.</summary>
    public class LookPavementTests
    {
        private static List<StreetRun> One(float length)
        {
            return new List<StreetRun> { new StreetRun { Ax = 0f, Az = 0f, Bx = length, Bz = 0f, Half = 6.1f, EndA = 8f, EndB = 8f } };
        }

        [Test]
        public void EveryPartFileIsThere()
        {
            string folder = Path.Combine(Directory.GetCurrentDirectory(), "Assets", "NeonSyndicate", "Resources", "Look", "Kit");
            foreach (string part in LookPavementRules.Parts) Assert.IsTrue(File.Exists(Path.Combine(folder, part + ".bytes")), part);
            foreach (string part in LookPlateRules.Parts) Assert.IsTrue(File.Exists(Path.Combine(folder, part + ".bytes")), part);
        }

        [Test]
        public void GroupsComeEvery35To50MetresOnAlternatingSides()
        {
            StreetPlan plan = LookPavementRules.Plan(One(600f), null, 61724);
            Assert.GreaterOrEqual(plan.Groups.Count, 10);
            for (int i = 1; i < plan.Groups.Count; i++)
            {
                float step = plan.Groups[i].Along - plan.Groups[i - 1].Along;
                Assert.GreaterOrEqual(step, LookPavementRules.StepLow - 0.001f);
                Assert.LessOrEqual(step, LookPavementRules.StepHigh + 0.001f);
                Assert.AreEqual(-plan.Groups[i - 1].Side, plan.Groups[i].Side);
            }
        }

        [Test]
        public void AGroupHoldsTwoToFourDifferentThings()
        {
            StreetPlan plan = LookPavementRules.Plan(One(900f), null, 7);
            foreach (StreetGroup g in plan.Groups)
            {
                Assert.GreaterOrEqual(g.Count, 2);
                Assert.LessOrEqual(g.Count, 4);
                for (int i = 0; i < g.Count; i++)
                    for (int j = i + 1; j < g.Count; j++)
                        Assert.AreNotEqual(plan.Things[g.First + i].Kind, plan.Things[g.First + j].Kind);
            }
        }

        [Test]
        public void EveryKindLeavesTheFreeWayAndFitsItsLimits()
        {
            for (int k = 0; k < LookPavementRules.Parts.Length; k++)
            {
                Assert.GreaterOrEqual(LookPavementRules.Free(k), LookPavementRules.FreeWay, LookPavementRules.Parts[k]);
                Assert.LessOrEqual(LookPavementRules.Along[k], 3.5f);
                Assert.Less(LookPavementRules.Back[k], LookPavementRules.Depth[k]);
            }
        }

        [Test]
        public void ThingsStandOnThePavementAndAwayFromCrossings()
        {
            List<StreetRun> runs = One(500f);
            StreetPlan plan = LookPavementRules.Plan(runs, null, 3);
            foreach (StreetThing t in plan.Things)
            {
                float off = Mathf.Abs(t.Z);
                Assert.GreaterOrEqual(off - (LookPavementRules.Depth[t.Kind] - LookPavementRules.Back[t.Kind]), runs[0].Half + LookPavementRules.FreeWay - 0.001f);
                Assert.LessOrEqual(off + LookPavementRules.Back[t.Kind], runs[0].Half + LookPavementRules.Pavement);
                Assert.GreaterOrEqual(t.X, 8f + LookPavementRules.EndClear);
                Assert.LessOrEqual(t.X, 500f - 8f - LookPavementRules.EndClear);
                // The back looks away from the road: left of a run towards +x is +z.
                Assert.AreEqual(t.Z > 0f ? 0f : 180f, Mathf.Abs(t.Yaw), 0.01f);
            }
        }

        [Test]
        public void NothingStandsInAClearCircle()
        {
            StreetPlan free = LookPavementRules.Plan(One(600f), null, 11);
            List<StreetClear> clear = new List<StreetClear>();
            foreach (StreetThing t in free.Things) clear.Add(new StreetClear { X = t.X, Z = t.Z, R = 3f });
            StreetPlan plan = LookPavementRules.Plan(One(600f), clear, 11);
            foreach (StreetThing t in plan.Things)
                foreach (StreetClear c in clear)
                    Assert.Greater(Mathf.Sqrt((t.X - c.X) * (t.X - c.X) + (t.Z - c.Z) * (t.Z - c.Z)), c.R * 0.5f);
            // A street that is clear nowhere gets nothing at all.
            List<StreetClear> all = new List<StreetClear> { new StreetClear { X = 300f, Z = 0f, R = 400f } };
            StreetPlan none = LookPavementRules.Plan(One(600f), all, 11);
            Assert.AreEqual(0, none.Things.Count);
            Assert.Greater(none.Refused, 0);
        }

        [Test]
        public void TheCityNeverGetsMoreThanItsShare()
        {
            List<StreetRun> runs = new List<StreetRun>();
            for (int i = 0; i < 120; i++) runs.Add(new StreetRun { Ax = 0f, Az = i * 60f, Bx = 300f, Bz = i * 60f, Half = 7.5f, EndA = 8f, EndB = 8f });
            StreetPlan plan = LookPavementRules.Plan(runs, null, 61724);
            Assert.AreEqual(LookPavementRules.MostGroups, plan.Groups.Count);
            int things = 0;
            foreach (StreetGroup g in plan.Groups) { Assert.AreEqual(things, g.First); things += g.Count; }
            Assert.AreEqual(things, plan.Things.Count);
            StreetPlan again = LookPavementRules.Plan(runs, null, 61724);
            Assert.AreEqual(plan.Things.Count, again.Things.Count);
            for (int i = 0; i < things; i++) Assert.AreEqual(plan.Things[i].X, again.Things[i].X);
        }

        [Test]
        public void OnlyCityStreetsAreBusy()
        {
            Assert.IsTrue(LookPavementRules.Busy(RoadKind.Avenue, District.LasVeyraCore));
            Assert.IsFalse(LookPavementRules.Busy(RoadKind.Highway, District.LasVeyraCore));
            Assert.IsFalse(LookPavementRules.Busy(RoadKind.Street, District.QuartzBadlands));
        }

        [Test]
        public void NamesBecomeSmallCapitals()
        {
            Assert.AreEqual("R<size=50>ESONANCE</size> A<size=50>RCHIVE</size>", LookPlateRules.SmallCaps("Resonance Archive"));
            Assert.AreEqual("D<size=50>ANTE</size> R<size=50>OOK'S</size>\nC<size=50>RYSTAL</size> F<size=50>ORGE</size>", LookPlateRules.SmallCaps("DANTE ROOK'S\nCRYSTAL FORGE"));
            Assert.AreEqual("", LookPlateRules.SmallCaps(null));
        }

        [Test]
        public void PlatesPickBreakAndFit()
        {
            Assert.AreEqual(PlateKind.Chain, LookPlateRules.Pick("Dante Rook's Crystal Forge"));
            Assert.AreEqual(PlateKind.Stone, LookPlateRules.Pick("RESONANCE ARCHIVE"));
            Assert.AreEqual(LookPlateRules.Pick("Veyra Lofts"), LookPlateRules.Pick("VEYRA LOFTS"));
            Assert.AreEqual(12, LookPlateRules.BreakAt("DANTE ROOK'S CRYSTAL FORGE"));
            Assert.AreEqual(-1, LookPlateRules.BreakAt("ARCHIVE"));
            Assert.AreEqual(-1, LookPlateRules.BreakAt("TWO\nLINES HERE"));
            Assert.AreEqual(0.5f, LookPlateRules.Fit(6f, 0.5f, 3f, 1f), 0.0001f);
            Assert.AreEqual(1.5f, LookPlateRules.Fit(1f, 0.2f, 3f, 1f), 0.0001f);
            Assert.Less(LookPlateRules.UsableWide(PlateKind.Scroll, 3f), LookPlateRules.UsableWide(PlateKind.Stone, 3f));
        }
    }
}
