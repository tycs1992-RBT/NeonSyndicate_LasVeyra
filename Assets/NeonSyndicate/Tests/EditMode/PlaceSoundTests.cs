using System.Collections.Generic;
using NUnit.Framework;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The sounds of the hidden places, the world objects, the guardians and the Reliquary, as plain numbers: no clip is
    /// silent or clipped, no loop jumps at its seam, every kind and family has a sound, nothing is louder than the
    /// battle sounds may be, the pull carries, the rise blooms on its third second, and the twelve tones never clash.
    /// </summary>
    public class PlaceSoundTests
    {
        private static Dictionary<int, float[]> _made;

        private static float[] Clip(PlaceClip c, int index)
        {
            if (_made == null) _made = new Dictionary<int, float[]>();
            int key = (int)c * 4096 + index;
            float[] b;
            if (!_made.TryGetValue(key, out b))
            {
                b = PlaceSynth.Make(c, index);
                _made[key] = b;
            }
            return b;
        }

        [OneTimeTearDown]
        public void Forget() { _made = null; }

        /// <summary>The start, in seconds, of the loudest tenth of a second.</summary>
        private static float TopAt(float[] b)
        {
            int window = PlaceSynth.Rate / 10, at = 0;
            double sum = 0.0, best = 0.0;
            for (int i = 0; i < b.Length; i++)
            {
                sum += b[i] * (double)b[i];
                if (i >= window) sum -= b[i - window] * (double)b[i - window];
                if (sum > best) { best = sum; at = i - window + 1; }
            }
            return (at < 0 ? 0 : at) / (float)PlaceSynth.Rate;
        }

        /// <summary>The indices tested for a clip: all of them, but for the chord a spread of sets of Artifacts.</summary>
        private static int[] Indices(PlaceClip c)
        {
            if (c == PlaceClip.RelicChord) return new int[] { 1, 4, 0x800, 0x005, 0x0A2, 0x3C0, 0x555, 0xAAA, 0x7FF, 0xFFF };
            int[] all = new int[PlaceSynth.Indices(c)];
            for (int i = 0; i < all.Length; i++) all[i] = i;
            return all;
        }

        [Test]
        public void NoClipIsSilentClippedOrJumpsAtItsSeam()
        {
            int count = 0;
            for (PlaceClip c = PlaceClip.Pull; c < PlaceClip.Count; c++)
                foreach (int i in Indices(c))
                {
                    float[] b = Clip(c, i);
                    string name = c + " " + i;
                    Assert.Greater(b.Length, PlaceSynth.Rate / 5, name + " is too short");
                    Assert.AreEqual(PlaceSynth.Seconds(c, i), b.Length / (float)PlaceSynth.Rate, 0.01f, name + " is not as long as Seconds says");
                    for (int n = 0; n < b.Length; n++)
                        if (float.IsNaN(b[n]) || float.IsInfinity(b[n])) Assert.Fail(name + " holds a number that is none at sample " + n);
                    Assert.Greater(PlaceSynth.Rms(b), -60f, name + " is silent");
                    Assert.LessOrEqual(PlaceSynth.Peak(b), 0.98f, name + " is clipped");
                    if (PlaceSynth.IsLoop(c))
                    {
                        Assert.GreaterOrEqual(b.Length / (float)PlaceSynth.Rate, 14f, name + " is a loop under 14 seconds");
                        Assert.LessOrEqual(PlaceSynth.SeamJump(b), 0.2f, name + " jumps at its seam");
                        // The step over the seam is no larger than the largest step inside: the seam is not heard as a click.
                        Assert.LessOrEqual(PlaceSynth.SeamJump(b), PlaceSynth.LargestStep(b) + 0.0001f, name + " has its largest step at the seam");
                    }
                    else
                    {
                        Assert.LessOrEqual(System.Math.Abs(b[0]), 0.02f, name + " does not start at zero");
                        Assert.LessOrEqual(System.Math.Abs(b[b.Length - 1]), 0.02f, name + " does not end at zero");
                    }
                    count++;
                }
            Assert.GreaterOrEqual(count, 180);
        }

        [Test]
        public void EveryKindAndFamilyHasASound()
        {
            Assert.AreEqual(25, PlaceSynth.Kinds);
            Assert.AreEqual(PlaceSynth.Kinds, System.Enum.GetValues(typeof(ObjKind)).Length, "a kind of object was added: give it a matter and a size");
            for (int k = 0; k < PlaceSynth.Kinds; k++)
            {
                int m = PlaceSynth.Matter(k);
                Assert.IsTrue(m >= 0 && m < PlaceSynth.Matters, "kind " + k + " has no matter");
                Assert.Greater(PlaceSynth.Rms(Clip(PlaceClip.Matter, m)), -60f);
                Assert.IsTrue(PlaceSynth.KindSize(k) >= 0.75f && PlaceSynth.KindSize(k) <= 1.3f, "kind " + k + " has a wild pitch");
            }
            for (int f = 0; f < PlaceSynth.Families; f++)
                for (PlaceClip c = PlaceClip.ObjOpen; c < PlaceClip.Matter; c++)
                    Assert.Greater(PlaceSynth.Rms(Clip(c, f)), -60f, c + " of family " + f);
            for (int p = 0; p < PlaceSynth.Places; p++)
            {
                Assert.IsTrue(PlaceSynth.PlaceFamily(p) >= 0 && PlaceSynth.PlaceFamily(p) < PlaceSynth.Families);
                for (PlaceClip c = PlaceClip.Pull; c < PlaceClip.ObjOpen; c++) Assert.Greater(PlaceSynth.Rms(Clip(c, p)), -60f, c + " of place " + p);
            }
        }

        [Test]
        public void TheFamiliesDifferInTheirObjectSounds()
        {
            for (PlaceClip c = PlaceClip.ObjOpen; c <= PlaceClip.ObjLink; c++)
                for (int a = 0; a < PlaceSynth.Families; a++)
                    for (int b = a + 1; b < PlaceSynth.Families; b++)
                    {
                        float[] x = Clip(c, a), y = Clip(c, b);
                        double diff = 0.0, sum = 0.0;
                        for (int i = 0; i < x.Length && i < y.Length; i++)
                        {
                            diff += (x[i] - y[i]) * (double)(x[i] - y[i]);
                            sum += x[i] * (double)x[i] + y[i] * (double)y[i];
                        }
                        // The refusal is one knock for all four (he learns it once); only the hint after it is the family's.
                        Assert.Greater(diff / (sum + 1e-12), c == PlaceClip.ObjRefuse ? 0.08 : 0.25, c + ": families " + a + " and " + b + " sound alike");
                    }
        }

        [Test]
        public void NothingIsLouderThanTheBattleSoundsMayBe()
        {
            // The loudest family battle sound stands at -20.5 dB for the ear with a peak of 0.92 (BattleSounds.FamilyLevel).
            for (PlaceClip c = PlaceClip.Pull; c < PlaceClip.Count; c++)
                foreach (int i in Indices(c))
                {
                    float[] b = Clip(c, i);
                    Assert.LessOrEqual(PlaceSynth.Loudness(b), PlaceSynth.LoudestDb + 0.1f, c + " " + i + " is too loud for the ear");
                    Assert.LessOrEqual(PlaceSynth.Peak(b), 0.92f, c + " " + i + " peaks too high");
                    if (!PlaceSynth.IsLoop(c)) Assert.LessOrEqual(PlaceSynth.PlainLoudness(b), PlaceSynth.LoudestDb + PlaceSynth.DeepRoom + 0.1f, c + " " + i + " is too heavy in the deep");
                    else Assert.LessOrEqual(PlaceSynth.Rms(b), -22.9f, c + " " + i + " is a bed louder than a bed may be");
                }
        }

        [Test]
        public void ThePullCarriesAndTheRestIsQuieter()
        {
            for (int p = 0; p < PlaceSynth.Places; p++)
            {
                float[] pull = Clip(PlaceClip.Pull, p);
                Assert.GreaterOrEqual(PlaceSynth.BandShare(pull, 80f, 400f), 0.5f, "the pull of place " + p + " has under half its power between 80 and 400 Hz");
                Assert.Less(PlaceSynth.Rms(Clip(PlaceClip.Rest, p)), PlaceSynth.Rms(pull) - 3f, "the rest of place " + p + " is not quieter than its pull");
            }
            Assert.GreaterOrEqual(PlaceSynth.PullGain(500f), 0.1f, "the pull is not heard at 500 m");
            Assert.AreEqual(0f, PlaceSynth.PullGain(PlaceSynth.PullReach), 0.0001f);
            for (float m = 0f; m < 600f; m += 5f)
            {
                if (m >= PlaceSynth.RoomStarts) Assert.LessOrEqual(PlaceSynth.PullGain(m + 5f), PlaceSynth.PullGain(m) + 0.0001f, "the pull grows with distance at " + m);
                Assert.LessOrEqual(PlaceSynth.RestGain(m), 0.6f);
                Assert.IsTrue(PlaceSynth.RoomGain(m) >= 0f && PlaceSynth.RoomGain(m) <= 1f);
            }
            Assert.AreEqual(1f, PlaceSynth.RoomGain(10f), 0.0001f);
            Assert.AreEqual(0f, PlaceSynth.RoomGain(PlaceSynth.RoomStarts), 0.0001f);
            for (float t = 0f; t < 300f; t += 0.7f) Assert.IsTrue(PlaceSynth.Gust(t) >= 0.5f && PlaceSynth.Gust(t) <= 1f);
        }

        [Test]
        public void TheRiseBloomsOnItsThirdSecondAndTheWindUpEndsOnTheStrike()
        {
            for (int p = 0; p < PlaceSynth.Places; p++)
            {
                float top = TopAt(Clip(PlaceClip.Rise, p));
                Assert.IsTrue(top >= PlaceSynth.RiseAt - 0.02f && top <= PlaceSynth.RiseAt + 0.15f, "the rise of place " + p + " is loudest at " + top + " s");
            }
            for (int f = 0; f < PlaceSynth.Families; f++)
            {
                float[] b = Clip(PlaceClip.WindUp, f);
                Assert.AreEqual(PlaceSynth.WindUpSeconds, b.Length / (float)PlaceSynth.Rate, 0.005f);
                Assert.GreaterOrEqual(TopAt(b), PlaceSynth.WindUpSeconds - 0.22f, "the wind up of family " + f + " is not loudest at its end");
                float open = TopAt(Clip(PlaceClip.ObjOpen, f));
                Assert.IsTrue(open >= 0.35f && open <= 0.75f, "the opening of family " + f + " pays off at " + open + " s, not near 0.6");
            }
        }

        [Test]
        public void TheTwelveTonesMakeNoHarshPair()
        {
            // The rule: two tones are harsh when they lie under two half tones apart, when their distance folded into
            // one octave is 1, 6 or 11 half tones, or when both lie at or under 196 Hz and under 5 half tones apart.
            // No pair of the twelve is harsh, so every subset of them sounds well.
            for (int a = 0; a < PlaceSynth.Relics; a++)
            {
                Assert.IsTrue(PlaceSynth.RelicFamily(a) >= 0 && PlaceSynth.RelicFamily(a) < PlaceSynth.Families);
                for (int b = a + 1; b < PlaceSynth.Relics; b++)
                {
                    Assert.AreNotEqual(PlaceSynth.RelicHalfTone(a), PlaceSynth.RelicHalfTone(b), "Artifacts " + a + " and " + b + " have one tone");
                    Assert.IsFalse(PlaceSynth.Harsh(PlaceSynth.RelicHalfTone(a), PlaceSynth.RelicHalfTone(b)), "Artifacts " + a + " and " + b + " are harsh together");
                }
            }
            Assert.IsTrue(PlaceSynth.Harsh(0, 1));
            Assert.IsTrue(PlaceSynth.Harsh(0, 6));
            Assert.IsTrue(PlaceSynth.Harsh(4, 15));
            Assert.IsTrue(PlaceSynth.Harsh(0, 3));
            Assert.IsFalse(PlaceSynth.Harsh(0, 7));
            Assert.IsFalse(PlaceSynth.Harsh(12, 16));
            // More Artifacts make a fuller chord, never a louder one than a bed.
            Assert.Less(PlaceSynth.ChordDb(1), PlaceSynth.ChordDb(12));
            Assert.LessOrEqual(PlaceSynth.ChordDb(12), -25f);
        }

        [Test]
        public void TheClipsStayUnderTwentyFourMegabytes()
        {
            Assert.Less(PlaceSynth.WorstBytes(), 24L * 1024L * 1024L);
        }

        [Test]
        public void SmallPitchDifferencesStaySmall()
        {
            bool differs = false;
            for (int i = 0; i < 200; i++)
            {
                float v = PlaceSynth.Vary(i, 3);
                Assert.IsTrue(v >= 0.93f && v <= 1.07f);
                if (i > 0 && System.Math.Abs(v - PlaceSynth.Vary(i - 1, 3)) > 0.005f) differs = true;
            }
            Assert.IsTrue(differs);
            Assert.AreEqual(1f, PlaceSynth.WheelPitch(0), 0.0001f);
            Assert.AreEqual(2f, PlaceSynth.WheelPitch(5), 0.0001f);
            Assert.AreEqual(PlaceSynth.WheelPitch(5), PlaceSynth.WheelPitch(9), 0.0001f);
        }
    }
}
