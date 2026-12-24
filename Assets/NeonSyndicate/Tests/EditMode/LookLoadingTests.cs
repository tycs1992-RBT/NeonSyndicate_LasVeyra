using System.Collections.Generic;
using NUnit.Framework;

namespace NeonSyndicate.Tests
{
    /// <summary>The hints on the loading picture: complete, short, and each gets its turn.</summary>
    public sealed class LookLoadingTests
    {
        [Test]
        public void EveryHintHasAHeadAndAShortText()
        {
            Assert.AreEqual(LoadingTips.Heads.Length, LoadingTips.Texts.Length);
            Assert.GreaterOrEqual(LoadingTips.Heads.Length, 10);
            for (int i = 0; i < LoadingTips.Heads.Length; i++)
            {
                Assert.That(LoadingTips.Heads[i].Length, Is.InRange(6, 32), LoadingTips.Heads[i]);
                Assert.That(LoadingTips.Texts[i].Length, Is.InRange(30, 130), LoadingTips.Texts[i]);
                foreach (char c in LoadingTips.Heads[i] + LoadingTips.Texts[i]) Assert.Less((int)c, 127, LoadingTips.Texts[i]);
            }
        }

        [Test]
        public void EveryHintGetsItsTurnAndEveryDayStartsWithAnother()
        {
            int n = LoadingTips.Heads.Length;
            HashSet<int> seen = new HashSet<int>();
            for (int i = 0; i < n; i++) seen.Add(LoadingTips.At(200, i * LoadingTips.Seconds + 1f));
            Assert.AreEqual(n, seen.Count);
            Assert.AreNotEqual(LoadingTips.At(10, 0f), LoadingTips.At(11, 0f));
            Assert.That(LoadingTips.At(-5, -3f), Is.InRange(0, n - 1));
        }

        [Test]
        public void AHintFadesInAndOut()
        {
            Assert.AreEqual(0f, LoadingTips.Fade(0f), 0.001f);
            Assert.AreEqual(1f, LoadingTips.Fade(LoadingTips.Seconds * 0.5f), 0.001f);
            Assert.Less(LoadingTips.Fade(LoadingTips.Seconds - 0.05f), 0.2f);
        }
    }
}
