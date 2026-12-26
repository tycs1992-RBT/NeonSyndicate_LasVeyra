using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>Catch and throw: which bolts an open palm reaches, which hand takes them, how long they sit there and what they are worth.</summary>
    public sealed class CatchThrowRulesTests
    {
        private static readonly Vector3 Chest = new Vector3(3f, 1.4f, -2f);

        [Test]
        public void AThrownBoltIsSeenOnItsWayHoweverNearTheTarget()
        {
            Assert.AreEqual(CatchThrowRules.Speed, CatchThrowRules.Pace(12f), 1e-3f, "far away it flies at its full speed");
            for (float far = 0.4f; far < 5f; far += 0.2f) Assert.GreaterOrEqual(far / CatchThrowRules.Pace(far), 0.15f, "at " + far);
            Assert.Greater(CatchThrowRules.Pace(0f), 1f, "it never stands still");
            Assert.GreaterOrEqual(CatchThrowRules.Room / CatchThrowRules.Pace(CatchThrowRules.Room), 0.15f, "right in front of him");
        }

        [Test]
        public void OnStoryTheTimeOfThePalmsNeverMatters()
        {
            Assert.IsTrue(CatchThrowRules.InTime(0, 0f));
            Assert.IsTrue(CatchThrowRules.InTime(0, 90f));
        }

        [Test]
        public void TheHarderTwoAskForFreshPalms()
        {
            Assert.IsTrue(CatchThrowRules.InTime(1, 1.1f));
            Assert.IsFalse(CatchThrowRules.InTime(1, 1.3f));
            Assert.IsTrue(CatchThrowRules.InTime(2, 0.5f));
            Assert.IsFalse(CatchThrowRules.InTime(2, 0.7f));
        }

        [TestCase(0f, true)]
        [TestCase(50f, true)]
        [TestCase(-54f, true)]
        [TestCase(58f, false)]
        [TestCase(120f, false)]
        [TestCase(180f, false)]
        public void OnlyWhatComesFromTheFrontIsCaught(float beside, bool caught)
        {
            float a = beside * Mathf.Deg2Rad;
            // The bolt stands at this angle beside his front and flies at him.
            Vector3 from = new Vector3(Mathf.Sin(a), 0.2f, Mathf.Cos(a));
            Assert.AreEqual(caught, CatchThrowRules.InFront(Vector3.forward, -from));
        }

        [Test]
        public void ABoltStraightDownIsNotInFront()
        {
            Assert.IsFalse(CatchThrowRules.InFront(Vector3.forward, Vector3.down));
        }

        [Test]
        public void ABoltAtHisChestArrivesOnlyWhenItIsNear()
        {
            Vector3 way = Vector3.back;
            Assert.IsFalse(CatchThrowRules.Arrives(Chest, Chest + Vector3.forward * 6f, way, 0.4f, 0.3f));
            Assert.IsTrue(CatchThrowRules.Arrives(Chest, Chest + Vector3.forward * 1.4f, way, 0.4f, 0.3f));
        }

        [TestCase(19f)]
        [TestCase(26f)]
        [TestCase(40f)]
        public void NoBoltSkipsThePalmsAtALowFrameRate(float speed)
        {
            // At 20 frames a second, from any start: at least one step must arrive before the bolt is past his chest.
            float step = speed * 0.05f;
            for (float start = 8f; start < 8f + step; start += 0.1f)
            {
                bool met = false;
                for (float z = start; z > 0f && !met; z -= step) met = CatchThrowRules.Arrives(Chest, Chest + Vector3.forward * z, Vector3.back, step, 0.3f);
                Assert.IsTrue(met, "start " + start);
            }
        }

        [Test]
        public void ABoltThatFliesWideOrAwayIsLeftAlone()
        {
            Assert.IsFalse(CatchThrowRules.Arrives(Chest, Chest + new Vector3(2.2f, 0f, 1f), Vector3.back, 0.4f, 0.3f));
            Assert.IsFalse(CatchThrowRules.Arrives(Chest, Chest + Vector3.back * 0.6f, Vector3.back, 0.4f, 0.3f));
        }

        [Test]
        public void TheHandOnTheSideOfTheBoltTakesItThenTheOtherOne()
        {
            Assert.AreEqual(0, CatchThrowRules.HandFor(0.4f, false, false));
            Assert.AreEqual(1, CatchThrowRules.HandFor(-0.4f, false, false));
            Assert.AreEqual(1, CatchThrowRules.HandFor(0.4f, true, false));
            Assert.AreEqual(0, CatchThrowRules.HandFor(-0.4f, false, true));
            Assert.AreEqual(-1, CatchThrowRules.HandFor(0.4f, true, true));
        }

        [Test]
        public void TheBoltThatWaitedLongestFliesFirst()
        {
            Assert.AreEqual(-1, CatchThrowRules.ThrowsFirst(false, 0f, false, 0f));
            Assert.AreEqual(0, CatchThrowRules.ThrowsFirst(true, 5f, false, 1f));
            Assert.AreEqual(1, CatchThrowRules.ThrowsFirst(false, 1f, true, 5f));
            Assert.AreEqual(1, CatchThrowRules.ThrowsFirst(true, 5f, true, 4f));
            Assert.AreEqual(0, CatchThrowRules.ThrowsFirst(true, 4f, true, 5f));
        }

        [Test]
        public void ItSitsThreeSecondsAndTremblesBeforeItBursts()
        {
            Assert.AreEqual(3f, CatchThrowRules.HoldSeconds);
            Assert.IsFalse(CatchThrowRules.Bursts(2.9f));
            Assert.IsTrue(CatchThrowRules.Bursts(3f));
            Assert.AreEqual(0f, CatchThrowRules.Trembles(1f));
            Assert.Greater(CatchThrowRules.Trembles(2.7f), 0.3f);
            Assert.AreEqual(1f, CatchThrowRules.Trembles(3f), 0.001f);
        }

        [TestCase(1)]
        [TestCase(-1)]
        public void TheArmThatHoldsABoltIsRaisedBesideHimAndTheCameraSeesIntoThePalm(int side)
        {
            const float upper = 0.29f, lower = 0.26f;
            Vector3 shoulder = new Vector3(0.19f * side, 1.42f, 0f), wrist = shoulder + CatchArm.Wrist(side), reached;
            Vector3 elbow = CatchArm.Elbow(shoulder, wrist, CatchArm.Pole(side), upper, lower, out reached);
            Assert.AreEqual(upper, (elbow - shoulder).magnitude, 0.001f);
            Assert.AreEqual(lower, (reached - elbow).magnitude, 0.001f);
            Assert.Less((reached - wrist).magnitude, 0.001f, "the arm is long enough");
            Assert.Less(elbow.y, reached.y, "the forearm rises");
            Assert.Greater(elbow.x * side, shoulder.x * side, "the elbow stands away from his ribs");
            Assert.Greater(reached.y, shoulder.y, "the hand is raised over the shoulder");
            Assert.Greater(reached.x * side, 0.4f, "beside him, not before his back");
            Vector3 palm = CatchArm.Palm(side).normalized;
            Assert.Greater(palm.y, 0.7f, "the palm carries the ball");
            Assert.Less(palm.z, -0.5f, "and is turned back to the camera behind him");
            Assert.Less(Mathf.Abs(Vector3.Dot(palm, CatchArm.Fingers(side).normalized)), 0.35f, "the fingers lie along the palm");
            // The ball lies on the palm and does not sink into it.
            Assert.Greater(CatchArm.Over, CatchThrowRules.Ball * 0.5f + 0.04f);
        }

        [TestCase(1)]
        [TestCase(-1)]
        public void WhoKnowsAMoveHoldsBothForearmsUprightBeforeHisChest(int side)
        {
            const float upper = 0.29f, lower = 0.26f;
            Vector3 shoulder = new Vector3(0.19f * side, 1.42f, 0f), wrist = shoulder + CatchArm.GuardWrist(side), reached;
            Vector3 elbow = CatchArm.Elbow(shoulder, wrist, CatchArm.GuardPole(side), upper, lower, out reached), forearm = (reached - elbow).normalized;
            Assert.Less((reached - wrist).magnitude, 0.001f, "the arm is long enough");
            Assert.Greater(forearm.y, 0.75f, "the forearm stands, so the plate on it is read upright");
            Assert.Greater(Vector3.Lerp(elbow, reached, 0.66f).z, 0.2f, "the plate is before his body");
            Assert.Less(reached.y, 1.62f, "his face stays free");
            Assert.Greater((elbow.x - reached.x) * side, -0.12f, "the elbows do not cross");
        }

        [Test]
        public void EverybodySeesTheBallBeforeItFlies()
        {
            Assert.GreaterOrEqual(CatchThrowRules.Shows, 1f / 3f);
            Assert.AreEqual(10f + CatchThrowRules.Shows, CatchThrowRules.ThrowsAt(10.05f, 10f), 1e-4f, "a quick press waits");
            Assert.AreEqual(12f, CatchThrowRules.ThrowsAt(12f, 10f), 1e-4f, "a late one does not");
            Assert.AreEqual(12f, CatchThrowRules.ThrowsAt(12f, -9f), 1e-4f);
            Assert.Less(CatchThrowRules.Shows, CatchThrowRules.HoldSeconds, "it never falls apart in his hand because he had to wait");
        }

        [Test]
        public void AnArmTooShortForThePointIsStretchedTowardsIt()
        {
            Vector3 reached, elbow = CatchArm.Elbow(Vector3.zero, new Vector3(0f, 0f, 3f), Vector3.down, 0.3f, 0.3f, out reached);
            Assert.AreEqual(0.6f, reached.z, 0.01f);
            Assert.AreEqual(0.3f, elbow.magnitude, 0.001f);
        }

        [Test]
        public void TheTwistOfTheForearmTurnsOneDirectionIntoTheOther()
        {
            Assert.AreEqual(90f, Mathf.Abs(CatchArm.Twist(Vector3.left, Vector3.up, Vector3.forward)), 0.01f);
            Vector3 turned = QMath.AngleAxis(CatchArm.Twist(Vector3.left, Vector3.up, Vector3.forward), Vector3.forward) * Vector3.left;
            Assert.Less((turned - Vector3.up).magnitude, 0.001f);
        }

        [Test]
        public void ItComesBackHarderThanItWasSent()
        {
            Assert.AreEqual(34f, CatchThrowRules.Damage(20f), 0.001f);
            Assert.AreEqual(CatchThrowRules.Least, CatchThrowRules.Damage(2f), 0.001f);
        }
    }
}
