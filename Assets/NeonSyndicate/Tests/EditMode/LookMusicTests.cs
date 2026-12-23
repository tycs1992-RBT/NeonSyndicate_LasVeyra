using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The music on foot: the written pieces, when which one plays, how the layers move, and the sound itself by numbers.</summary>
    public class LookMusicTests
    {
        private static IEnumerable<FootScore> Scores()
        {
            for (int i = 0; i < LookMusicBook.Count; i++) yield return LookMusicBook.Of((FootMood)i);
        }

        // ------------------------------------------------------------------ the written music

        [Test]
        public void SevenPiecesOfTwoToFourMinutesEachInItsOwnKeyOrTempo()
        {
            Assert.AreEqual(Enum.GetValues(typeof(FootMood)).Length, LookMusicBook.Count);
            HashSet<string> names = new HashSet<string>(), feet = new HashSet<string>();
            foreach (FootScore s in Scores())
            {
                Assert.AreEqual(s, LookMusicBook.Of(s.Mood), "the table stands in the order of the moods");
                Assert.AreEqual(FootScore.Bars, s.Chords.Length, s.Name);
                Assert.That(s.Seconds, Is.InRange(120f, 240f), s.Name);
                Assert.IsTrue(names.Add(s.Name));
                Assert.IsTrue(feet.Add(s.Key + "/" + s.Bpm + "/" + s.Beats), s.Name + " has the same key and tempo as another piece");
                FootMood m;
                Assert.IsTrue(LookMusicBook.TryFind(s.Word, out m) && m == s.Mood);
            }
            FootMood none;
            Assert.IsFalse(LookMusicBook.TryFind("disco", out none));
        }

        [Test]
        public void EveryHeldMelodyNoteSitsWellOnItsChord()
        {
            foreach (FootScore s in Scores())
                for (int half = 0; half < 2; half++)
                {
                    ScoreNote[] m = half == 0 ? s.MelodyA : s.MelodyB;
                    Assert.Greater(m.Length, 10, s.Name);
                    float end = 0f;
                    foreach (ScoreNote n in m)
                    {
                        Assert.GreaterOrEqual(n.Beat, end - 0.001f, s.Name + ": one voice, one note at a time, beat " + n.Beat);
                        end = n.Beat + n.Length;
                        Assert.LessOrEqual(end, s.Beats * 8 + 0.001f, s.Name);
                        Assert.That(n.Pitch, Is.InRange(-7, 16), s.Name + " stays in reach of a voice");
                        if (n.Length < 1.5f) continue;
                        ScoreChord c = s.Chords[half * 8 + (int)(n.Beat / s.Beats)];
                        if (c.Has(n.Pitch)) continue;
                        // A held note outside the chord may only be a soft colour: never a half step beside a chord note.
                        Assert.IsFalse(c.Has(n.Pitch - 1) || c.Has(n.Pitch + 1), s.Name + " half " + half + " beat " + n.Beat + " rubs against " + c.Text);
                    }
                }
        }

        [Test]
        public void ChordsMoveInSmallSteps()
        {
            foreach (FootScore s in Scores())
            {
                int[][] v = LookMusicRules.Voices(s, 48, 63);
                float sum = 0f;
                for (int b = 0; b < v.Length; b++)
                {
                    Assert.AreEqual(4, v[b].Length);
                    for (int k = 0; k < 4; k++)
                    {
                        Assert.IsTrue(s.Chords[b].Has(v[b][k] - s.Key % 12), s.Name + " bar " + b);
                        Assert.That(v[b][k], Is.InRange(48, 68), s.Name);
                        if (k > 0) Assert.Greater(v[b][k], v[b][k - 1]);
                        if (b > 0) sum += Mathf.Abs(v[b][k] - v[b - 1][k]);
                    }
                    Assert.That(LookMusicRules.Bass(s.Chords[b], s.Key), Is.InRange(31, 43));
                }
                Assert.Less(sum / (15f * 4f), 3f, s.Name + ": the voices jump");
            }
        }

        // ------------------------------------------------------------------ when what plays

        [Test]
        public void EveryPlaceAndHourHasItsPiece()
        {
            Assert.AreEqual(FootMood.CityDay, LookMusicRules.MoodFor(false, false, false, false, false, 0f));
            Assert.AreEqual(FootMood.CityDay, LookMusicRules.MoodFor(false, false, false, false, true, 0f), "the Strip by day is the city");
            Assert.AreEqual(FootMood.CityNight, LookMusicRules.MoodFor(false, false, false, false, false, 1f));
            Assert.AreEqual(FootMood.StripNight, LookMusicRules.MoodFor(false, false, false, false, true, 1f));
            Assert.AreEqual(FootMood.Wilds, LookMusicRules.MoodFor(false, false, false, true, false, 1f));
            Assert.AreEqual(FootMood.Frostline, LookMusicRules.MoodFor(false, false, true, true, false, 0f));
            Assert.AreEqual(FootMood.Home, LookMusicRules.MoodFor(false, true, false, true, false, 0f));
            Assert.AreEqual(FootMood.Veil, LookMusicRules.MoodFor(true, true, true, true, true, 1f));
        }

        [Test]
        public void ItLeavesTheWordToEveryOtherMusic()
        {
            Assert.AreEqual(FootQuiet.None, LookMusicRules.Quiet(true, 0.5f, false, false, false, false));
            Assert.AreEqual(FootQuiet.NotPlaying, LookMusicRules.Quiet(false, 0.5f, false, false, false, false));
            Assert.AreEqual(FootQuiet.MusicOff, LookMusicRules.Quiet(true, 0f, false, false, false, false));
            Assert.AreEqual(FootQuiet.Vehicle, LookMusicRules.Quiet(true, 0.5f, true, false, false, false));
            Assert.AreEqual(FootQuiet.Underground, LookMusicRules.Quiet(true, 0.5f, false, true, false, false));
            Assert.AreEqual(FootQuiet.OtherMusic, LookMusicRules.Quiet(true, 0.5f, false, false, true, false));
            Assert.AreEqual(FootQuiet.StreetMusic, LookMusicRules.Quiet(true, 0.5f, false, false, false, true));
            foreach (FootQuiet q in Enum.GetValues(typeof(FootQuiet))) Assert.IsNotEmpty(LookMusicRules.Words(q));
        }

        [Test]
        public void TheFightComesInWithinASecondAndLeavesSlowly()
        {
            float f = 0f, t = 0f;
            while (f < 0.99f) { f = LookMusicRules.Step(FootLayer.Fight, f, 1f, 0.02f); t += 0.02f; }
            Assert.LessOrEqual(t, 1f);
            t = 0f;
            while (f > 0.01f) { f = LookMusicRules.Step(FootLayer.Fight, f, 0f, 0.02f); t += 0.02f; }
            Assert.Greater(t, 4f);
            Assert.Greater(LookMusicRules.Level(FootLayer.Fight, 1f, 1f), LookMusicRules.Level(FootLayer.Calm, 1f, 1f) * 3f, "the calm layer steps back");
            Assert.AreEqual(0f, LookMusicRules.Level(FootLayer.Fight, 1f, 0f));
            Assert.AreEqual(0f, LookMusicRules.Level(FootLayer.Alert, 0f, 0f));
            Assert.Greater(LookMusicRules.Level(FootLayer.Alert, 1f, 0f), 0.4f);
            for (int a = 0; a <= 10; a++)
                for (int b = 0; b <= 10; b++)
                {
                    float sum = 0f;
                    for (int l = 0; l < 3; l++) sum += LookMusicRules.Level((FootLayer)l, a / 10f, b / 10f);
                    Assert.LessOrEqual(sum, 1.6f);
                }
        }

        [Test]
        public void TheClosingChordNeedsAFallenLastEnemy()
        {
            Assert.IsTrue(LookMusicRules.Closes(1, 0, true, 1f));
            Assert.IsFalse(LookMusicRules.Closes(1, 0, false, 1f), "he ran away");
            Assert.IsFalse(LookMusicRules.Closes(2, 1, true, 1f), "one is left");
            Assert.IsFalse(LookMusicRules.Closes(0, 0, true, 1f));
            Assert.IsFalse(LookMusicRules.Closes(1, 0, true, 0.1f), "the fight was never heard");
        }

        [Test]
        public void TheWorldHasTheWordBetweenTwoPieces()
        {
            float low = 999f, high = 0f;
            for (int i = 0; i < 40; i++)
            {
                float b = LookMusicRules.Breath(i);
                Assert.That(b, Is.InRange(LookMusicRules.BreathMin, LookMusicRules.BreathMax));
                low = Mathf.Min(low, b);
                high = Mathf.Max(high, b);
            }
            Assert.Less(low, 55f);
            Assert.Greater(high, 75f);
            float d = 1f;
            for (int i = 0; i < 15; i++) d = LookMusicRules.Duck(d, LookMusicRules.SpeechShare, 0.02f);
            Assert.AreEqual(LookMusicRules.SpeechShare, d, 0.001f, "down before the first word is out");
        }

        // ------------------------------------------------------------------ the sound by numbers

        /// <summary>What a rendered part measures.</summary>
        private struct Levels
        {
            public float Peak, Offset, Loud, First, Last, Second;
        }

        private static Levels Measure(FootMood mood, FootPart part, int seed)
        {
            FootRender r = new FootRender(mood, part, seed);
            float[] slice = new float[FootRender.Slice];
            Levels l = new Levels();
            double sum = 0, loudSum = 0, block = 0;
            long loudBlocks = 0;
            float low = 0f;
            int at = 0;
            while (!r.Finished)
            {
                r.Next(slice);
                for (int i = 0; i < slice.Length && at < r.Total; i++, at++)
                {
                    float v = slice[i];
                    if (at == 0) l.First = v;
                    if (at == 1) l.Second = v;
                    l.Last = v;
                    l.Peak = Mathf.Max(l.Peak, Mathf.Abs(v));
                    sum += v;
                    // Loudness as an ear hears it, roughly: the deep end counts less, quiet moments do not count.
                    low += (v - low) * 0.035f;
                    float h = v - low;
                    block += h * h;
                    if (at % 8820 != 8819) continue;
                    double p = block / 8820;
                    if (p > 1e-5) { loudSum += p; loudBlocks++; }
                    block = 0;
                }
            }
            Assert.Greater(loudBlocks, 0, mood + " " + part + " is silent");
            l.Offset = (float)(sum / at);
            l.Loud = (float)(10.0 * Math.Log10(loudSum / loudBlocks + 1e-12));
            return l;
        }

        [Test]
        public void TheCalmPiecesAreEquallyLoudAndNeverClip()
        {
            float low = 99f, high = -99f;
            string all = "";
            foreach (FootScore s in Scores())
            {
                Levels l = Measure(s.Mood, FootPart.Calm, 3);
                all += s.Name + " " + l.Loud.ToString("0.0") + " dB, peak " + l.Peak.ToString("0.00") + "; ";
                Assert.Less(l.Peak, 0.98f, s.Name);
                Assert.Less(Mathf.Abs(l.Offset), 0.002f, s.Name);
                Assert.Less(Mathf.Abs(l.First), 0.02f, s.Name + " starts from silence");
                Assert.Less(Mathf.Abs(l.Last), 0.001f, s.Name + " ends in silence");
                low = Mathf.Min(low, l.Loud);
                high = Mathf.Max(high, l.Loud);
            }
            Assert.Less(high - low, 3f, all);
        }

        [Test]
        public void TheLoopsHaveNoSeamAndMatchEachOther()
        {
            foreach (FootPart part in new[] { FootPart.Alert, FootPart.Fight })
            {
                float low = 99f, high = -99f;
                string all = part + ": ";
                foreach (FootScore s in Scores())
                {
                    Levels l = Measure(s.Mood, part, 3);
                    all += s.Name + " " + l.Loud.ToString("0.0") + " dB, peak " + l.Peak.ToString("0.00") + "; ";
                    Assert.Less(l.Peak, 0.98f, s.Name + " " + part);
                    Assert.Less(Mathf.Abs(l.Offset), 0.002f, s.Name + " " + part);
                    // The step over the seam is no bigger than a step inside the music.
                    Assert.Less(Mathf.Abs(l.First - l.Last), 0.06f + Mathf.Abs(l.Second - l.First) * 2f, s.Name + " " + part);
                    low = Mathf.Min(low, l.Loud);
                    high = Mathf.Max(high, l.Loud);
                }
                Assert.Less(high - low, 3f, all);
            }
        }

        [Test]
        public void ALoopGoesOnWithItsOwnBeginning()
        {
            FootRender r = new FootRender(FootMood.StripNight, FootPart.Alert, 5);
            float[] first = new float[FootRender.Slice], slice = new float[FootRender.Slice];
            r.Next(first);
            while (!r.Finished) r.Next(slice);
            int over = r.Done - r.Total;
            Assert.Greater(over, 100);
            float worst = 0f;
            for (int i = 0; i < over; i++) worst = Mathf.Max(worst, Mathf.Abs(slice[FootRender.Slice - over + i] - first[i]));
            Assert.Less(worst, 0.01f, "the samples after the end are the ones of the start");
        }

        [Test]
        public void AnotherSeedIsAnotherEvening()
        {
            FootScore s = LookMusicBook.Of(FootMood.CityNight);
            Assert.AreEqual(LookMusicPiece.Calm(s, 4).Count, LookMusicPiece.Calm(s, 4).Count, "the same seed is the same piece");
            int same = 0;
            for (int seed = 0; seed < 4; seed++)
            {
                int heard = 0, quiet = 0;
                for (int half = 0; half < 6; half++)
                {
                    if (LookMusicPiece.MelodyIn(seed, half) > 0) heard++; else quiet++;
                    if (seed > 0 && LookMusicPiece.MelodyIn(seed, half) == LookMusicPiece.MelodyIn(0, half)) same++;
                }
                Assert.GreaterOrEqual(heard, 4, "the melody comes");
                Assert.GreaterOrEqual(quiet, 1, "and it goes");
            }
            Assert.Less(same, 12);
        }

        [Test]
        public void TheClosingChordEndsInSilence()
        {
            foreach (FootScore s in Scores())
            {
                Levels l = Measure(s.Mood, FootPart.End, 1);
                Assert.Less(l.Peak, 0.98f);
                Assert.Greater(l.Peak, 0.1f, s.Name);
                Assert.Less(Mathf.Abs(l.Last), 0.001f);
            }
        }
    }
}
