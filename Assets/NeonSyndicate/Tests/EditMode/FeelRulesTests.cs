using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The weight of a hit, the flash of the whole screen, and the feel and size of the five answers.</summary>
    public sealed class FeelRulesTests
    {
        private static readonly HitWeight[] Weights = { HitWeight.Light, HitWeight.Ender, HitWeight.Heavy, HitWeight.Charged };
        private static readonly BattleAnswer[] Answers = { BattleAnswer.Guard, BattleAnswer.Parry, BattleAnswer.Catch, BattleAnswer.Slip, BattleAnswer.Clash };

        [Test]
        public void TheFourWeightsAreTheTableOfTheDesign()
        {
            HitFeel light = FeelRules.Of(HitWeight.Light, false), ender = FeelRules.Of(HitWeight.Ender, false);
            HitFeel heavy = FeelRules.Of(HitWeight.Heavy, false), charged = FeelRules.Of(HitWeight.Charged, false);
            Assert.AreEqual(0.05f, light.Pause, 0.0001f);
            Assert.AreEqual(0.07f, ender.Pause, 0.0001f);
            Assert.AreEqual(0.09f, heavy.Pause, 0.0001f);
            Assert.AreEqual(0.12f, charged.Pause, 0.0001f);
            Assert.AreEqual(0f, light.Shake, 0.0001f);
            Assert.AreEqual(0.25f, charged.Shake, 0.0001f);
            Assert.AreEqual(14f, light.Turn, 0.0001f);
            Assert.AreEqual(0.18f, light.TurnSeconds, 0.0001f);
            Assert.AreEqual(0.15f, light.Push, 0.0001f);
            Assert.AreEqual(0.10f, light.RimSeconds, 0.0001f);
            Assert.AreEqual(25f, ender.Turn, 0.0001f);
            Assert.AreEqual(0.4f, ender.Push, 0.0001f);
            Assert.AreEqual(40f, heavy.Turn, 0.0001f);
            Assert.AreEqual(0.8f, heavy.Push, 0.0001f);
            Assert.IsTrue(heavy.Lifts);
            Assert.AreEqual(2f, charged.Push, 0.0001f);
            Assert.IsTrue(charged.Thrown);
            Assert.IsFalse(light.Lifts || light.Thrown);
        }

        [Test]
        public void AHeavierBlowIsNeverWeakerInAnything()
        {
            for (int i = 1; i < Weights.Length; i++)
            {
                HitFeel a = FeelRules.Of(Weights[i - 1], false), b = FeelRules.Of(Weights[i], false);
                Assert.Greater(b.Pause, a.Pause, Weights[i] + " pause");
                Assert.Greater(b.Shake, a.Shake - 0.0001f, Weights[i] + " shake");
                Assert.Greater(b.Pad, a.Pad, Weights[i] + " pad");
                Assert.Greater(b.Turn, a.Turn, Weights[i] + " turn");
                Assert.Greater(b.Push, a.Push, Weights[i] + " push");
                Assert.Greater(b.Rim, a.Rim, Weights[i] + " rim");
            }
        }

        [Test]
        public void EveryPauseFitsTheSharedLimits()
        {
            foreach (HitWeight w in Weights)
            {
                HitFeel f = FeelRules.Of(w, false);
                Assert.GreaterOrEqual(f.Pause, FightFeelRules.PauseMin - 0.0001f, w.ToString());
                Assert.LessOrEqual(f.Pause, FightFeelRules.PauseMax + 0.0001f, w.ToString());
                Assert.AreEqual(f.Pause, FightFeelRules.Pause(f.Pause, false, 1f), 0.0001f, "CombatDirector keeps it as it is");
            }
        }

        [Test]
        public void ReducedEffectsHalveTheShakeAndKeepTheRest()
        {
            foreach (HitWeight w in Weights)
            {
                HitFeel full = FeelRules.Of(w, false), calm = FeelRules.Of(w, true);
                Assert.AreEqual(full.Shake * 0.5f, calm.Shake, 0.0001f);
                Assert.AreEqual(full.Pause, calm.Pause, 0.0001f);
                Assert.AreEqual(full.Turn, calm.Turn, 0.0001f);
            }
        }

        [Test]
        public void TheWeightComesFromTheMove()
        {
            Assert.AreEqual(HitWeight.Light, FeelRules.Weight(MoveKind.Light, false, false, false, 0f, false));
            Assert.AreEqual(HitWeight.Ender, FeelRules.Weight(MoveKind.Light, true, false, false, 0f, false));
            Assert.AreEqual(HitWeight.Ender, FeelRules.Weight(MoveKind.Running, false, false, false, 0f, false), "a dash hit");
            Assert.AreEqual(HitWeight.Ender, FeelRules.Weight(MoveKind.Air, false, false, false, 0f, false));
            Assert.AreEqual(HitWeight.Heavy, FeelRules.Weight(MoveKind.Heavy, false, false, false, 0.2f, false));
            Assert.AreEqual(HitWeight.Heavy, FeelRules.Weight(MoveKind.Light, false, true, false, 0f, false), "a launcher");
            Assert.AreEqual(HitWeight.Charged, FeelRules.Weight(MoveKind.Heavy, false, false, false, 1f, false));
            Assert.AreEqual(HitWeight.Charged, FeelRules.Weight(MoveKind.Air, false, false, true, 0f, false), "a plunge");
            Assert.AreEqual(HitWeight.Charged, FeelRules.Weight(MoveKind.Light, false, false, false, 0f, true), "a Fusion");
        }

        [Test]
        public void AFirmEnemyOnlyTurnsHisHeadAndLightsUp()
        {
            HitFeel firm = FeelRules.Firm(FeelRules.Of(HitWeight.Charged, false));
            Assert.AreEqual(14f, firm.Turn, 0.0001f);
            Assert.AreEqual(0f, firm.Push, 0.0001f);
            Assert.IsFalse(firm.Lifts || firm.Thrown);
            Assert.IsTrue(firm.HeadOnly);
            Assert.AreEqual(FeelRules.Of(HitWeight.Charged, false).Rim, firm.Rim, 0.0001f, "the light on his edge stays");
            Assert.AreEqual(0f, FeelRules.Slide(firm, 0.1f), 0.0001f);
        }

        [Test]
        public void TheFlinchIsThereInABlinkAndGoneInItsTime()
        {
            foreach (HitWeight w in Weights)
            {
                HitFeel f = FeelRules.Of(w, false);
                Assert.AreEqual(0f, FeelRules.Flinch(f, 0f), 0.0001f);
                Assert.AreEqual(f.Turn, FeelRules.Flinch(f, FeelRules.SnapSeconds), 0.01f, "full turn after 0.04 s");
                Assert.AreEqual(0f, FeelRules.Flinch(f, f.TurnSeconds), 0.0001f);
                float was = f.Turn + 0.001f;
                for (float t = FeelRules.SnapSeconds; t < f.TurnSeconds; t += 0.01f)
                {
                    float now = FeelRules.Flinch(f, t);
                    Assert.LessOrEqual(now, was, "it only eases back");
                    Assert.IsFalse(float.IsNaN(now));
                    was = now;
                }
                Assert.AreEqual(f.Push, FeelRules.Slide(f, f.TurnSeconds), 0.0001f);
                Assert.AreEqual(f.Push, FeelRules.Slide(f, 9f), 0.0001f, "he does not slide on");
                Assert.Greater(FeelRules.Slide(f, f.TurnSeconds * 0.5f), f.Push * 0.5f, "fast first");
                Assert.AreEqual(f.Rim, FeelRules.RimNow(f, 0f), 0.0001f);
                Assert.AreEqual(0f, FeelRules.RimNow(f, f.RimSeconds), 0.0001f);
            }
        }

        [Test]
        public void TheFourthFlashInTenSecondsIsRefused()
        {
            float[] times = { -99f, -99f, -99f };
            Assert.IsTrue(FlashRules.Allow(times, 1f));
            Assert.IsTrue(FlashRules.Allow(times, 2f));
            Assert.IsTrue(FlashRules.Allow(times, 3f));
            Assert.IsFalse(FlashRules.Allow(times, 4f), "the fourth");
            Assert.IsFalse(FlashRules.Allow(times, 10.9f), "still inside ten seconds of the first");
            Assert.IsTrue(FlashRules.Allow(times, 11.01f), "the first one is ten seconds old");
            Assert.IsFalse(FlashRules.Allow(times, 11.5f));
            // A clash that starts and is won at once asks twice; a third moment still gets its flash, a fourth does not.
            float[] clash = { -99f, -99f, -99f };
            Assert.IsTrue(FlashRules.Allow(clash, 20f));
            Assert.IsTrue(FlashRules.Allow(clash, 21.5f));
            Assert.IsTrue(FlashRules.Allow(clash, 22f));
            Assert.IsFalse(FlashRules.Allow(clash, 23.5f));
        }

        [Test]
        public void AFlashIsFullOnlyWhenAllowedAndNeverWithReducedEffects()
        {
            Assert.IsTrue(FlashRules.Full(false, true));
            Assert.IsFalse(FlashRules.Full(false, false));
            Assert.IsFalse(FlashRules.Full(true, true));
            Assert.AreEqual(0.15f, FlashRules.Vignette(true), 0.0001f, "reduced effects: a 15 percent edge light instead");
            Assert.AreEqual(FightFeelRules.SmallShare, FlashRules.Vignette(false), 0.0001f);
            Assert.Less(FlashRules.FullShare, 0.7f, "a flash never whites the picture out");
            Assert.AreEqual(1f, FlashRules.Alpha(0f, 0.1f), 0.0001f);
            Assert.AreEqual(1f, FlashRules.Alpha(0.03f, 0.1f), 0.0001f);
            Assert.AreEqual(0.5f, FlashRules.Alpha(0.07f, 0.1f), 0.001f);
            Assert.AreEqual(0f, FlashRules.Alpha(0.1f, 0.1f), 0.0001f);
            Assert.AreEqual(0f, FlashRules.Alpha(0.05f, 0f), 0.0001f);
            Assert.AreEqual(0.3f, FlashRules.VignetteAlpha(0.2f), 0.0001f);
        }

        [Test]
        public void TheThreeMomentsAreTheTableOfTheDesign()
        {
            AnswerFeelRow c = AnswerFeel.Of(BattleAnswer.Catch, false), s = AnswerFeel.Of(BattleAnswer.Slip, false), k = AnswerFeel.Of(BattleAnswer.Clash, false);
            Assert.AreEqual(0.08f, c.Pause, 0.0001f);
            Assert.AreEqual(0.4f, c.Slow, 0.0001f);
            Assert.AreEqual(0.3f, c.SlowSeconds, 0.0001f);
            Assert.AreEqual(0.20f, c.Vignette, 0.0001f);
            Assert.AreEqual(0.05f, s.Pause, 0.0001f);
            Assert.AreEqual(0.3f, s.Slow, 0.0001f);
            Assert.AreEqual(0.5f, s.SlowSeconds, 0.0001f);
            Assert.AreEqual(0.65f, s.Dim, 0.0001f, "the colour of the world goes down to 35 percent");
            Assert.AreEqual(0.12f, k.Pause, 0.0001f);
            Assert.IsTrue(k.Flash);
            Assert.AreEqual(0.1f, k.Seconds, 0.0001f);
            Assert.AreEqual(0.9f, k.Lean, 0.0001f);
            Assert.IsFalse(c.Flash || s.Flash, "only the clash flashes");
            AnswerFeelRow won = AnswerFeel.ClashEnd(true, false), lost = AnswerFeel.ClashEnd(false, false);
            Assert.AreEqual(0.12f, won.Pause, 0.0001f);
            Assert.AreEqual(0.3f, won.Slow, 0.0001f);
            Assert.AreEqual(0.4f, won.SlowSeconds, 0.0001f);
            Assert.AreEqual(2f, won.Throw, 0.0001f);
            Assert.IsTrue(won.Flash);
            Assert.IsFalse(lost.Flash, "losing never flashes");
            Assert.AreEqual(1f, lost.Slow, 0.0001f);
            Assert.Greater(lost.Throw, 0f, "he is pushed back");
        }

        [Test]
        public void GuardAndParryStayClearlySmallerThanTheThreeMoments()
        {
            float smallest = float.MaxValue, shortest = float.MaxValue;
            foreach (BattleAnswer a in Answers)
                if (AnswerFeel.Big(a))
                {
                    smallest = Mathf.Min(smallest, AnswerFeel.Of(a, false).Size);
                    shortest = Mathf.Min(shortest, AnswerFeel.Of(a, false).Pause);
                }
            AnswerFeelRow guard = AnswerFeel.Of(BattleAnswer.Guard, false), parry = AnswerFeel.Of(BattleAnswer.Parry, false);
            Assert.LessOrEqual(parry.Size, smallest * AnswerFeel.SmallShare + 0.0001f);
            Assert.Less(guard.Size, parry.Size, "and a guard is smaller than a parry");
            Assert.LessOrEqual(guard.Size, parry.Size * AnswerFeel.SmallShare + 0.0001f, "enough to tell them apart");
            Assert.Less(guard.Pause, parry.Pause);
            Assert.AreEqual(1f, guard.Slow, 0.0001f);
            Assert.AreEqual(1f, parry.Slow, 0.0001f);
            Assert.AreEqual(0f, guard.Vignette + guard.Dim + parry.Vignette + parry.Dim, 0.0001f, "the small ones never touch the screen");
            Assert.IsFalse(guard.Flash || parry.Flash);
            Assert.IsFalse(AnswerFeel.Big(BattleAnswer.Guard) || AnswerFeel.Big(BattleAnswer.Parry) || AnswerFeel.Big(BattleAnswer.None));
        }

        [Test]
        public void EveryAnswerFitsTheSharedLimitsOfPauseAndSlowTime()
        {
            foreach (BattleAnswer a in Answers)
                foreach (bool calm in new[] { false, true })
                {
                    AnswerFeelRow r = AnswerFeel.Of(a, calm);
                    Assert.LessOrEqual(r.Pause, FightFeelRules.PauseMax + 0.0001f, a.ToString());
                    Assert.GreaterOrEqual(r.Slow, FightFeelRules.SlowSlowest - 0.0001f, a.ToString());
                    Assert.LessOrEqual(r.SlowSeconds, FightFeelRules.SlowLongest + 0.0001f, a.ToString());
                    Assert.Greater(r.Size, 0f);
                    Assert.Greater(r.Seconds, 0f);
                }
            Assert.AreEqual(1f, AnswerFeel.Of(BattleAnswer.None, false).Slow, 0.0001f);
            Assert.AreEqual(0f, AnswerFeel.Of(BattleAnswer.None, false).Pause, 0.0001f);
        }

        [Test]
        public void ReducedEffectsNeverFlashNeverSlowUnderSevenTenthsAndHalveTheShake()
        {
            foreach (BattleAnswer a in Answers)
            {
                AnswerFeelRow full = AnswerFeel.Of(a, false), calm = AnswerFeel.Of(a, true);
                Assert.IsFalse(calm.Flash, a.ToString());
                Assert.GreaterOrEqual(calm.Slow, AnswerFeel.CalmSlowest - 0.0001f, a.ToString());
                Assert.AreEqual(full.Shake * 0.5f, calm.Shake, 0.0001f, a.ToString());
                Assert.AreEqual(full.Size, calm.Size, 0.0001f, "the shapes stay");
                if (full.Flash) Assert.AreEqual(0.15f, calm.Vignette, 0.0001f, "a 15 percent edge light instead of the flash");
            }
            Assert.IsFalse(AnswerFeel.ClashEnd(true, true).Flash);
            Assert.AreEqual(0.7f, AnswerFeel.ClashEnd(true, true).Slow, 0.0001f);
            Assert.AreEqual(1f / 3f, AnswerFeel.Light(true), 0.0001f, "a third of the light");
            Assert.AreEqual(1f, AnswerFeel.Light(false), 0.0001f);
        }

        [Test]
        public void TheCaughtBoltWindsThreeTurnsIntoThePalm()
        {
            Assert.AreEqual(2f * 2f * Mathf.PI, AnswerFeel.SpiralAngle(1f), 0.0001f);
            Assert.AreEqual(0f, AnswerFeel.SpiralAngle(0f), 0.0001f);
            Assert.AreEqual(0.45f, AnswerFeel.SpiralRadius(0f), 0.001f, "the spiral starts 0.45 m wide");
            Assert.Less(AnswerFeel.SpiralRadius(1f), 0.05f, "it ends in the hand");
            float was = AnswerFeel.SpiralRadius(0f) + 0.001f;
            for (int i = 0; i <= 20; i++)
            {
                float r = AnswerFeel.SpiralRadius(i / 20f);
                Assert.Less(r, was, "it only tightens");
                was = r;
            }
            Assert.AreEqual(0.4f, AnswerFeel.CatchGap, 0.0001f);
        }

        [Test]
        public void TheArmSwellsPastItsSizeAndSettlesAtSixteenTenths()
        {
            Assert.AreEqual(0f, AnswerFeel.Swell(0.29f), 0.0001f, "nothing before the bolt is drunk");
            float peak = 0f;
            for (float t = 0.3f; t <= 0.5f; t += 0.005f) peak = Mathf.Max(peak, AnswerFeel.Swell(t));
            Assert.AreEqual(AnswerFeel.CatchSwell, peak, 0.03f);
            Assert.Greater(AnswerFeel.CatchSwell, AnswerFeel.CatchLoaded);
            Assert.AreEqual(1.6f, AnswerFeel.Swell(0.5f), 0.0001f);
            Assert.AreEqual(1.6f, AnswerFeel.Swell(7f), 0.0001f, "it stays for the whole eight seconds");
        }

        [Test]
        public void ThreeShardsCountTheCaughtTimeDown()
        {
            Assert.AreEqual(3, AnswerFeel.ShardsLeft(1f));
            Assert.AreEqual(3, AnswerFeel.ShardsLeft(0.67f));
            Assert.AreEqual(2, AnswerFeel.ShardsLeft(0.66f));
            Assert.AreEqual(2, AnswerFeel.ShardsLeft(0.34f));
            Assert.AreEqual(1, AnswerFeel.ShardsLeft(0.33f));
            Assert.AreEqual(1, AnswerFeel.ShardsLeft(0.01f));
            Assert.AreEqual(0, AnswerFeel.ShardsLeft(0f));
        }

        [Test]
        public void TheGhostStandsWholeUntilTheBlowAndIsGoneInTime()
        {
            Assert.AreEqual(0f, AnswerFeel.GhostApart(0f), 0.0001f);
            Assert.AreEqual(0f, AnswerFeel.GhostApart(AnswerFeel.SlipBreak), 0.0001f);
            Assert.Greater(AnswerFeel.GhostApart(AnswerFeel.SlipBreak + 0.05f), 0f);
            Assert.AreEqual(1f, AnswerFeel.GhostApart(AnswerFeel.SlipGone), 0.0001f);
            Assert.LessOrEqual(AnswerFeel.SlipGone, AnswerFeel.Of(BattleAnswer.Slip, false).SlowSeconds + AnswerFeel.SlipBreak + 0.0001f, "gone when time runs again");
        }
    }
}
