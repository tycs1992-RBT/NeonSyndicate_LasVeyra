using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The bodies of the five answers (guard, parry and the one who is parried, catch, clash and its two ends), solved with
    /// the real pose solver: both feet stay on the ground, no arm is longer than itself, every blend starts and ends at
    /// rest, and each pose is the pose its name promises. Also the small rules that time them.
    /// </summary>
    public sealed class FormPoseAnswersTests
    {
        private const float Dt = 1f / 120f;

        private static PoseInput Input()
        {
            PoseInput p = PoseInput.Idle();
            p.Ready = 1f;
            p.Form1 = (int)ArmKind.Ember + 1;
            return p;
        }

        private static HumanoidPose Fresh(RigLayout layout)
        {
            HumanoidPose pose = new HumanoidPose(layout);
            for (int i = 0; i < 240; i++)
            {
                PoseInput p = Input();
                pose.Solve(ref p, Dt);
            }
            return pose;
        }

        private static Vector3[] World(HumanoidPose pose)
        {
            Quaternion[] rot;
            return TestData.PoseWorld(pose, Vector3.zero, 0f, out rot);
        }

        /// <summary>Plays a pose as the game does, from one age to another; released below 0 holds it.</summary>
        private static void Play(HumanoidPose pose, AnswerPose kind, float from, float to, float released, float phase)
        {
            for (float t = from; t < to - 1e-5f; t += Dt)
            {
                PoseInput p = Input();
                pose.AnswerKind = (int)kind;
                pose.AnswerPhase = phase;
                pose.AnswerWeight = AnswerPoseRules.Weight(kind, t + Dt, released);
                pose.Solve(ref p, Dt);
            }
        }

        private static Vector3[] Held(RigLayout layout, AnswerPose kind, float phase)
        {
            HumanoidPose pose = Fresh(layout);
            Play(pose, kind, 0f, 0.9f, -1f, phase);
            return World(pose);
        }

        [Test]
        public void EveryAnswerPoseHasItsKey()
        {
            for (int k = 1; k < (int)AnswerPose.Count; k++)
            {
                Assert.IsTrue(FormPoseBook.Answer((AnswerPose)k, 0f).HasL, (AnswerPose)k + " has no pose");
                Assert.IsTrue(FormPoseBook.Answer((AnswerPose)k, 1f).HasL, (AnswerPose)k + " has no second pose");
            }
            Assert.IsFalse(FormPoseBook.Answer(AnswerPose.None, 0f).HasL);
            Assert.IsTrue(FormPoseBook.AnswerHasSecond(AnswerPose.Catch));
            Assert.IsTrue(FormPoseBook.AnswerHasSecond(AnswerPose.ClashSkid));
            Assert.IsFalse(FormPoseBook.AnswerHasSecond(AnswerPose.Guard));
        }

        [Test]
        public void BothFeetStayOnTheGroundAndNoArmIsLongerThanItself()
        {
            RigLayout layout = RigLayout.From(Appearance.Malik());
            float armL = layout.Local[RigLayout.ForearmL].magnitude + layout.Local[RigLayout.HandL].magnitude;
            float armR = layout.Local[RigLayout.ForearmR].magnitude + layout.Local[RigLayout.HandR].magnitude;
            for (int k = 1; k < (int)AnswerPose.Count; k++)
                for (int ph = 0; ph <= 1; ph++)
                {
                    AnswerPose kind = (AnswerPose)k;
                    HumanoidPose pose = Fresh(layout);
                    Vector3[] rest = World(pose);
                    for (float t = 0f; t < 0.9f; t += Dt)
                    {
                        Play(pose, kind, t, t + Dt, -1f, ph);
                        Vector3[] w = World(pose);
                        string at = kind + " phase " + ph + " at " + t.ToString("0.00") + " s";
                        for (int i = 0; i < w.Length; i++) Assert.IsTrue(TestData.Finite(w[i]), at + ": bone " + i + " is not a number");
                        Assert.LessOrEqual((w[RigLayout.HandL] - w[RigLayout.UpperArmL]).magnitude, armL + 0.005f, at + ": the left arm is stretched past its bones");
                        Assert.LessOrEqual((w[RigLayout.HandR] - w[RigLayout.UpperArmR]).magnitude, armR + 0.005f, at + ": the right arm is stretched past its bones");
                        Assert.GreaterOrEqual(w[RigLayout.FootL].y, rest[RigLayout.FootL].y - 0.02f, at + ": the left foot is under the ground");
                        Assert.GreaterOrEqual(w[RigLayout.FootR].y, rest[RigLayout.FootR].y - 0.02f, at + ": the right foot is under the ground");
                        Assert.Greater(w[RigLayout.HandL].y, 0.02f, at + ": the left hand is under the ground");
                        Assert.Greater(w[RigLayout.HandR].y, 0.02f, at + ": the right hand is under the ground");
                        if (t < 0.6f) continue;
                        // Once the step into the pose is done both feet stand.
                        Assert.AreEqual(rest[RigLayout.FootL].y, w[RigLayout.FootL].y, 0.02f, at + ": the left foot is off the ground");
                        Assert.AreEqual(rest[RigLayout.FootR].y, w[RigLayout.FootR].y, 0.02f, at + ": the right foot is off the ground");
                    }
                }
        }

        [Test]
        public void EveryBlendStartsAndEndsAtRest()
        {
            RigLayout layout = RigLayout.From(Appearance.Malik());
            for (int k = 1; k < (int)AnswerPose.Count; k++)
            {
                AnswerPose kind = (AnswerPose)k;
                Assert.AreEqual(0f, AnswerPoseRules.Weight(kind, 0f, -1f), 1e-5f, kind + " does not start at rest");
                Assert.AreEqual(1f, AnswerPoseRules.Weight(kind, AnswerPoseRules.In(kind), -1f), 1e-4f, kind + " is not whole after its way in");
                Assert.AreEqual(0f, AnswerPoseRules.Weight(kind, 0.9f + AnswerPoseRules.Out(kind), 0.9f), 1e-4f, kind + " does not end at rest");
                float was = 0f;
                for (float t = 0f; t <= AnswerPoseRules.In(kind) + 1e-4f; t += 0.005f)
                {
                    float w = AnswerPoseRules.Weight(kind, t, -1f);
                    Assert.GreaterOrEqual(w, was - 1e-5f, kind + " goes back on its way in");
                    Assert.LessOrEqual(w, 1f + 1e-5f);
                    was = w;
                }
                if (AnswerPoseRules.Hold(kind) > 0f)
                {
                    // A pose with a time of its own lets go by itself.
                    Assert.AreEqual(0f, AnswerPoseRules.Weight(kind, 0f), 1e-5f);
                    Assert.AreEqual(1f, AnswerPoseRules.Weight(kind, AnswerPoseRules.In(kind) + AnswerPoseRules.Hold(kind) * 0.5f), 1e-4f);
                    Assert.AreEqual(0f, AnswerPoseRules.Weight(kind, AnswerPoseRules.Length(kind)), 1e-4f);
                }

                HumanoidPose pose = Fresh(layout);
                Vector3[] rest = World(pose);
                // The blend itself has no jump at its start: a thousandth of a second in, next to nothing of the pose shows.
                Assert.Less(AnswerPoseRules.Weight(kind, 0.001f, -1f), 0.05f, kind + " jumps at its start");
                Play(pose, kind, 0f, 0.9f, -1f, 1f);
                Play(pose, kind, Dt, 0.9f, -1f, 1f);
                Play(pose, kind, 0.9f, 0.9f + AnswerPoseRules.Out(kind) + 0.8f, 0.9f, 1f);
                for (int i = 0; i < 60; i++)
                {
                    PoseInput p = Input();
                    pose.AnswerKind = 0;
                    pose.AnswerWeight = 0f;
                    pose.Solve(ref p, Dt);
                }
                Vector3[] end = World(pose);
                Assert.Less((end[RigLayout.HandL] - rest[RigLayout.HandL]).magnitude, 0.05f, kind + ": the left hand does not come back to rest");
                Assert.Less((end[RigLayout.HandR] - rest[RigLayout.HandR]).magnitude, 0.05f, kind + ": the right hand does not come back to rest");
                Assert.Less((end[RigLayout.Hips] - rest[RigLayout.Hips]).magnitude, 0.04f, kind + ": the hips do not come back to rest");
            }
        }

        [Test]
        public void EachPoseIsWhatItsNameSays()
        {
            RigLayout layout = RigLayout.From(Appearance.Malik());
            Vector3[] rest = World(Fresh(layout));

            // Guard: the off forearm lies across the body at the height of the chest, in front of it, and the knees are bent.
            Vector3[] guard = Held(layout, AnswerPose.Guard, 0f);
            Assert.Greater(guard[RigLayout.HandL].z, guard[RigLayout.Chest].z + 0.2f, "guard: the off hand is not in front of the chest");
            Assert.Greater(guard[RigLayout.HandL].x, guard[RigLayout.UpperArmL].x + 0.1f, "guard: the forearm does not cross the body");
            Assert.AreEqual(guard[RigLayout.Chest].y, guard[RigLayout.HandL].y, 0.3f, "guard: the forearm is not at chest height");
            Assert.Less(guard[RigLayout.Hips].y, rest[RigLayout.Hips].y - 0.04f, "guard: the knees are not bent");

            // Parry: the off arm is thrown outwards, to his left.
            Vector3[] parry = Held(layout, AnswerPose.Parry, 0f);
            Assert.Less(parry[RigLayout.HandL].x, parry[RigLayout.UpperArmL].x - 0.3f, "parry: the arm does not go outwards");

            // Parried: the weapon arm is thrown wide and high, the chest opens backwards.
            Vector3[] parried = Held(layout, AnswerPose.Parried, 0f);
            Assert.Greater(parried[RigLayout.HandR].x, parried[RigLayout.UpperArmR].x + 0.25f, "parried: the weapon arm is not thrown wide");
            Assert.Greater(parried[RigLayout.HandR].y, parried[RigLayout.UpperArmR].y, "parried: the weapon arm is not thrown up");

            // Catch: the off hand reaches half a metre out in front; loaded it is held away from the body, to the side.
            Vector3[] reach = Held(layout, AnswerPose.Catch, 0f);
            Assert.GreaterOrEqual(reach[RigLayout.HandL].z - reach[RigLayout.UpperArmL].z, AnswerFeel.CatchReach - 0.02f, "catch: the hand does not reach half a metre");
            Vector3[] loaded = Held(layout, AnswerPose.Catch, 1f);
            Assert.Less(loaded[RigLayout.HandL].x, loaded[RigLayout.UpperArmL].x - 0.15f, "catch: the loaded arm is not held away from the body");
            Assert.AreEqual(rest[RigLayout.Hips].y, loaded[RigLayout.Hips].y, 0.03f, "catch: the loaded arm must not bend the legs");
            Assert.AreEqual(1f, AnswerPoseRules.OpenPalm(AnswerPose.Catch, 0f), 1e-5f);
            Assert.AreEqual(0f, AnswerPoseRules.OpenPalm(AnswerPose.Catch, 1f), 1e-5f);
            Assert.AreEqual(1f, AnswerPoseRules.ArmOnly(AnswerPose.Catch, 1f), 1e-5f);
            Assert.AreEqual(0f, AnswerPoseRules.ArmOnly(AnswerPose.Guard, 1f), 1e-5f);

            // Clash: low, the main fist far forward.
            Vector3[] brace = Held(layout, AnswerPose.Clash, 0f);
            Assert.Less(brace[RigLayout.Hips].y, rest[RigLayout.Hips].y - 0.15f, "clash: he is not low");
            Assert.Greater(brace[RigLayout.HandR].z, brace[RigLayout.Hips].z + 0.6f, "clash: the main fist is not forward");

            // Lost: lower still, one hand down by the ground. Thrown: both arms open, the chest behind the hips.
            Vector3[] skid = Held(layout, AnswerPose.ClashSkid, 1f);
            Assert.Less(skid[RigLayout.Hips].y, brace[RigLayout.Hips].y - 0.15f, "skid: he is not lower than in the clash");
            Assert.Less(skid[RigLayout.HandL].y, 0.2f, "skid: the hand is not at the ground");
            Vector3[] thrown = Held(layout, AnswerPose.ClashThrown, 1f);
            Assert.Greater(thrown[RigLayout.HandR].x - thrown[RigLayout.HandL].x, 1.1f, "thrown: the arms are not open");
            Assert.Less(thrown[RigLayout.Chest].z, thrown[RigLayout.Hips].z, "thrown: the chest is not thrown back");
        }

        [Test]
        public void TheRulesOfThePaneTheGreyAndTheLostLight()
        {
            Assert.AreEqual(0.8f, AnswerFeel.GuardWide, 1e-5f);
            Assert.AreEqual(1.1f, AnswerFeel.GuardTall, 1e-5f);
            Assert.AreEqual(AnswerFeel.GuardPush, AnswerFeel.GuardSpring(0f), 1e-4f, "the pane is pushed back a hand's width at the blow");
            Assert.AreEqual(0f, AnswerFeel.GuardSpring(AnswerFeel.GuardSpringSeconds), 1e-5f);
            for (float t = 0f; t < AnswerFeel.GuardSpringSeconds; t += 0.01f) Assert.LessOrEqual(Mathf.Abs(AnswerFeel.GuardSpring(t)), AnswerFeel.GuardPush + 1e-5f);
            Assert.AreEqual(0f, AnswerFeel.GuardCrack(0f), 1e-5f);
            Assert.AreEqual(1f, AnswerFeel.GuardCrack(AnswerFeel.GuardCrackSeconds), 1e-5f);

            Assert.AreEqual(0f, AnswerFeel.SlipGrey(0f, 0.5f, false), 1e-5f);
            Assert.AreEqual(1f, AnswerFeel.SlipGrey(AnswerFeel.SlipGreyIn, 0.5f, false), 1e-4f, "the colour is gone within 0.08 s");
            Assert.AreEqual(1f, AnswerFeel.SlipGrey(0.5f, 0.5f, false), 1e-4f);
            Assert.AreEqual(0f, AnswerFeel.SlipGrey(0.5f + AnswerFeel.SlipGreyOut, 0.5f, false), 1e-5f, "the colour is back within 0.35 s");
            Assert.AreEqual(0.5f, AnswerFeel.SlipGrey(0.3f, 0.5f, true), 1e-4f, "reduced effects take half");
            Assert.AreEqual(FarBodyRules.SlipKeep, PostGrade.SlipSaturation, 1e-5f);
            Assert.AreEqual(3, AnswerFeel.SlipGhosts, "three dark after-images");
            Assert.AreEqual(0.45f, AnswerFeel.SlipGhostFade, 1e-5f, "gone in 0.45 s");

            Assert.AreEqual(1f, AnswerFeel.OwnLight(-1f), 1e-5f);
            Assert.AreEqual(AnswerFeel.ClashLostLight, AnswerFeel.OwnLight(0.5f), 1e-5f, "his light is a fifth for a second");
            Assert.AreEqual(0.2f, AnswerFeel.ClashLostLight, 1e-5f);
            Assert.AreEqual(1f, AnswerFeel.OwnLight(AnswerFeel.ClashLostSeconds + 0.3f), 1e-5f);
            Assert.AreEqual(2f, AnswerFeel.ClashEnd(false, false).Throw, 1e-5f, "a lost clash slides him two metres");
            Assert.AreEqual(0.16f, AnswerFeel.ClashHalf, 1e-5f);
            Assert.LessOrEqual(AnswerFeel.ClashStar, 0.3f);
        }
    }
}
