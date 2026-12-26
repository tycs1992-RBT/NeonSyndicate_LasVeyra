using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The picture after the loading: the black hides the setting out of the world, never too long, and nothing else changes.</summary>
    public sealed class FadeRulesTests
    {
        /// <summary>The long frames of the first seconds as the finished game had them, with short ones between.</summary>
        private static readonly float[] Start = { 0.903f, 0.05f, 0.146f, 0.1f, 0.166f, 0.124f, 0.24f, 0.258f, 0.33f, 0.173f, 5f };

        /// <summary>Plays those frames: every second number is a stretch of short frames of 10 ms, 0.124 is one more stop.</summary>
        private static float Play(float[] stops, float shortFrame, out float darkestStop)
        {
            float fade = 1f, since = 0f, calm = 0f, clear = -1f, from = 1f;
            darkestStop = 1f;
            foreach (float part in stops)
            {
                bool stop = part == 0.903f || part == 0.146f || part == 0.166f || part == 0.124f || part == 0.258f || part == 0.173f;
                int frames = stop ? 1 : Mathf.CeilToInt(part / shortFrame);
                for (int i = 0; i < frames; i++)
                {
                    float dt = stop ? part : shortFrame;
                    since += dt;
                    calm = FadeRules.CalmAfter(calm, dt);
                    if (stop && fade < darkestStop) darkestStop = fade;
                    if (!FadeRules.Waits(fade, 0f, since, calm, false)) fade = Mathf.MoveTowards(fade, 0f, FadeRules.Step(fade, 0f, since, dt, false) / 1.2f);
                    Assert.LessOrEqual(fade, from, "the picture never gets darker again");
                    from = fade;
                    if (clear < 0f && fade <= 0f) clear = since;
                }
            }
            return clear;
        }

        [Test]
        public void EveryStopOfTheStartLiesBehindTheBlack()
        {
            float darkest;
            float clear = Play(Start, 0.01f, out darkest);
            Assert.AreEqual(1f, darkest, 1e-5f, "a stop came while the picture was already seen");
            Assert.Greater(clear, 0f);
            Assert.Less(clear, 4.6f, "the picture is clear soon after");
        }

        [Test]
        public void ASlowPcIsNotLeftInTheDark()
        {
            float fade = 1f, since = 0f, calm = 0f;
            while (fade > 0f && since < 20f)
            {
                float dt = 1f / 15f;
                since += dt;
                calm = FadeRules.CalmAfter(calm, dt);
                if (!FadeRules.Waits(fade, 0f, since, calm, false)) fade = Mathf.MoveTowards(fade, 0f, FadeRules.Step(fade, 0f, since, dt, false) / 1.2f);
            }
            Assert.Less(since, FadeRules.Longest + 2.6f);
        }

        [Test]
        public void AQuickStartWaitsOnlyForTheShortCalm()
        {
            Assert.IsTrue(FadeRules.Waits(1f, 0f, 0.1f, 0.1f, false));
            Assert.IsFalse(FadeRules.Waits(1f, 0f, 0.35f, FadeRules.Calm + 0.01f, false));
        }

        [Test]
        public void DoorsScenesAndGoingDarkAreAsBefore()
        {
            Assert.IsFalse(FadeRules.Waits(1f, 0f, 60f, 0f, false), "a door in the middle of the game");
            Assert.AreEqual(0.2f, FadeRules.Step(1f, 0f, 60f, 0.2f, false), 1e-6f);
            Assert.IsFalse(FadeRules.Waits(1f, 0f, 0.5f, 0f, true), "a scene of the story");
            Assert.AreEqual(0.2f, FadeRules.Step(1f, 0f, 0.5f, 0.2f, true), 1e-6f);
            Assert.IsFalse(FadeRules.Waits(0f, 1f, 0.5f, 0f, false), "the way into the black");
            Assert.AreEqual(0.2f, FadeRules.Step(0f, 1f, 0.5f, 0.2f, false), 1e-6f);
        }

        [Test]
        public void TheLineOnTheBlackComesOnlyAfterALoading()
        {
            Assert.IsTrue(FadeRules.Speaks(1f, 0f, 1f, false));
            Assert.IsFalse(FadeRules.Speaks(1f, 0f, 0.1f, false), "a quick start needs no words");
            Assert.IsFalse(FadeRules.Speaks(0.8f, 0f, 1f, false), "the picture comes");
            Assert.IsFalse(FadeRules.Speaks(1f, 0f, 60f, false), "a door in the middle of the game");
            Assert.IsFalse(FadeRules.Speaks(1f, 0f, 1f, true), "a scene of the story");
            Assert.IsFalse(FadeRules.Speaks(0f, 1f, 1f, false), "the way into the black");
        }

        [Test]
        public void AStopWhileItBrightensMovesThePictureOnlyALittle()
        {
            Assert.IsFalse(FadeRules.Waits(0.6f, 0f, 2f, 0f, false), "once it brightens it goes on");
            Assert.AreEqual(FadeRules.LargestStep, FadeRules.Step(0.6f, 0f, 2f, 0.25f, false), 1e-6f);
        }
    }
}
