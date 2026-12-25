using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The numbers of the fist moves' pictures and the hand sounds, checked as plain maths.</summary>
    public class HandFistFxTests
    {
        private static readonly WarFamily[] All = { WarFamily.Ember, WarFamily.Storm, WarFamily.Void, WarFamily.Glass };

        [Test]
        public void TheEndOfTheChainIsTwiceAsBig()
        {
            Assert.AreEqual(1f, HandFistRules.PunchScale(0.5f), 1e-4f);
            Assert.AreEqual(2f, HandFistRules.PunchScale(1f), 1e-4f);
            Assert.AreEqual(1f, HandFistRules.PunchScale(0.1f), 1e-4f);
            Assert.AreEqual(2f, HandFistRules.PunchScale(1.6f), 1e-4f);
        }

        [Test]
        public void HisOwnWavesAreNeverClosedRings()
        {
            Assert.Greater(HandFistRules.BurstScale(0.5f), 1.4f, "a light hit has to be seen from the camera behind him");
            Assert.Greater(HandFistRules.BurstScale(1f), HandFistRules.BurstScale(0.5f));
            foreach (WarFamily f in All)
            {
                int sides = f == WarFamily.Storm ? 26 : f == WarFamily.Void ? 16 : 20, open = 0;
                for (int k = 1; k <= sides; k++) if (HandFistRules.Gap(f, k)) open++;
                if (f == WarFamily.Glass) Assert.Greater(HandFistRules.BladeGap, 0.05f, "single blades with air between them");
                else Assert.GreaterOrEqual(open, 3, f + " closes its ring");
                Assert.Less(open, sides / 2, f + " is more hole than wave");
            }
        }

        [Test]
        public void TheCrystalOfAPoundIsLowWhereThePlayerLooks()
        {
            Vector3 view = new Vector3(0f, -0.4f, 1f);
            Assert.AreEqual(0.42f, HandFistRules.Sight(Vector3.forward, view), 1e-3f);
            Assert.AreEqual(1f, HandFistRules.Sight(Vector3.right, view), 1e-3f);
            Assert.AreEqual(1f, HandFistRules.Sight(Vector3.back, view), 1e-3f);
            Assert.AreEqual(1f, HandFistRules.Sight(Vector3.forward, Vector3.zero), 1e-3f, "no camera, no change");
            Assert.Greater(HandFistRules.Sight(new Vector3(1f, 0f, 1f), view), 0.6f);
        }

        [Test]
        public void ReducedEffectsHalveTheAmountButNeverToNothing()
        {
            Assert.AreEqual(10, HandFistRules.Count(10, false));
            Assert.AreEqual(5, HandFistRules.Count(10, true));
            Assert.AreEqual(2, HandFistRules.Count(3, true));
            Assert.AreEqual(1, HandFistRules.Count(1, true));
            Assert.AreEqual(1, HandFistRules.Count(0, true));
        }

        [Test]
        public void TheWaveRunsOutwardAndArrivesInAQuarterSecond()
        {
            Assert.AreEqual(0.4f, HandFistRules.Wave(0.4f, 5f, 0f), 1e-4f);
            Assert.AreEqual(5f, HandFistRules.Wave(0.4f, 5f, 1f), 1e-4f);
            float last = 0f;
            for (int i = 0; i <= 20; i++)
            {
                float r = HandFistRules.Wave(0.4f, 5f, i / 20f);
                Assert.GreaterOrEqual(r, last);
                last = r;
            }
            Assert.Greater(HandFistRules.Wave(0f, 8f, 0.5f), 4f, "fast at first");
            Assert.AreEqual(HandFistRules.WaveSeconds, HandFistRules.Reach(5f, 5f), 1e-4f);
            Assert.AreEqual(HandFistRules.WaveSeconds, HandFistRules.Reach(9f, 5f), 1e-4f);
            Assert.Less(HandFistRules.Reach(1.5f, 5f), HandFistRules.Reach(3.1f, 5f));
            Assert.AreEqual(0.25f, HandFistRules.WaveSeconds, 1e-4f);
        }

        [Test]
        public void CrystalStandsAsHighAsAManAndABreachGetsMore()
        {
            foreach (WarFamily f in All)
            {
                Assert.GreaterOrEqual(HandFistRules.Tall(f, 0f), 1.3f, f.ToString());
                Assert.LessOrEqual(HandFistRules.Tall(f, 1f), 2.4f, f.ToString());
                Assert.Greater(HandFistRules.Ring(f, 8f, false), HandFistRules.Ring(f, 5f, false), f.ToString());
                Assert.Less(HandFistRules.Ring(f, 5f, true), HandFistRules.Ring(f, 5f, false), f.ToString());
                Assert.LessOrEqual(HandFistRules.Ring(f, 8f, false) * 3 / 2 + 1, 48, "the ring and its inner ring fit the queue");
            }
            Assert.Greater(HandFistRules.Ring(WarFamily.Glass, 5f, false), HandFistRules.Ring(WarFamily.Void, 5f, false), "a crown of many blades against few slabs");
            Assert.AreEqual(1.6f, HandFistRules.Wide(true), 1e-4f);
            Assert.AreEqual(1f, HandFistRules.Wide(false), 1e-4f);
        }

        [Test]
        public void TheHitIsOneHardFrameThenAFastFall()
        {
            Assert.AreEqual(1f, HandFistRules.Fall(0f), 1e-4f);
            Assert.AreEqual(0f, HandFistRules.Fall(1f), 1e-4f);
            Assert.Less(HandFistRules.Fall(0.5f), 0.3f);
        }

        [Test]
        public void EveryFamilyHasADarkBodyBesideASaturatedLightAndNoWhite()
        {
            foreach (WarFamily f in All)
            {
                Color body = HandFistRules.Body(f), light = HandFistRules.Light(f), edge = HandFistRules.Edge(f);
                Assert.Less(Mathf.Max(body.r, Mathf.Max(body.g, body.b)), 0.25f, f + " body is dark");
                float high = Mathf.Max(light.r, Mathf.Max(light.g, light.b)), low = Mathf.Min(light.r, Mathf.Min(light.g, light.b));
                Assert.Greater((high - low) / high, 0.55f, f + " light is saturated");
                Assert.Less(Mathf.Min(edge.r, Mathf.Min(edge.g, edge.b)), 0.85f, f + " edge is never plain white");
            }
            for (int a = 0; a < All.Length; a++)
                for (int b = a + 1; b < All.Length; b++)
                {
                    Color x = HandFistRules.Light(All[a]), y = HandFistRules.Light(All[b]);
                    Assert.Greater(Mathf.Abs(x.r - y.r) + Mathf.Abs(x.g - y.g) + Mathf.Abs(x.b - y.b), 0.4f, All[a] + " against " + All[b]);
                }
        }

        [Test]
        public void NothingStandsUpRightBeforeTheCamera()
        {
            Assert.AreEqual(0f, HandFistRules.NearCamera(1f), 1e-4f);
            Assert.AreEqual(0.5f, HandFistRules.NearCamera(3f), 1e-4f);
            Assert.AreEqual(1f, HandFistRules.NearCamera(4f), 1e-4f);
        }

        [Test]
        public void TheLightKeepsItsHueWhenTheTableDoublesIt()
        {
            foreach (WarFamily f in All)
            {
                Color light = HandFistRules.Light(f), edge = HandFistRules.Edge(f);
                Assert.Less(Mathf.Min(light.r, Mathf.Min(light.g, light.b)) * 2f, 0.5f, f + " light");
                Assert.LessOrEqual(Mathf.Min(edge.r, Mathf.Min(edge.g, edge.b)) * 2f, 0.71f, f + " edge");
            }
        }

        [Test]
        public void RarityAddsARimFromRareAndARingFromLegendary()
        {
            Assert.IsFalse(HandFistRules.Rim(0));
            Assert.IsFalse(HandFistRules.Rim(1));
            Assert.IsTrue(HandFistRules.Rim(2));
            Assert.IsFalse(HandFistRules.ShardRing(3));
            Assert.IsTrue(HandFistRules.ShardRing(4));
            Assert.IsTrue(HandFistRules.ShardRing(5));
        }

        [Test]
        public void EveryHandSoundHasItsLengthNoClickAndItsLevel()
        {
            for (int k = 0; k < HandSounds.Kinds; k++)
                foreach (WarFamily f in All)
                {
                    HandSound s = (HandSound)k;
                    float[] b = HandSounds.Make(s, f);
                    string name = s + " " + f;
                    float want = HandSounds.Seconds(s);
                    if (s == HandSound.BeamLoop) want -= 0.12f;
                    Assert.AreEqual(want, b.Length / (float)AudioSynth.Rate, 0.01f, name + " length");
                    float peak = 0f;
                    for (int i = 0; i < b.Length; i++)
                    {
                        Assert.IsFalse(float.IsNaN(b[i]) || float.IsInfinity(b[i]), name + " sample " + i);
                        peak = Mathf.Max(peak, Mathf.Abs(b[i]));
                    }
                    Assert.LessOrEqual(peak, 0.921f, name + " peak");
                    Assert.Greater(peak, 0.05f, name + " is not silent");
                    if (s == HandSound.BeamLoop)
                    {
                        // A loop may not start at zero, but its seam must not jump.
                        Assert.Less(Mathf.Abs(b[0] - b[b.Length - 1]), 0.25f, name + " seam");
                        continue;
                    }
                    Assert.Less(Mathf.Abs(b[0]), 0.02f, name + " starts at zero");
                    Assert.Less(Mathf.Abs(b[b.Length - 1]), 0.02f, name + " ends at zero");
                    float loud = BattleSounds.Loudness(b);
                    Assert.LessOrEqual(loud, HandSounds.LevelOf(s) + 0.6f, name + " level");
                    Assert.GreaterOrEqual(loud, HandSounds.LevelOf(s) - 9f, name + " level (a peak limit may hold it a little lower)");
                }
        }

        [Test]
        public void TheFourFamiliesSoundDifferent()
        {
            HandSound[] some = { HandSound.Knuckle, HandSound.Pound, HandSound.ClapGreat, HandSound.Shock };
            foreach (HandSound s in some)
                for (int a = 0; a < All.Length; a++)
                    for (int b = a + 1; b < All.Length; b++)
                    {
                        float[] x = HandSounds.Make(s, All[a]), y = HandSounds.Make(s, All[b]);
                        double diff = 0.0, size = 0.0;
                        for (int i = 0; i < x.Length && i < y.Length; i++) { diff += (x[i] - y[i]) * (x[i] - y[i]); size += x[i] * x[i]; }
                        Assert.Greater(diff / (size + 1e-9), 0.2, s + ": " + All[a] + " against " + All[b]);
                    }
        }

        [Test]
        public void AHeavyHandSoundIsLongerThanALightOne()
        {
            Assert.Less(HandSounds.Seconds(HandSound.Knuckle), 0.2f);
            Assert.Greater(HandSounds.Seconds(HandSound.Fist), HandSounds.Seconds(HandSound.Knuckle));
            Assert.Greater(HandSounds.Seconds(HandSound.ClapGreat), HandSounds.Seconds(HandSound.ClapSmall) * 2f);
            Assert.Greater(HandSounds.Seconds(HandSound.Pound), 0.8f);
        }
    }
}
