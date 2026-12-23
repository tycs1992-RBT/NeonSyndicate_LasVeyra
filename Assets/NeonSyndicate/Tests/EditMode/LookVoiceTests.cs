using System;
using System.Collections.Generic;
using System.Diagnostics;
using NUnit.Framework;

namespace NeonSyndicate.Tests
{
    /// <summary>The murmured voices: syllables, lengths, who sounds how, and what the finished sound measures.</summary>
    public sealed class LookVoiceTests
    {
        private const string Home = "I'm coming home, Luma. Whatever this city wants from me, it can wait until morning.";
        private static readonly string[] Lines =
        {
            Home, "Dad!", "No.", "Hmm...", "You saw her? Where did they take her?", "Run! They are right behind you!", "YOU HAVE SEEN THE DOOR. NOW OPEN IT.",
            "Unit 9, this is dispatch at 22:45. Do you copy?", "Well... I did not expect that, Dr. Abara; not today, not here.", "<color=#ff0000>Red</color> means stop."
        };
        private static readonly string[] People =
        {
            "Malik", "Luma", "Nessa Vale", "Dante Rook", "Jax Calder", "Ion Solane", "Iris Moon", "Tamsin Reyes", "Corin Pell", "Officer Valez", "Mara Solane", "June Pyre",
            "Corin Pell (radio)", "Mara Solane (phone)", "Recorded voice", "Shard Warden", "Third Eye", "Mirror Wraith Queen", "Old Man Coyle", "Market seller", "Child", "Bram Achterberg"
        };

        private static float[] Speak(string who, string line, float shown = 7f)
        {
            VoiceSynth s = new VoiceSynth();
            s.Render(VoiceCast.Of(who), line, shown);
            return s.Copy();
        }

        // ------------------------------------------------------------------ text

        [Test]
        public void CountsSyllables()
        {
            string[] words =
            {
                "home:1", "Luma:2", "Malik:2", "Solane:2", "stone:1", "moved:1", "hunted:2", "houses:2", "people:2", "tables:2", "going:2", "trying:2", "radio:3", "idea:3", "lion:2",
                "movement:2", "every:2", "something:2", "Meridian:4", "question:2", "crystal:2", "don't:1", "didn't:2", "you're:1", "syndicate:3", "remember:3", "yesterday:3", "queen:1", "quiet:2"
            };
            foreach (string w in words)
            {
                string[] a = w.Split(':');
                Assert.AreEqual(int.Parse(a[1]), VoiceRules.Count(a[0]), a[0]);
            }
            Assert.AreEqual(22, VoiceRules.Count(Home));
            Assert.AreEqual(0, VoiceRules.Count(""));
            Assert.AreEqual(0, VoiceRules.Count("... !"));
            Assert.AreEqual(4, VoiceRules.Count("<color=#ff0000>Red</color> means stop now"), "colour tags are not spoken");
        }

        [Test]
        public void CommasStopsAndQuestionsMakePauses()
        {
            List<VoiceSyllable> s = new List<VoiceSyllable>();
            VoiceRules.Read("Go, now. Stay! Why? Well... Dr. Vale", s);
            VoicePause[] want = { VoicePause.Comma, VoicePause.Stop, VoicePause.Exclaim, VoicePause.Question, VoicePause.Trail };
            for (int i = 0; i < want.Length; i++) Assert.AreEqual(want[i], s[i].After, "syllable " + i);
            Assert.AreEqual(VoicePause.None, s[5].After, "the dot in Dr. is no full stop");
            Assert.AreEqual(VoicePause.Stop, s[s.Count - 1].After, "every line ends");
            Assert.Greater(VoiceRules.Silence(VoicePause.Stop), VoiceRules.Silence(VoicePause.Comma));
        }

        [Test]
        public void LongWordsCarryMoreWeightThanSmallOnes()
        {
            Assert.Greater(Top("yesterday"), Top("home"));
            Assert.Greater(Top("home"), Top("the"));
            VoiceSyllable s = new VoiceSyllable { From = VoiceVowel.A, To = VoiceVowel.A, Stress = 0.2f }, t = s;
            t.Stress = 1f;
            Assert.Greater(VoiceRules.Vowel(t), VoiceRules.Vowel(s) * 1.3f);
        }

        private static float Top(string word)
        {
            List<VoiceSyllable> s = new List<VoiceSyllable>();
            VoiceRules.Read(word, s);
            float top = 0f;
            foreach (VoiceSyllable x in s) top = Math.Max(top, x.Stress);
            return top;
        }

        // ------------------------------------------------------------------ length

