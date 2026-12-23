using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The order of messages: one at a time in each place, banners in a line, move cards with room between them.</summary>
    public sealed class LookCalmOrderTests
    {
        private const float Dt = 1f / 60f;

        [Test]
        public void OnlyOneMessageShowsInAPlace()
        {
            CalmSlot s = new CalmSlot(4);
            System.Random rnd = new System.Random(5);
            int wants = 0;
            for (int i = 0; i < 6000; i++)
            {
                if (rnd.Next(40) == 0) wants = rnd.Next(16);
                s.Step(wants, Dt);
                int seen = 0;
                for (int m = 0; m < 4; m++) if (s.Alpha(m) > 0f) seen++;
                Assert.LessOrEqual(seen, 1, "step " + i);
            }
        }

        [Test]
        public void TheMoreImportantOneTakesOverAfterTheOtherHasFaded()
        {
            CalmSlot s = new CalmSlot(3);
            for (int i = 0; i < 30; i++) s.Step(1 << 2, Dt);
            Assert.AreEqual(1f, s.Alpha(2), 0.001f);
            float t = 0f;
            while (s.Alpha(0) < 1f && t < 2f) { s.Step(1 | 1 << 2, Dt); t += Dt; }
            Assert.AreEqual(0, s.Holder);
            Assert.AreEqual(0f, s.Alpha(2));
            Assert.AreEqual(2f * CalmRules.FadeSeconds, t, 0.06f);
        }

        [Test]
        public void BannersWaitForEachOther()
        {
            CalmBanners b = new CalmBanners();
            CalmBanners.Item got;
            Assert.IsFalse(b.Next(0f, out got));
            b.Add("A", null, Color.white, 4f, 0f);
            b.Add("B", null, Color.white, 4f, 1f);
            b.Add("A", "again", Color.white, 4f, 2f);
            Assert.AreEqual(2, b.Count, "the same title never waits twice");
            Assert.IsTrue(b.Next(3f, out got));
            Assert.AreEqual("B", got.Title);
            Assert.IsTrue(b.Next(3f, out got));
            Assert.AreEqual("again", got.Sub);
        }

        [Test]
        public void OldNewsIsDropped()
        {
            CalmBanners b = new CalmBanners();
            CalmBanners.Item got;
            for (int i = 0; i < 6; i++) b.Add("N" + i, null, Color.white, 3f, 0f);
            Assert.AreEqual(CalmBanners.Most, b.Count);
            Assert.IsTrue(b.Next(1f, out got));
            Assert.AreEqual("N3", got.Title, "the newest ones stay");
            Assert.IsFalse(b.Next(CalmBanners.Stale + 1f, out got), "what waited too long is no longer news");
            Assert.AreEqual(0, b.Count);
        }

        [Test]
        public void ABannerIsShorterWhileOthersWaitButNeverCut()
        {
            CalmBanners b = new CalmBanners();
            float left = 5f, total = 5f, shown = 0f;
            b.Shorten(ref left, ref total);
            Assert.AreEqual(5f, left, "alone it keeps its time");
            b.Add("next", null, Color.white, 4f, 0f);
            while (left > 0f && shown < 6f)
            {
                b.Shorten(ref left, ref total);
                Assert.AreEqual(shown, total - left, 0.001f, "how long it has been up never jumps");
                left -= Dt;
                shown += Dt;
            }
            Assert.AreEqual(CalmBanners.ShortSeconds, shown, 0.05f);
            left = 1.2f;
            total = 6f;
            b.Shorten(ref left, ref total);
            Assert.AreEqual(0.6f, left, 0.001f, "one that was up long enough only fades");
        }

        [Test]
        public void MoveCardsLeaveRoomBetweenThem()
        {
            Assert.IsTrue(CalmCards.May(999f, false, 0f, true, 5f, true), "the first one may come at once");
            Assert.IsFalse(CalmCards.May(24f, false, 0f, false, 500f, true), "never two within 25 seconds");
            Assert.IsTrue(CalmCards.May(25f, false, 0f, false, 500f, true));
            Assert.IsFalse(CalmCards.May(29f, false, 0f, true, 100f, true), "the first three minutes of Free Roam: one per 30 seconds");
            Assert.IsTrue(CalmCards.May(30f, false, 0f, true, 100f, true));
            Assert.IsTrue(CalmCards.May(26f, false, 0f, true, 200f, true));
            Assert.IsFalse(CalmCards.May(999f, true, 1.9f, false, 500f, true), "never in the first two seconds of a fight");
            Assert.IsTrue(CalmCards.May(999f, true, 2.1f, false, 500f, true));
            Assert.IsFalse(CalmCards.May(999f, false, 0f, false, 500f, false), "something else is there");
            Assert.IsTrue(CalmCards.StepsBack(true, 0.5f, true));
            Assert.IsFalse(CalmCards.StepsBack(true, 3f, true));
            Assert.IsTrue(CalmCards.StepsBack(false, 0f, false));
        }

        [Test]
        public void TheFirstThreeMinutesHoldAtMostSixCards()
        {
            float since = 999f;
            int cards = 0;
            for (float t = 0f; t < 180f; t += Dt)
            {
                since += Dt;
                if (!CalmCards.May(since, false, 0f, true, t, true)) continue;
                cards++;
                since = 0f;
            }
            Assert.LessOrEqual(cards, 6);
        }
    }
}
