using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The fists of a clash, solved with the real pose solver for two bodies that face each other at the clash distance:
    /// both right fists end on the one point between the chests, no elbow is stretched, and the goal blends in and out.
    /// </summary>
    public sealed class ClashHandGoalTests
    {
        private const float Dt = 1f / 120f;

        private static HumanoidPose Body(RigLayout layout, Vector3 root, float yaw, Vector3 point, int kind, float seconds)
        {
            HumanoidPose pose = new HumanoidPose(layout);
            float held = 0f;
            for (int i = 0; i < 240 + Mathf.RoundToInt(seconds / Dt); i++)
            {
                PoseInput p = PoseInput.Idle();
                p.Ready = 1f;
                p.Form1 = (int)ArmKind.Ember + 1;
                p.RootPosition = root;
                p.RootYaw = yaw;
                if (i >= 240)
                {
                    // As the game does it: the braced body of the clash, and the goal over it.
                    held += Dt;
                    pose.AnswerKind = (int)AnswerPose.Clash;
                    pose.AnswerPhase = 0f;
                    pose.AnswerWeight = AnswerPoseRules.Weight(AnswerPose.Clash, held, -1f);
                    pose.HandGoal = point;
                    pose.HandGoalKind = kind;
                }
                pose.Solve(ref p, Dt);
            }
            return pose;
        }

        private static Vector3 Fist(Vector3[] w, int fore, int hand)
        {
            return w[hand] + (w[hand] - w[fore]).normalized * HumanoidPose.GoalFist;
        }

        [Test]
        public void BothRightFistsEndOnTheOnePointAndNoElbowIsStretched()
        {
            RigLayout layout = RigLayout.From(Appearance.Malik());
            foreach (float along in new[] { 0f, ClashCoreRules.Wander, -ClashCoreRules.Wander, ClashCoreRules.Wander + ClashCoreRules.Shove })
            {
                Vector3 a = Vector3.zero, b = new Vector3(0f, 0f, ClashCoreRules.Apart);
                Vector3 point = (a + b) * 0.5f + Vector3.up * ClashCoreRules.PointHigh + Vector3.forward * along;
                Quaternion[] rot;
                Vector3[] mine = TestData.PoseWorld(Body(layout, a, 0f, point, 1, 0.6f), a, 0f, out rot);
                Vector3[] theirs = TestData.PoseWorld(Body(layout, b, 180f, point, 1, 0.6f), b, 180f, out rot);
                Vector3 f0 = Fist(mine, RigLayout.ForearmR, RigLayout.HandR), f1 = Fist(theirs, RigLayout.ForearmR, RigLayout.HandR);
                Assert.Less((f0 - point).magnitude, 0.04f, along + ": his fist is " + (f0 - point).magnitude + " m off the point");
                Assert.Less((f1 - point).magnitude, 0.04f, along + ": the enemy's fist is " + (f1 - point).magnitude + " m off the point");
                Assert.Less((f0 - f1).magnitude, 0.06f, along + ": knuckles against knuckles");
                float e0 = HandGoalRules.ElbowAngle(mine[RigLayout.UpperArmR], mine[RigLayout.ForearmR], mine[RigLayout.HandR]);
                float e1 = HandGoalRules.ElbowAngle(theirs[RigLayout.UpperArmR], theirs[RigLayout.ForearmR], theirs[RigLayout.HandR]);
                Assert.LessOrEqual(e0, HumanoidPose.GoalElbow + 0.5f, along + ": his elbow is stretched to " + e0);
                Assert.LessOrEqual(e1, HumanoidPose.GoalElbow + 0.5f, along + ": the enemy's elbow is stretched to " + e1);
                // The outline from the side: the left fist is behind the body's middle and under the shoulder, the chest leans in.
                Assert.Less(mine[RigLayout.HandL].z, mine[RigLayout.HandR].z - 0.5f, along + ": the left fist is not drawn back");
                Assert.Less(mine[RigLayout.HandL].y, mine[RigLayout.UpperArmL].y, along + ": the left fist is not low");
                Assert.Greater(mine[RigLayout.Chest].z, mine[RigLayout.Hips].z + 0.03f, along + ": the chest does not lean in");
            }
        }

        [Test]
        public void TheGoalBlendsInAndOut()
        {
            RigLayout layout = RigLayout.From(Appearance.Malik());
            Vector3 point = new Vector3(0f, ClashCoreRules.PointHigh, ClashCoreRules.Apart * 0.5f);
            HumanoidPose pose = Body(layout, Vector3.zero, 0f, point, 1, HumanoidPose.GoalIn * 0.5f);
            Assert.Greater(pose.HandGoalWeight, 0.3f);
            Assert.Less(pose.HandGoalWeight, 0.7f, "half way in after half of the blend");
            pose = Body(layout, Vector3.zero, 0f, point, 1, 0.5f);
            Assert.AreEqual(1f, pose.HandGoalWeight, 1e-4f);
            pose.HandGoalKind = 0;
            pose.AnswerKind = 0;
            for (float t = 0f; t < HumanoidPose.GoalOut * 0.5f; t += Dt)
            {
                PoseInput p = PoseInput.Idle();
                pose.Solve(ref p, Dt);
            }
            Assert.Greater(pose.HandGoalWeight, 0.3f, "it lets go softly");
            for (float t = 0f; t < HumanoidPose.GoalOut; t += Dt)
            {
                PoseInput p = PoseInput.Idle();
                pose.Solve(ref p, Dt);
            }
            Assert.AreEqual(0f, pose.HandGoalWeight, 1e-4f);
        }

        [Test]
        public void BothPalmsStretchAtTheBeamAndStayBent()
        {
            RigLayout layout = RigLayout.From(Appearance.Malik());
            Vector3 far = new Vector3(0f, 1.3f, 12f);
            Quaternion[] rot;
            Vector3[] w = TestData.PoseWorld(Body(layout, Vector3.zero, 0f, far, 2, 0.6f), Vector3.zero, 0f, out rot);
            Assert.Greater(w[RigLayout.HandR].z, w[RigLayout.UpperArmR].z + 0.35f, "the right palm is not forward");
            Assert.Greater(w[RigLayout.HandL].z, w[RigLayout.UpperArmL].z + 0.35f, "the left palm is not forward");
            Assert.LessOrEqual(HandGoalRules.ElbowAngle(w[RigLayout.UpperArmR], w[RigLayout.ForearmR], w[RigLayout.HandR]), HumanoidPose.GoalElbow + 0.5f);
            Assert.LessOrEqual(HandGoalRules.ElbowAngle(w[RigLayout.UpperArmL], w[RigLayout.ForearmL], w[RigLayout.HandL]), HumanoidPose.GoalElbow + 0.5f);
        }

        [Test]
        public void ThePointWandersWithTheScoreAndAShoveSwingsBack()
        {
            Assert.AreEqual(0.25f, ClashCoreRules.PointAlong(1f, 0f), 1e-5f);
            Assert.AreEqual(-0.25f, ClashCoreRules.PointAlong(-3f, 0f), 1e-5f);
            Assert.AreEqual(0.04f, ClashCoreRules.Shove, 1e-5f);
            Assert.Less(ClashCoreRules.ShoveAfter(ClashCoreRules.Shove, 0.3f), 0.004f, "the shove swings back");
            Assert.Greater(ClashCoreRules.Stand(2f), 0f);
            Assert.Less(ClashCoreRules.Stand(0.8f), 0f);
            Assert.AreEqual(0f, ClashCoreRules.Stand(ClashCoreRules.Apart), 1e-5f);
            Assert.Less(HandGoalRules.Reach(0.3f, 0.3f, 172f), 0.6f);
        }
    }
}
