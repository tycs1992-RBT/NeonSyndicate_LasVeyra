using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The boss show's rules: the list of bosses, when an entrance plays, phases, hints after lost fights, how long a boss
    /// lasts against a player of its level, and a player who walks out of every extra attack at a jog. All engine-free.
    /// </summary>
    public sealed class LookBossTests
    {
        private static readonly int[] Levels = { 1, 10, 20, 30, 40, 50 };

        // ================================================================== the list

        [Test]
        public void EveryBossIsInTheListOnceAndSaysWhatHelps()
        {
            Assert.That(BossCatalog.All.Length, Is.EqualTo(21));
            HashSet<string> ids = new HashSet<string>(), names = new HashSet<string>();
            for (int i = 0; i < BossCatalog.All.Length; i++)
            {
                BossEntry e = BossCatalog.All[i];
                Assert.That(e.Index, Is.EqualTo(i));
                Assert.That(ids.Add(e.Id), Is.True, e.Id);
                Assert.That(names.Add(e.Title), Is.True, e.Title);
                Assert.That(BossCatalog.Find(e.Id), Is.SameAs(e));
                Assert.That(BossCatalog.At(i), Is.SameAs(e));
                Assert.That(BossCatalog.WeakText(e).Length, Is.InRange(8, 30), e.Id + " says what hurts it");
                foreach (string s in new[] { e.Title, e.Line, e.HintA, e.HintB, e.SecondSay, e.ThirdSay, BossCatalog.WeakText(e) })
                {
                    foreach (char c in s) Assert.That((int)c, Is.InRange(32, 126), e.Id + ": plain letters only: " + s);
                    Assert.That(s.Length, Is.LessThanOrEqualTo(80), e.Id + " fits one line: " + s);
                }
                Assert.That(e.Line.Length, Is.GreaterThan(10), e.Id);
                Assert.That(e.HintA.Length, Is.GreaterThan(10), e.Id);
                Assert.That(e.HintB, Is.Not.EqualTo(e.HintA), e.Id);
            }
            Assert.That(BossCatalog.Find("glass_mite"), Is.Null);
            Assert.That(BossCatalog.Find(null), Is.Null);
            Assert.That(BossCatalog.At(-1), Is.Null);
            Assert.That(BossCatalog.At(21), Is.Null);
        }

        [Test]
        public void TheListMatchesTheGame()
        {
            for (int i = 0; i < BossCatalog.FirstUnder; i++)
            {
                BossEntry e = BossCatalog.All[i];
                CreatureSpecies sp = CreatureSpeciesDb.Get(e.Id);
                Assert.That(sp, Is.Not.Null, e.Id);
                Assert.That(sp.Boss, Is.True, e.Id);
                Assert.That(e.Health, Is.EqualTo(sp.Health).Within(0.5f), e.Id);
                Assert.That(e.Title, Is.EqualTo(sp.Name));
                Assert.That(e.Weak, Is.EqualTo(sp.Weakness), e.Id);
            }
            for (int i = BossCatalog.FirstUnder; i < BossCatalog.FirstNight; i++)
            {
                BossEntry e = BossCatalog.All[i];
                UnderBossProfile p = UnderBossProfiles.For(e.Id);
                Assert.That(p, Is.Not.Null, e.Id);
                Assert.That(e.Health, Is.EqualTo(p.BaseHealth).Within(0.5f), e.Id);
                Assert.That(e.Weak, Is.EqualTo(p.Weakness), e.Id);
                Assert.That(p.PhaseThresholds, Is.EqualTo(new[] { e.Second, e.Third }), e.Id + ": the notches stand where its phases begin");
            }
            for (int i = BossCatalog.FirstNight; i < BossCatalog.FirstKeep; i++)
            {
                BossEntry e = BossCatalog.All[i];
                NightBoss b = ShatterNightRules.Boss(i - BossCatalog.FirstNight, 1);
                Assert.That(e.Id, Is.EqualTo(b.Name.ToLowerInvariant()));
                // A night boss is an elite of its kind: two and a half times the health.
                Assert.That(e.Health, Is.EqualTo(CreatureSpeciesDb.Get(b.Species).Health * b.HealthScale * 2.5f).Within(1f), e.Id);
                Assert.That(e.Weak, Is.EqualTo(CreatureSpeciesDb.Get(b.Species).Weakness), e.Id);
            }
            KeepCatalog keeps = CrystalWarSiegeBookTests.ReadCatalog();
            for (int i = BossCatalog.FirstKeep; i < BossCatalog.All.Length; i++)
            {
                BossEntry e = BossCatalog.All[i];
                KeepDefinition k = keeps.Find(e.Id);
                Assert.That(k, Is.Not.Null, e.Id);
                Assert.That(e.Title, Is.EqualTo(k.captain));
                Assert.That(e.Health, Is.EqualTo(660f * OnslaughtRules.LevelFactor(k.level)).Within(0.5f), e.Id);
            }
        }

        // ================================================================== the entrance

        [Test]
        public void TheEntrancePlaysOnceAndNeverOverAScene()
        {
            BossMoment m = new BossMoment { Playing = true, Alive = true, Controls = true };
            Assert.That(BossShowRules.Entrance(m), Is.EqualTo(BossEntrance.Full), "the first meeting");
            BossMoment met = m; met.Met = true;
            Assert.That(BossShowRules.Entrance(met), Is.EqualTo(BossEntrance.Card), "only the name from then on");
            BossMoment scene = m; scene.Scene = true;
            Assert.That(BossShowRules.Entrance(scene), Is.EqualTo(BossEntrance.None), "a scene goes first");
            BossMoment after = m; after.SceneBefore = true;
            Assert.That(BossShowRules.Entrance(after), Is.EqualTo(BossEntrance.Card), "the scene has introduced it");
            BossMoment ride = m; ride.Riding = true;
            Assert.That(BossShowRules.Entrance(ride), Is.EqualTo(BossEntrance.Card), "the camera stays with a vehicle");
            BossMoment tied = m; tied.Controls = false;
            Assert.That(BossShowRules.Entrance(tied), Is.EqualTo(BossEntrance.Card));
            BossMoment dead = m; dead.Alive = false;
            Assert.That(BossShowRules.Entrance(dead), Is.EqualTo(BossEntrance.None));
            BossMoment menu = m; menu.Playing = false;
            Assert.That(BossShowRules.Entrance(menu), Is.EqualTo(BossEntrance.None));
            BossMoment shots = m; shots.Capture = true;
            Assert.That(BossShowRules.Entrance(shots), Is.EqualTo(BossEntrance.None));
        }

        [Test]
        public void TheEntranceIsShortAndCanBeSkipped()
        {
            Assert.That(BossShowRules.EntranceSeconds, Is.InRange(2f, 3f));
            Assert.That(BossShowRules.MaySkip(0.1f), Is.False, "the shot that woke the boss does not skip it");
            Assert.That(BossShowRules.MaySkip(0.5f), Is.True);
            Assert.That(BossShowRules.MaySkip(BossShowRules.EntranceSeconds), Is.False);
            Assert.That(BossShowRules.SafeTail, Is.GreaterThanOrEqualTo(0.5f), "nobody is hit in the first moment after it");
        }

        // ================================================================== phases

        [Test]
        public void EveryBossHasThreePhases()
        {
            foreach (BossEntry e in BossCatalog.All)
            {
                Assert.That(e.Second, Is.InRange(0.6f, 0.7f), e.Id);
                Assert.That(e.Third, Is.InRange(0.3f, 0.36f), e.Id);
                Assert.That(BossShowRules.PhaseOf(e, 1f), Is.EqualTo(0));
                Assert.That(BossShowRules.PhaseOf(e, e.Second + 0.01f), Is.EqualTo(0));
                Assert.That(BossShowRules.PhaseOf(e, e.Second - 0.01f), Is.EqualTo(1));
                Assert.That(BossShowRules.PhaseOf(e, e.Third - 0.01f), Is.EqualTo(2));
                Assert.That(BossShowRules.PhaseOf(e, 0f), Is.EqualTo(2));
                Assert.That(BossShowRules.NextBorder(e, 0), Is.EqualTo(e.Second));
                Assert.That(BossShowRules.NextBorder(e, 1), Is.EqualTo(e.Third));
                Assert.That(BossShowRules.NextBorder(e, 2), Is.LessThan(0f));
                for (int p = 0; p < 3; p++) Assert.That(BossShowRules.PhaseOf(e, BossShowRules.ShareFor(e, p)), Is.EqualTo(p), e.Id + " debug jump " + p);
            }
            Assert.That(BossShowRules.PauseSeconds, Is.EqualTo(1.2f).Within(0.01f));
        }

        [Test]
        public void ThinBossesGetOneNewAttackPerPhaseAndRichOnesKeepTheirs()
        {
            string[] rich = { "golem_foreman", "mirage_djinn", "wraith_queen", "valve_guardian", "cinder_matron", "vaultbreaker", "kiln_regent" };
            foreach (BossEntry e in BossCatalog.All)
            {
                Assert.That(BossShowRules.MoveFor(e, 0, 0), Is.EqualTo(BossMove.None), e.Id + " begins with what it always had");
                if (System.Array.IndexOf(rich, e.Id) >= 0)
                {
                    Assert.That(e.SecondMove, Is.EqualTo(BossMove.None), e.Id);
                    Assert.That(e.ThirdMove, Is.EqualTo(BossMove.None), e.Id);
                    continue;
                }
                Assert.That(e.SecondMove, Is.Not.EqualTo(BossMove.None), e.Id);
                Assert.That(e.ThirdMove, Is.Not.EqualTo(BossMove.None), e.Id);
                Assert.That(e.ThirdMove, Is.Not.EqualTo(e.SecondMove), e.Id);
                Assert.That(e.SecondSay.Length, Is.GreaterThan(5), e.Id + " says what to do");
                Assert.That(e.ThirdSay.Length, Is.GreaterThan(5), e.Id + " says what to do");
                Assert.That(BossShowRules.MoveFor(e, 1, 0), Is.EqualTo(e.SecondMove));
                Assert.That(BossShowRules.MoveFor(e, 1, 1), Is.EqualTo(e.SecondMove));
                Assert.That(BossShowRules.MoveFor(e, 2, 0), Is.EqualTo(e.ThirdMove));
                Assert.That(BossShowRules.MoveFor(e, 2, 1), Is.EqualTo(e.SecondMove), "the last phase mixes both");
            }
            for (int k = 0; k < 3; k++)
            {
                float windup = new[] { 0.8f, 1f, 1.4f }[k];
                Assert.That(BossShowRules.MoveGap(2, windup), Is.LessThan(BossShowRules.MoveGap(1, windup)));
                Assert.That(BossShowRules.MoveGap(2, windup), Is.GreaterThan(BossShowRules.OpenAfterMove + 2f), "there is time to strike back");
            }
        }

        [Test]
        public void ARoarPushesButFadesWithDistance()
        {
            Assert.That(BossShowRules.Push(0f), Is.EqualTo(BossShowRules.PushSpeed));
            Assert.That(BossShowRules.Push(4f), Is.LessThan(BossShowRules.Push(1f)));
            Assert.That(BossShowRules.Push(BossShowRules.PushReach), Is.EqualTo(0f));
        }

        // ================================================================== the extra attacks

        [Test]
        public void EveryMarkIsThereLongEnough()
        {
            List<BossStrike> plan = new List<BossStrike>();
            foreach (float windup in new[] { 0.5f, 0.8f, 1f, 1.2f, 1.6f })
                for (int m = 1; m <= 6; m++)
                {
                    BossPatterns.Build((BossMove)m, Vector3.zero, new Vector3(3f, 0f, 9f), 1.2f, 7, windup, plan);
                    Assert.That(plan.Count, Is.InRange(1, 20), ((BossMove)m).ToString());
                    foreach (BossStrike s in plan)
                    {
                        Assert.That(s.Fill, Is.GreaterThanOrEqualTo(0.7f), ((BossMove)m).ToString());
                        Assert.That(s.Damage, Is.InRange(0.5f, 1.2f));
                        Assert.That(s.Size, Is.GreaterThan(0.5f));
                    }
                    Assert.That(BossPatterns.Lasts(plan), Is.InRange(0.75f, 5f));
                }
            BossPatterns.Build(BossMove.None, Vector3.zero, Vector3.forward, 1f, 1, 1f, plan);
            Assert.That(plan.Count, Is.EqualTo(0));
        }

        [Test]
        public void StandingStillIsHitButAJogOutOfTheMarksIsAlwaysSafe()
        {
            List<BossStrike> plan = new List<BossStrike>();
            for (int m = 1; m <= 6; m++)
            {
                int still = 0, runs = 0;
                foreach (float body in new[] { 0.5f, 1.2f, 2.6f })
                    foreach (float away in new[] { 1.2f, 3f, 6f, 10f, 16f, 22f })
                        foreach (float windup in new[] { 0.8f, 1f, 1.4f })
                            for (int seed = 1; seed <= 8; seed++)
                            {
                                Vector3 player = BossPatterns.Turn(Vector3.forward, seed * 47f) * (body + away);
                                BossPatterns.Build((BossMove)m, Vector3.zero, player, body, seed, windup, plan);
                                runs++;
                                if (Hits(plan, player, 0f) != null) still++;
                                string hit = Hits(plan, player, 4.4f);
                                Assert.That(hit, Is.Null, (BossMove)m + " body " + body + " away " + away + " windup " + windup + " seed " + seed + ": " + hit);
                            }
                Assert.That(still, Is.GreaterThan(runs / 4), (BossMove)m + " is a real attack");
            }
        }

        /// <summary>
        /// A player who sees a mark 0.35 seconds after it appears and jogs to the nearest ground outside of all marks seen.
        /// Null when nothing hits, otherwise what did.
        /// </summary>
        private static string Hits(List<BossStrike> plan, Vector3 at, float speed)
        {
            const float step = 0.05f, reaction = 0.35f, margin = 0.2f;
            bool[] done = new bool[plan.Count];
            float end = BossPatterns.Lasts(plan) + 0.1f;
            for (float t = 0f; t <= end; t += step)
            {
                for (int i = 0; i < plan.Count; i++)
                {
                    if (done[i] || t < plan[i].Delay + plan[i].Fill) continue;
                    done[i] = true;
                    if (plan[i].Covers(at)) return "strike " + i + " at " + t.ToString("0.00") + " s";
                }
                if (speed <= 0f || Free(plan, done, at, t - reaction, margin)) continue;
                Vector3 best = at;
                float near = float.MaxValue;
                for (int a = 0; a < 32; a++)
                {
                    Vector3 d = BossPatterns.Turn(Vector3.forward, a * 11.25f);
                    for (float r = 0.25f; r < 12f && r < near; r += 0.25f)
                    {
                        if (!Free(plan, done, at + d * r, t - reaction, margin)) continue;
                        near = r;
                        best = at + d * r;
                    }
                }
                at = Vector3.MoveTowards(at, best, speed * step);
            }
            return null;
        }

        private static bool Free(List<BossStrike> plan, bool[] done, Vector3 at, float seen, float margin)
        {
            for (int i = 0; i < plan.Count; i++)
            {
                if (done[i] || plan[i].Delay > seen) continue;
                BossStrike s = plan[i];
                s.Size += margin;
                if (s.Lane)
                {
                    s.At -= s.Dir * margin;
                    s.Length += 2f * margin;
                }
                if (s.Covers(at)) return false;
            }
            return true;
        }

        // ================================================================== hints

        [Test]
        public void AHintComesAfterTwoLostFightsAndAWinWipesThem()
        {
            BossEntry e = BossCatalog.Find("glacier_titan");
            List<string> ids = new List<string>();
            List<int> counts = new List<int>();
            Assert.That(BossShowRules.Hint(e, BossShowRules.Losses(ids, counts, e.Id)), Is.Empty);
            Assert.That(BossShowRules.AddLoss(ids, counts, e.Id), Is.EqualTo(1));
            Assert.That(BossShowRules.Hint(e, 1), Is.Empty, "once can happen");
            Assert.That(BossShowRules.AddLoss(ids, counts, "wraith_queen"), Is.EqualTo(1));
            Assert.That(BossShowRules.AddLoss(ids, counts, e.Id), Is.EqualTo(2));
            Assert.That(BossShowRules.Hint(e, BossShowRules.Losses(ids, counts, e.Id)), Is.EqualTo(e.HintA));
            Assert.That(BossShowRules.Hint(e, 3), Is.EqualTo(e.HintB), "the next try hears the other one");
            Assert.That(BossShowRules.Hint(e, 4), Is.EqualTo(e.HintA));
            Assert.That(BossShowRules.Losses(ids, counts, "wraith_queen"), Is.EqualTo(1));
            BossShowRules.ClearLosses(ids, counts, e.Id);
            Assert.That(BossShowRules.Losses(ids, counts, e.Id), Is.EqualTo(0));
            Assert.That(ids.Count, Is.EqualTo(counts.Count));
            List<int> broken = new List<int>();
            Assert.That(BossShowRules.Losses(ids, broken, e.Id), Is.EqualTo(0), "a damaged save counts nothing");
            Assert.That(BossShowRules.AddLoss(ids, broken, e.Id), Is.EqualTo(1));
        }

        // ================================================================== health and damage

        [Test]
        public void ThePlayersOutputComesFromTheRealGuns()
        {
            float sum = 0f, sum50 = 0f;
            for (int b = 1; b <= 6; b++)
            {
                CrystalProfile p = CrystalFocusDb.Get((CrystalBehavior)b);
                sum += CrystalFocusDb.SustainedDps(p, Rarity.Rare, 1) / 6f;
                sum50 += CrystalFocusDb.SustainedDps(p, Rarity.Rare, 50) / 6f;
            }
            // On paper 33.4 at level 1 and 46.6 at level 50; skills, gear and crystals add the rest up to 62.
            Assert.That(sum, Is.InRange(30f, 38f));
            Assert.That(sum50, Is.InRange(43f, 51f));
            Assert.That(BossShowRules.PlayerDps(1), Is.InRange(sum * 0.7f, sum), "less than the paper value: shots miss and players run");
            Assert.That(BossShowRules.PlayerDps(50), Is.InRange(sum50, sum50 * 1.5f));
            Assert.That(BossShowRules.PlayerDps(50), Is.GreaterThan(BossShowRules.PlayerDps(1) * 1.5f));
            for (int l = 2; l <= 50; l++) Assert.That(BossShowRules.PlayerDps(l), Is.GreaterThan(BossShowRules.PlayerDps(l - 1)));
        }

        /// <summary>A blow that breaks any balance, again and again: the boss reels, but fights on for most of the time.</summary>
        [Test]
        public void NoBossIsHeldByOneStaggerAfterTheOther()
        {
            const float longest = 2.4f;
            float now = 10f, staggeredAt = -99f, until = -1f, held = 0f, total = 60f;
            for (float end = now + total; now < end; now += 0.02f)
            {
                if (now < until)
                {
                    held += 0.02f;
                    staggeredAt = now;
                }
                if (BossShowRules.PoiseShare(now, staggeredAt) > 0f) until = now + longest;
            }
            Assert.That(held / total, Is.InRange(0.2f, 0.42f));
        }

        /// <summary>The table: seconds of ordinary shooting at level 1 (city tier 1), level 20 (tier 3) and level 50 (tier 5).</summary>
        [Test]
        public void TheTableOfFightLengths()
        {
            string[] table =
            {
                "golem_foreman 94 94 94", "mirage_djinn 110 110 110", "wraith_queen 106 106 106", "glacier_titan 124 124 124",
                "veilglass_castellan 76 76 76", "stormroot_sovereign 84 84 84",
                "valve_guardian 70 70 70", "cinder_matron 83 83 83", "vaultbreaker 95 95 95", "kiln_regent 113 113 113",
                "gatebreaker 75 105 135", "wardtearer 75 105 135", "deepcoil 87 122 140",
                "keep_ember_court 66 66 66", "keep_static_saints 74 73 73", "keep_brass_union 74 73 73", "keep_glass_jury 89 88 88",
                "keep_quartz_kings 89 88 88", "keep_roof_oni 104 103 102", "keep_mirage_lotus 104 103 102", "keep_canal_choir 118 118 117"
            };
            Assert.That(table.Length, Is.EqualTo(BossCatalog.All.Length));
            foreach (string row in table)
            {
                string[] c = row.Split(' ');
                BossEntry e = BossCatalog.Find(c[0]);
                Assert.That(e, Is.Not.Null, c[0]);
                Assert.That(SecondsAt(e, 1, 1, 0), Is.EqualTo(int.Parse(c[1])).Within(1f), row);
                Assert.That(SecondsAt(e, 20, 3, 0), Is.EqualTo(int.Parse(c[2])).Within(1f), row);
                Assert.That(SecondsAt(e, 50, 5, 0), Is.EqualTo(int.Parse(c[3])).Within(1f), row);
            }
        }

        [Test]
        public void EveryBossLastsBetweenOneAndTwoAndAHalfMinutes()
        {
            foreach (BossEntry e in BossCatalog.All)
                foreach (int level in Levels)
                    for (int tier = 1; tier <= 5; tier++)
                        for (int round = 0; round < (e.Kind == BossKind.Night ? 5 : 1); round++)
                            Assert.That(SecondsAt(e, level, tier, round), Is.InRange(BossShowRules.ShortestFight, BossShowRules.LongestFight), e.Id + " level " + level + " tier " + tier + " round " + round);
        }

        private static float ArmorOf(BossEntry e)
        {
            // KeepGarrison: a captain wears plates worth 20 plus 15 per keep level.
            return e.Kind == BossKind.Keep ? 20f + 15f * ((e.Hit - 14f) / 2f) : 0f;
        }

        private static float SecondsAt(BossEntry e, int level, int tier, int round)
        {
            float tierHealth = e.Kind == BossKind.Under ? 1f : GearScoreRules.EnemyHealthScale(tier);
            float now = e.Health * tierHealth;
            if (e.Kind == BossKind.Night) now *= OnslaughtRules.TierFactor(tier) * (1f + 0.25f * round);
            float health = BossShowRules.HealthFor(e, now, ArmorOf(e), level, tierHealth);
            return BossShowRules.Seconds(e, health, ArmorOf(e), level);
        }

        [Test]
        public void BossesHitHarderWithTheLevelButNeverTwice()
        {
            Assert.That(BossShowRules.DamageFactor(1, 1f), Is.EqualTo(1f));
            Assert.That(BossShowRules.DamageFactor(50, 1f), Is.InRange(1.3f, 1.5f));
            Assert.That(BossShowRules.DamageFactor(50, 1.3f), Is.LessThan(BossShowRules.DamageFactor(50, 1f)), "the city tier has done a part of it");
            Assert.That(BossShowRules.DamageFactor(10, 2f), Is.EqualTo(1f), "never weaker than it was");
        }

        // ================================================================== the last blow

        [Test]
        public void TheLastBlowIsSafeAndTheBodyBreaksWhenTheWorldRunsOn()
        {
            Assert.That(BossShowRules.BlowSeconds, Is.InRange(0.7f, 0.9f));
            Assert.That(BossShowRules.BlowSafe, Is.GreaterThan(BossShowRules.BlowSeconds), "no death in that second");
            float slowGame = BossShowRules.BlowSeconds * BossShowRules.BlowSpeed;
            Assert.That(BossShowRules.BreakAfter, Is.InRange(slowGame, slowGame + 0.15f), "the burst comes as the slow motion ends");
            Assert.That(BossShowRules.RewardAfter, Is.GreaterThan(BossShowRules.BlowSeconds + 0.8f), "the drops have landed");
            Vector3 from = new Vector3(0f, 3f, 0f), to = new Vector3(4f, 0f, 2f);
            Assert.That((BossShowRules.Arc(from, to, 0f, 2f) - from).magnitude, Is.LessThan(0.001f));
            Assert.That((BossShowRules.Arc(from, to, 1f, 2f) - to).magnitude, Is.LessThan(0.001f));
            Assert.That(BossShowRules.Arc(from, to, 0.5f, 2f).y, Is.GreaterThan(3f), "it rises first");
            Assert.That(BossShowRules.Fade(-1f, 2f, 0.2f, 0.2f), Is.EqualTo(0f));
            Assert.That(BossShowRules.Fade(1f, 2f, 0.2f, 0.2f), Is.EqualTo(1f));
            Assert.That(BossShowRules.Fade(2f, 2f, 0.2f, 0.2f), Is.EqualTo(0f));
        }

        [Test]
        public void ANewSaveHasMetNobody()
        {
            CreatureSave s = new CreatureSave();
            Assert.That(s.BossesMet, Is.Empty);
            Assert.That(s.BossLossIds, Is.Empty);
            Assert.That(s.BossLossCounts, Is.Empty);
        }
    }
}
