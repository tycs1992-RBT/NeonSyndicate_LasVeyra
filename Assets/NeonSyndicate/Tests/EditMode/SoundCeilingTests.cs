using System;
using NUnit.Framework;

namespace NeonSyndicate.Tests
{
    /// <summary>The soft ceiling over the whole mix: quiet stays as it is, loud never crackles, and the way back is slow.</summary>
    public sealed class SoundCeilingTests
    {
        private const int Rate = 48000, Channels = 2, Frames = 1024;

        private static float[] Tone(float loud, int block)
        {
            float[] d = new float[Frames * Channels];
            for (int f = 0; f < Frames; f++)
            {
                float v = loud * (float)Math.Sin(2.0 * Math.PI * 220.0 * (block * Frames + f) / Rate);
                d[f * 2] = v;
                d[f * 2 + 1] = v * 0.8f;
            }
            return d;
        }

        private static float Peak(float[] d)
        {
            float p = 0f;
            foreach (float v in d) p = Math.Max(p, Math.Abs(v));
            return p;
        }

        [Test]
        public void WhatIsQuietStaysExactlyAsItIs()
        {
            float[] d = Tone(0.8f, 0), was = (float[])d.Clone();
            Assert.AreEqual(1f, SoundCeilingRules.Run(d, Channels, Rate, 1f));
            CollectionAssert.AreEqual(was, d);
        }

        [Test]
        public void TheLoudestFightNeverReachesFullScale()
        {
            float share = 1f;
            for (int b = 0; b < 12; b++)
            {
                float[] d = Tone(b == 3 || b == 4 || b == 8 ? 3f : 0.5f, b);
                share = SoundCeilingRules.Run(d, Channels, Rate, share);
                Assert.Less(Peak(d), 1f, "block " + b);
                Assert.LessOrEqual(share, 1f);
                if (b == 4) Assert.AreEqual(SoundCeilingRules.Top / 3f, share, 0.01f, "the whole mix is held back, not cut off");
            }
        }

        [Test]
        public void TheWayBackIsSlowAndComplete()
        {
            float share = SoundCeilingRules.Run(Tone(3f, 0), Channels, Rate, 1f), before = share;
            Assert.Less(share, 0.32f);
            int blocks = Rate * 3 / Frames;
            for (int b = 1; b <= blocks; b++)
            {
                share = SoundCeilingRules.Run(Tone(0.3f, b), Channels, Rate, share);
                Assert.GreaterOrEqual(share, before, "it only comes back");
                Assert.Less(share - before, 0.06f, "and never with a jump");
                before = share;
            }
            Assert.Greater(share, 0.99f, "after three seconds everything is as loud as before");
        }

        [Test]
        public void TurningDownDoesNotClick()
        {
            // A blow in the very first sample: the mix still goes down in small steps.
            float[] d = new float[Frames * Channels];
            for (int i = 0; i < d.Length; i++) d[i] = 0.5f;
            d[0] = 4f;
            SoundCeilingRules.Run(d, Channels, Rate, 1f);
            Assert.Less(d[0], 1f);
            for (int f = 2; f < Frames; f++) Assert.Less(Math.Abs(d[f * 2] - d[f * 2 - 2]), 0.012f, "step " + f);
        }

        [Test]
        public void BrokenNumbersBecomeSilence()
        {
            float[] d = { float.NaN, 0.2f, float.PositiveInfinity, -0.2f };
            Assert.AreEqual(1f, SoundCeilingRules.Run(d, Channels, Rate, 1f));
            CollectionAssert.AreEqual(new[] { 0f, 0.2f, 0f, -0.2f }, d);
            Assert.AreEqual(0.7f, SoundCeilingRules.Run(null, Channels, Rate, 0.7f));
        }
    }
}
