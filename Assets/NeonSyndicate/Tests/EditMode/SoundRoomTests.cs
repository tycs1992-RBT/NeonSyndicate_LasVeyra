using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>A sound ends where it should end, many at once stay bearable, and a voice gets room.</summary>
    public sealed class SoundRoomTests
    {
        [Test]
        public void ASoundIsGoneAtItsEnd()
        {
            Assert.AreEqual(1f, SoundReachRules.Share(1f, 4f, 60f), 0.0001f);
            Assert.AreEqual(1f, SoundReachRules.Share(4f, 4f, 60f), 0.0001f);
            Assert.AreEqual(0.5f, SoundReachRules.Share(8f, 4f, 60f), 0.0001f);
            Assert.AreEqual(0.1f, SoundReachRules.Share(40f, 4f, 60f), 0.0001f, "until two thirds of its way it falls as before");
            Assert.AreEqual(0f, SoundReachRules.Share(60f, 4f, 60f));
            Assert.AreEqual(0f, SoundReachRules.Share(1360f, 4f, 60f), "a street battle a kilometre away is silent");
            float last = 1f;
            for (float d = 0f; d < 70f; d += 0.25f)
            {
                float s = SoundReachRules.Share(d, 4f, 60f);
                Assert.LessOrEqual(s, last + 0.0001f, "it never gets louder on the way, at " + d);
                Assert.Less(last - s, 0.12f, "and never jumps, at " + d);
                last = s;
            }
        }

        [Test]
        public void ASoundThatIsLoudAlmostToItsEndStillEndsSoftly()
        {
            Assert.AreEqual(1f, SoundReachRules.End(9f, 9f, 10f));
            Assert.AreEqual(0.5f, SoundReachRules.End(9.5f, 9f, 10f), 0.001f);
            Assert.AreEqual(0f, SoundReachRules.End(10f, 9f, 10f));
        }

        [Test]
        public void TheCurveOfALoopFollowsTheRule([Values(2f, 3f, 5f, 40f)] float near, [Values(17f, 45f, 260f)] float end)
        {
            if (near >= end) return;
            float[] p = SoundReachRules.Curve(near, end);
            Assert.AreEqual(0, p.Length % 2);
            Assert.LessOrEqual(p.Length / 2, 48, "a curve of few points");
            Assert.AreEqual(0f, p[0]);
            Assert.AreEqual(1f, p[p.Length - 2], 0.0001f);
            Assert.AreEqual(0f, p[p.Length - 1]);
            for (int i = 2; i < p.Length; i += 2)
            {
                Assert.Greater(p[i], p[i - 2], "the points go outwards");
                float middle = (p[i] + p[i - 2]) * 0.5f;
                Assert.AreEqual(SoundReachRules.Share(middle * end, near, end), (p[i + 1] + p[i - 1]) * 0.5f, 0.03f, "at " + middle);
            }
        }

        [Test]
        public void OneSoundAloneIsNeverTouched()
        {
            SoundCrowd crowd = new SoundCrowd();
            for (int i = 0; i < 20; i++) Assert.AreEqual(1f, crowd.Take("step", 0.9f, i * 1.5f), 0.0001f);
            Assert.AreEqual(1f, crowd.Take("step", 0f, 40f), "what nobody hears takes no room");
        }

        [Test]
        public void ABigFightStaysAboutAsLoudAsAFewBlows()
        {
            float small = Fight(4), big = Fight(40);
            Assert.Greater(big, small);
            Assert.Less(big, small * 2.6f, "ten times as many sounds are only about twice as loud");
        }

        // The mean of what is heard in five seconds with so many sounds a second.
        private static float Fight(int perSecond)
        {
            SoundCrowd crowd = new SoundCrowd();
            float sum = 0f;
            for (int i = 0; i < perSecond * 5; i++)
            {
                float share = crowd.Take("blow_" + i % 7, 0.55f, (float)i / perSecond);
                Assert.GreaterOrEqual(share, SoundCrowd.Least);
                Assert.LessOrEqual(share, 1f);
                sum += 0.55f * 0.55f * share * share;
            }
            return sum / 5f;
        }

        [Test]
        public void TheSameSoundTwiceAtOnceIsOneSoundForTheEar()
        {
            SoundCrowd crowd = new SoundCrowd();
            Assert.AreEqual(1f, crowd.Take("ward", 0.3f, 10f));
            Assert.AreEqual(SoundCrowd.SameShare, crowd.Take("ward", 0.3f, 10.05f), 0.001f);
            Assert.AreEqual(1f, crowd.Take("ward", 0.3f, 10.4f), 0.001f);
            Assert.AreEqual(1f, crowd.Take("other", 0.3f, 10.41f), 0.001f);
        }

        [Test]
        public void HisHandsAndTheWarningStayOnTop()
        {
            SoundCrowd crowd = new SoundCrowd();
            for (int i = 0; i < 60; i++) crowd.Take("crash_" + i % 9, 0.9f, i * 0.02f);
            Assert.GreaterOrEqual(crowd.Take("hand_knuckle_ember", 0.6f, 1.2f), SoundCrowd.LeastThatMatters);
            Assert.GreaterOrEqual(crowd.Take("battle_tell_storm", 0.6f, 1.2f), SoundCrowd.LeastThatMatters);
            Assert.Less(crowd.Take("pet_leap", 0.6f, 1.2f), SoundCrowd.LeastThatMatters);
        }

        [Test]
        public void AClockThatStartsAnewForgetsTheCrowd()
        {
            SoundCrowd crowd = new SoundCrowd();
            for (int i = 0; i < 40; i++) crowd.Take("a" + i, 0.9f, 500f);
            Assert.AreEqual(1f, crowd.Take("a1", 0.5f, 2f), 0.0001f);
        }

        [Test]
        public void VoicesStandAboveTheEffects()
        {
            Assert.LessOrEqual(VoicePlayer.EffectSpeechShare, 0.5f);
            Assert.Greater(VoicePlayer.EffectSpeechShare, 0.2f, "the fight goes on under a voice");
            Assert.Greater(VoicePlayer.FightLift, 1.2f);
            Assert.LessOrEqual(0.6f * VoicePlayer.FightLift, 1f, "at the usual volume of the voices nothing is cut off");
        }
    }
}
