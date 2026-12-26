using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;

namespace NeonSyndicate.Tests.EditMode
{
    /// <summary>
    /// The numbers behind the fight tester: every enemy has its fight, names on the command line find the right ones, an
    /// exchange is counted once, the test player has the pace of a person, and the verdicts follow the targets.
    /// </summary>
    public sealed class FightWalkTests
    {
        private static FightResult Fight(FightClass c, float seconds, int exchanges, float ms = 10f, bool pet = true)
        {
            FightResult r = new FightResult { Round = new FightRound { Name = "test", Class = c, Enemies = c == FightClass.Crowd ? 10 : 1, Pet = pet }, Won = true, How = "won", Seconds = seconds, Real = seconds + 2f, Exchanges = exchanges, Signs = exchanges + 1 };
            for (int i = 0; i < 100; i++) r.Frames.Add(ms);
            return r;
        }

        [Test]
        public void EveryKindInEveryFamilyHasItsFight()
        {
            List<FightRound> all = FightWalkRules.Rounds();
            HashSet<string> names = new HashSet<string>(), ordinary = new HashSet<string>(), elites = new HashSet<string>(), captains = new HashSet<string>();
            int alone = 0, crowds = 0, crews = 0;
            foreach (FightRound r in all)
            {
                Assert.IsTrue(names.Add(r.Name), "two fights are called " + r.Name);
                Assert.AreEqual(r.Name.ToLowerInvariant(), r.Name);
                Assert.IsFalse(r.Name.Contains(",") || r.Name.Contains(" "), r.Name + " can not be asked for on the command line");
                if (!r.Pet) alone++;
                if (r.Class == FightClass.Crowd) { crowds++; Assert.AreEqual(10, r.Enemies); }
                else if (r.Class == FightClass.Crew) { crews++; Assert.AreEqual(5, r.Enemies); }
                else Assert.AreEqual(1, r.Enemies);
                if (r.Class == FightClass.Ordinary && r.Pet) ordinary.Add(r.Kind + " " + r.Family);
                if (r.Class == FightClass.Elite) elites.Add(r.Family.ToString());
                if (r.Class == FightClass.Captain) captains.Add(r.Family.ToString());
            }
            Assert.AreEqual(16, ordinary.Count);
            Assert.AreEqual(4, elites.Count);
            Assert.AreEqual(4, captains.Count);
            Assert.AreEqual(1, alone, "one fight without the pet");
            Assert.AreEqual(1, crowds);
            Assert.AreEqual(1, crews);
            Assert.AreEqual(27, all.Count);
        }

        [Test]
        public void ABeatIsHitBySkillAndNeverMissedByAPerfectPlayer()
        {
            for (int i = 0; i <= 10; i++) Assert.AreEqual(0f, FightWalkRules.BeatOff(1f, i / 10f), 0.0001f);
            Assert.AreEqual(0.18f, FightWalkRules.BeatOff(FightWalkRules.DefaultSkill, 1f), 0.001f);
            Assert.AreEqual(-0.18f, FightWalkRules.BeatOff(FightWalkRules.DefaultSkill, 0f), 0.001f);
            Assert.AreEqual(1, FightWalkRules.Choose("five").Count);
        }

        [Test]
        public void TheCrowdHasEveryKindAndEveryFamily()
        {
            HashSet<CrewKind> kinds = new HashSet<CrewKind>();
            HashSet<WarFamily> families = new HashSet<WarFamily>();
            for (int i = 0; i < FightWalkRules.CrowdSize; i++)
            {
                kinds.Add(FightWalkRules.CrowdKind(i));
                families.Add(FightWalkRules.CrowdFamily(i));
            }
            Assert.AreEqual(4, kinds.Count);
            Assert.AreEqual(4, families.Count);
        }

        [Test]
        public void NamesAndPartsOfNamesFindTheRightFights()
        {
            Assert.AreEqual(27, FightWalkRules.Choose(null).Count);
            Assert.AreEqual(27, FightWalkRules.Choose(" ").Count);
            Assert.AreEqual(27, FightWalkRules.Choose("All").Count);
            List<FightRound> one = FightWalkRules.Choose("striker_ember");
            Assert.AreEqual(1, one.Count);
            Assert.AreEqual(CrewKind.Striker, one[0].Kind);
            Assert.AreEqual(4, FightWalkRules.Choose("captain").Count);
            Assert.AreEqual(4, FightWalkRules.Choose("Caster").Count);
            Assert.AreEqual(6, FightWalkRules.Choose("storm").Count, "four kinds, the elite and the captain");
            List<FightRound> two = FightWalkRules.Choose("ten, elite_void");
            Assert.AreEqual(2, two.Count);
            Assert.AreEqual("elite_void", two[0].Name, "they stay in the order of the round");
            Assert.AreEqual(0, FightWalkRules.Choose("dragon").Count);
        }