        [Test]
        public void NeverLongerThanTheLineStands()
        {
            VoiceSynth s = new VoiceSynth();
            string saga = Home + " " + Home + " " + Home;
            foreach (string who in new[] { "Malik", "Luma", "Corin Pell (radio)", "Shard Warden" })
            {
                foreach (float shown in new[] { 0.2f, 0.6f, 1f, 2f, 2.5f, 3.5f, 5f, 7f, 14f })
                {
                    s.Render(VoiceCast.Of(who), saga, shown);
                    Assert.LessOrEqual(s.Seconds, Math.Max(0f, shown - VoiceRules.Spare) + 0.001f, who + " in " + shown);
                    Assert.LessOrEqual(s.Seconds, VoiceRules.LongSpeech + VoiceRules.FadeSeconds + 0.001f, who + " in " + shown);
                    if (shown >= 1f) Assert.Greater(s.Seconds, shown < 7f ? shown * 0.6f : 5.5f, who + " uses its time in " + shown);
                }
            }
            Assert.AreEqual(0, s.Render(VoiceCast.Of("Malik"), Home, 0.3f), "no time, no blip");
            Assert.AreEqual(0, s.Render(VoiceCast.Of("Malik"), "...", 3f), "nothing to say");
            Assert.Less(Speak("Malik", "No.").Length, VoiceSynth.Rate, "a short word stays short");
        }

        [Test]
        public void ALongSpeechFadesSoftly()
        {
            float[] b = Speak("Malik", Home + " " + Home + " " + Home, 14f);
            double middle = Rms(b, 2f, 5f), late = Rms(b, 6.45f, 6.85f);
            Assert.Greater(b.Length, 6 * VoiceSynth.Rate);
            Assert.Less(late, middle * 0.45, "nearly gone at the end");
        }

        // ------------------------------------------------------------------ the same and different

        [Test]
        public void TheSameLineSoundsTheSame()
        {
            VoiceSynth used = new VoiceSynth();
            used.Render(VoiceCast.Of("Shard Warden"), Lines[4], 6f);
            foreach (string who in new[] { "Malik", "Corin Pell (radio)", "Shard Warden", "Market seller" })
            {
                used.Render(VoiceCast.Of(who), Home, 6f);
                CollectionAssert.AreEqual(Speak(who, Home, 6f), used.Copy(), who);
            }
        }

        [Test]
        public void PeopleSoundDifferent()
        {
            for (int i = 0; i < People.Length; i++)
            {
                for (int j = i + 1; j < People.Length; j++)
                {
                    VoiceProfile a = VoiceCast.Of(People[i]), b = VoiceCast.Of(People[j]);
                    Assert.IsFalse(a.Equals(b), People[i] + " and " + People[j]);
                }
            }
            CollectionAssert.AreNotEqual(Speak("Malik", Home), Speak("Dante Rook", Home));
            VoiceBody one = new VoiceBody { Known = true, Size = 1f, Seed = 5 }, two = one;
            two.Seed = 6;
            Assert.AreNotEqual(VoiceCast.Of("Guest", one).Pitch, VoiceCast.Of("Guest", two).Pitch, "two guests");
        }

        // ------------------------------------------------------------------ what the sound measures

        [Test]
        public void EverySoundIsClean()
        {
            VoiceSynth s = new VoiceSynth();
            foreach (string who in People)
            {
                foreach (string line in Lines)
                {
                    int n = s.Render(VoiceCast.Of(who), line, 6f);
                    string at = who + ": " + line;
                    Assert.Greater(n, 1500, at);
                    double sum = 0.0, dc = 0.0, peak = 0.0;
                    bool broken = false;
                    for (int i = 0; i < n; i++)
                    {
                        float x = s.Samples[i];
                        broken |= float.IsNaN(x) || float.IsInfinity(x);
                        sum += x * (double)x;
                        dc += x;
                        peak = Math.Max(peak, Math.Abs(x));
                    }
                    Assert.IsFalse(broken, at);
                    Assert.Less(peak, 0.95, at);
                    Assert.Greater(peak, 0.15, at);
                    Assert.That(Math.Sqrt(sum / n), Is.InRange(0.045, 0.16), at);
                    Assert.Less(Math.Abs(dc / n), 0.002, at);
                    Assert.Less(Math.Abs(s.Samples[0]) + Math.Abs(s.Samples[n - 1]), 0.01, "starts and ends in silence: " + at);
                }
            }
        }

        [Test]
        public void AChildSpeaksHigherThanAWomanAndAMan()
        {
            float child = Pitch(Speak("Luma", Home)), woman = Pitch(Speak("Nessa Vale", Home)), man = Pitch(Speak("Malik", Home));
            Assert.That(child, Is.InRange(210f, 330f));
            Assert.That(woman, Is.InRange(150f, 230f));
            Assert.That(man, Is.InRange(80f, 125f));
            VoiceBody kid = new VoiceBody { Known = true, Child = true, Size = 0.7f }, big = new VoiceBody { Known = true, Size = 1.2f };
            Assert.Greater(VoiceCast.Of("Somebody", kid).Pitch, VoiceCast.Of("Somebody", big).Pitch * 1.5f);
        }

