using System;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>Footsteps: which ground, when a foot lands, how loud and how deep, never the same twice, and clean sound.</summary>
    public class LookStepTests
    {
        [Test]
        public void EveryGroundIsFound()
        {
            Assert.AreEqual(StepGround.Paving, LookStepRules.GroundOf(ImpactSurface.Concrete, GroundKind.Pavers, true, false, 0f, false));
            Assert.AreEqual(StepGround.Paving, LookStepRules.GroundOf(ImpactSurface.Concrete, GroundKind.Asphalt, true, false, 0f, false));
            Assert.AreEqual(StepGround.Wet, LookStepRules.GroundOf(ImpactSurface.Concrete, GroundKind.Asphalt, true, false, 0.6f, false), "rain on the street");
            Assert.AreEqual(StepGround.Grass, LookStepRules.GroundOf(ImpactSurface.Concrete, GroundKind.Grass, true, false, 0.6f, false), "a lawn stays a lawn");
            Assert.AreEqual(StepGround.Sand, LookStepRules.GroundOf(ImpactSurface.Dirt, GroundKind.Sand, true, false, 0f, false));
            Assert.AreEqual(StepGround.Snow, LookStepRules.GroundOf(ImpactSurface.Water, GroundKind.Snow, true, false, 0f, false), "snow is reported as water");
            Assert.AreEqual(StepGround.Wet, LookStepRules.GroundOf(ImpactSurface.Water, GroundKind.Water, true, false, 0f, false));
            Assert.AreEqual(StepGround.Metal, LookStepRules.GroundOf(ImpactSurface.Metal, GroundKind.Asphalt, true, false, 0f, false), "a car roof");
            Assert.AreEqual(StepGround.Metal, LookStepRules.GroundOf(ImpactSurface.Metal, GroundKind.Concrete, false, true, 1f, false), "no rain indoors");
            Assert.AreEqual(StepGround.Wood, LookStepRules.GroundOf(ImpactSurface.Wood, GroundKind.Concrete, false, true, 0f, false));
            Assert.AreEqual(StepGround.Inside, LookStepRules.GroundOf(ImpactSurface.Concrete, GroundKind.Concrete, false, true, 1f, false));
            Assert.AreEqual(StepGround.Crystal, LookStepRules.GroundOf(ImpactSurface.Crystal, GroundKind.Sand, true, false, 0f, false));
            Assert.AreEqual(StepGround.Crystal, LookStepRules.GroundOf(ImpactSurface.Concrete, GroundKind.Pavers, true, false, 0f, true), "the Veil");
        }

        [Test]
        public void AFootLandsOncePerHalfTurnOfTheWalk()
        {
            float phase = 0.93f;
            int heel = 0, other = 0;
            for (int i = 0; i < 600; i++)
            {
                float next = phase + 0.0137f;
                next -= Mathf.Floor(next);
                if (LookStepRules.Lands(phase, next, 0f)) heel++;
                if (LookStepRules.Lands(phase, next, 0.5f)) other++;
                phase = next;
            }
            Assert.That(heel, Is.InRange(8, 9));
            Assert.That(other, Is.InRange(8, 9));
            Assert.IsFalse(LookStepRules.Lands(0.4f, 0.4f, 0.4f), "standing still");
            Assert.IsFalse(LookStepRules.Lands(0.6f, 0.4f, 0.5f), "a walk set back is no step");
            Assert.IsTrue(LookStepRules.Lands(0.98f, 0.02f, 0f));
        }

        [Test]
        public void StepsStayFarBelowFights()
        {
            float last = 0f;
            for (float v = 0.5f; v <= 9f; v += 0.25f)
            {
                float now = LookStepRules.Volume(v, false, 1f);
                Assert.GreaterOrEqual(now, last - 0.0001f, "faster is never softer");
                Assert.LessOrEqual(now, LookStepRules.Loudest);
                Assert.Less(LookStepRules.Volume(v, true, 1f), now * 0.5f, "crouching is soft");
                last = now;
            }
            Assert.LessOrEqual(LookStepRules.Loudest * 1.8f, LookBlowRules.Contact(false));
            Assert.LessOrEqual(LookStepRules.Landing(0.6f), LookStepRules.Loudest);
            Assert.Greater(LookStepRules.Landing(0.6f), LookStepRules.Landing(0.35f));
            Assert.LessOrEqual(LookStepRules.Volume(9f, false, 3f), LookStepRules.Loudest, "even something heavy");
            Assert.AreEqual(0f, LookStepRules.Cloth(2f, false));
            Assert.Greater(LookStepRules.Cloth(7f, false), 0.08f);
            Assert.AreEqual(0f, LookStepRules.Cloth(7f, true));
        }

        [Test]
        public void HeavyBodiesStepDeeperAndLouder()
        {
            Assert.Less(LookStepRules.Pitch(2.5f, 0.5f), LookStepRules.Pitch(1f, 0.5f));
            Assert.Greater(LookStepRules.Pitch(0.4f, 0.5f), LookStepRules.Pitch(1f, 0.5f));
            Assert.Greater(LookStepRules.Volume(2f, false, 2.5f), LookStepRules.Volume(2f, false, 1f));
            Assert.Less(LookStepRules.Volume(2f, false, 0.4f), LookStepRules.Volume(2f, false, 1f));
            Assert.Greater(LookStepRules.Reach(6f, 2f), LookStepRules.Reach(1f, 1f));
            Assert.AreEqual(StepGait.Walk, LookStepRules.Gait(1.5f));
            Assert.AreEqual(StepGait.Run, LookStepRules.Gait(5f));
        }

        [Test]
        public void NeverTheSameTwiceInARow()
        {
            Assert.GreaterOrEqual(LookStepRules.Variations, 4);
            int last = -1;
            bool[] seen = new bool[LookStepRules.Variations];
            for (int i = 0; i < 400; i++)
            {
                int now = LookStepRules.Pick(last, LookStepRules.Variations, MathUtil.Hash01(i, 5));
                Assert.AreNotEqual(last, now);
                Assert.That(now, Is.InRange(0, LookStepRules.Variations - 1));
                seen[now] = true;
                last = now;
            }
            foreach (bool b in seen) Assert.IsTrue(b);
            Assert.AreEqual(0, LookStepRules.Pick(0, 1, 0.9f));
            Assert.AreEqual(4, LookStepRules.Pick(-1, 5, 1f));
        }

        /// <summary>Peak, offset, last value and energy of a sound.</summary>
        internal static void Check(float[] b, string name, out float power)
        {
            float peak = 0f;
            double sum = 0, square = 0;
            foreach (float v in b)
            {
                Assert.IsFalse(float.IsNaN(v) || float.IsInfinity(v), name);
                peak = Mathf.Max(peak, Mathf.Abs(v));
                sum += v;
                square += v * v;
            }
            Assert.Less(peak, 0.98f, name + " clips");
            Assert.Greater(peak, 0.2f, name + " is too quiet");
            Assert.Less(Math.Abs(sum / b.Length), 0.004, name + " has an offset");
            Assert.Less(Mathf.Abs(b[0]), 0.12f, name + " starts with a click");
            Assert.Less(Mathf.Abs(b[b.Length - 1]), 0.002f, name + " is cut off");
            power = (float)square;
        }

        /// <summary>How different two sounds are: 0 the same, 1 nothing in common.</summary>
        internal static float Apart(float[] a, float[] b)
        {
            double ab = 0, aa = 0, bb = 0;
            for (int i = 0; i < Math.Min(a.Length, b.Length); i++) { ab += a[i] * b[i]; aa += a[i] * a[i]; bb += b[i] * b[i]; }
            return 1f - (float)Math.Abs(ab / Math.Sqrt(aa * bb + 1e-12));
        }

        [Test]
        public void EveryStepIsCleanAndEveryVersionIsAnother()
        {
            foreach (StepGround g in Enum.GetValues(typeof(StepGround)))
            {
                float[] energy = new float[3];
                foreach (StepGait gait in Enum.GetValues(typeof(StepGait)))
                {
                    float[] before = null;
                    for (int v = 0; v < LookStepRules.Variations; v++)
                    {
                        float[] b = LookStepRules.Make(g, gait, v);
                        float p;
                        Check(b, g + " " + gait + " " + v, out p);
                        energy[(int)gait] += p;
                        if (before != null) Assert.Greater(Apart(before, b), 0.03f, g + " " + gait + " " + v + " is the version before");
                        before = b;
                    }
                }
                Assert.Greater(energy[1], energy[0], g + ": a running step carries more than a walking one");
                Assert.Greater(energy[2], energy[1], g + ": landing carries the most");
            }
            foreach (StepExtra e in Enum.GetValues(typeof(StepExtra)))
                for (int v = 0; v < LookStepRules.ExtraVariations; v++)
                {
                    float p;
                    Check(LookStepRules.MakeExtra(e, v), e + " " + v, out p);
                }
        }

        [Test]
        public void SnowRustlesAndPavingClicks()
        {
            // Share of the sound that comes after the first 20 thousandths of a second.
            Func<StepGround, float> late = g =>
            {
                float[] b = LookStepRules.Make(g, StepGait.Run, 1);
                double early = 0, all = 0;
                for (int i = 0; i < b.Length; i++) { all += b[i] * b[i]; if (i < 441) early += b[i] * b[i]; }
                return 1f - (float)(early / all);
            };
            Assert.Greater(late(StepGround.Sand), late(StepGround.Paving));
            Assert.Greater(late(StepGround.Snow), late(StepGround.Paving));
            Assert.Greater(late(StepGround.Crystal), late(StepGround.Paving), "crystal rings on");
        }
    }
}
