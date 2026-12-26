using System.Collections.Generic;
using NUnit.Framework;

namespace NeonSyndicate.Tests.EditMode
{
    /// <summary>The crystal fighters: signs long enough to answer, an answer for every attack, mixed squads, wards, wheel and clash.</summary>
    public sealed class CrewRulesTests
    {
        private static readonly CrewKind[] Kinds = { CrewKind.Striker, CrewKind.Caster, CrewKind.Warder, CrewKind.Handler };
        private static readonly WarFamily[] Families = { WarFamily.Ember, WarFamily.Storm, WarFamily.Void, WarFamily.Glass };

        [Test]
        public void EverySignIsLongEnoughToBeAnswered()
        {
            foreach (CrewKind k in Kinds)
                foreach (WarFamily f in Families)
                    for (int rank = 0; rank <= 2; rank++)
                        foreach (CrewMove m in CrewRules.Moves(k, f, rank))
                        {
                            Assert.GreaterOrEqual(m.Tell, CrewRules.MinTell, f + " " + k + " " + m.Name);
                            // The hardest level shortens every wind-up: the fight never goes below the floor.
                            Assert.GreaterOrEqual(System.Math.Max(CrewRules.MinTell, m.Tell * 0.85f), 0.45f, m.Name);
                            Assert.Less(m.Tell, 2f, m.Name);
                        }
        }

        [Test]
        public void EveryAttackHasOneBestAnswer()
        {
            HashSet<BattleAnswer> seen = new HashSet<BattleAnswer>();
            foreach (CrewKind k in Kinds)
                foreach (WarFamily f in Families)
                    for (int rank = 0; rank <= 2; rank++)
                    {
                        CrewMove[] moves = CrewRules.Moves(k, f, rank);
                        Assert.Greater(moves.Length, 1, f + " " + k);
                        bool hurts = false;
                        foreach (CrewMove m in moves)
                        {
                            Assert.IsFalse(string.IsNullOrEmpty(m.Name));
                            if (m.Damage <= 0f) continue;
                            hurts = true;
                            Assert.AreNotEqual(BattleAnswer.None, m.Best, m.Name);
                            seen.Add(m.Best);
                        }
                        Assert.IsTrue(hurts, f + " " + k + " never attacks");
                    }
            foreach (BattleAnswer a in new[] { BattleAnswer.Guard, BattleAnswer.Parry, BattleAnswer.Catch, BattleAnswer.Slip, BattleAnswer.Clash })
                Assert.IsTrue(seen.Contains(a), a + " answers nothing");
        }

        [Test]
        public void OnlyElitesAndChampionsClash()
        {
            foreach (CrewKind k in Kinds)
                foreach (WarFamily f in Families)
                    for (int rank = 0; rank <= 2; rank++)
                    {
                        bool clash = false;
                        foreach (CrewMove m in CrewRules.Moves(k, f, rank)) clash |= m.Best == BattleAnswer.Clash;
                        Assert.AreEqual(rank > 0, clash, f + " " + k + " rank " + rank);
                    }
        }

        [Test]
        public void SquadsAreMixed()
        {
            System.Random r = new System.Random(4);
            for (int round = 0; round < 60; round++)
            {
                int[] n = new int[4];
                for (int i = 0; i < 6; i++) n[(int)CrewRules.Next(n[0], n[1], n[2], n[3], n[3] == 0, (float)r.NextDouble())]++;
                Assert.GreaterOrEqual(n[0], 1, "a striker");
                Assert.GreaterOrEqual(n[1], 1, "a caster");
                Assert.LessOrEqual(n[3], 1, "one handler");
                Assert.LessOrEqual(n[2], 2, "two warders at most");
            }
            // A lone fighter never stands behind anybody.
            for (int i = 0; i < 20; i++) Assert.LessOrEqual((int)CrewRules.Next(0, 0, 0, 0, true, i / 20f), (int)CrewKind.Caster);
        }

        [Test]
        public void TwoPressAtMost()
        {
            Assert.AreEqual(1, CrewRules.MostPressing(DifficultyLevel.Story));
            Assert.AreEqual(2, CrewRules.MostPressing(DifficultyLevel.Balanced));
            Assert.AreEqual(2, CrewRules.MostPressing(DifficultyLevel.Veteran));
        }

