using NUnit.Framework;

namespace NeonSyndicate.Tests
{
    /// <summary>The rules of the first duel of a new game: the order of its lessons, when a lesson is over, when the echo may fall, and that nothing can hold the story up.</summary>
    public sealed class PrologueDuelRulesTests
    {
        [Test]
        public void TheLessonsComeInOrderAndTheSwapNeedsASecondForm()
        {
            Assert.AreEqual(DuelStage.Chain, PrologueDuelRules.Next(DuelStage.Arrive, true));
            Assert.AreEqual(DuelStage.Guard, PrologueDuelRules.Next(DuelStage.Chain, true));
            Assert.AreEqual(DuelStage.Slip, PrologueDuelRules.Next(DuelStage.Guard, true));
            Assert.AreEqual(DuelStage.Swap, PrologueDuelRules.Next(DuelStage.Slip, true));
            Assert.AreEqual(DuelStage.Finish, PrologueDuelRules.Next(DuelStage.Slip, false));
            Assert.AreEqual(DuelStage.Finish, PrologueDuelRules.Next(DuelStage.Swap, true));
            Assert.AreEqual(DuelStage.Over, PrologueDuelRules.Next(DuelStage.Finish, true));
            Assert.AreEqual(DuelStage.Over, PrologueDuelRules.Next(DuelStage.Over, true));
        }

        [Test]
        public void ALessonEndsWhenItWasDoneOrWaitedLongEnough()
        {
            Assert.IsFalse(PrologueDuelRules.Done(DuelStage.Chain, 2, 3f));
            Assert.IsTrue(PrologueDuelRules.Done(DuelStage.Chain, PrologueDuelRules.ChainHits, 3f));
            Assert.IsTrue(PrologueDuelRules.Done(DuelStage.Chain, 0, PrologueDuelRules.Seconds(DuelStage.Chain)));
            Assert.IsTrue(PrologueDuelRules.Done(DuelStage.Guard, 1, 0.5f));
            Assert.IsFalse(PrologueDuelRules.Done(DuelStage.Finish, 99, 999f));
            Assert.IsTrue(PrologueDuelRules.Learned(DuelStage.Slip, 1));
            Assert.IsFalse(PrologueDuelRules.Learned(DuelStage.Slip, 0));
            Assert.AreEqual(DuelStage.Guard, PrologueDuelRules.Advance(DuelStage.Chain, 3, 2f, 2f, true));
            Assert.AreEqual(DuelStage.Chain, PrologueDuelRules.Advance(DuelStage.Chain, 1, 2f, 2f, true));
            Assert.AreEqual(DuelStage.Finish, PrologueDuelRules.Advance(DuelStage.Finish, 0, 50f, 50f, true));
        }

        [Test]
        public void EveryLessonHasATimeAHintACardAndANeed()
        {
            for (DuelStage s = DuelStage.Chain; s <= DuelStage.Swap; s++)
            {
                Assert.IsTrue(PrologueDuelRules.Lesson(s));
                Assert.Greater(PrologueDuelRules.Seconds(s), 4f);
                Assert.LessOrEqual(PrologueDuelRules.Seconds(s), 12f);
                Assert.Greater(PrologueDuelRules.Need(s), 0);
                Assert.IsNotEmpty(PrologueDuelRules.Card(s));
                string hint = PrologueDuelRules.Hint(s, "ATTACK", "GUARD", "DODGE", "SWAP");
                Assert.IsNotEmpty(hint);
                Assert.LessOrEqual(hint.Length, 70, "a hint is one short line: " + hint);
            }
            StringAssert.Contains("ATTACK", PrologueDuelRules.Hint(DuelStage.Chain, "ATTACK", "GUARD", "DODGE", "SWAP"));
            StringAssert.Contains("GUARD", PrologueDuelRules.Hint(DuelStage.Guard, "ATTACK", "GUARD", "DODGE", "SWAP"));
            StringAssert.Contains("DODGE", PrologueDuelRules.Hint(DuelStage.Slip, "ATTACK", "GUARD", "DODGE", "SWAP"));
            StringAssert.Contains("SWAP", PrologueDuelRules.Hint(DuelStage.Swap, "ATTACK", "GUARD", "DODGE", "SWAP"));
            Assert.IsFalse(PrologueDuelRules.Lesson(DuelStage.Arrive));
            Assert.IsFalse(PrologueDuelRules.Lesson(DuelStage.Finish));
            Assert.IsEmpty(PrologueDuelRules.Card(DuelStage.Finish));
        }

