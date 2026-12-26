using NUnit.Framework;

namespace NeonSyndicate.Tests
{
    /// <summary>Spoken lines in the middle of the play wait for each other, in their order, and never for too long.</summary>
    public sealed class LineQueueTests
    {
        private const float Quiet = 1f, Spoken = 0f;

        private static string Next(LineQueue q, float now, float quiet)
        {
            LineQueue.Waiting line;
            return q.Next(now, quiet, out line) ? line.Speaker + ": " + line.Text + " " + line.Seconds.ToString("0") : "";
        }

        [Test]
        public void ALineComesAtOnceWhenItIsQuiet()
        {
            LineQueue q = new LineQueue();
            Assert.AreEqual("", Next(q, 0f, Quiet));
            q.Add("June", "More of them!", 3f, 10f);
            Assert.AreEqual("June: More of them! 3", Next(q, 10f, Quiet));
            Assert.AreEqual(0, q.Count);
            Assert.AreEqual("", Next(q, 10f, Quiet));
        }

        /// <summary>The escape in the first mission: four lines that were asked for faster than they can be spoken.</summary>
        [Test]
        public void EveryLineOfTheEscapeIsHeardInItsOrder()
        {
            LineQueue q = new LineQueue();
            q.Add("Luma", "They are alive.", 4f, 0f);
            Assert.AreEqual("Luma: They are alive. 4", Next(q, 0f, Quiet));
            q.Add("Mara", "Take the bike.", 6f, 0f);
            Assert.AreEqual("", Next(q, 0f, Spoken), "Mara waits until Luma is out");
            Assert.AreEqual("", Next(q, 3.9f, Spoken));
            Assert.AreEqual("Mara: Take the bike. 6", Next(q, 4.4f, Quiet));
            q.Add("Ion", "Ugly and loud.", 3f, 8f);
            q.Add("Ion", "One rule.", 4f, 10f);
            Assert.AreEqual("", Next(q, 10f, Spoken));
            Assert.AreEqual("Ion: Ugly and loud. 3", Next(q, 11f, Quiet));
            Assert.AreEqual("", Next(q, 12f, Spoken));
            Assert.AreEqual("Ion: One rule. 4", Next(q, 15f, Quiet));
            Assert.AreEqual(0, q.Count);
        }

        /// <summary>Between two lines of a conversation it is quiet for a frame or two. Nobody talks into that gap.</summary>
        [Test]
        public void NobodyTalksIntoTheGapsOfAConversation()
        {
            LineQueue q = new LineQueue();
            q.Add("Horn", "The road is barred.", 3f, 0f);
            foreach (float gap in new[] { 0f, 0.02f, 0.1f, LineQueue.Breath - 0.01f }) Assert.AreEqual("", Next(q, 5f, gap));
            Assert.AreEqual("Horn: The road is barred. 3", Next(q, 9f, LineQueue.Breath));
        }

        [Test]
        public void ALineThatWaitedTooLongIsLeftOut()
        {
            LineQueue q = new LineQueue();
            q.Add("Ion", "Old news.", 3f, 0f);
            q.Add("Mara", "Still true.", 3f, 10f);
            Assert.AreEqual("Mara: Still true. 3", Next(q, LineQueue.Patience + 1f, Quiet));
            Assert.AreEqual(0, q.Count);
            q.Add("Ion", "Just in time.", 3f, 0f);
            Assert.AreEqual("Ion: Just in time. 3", Next(q, LineQueue.Patience, Quiet));
        }

        [Test]
        public void TheSameLineWaitsOnceAndOnlyAFewWait()
        {
            LineQueue q = new LineQueue();
            q.Add("Ion", "a", 1f, 0f);
            q.Add("Ion", "a", 1f, 0f);
            q.Add("Ion", "", 1f, 0f);
            q.Add("Ion", null, 1f, 0f);
            Assert.AreEqual(1, q.Count);
            q.Add("Mara", "a", 1f, 0f);
            for (int i = 0; i < 6; i++) q.Add("Luma", "line " + i, 1f, 0f);
            Assert.AreEqual(LineQueue.Most, q.Count);
            Assert.AreEqual("Luma: line 2 1", Next(q, 0f, Quiet), "the oldest went first");
            q.Clear();
            Assert.AreEqual("", Next(q, 0f, Quiet));
        }
    }
}