        [Test]
        public void AQuestionRisesAndAStatementFalls()
        {
            foreach (string who in new[] { "Malik", "Nessa Vale", "Luma" })
            {
                float middle = VoiceCast.Of(who).Pitch, ask = LastPitch(who, "Will you be home?"), say = LastPitch(who, "You will be home.");
                Assert.Greater(ask, middle * 1.08f, who + " asks");
                Assert.Less(say, middle * 0.95f, who + " states");
            }
        }

        [Test]
        public void AnExclamationIsLouderAndFaster()
        {
            float[] calm = Speak("Malik", "They are coming over the bridge now."), loud = Speak("Malik", "They are coming over the bridge now!");
            Assert.Less(loud.Length, calm.Length);
            Assert.Greater(Rms(loud, 0f, 9f), Rms(calm, 0f, 9f) * 1.05);
        }

        [Test]
        public void ARadioIsNarrow()
        {
            foreach (string who in new[] { "Corin Pell (radio)", "Police Scanner", "Mara Solane (phone)" })
            {
                float[] b = Speak(who, Home);
                double all = Band(b, 60, 10000), low = Band(b, 60, 300), high = Band(b, 3400, 10000);
                Assert.Less(low / all, 0.01, who + " has no bass");
                Assert.Less(high / all, 0.02, who + " has no treble");
            }
            float[] plain = Speak("Corin Pell", Home);
            Assert.Greater(Band(plain, 60, 300) / Band(plain, 60, 10000), 0.1, "a man in the room has");
        }

        [Test]
        public void ItIsQuickToMake()
        {
            VoiceSynth s = new VoiceSynth();
            s.Render(VoiceCast.Of("Shard Warden"), Home, 4.2f);
            double best = 1e9;
            for (int i = 0; i < 5; i++)
            {
                Stopwatch w = Stopwatch.StartNew();
                s.Render(VoiceCast.Of("Shard Warden"), Home + Home, 4.2f);
                best = Math.Min(best, w.Elapsed.TotalMilliseconds);
            }
            Assert.Less(best, 150.0);
            s.Stop = true;
            Assert.AreEqual(0, s.Render(VoiceCast.Of("Malik"), Home, 5f), "a skipped line is given up");
        }

        // ------------------------------------------------------------------ who

        [Test]
        public void NamesTellHowAVoiceComes()
        {
            Assert.AreEqual(VoiceWay.Radio, VoiceCast.Of("Ion Solane (radio)").Way);
            Assert.AreEqual(VoiceWay.Phone, VoiceCast.Of("Mara (phone)").Way);
            Assert.AreEqual(VoiceCast.Of("Mara Solane").Pitch, VoiceCast.Of("Mara (phone)").Pitch, "the same Mara");
            Assert.AreEqual(VoiceWay.Phone, VoiceCast.Of("Jax Calder", new VoiceBody(), true).Way, "a call from the phone page");
            Assert.AreEqual(VoiceWay.Radio, VoiceCast.Of("Police Scanner").Way);
            Assert.AreEqual(VoiceWay.Record, VoiceCast.Of("Workshop Log").Way);
            Assert.AreEqual(VoiceWay.Eerie, VoiceCast.Of("Shard Warden").Way);
            Assert.AreEqual(VoiceWay.Eerie, VoiceCast.Of("A Hollow").Way);
            Assert.AreEqual(VoiceWay.Eerie, VoiceCast.Of("Stranger", new VoiceBody { Known = true, Creature = true }).Way);
            Assert.AreEqual(VoiceWay.Plain, VoiceCast.Of("DJ Hollow").Way, "a man with a stage name");
            Assert.AreEqual(VoiceWay.Plain, VoiceCast.Of("Roman Oldfield").Way);
            Assert.Less(VoiceCast.Of("Harlan's letter").Gain, 0.9f, "Malik reads to himself");
            Assert.AreEqual(VoiceCast.Of("Malik").Pitch, VoiceCast.Of("Harlan's letter").Pitch);
            Assert.IsTrue(VoiceCast.Remote("Ion Solane (radio)") && !VoiceCast.Remote("Ion Solane"));
        }

        [Test]
        public void StoryPeopleHaveTheirOwnVoice()
        {
            HashSet<string> seen = new HashSet<string>();
            for (int i = 0; i < 12; i++)
            {
                VoiceProfile v = VoiceCast.Of(People[i]);
                Assert.IsTrue(VoiceCast.Named(People[i]), People[i]);
                Assert.IsTrue(seen.Add(v.Pitch + "/" + v.Throat + "/" + v.Speed), People[i]);
            }
            Assert.IsFalse(VoiceCast.Named("Market seller"));
        }

