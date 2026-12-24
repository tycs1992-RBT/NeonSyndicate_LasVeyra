using System.Collections.Generic;
using NUnit.Framework;

namespace NeonSyndicate.Tests
{
    /// <summary>The rules of the Proving Ring: who steps out, when a bout ends, medals and what they pay, the first bout and the table of trials.</summary>
    public sealed class RingRulesTests
    {
        [Test]
        public void ABoutHasTheChosenNumberAndKind()
        {
            RingSetup s = new RingSetup { Kind = (int)RingKind.Caster, Family = 2, Number = 6, Rank = 1 };
            RingFoe[] foes = RingRules.Compose(s, 5);
            Assert.AreEqual(6, foes.Length);
            foreach (RingFoe f in foes)
            {
                Assert.AreEqual(CrewKind.Caster, f.Kind);
                Assert.AreEqual(WarFamily.Void, f.Family);
                Assert.AreEqual(1, f.Rank);
                Assert.AreEqual(BattleAnswer.None, f.Offer);
            }
        }

        [Test]
        public void NumbersStayInTheirRange()
        {
            RingSetup s = new RingSetup { Kind = 99, Family = -3, Number = 40, Rank = 7, Main = 5, Off = 5, Pet = 12, Heart = 9, Quick = new[] { 99 } };
            s.Fix(5);
            Assert.AreEqual(4, s.Kind);
            Assert.AreEqual(0, s.Family);
            Assert.AreEqual(RingRules.MaxFoes, s.Number);
            Assert.AreEqual(2, s.Rank);
            Assert.AreNotEqual(s.Main, s.Off);
            Assert.AreEqual(4, s.Pet);
            Assert.AreEqual(3, s.Heart);
            Assert.AreEqual(4, s.Quick.Length);
            Assert.AreEqual(1, RingRules.Compose(new RingSetup { Number = -2 }, 1).Length);
            Assert.AreEqual(3, RingRules.Compose(null, 1).Length);
        }

        [Test]
        public void AMixedBoutMixesKindsAndFamilies()
        {
            RingSetup s = new RingSetup { Number = 10 };
            for (int seed = 0; seed < 20; seed++)
            {
                RingFoe[] foes = RingRules.Compose(s, seed);
                HashSet<CrewKind> kinds = new HashSet<CrewKind>();
                for (int i = 0; i < foes.Length; i++)
                {
                    kinds.Add(foes[i].Kind);
                    if (i > 0) Assert.AreNotEqual(foes[i - 1].Family, foes[i].Family, "two of one family in a row, seed " + seed);
                }
                Assert.AreEqual(4, kinds.Count);
                Assert.AreEqual(CrewKind.Striker, foes[0].Kind, "the first one is a striker");
            }
            // Captains: never more than two at once.
            int captains = 0;
            foreach (RingFoe f in RingRules.Compose(new RingSetup { Number = 10, Rank = 2 }, 3)) if (f.Rank == 2) captains++;
            Assert.AreEqual(2, captains);
        }

        [Test]
        public void SlowSignsReachEveryOpponent()
        {
            foreach (RingFoe f in RingRules.Compose(new RingSetup { Number = 4, SlowSigns = true }, 2)) Assert.IsTrue(f.Slow);
            Assert.Greater(RingRules.SlowTell, 1.2f);
        }

        [Test]
        public void LeavingEndsTheBoutKindly()
        {
            Assert.IsTrue(RingRules.OnFloor(11f, 11f));
            Assert.IsTrue(RingRules.OnFloor(12.4f, 11f));
            Assert.IsFalse(RingRules.OnFloor(13f, 11f));
            Assert.IsFalse(RingRules.Left(2.9f, 14f));
            Assert.IsTrue(RingRules.Left(3f, 14f));
            Assert.IsTrue(RingRules.Left(0f, 20f));
        }

        [Test]
        public void TimesReadPlainly()
        {
            Assert.AreEqual("0:42.3", RingRules.Clock(42.3f));
            Assert.AreEqual("1:07.0", RingRules.Clock(67f));
            Assert.AreEqual("none yet", RingRules.Clock(0f));
            Assert.IsTrue(RingRules.Better(30f, 0f));
            Assert.IsTrue(RingRules.Better(30f, 31f));
            Assert.IsFalse(RingRules.Better(30f, 29f));
            Assert.IsFalse(RingRules.Better(0f, 29f));
            StringAssert.Contains("2 of 5", RingRules.TopLine(2, 5, 12f, 3));
            StringAssert.Contains("answers 3", RingRules.TopLine(2, 5, 12f, 3));
        }

