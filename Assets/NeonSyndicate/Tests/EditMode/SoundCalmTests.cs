using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The calm of the made sounds: what is gone stays gone, no steady tone goes on and on, and messages share one gate.</summary>
    public sealed class SoundCalmTests
    {
        [Test]
        public void EveryRowOfTheTableFitsARealSound()
        {
            List<MadeSound> all = SoundCatalogue.All();
            for (int i = 0; i < SoundCalmRules.Rows; i++)
            {
                SoundCalmRow row = SoundCalmRules.Row(i);
                Assert.That(row.Level, Is.InRange(0f, 1f), row.Start);
                Assert.AreEqual(row.Start, RecordedRules.Slug(row.Start));
                Assert.LessOrEqual(row.On, SoundCalmRules.MostTone, row.Start);
                Assert.AreEqual(row.On > 0f, row.Off > 0f, row.Start);
                string start = row.Start.EndsWith("_loop", StringComparison.Ordinal) && !row.Start.StartsWith("breach", StringComparison.Ordinal) && !row.Start.StartsWith("underheart", StringComparison.Ordinal) ? row.Start.Substring(0, row.Start.Length - 5) : row.Start;
                Assert.IsTrue(all.Exists(s => s.Slug.StartsWith(start, StringComparison.Ordinal)), "no sound for the row " + row.Start);
            }
        }

        [Test]
        public void WhatAnnoyedMostIsGone()
        {
            foreach (string name in new[] { "UIHover", "Veil whisper", "Underheart 04E Detail Murmur", "Town Horn1", "Town Horn2", "Place Room 0", "Place Rest 5", "Original 04C forge room tone", "Shardwood mineral canopy", "Oath Gallery stone resonance" })
                Assert.IsTrue(SoundCalmRules.Gone(name), name);
            foreach (string name in new[] { "UIClick", "Notify", "CityLoop", "Battle Light Ember 0", "Step 3" })
                Assert.IsFalse(SoundCalmRules.Gone(name), name);
        }

        [Test]
        public void MessagesShareOneGateAndNeverTalkOverSomebody()
        {
            Assert.IsTrue(SoundCalmRules.Message(100f, -99f, false));
            Assert.IsFalse(SoundCalmRules.Message(102.4f, 100f, false));
            Assert.IsTrue(SoundCalmRules.Message(102.5f, 100f, false));
            Assert.IsFalse(SoundCalmRules.Message(200f, 100f, true), "not during a spoken line");
            Assert.IsTrue(SoundCalmRules.IsMessage(SfxId.Notify));
            Assert.IsFalse(SoundCalmRules.IsMessage(SfxId.Explosion));
        }

        [Test]
        public void ASmallTextRingsRarelyAndNewsThatMatterRingSooner()
        {
            Assert.IsTrue(SoundCalmRules.Note(100f, -99f, false));
            Assert.IsFalse(SoundCalmRules.Note(111.9f, 100f, false), "ten texts in ten seconds are one sound");
            Assert.IsTrue(SoundCalmRules.Note(112f, 100f, false));
            Assert.IsFalse(SoundCalmRules.Note(200f, 100f, true), "not during a spoken line");
            Assert.IsTrue(SoundCalmRules.Message(103f, 100f, false), "a mission or land in danger does not wait that long");
            Assert.Greater(SoundCalmRules.NoteGap, 4f * SoundCalmRules.MessageGap);
        }

        [Test]
        public void ALoopThatBreathesIsSilentMostOfTheTime()
        {
            float[] tone = new float[2205];
            for (int i = 0; i < tone.Length; i++) tone[i] = Mathf.Sin(i * 0.2f);
            float[] b = SoundCalmRules.Breathe(tone, 22050, 3f, 9f);
            Assert.AreEqual(12 * 22050, b.Length);
            Assert.AreEqual(0f, b[0], 1e-4f);
            Assert.AreEqual(0f, b[b.Length - 1], 1e-6f);
            Assert.LessOrEqual(Longest(b, 22050), 3.05f);
            Assert.Greater(Longest(b, 22050), 1.5f);
        }

        /// <summary>
        /// Every loop of the game, as it is played while there is no recording: when it is a steady tone, nobody hears it for more
        /// than a few seconds. Engines, horns, his own beams and the charge of his arm are left out: they last as long as somebody holds them.
        /// </summary>
        [Test]
        public void NoSteadyToneGoesOnAndOn()
        {
            foreach (MadeSound s in SoundCatalogue.All())
            {
                if (!s.Loop || Held(s.Name)) continue;
                string name = SoundCalmRules.Breathes(s.Name + " loop") ? s.Name + " loop" : s.Name;
                if (SoundCalmRules.Gone(name)) continue;
                float[] b = s.Make();
                float steady = Steadiness(b, s.Rate);
                if (steady < 0.5f) continue;
                Assert.IsTrue(SoundCalmRules.Breathes(name), s.Name + " is a steady tone (" + steady.ToString("0.00") + ") and plays on and on");
                Assert.LessOrEqual(Longest(SoundCalmRules.Shape(name, b, s.Rate), s.Rate), SoundCalmRules.MostTone + 0.1f, s.Name);
            }
        }

        /// <summary>A single sound that is played in a loop with rests has a file of its own for it, so the list for the recordings names it.</summary>
        [Test]
        public void ARepeatedSingleSoundHasItsOwnFile()
        {
            List<MadeSound> all = SoundCatalogue.All();
            int found = 0;
            for (int i = 0; i < (int)SfxId.Count; i++)
            {
                string name = (SfxId)i + " loop";
                if (AudioSynth.IsLoop((SfxId)i) || !SoundCalmRules.Breathes(name)) continue;
                found++;
                Assert.IsTrue(all.Exists(s => s.Loop && s.Slug == RecordedRules.Slug(name)), name);
            }
            Assert.AreEqual(1, found, "the calling stone");
        }

        private static bool Held(string name)
        {
            return name.StartsWith("Engine", StringComparison.Ordinal) || name.StartsWith("Horn", StringComparison.Ordinal) || name == "TireScreech" || name.StartsWith("Hand BeamLoop", StringComparison.Ordinal)
                || name == "Crystal BeamLoop" || name == "Arm Charge" || name == "Fuse";
        }

        /// <summary>The longest time without a tenth of a second of near silence.</summary>
        private static float Longest(float[] b, int rate)
        {
            float peak = 0f;
            for (int i = 0; i < b.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(b[i]));
            int still = rate / 10, run = 0, quiet = still, best = 0;
            for (int i = 0; i < b.Length; i++)
            {
                quiet = Mathf.Abs(b[i]) < peak * 0.01f ? quiet + 1 : 0;
                if (quiet >= still) run = 0;
                else run++;
                if (run > best) best = run;
            }
            return best / (float)rate;
        }

        /// <summary>How much of a sound is a steady tone, 0 to 1: how well a tenth of a second fits a piece a little later.</summary>
        private static float Steadiness(float[] b, int rate)
        {
            int size = rate / 10, looks = 0;
            float sum = 0f;
            for (int at = 0; at + size * 3 < b.Length && looks < 24; at += Mathf.Max(size, b.Length / 24), looks++)
            {
                float best = 0f;
                for (int lag = size; lag < size + rate / 40; lag++)
                {
                    float ab = 0f, aa = 1e-9f, bb = 1e-9f;
                    for (int i = 0; i < size; i += 2)
                    {
                        float x = b[at + i], y = b[at + lag + i];
                        ab += x * y;
                        aa += x * x;
                        bb += y * y;
                    }
                    best = Mathf.Max(best, ab / Mathf.Sqrt(aa * bb));
                }
                sum += best;
            }
            return looks == 0 ? 0f : sum / looks;
        }

        [Test]
        public void TheEffectsSliderReachesASoundThatRunsAndGivesItBack()
        {
            // A siren at 0.6 of full, the slider at a half: it plays at 0.3.
            float own = SoundCalmRules.OwnLoudness(0.3f, 0.5f, 1f);
            Assert.AreEqual(0.6f, own, 0.001f);
            // The slider goes to nothing and comes back: the siren is as loud as before.
            float again = SoundCalmRules.OwnLoudness(0f, 0f, own);
            Assert.AreEqual(0.6f, again, 0.001f);
            // Its owner has switched it off in between: it stays off.
            Assert.AreEqual(0f, SoundCalmRules.OwnLoudness(0f, 0.5f, own), 0.001f);
        }
    }
}