        [Test]
        public void TheWordsAreFantasyAndPlain()
        {
            string[] never = { "gun", "police", "cop", "crime", "shoot", "bullet", "gang", "wanted" };
            for (DuelStage s = DuelStage.Arrive; s <= DuelStage.Over; s++)
            {
                string hint = PrologueDuelRules.Hint(s, "A", "B", "C", "D").ToLowerInvariant();
                foreach (string w in never) StringAssert.DoesNotContain(w, hint);
                foreach (char ch in hint) Assert.Less((int)ch, 127);
            }
            for (DuelEnd e = DuelEnd.None; e <= DuelEnd.Broken; e++)
            {
                string words = PrologueDuelRules.Farewell(e).ToLowerInvariant();
                foreach (string w in never) StringAssert.DoesNotContain(w, words);
            }
            Assert.IsNotEmpty(PrologueDuelRules.Farewell(DuelEnd.Won));
            Assert.IsNotEmpty(PrologueDuelRules.Farewell(DuelEnd.Left));
        }

        [Test]
        public void TheRightAnswersAndHitsCount()
        {
            Assert.IsTrue(PrologueDuelRules.Counts(DuelStage.Guard, BattleAnswer.Guard));
            Assert.IsTrue(PrologueDuelRules.Counts(DuelStage.Guard, BattleAnswer.Parry));
            Assert.IsFalse(PrologueDuelRules.Counts(DuelStage.Guard, BattleAnswer.Slip));
            Assert.IsTrue(PrologueDuelRules.Counts(DuelStage.Slip, BattleAnswer.Slip));
            Assert.IsTrue(PrologueDuelRules.Counts(DuelStage.Slip, BattleAnswer.Catch));
            Assert.IsFalse(PrologueDuelRules.Counts(DuelStage.Slip, BattleAnswer.Guard));
            Assert.IsFalse(PrologueDuelRules.Counts(DuelStage.Chain, BattleAnswer.Parry));
            Assert.IsTrue(PrologueDuelRules.Counts(DuelStage.Chain, GauntletHit.Light));
            Assert.IsFalse(PrologueDuelRules.Counts(DuelStage.Chain, GauntletHit.Heavy));
            Assert.IsFalse(PrologueDuelRules.Counts(DuelStage.Guard, GauntletHit.Light));
            Assert.AreEqual(BattleAnswer.Parry, PrologueDuelRules.Offer(DuelStage.Guard));
            Assert.AreEqual(BattleAnswer.Slip, PrologueDuelRules.Offer(DuelStage.Slip));
            Assert.AreEqual(BattleAnswer.None, PrologueDuelRules.Offer(DuelStage.Chain));
            Assert.AreEqual(BattleAnswer.None, PrologueDuelRules.Offer(DuelStage.Finish));
        }

        [Test]
        public void TheEchoOffersAttacksAnEmberStrikerReallyHas()
        {
            CrewMove[] moves = CrewRules.Moves(CrewKind.Striker, WarFamily.Ember, 0);
            for (DuelStage s = DuelStage.Chain; s <= DuelStage.Swap; s++)
            {
                BattleAnswer want = PrologueDuelRules.Offer(s);
                if (want == BattleAnswer.None) continue;
                bool any = false;
                foreach (CrewMove m in moves) if (m.Best == want) any = true;
                Assert.IsTrue(any, "no attack of the echo asks for " + want);
            }
        }

