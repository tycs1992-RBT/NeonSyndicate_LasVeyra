using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The Wardens of Heartfall are fair: every attack has a sign, a limit and an answer, and their geometry is right.</summary>
    public sealed class WardenRulesTests
    {
        private static readonly WardenMove[] All =
        {
            WardenMove.GateSlam, WardenMove.BrallCharge, WardenMove.PaneWall, WardenMove.DoorSlam, WardenMove.GateSweep, WardenMove.Stitch, WardenMove.ThreadSweep,
            WardenMove.SivDive, WardenMove.HuntDive, WardenMove.HuntClaws, WardenMove.HookPull, WardenMove.VaultDrop, WardenMove.MaelMaw, WardenMove.Cut
        };

        [Test]
        public void EveryAttackHasASignALimitAndAnAnswer()
        {
            for (int i = 0; i < All.Length; i++)
            {
                WardenSpec s = WardenRules.Spec(All[i], false);
                Assert.GreaterOrEqual(s.Sign, WardenRules.LeastSign, All[i] + " needs time to be read");
                Assert.Greater(s.Share, 0f, All[i] + " takes something");
                Assert.LessOrEqual(s.Share, WardenRules.MostShare, All[i] + " never takes more than the limit");
                Assert.AreNotEqual(BattleAnswer.None, s.Best, All[i] + " has an answer");
                Assert.Greater(s.Reach, 0f);
            }
            Assert.Greater(WardenRules.Spec(WardenMove.GateSlam, true).Sign, WardenRules.Spec(WardenMove.GateSlam, false).Sign, "the first slam teaches slowly");
        }

        [Test]
        public void AnsweredByAPerfectGuardMeansItCanBeGuarded()
        {
            for (int i = 0; i < All.Length; i++)
            {
                WardenSpec s = WardenRules.Spec(All[i], false);
                if (s.Best == BattleAnswer.Parry || s.Best == BattleAnswer.Guard) Assert.IsTrue(s.Block, All[i] + " must be guardable");
                if (s.Low) Assert.IsFalse(s.Block, All[i] + " is jumped, not guarded");
            }
        }

        [Test]
        public void TheOathNeverMakesASignUnreadable()
        {
            for (int i = 0; i < All.Length; i++)
            {
                float plain = WardenRules.Spec(All[i], false).Sign;
                Assert.GreaterOrEqual(WardenRules.Sign(plain, 2f, 0.72f), WardenRules.LeastSign);
                Assert.LessOrEqual(WardenRules.Sign(plain, 1.3f, 1f), plain + 1e-4f, "the Oath is never slower");
            }
            Assert.GreaterOrEqual(WardenRules.Rest(1, true, 2f, 0.72f, 0f), WardenRules.Apart, "the two never strike within half a second");
        }

        [Test]
        public void NextNeverRepeatsAndNeverAsksForAMissingBeast()
        {
            for (int pair = 0; pair < WardenRules.Pairs; pair++)
                for (int one = 0; one < 2; one++)
                {
                    WardenMove last = WardenMove.None;
                    for (int n = 0; n < 40; n++)
                    {
                        WardenMove m = WardenRules.Next(pair, one == 1, false, false, 5f, last, (n * 0.37f) % 1f);
                        Assert.AreNotEqual(WardenMove.None, m);
                        Assert.AreNotEqual(last, m, "pair " + pair + " repeats " + m);
                        if (one == 0) Assert.AreEqual(WardenWho.Man, WardenRules.Spec(m, false).Who, m + " needs the beast");
                        last = m;
                    }
                }
            Assert.AreNotEqual(WardenMove.ThreadSweep, WardenRules.Next(1, false, true, false, 5f, WardenMove.None, 0.9f), "a cut thread cannot sweep");
        }

        [Test]
        public void ShapesReachWhoStandsInThem()
        {
            Vector3 from = Vector3.zero, north = Vector3.forward;
            WardenSpec ring = WardenRules.Spec(WardenMove.GateSlam, false), lane = WardenRules.Spec(WardenMove.BrallCharge, false), cone = WardenRules.Spec(WardenMove.MaelMaw, false), drop = WardenRules.Spec(WardenMove.VaultDrop, false);
            Assert.IsTrue(WardenRules.Reaches(in ring, new Vector3(3f, 0f, 0f), from, north, from, 0f));
            Assert.IsFalse(WardenRules.Reaches(in ring, new Vector3(6f, 0f, 0f), from, north, from, 0f));
            Assert.IsTrue(WardenRules.Reaches(in lane, new Vector3(0.5f, 0f, 10f), from, north, from, 0f));
            Assert.IsFalse(WardenRules.Reaches(in lane, new Vector3(3f, 0f, 10f), from, north, from, 0f), "a step aside leaves the lane");
            Assert.IsFalse(WardenRules.Reaches(in lane, new Vector3(0f, 0f, 17f), from, north, from, 0f));
            Assert.IsTrue(WardenRules.Reaches(in cone, new Vector3(1f, 0f, 6f), from, north, from, 0f));
            Assert.IsFalse(WardenRules.Reaches(in cone, new Vector3(0f, 0f, -3f), from, north, from, 0f), "behind it is safe");
            Assert.IsTrue(WardenRules.Reaches(in drop, new Vector3(20f, 0f, 3f), from, north, new Vector3(20f, 0f, 0f), 0f));
            Assert.IsFalse(WardenRules.Reaches(in drop, new Vector3(0f, 0f, 0f), from, north, new Vector3(20f, 0f, 0f), 0f));
        }

        [Test]
        public void ADashThroughTheThreadCrossesIt()
        {
            Vector3 a = new Vector3(-5f, 1f, 0f), b = new Vector3(5f, 1f, 0f);
            Assert.IsTrue(WardenRules.Crosses(new Vector3(0f, 0f, -2f), new Vector3(0f, 0f, 2f), a, b));
            Assert.IsFalse(WardenRules.Crosses(new Vector3(0f, 0f, -2f), new Vector3(0f, 0f, -1f), a, b), "not yet through");
            Assert.IsFalse(WardenRules.Crosses(new Vector3(8f, 0f, -2f), new Vector3(8f, 0f, 2f), a, b), "past its end");
            Assert.AreEqual(2f, WardenRules.OffLine(new Vector3(0f, 7f, 2f), a, b), 1e-4f, "height does not count on the ground");
            Assert.AreEqual(3f, WardenRules.OffLine(new Vector3(8f, 0f, 0f), a, b), 1e-4f);
        }

        [Test]
        public void TheLinkCutsWhereTheTwoLinesMeet()
        {
            Vector3 a = new Vector3(-5f, 1.2f, 0f), b = new Vector3(5f, 1.2f, 0f), at;
            float apart = WardenRules.LinesApart(new Vector3(1f, 1f, -4f), new Vector3(1f, 1f, 4f), a, b, out at);
            Assert.AreEqual(0.2f, apart, 1e-3f);
            Assert.Less(apart, WardenRules.ThreadReach);
            Assert.AreEqual(1f, at.x, 1e-3f, "the cut is on their thread");
            Assert.AreEqual(1.2f, at.y, 1e-3f);
            Assert.Greater(WardenRules.LinesApart(new Vector3(1f, 6f, -4f), new Vector3(1f, 6f, 4f), a, b, out at), WardenRules.ThreadReach, "a line high over it does not cut");
            Assert.AreEqual(3f, WardenRules.LinesApart(new Vector3(8f, 1.2f, -1f), new Vector3(8f, 1.2f, 1f), a, b, out at), 1e-3f, "beside its end");
            Assert.AreEqual(2f, WardenRules.LinesApart(a + Vector3.up * 2f, b + Vector3.up * 2f, a, b, out at), 1e-3f, "side by side");
        }

        [Test]
        public void OneCutOfTheThreadIsWorthMoreThanItMendsInTenSeconds()
        {
            // His fists do about 90 a second, whatever the tier and however many fight beside him.
            float cut = 90f * HeartfallRules.OpenWorth * HeartfallRules.OpenSeconds;
            float mends = HeartfallRules.OneBody(1, 1, 1f) * WardenRules.ThreadHeals - 90f * HeartfallRules.Closed;
            Assert.Greater(cut, mends * 15f);
        }

        [Test]
        public void ACutThrowsThemFourMetresFurtherApart()
        {
            Vector3 a = new Vector3(0f, 0f, 0f), b = new Vector3(0f, 2f, 10f), toA, toB;
            WardenRules.ThrownApart(a, b, (a + b) * 0.5f, out toA, out toB);
            float before = Mathf.Abs(b.z - a.z), after = Mathf.Abs(toB.z - toA.z);
            Assert.AreEqual(before + WardenRules.ThreadThrow, after, 1e-3f);
            Assert.AreEqual(a.y, toA.y, 1e-4f);
            Assert.AreEqual(b.y, toB.y, 1e-4f);
        }

        [Test]
        public void PlatesComeOffWhoeverStruckWhileHeHasSome()
        {
            Assert.AreEqual(0, WardenRules.PlateOf(3, 3, false));
            Assert.AreEqual(1, WardenRules.PlateOf(3, 3, true));
            Assert.AreEqual(0, WardenRules.PlateOf(2, 0, true), "the beast has none left");
            Assert.AreEqual(1, WardenRules.PlateOf(0, 2, false), "the Warden has none left");
            Assert.AreEqual(WardenRules.Plates, 2 * (WardenRules.Plates / 2), "each carries half");
        }

        [Test]
        public void WordsAndFilesAreThereForEveryPair()
        {
            for (int pair = 0; pair < WardenRules.Pairs; pair++)
            {
                Assert.IsNotEmpty(WardenRules.Man(pair));
                Assert.IsNotEmpty(WardenRules.Beast(pair));
                Assert.AreNotEqual(WardenRules.Title(pair, false), WardenRules.Title(pair, true));
                Assert.LessOrEqual(WardenRules.Teaches(pair).Split(' ').Length, 7, "a teaching line has at most seven words");
                for (int line = 0; line < 4; line++) Assert.IsNotEmpty(WardenRules.Line(pair, line));
                Assert.IsTrue(WardenRules.SuitFile(pair, false).StartsWith("warden_") && WardenRules.SuitFile(pair, true).StartsWith("warden_"));
                Assert.IsTrue(WardenRules.BeastFile(pair).StartsWith("beast_"));
                Assert.Greater(WardenRules.SuitSize(pair, true), WardenRules.SuitSize(pair, false), "the one body is the larger");
                float far;
                WardenRules.EnterAt(pair, out far);
                Assert.Less(far, HeartfallRules.Radius);
            }
            Assert.AreEqual(WarFamily.Glass, WardenRules.Family(0));
            Assert.AreEqual(WarFamily.Storm, WardenRules.Family(1));
            Assert.AreEqual(WarFamily.Void, WardenRules.Family(2));
            Assert.IsTrue(WardenRules.BeastFlies(1) && !WardenRules.BeastFlies(0));
        }

        [Test]
        public void TheBarAndTheLeapAreBounded()
        {
            Assert.AreEqual(0f, WardenRules.Life(1f, 1500f, 1f, 900f), 1e-4f, "both on their floor is an empty bar");
            Assert.AreEqual(1f, WardenRules.Life(1500f, 1500f, 900f, 900f), 2e-3f);
            Assert.AreEqual(0f, WardenRules.Arc(0f, 5f), 1e-4f);
            Assert.AreEqual(5f, WardenRules.Arc(0.5f, 5f), 1e-4f);
            Assert.AreEqual(0f, WardenRules.Arc(1f, 5f), 1e-3f);
            Vector3 p = WardenRules.Round(new Vector3(10f, 2f, 10f), 90f, 5f);
            Assert.AreEqual(15f, p.x, 1e-3f);
            Assert.AreEqual(10f, p.z, 1e-3f);
            Assert.AreEqual(2f, p.y, 1e-4f);
        }
    }
}
