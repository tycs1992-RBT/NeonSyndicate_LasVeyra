using NUnit.Framework;

namespace NeonSyndicate.Tests
{
    /// <summary>People close by move every frame, far ones every second or third, and a zoomed view counts as close.</summary>
    public class LookPoseRateTests
    {
        [Test]
        public void CloseEveryFrameFarLessOften()
        {
            Assert.AreEqual(1, PoseRate.Every(10f * 10f, 60f, false));
            Assert.AreEqual(2, PoseRate.Every(45f * 45f, 60f, false));
            Assert.AreEqual(3, PoseRate.Every(120f * 120f, 60f, false));
            Assert.AreEqual(1, PoseRate.Every(120f * 120f, 60f, true));
        }

        [Test]
        public void AScopeBringsFarPeopleClose()
        {
            Assert.AreEqual(1, PoseRate.Every(90f * 90f, 12f, false));
            Assert.AreEqual(3, PoseRate.Every(90f * 90f, 75f, false));
        }

        [Test]
        public void EverybodyGetsATurn()
        {
            for (int id = -7; id < 40; id += 5)
                for (int every = 1; every <= 3; every++)
                {
                    int turns = 0;
                    for (int frame = 1000; frame < 1006; frame++) if (PoseRate.Turn(frame, id, every)) turns++;
                    Assert.AreEqual(6 / every, turns);
                }
        }
    }
}
