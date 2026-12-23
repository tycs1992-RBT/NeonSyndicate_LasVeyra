using System;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>Blows: the three layers follow weapon, body and force, and every sound is clean, varied and of its own kind.</summary>
    public class LookBlowTests
    {
        [Test]
        public void EveryWeaponMovesItsOwnAir()
        {
            Assert.AreEqual(BlowSet.AirFist, LookBlowRules.AirOf(MeleeClass.Fists, MeleeAnim.Jab));
            Assert.AreEqual(BlowSet.AirBlade, LookBlowRules.AirOf(MeleeClass.Blade, MeleeAnim.SlashLeft));
            Assert.AreEqual(BlowSet.AirLong, LookBlowRules.AirOf(MeleeClass.Katana, MeleeAnim.SpinSlash));
            Assert.AreEqual(BlowSet.AirClub, LookBlowRules.AirOf(MeleeClass.Blunt, MeleeAnim.HomeRun));
            Assert.AreEqual(BlowSet.AirHeavy, LookBlowRules.AirOf(MeleeClass.Maul, MeleeAnim.Slam));
            Assert.AreEqual(BlowSet.AirFist, LookBlowRules.AirOf(MeleeClass.Katana, MeleeAnim.Kick), "a kick is a leg, not a blade");
        }

        [Test]
        public void ShieldBeforeArmourBeforeBody()
        {
            Assert.AreEqual(BlowSet.Shield, LookBlowRules.BodyOf(ImpactSurface.Flesh, true, true));
            Assert.AreEqual(BlowSet.Armor, LookBlowRules.BodyOf(ImpactSurface.Flesh, true, false));
            Assert.AreEqual(BlowSet.Flesh, LookBlowRules.BodyOf(ImpactSurface.Flesh, false, false));
            Assert.AreEqual(BlowSet.Crystal, LookBlowRules.BodyOf(ImpactSurface.Crystal, false, false));
            Assert.AreEqual(BlowSet.Crystal, LookBlowRules.BodyOf(ImpactSurface.Glass, false, false));
            Assert.AreEqual(BlowSet.Smoke, LookBlowRules.BodyOf(ImpactSurface.Shadow, false, false));
            Assert.AreEqual(BlowSet.Stone, LookBlowRules.BodyOf(ImpactSurface.Concrete, false, false));
            Assert.IsTrue(LookBlowRules.Cuts(MeleeClass.Katana, MeleeAnim.SlashLeft, BlowSet.Flesh));
            Assert.IsFalse(LookBlowRules.Cuts(MeleeClass.Katana, MeleeAnim.SlashLeft, BlowSet.Armor), "steel on steel does not cut");
            Assert.IsFalse(LookBlowRules.Cuts(MeleeClass.Maul, MeleeAnim.Slam, BlowSet.Flesh));
        }

        [Test]
        public void WeightFollowsWeaponAndForce()
        {
            Assert.AreEqual(BlowSet.WeightLight, LookBlowRules.WeightOf(MeleeClass.Blade, false));
            Assert.AreEqual(BlowSet.WeightMid, LookBlowRules.WeightOf(MeleeClass.Fists, true));
            Assert.AreEqual(BlowSet.WeightHeavy, LookBlowRules.WeightOf(MeleeClass.Maul, false));
            Assert.Greater(LookBlowRules.Weight(true, false), LookBlowRules.Weight(false, false));
            Assert.LessOrEqual(LookBlowRules.Weight(true, true), 1f);
            Assert.AreEqual(0f, LookBlowRules.Ring(0f), "a tap does not ring");
            Assert.Greater(LookBlowRules.Ring(1f), 0.6f);
            Assert.Less(LookBlowRules.Air(true), LookBlowRules.Contact(true), "the hit is louder than the swing");
        }

        [Test]
        public void EverySoundIsCleanAndEveryVersionIsAnother()
        {
            Assert.GreaterOrEqual(LookBlowRules.Variations, 3);
            foreach (BlowSet s in Enum.GetValues(typeof(BlowSet)))
            {
                float[] before = null;
                for (int v = 0; v < LookBlowRules.Variations; v++)
                {
                    float[] b = LookBlowRules.Make(s, v);
                    float p;
                    LookStepTests.Check(b, s + " " + v, out p);
                    // Pure low thumps differ in tuning only; everything else has its own noise too.
                    bool thump = s == BlowSet.WeightLight;
                    if (before != null) Assert.Greater(LookStepTests.Apart(before, b), thump ? 0.002f : 0.02f, s + " " + v + " is the version before");
                    before = b;
                }
            }
        }

        /// <summary>The loudest twentieth of a second in decibels, at the volume it is played with.</summary>
        private static float Loud(float[] b, float volume)
        {
            int w = AudioSynth.Rate / 20;
            double best = 0, sum = 0;
            for (int i = 0; i < b.Length; i++)
            {
                sum += b[i] * b[i];
                if (i >= w) sum -= b[i - w] * b[i - w];
                best = Math.Max(best, sum);
            }
            return (float)(10.0 * Math.Log10(best / w * volume * volume + 1e-12));
        }

        [Test]
        public void StepsAreHeardFarBelowBlows()
        {
            float blow = Loud(LookBlowRules.Make(BlowSet.Flesh, 0), LookBlowRules.Contact(false));
            foreach (StepGround g in Enum.GetValues(typeof(StepGround)))
            {
                Assert.Less(Loud(LookStepRules.Make(g, StepGait.Run, 0), LookStepRules.Volume(6f, false, 1f)), blow - 7f, "running on " + g);
                Assert.Less(Loud(LookStepRules.Make(g, StepGait.Walk, 0), LookStepRules.Volume(1.6f, false, 1f)), blow - 14f, "walking on " + g);
                Assert.Less(Loud(LookStepRules.Make(g, StepGait.Land, 0), LookStepRules.Landing(0.6f)), blow - 2f, "a long fall on " + g);
            }
            Assert.Greater(Loud(LookBlowRules.Make(BlowSet.Parry, 0), 1f), Loud(LookBlowRules.Make(BlowSet.Block, 0), 0.72f) + 3f, "a parry stands out from a block");
        }

        /// <summary>Middle of the sound in Hz, from how often it crosses zero.</summary>
        private static float Brightness(BlowSet s)
        {
            float[] b = LookBlowRules.Make(s, 0);
            int n = Mathf.Min(b.Length, AudioSynth.Rate / 8), cross = 0;
            for (int i = 1; i < n; i++) if (b[i] >= 0f != b[i - 1] >= 0f) cross++;
            return cross * 0.5f / (n / (float)AudioSynth.Rate);
        }

        private static float Seconds(BlowSet s)
        {
            // Until the sound has dropped to a hundredth of its peak for good.
            float[] b = LookBlowRules.Make(s, 0);
            float peak = 0f;
            foreach (float v in b) peak = Mathf.Max(peak, Mathf.Abs(v));
            int last = 0;
            for (int i = 0; i < b.Length; i++) if (Mathf.Abs(b[i]) > peak * 0.02f) last = i;
            return last / (float)AudioSynth.Rate;
        }

        [Test]
        public void TheKindsAreToldApartByEar()
        {
            Assert.Less(Brightness(BlowSet.WeightHeavy), 220f, "weight is low");
            Assert.Greater(Brightness(BlowSet.Parry), 2f * Brightness(BlowSet.Break), "a parry is bright, a broken guard is dark");
            Assert.Greater(Brightness(BlowSet.Block), Brightness(BlowSet.Armor), "his guard is brighter than their plates");
            Assert.Greater(Brightness(BlowSet.AirBlade), 1.5f * Brightness(BlowSet.AirClub));
            Assert.Greater(Seconds(BlowSet.Parry), 0.7f, "a parry has a tail");
            Assert.Greater(Seconds(BlowSet.Parry), Seconds(BlowSet.Block));
            Assert.Greater(Seconds(BlowSet.Finish), 1.2f, "a finisher is long");
            Assert.Greater(Seconds(BlowSet.MissHeavy), Seconds(BlowSet.AirClub), "a miss trails off");
        }
    }
}