        [Test]
        public void TheVoiceFitsTheBodyOnTheScreen()
        {
            VoiceBody man = new VoiceBody { Known = true, Size = 1f }, woman = new VoiceBody { Known = true, Size = 1f, Female = true };
            foreach (string who in new[] { "Petra Holm", "Kaz Umber", "Somebody new" })
            {
                Assert.That(VoiceCast.Of(who, man).Pitch, Is.InRange(80f, 150f), who + " as a man");
                Assert.That(VoiceCast.Of(who, woman).Pitch, Is.InRange(150f, 235f), who + " as a woman");
            }
            Assert.AreEqual(VoiceCast.Of("Petra Holm").Pitch, VoiceCast.Of("Petra Holm", woman).Pitch, "her own voice");
            Assert.AreEqual(VoiceCast.Of("Ion Solane").Pitch, VoiceCast.Of("Ion Solane", man).Pitch, "the boy keeps his");
            Assert.AreEqual(VoiceCast.Of("Luma").Pitch, VoiceCast.Of("Luma", new VoiceBody { Known = true, Female = true, Child = true, Size = 0.6f }).Pitch);
        }

        [Test]
        public void WithoutAPlayerNothingHappens()
        {
            VoicePlayer.ResetStatics();
            VoicePlayer.Line("Malik", Home, 5f);
            VoicePlayer.Quiet();
            Assert.AreEqual(1f, VoicePlayer.MusicShare);
            Assert.LessOrEqual(VoicePlayer.MostBytes + VoiceSynth.Most * 2 * sizeof(float), 12 * 1024 * 1024, "about 12 MB in all");
        }

        // ------------------------------------------------------------------ measuring

        private static double Rms(float[] b, float from, float to)
        {
            int a = (int)(from * VoiceSynth.Rate), e = Math.Min(b.Length, (int)(to * VoiceSynth.Rate));
            double s = 0.0;
            for (int i = a; i < e; i++) s += b[i] * (double)b[i];
            return Math.Sqrt(s / Math.Max(1, e - a));
        }

        // Energy between two frequencies: Goertzel in windows of 1024 samples.
        private static double Band(float[] b, double from, double to)
        {
            const int N = 1024;
            double sum = 0.0;
            double[] w = new double[N];
            for (int at = 0; at + N <= b.Length; at += N * 4)
            {
                for (int i = 0; i < N; i++) w[i] = b[at + i] * (0.5 - 0.5 * Math.Cos(2.0 * Math.PI * i / N));
                for (int k = (int)Math.Ceiling(from * N / VoiceSynth.Rate); k <= to * N / VoiceSynth.Rate && k < N / 2; k++)
                {
                    double c = 2.0 * Math.Cos(2.0 * Math.PI * k / N), p = 0.0, q = 0.0;
                    for (int i = 0; i < N; i++)
                    {
                        double x = w[i] + c * p - q;
                        q = p;
                        p = x;
                    }
                    sum += p * p + q * q - c * p * q;
                }
            }
            return sum;
        }

        // The middle of the pitches of all loud windows.
        private static float Pitch(float[] b)
        {
            List<float> all = Pitches(b);
            all.Sort();
            return all.Count == 0 ? 0f : all[all.Count / 2];
        }

        private static float LastPitch(string who, string line)
        {
            List<float> all = Pitches(Speak(who, line));
            float sum = 0f;
            for (int i = all.Count - 2; i < all.Count; i++) sum += all[i] / 2f;
            return sum;
        }

        private static List<float> Pitches(float[] b)
        {
            List<float> all = new List<float>();
            int w = VoiceSynth.Rate / 20, low = VoiceSynth.Rate / 420, high = VoiceSynth.Rate / 65;
            double loud = Rms(b, 0f, 60f);
            for (int at = 0; at + w + high < b.Length; at += w / 2)
            {
                double zero = 0.0, best = 0.0;
                int lag = 0;
                for (int i = 0; i < w; i += 2) zero += b[at + i] * (double)b[at + i];
                if (Math.Sqrt(zero * 2.0 / w) < loud * 0.3) continue;
                for (int d = low; d < high; d++)
                {
                    double s = 0.0, e = 0.0;
                    for (int i = 0; i < w; i += 2) { s += b[at + i] * (double)b[at + i + d]; e += b[at + i + d] * (double)b[at + i + d]; }
                    double r = s / Math.Sqrt(zero * e + 1e-12) - 0.0003 * d;
                    if (r > best) { best = r; lag = d; }
                }
                if (best > 0.6) all.Add(VoiceSynth.Rate / (float)lag);
            }
            return all;
        }
    }
}