        [Test]
        public void TheRightFamilyBreaksAWardFastAndBulletsDoLittle()
        {
            float plain = CrewRules.OnWard(10f, false, false, WarFamily.Ember, WarFamily.Glass);
            float right = CrewRules.OnWard(10f, false, true, WarFamily.Ember, WarFamily.Glass);
            float wrong = CrewRules.OnWard(10f, false, true, WarFamily.Glass, WarFamily.Ember);
            float bullet = CrewRules.OnWard(10f, true, false, WarFamily.Ember, WarFamily.Glass);
            Assert.Greater(right, plain * 1.5f);
            Assert.Less(wrong, plain * 0.7f);
            Assert.Less(bullet, plain * 0.2f);
            Assert.Greater(CrewRules.OnBalance(true, WarFamily.Storm, WarFamily.Void), 1.5f);
            Assert.Less(CrewRules.OnBalance(true, WarFamily.Void, WarFamily.Storm), 0.7f);
        }

        [Test]
        public void TheWheelHasFourSpokes()
        {
            Assert.Greater(GauntletRules.Edge(WarFamily.Ember, WarFamily.Glass), 0);
            Assert.Greater(GauntletRules.Edge(WarFamily.Glass, WarFamily.Storm), 0);
            Assert.Greater(GauntletRules.Edge(WarFamily.Storm, WarFamily.Void), 0);
            Assert.Greater(GauntletRules.Edge(WarFamily.Void, WarFamily.Ember), 0);
            foreach (WarFamily a in Families)
                foreach (WarFamily b in Families) Assert.AreEqual(0, GauntletRules.Edge(a, b) + GauntletRules.Edge(b, a));
        }

        [Test]
        public void AClashIsShortAndMashingLosesIt()
        {
            // The beats themselves are tested in ClashRulesTests; this keeps the old promise that a clash is short.
            foreach (DifficultyLevel d in new[] { DifficultyLevel.Story, DifficultyLevel.Balanced, DifficultyLevel.Veteran })
            {
                ClashScore idle = ClashRules.Begin(ClashRules.Lead(WarFamily.Storm, WarFamily.Ember, 0.5f));
                bool pressed = false;
                float t = 0f;
                while (!ClashRules.Over(idle, t))
                {
                    t += 0.05f;
                    ClashRules.Step(ref idle, ref pressed, t, ClashRules.Window(d));
                }
                Assert.LessOrEqual(t, ClashRules.Longest + 0.06f);
                Assert.IsFalse(ClashRules.Won(idle), d + ": doing nothing loses");
            }
        }

        [Test]
        public void AnswersFillTheBondAndHitsDrainIt()
        {
            Assert.Greater(AnswerRules.Bond(BattleAnswer.Clash, true), AnswerRules.Bond(BattleAnswer.Parry, true));
            Assert.Greater(AnswerRules.Bond(BattleAnswer.Parry, true), AnswerRules.Bond(BattleAnswer.Guard, true));
            Assert.Greater(AnswerRules.Bond(BattleAnswer.Guard, true), AnswerRules.Bond(BattleAnswer.Guard, false));
            Assert.Greater(AnswerRules.Drain(40f), AnswerRules.Drain(5f));
            Assert.LessOrEqual(AnswerRules.Drain(900f), 0.121f);
        }

        [Test]
        public void AnOrdinaryFighterInCrystalStandsFirmerAndLeadersKeepTheirOwn()
        {
            foreach (CrewKind k in new CrewKind[] { CrewKind.Striker, CrewKind.Caster, CrewKind.Warder, CrewKind.Handler })
            {
                Assert.That(CrewRules.Firm(k, 0), Is.InRange(1.4f, 2.2f), k.ToString());
                Assert.AreEqual(1f, CrewRules.Firm(k, 1), 1e-5f);
                Assert.AreEqual(1f, CrewRules.Firm(k, 2), 1e-5f);
            }
            Assert.Greater(CrewRules.Firm(CrewKind.Striker, 0), CrewRules.Firm(CrewKind.Caster, 0), "who strikes with his fists stands firmer than who throws");
        }
    }
}
