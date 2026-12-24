using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests.EditMode
{
    /// <summary>
    /// The five horde bosses on paper: each has three moves with a sign long enough to answer, one best answer and a rest
    /// after it, two of the three use the swarm, no move and no player is out of reach for good, the fight lasts one to two
    /// minutes, no single hit ends it, the wheel of four counts, and the five bodies are five different outlines.
    /// </summary>
    public sealed class HordeBossTests
    {
        private static readonly float[] Edges = { 0f, 1f, 3f, 4.5f, 6f, 9f, 13f, 20f, 35f, 80f };
        private static readonly int[] Crowds = { 0, 1, 2, 5, 12, 60 };

        [Test]
        public void FiveBossesWearFiveBodiesAndTheNamesOfTheirBreaches()
        {
            HashSet<string> bodies = new HashSet<string>();
            HashSet<string> names = new HashSet<string>();
            for (int tier = 1; tier <= HordeRules.Tiers; tier++)
            {
                HordeBossRow row = HordeBossRules.Row(tier);
                Assert.AreEqual(HordeRules.Tier(tier).Boss, row.Name, "tier " + tier);
                Assert.AreEqual(HordeRules.Tier(tier).Boss, HordeBossRules.Name(tier));
                Assert.AreEqual(HordeRules.Tier(tier).BossFamily, row.Family, row.Name);
                Assert.AreEqual(row.Family, HordeBossRules.Family(tier));
                Assert.AreEqual(row.Species, HordeBossRules.Species(tier));
                Assert.IsNotNull(CreatureSpeciesDb.Get(row.Species), row.Species + " is no creature");
                Assert.IsTrue(bodies.Add(row.Species), row.Name + " shares its body with another boss");
                Assert.IsTrue(names.Add(row.Name));
                Assert.Greater(row.Scale, 1.3f, row.Name + " must be bigger than its species");
                Assert.AreEqual(HordeBossRules.MovesEach, row.Moves.Length, row.Name);
            }
            // Out of range tiers are held to the nearest one.
            Assert.AreSame(HordeBossRules.Row(1), HordeBossRules.Row(-3));
            Assert.AreSame(HordeBossRules.Row(HordeRules.Tiers), HordeBossRules.Row(99));
        }

        [Test]
        public void EveryMoveHasASignLongEnoughAnAnswerAndARestAfterIt()
        {
            for (int tier = 1; tier <= HordeRules.Tiers; tier++)
            {
                foreach (HordeMove m in HordeBossRules.Row(tier).Moves)
                {
                    string who = HordeBossRules.Name(tier) + " / " + m.Name;
                    Assert.IsFalse(string.IsNullOrEmpty(m.Name), who);
                    Assert.IsFalse(string.IsNullOrEmpty(m.Line), who + " tells the player nothing");
                    Assert.GreaterOrEqual(HordeBossRules.SignOf(m), HordeBossRules.GoodSign, who + ": sign too short");
                    Assert.GreaterOrEqual(HordeBossRules.SignOf(m), HordeBossRules.LeastSign, who);
                    Assert.LessOrEqual(m.Sign, 1.2f, who + ": a sign this long is no threat");
                    Assert.AreNotEqual(BattleAnswer.None, m.Best, who + " has no answer");
                    Assert.GreaterOrEqual(m.Rest, 1.5f, who + ": no rest after it");
                    Assert.LessOrEqual(m.Rest, 3f, who);
                    Assert.Greater(m.Wait, m.Rest, who + ": it may come again at once");
                    Assert.Greater(m.Far, m.Near, who);
                    Assert.GreaterOrEqual(m.Times, 1, who);
                    if (m.Crystal != null)
                    {
                        Assert.AreEqual(m.Best, m.Crystal.Best, who + ": the sign over its head would show another answer");
                        Assert.GreaterOrEqual(m.Crystal.Sign, BossCrystalRules.MinSign, who);
                        Assert.LessOrEqual(m.Crystal.Sign, BossCrystalRules.MaxSign, who);
                        Assert.Greater(m.Crystal.Damage, 0f, who);
                        Assert.Greater(m.Crystal.Reach, 0f, who);
                    }
                    else
                    {
                        Assert.Greater(m.Damage, 0f, who + " hits for nothing");
                        Assert.Greater(m.Radius, 0f, who);
                    }
                    if (m.Act == HordeAct.Ride)
                    {
                        Assert.Greater(m.Reach, m.Near + 4f, who + ": the rush is shorter than the distance it starts from");
                        Assert.Greater(m.Live, 0f, who);
                    }
                    if (m.Act == HordeAct.Eat || m.Act == HordeAct.Court) Assert.Greater(m.Prelude, 0.9f, who + ": no time to kill what it takes");
                }
            }
        }

        [Test]
        public void TwoOfThreeMovesUseTheSwarmInTwoDifferentWays()
        {
            HashSet<SwarmUse> all = new HashSet<SwarmUse>();
            for (int tier = 1; tier <= HordeRules.Tiers; tier++)
            {
                HashSet<SwarmUse> uses = new HashSet<SwarmUse>();
                int own = 0;
                foreach (HordeMove m in HordeBossRules.Row(tier).Moves)
                {
                    if (m.Use == SwarmUse.None)
                    {
                        own++;
                        Assert.AreEqual(HordeAct.Blow, m.Act, m.Name);
                        continue;
                    }
                    Assert.AreNotEqual(HordeAct.Blow, m.Act, m.Name + " says it uses the swarm but is a plain blow");
                    Assert.IsTrue(uses.Add(m.Use), HordeBossRules.Name(tier) + " uses the swarm the same way twice");
                    all.Add(m.Use);
                    if (m.Use != SwarmUse.Rides) Assert.Greater(m.Bodies, 0, m.Name + " takes no swarmer");
                }
                Assert.AreEqual(1, own, HordeBossRules.Name(tier) + " has exactly one move of its own body");
                Assert.AreEqual(2, uses.Count, HordeBossRules.Name(tier));
            }
            // Across the five the swarm is called, eaten, thrown, burst, hidden behind and ridden.
            Assert.AreEqual(6, all.Count);
        }

        [Test]
        public void EachBossAsksForThreeDifferentAnswersAndTogetherTheyAskForAllFive()
        {
            HashSet<BattleAnswer> all = new HashSet<BattleAnswer>();
            for (int tier = 1; tier <= HordeRules.Tiers; tier++)
            {
                HashSet<BattleAnswer> mine = new HashSet<BattleAnswer>();
                foreach (HordeMove m in HordeBossRules.Row(tier).Moves)
                {
                    Assert.IsTrue(mine.Add(m.Best), HordeBossRules.Name(tier) + " asks for " + m.Best + " twice");
                    all.Add(m.Best);
                }
            }
            foreach (BattleAnswer a in new[] { BattleAnswer.Guard, BattleAnswer.Parry, BattleAnswer.Catch, BattleAnswer.Slip, BattleAnswer.Clash })
                Assert.IsTrue(all.Contains(a), "no horde boss asks for " + a);
        }

        [Test]
        public void TheChoiceNeverPicksWhatItCannotDoAndNeverLeavesThePlayerOutOfReach()
        {
            float[] none = new float[HordeBossRules.MovesEach];
            float[] all = { 9f, 9f, 9f };
            for (int tier = 1; tier <= HordeRules.Tiers; tier++)
            {
                HordeMove[] moves = HordeBossRules.Row(tier).Moves;
                foreach (float edge in Edges)
                {
                    foreach (int alive in Crowds)
                    {
                        for (int last = -1; last < moves.Length; last++)
                        {
                            for (int r = 0; r <= 10; r++)
                            {
                                foreach (float[] waits in new[] { none, all })
                                {
                                    int i = HordeBossRules.Pick(tier, edge, alive, last, waits, r / 10f);
                                    string at = HordeBossRules.Name(tier) + " edge " + edge + " alive " + alive + " last " + last;
                                    Assert.IsTrue(i >= 0 && i < moves.Length, at);
                                    HordeMove m = moves[i];
                                    Assert.LessOrEqual(HordeBossRules.Needs(m), alive, at + ": " + m.Name + " needs swarmers that are not there");
                                    bool fits = edge >= m.Near && edge <= m.Far;
                                    Assert.IsTrue(fits || m.Far >= 30f, at + ": " + m.Name + " cannot reach him");
                                }
                            }
                        }
                    }
                }
            }
        }

        [Test]
        public void EveryBossHasAMoveForAFarPlayerAndOneForNoSwarmAtAll()
        {
            for (int tier = 1; tier <= HordeRules.Tiers; tier++)
            {
                bool far = false, close = false;
                foreach (HordeMove m in HordeBossRules.Row(tier).Moves)
                {
                    if (HordeBossRules.Needs(m) > 0) continue;
                    if (m.Far >= 30f) far = true;
                    if (m.Near <= 0f) close = true;
                }
                Assert.IsTrue(far, HordeBossRules.Name(tier) + " cannot reach a player who runs, once its swarm is dead");
                Assert.IsTrue(close, HordeBossRules.Name(tier) + " has nothing for a player at its feet, once its swarm is dead");
            }
        }

        [Test]
        public void OverAFightEveryMoveComesAndNoneComesTwiceInARow()
        {
            for (int tier = 1; tier <= HordeRules.Tiers; tier++)
            {
                HordeMove[] moves = HordeBossRules.Row(tier).Moves;
                int[] used = new int[moves.Length];
                float[] waits = new float[moves.Length];
                System.Random rnd = new System.Random(4100 + tier);
                int last = -1, twice = 0, longest = 0, since = 0;
                float clock = 0f;
                while (clock < 110f)
                {
                    // He closes in and backs off again and again, as in a real fight.
                    float edge = 6f + 6f * Mathf.Sin(clock * 0.37f);
                    int i = HordeBossRules.Pick(tier, edge, 12, last, waits, (float)rnd.NextDouble());
                    if (i == last) twice++;
                    used[i]++;
                    HordeMove m = moves[i];
                    float took = m.Prelude + m.Sign + 0.6f + m.Rest;
                    for (int k = 0; k < waits.Length; k++) waits[k] = Mathf.Max(0f, waits[k] - took);
                    waits[i] = m.Wait;
                    clock += took;
                    last = i;
                    since = m.Use == SwarmUse.None ? since + 1 : 0;
                    longest = Mathf.Max(longest, since);
                }
                for (int k = 0; k < moves.Length; k++)
                    Assert.GreaterOrEqual(used[k], 3, HordeBossRules.Name(tier) + " hardly ever uses " + moves[k].Name);
                Assert.LessOrEqual(twice, 2, HordeBossRules.Name(tier) + " repeats itself");
                Assert.LessOrEqual(longest, 3, HordeBossRules.Name(tier) + " forgets its swarm for too long");
            }
        }

        [Test]
        public void EachBossChangesOnceAtHalfHealthInItsOwnWay()
        {
            HashSet<string> names = new HashSet<string>();
            for (int tier = 1; tier <= HordeRules.Tiers; tier++)
            {
                HordeBossRow row = HordeBossRules.Row(tier);
                Assert.IsFalse(string.IsNullOrEmpty(row.HalfName), row.Name);
                Assert.IsFalse(string.IsNullOrEmpty(row.HalfLine), row.Name);
                Assert.IsTrue(names.Add(row.HalfName), row.Name + " changes like another boss");
                if (row.HalfBlow == null) continue;
                Assert.AreEqual(BattleAnswer.Slip, row.HalfBlow.Best, row.Name);
                Assert.GreaterOrEqual(row.HalfBlow.Sign, HordeBossRules.GoodSign, row.Name);
            }
            Assert.AreEqual(0.5f, HordeBossRules.HalfAt);
            Assert.IsNotNull(HordeBossRules.Row(4).HalfBlow);
            Assert.IsNotNull(HordeBossRules.Row(5).HalfBlow);
        }

        [Test]
        public void TheFightLastsOneToTwoMinutesAndNoSingleHitEndsIt()
        {
            for (int tier = 1; tier <= HordeRules.Tiers; tier++)
            {
                float seconds = HordeBossRules.Seconds(tier, 0f);
                Assert.GreaterOrEqual(seconds, 60f, HordeBossRules.Name(tier) + " dies too fast");
                Assert.LessOrEqual(seconds, 120f, HordeBossRules.Name(tier) + " takes too long");
                // Measured: a practised player lands the work of ten light hits a second, all in all. Even he must see its moves.
                float practised = HordeBossRules.Seconds(tier, 10f / HordeBossRules.Uptime);
                Assert.That(practised, Is.InRange(24f, 65f), HordeBossRules.Name(tier) + " against a practised player");
                float max = HordeRules.BossHealth(tier, 18f, 1f);
                Assert.AreEqual(max, HordeBossRules.Health(tier, HordeRules.SwarmHealth(tier, 18f, 1f)), 0.01f);
                float huge = HordeBossRules.HitOn(tier, 1e9f, max, true, GauntletRules.Beats(HordeBossRules.Family(tier)), HordeBossRules.Family(tier), 1f);
                Assert.LessOrEqual(huge, max * HordeBossRules.HitCap + 0.01f, "one hit takes too much");
                Assert.GreaterOrEqual(1f / HordeBossRules.HitCap, 15f, "a boss must take at least fifteen hits");
                Assert.Greater(HordeBossRules.Strike(tier), HordeRules.Tier(tier).Bite, "the boss hits no harder than a swarmer");
                if (tier > 1) Assert.GreaterOrEqual(HordeBossRules.Strike(tier), HordeBossRules.Strike(tier - 1));
            }
            // A set off counts for more than the cap of one hit would give a normal blow of that size.
            Assert.Greater(HordeBossRules.SetOffShare, 0.02f);
            Assert.Less(HordeBossRules.SetOffShare, 0.1f);
        }

        [Test]
        public void HealthAndBalanceFollowTheWheelOfFour()
        {
            for (int tier = 1; tier <= HordeRules.Tiers; tier++)
            {
                WarFamily mine = HordeBossRules.Family(tier);
                WarFamily wins = WarFamily.Ember, loses = WarFamily.Ember;
                for (int f = 0; f < 4; f++)
                {
                    if (GauntletRules.Edge((WarFamily)f, mine) > 0) wins = (WarFamily)f;
                    if (GauntletRules.Edge((WarFamily)f, mine) < 0) loses = (WarFamily)f;
                }
                float max = 1e9f;
                float plain = HordeBossRules.HitOn(tier, 100f, max, false, mine, mine, 1f);
                float good = HordeBossRules.HitOn(tier, 100f, max, true, wins, mine, 1f);
                float bad = HordeBossRules.HitOn(tier, 100f, max, true, loses, mine, 1f);
                Assert.Greater(good, plain, HordeBossRules.Name(tier));
                Assert.Less(bad, plain, HordeBossRules.Name(tier));
                Assert.Greater(HordeBossRules.BalanceOn(true, wins, mine), 1f);
                Assert.Less(HordeBossRules.BalanceOn(true, loses, mine), 1f);
                Assert.AreEqual(1f, HordeBossRules.BalanceOn(false, wins, mine));
                // Behind her court a hit counts for about a third.
                Assert.AreEqual(plain * HordeBossRules.CourtTaken, HordeBossRules.HitOn(tier, 100f, max, false, mine, mine, HordeBossRules.CourtTaken), 0.001f);
            }
        }

        [Test]
        public void TheTearItselfTurnsThroughAllFourFamiliesAndFasterAfterHalf()
        {
            HashSet<WarFamily> seen = new HashSet<WarFamily>();
            for (int turn = 0; turn < 4; turn++) seen.Add(HordeBossRules.TearFamily(turn));
            Assert.AreEqual(4, seen.Count);
            Assert.AreEqual(HordeBossRules.Family(HordeRules.Tiers), HordeBossRules.TearFamily(0), "it begins as the family of its table row");
            Assert.AreEqual(HordeBossRules.TearFamily(0), HordeBossRules.TearFamily(4));
            Assert.AreEqual(0, HordeBossRules.TearTurns(0f, -1f));
            Assert.AreEqual(3, HordeBossRules.TearTurns(HordeBossRules.TurnEvery * 3f + 0.1f, -1f));
            Assert.Greater(HordeBossRules.TearTurns(80f, 30f), HordeBossRules.TearTurns(80f, -1f));
            // The count never runs backwards at the moment of the change.
            int before = HordeBossRules.TearTurns(40f, -1f);
            Assert.GreaterOrEqual(HordeBossRules.TearTurns(40f, 40f), before);
            Assert.Less(HordeBossRules.TurnEveryHalf, HordeBossRules.TurnEvery);
        }

        [Test]
        public void AMealMakesTheBlowStrongerAndAStarvedBossWeaker()
        {
            Assert.AreEqual(0.5f, HordeBossRules.Fed(0, 6), 0.001f);
            Assert.AreEqual(1f, HordeBossRules.Fed(6, 6), 0.001f);
            Assert.AreEqual(1f, HordeBossRules.Fed(9, 6), 0.001f);
            for (int n = 1; n <= 6; n++) Assert.Greater(HordeBossRules.Fed(n, 6), HordeBossRules.Fed(n - 1, 6));
            Assert.AreEqual(1, HordeBossRules.Volley(0, 3));
            Assert.AreEqual(2, HordeBossRules.Volley(3, 3));
            Assert.AreEqual(3, HordeBossRules.Volley(8, 3));
            Assert.AreEqual(3, HordeBossRules.Volley(40, 3));
            // Eating all it wants gives back less than a tenth of its health: a meal is worth stopping, not hopeless.
            for (int tier = 1; tier <= HordeRules.Tiers; tier++)
                foreach (HordeMove m in HordeBossRules.Row(tier).Moves)
                    if (m.Act == HordeAct.Eat) Assert.Less(m.Bodies * HordeBossRules.EatHeals, 0.13f, m.Name);
        }

        [Test]
        public void TheFiveBodiesAreBiggerThanAManAndFiveDifferentOutlines()
        {
            List<Vector3> shapes = new List<Vector3>();
            for (int tier = 1; tier <= HordeRules.Tiers; tier++)
            {
                HordeBossRow row = HordeBossRules.Row(tier);
                CreatureLook look = HordeBossRules.Look(tier, 61724 + tier * 97);
                Assert.AreEqual(row.Species, look.Species);
                Assert.AreEqual(row.Scale, look.Scale, 0.001f);
                CreatureBody body = CreatureBuilder.Build(look, 0);
                CreatureBody plain = CreatureBuilder.Build(CreatureLooks.For(row.Species, 61724 + tier * 97), 0);
                // The bare body, before the grown parts: even the low Matron stands above a 1.8 m man.
                Assert.Greater(body.Height, 1.85f, row.Name + " is no taller than a man");
                Assert.Less(body.Height, 9f, row.Name);
                Assert.Greater(body.Height, plain.Height * 1.3f, row.Name + " is hardly bigger than its species");
                // Height, width and length of the outline, each measured against the height.
                Vector3 min = new Vector3(9e9f, 9e9f, 9e9f), max = -min;
                foreach (Vector3 v in body.Mesh.Vertices) { min = Vector3.Min(min, v); max = Vector3.Max(max, v); }
                Vector3 size = max - min;
                Vector3 shape = new Vector3(size.x / size.y, size.z / size.y, size.y);
                foreach (Vector3 other in shapes)
                {
                    bool same = Mathf.Abs(other.x - shape.x) < 0.12f * Mathf.Max(other.x, shape.x)
                        && Mathf.Abs(other.y - shape.y) < 0.12f * Mathf.Max(other.y, shape.y)
                        && Mathf.Abs(other.z - shape.z) < 0.12f * Mathf.Max(other.z, shape.z);
                    Assert.IsFalse(same, row.Name + " has the outline of another boss");
                }
                shapes.Add(shape);
            }
        }
    }
}
