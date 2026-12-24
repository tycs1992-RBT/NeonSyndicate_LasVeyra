using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The voices of the four crystal families: every clip is clean, as long as its kind allows, as loud as its
    /// neighbours, and the families differ in measured numbers. Also the voice limit and the three variations.
    /// </summary>
    public class BattleSoundsFamilyTests
    {
        private static readonly WarFamily[] All = { WarFamily.Ember, WarFamily.Storm, WarFamily.Void, WarFamily.Glass };

        private static BattleSoundShape Shape(FamilySound what, WarFamily f, int variant)
        {
            float[] tone, noise;
            float[] d = BattleSounds.MakeFamily(what, f, variant, out tone, out noise);
            return BattleSoundShape.Of(d, tone, noise);
        }

        [Test]
        public void EveryFamilyClipIsCleanAndStartsAndEndsAtZero()
        {
            for (int k = 0; k < BattleSounds.FamilyKinds; k++)
                foreach (WarFamily f in All)
                    for (int v = 0; v < BattleSounds.Variants; v++)
                    {
                        float[] d = BattleSounds.MakeFamily((FamilySound)k, f, v);
                        string name = (FamilySound)k + " " + f + " " + v;
                        float peak = 0f;
                        for (int i = 0; i < d.Length; i++)
                        {
                            Assert.IsFalse(float.IsNaN(d[i]) || float.IsInfinity(d[i]), name);
                            peak = Mathf.Max(peak, Mathf.Abs(d[i]));
                        }
                        Assert.Less(peak, 1f, name + " peaks under full scale");
                        Assert.Greater(peak, 0.1f, name + " is not silent");
                        Assert.AreEqual(0f, d[0], 1e-6f, name + " starts at zero");
                        Assert.AreEqual(0f, d[d.Length - 1], 1e-6f, name + " ends at zero");
                        Assert.Less(Mathf.Abs(d[1]), 0.1f, name + " does not jump in");
                        Assert.Less(Mathf.Abs(d[d.Length - 2]), 0.02f, name + " does not jump out");
                    }
        }

        [Test]
        public void TheAnswerClipsAreCleanToo()
        {
            for (int c = (int)BattleSounds.Clip.Count + 1; c <= (int)BattleSounds.Clip.GrindBreak; c++)
                foreach (WarFamily f in All)
                {
                    float[] d = BattleSounds.Make((BattleSounds.Clip)c, f);
                    string name = (BattleSounds.Clip)c + " " + f;
                    float peak = 0f;
                    for (int i = 0; i < d.Length; i++)
                    {
                        Assert.IsFalse(float.IsNaN(d[i]) || float.IsInfinity(d[i]), name);
                        peak = Mathf.Max(peak, Mathf.Abs(d[i]));
                    }
                    Assert.Less(peak, 1f, name);
                    Assert.Greater(peak, 0.1f, name);
                    Assert.AreEqual(0f, d[0], 1e-6f, name);
                    Assert.AreEqual(0f, d[d.Length - 1], 1e-6f, name);
                    Assert.Less(d.Length, AudioSynth.Rate * 2, name);
                }
        }

        [Test]
        public void HitsAndShattersHaveTheLengthTheFightNeeds()
        {
            foreach (WarFamily f in All)
            {
                Assert.That(BattleSounds.FamilySeconds(FamilySound.Light, f), Is.InRange(0.12f, 0.25f), "light " + f);
                Assert.That(BattleSounds.FamilySeconds(FamilySound.Heavy, f), Is.InRange(0.35f, 0.6f), "heavy " + f);
                Assert.That(BattleSounds.FamilySeconds(FamilySound.Shatter, f), Is.InRange(0.5f, 0.9f), "shatter " + f);
                for (int k = 0; k < BattleSounds.FamilyKinds; k++)
                    Assert.AreEqual(BattleSounds.FamilySeconds((FamilySound)k, f), BattleSounds.MakeFamily((FamilySound)k, f, 0).Length / (float)AudioSynth.Rate, 0.001f);
            }
        }

        [Test]
        public void AllTwelveOfAKindAreWithinThreeDecibels()
        {
            for (int k = 0; k < BattleSounds.FamilyKinds; k++)
            {
                float low = 99f, high = -99f;
                foreach (WarFamily f in All)
                    for (int v = 0; v < BattleSounds.Variants; v++)
                    {
                        float loud = BattleSounds.Loudness(BattleSounds.MakeFamily((FamilySound)k, f, v));
                        low = Mathf.Min(low, loud);
                        high = Mathf.Max(high, loud);
                    }
                Assert.LessOrEqual(high - low, 3f, (FamilySound)k + ": loudest and quietest");
            }
            float heavy = BattleSounds.Loudness(BattleSounds.MakeFamily(FamilySound.Heavy, WarFamily.Ember, 0));
            float light = BattleSounds.Loudness(BattleSounds.MakeFamily(FamilySound.Light, WarFamily.Ember, 0));
            Assert.Greater(heavy, light + 1f, "a heavy hit is louder than a light one");
        }

        [Test]
        public void EveryPairOfFamiliesDiffersClearlyInAtLeastTwoMeasuredCharacters()
        {
            for (int k = 0; k < BattleSounds.FamilyKinds; k++)
                for (int v = 0; v < BattleSounds.Variants; v++)
                    for (int a = 0; a < 4; a++)
                        for (int b = a + 1; b < 4; b++)
                        {
                            int differ = BattleSoundShape.Differences(Shape((FamilySound)k, All[a], v), Shape((FamilySound)k, All[b], v));
                            Assert.GreaterOrEqual(differ, 2, (FamilySound)k + " " + v + ": " + All[a] + " against " + All[b]);
                        }
        }

        [Test]
        public void EachFamilyHasItsCharacter()
        {
            FamilySound[] blows = { FamilySound.Light, FamilySound.Heavy, FamilySound.Shatter };
            foreach (FamilySound k in blows)
            {
                BattleSoundShape ember = Shape(k, WarFamily.Ember, 0), storm = Shape(k, WarFamily.Storm, 0), deep = Shape(k, WarFamily.Void, 0), glass = Shape(k, WarFamily.Glass, 0);
                Assert.Less(storm.Attack, 0.002f, k + ": the snap of Storm comes first");
                Assert.Greater(ember.Attack, 0.005f, k + ": Ember has a soft front");
                Assert.Greater(deep.Attack, 0.08f, k + ": Void is silent before the blow");
                Assert.Less(deep.Centre, 400f, k + ": Void is deep");
                Assert.Less(deep.Centre * 1.4f, ember.Centre, k + ": Ember lies above Void");
                Assert.Greater(glass.Centre, 2000f, k + ": Glass is high");
                Assert.Greater(storm.Centre, 2000f, k + ": Storm is bright");
                Assert.Less(glass.Noise, 0.1f, k + ": Glass is clear");
                Assert.Greater(storm.Noise, 0.35f, k + ": Storm tears");
                Assert.Greater(ember.Noise, 0.35f, k + ": Ember crackles");
                Assert.Less(storm.Decay * 1.5f, glass.Decay, k + ": Storm is gone while Glass still rings");
                Assert.Less(storm.Decay * 1.5f, ember.Decay, k + ": Storm is gone while Ember still glows");
            }
        }

        [Test]
        public void TheThreeVariationsAreNotCopies()
        {
            for (int k = 0; k < BattleSounds.FamilyKinds; k++)
                foreach (WarFamily f in All)
                {
                    float[] a = BattleSounds.MakeFamily((FamilySound)k, f, 0), b = BattleSounds.MakeFamily((FamilySound)k, f, 1), c = BattleSounds.MakeFamily((FamilySound)k, f, 2);
                    Assert.AreEqual(a.Length, b.Length);
                    double ab = 0.0, ac = 0.0, bc = 0.0, aa = 1e-9;
                    for (int i = 0; i < a.Length; i++)
                    {
                        aa += a[i] * (double)a[i];
                        ab += (a[i] - b[i]) * (double)(a[i] - b[i]);
                        ac += (a[i] - c[i]) * (double)(a[i] - c[i]);
                        bc += (b[i] - c[i]) * (double)(b[i] - c[i]);
                    }
                    string name = (FamilySound)k + " " + f;
                    Assert.Greater(ab / aa, 0.2, name + " 0 against 1");
                    Assert.Greater(ac / aa, 0.2, name + " 0 against 2");
                    Assert.Greater(bc / aa, 0.2, name + " 1 against 2");
                    float[] again = BattleSounds.MakeFamily((FamilySound)k, f, 0);
                    for (int i = 0; i < a.Length; i += 97) Assert.AreEqual(a[i], again[i], name + " is the same every time it is made");
                }
        }

        [Test]
        public void TheSameVariationNeverComesTwiceInARow()
        {
            int last = -1;
            int[] seen = new int[BattleSounds.Variants];
            for (int i = 0; i < 300; i++)
            {
                int next = BattleSounds.NextVariant(last, i * 7919 + i / 3);
                Assert.That(next, Is.InRange(0, BattleSounds.Variants - 1));
                Assert.AreNotEqual(last, next);
                seen[next]++;
                last = next;
            }
            for (int v = 0; v < seen.Length; v++) Assert.Greater(seen[v], 50, "variation " + v + " is used");
        }

        [Test]
        public void TheGateLetsThreeOfAKindThroughInSixtyMilliseconds()
        {
            BattleVoiceGate gate = new BattleVoiceGate(BattleSounds.FamilyKinds);
            int light = (int)FamilySound.Light, heavy = (int)FamilySound.Heavy;
            Assert.IsTrue(gate.Allow(light, 10.000f, 0));
            Assert.IsTrue(gate.Allow(light, 10.010f, 1));
            Assert.IsTrue(gate.Allow(light, 10.020f, 2));
            Assert.IsFalse(gate.Allow(light, 10.030f, 3), "the fourth light hit within 60 ms");
            Assert.IsTrue(gate.Allow(heavy, 10.030f, 3), "another kind is still free");
            Assert.IsTrue(gate.Allow(light, 10.075f, 4), "after 60 ms one more");
            Assert.IsFalse(gate.Allow(light, 10.085f, 5), "but never five within a tenth of a second");
            Assert.IsTrue(gate.Allow(light, 10.300f, 0));
        }

        [Test]
        public void TheGateStopsAtFourteenVoicesAndSixtyEnemiesDoNotDrownTheMix()
        {
            BattleVoiceGate gate = new BattleVoiceGate(BattleSounds.FamilyKinds);
            Assert.IsFalse(gate.Allow(0, 1f, BattleVoiceGate.Total), "fourteen voices sound already");
            Assert.IsTrue(gate.Allow(0, 1f, BattleVoiceGate.Total - 1));
            Assert.IsFalse(gate.Allow(-1, 1f, 0));
            Assert.IsFalse(gate.Allow(BattleSounds.FamilyKinds, 1f, 0));

            // Sixty enemies are hit in the same second, a frame apart or in the same frame.
            gate.Clear();
            int started = 0;
            for (int i = 0; i < 60; i++)
                if (gate.Allow((int)FamilySound.Light, 5f + (i / 4) / 60f, 0)) started++;
            Assert.LessOrEqual(started, 42, "at most 4 in every tenth of a second");
            Assert.GreaterOrEqual(started, 8, "and the fight is still heard");

            // The clock starts again with a new scene: old entries do not block.
            Assert.IsTrue(gate.Allow((int)FamilySound.Light, 0.01f, 0));
        }
    }
}
