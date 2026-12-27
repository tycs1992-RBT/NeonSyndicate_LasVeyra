using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The rival is fair: every attack has a sign and an answer, Story is softer, and his three fights open one after the other.</summary>
    public sealed class RivalRulesTests
    {
        private static readonly RivalMove[] Blows = { RivalMove.Sweep, RivalMove.Trade, RivalMove.Panes, RivalMove.Claws, RivalMove.Rush, RivalMove.Howl, RivalMove.Inheritance };

        [Test]
        public void EveryBlowHasASignAndAnAnswer()
        {
            for (int d = 0; d < 3; d++)
                for (int i = 0; i < Blows.Length; i++)
                {
                    Assert.GreaterOrEqual(RivalRules.Sign(Blows[i], d), 0.7f, Blows[i] + " needs time to be read");
                    Assert.AreNotEqual(BattleAnswer.None, RivalRules.Best(Blows[i]), Blows[i] + " has an answer");
                    Assert.Greater(RivalRules.Reaches(Blows[i], d), 0f);
                }
            Assert.AreEqual(0f, RivalRules.Reaches(RivalMove.Leap, 2), "the leap only opens the line");
        }

        [Test]
        public void StoryIsSofter()
        {
            for (int i = 0; i < Blows.Length; i++)
            {
                Assert.Greater(RivalRules.Sign(Blows[i], 0), RivalRules.Sign(Blows[i], 1));
                Assert.Less(RivalRules.Reaches(Blows[i], 0), RivalRules.Reaches(Blows[i], 1));
                Assert.Less(RivalRules.Reaches(Blows[i], 1), RivalRules.Reaches(Blows[i], 2));
                Assert.Less(RivalRules.Reaches(Blows[i], 0) * (Blows[i] == RivalMove.Claws ? RivalRules.Claws : 1), 200f * 0.2f, "nothing takes a fifth of him on Story");
            }
            for (int f = 1; f <= 3; f++)
            {
                Assert.Less(RivalRules.Health(f, 0), RivalRules.Health(f, 1));
                Assert.Greater(RivalRules.Rest(f, 0, 0.5f), RivalRules.Rest(f, 1, 0.5f));
            }
            Assert.Less(RivalRules.SweepWide / RivalRules.SweepSeconds(0), 60f, "the line turns slowly on Story");
            Assert.AreEqual(RivalRules.Reaches(RivalMove.Rush, 0), RivalRules.Raw(RivalMove.Rush, 0, 0.35f) * 0.35f, 1e-3f);
        }

        [Test]
        public void TheyMakeALineFirstAndNeverRepeat()
        {
            Assert.AreEqual(RivalMove.Panes, RivalRules.Next(1, false, false, false, 5f, RivalMove.None, 0.3f), "side by side they throw together");
            Assert.AreEqual(RivalMove.Leap, RivalRules.Next(2, false, false, false, 5f, RivalMove.Sweep, 0.9f));
            for (int fight = 2; fight <= 3; fight++)
                for (int l = 0; l < (int)RivalMove.Count; l++)
                    for (int r = 0; r <= 20; r++)
                    {
                        RivalMove last = (RivalMove)l;
                        Assert.AreNotEqual(last, RivalRules.Next(fight, true, false, false, r * 0.8f, last, r / 20f) == RivalMove.None ? RivalMove.Count : RivalRules.Next(fight, true, false, false, r * 0.8f, last, r / 20f));
                    }
            Assert.AreEqual(RivalMove.Inheritance, RivalRules.Next(3, false, true, true, 3f, RivalMove.Claws, 0.1f));
            Assert.AreNotEqual(RivalMove.Inheritance, RivalRules.Next(3, false, true, false, 3f, RivalMove.Claws, 0.1f));
        }

        [Test]
        public void TheBeastNeverStandsBeforeHisCamera()
        {
            Vector3 him = new Vector3(3f, 0f, 2f), eye = new Vector3(3f, 2f, -4f);
            for (int i = 0; i < 24; i++)
            {
                float a = i * 15f * Mathf.Deg2Rad;
                Vector3 goal = him + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * 4f;
                foreach (float x in new[] { -2f, 2f })
                {
                    Vector3 at = RivalRules.Aside(him, eye, goal, him + new Vector3(x, 0f, -1f)), back = eye - him, to = at - him;
                    back.y = 0f;
                    Assert.AreEqual(4f, to.magnitude, 1e-3f);
                    Assert.GreaterOrEqual(Mathf.Abs(GreatRules.Angle(back, to)), RivalRules.OffView - 0.01f);
                    if (Mathf.Abs(GreatRules.Angle(back, goal - him)) < RivalRules.OffView) Assert.Greater(to.x * x, 0f, "it stays on its side");
                    else Assert.AreEqual(goal, at);
                }
            }
        }

        [Test]
        public void TheSweepIsAQuarterAndCanBeJumped()
        {
            Vector3 mid = new Vector3(3f, 1f, 2f), from = new Vector3(3f, 1f, 11f);
            Vector3 end = RivalRules.Round(mid, from, 1f, 1f);
            Assert.AreEqual(12f, end.x, 1e-3f);
            Assert.AreEqual(2f, end.z, 1e-3f);
            Assert.AreEqual(-6f, RivalRules.Round(mid, from, -1f, 1f).x, 1e-3f);
            Assert.IsTrue(RivalRules.LineMeets(0f));
            Assert.IsFalse(RivalRules.LineMeets(1f), "a jump clears it");
        }

        [Test]
        public void TheLaneIsLeftSideways()
        {
            Assert.IsTrue(RivalRules.InLane(Vector3.zero, Vector3.forward, RivalRules.LaneLong, RivalRules.LaneWide, new Vector3(0f, 0f, 15f), 0.4f));
            Assert.IsFalse(RivalRules.InLane(Vector3.zero, Vector3.forward, RivalRules.LaneLong, RivalRules.LaneWide, new Vector3(4f, 0f, 15f), 0.4f));
            Assert.IsFalse(RivalRules.InLane(Vector3.zero, Vector3.forward, RivalRules.LaneLong, RivalRules.LaneWide, new Vector3(0f, 0f, -3f), 0.4f));
        }

        [Test]
        public void TheFightsOpenOneAfterTheOther()
        {
            Assert.AreEqual(0, RivalRules.Due(0, 1, true, true), "a junior does not interest him");
            Assert.AreEqual(1, RivalRules.Due(0, 2, false, false));
            int one = RivalRules.Bit(1), two = one | RivalRules.Bit(2), all = two | RivalRules.Bit(3);
            Assert.AreEqual(0, RivalRules.Due(one, 3, false, true));
            Assert.AreEqual(2, RivalRules.Due(one, 2, true, false));
            Assert.AreEqual(3, RivalRules.Due(two, 3, true, true));
            Assert.AreEqual(0, RivalRules.Due(all, 3, true, true));
            Assert.AreEqual(0, all & 7, "the bits of the first bout, the call and the hand moves stay free");
            Assert.IsTrue(RivalRules.Open(3, true, 0, 0, false, false), "Free Roam calls any");
            Assert.IsFalse(RivalRules.Open(3, false, one, 3, true, true));
            Assert.IsTrue(RivalRules.Open(1, false, one, 0, false, false), "a won one can be fought again");
            Assert.AreEqual(12, RivalRules.Lines);
        }
    }
}
