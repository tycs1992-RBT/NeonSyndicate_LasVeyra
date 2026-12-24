using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>How the four kinds of swarmer move and bite: a sign everyone can read before every bite, few attackers at once, the ring they wait in, the leap and the chain.</summary>
    public sealed class SwarmRulesTests
    {
        [Test]
        public void EveryTableKnowsAllFourKinds()
        {
            foreach (float[] table in new[] { SwarmRules.Speed, SwarmRules.Push, SwarmRules.Strikes, SwarmRules.Waits, SwarmRules.WindUp, SwarmRules.LeapTime, SwarmRules.Rests, SwarmMesh.Radius, SwarmMesh.Tall, SwarmMesh.Stride })
            {
                Assert.AreEqual(SwarmMesh.Kinds, table.Length);
                foreach (float v in table) Assert.Greater(v, 0f);
            }
        }

        [Test]
        public void EveryBiteIsAnnouncedAndFollowedByARest()
        {
            for (int k = 0; k < SwarmMesh.Kinds; k++)
            {
                Assert.GreaterOrEqual(SwarmRules.WindUp[k], 0.45f, (SwarmKind)k + " can be seen coming");
                Assert.Less(SwarmRules.LeapTime[k], SwarmRules.WindUp[k]);
                Assert.Greater(SwarmRules.Rests[k], SwarmRules.WindUp[k], (SwarmKind)k + " leaves a gap");
            }
        }

        [Test]
        public void FewAttackAtOnceAndMoreInHigherTiers()
        {
            Assert.AreEqual(2, SwarmRules.BitesAtOnce(1));
            Assert.AreEqual(5, SwarmRules.BitesAtOnce(5));
            Assert.AreEqual(2, SwarmRules.BitesAtOnce(-1));
            Assert.AreEqual(5, SwarmRules.BitesAtOnce(12));
            for (int t = 2; t <= HordeRules.Tiers; t++) { Assert.GreaterOrEqual(SwarmRules.BitesAtOnce(t), SwarmRules.BitesAtOnce(t - 1)); Assert.Less(SwarmRules.BetweenBites(t), SwarmRules.BetweenBites(t - 1)); }
        }

        [Test]
        public void TheOnesThatWaitSurroundHim()
        {
            Vector3 him = new Vector3(40f, 3f, -20f);
            for (int kind = 0; kind < SwarmMesh.Kinds; kind++)
            {
                int[] quarter = new int[4];
                for (int i = 0; i < 40; i++)
                {
                    Vector3 p = SwarmRules.RingPoint(him, i, kind, 7f);
                    Assert.AreEqual(him.y, p.y);
                    float d = MathUtil.FlatDistance(p, him);
                    Assert.That(d, Is.InRange(SwarmRules.Waits[kind] - 0.01f, SwarmRules.Waits[kind] + 1.1f));
                    quarter[(p.x > him.x ? 1 : 0) + (p.z > him.z ? 2 : 0)]++;
                }
                foreach (int q in quarter) Assert.GreaterOrEqual(q, 5, (SwarmKind)kind + " leaves no side open");
            }
        }

        [Test]
        public void TheRingTurnsAndSparkHoundsCircleFaster()
        {
            Vector3 a = SwarmRules.RingPoint(Vector3.zero, 2, (int)SwarmKind.CinderMite, 0f), b = SwarmRules.RingPoint(Vector3.zero, 2, (int)SwarmKind.CinderMite, 0.5f);
            Vector3 c = SwarmRules.RingPoint(Vector3.zero, 2, (int)SwarmKind.SparkHound, 0f), d = SwarmRules.RingPoint(Vector3.zero, 2, (int)SwarmKind.SparkHound, 0.5f);
            Assert.Greater(Vector3.Distance(a, b), 0.1f);
            Assert.Greater(Vector3.Angle(c, d), Vector3.Angle(a, b) * 2f);
        }

        [Test]
        public void ALeapBeginsAndEndsOnTheGround()
        {
            for (int kind = 0; kind < 3; kind++)
            {
                Assert.AreEqual(0f, SwarmRules.LeapHeight(kind, 0f, 4f), 1e-4f);
                Assert.AreEqual(0f, SwarmRules.LeapHeight(kind, 1f, 4f), 1e-4f);
                Assert.AreEqual(0f, SwarmRules.LeapHeight(kind, 3f, 4f), 1e-4f);
                Assert.Greater(SwarmRules.LeapHeight(kind, 0.5f, 4f), 0.3f);
                Assert.LessOrEqual(SwarmRules.LeapHeight(kind, 0.5f, 40f), 1.31f, "never higher than his chest");
            }
            Assert.AreEqual(0f, SwarmRules.LeapHeight((int)SwarmKind.GlassEye, 0.5f, 4f), "the eye floats and does not leap");
        }

        [Test]
        public void TheWheelOfFourHoldsForSwarmersToo()
        {
            for (int a = 0; a < 4; a++)
            {
                WarFamily by = (WarFamily)a, beaten = GauntletRules.Beats(by);
                Assert.Greater(SwarmRules.Factor(by, beaten), 1f);
                Assert.Less(SwarmRules.Factor(beaten, by), 1f);
                Assert.AreEqual(1f, SwarmRules.Factor(by, by));
                // With the winning family one light hit is enough up to the fifth tier.
                Assert.GreaterOrEqual(SwarmRules.Factor(by, beaten) * 100f, HordeRules.SwarmHealth(HordeRules.Tiers, 100f, 1f));
            }
        }

        [Test]
        public void AChainGoesToTheNearestThatItHasNotMet()
        {
            SwarmAgent[] all = new SwarmAgent[5];
            for (int i = 0; i < all.Length; i++) all[i].Pos = new Vector3(i * 2f, 0f, 0f);
            bool[] met = new bool[5], alive = { true, true, true, true, true };
            List<int> way = new List<int>();
            int at = 0;
            met[0] = true;
            for (int hop = 0; hop < SwarmRules.ChainHops; hop++)
            {
                int next = SwarmRules.NextOf(all, met, alive, all[at].Pos, SwarmRules.ChainReach);
                if (next < 0) break;
                met[next] = true;
                way.Add(next);
                at = next;
            }
            Assert.AreEqual(new[] { 1, 2, 3, 4 }, way.ToArray());
            met = new bool[5];
            alive[1] = alive[2] = false;
            Assert.AreEqual(-1, SwarmRules.NextOf(all, new[] { true, false, false, false, false }, alive, all[0].Pos, SwarmRules.ChainReach), "over a gap of six metres it does not reach");
            Assert.AreEqual(3, SwarmRules.NextOf(all, new[] { true, false, false, false, false }, alive, all[0].Pos, 7f));
        }

        [Test]
        public void AFullChainIsQuickAndDeadly()
        {
            Assert.LessOrEqual(SwarmRules.ChainHops * SwarmRules.ChainStep, 0.75f, "twelve steps are over before he has turned");
            Assert.GreaterOrEqual(SwarmRules.ChainBlow, HordeRules.Tier(4).Health, "it breaks everything up to the fourth tier");
        }
    }
}
