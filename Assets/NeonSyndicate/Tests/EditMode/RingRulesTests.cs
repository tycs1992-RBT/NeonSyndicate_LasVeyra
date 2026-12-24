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
        public void TheFirstBoutTeachesFiveLessonsInOrder()
        {
            RingRules.Lesson[] l = RingRules.FirstBout;
            Assert.AreEqual(5, l.Length);
            string[] titles = { "PARRY", "CATCH", "SWAP HANDS", "PARTNER", "CLASH" };
            for (int i = 0; i < 5; i++) Assert.AreEqual(titles[i], l[i].Title);
            Assert.AreEqual(5, RingRules.TickNames.Length);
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
            Assert.IsTrue(l[3].WantsPartner);
            Assert.AreEqual(1, l[3].Foes.Length);
            Assert.AreEqual(BattleAnswer.Clash, l[4].Wants);
            Assert.AreEqual(2, l[4].Foes[0].Rank);
            Assert.AreEqual(WarFamily.Void, l[4].Foes[0].Family);
            Assert.IsTrue(l[4].FillBond);
            int wishes = 0;
            foreach (RingRules.Lesson x in l)
            {
                Assert.IsFalse(string.IsNullOrEmpty(x.Hint));
                Assert.IsFalse(string.IsNullOrEmpty(x.Keys));
                Assert.IsFalse(string.IsNullOrEmpty(x.Pad));
                Assert.IsFalse(string.IsNullOrEmpty(x.Says), x.Title + ": the keeper says nothing");
                Assert.IsFalse(string.IsNullOrEmpty(x.Praise), x.Title + ": no praise");
                Assert.LessOrEqual(x.Praise.Split(' ').Length, 9, x.Title + ": the praise is one short line");
                Assert.AreEqual(string.IsNullOrEmpty(x.Then), string.IsNullOrEmpty(x.ThenKeys));
                Assert.AreEqual(string.IsNullOrEmpty(x.Then), string.IsNullOrEmpty(x.ThenPad));
                Clean(x.Title + x.Hint + x.Keys + x.Pad + x.Says + x.Praise + x.Then + x.ThenKeys + x.ThenPad + x.Half);
                // Every lesson asks for exactly one thing, so none can be done by beating the echo.
                wishes = (x.Wants != BattleAnswer.None ? 1 : 0) + (x.WantsSwap ? 1 : 0) + (x.WantsPartner ? 1 : 0);
                Assert.AreEqual(1, wishes, x.Title);
                // The Slip stays with its trial.
                Assert.AreNotEqual(BattleAnswer.Slip, x.Wants);
            }
            Clean(RingRules.KeeperHands + RingRules.KeeperWatch + RingRules.KeeperPass + RingRules.KeeperBond + RingRules.CardTitle + RingRules.CardTrials);
        }

        [Test]
        public void ALessonIsMetByItsOwnWishOnly()
        {
            RingTally before = new RingTally(), now = new RingTally();
            Assert.IsFalse(RingRules.LessonMet(RingRules.FirstBout[0], before, now));
            now.Answer(BattleAnswer.Guard);
            Assert.IsFalse(RingRules.LessonMet(RingRules.FirstBout[0], before, now));
            now.Answer(BattleAnswer.Parry);
            Assert.IsTrue(RingRules.LessonMet(RingRules.FirstBout[0], before, now));
            // Swap: the hands alone are half of it, the mark going off is the lesson.
            Assert.IsFalse(RingRules.LessonMet(RingRules.FirstBout[2], before, now));
            Assert.IsFalse(RingRules.LessonHalf(RingRules.FirstBout[2], before, now));
            now.Swaps++;
            Assert.IsFalse(RingRules.LessonMet(RingRules.FirstBout[2], before, now));
            Assert.IsTrue(RingRules.LessonHalf(RingRules.FirstBout[2], before, now));
            now.SetOff(3, 0);
            Assert.IsTrue(RingRules.LessonMet(RingRules.FirstBout[2], before, now));
            Assert.IsFalse(RingRules.LessonHalf(RingRules.FirstBout[2], before, now));
            // Partner: only the pet's tag move.
            Assert.IsFalse(RingRules.LessonMet(RingRules.FirstBout[3], before, now));
            now.LinkStrikes++;
            Assert.IsTrue(RingRules.LessonMet(RingRules.FirstBout[3], before, now));
            // What was done in an earlier step does not count for a later one.
            RingTally later = new RingTally { LinkStrikes = now.LinkStrikes };
            Assert.IsFalse(RingRules.LessonMet(RingRules.FirstBout[3], later, now));
        }

        [Test]
        public void NoLessonCanBeSkippedByBeatingItsEcho()
        {
            RingTally before = new RingTally(), now = new RingTally();
            foreach (RingRules.Lesson l in RingRules.FirstBout)
            {
                // However many echoes fell and however hard he hit: the lesson is not met, and its echo keeps a floor.
                now.Fallen = 99;
                now.DamageTaken = 0f;
                Assert.IsFalse(RingRules.LessonMet(l, before, now), l.Title);
                Assert.GreaterOrEqual(l.Floor, 0.3f, l.Title);
                Assert.IsFalse(RingRules.MayFall(l, false, 0f), l.Title);
                Assert.IsFalse(RingRules.MayFall(l, false, l.PassSeconds - 0.1f), l.Title);
                Assert.AreEqual(100f * l.Floor, RingRules.HeldHealth(1f, 100f, l, false, 3f), 0.001f, l.Title + ": a blow that would break him");
                Assert.AreEqual(80f, RingRules.HeldHealth(80f, 100f, l, false, 3f), 0.001f, l.Title + ": health above the floor is left alone");
                // Once the lesson was done the echo falls like any other.
                Assert.IsTrue(RingRules.MayFall(l, true, 0f), l.Title);
                Assert.AreEqual(1f, RingRules.HeldHealth(1f, 100f, l, true, 3f), 0.001f, l.Title);
            }
            Assert.AreEqual(RingRules.LessonFloor, RingRules.FirstBout[0].Floor, 0.001f);
            Assert.Greater(RingRules.FirstBout[4].Floor, RingRules.LessonFloor, "the captain keeps more until the Clash");
        }

        [Test]
        public void ALessonThatDoesNotComeIsPassedOverKindly()
        {
            foreach (RingRules.Lesson l in RingRules.FirstBout)
            {
                Assert.GreaterOrEqual(l.PassSeconds, 12f, l.Title);
                Assert.LessOrEqual(l.PassSeconds, 15f, l.Title);
                Assert.IsFalse(RingRules.PassedOver(l, false, l.PassSeconds - 0.01f), l.Title);
                Assert.IsTrue(RingRules.PassedOver(l, false, l.PassSeconds), l.Title);
                Assert.IsFalse(RingRules.PassedOver(l, true, 99f), l.Title + ": a lesson that was done is never passed over");
                // Passed over: the floor is gone, so nothing holds him in the ring.
                Assert.IsTrue(RingRules.MayFall(l, false, l.PassSeconds), l.Title);
                Assert.AreEqual(0f, RingRules.HealthFloor(l, false, l.PassSeconds + 1f), 0.001f, l.Title);
            }
            // Even when every lesson is passed over and every echo takes ten seconds, the bout ends in good time.
            Assert.Less(RingRules.LongestMinute(10f), 180f);
            // The marks of the card: done ones count, passed ones do not.
            Assert.AreEqual(3, RingRules.Ticks(new[] { 1, 2, 1, 0, 1 }));
            Assert.AreEqual(0, RingRules.Ticks(null));
            Clean(RingRules.TickLine(5, 5) + RingRules.TickLine(0, 5) + RingRules.TickLine(3, 5));
            Assert.AreNotEqual(RingRules.TickLine(5, 5), RingRules.TickLine(3, 5));
        }

        [Test]
        public void TheFirstMinuteFollowsItsTimeTable()
        {
            float[] from = RingRules.MinuteFrom;
            Assert.AreEqual(9, from.Length);
            Assert.AreEqual(from.Length, RingRules.MinuteNames.Length);
            Assert.AreEqual(0f, from[0], 0.001f);
            for (int i = 1; i < from.Length; i++) Assert.Greater(from[i], from[i - 1], "row " + i);
            Assert.AreEqual(RingRules.MinuteStep.Arrive, RingRules.StepAt(0f));
            Assert.AreEqual(RingRules.MinuteStep.Arrive, RingRules.StepAt(3.9f));
            Assert.AreEqual(RingRules.MinuteStep.Keeper, RingRules.StepAt(4f));
            Assert.AreEqual(RingRules.MinuteStep.Gate, RingRules.StepAt(10f));
            Assert.AreEqual(RingRules.MinuteStep.Parry, RingRules.StepAt(13f));
            Assert.AreEqual(RingRules.MinuteStep.Catch, RingRules.StepAt(25f));
            Assert.AreEqual(RingRules.MinuteStep.Swap, RingRules.StepAt(38f));
            Assert.AreEqual(RingRules.MinuteStep.Partner, RingRules.StepAt(52f));
            Assert.AreEqual(RingRules.MinuteStep.Clash, RingRules.StepAt(60f));
            Assert.AreEqual(RingRules.MinuteStep.Card, RingRules.StepAt(85f));
            Assert.AreEqual(RingRules.MinuteStep.Card, RingRules.StepAt(999f));
            // The lessons carry the same seconds as the table, one after the other without a hole.
            RingRules.Lesson[] l = RingRules.FirstBout;
            for (int i = 0; i < l.Length; i++)
            {
                Assert.AreEqual(from[(int)RingRules.MinuteStep.Parry + i], l[i].From, 0.001f, l[i].Title);
                Assert.AreEqual(from[(int)RingRules.MinuteStep.Parry + i + 1], l[i].To, 0.001f, l[i].Title);
            }
            // The whole of it is planned for 70 to 95 seconds, and the captain for 20 to 30 of them.
            Assert.GreaterOrEqual(from[8], 70f);
            Assert.LessOrEqual(from[8], 95f);
            Assert.GreaterOrEqual(l[4].To - l[4].From, 20f);
            Assert.LessOrEqual(l[4].To - l[4].From, 30f);
            Assert.Greater(RingRules.CaptainShare, RingRules.CaptainShareWas * 2f, "the captain was broken in 5 seconds");
            // The gate opens after the arrival and the keeper's two lines; calmer effects shorten the arrival.
            Assert.AreEqual(10f, RingRules.GateSecond(false), 0.001f);
            Assert.Less(RingRules.GateSecond(true), RingRules.GateSecond(false));
            Assert.Less(RingRules.ArriveLineAt(0, false), RingRules.ArriveLineAt(1, false));
            Assert.Less(RingRules.ArriveLineAt(1, false), RingRules.GateSecond(false));
            Assert.Less(RingRules.ArriveLineAt(1, true), RingRules.GateSecond(true));
        }

        [Test]
        public void TheCameraGoesOnceAroundHimAndPaleCrystalDimsAtNight()
        {
            Assert.AreEqual(0f, RingRules.ArriveAngle(0f, 4f), 0.001f);
            Assert.AreEqual(180f, RingRules.ArriveAngle(2f, 4f), 0.001f);
            Assert.AreEqual(360f, RingRules.ArriveAngle(4f, 4f), 0.001f);
            Assert.AreEqual(360f, RingRules.ArriveAngle(9f, 4f), 0.001f);
            float last = -1f;
            for (int i = 0; i <= 40; i++)
            {
                float a = RingRules.ArriveAngle(i * 0.1f, 4f);
                Assert.GreaterOrEqual(a, last, "the camera never turns back");
                last = a;
            }
            Assert.AreEqual(1f, RingRules.PaleLight(0f), 0.001f);
            Assert.AreEqual(0.5f, RingRules.PaleLight(1f), 0.001f);
            Assert.AreEqual(0.5f, RingRules.PaleLight(7f), 0.001f);
            Assert.AreEqual(1f, RingRules.PaleLight(-2f), 0.001f);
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
