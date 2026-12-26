using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The pretend mouse and keyboard of the test player: a press is new for one frame, held after it, and let go once.</summary>
    public sealed class TestKeysTests
    {
        [SetUp]
        public void Clean() { TestKeys.ResetStatics(); }

        [TearDown]
        public void Leave() { TestKeys.ResetStatics(); }

        [Test]
        public void NothingIsPressedInANormalGame()
        {
            Assert.IsFalse(TestKeys.Any);
            Assert.IsFalse(TestKeys.Held(KeyCode.Mouse0));
            Assert.IsFalse(TestKeys.Held(KeyCode.None));
            Assert.IsFalse(TestKeys.Up(KeyCode.R));
        }

        [Test]
        public void APressIsNewForOneFrameThenHeldThenLetGoOnce()
        {
            TestKeys.Next();
            TestKeys.Hold(KeyCode.Mouse1);
            TestKeys.Hold(KeyCode.R);
            TestKeys.Hold(KeyCode.R);
            Assert.IsTrue(TestKeys.Down(KeyCode.R) && TestKeys.Held(KeyCode.R) && !TestKeys.Up(KeyCode.R));
            TestKeys.Next();
            TestKeys.Hold(KeyCode.R);
            Assert.IsTrue(!TestKeys.Down(KeyCode.R) && TestKeys.Held(KeyCode.R));
            Assert.IsTrue(TestKeys.Up(KeyCode.Mouse1) && !TestKeys.Held(KeyCode.Mouse1));
            TestKeys.Next();
            Assert.IsTrue(TestKeys.Up(KeyCode.R) && !TestKeys.Held(KeyCode.R) && !TestKeys.Up(KeyCode.Mouse1));
            TestKeys.Next();
            Assert.IsFalse(TestKeys.Up(KeyCode.R) || TestKeys.Any);
        }
    }
}