        [Test]
        public void TheCommandLineIsRead()
        {
            string folder, only;
            float skill;
            Assert.IsFalse(FightWalkRules.ReadArgs(new[] { "game.exe", "-lookAutopilot", "3" }, out folder, out only, out skill));
            Assert.IsFalse(FightWalkRules.ReadArgs(null, out folder, out only, out skill));
            Assert.IsTrue(FightWalkRules.ReadArgs(new[] { "game.exe", "-fightWalk", "C:/out", "-fightOnly", "ten,captain", "-fightSkill", "0.8" }, out folder, out only, out skill));
            Assert.AreEqual("C:/out", folder);
            Assert.AreEqual("ten,captain", only);
            Assert.AreEqual(0.8f, skill, 0.0001f);
            Assert.IsTrue(FightWalkRules.ReadArgs(new[] { "game.exe", "-fightWalk", "-fightSkill" }, out folder, out only, out skill));
            Assert.IsNull(folder);
            Assert.AreEqual("", only);
            Assert.AreEqual(FightWalkRules.DefaultSkill, skill, 0.0001f);
        }

        [Test]
        public void OneSignIsOneExchangeAtMost()
        {
            ExchangeCount c = new ExchangeCount();
            Assert.IsFalse(c.Close(0, 1f), "a hit without a sign is none");
            c.Sign(0, 1f, 0.6f);
            Assert.IsTrue(c.Close(0, 1.6f));
            Assert.IsFalse(c.Close(0, 1.7f), "the second hit of the same attack");
            c.Sign(0, 3f, 0.6f);
            Assert.IsFalse(c.Close(1, 3.5f), "somebody else");
            Assert.IsFalse(c.Close(0, 3f + 0.6f + ExchangeCount.Grace + 0.1f), "far too late to belong to that sign");
            c.Sign(2, 10f, 1f);
            c.Sign(3, 10f, 0.5f);
            Assert.IsTrue(c.Close(-1, 10.5f), "an unknown attacker is the one whose sign runs out first");
            Assert.IsFalse(c.Close(3, 10.6f));
            Assert.IsTrue(c.Close(2, 11f));
            Assert.AreEqual(4, c.Signs);
            Assert.AreEqual(3, c.Exchanges);
        }

        [Test]
        public void HePressesLikeAPerson()
        {
            FightPace p = new FightPace();
            System.Random rnd = new System.Random(5);
            for (float t = 0f; t < 20f; t += 1f / 60f) if (p.May(t)) p.Press(t, (float)rnd.NextDouble());
            Assert.That(p.Presses / 20f, Is.InRange(2.8f, 4f), "three to four presses a second when he never stops");
            Assert.AreEqual(0.25f, FightPace.Reaction, 0.0001f);
            FightPace q = new FightPace();
            q.Press(0f, 0f);
            Assert.IsFalse(q.May(0.1f));
            q.PressNow(0.1f, 0f);
            Assert.AreEqual(2, q.Presses);
            Assert.IsFalse(q.May(0.3f), "after an answer everything else waits again");
        }

        [Test]
        public void SkillDecidesHowOftenHeFindsTheBestAnswer()
        {
            foreach (float skill in new[] { 0f, 0.3f, 0.6f, 1f })
            {
                int best = 0, guard = 0;
                for (int i = 0; i < 1000; i++)
                {
                    FightChoice c = FightWalkRules.Choice(skill, i / 1000f);
                    if (c == FightChoice.Best) best++;
                    else if (c == FightChoice.Guard) guard++;
                }
                Assert.AreEqual(skill * 1000f, best, 2f);
                Assert.AreEqual((1f - skill) * 500f, guard, 2f);
            }
            Assert.AreEqual(0f, FightWalkRules.Shaky(1f, 0f), 0.0001f, "a perfect player is not shaky");
            for (float roll = 0f; roll <= 1f; roll += 0.1f)
            {
                float off = FightWalkRules.Shaky(FightWalkRules.DefaultSkill, roll);
                Assert.That(off, Is.InRange(-0.0601f, 0.0601f));
                foreach (BattleAnswer a in new[] { BattleAnswer.Guard, BattleAnswer.Parry, BattleAnswer.Catch, BattleAnswer.Slip })
                    Assert.Greater(FightWalkRules.Lead(a) + off, 0.03f, a + " is still pressed before the blow");
            }
        }