        [Test]
        public void MasteryInTheRingCountsHalf()
        {
            Assert.AreEqual(110, RingRules.MasteryKept(100, 120));
            Assert.AreEqual(100, RingRules.MasteryKept(100, 100));
            Assert.AreEqual(90, RingRules.MasteryKept(100, 90));
        }

        [Test]
        public void TheFirstBoutTeachesParryCatchSwapAndClash()
        {
            RingRules.Lesson[] l = RingRules.FirstBout;
            Assert.AreEqual(4, l.Length);
            Assert.AreEqual(BattleAnswer.Parry, l[0].Wants);
            Assert.AreEqual(1, l[0].Foes.Length);
            Assert.AreEqual(CrewKind.Striker, l[0].Foes[0].Kind);
            Assert.AreEqual(WarFamily.Ember, l[0].Foes[0].Family);
            Assert.IsTrue(l[0].Foes[0].Slow);
            Assert.AreEqual(BattleAnswer.Catch, l[1].Wants);
            Assert.AreEqual(CrewKind.Caster, l[1].Foes[0].Kind);
            Assert.AreEqual(WarFamily.Storm, l[1].Foes[0].Family);
            Assert.AreEqual(3, l[2].Foes.Length);
            Assert.IsTrue(l[2].WantsSwap);
            bool warder = false;
            foreach (RingFoe f in l[2].Foes) warder |= f.Kind == CrewKind.Warder;
            Assert.IsTrue(warder);
            Assert.AreEqual(BattleAnswer.Clash, l[3].Wants);
            Assert.AreEqual(2, l[3].Foes[0].Rank);
            Assert.AreEqual(WarFamily.Void, l[3].Foes[0].Family);
            Assert.IsTrue(l[3].FillBond);
            foreach (RingRules.Lesson x in l)
            {
                Assert.IsFalse(string.IsNullOrEmpty(x.Hint));
                Assert.IsFalse(string.IsNullOrEmpty(x.Keys));
                Assert.IsFalse(string.IsNullOrEmpty(x.Pad));
                Clean(x.Title + x.Hint + x.Keys + x.Pad);
            }
        }

        [Test]
        public void ALessonIsMetByItsAnswerOnce()
        {
            RingTally before = new RingTally(), now = new RingTally();
            Assert.IsFalse(RingRules.LessonMet(RingRules.FirstBout[0], before, now));
            now.Answer(BattleAnswer.Guard);
            Assert.IsFalse(RingRules.LessonMet(RingRules.FirstBout[0], before, now));
            now.Answer(BattleAnswer.Parry);
            Assert.IsTrue(RingRules.LessonMet(RingRules.FirstBout[0], before, now));
            Assert.IsFalse(RingRules.LessonMet(RingRules.FirstBout[2], before, now));
            now.Swaps++;
            Assert.IsTrue(RingRules.LessonMet(RingRules.FirstBout[2], before, now));
        }

        [Test]
        public void TheTallyCountsDifferentFusionsOnce()
        {
            RingTally t = new RingTally();
            t.SetOff(0, 0);
            Assert.AreEqual(0, t.Fusions, "the same family is an Overtone");
            t.SetOff(0, 1);
            t.SetOff(0, 1);
            t.SetOff(1, 0);
            t.SetOff(2, 3);
            t.SetOff(9, 1);
            Assert.AreEqual(3, t.Fusions);
            Assert.AreEqual(6, t.SetOffs);
            t.Answer(BattleAnswer.None);
            t.Answer(BattleAnswer.Slip);
            Assert.AreEqual(1, t.AnswersGiven);
        }

