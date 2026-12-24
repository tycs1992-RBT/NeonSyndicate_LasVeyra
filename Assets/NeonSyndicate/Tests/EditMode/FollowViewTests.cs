using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>Friends who follow Malik do not stand between him and the camera.</summary>
    public sealed class FollowViewTests
    {
        private static readonly Vector3 Camera = new Vector3(0f, 2f, -4.5f), Player = Vector3.zero;

        [Test]
        public void SomeoneInFrontOfTheCameraStepsToTheNearerSide()
        {
            Vector3 aside;
            Assert.IsTrue(FollowView.InTheWay(Camera, Player, new Vector3(0.6f, 0f, -3f), out aside));
            Assert.AreEqual(FollowView.Beside, aside.x, 0.01f);
            Assert.AreEqual(0f, aside.z, 0.01f);
            Assert.IsTrue(FollowView.InTheWay(Camera, Player, new Vector3(-0.6f, 0f, -3f), out aside));
            Assert.AreEqual(-FollowView.Beside, aside.x, 0.01f);
        }

        [Test]
        public void TheNewPlaceIsFreeFromEveryDirection()
        {
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI / 8f;
                Vector3 cam = new Vector3(Mathf.Sin(a) * 4.5f, 2f, Mathf.Cos(a) * 4.5f), aside, again;
                Assert.IsTrue(FollowView.InTheWay(cam, Player, cam * 0.5f, out aside), "direction " + i);
                Assert.IsFalse(FollowView.InTheWay(cam, Player, aside, out again), "direction " + i);
            }
        }

        [Test]
        public void NobodyMovesWithoutNeed()
        {
            Vector3 aside;
            Assert.IsFalse(FollowView.InTheWay(Camera, Player, new Vector3(1.8f, 0f, -0.5f), out aside));
            Assert.IsFalse(FollowView.InTheWay(Camera, Player, new Vector3(0f, 0f, 2f), out aside));
            Assert.IsFalse(FollowView.InTheWay(new Vector3(0f, 1.7f, 0.1f), Player, new Vector3(0f, 0f, -1f), out aside));
            Assert.IsFalse(FollowView.InTheWay(new Vector3(0f, 20f, -30f), Player, new Vector3(0f, 0f, -3f), out aside));
        }
    }
}