        [Test]
        public void VerdictsFollowTheTargets()
        {
            Assert.AreEqual("ok", FightWalkRules.Verdict(Fight(FightClass.Ordinary, 5f, 1)));
            Assert.AreEqual("too quick", FightWalkRules.Verdict(Fight(FightClass.Ordinary, 3f, 1)));
            Assert.AreEqual("too long", FightWalkRules.Verdict(Fight(FightClass.Ordinary, 9f, 2)));
            Assert.AreEqual("too quick, no exchange", FightWalkRules.Verdict(Fight(FightClass.Ordinary, 2f, 0)));
            Assert.AreEqual("ok", FightWalkRules.Verdict(Fight(FightClass.Elite, 20f, 4)));
            Assert.AreEqual("too long", FightWalkRules.Verdict(Fight(FightClass.Elite, 31f, 4)));
            Assert.AreEqual("ok", FightWalkRules.Verdict(Fight(FightClass.Captain, 60f, 9)));
            Assert.AreEqual("too quick", FightWalkRules.Verdict(Fight(FightClass.Captain, 30f, 9)));
            Assert.AreEqual("ok", FightWalkRules.Verdict(Fight(FightClass.Crowd, 50f, 9, 10f)));
            Assert.AreEqual("too few frames", FightWalkRules.Verdict(Fight(FightClass.Crowd, 50f, 9, 25f)));
            FightResult dips = Fight(FightClass.Crowd, 50f, 9, 10f);
            for (int i = 0; i < 10; i++) dips.Frames.Add(30f);
            Assert.AreEqual("60 on average only", FightWalkRules.Verdict(dips));
            FightResult lost = Fight(FightClass.Elite, 20f, 4);
            lost.Won = false;
            lost.How = "not finished";
            Assert.AreEqual("not finished", FightWalkRules.Verdict(lost));
        }

        [Test]
        public void FramesPerSecondComeFromTheTimeOfAFrame()
        {
            FightResult r = Fight(FightClass.Crowd, 10f, 1, 20f);
            Assert.AreEqual(50f, r.Fps, 0.01f);
            Assert.AreEqual(50f, r.FpsAt(99f), 0.01f);
            Assert.AreEqual(0f, new FightResult().Fps, "no frames, no number, and no error");
        }

        [Test]
        public void RowsAndTableAreWhole()
        {
            FightResult with = Fight(FightClass.Ordinary, 5f, 1), alone = Fight(FightClass.Ordinary, 6.5f, 2, 10f, false);
            with.Answers[(int)BattleAnswer.Slip] = 2;
            with.Errors = 1;
            int columns = FightWalkRules.CsvHead.Split(',').Length;
            foreach (FightResult r in new[] { with, alone, Fight(FightClass.Crowd, 40f, 7), new FightResult { Round = new FightRound { Name = "empty" } } })
                Assert.AreEqual(columns, FightWalkRules.CsvRow(r).Split(',').Length, r.Round.Name);
            string line = FightWalkRules.Line(with);
            Assert.IsTrue(line.Contains("5.0 s") && line.Contains("slip 2") && line.Contains("ERRORS 1"), line);
            string table = FightWalkRules.Table(new[] { with, alone });
            Assert.IsTrue(table.Contains("4 to 8 s") && table.Contains("2 of 2"), table);
            Assert.IsTrue(table.Contains("without the pet: 6.5 s, the same enemy with the pet: 5.0 s"), table);
            Assert.IsFalse(table.Contains("captain"), "a class nobody fought has no line");
            Assert.DoesNotThrow(() => FightWalkRules.Table(new FightResult[0]));
        }

        /// <summary>The tester puts the lessons back by the name of this field and key: whoever renames them has to change FightWalk too.</summary>
        [Test]
        public void TheLessonsOfThePlayerCanBePutBack()
        {
            FieldInfo known = typeof(MoveBook).GetField("_known", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(known);
            Assert.AreEqual(typeof(HashSet<string>), known.FieldType);
            FieldInfo key = typeof(MoveBook).GetField("Pref", BindingFlags.Static | BindingFlags.NonPublic), mine = typeof(FightWalk).GetField("LessonsKey", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(key);
            Assert.IsNotNull(mine);
            Assert.AreEqual((string)key.GetRawConstantValue(), (string)mine.GetRawConstantValue());
        }
    }
}