        [Test]
        public void TheEchoFallsOnlyAfterTheLessonsButAlwaysForTheStoryWalk()
        {
            for (DuelStage s = DuelStage.Arrive; s <= DuelStage.Swap; s++)
            {
                Assert.IsFalse(PrologueDuelRules.Falls(s, false));
                Assert.IsTrue(PrologueDuelRules.Falls(s, true));
                Assert.Greater(PrologueDuelRules.Floor(s), 0f);
            }
            Assert.IsTrue(PrologueDuelRules.Falls(DuelStage.Finish, false));
            Assert.AreEqual(0f, PrologueDuelRules.Floor(DuelStage.Finish));
        }

        [Test]
        public void ABeginnerWhoDoesNothingIsThroughInAboutAMinute()
        {
            // He never does what a lesson asks: every lesson is passed over by its clock, then the echo may fall.
            DuelStage s = DuelStage.Chain;
            float fought = 0f, inStage = 0f;
            const float dt = 0.1f;
            while (s != DuelStage.Finish && fought < 500f)
            {
                fought += dt;
                inStage += dt;
                DuelStage n = PrologueDuelRules.Advance(s, 0, inStage, fought, true);
                if (n != s) { s = n; inStage = 0f; }
            }
            Assert.AreEqual(DuelStage.Finish, s);
            Assert.GreaterOrEqual(fought, 30f);
            Assert.LessOrEqual(fought, PrologueDuelRules.LessonsUntil);
            // And a duel that still goes on long after that ends by itself.
            Assert.AreEqual(DuelEnd.None, PrologueDuelRules.Ends(false, false, 0f, PrologueDuelRules.SpentAfter - 1f));
            Assert.AreEqual(DuelEnd.Spent, PrologueDuelRules.Ends(false, false, 0f, PrologueDuelRules.SpentAfter));
            Assert.Less(PrologueDuelRules.LessonsUntil, PrologueDuelRules.SpentAfter);
        }

        [Test]
        public void TheClockPassesTheLessonsThatAreLeft()
        {
            Assert.AreEqual(DuelStage.Finish, PrologueDuelRules.Advance(DuelStage.Guard, 0, 1f, PrologueDuelRules.LessonsUntil, true));
            Assert.AreEqual(DuelStage.Guard, PrologueDuelRules.Advance(DuelStage.Guard, 0, 1f, PrologueDuelRules.LessonsUntil - 1f, true));
        }

        [Test]
        public void HeIsHealedWhenLowAndWalkingAwayEndsItKindly()
        {
            Assert.IsTrue(PrologueDuelRules.Heal(30f, 100f));
            Assert.IsFalse(PrologueDuelRules.Heal(40f, 100f));
            Assert.IsFalse(PrologueDuelRules.Heal(0f, 0f));
            Assert.IsFalse(PrologueDuelRules.Away(10f, false));
            Assert.IsTrue(PrologueDuelRules.Away(10f, true));
            Assert.IsTrue(PrologueDuelRules.Away(PrologueDuelRules.AwayMetres + 1f, false));
            Assert.AreEqual(DuelEnd.None, PrologueDuelRules.Ends(false, false, PrologueDuelRules.AwaySeconds - 0.5f, 10f));
            Assert.AreEqual(DuelEnd.Left, PrologueDuelRules.Ends(false, false, PrologueDuelRules.AwaySeconds, 10f));
            Assert.AreEqual(DuelEnd.Won, PrologueDuelRules.Ends(true, true, 99f, 999f));
            Assert.AreEqual(DuelEnd.Broken, PrologueDuelRules.Ends(false, true, 0f, 1f));
        }

        [Test]
        public void TheClockReadsTheSameOnEveryMachine()
        {
            Assert.AreEqual("0.0 s", PrologueDuelRules.Clock(-3f));
            Assert.AreEqual("12.5 s", PrologueDuelRules.Clock(12.5f));
            Assert.AreEqual("41.0 s", PrologueDuelRules.Clock(40.96f));
        }
    }
}
