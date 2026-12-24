using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace NeonSyndicate.Tests
{
    /// <summary>The rules of the loading pictures and of the title: which stage, how it drifts and breathes, the letters.</summary>
    public sealed class LoadingStagesTests
    {
        [Test]
        public void EveryStageGetsItsDayAndADebugIndexWins()
        {
            HashSet<int> seen = new HashSet<int>();
            for (int day = 1; day <= 366; day++)
            {
                int stage = LoadingStageRules.Pick(day, -1);
                Assert.That(stage, Is.InRange(0, LoadingStageRules.Count - 1));
                seen.Add(stage);
                Assert.AreNotEqual(stage, LoadingStageRules.Pick(day + 1, -1));
            }
            Assert.AreEqual(LoadingStageRules.Count, seen.Count);
            Assert.That(LoadingStageRules.Pick(-7, -1), Is.InRange(0, LoadingStageRules.Count - 1));
            for (int i = 0; i < LoadingStageRules.Count; i++) Assert.AreEqual(i, LoadingStageRules.Pick(123, i));
            Assert.AreEqual(2, LoadingStageRules.Pick(5, LoadingStageRules.Count + 2));
        }

        [Test]
        public void TheDriftNeverShowsTheEdgeOfThePictureAndIsSlow()
        {
            float lastX = 0f, lastY = 0f;
            for (int i = 0; i <= 3000; i++)
            {
                float t = i * 0.2f, x, y, grow;
                LoadingStageRules.Drift(t, out x, out y, out grow);
                Assert.GreaterOrEqual(grow, 1f + LoadingStageRules.Room - 1e-5f);
                Assert.LessOrEqual(grow, 1.2f);
                // The picture is grow times the screen and shifted by x, y of its own size: its edge must stay outside.
                Assert.LessOrEqual(Math.Abs(x) * grow, (grow - 1f) * 0.5f + 1e-5f);
                Assert.LessOrEqual(Math.Abs(y) * grow, (grow - 1f) * 0.5f + 1e-5f);
                // At five pictures a second no step is more than a thousandth of the screen.
                if (i > 0)
                {
                    Assert.Less(Math.Abs(x - lastX), 0.001f);
                    Assert.Less(Math.Abs(y - lastY), 0.001f);
                }
                lastX = x;
                lastY = y;
            }
        }

        [Test]
        public void TheBreathStaysBetweenNoneAndAllAndHasNoJump()
        {
            float last = LoadingStageRules.Breath(0f), high = 0f, low = 1f;
            for (int i = 1; i <= 2000; i++)
            {
                float b = LoadingStageRules.Breath(i * 0.05f);
                Assert.That(b, Is.InRange(0f, 1f));
                Assert.Less(Math.Abs(b - last), 0.08f);
                high = Math.Max(high, b);
                low = Math.Min(low, b);
                last = b;
            }
            Assert.Greater(high, 0.95f);
            Assert.Less(low, 0.05f);
            Assert.That(LoadingStageRules.Breath(-4f), Is.InRange(0f, 1f));
        }

        [Test]
        public void MotesStayNearTheirLightAndAreSmall()
        {
            foreach (StageMotes kind in Enum.GetValues(typeof(StageMotes)))
                for (int i = 0; i < LoadingStageRules.Motes; i++)
                    for (int step = 0; step < 200; step++)
                    {
                        float x, y, size, show;
                        LoadingStageRules.Mote(kind, i, step * 0.7f, 0.6f, 0.5f, out x, out y, out size, out show);
                        Assert.That(show, Is.InRange(0f, 1f), kind.ToString());
                        Assert.That(size, Is.InRange(0.001f, 0.02f), kind.ToString());
                        Assert.That(x, Is.InRange(-0.2f, 1.2f), kind.ToString());
                        Assert.That(y, Is.InRange(-0.4f, 1.2f), kind.ToString());
                    }
        }

        [Test]
        public void EveryLetterOfTheNameCanBeDrawnOnItsGrid()
        {
            foreach (char c in TitleLetters.Name + TitleLetters.Place)
            {
                float[] s = TitleLetters.Strokes(c);
                if (c == ' ') { Assert.AreEqual(0, s.Length); continue; }
                Assert.Greater(s.Length, 0, c.ToString());
                Assert.AreEqual(0, s.Length % 4, c.ToString());
                for (int k = 0; k < s.Length; k += 2)
                {
                    Assert.That(s[k], Is.InRange(0f, TitleLetters.Wide(c)), c.ToString());
                    Assert.That(s[k + 1], Is.InRange(0f, TitleLetters.Rows), c.ToString());
                }
                for (int k = 0; k < s.Length; k += 4)
                    Assert.That(TitleLetters.Facet(s[k + 2] - s[k], s[k + 3] - s[k + 1]), Is.InRange(0.35f, 1f), c.ToString());
            }
            Assert.AreEqual(0, TitleLetters.Strokes('?').Length);
            Assert.Greater(TitleLetters.LineWidth(TitleLetters.Name, 100f, 1f), TitleLetters.LineWidth(TitleLetters.Place, 100f, 1f));
            Assert.AreEqual(0f, TitleLetters.LineWidth("", 100f, 1f));
        }

        [Test]
        public void TheTitleCameraSwaysTwoDegreesAndSlowly()
        {
            float low = 0f, high = 0f, last = 0f;
            for (int i = 0; i <= 2000; i++)
            {
                float yaw, pitch;
                TitleLetters.Sway(i * 0.2f, out yaw, out pitch);
                Assert.That(yaw, Is.InRange(-TitleLetters.SwayDegrees, TitleLetters.SwayDegrees));
                Assert.That(pitch, Is.InRange(-0.3f, 0.3f));
                if (i > 0) Assert.Less(Math.Abs(yaw - last), 0.03f);
                low = Math.Min(low, yaw);
                high = Math.Max(high, yaw);
                last = yaw;
            }
            Assert.That(high - low, Is.InRange(1.9f, 2.01f));
        }
    }
}
