using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace NeonSyndicate.Tests.EditMode
{
    /// <summary>
    /// The crystal attacks of the six bosses that had no new attack: each has exactly one, the answers are spread fairly, the
    /// signs are long enough to answer, no single one kills a healthy player, and a good answer is worth it.
    /// </summary>
    public sealed class BossCrystalTests
    {
        private static readonly BattleAnswer[] Asked = { BattleAnswer.Catch, BattleAnswer.Slip, BattleAnswer.Clash };

        [Test]
        public void ExactlyTheBossesWithoutANewAttackHaveOne()
        {
            HashSet<string> need = new HashSet<string>();
            foreach (BossEntry e in BossCatalog.All)
                if (e.SecondMove == BossMove.None && e.ThirdMove == BossMove.None && e.Id != "valve_guardian") need.Add(e.Id);
            Assert.AreEqual(6, need.Count, "bosses without a new attack of an earlier run (the Valve Guardian has its steam lanes)");
            Dictionary<string, int> has = new Dictionary<string, int>();
            foreach (BossCrystalMove m in BossCrystalRules.All)
            {
                int n;
                has.TryGetValue(m.Boss, out n);
                has[m.Boss] = n + 1;
                Assert.IsTrue(need.Contains(m.Boss), m.Boss + " has another new attack already, or is no boss");
                Assert.AreSame(m, BossCrystalRules.Of(m.Boss));
                Assert.IsFalse(string.IsNullOrEmpty(m.Name));
            }
            foreach (string id in need) Assert.IsTrue(has.ContainsKey(id) && has[id] == 1, id + " needs exactly one");
            Assert.IsNull(BossCrystalRules.Of("valve_guardian"));
            Assert.IsNull(BossCrystalRules.Of(null));
        }

        [Test]
        public void TwoAskForEachAnswer()
        {
            foreach (BattleAnswer a in Asked)
            {
                int n = 0;
                foreach (BossCrystalMove m in BossCrystalRules.All) if (m.Best == a) n++;
                Assert.AreEqual(2, n, a.ToString());
            }
        }

        [Test]
        public void TheShapeFitsTheAnswer()
        {
            foreach (BossCrystalMove m in BossCrystalRules.All)
                switch (m.Best)
                {
                    case BattleAnswer.Clash: Assert.AreEqual(BossCrystalShape.Blow, m.Shape, m.Name); break;
                    case BattleAnswer.Catch: Assert.IsTrue(m.Shape == BossCrystalShape.Lance || m.Shape == BossCrystalShape.Ray, m.Name); break;
                    default: Assert.IsTrue(m.Shape == BossCrystalShape.Rush || m.Shape == BossCrystalShape.Wave, m.Name); break;
                }
        }

        [Test]
        public void SignsAreClearOnEveryDifficulty()
        {
            foreach (BossCrystalMove m in BossCrystalRules.All)
                foreach (float windup in new[] { 1.45f, 1f, 0.85f })
                {
                    float sign = BossCrystalRules.Sign(m, windup);
                    Assert.GreaterOrEqual(sign, 0.6f, m.Name);
                    Assert.LessOrEqual(sign, 0.9f, m.Name);
                    // A person needs a quarter of a second to see it, and what flies must not leave before that.
                    Assert.Greater(sign - (m.Shape == BossCrystalShape.Ray || m.Shape == BossCrystalShape.Blow ? 0f : m.Live), 0.25f, m.Name);
                }
        }

        [Test]
        public void ItComesAboutEveryTenToFourteenSeconds()
        {
            for (int i = 0; i <= 10; i++)
            {
                float gap = BossCrystalRules.Gap(i / 10f);
                Assert.GreaterOrEqual(gap, 10f);
                Assert.LessOrEqual(gap + BossCrystalRules.Patience, 14.01f);
            }
            Assert.LessOrEqual(BossCrystalRules.SlowestGap, 14.01f);
            Assert.Less(BossCrystalRules.First, 8f, "it belongs to the first phase already");
        }

        [Test]
        public void NoneKillsAHealthyPlayer()
        {
            float[] taken = { 0.35f, 0.62f, 1f };
            foreach (BossCrystalMove m in BossCrystalRules.All)
                for (int d = 0; d < 3; d++)
                    foreach (float health in new[] { 100f, 180f, 420f })
                        foreach (float level in new[] { 1f, 2.2f, 5f })
                        {
                            float strike = BossCatalog.Find(m.Boss).Hit * level;
                            float all = BossCrystalRules.Hit(m, strike, health, d, taken[d]) * m.Hits * taken[d];
                            Assert.Greater(all, 0f, m.Name);
                            Assert.LessOrEqual(all, health * 0.5f + 0.01f, m.Name + " difficulty " + d + " level " + level);
                            // Even a clash that is lost (15 and a part of the blow) leaves a healthy player on his feet.
                            Assert.Less(all * BossCrystalRules.ClashLost + 15f, health, m.Name);
                        }
        }

        [Test]
        public void AGoodAnswerIsWorthIt()
        {
            foreach (BattleAnswer a in Asked)
            {
                Assert.GreaterOrEqual(BossCrystalRules.Opening(a), 1.5f, a.ToString());
                Assert.LessOrEqual(BossCrystalRules.Opening(a), 2.5f, a.ToString());
                Assert.GreaterOrEqual(BossCrystalRules.Balance(a), 0.25f, a.ToString());
                Assert.Less(BossCrystalRules.Balance(a), 1f, a.ToString());
            }
            Assert.Greater(BossCrystalRules.Opening(BattleAnswer.Clash), BossCrystalRules.Opening(BattleAnswer.Slip));
            Assert.AreEqual(0f, BossCrystalRules.Opening(BattleAnswer.Guard));
            Assert.AreEqual(0f, BossCrystalRules.Balance(BattleAnswer.None));
        }

        [Test]
        public void AClashHurtsABossButIsNoShortCut()
        {
            foreach (float health in new[] { 700f, 2000f, 5000f, 20000f })
            {
                float hurt = BossCrystalRules.ClashDamage(health);
                Assert.GreaterOrEqual(hurt, 60f);
                Assert.Less(hurt, health * 0.1f, "health " + health);
            }
        }

        [Test]
        public void AWaveArrivesWhenTheSignEnds()
        {
            BossCrystalMove wave = Array.Find(BossCrystalRules.All, m => m.Shape == BossCrystalShape.Wave);
            for (float distance = 3f; distance <= BossCrystalRules.Starts(wave) + 2f; distance += 1f)
                foreach (float sign in new[] { 0.6f, 0.72f, 0.9f })
                {
                    float body = 2f, speed = BossCrystalRules.WaveSpeed(distance, body, sign), leaves = BossCrystalRules.WaveStart(distance, body, sign, speed);
                    Assert.GreaterOrEqual(speed, BossCrystalRules.SlowWave);
                    Assert.LessOrEqual(speed, BossCrystalRules.FastWave);
                    Assert.GreaterOrEqual(leaves, 0.1f, "the player sees the ring before it runs");
                    Assert.AreEqual(sign, leaves + Math.Max(0f, distance - body) / speed, 0.02f, "distance " + distance);
                }
        }

        [Test]
        public void ARushPassesThePlayerWhenTheSignEnds()
        {
            BossCrystalMove rush = Array.Find(BossCrystalRules.All, m => m.Shape == BossCrystalShape.Rush);
            foreach (float distance in new[] { 1f, 6f, 13f })
            {
                float length = distance + 4.5f, leaves = BossCrystalRules.RushStart(distance, length, 0.8f, rush.Live);
                Assert.AreEqual(0.8f, leaves + rush.Live * distance / length, 0.001f);
                Assert.GreaterOrEqual(leaves, 0.8f * BossCrystalRules.Follow, "he does not leave before his aim stands");
            }
        }

        [Test]
        public void SteppingAsideIsAnAnswerToo()
        {
            Assert.IsTrue(BossCrystalRules.InLane(5f, 0f, 10f, 1.5f, 0.4f));
            Assert.IsFalse(BossCrystalRules.InLane(5f, 2.2f, 10f, 1.5f, 0.4f));
            Assert.IsFalse(BossCrystalRules.InLane(11f, 0f, 10f, 1.5f, 0.4f));
            Assert.IsTrue(BossCrystalRules.InBlow(4f, 30f, 5f, 58f, 0.4f));
            Assert.IsFalse(BossCrystalRules.InBlow(4f, 90f, 5f, 58f, 0.4f));
            Assert.IsFalse(BossCrystalRules.InBlow(6f, 0f, 5f, 58f, 0.4f));
            foreach (BossCrystalMove m in BossCrystalRules.All)
            {
                Assert.Greater(BossCrystalRules.Starts(m), 3f, m.Name);
                Assert.Less(BossCrystalRules.Starts(m), m.Reach, m.Name);
            }
        }
    }
}
