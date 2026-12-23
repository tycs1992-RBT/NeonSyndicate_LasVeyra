using System.Collections.Generic;
using System.Globalization;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The plain rules of the quest walk: which quests it takes, how long a step may last, which answer it gives.</summary>
    public sealed class LookQuestWalkTests
    {
        [Test]
        public void TheFilterTakesAllAWordOrExactIds()
        {
            Assert.IsTrue(QuestWalkRules.Wanted("or_dead_cell", ""));
            Assert.IsTrue(QuestWalkRules.Wanted("or_dead_cell", null));
            Assert.IsTrue(QuestWalkRules.Wanted("or_dead_cell", "or_"));
            Assert.IsFalse(QuestWalkRules.Wanted("wt_cold_ink", "or_"));
            Assert.IsTrue(QuestWalkRules.Wanted("wt_cold_ink", "or_dead_cell, wt_cold_ink"));
            Assert.IsFalse(QuestWalkRules.Wanted("wt_cold_ink_two", "or_dead_cell,wt_cold_ink"), "a list takes exact ids only");
            Assert.IsFalse(QuestWalkRules.Wanted("", ""));
        }

        [Test]
        public void EveryShippedStepHasAWayAndAFairTime()
        {
            List<string> errors = new List<string>();
            List<KeyValuePair<string, QuestFile>> files = QuestTestData.Load<QuestFile>("Quests", errors, new QuestJsonTrace());
            Assert.IsEmpty(errors);
            int steps = 0;
            foreach (KeyValuePair<string, QuestFile> f in files)
                foreach (QuestDef q in f.Value.Quests)
                    foreach (QuestPhase p in q.Phases)
                        foreach (QuestStep s in p.Steps)
                        {
                            steps++;
                            Assert.IsTrue(QuestWalkRules.Known(s.Type), q.Id + ": the walk does not know the step " + s.Type);
                            float limit = QuestWalkRules.Limit(s);
                            Assert.Greater(limit, QuestWalkRules.Grace, q.Id + " " + s.Type);
                            Assert.Less(limit, 150f, q.Id + " " + s.Type + " would hold the walk up for too long");
                        }
            Assert.Greater(steps, 1000);
        }

        /// <summary>Metres a rider gets nearer to a place per second in the streets (corners, traffic and stops taken off).</summary>
        private const float RideSpeed = 16f;

        [Test]
        public void EveryTimedRunLeavesEnoughTimeForTheWay()
        {
            List<string> errors = new List<string>();
            CityLayout world = new CityLayout(TestData.DefaultSeed);
            world.Generate();
            StringBuilder bad = new StringBuilder();
            int timed = 0;
            foreach (KeyValuePair<string, QuestFile> f in QuestTestData.Load<QuestFile>("Quests", errors, new QuestJsonTrace()))
            {
                foreach (QuestDef q in f.Value.Quests) timed += Timed(world, q, bad);
                foreach (ContractDef t in f.Value.Contracts)
                {
                    if (CampaignRegistry04E.Has(t.Guild)) continue;
                    for (int serial = 1; serial <= 6; serial++)
                    {
                        ContractOffer o = QuestLogic.MakeContract(t, world, Vector3.zero, "", serial, 0);
                        if (o != null) timed += Timed(world, o.Quest, bad);
                    }
                }
            }
            Assert.IsEmpty(errors);
            Assert.Greater(timed, 10, "the timed quests and contracts were not found");
            Assert.AreEqual("", bad.ToString(), "timed runs that are too short for the way");
        }

        /// <summary>Adds the way between all places under one clock and writes the quest down when the clock is too short.</summary>
        private static int Timed(CityLayout world, QuestDef q, StringBuilder bad)
        {
            int found = 0;
            foreach (QuestFailCondition c in q.FailIf)
            {
                if (c.Type != "TimeLimit") continue;
                found++;
                Vector3 giver, last;
                QuestPlaces.GiverPosition(world, q.Giver, q.GiverOffsetX, q.GiverOffsetZ, out giver);
                last = giver;
                float way = 0f;
                int steps = 0;
                foreach (QuestPhase p in q.Phases)
                {
                    bool timed = c.Phases.Count == 0 || c.Phases.Contains(p.Id);
                    foreach (QuestStep s in p.Steps)
                    {
                        Vector3 to;
                        if (string.IsNullOrEmpty(s.At) || CampaignRules04E.IsPlaceToken(s.At) || !QuestPlaces.Resolve(world, s.At, s.OffsetX, s.OffsetZ, giver, last, true, last, 7, out to)) continue;
                        if (timed) way += Mathf.Max(0f, MathUtil.FlatDistance(last, to) - Mathf.Max(3f, s.Radius));
                        if (timed) steps++;
                        last = to;
                    }
                }
                if (way / RideSpeed + steps * 3f > c.Seconds)
                    bad.Append(q.Id + ": " + Mathf.RoundToInt(way) + " m in " + c.Seconds.ToString("0", CultureInfo.InvariantCulture) + " s, " + steps + " places\n");
            }
            return found;
        }

        [Test]
        public void AQuestionThatComesBackGetsTheNextAnswer()
        {
            Assert.AreEqual(0, QuestWalkRules.Pick(0, 0, 2));
            Assert.AreEqual(1, QuestWalkRules.Pick(0, 1, 2));
            Assert.AreEqual(0, QuestWalkRules.Pick(1, 1, 2));
            Assert.AreEqual(1, QuestWalkRules.Pick(5, 0, 2), "an answer the card does not have becomes its last one");
            Assert.AreEqual(0, QuestWalkRules.Pick(1, 7, 1));
            Assert.AreEqual(0, QuestWalkRules.Pick(1, 3, 0));
        }

        [Test]
        public void OnlyWaitingStepsRunFaster()
        {
            Assert.Greater(QuestWalkRules.Speed("Survive"), 1f);
            Assert.AreEqual(1f, QuestWalkRules.Speed("Attune"), "the quiet beat needs the normal clock");
            Assert.AreEqual(1f, QuestWalkRules.Speed("Rescue"));
            foreach (string t in QuestWalkRules.Types) Assert.LessOrEqual(QuestWalkRules.Speed(t), 4f);
        }

        [Test]
        public void TheRoomCardsGetTheirWrittenAnswer()
        {
            Assert.AreEqual(1, QuestWalkRules.VenueAnswer("calibrate"));
            Assert.AreEqual(1, QuestWalkRules.VenueAnswer("tune_frequency"));
            Assert.AreEqual(0, QuestWalkRules.VenueAnswer("align_lens"));
            Assert.AreEqual(0, QuestWalkRules.VenueAnswer("inspect_supplies"));
        }
    }
}
