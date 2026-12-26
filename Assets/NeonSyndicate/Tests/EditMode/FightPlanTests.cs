using NUnit.Framework;

namespace NeonSyndicate.Tests.EditMode
{
    /// <summary>The test player chooses his hand moves like a person: by distance, never what the enemies know, never one move three times in a row.</summary>
    public sealed class FightPlanTests
    {
        private static FightSight At(float distance, int close = 1, float energy = 100f) { return new FightSight { Distance = distance, Close = close, Energy = energy, Known = -1, Last = -1 }; }

        [Test]
        public void FromFarOnlyWhatFliesOrRunsIsChosen([Values(5f, 8f, 12f)] float distance)
        {
            for (int i = 0; i < 100; i++)
            {
                int m = FightPlan.Next(At(distance, 0), i / 100f);
                Assert.IsTrue(m == (int)HandMove.Palm || m == (int)HandMove.Volley || m == (int)HandMove.Beam || m == (int)HandMove.Dash, distance + " m: " + m);
            }
        }

        [Test]
        public void NearByEveryCloseMoveComesUp()
        {
            bool[] seen = new bool[HandMoveRules.Moves];
            for (int i = 0; i < 400; i++) seen[FightPlan.Next(At(2f, 3), i / 400f)] = true;
            foreach (HandMove m in new[] { HandMove.Fists, HandMove.UpperSlam, HandMove.Charged, HandMove.Clap, HandMove.Pound, HandMove.Dash }) Assert.IsTrue(seen[(int)m], m.ToString());
            Assert.IsFalse(seen[(int)HandMove.GiantHand], "it waits for an enemy who sways");
        }

        [Test]
        public void WhatTheEnemiesKnowIsNeverChosen()
        {
            for (int known = 0; known < HandMoveRules.Moves; known++)
                foreach (float d in new[] { 2f, 5f, 9f })
                    for (int i = 0; i < 60; i++)
                    {
                        FightSight s = At(d, 2);
                        s.Known = known;
                        Assert.AreNotEqual(known, FightPlan.Next(s, i / 60f));
                    }
        }

        [Test]
        public void NoMoveComesThreeTimesInARow()
        {
            System.Random rnd = new System.Random(5);
            int last = -1, again = 0;
            for (int i = 0; i < 2000; i++)
            {
                FightSight s = At((float)rnd.NextDouble() * 9f, rnd.Next(4), (float)rnd.NextDouble() * 100f);
                s.Last = last;
                s.Again = again;
                int m = FightPlan.Next(s, (float)rnd.NextDouble());
                if (m < 0) continue;
                again = m == last ? again + 1 : 1;
                last = m;
                Assert.LessOrEqual(again, 2);
            }
        }

        [Test]
        public void WithoutEnergyHeUsesHisFistsAndHisFeet()
        {
            for (int i = 0; i < 50; i++)
            {
                int near = FightPlan.Next(At(2f, 2, 0f), i / 50f), far = FightPlan.Next(At(10f, 0, 0f), i / 50f);
                Assert.AreNotEqual((int)HandMove.Clap, near);
                Assert.AreEqual((int)HandMove.Dash, far);
            }
            Assert.AreEqual(-1, FightPlan.Next(new FightSight { Distance = 30f, Known = (int)HandMove.Dash, Last = -1 }, 0.5f), "he walks nearer");
        }

        [Test]
        public void ThreeMovesOpenALinkAndEveryMoveHasItsPresses()
        {
            Assert.AreEqual((int)HandMove.GiantHand, FightPlan.LinkOf((int)HandMove.UpperSlam));
            Assert.AreEqual((int)HandMove.Pound, FightPlan.LinkOf((int)HandMove.Clap));
            Assert.AreEqual((int)HandMove.Dash, FightPlan.LinkOf((int)HandMove.Palm));
            Assert.AreEqual(-1, FightPlan.LinkOf((int)HandMove.Fists));
            Assert.AreEqual(HandMoveRules.Moves, HandPresses.OnPad.Length);
            Assert.AreEqual(HandMoveRules.Moves, HandPresses.OnKeys.Length);
            Assert.AreEqual(HandMoveRules.Moves, HandPresses.Rests.Length);
            for (int i = 0; i < HandMoveRules.Moves; i++)
            {
                Assert.Greater(HandPresses.Length(HandPresses.OnPad[i]), 0f);
                foreach (HandPress p in HandPresses.OnKeys[i]) Assert.IsTrue(p.To > p.From && p.Which != HandKey.Heavy, "a mouse has no heavy button");
            }
        }
    }
}