        [Test]
        public void ThereAreTwelveTrialsWithFixedIds()
        {
            Assert.AreEqual(12, RingTrials.All.Length);
            Assert.AreEqual(12, RingTrials.Count);
            string[] names = { "Trial of Claws", "Trial of the Bow", "Trial of the Guard", "Trial of the Parry", "Trial of the Catch", "Trial of the Slip", "Trial of the Clash", "Trial of Fusion", "Trial of the Bond", "Ten at Once", "The Captain", "The Long Proof" };
            for (int i = 0; i < 12; i++)
            {
                TrialDef d = RingTrials.All[i];
                Assert.AreEqual(i, d.Id, "ids never change");
                Assert.AreEqual(names[i], d.Name, "the order never changes: the save remembers wins by place");
                Assert.Greater(d.Bronze, d.Silver);
                Assert.Greater(d.Silver, d.Gold);
                Assert.Greater(d.Gold, 10f);
                Assert.Greater(d.Waves.Length, 0);
                foreach (RingFoe[] w in d.Waves) Assert.Greater(w.Length, 0);
                Assert.LessOrEqual(d.Task.Length, 110, "one plain sentence or two short ones: " + d.Task);
                Assert.IsFalse(string.IsNullOrEmpty(d.Keys));
                Assert.IsFalse(string.IsNullOrEmpty(d.Pad));
                Clean(d.Name + d.Task + d.Keys + d.Pad + RingTrials.Gives(d));
            }
            Assert.AreEqual(4, RingTrials.Get(RingTrials.Claws).Grant, "the Ember claws");
            Assert.AreEqual(7, RingTrials.Get(RingTrials.Bow).Grant, "the Glass bow");
            Assert.AreEqual(10, RingTrials.Foes(RingTrials.Get(RingTrials.Ten)));
            Assert.AreEqual(10, RingTrials.Get(RingTrials.Ten).Floor);
            Assert.AreEqual(5, RingTrials.Get(RingTrials.LongProof).Waves.Length);
            Assert.AreEqual(2, RingTrials.Get(RingTrials.Captain).Waves[0][0].Rank);
            Assert.IsNull(RingTrials.Get(12));
            Assert.AreSame(RingTrials.All[0], RingTrials.Find("claws"));
            Assert.AreSame(RingTrials.All[9], RingTrials.Find("9"));
        }

        [Test]
        public void EveryAnswerHasItsTrialAndItsOpponentsOfferIt()
        {
            BattleAnswer[] answers = { BattleAnswer.Guard, BattleAnswer.Parry, BattleAnswer.Catch, BattleAnswer.Slip, BattleAnswer.Clash };
            for (int i = 0; i < answers.Length; i++)
            {
                TrialDef d = RingTrials.Get(RingTrials.Guard + i);
                Assert.AreEqual(TrialGoal.Answer, d.Goal);
                Assert.AreEqual(answers[i], d.Answer);
                Assert.Greater(d.Need, 1);
                foreach (RingFoe f in d.Waves[0])
                {
                    Assert.AreEqual(answers[i], f.Offer);
                    bool has = false;
                    foreach (CrewMove m in CrewRules.Moves(f.Kind, f.Family, f.Rank)) has |= m.Best == answers[i];
                    Assert.IsTrue(has, d.Name + ": " + f.Family + " " + f.Kind + " has no attack for " + answers[i]);
                }
            }
            // The same holds for the lessons of the first bout.
            foreach (RingRules.Lesson l in RingRules.FirstBout)
                foreach (RingFoe f in l.Foes)
                {
                    if (f.Offer == BattleAnswer.None) continue;
                    bool has = false;
                    foreach (CrewMove m in CrewRules.Moves(f.Kind, f.Family, f.Rank)) has |= m.Best == f.Offer;
                    Assert.IsTrue(has, l.Title + ": no attack for " + f.Offer);
                }
        }

        [Test]
        public void TrialsAreWonByTheirGoal()
        {
            RingTally t = new RingTally();
            TrialDef parry = RingTrials.Get(RingTrials.Parry);
            t.Fallen = 50;
            Assert.IsFalse(RingTrials.Won(parry, t, 2), "beating them is not the goal");
            for (int i = 0; i < parry.Need; i++) t.Answer(BattleAnswer.Parry);
            Assert.IsTrue(RingTrials.Won(parry, t, 2));
            Assert.IsTrue(RingTrials.Endless(parry));

            TrialDef fusion = RingTrials.Get(RingTrials.Fusion);
            t = new RingTally();
            t.SetOff(0, 1);
            t.SetOff(0, 1);
            t.SetOff(1, 2);
            Assert.IsFalse(RingTrials.Won(fusion, t, 3));
            t.SetOff(3, 2);
            Assert.IsTrue(RingTrials.Won(fusion, t, 3));

            TrialDef bond = RingTrials.Get(RingTrials.Bond);
            t = new RingTally { LinkStrikes = 3 };
            Assert.IsFalse(RingTrials.Won(bond, t, 3));
            t.BondForms = 1;
            Assert.IsTrue(RingTrials.Won(bond, t, 3));
            Assert.IsTrue(bond.Bond);

            TrialDef ten = RingTrials.Get(RingTrials.Ten);
            t = new RingTally { Fallen = 9 };
            Assert.IsFalse(RingTrials.Won(ten, t, 10));
            Assert.IsFalse(RingTrials.Endless(ten));
            t.Fallen = 10;
            Assert.IsTrue(RingTrials.Won(ten, t, 10));
            int have, need;
            RingTrials.Progress(ten, t, 10, out have, out need);
            Assert.AreEqual(10, have);
            Assert.AreEqual(10, need);
        }

        [Test]
        public void MedalsFollowTheTimeAndPayOnce()
        {
            TrialDef d = RingTrials.Get(RingTrials.Catch);
            Assert.AreEqual(3, RingTrials.Medal(d, d.Gold));
            Assert.AreEqual(2, RingTrials.Medal(d, d.Gold + 0.1f));
            Assert.AreEqual(1, RingTrials.Medal(d, d.Bronze));
            Assert.AreEqual(0, RingTrials.Medal(d, d.Bronze + 1f));
            Assert.AreEqual(0, RingTrials.Medal(d, 0f));
            int from, to;
            RingTrials.NewMedals(0, 3, out from, out to);
            Assert.AreEqual(1, from);
            Assert.AreEqual(3, to);
            RingTrials.NewMedals(2, 2, out from, out to);
            Assert.Greater(from, to, "nothing is paid twice");
            RingTrials.NewMedals(3, 1, out from, out to);
            Assert.Greater(from, to);
            Assert.IsTrue(RingTrials.Pay(d, 3).Stone);
            Assert.IsFalse(RingTrials.Pay(d, 2).Stone);
            Assert.Greater(RingTrials.Pay(d, 3).Crystals, RingTrials.Pay(d, 2).Crystals);
            Assert.Greater(RingTrials.Pay(d, 2).Crystals, RingTrials.Pay(d, 1).Crystals);
            Assert.AreEqual(0, RingTrials.Pay(d, 0).Crystals);
            Assert.AreEqual(-1, RingTrials.Pay(RingTrials.Get(RingTrials.Ten), 1).Family, "all four families");
            Assert.IsTrue(RingTrials.IsWon(1 << 5, 5));
            Assert.IsFalse(RingTrials.IsWon(1 << 5, 4));
            Assert.IsFalse(RingTrials.IsWon(-1, 12));
        }

        [Test]
        public void TheSaveKeepsMedalsAndTheRingMarks()
        {
            BattleSave s = new BattleSave { Ring = 3, Trials = 5 };
            s.TrialMedal[4] = 9;
            s.TrialMedal[0] = 2;
            BattleSave f = BattleSave.Fixed(s);
            Assert.AreEqual(3, f.Ring);
            Assert.AreEqual(5, f.Trials);
            Assert.AreEqual(3, f.TrialMedal[4]);
            Assert.AreEqual(2, f.TrialMedal[0]);
            Assert.AreEqual(12, BattleSave.Fixed(new BattleSave { TrialMedal = null }).TrialMedal.Length);
            Assert.AreEqual(0, new BattleSave().Ring, "an old save has not seen the ring");
        }

        [Test]
        public void TheKeeperSpeaksPlainly()
        {
            Clean(RingRules.KeeperName + RingRules.KeeperTitle + RingRules.KeeperFirst + RingRules.KeeperCall + RingRules.KeeperAgain);
            Clean(RingRules.KeeperSays(true, false, 10f, true) + RingRules.KeeperSays(true, false, 10f, false) + RingRules.KeeperSays(false, false, 10f, false) + RingRules.KeeperSays(false, true, 10f, false));
            StringAssert.Contains("3 x", RingRules.Describe(new RingSetup()));
            Assert.AreNotEqual(RingRules.Key(new RingSetup()), RingRules.Key(new RingSetup { SlowSigns = true }));
        }

        /// <summary>Plain ASCII without long dashes, and no words of guns or crime.</summary>
        private static void Clean(string text)
        {
            foreach (char c in text) Assert.Less((int)c, 127, "not plain ASCII in: " + text);
            string low = text.ToLowerInvariant();
            foreach (string bad in new[] { "gun", "bullet", "police", "crime", "gang", "kill" }) Assert.IsFalse(low.Contains(bad), "\"" + bad + "\" in: " + text);
        }
    }
}
