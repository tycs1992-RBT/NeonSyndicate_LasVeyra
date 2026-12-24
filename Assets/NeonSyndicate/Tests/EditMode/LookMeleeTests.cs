using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The rules of close combat: chain endings, soft lock, parry, finishers and how a hit feels.</summary>
    public sealed class LookMeleeTests
    {
        private static readonly MeleeClass[] Classes = { MeleeClass.Fists, MeleeClass.Blade, MeleeClass.Blunt, MeleeClass.Katana, MeleeClass.Maul, MeleeClass.Gauntlet };

        [Test]
        public void EveryWeaponClassHasFourDifferentEndings()
        {
            foreach (MeleeClass c in Classes)
            {
                MeleeMove[] e = MeleeComboRules.Enders(c);
                Assert.AreEqual(4, e.Length, c.ToString());
                for (int i = 0; i < e.Length; i++)
                {
                    Assert.AreEqual(MoveKind.Heavy, e[i].Kind);
                    Assert.Greater(e[i].Damage, 1f);
                    Assert.LessOrEqual(e[i].Total, 1.2f, e[i].Name + " takes too long");
                    Assert.IsTrue(MeleeComboRules.IsEnder(c, e[i]));
                    for (int k = i + 1; k < e.Length; k++)
                    {
                        Assert.AreNotEqual(e[i].Name, e[k].Name);
                        Assert.AreNotEqual(e[i].Anim, e[k].Anim, c + ": two endings look the same");
                    }
                }
            }
        }

        [Test]
        public void TheCountOfLightHitsPicksTheEnding()
        {
            foreach (MeleeClass c in Classes)
            {
                MeleeMove[] e = MeleeComboRules.Enders(c);
                Assert.IsNull(MeleeComboRules.EnderFor(c, 0, 0));
                Assert.AreSame(e[0], MeleeComboRules.EnderFor(c, 1, 0));
                Assert.AreSame(e[1], MeleeComboRules.EnderFor(c, 2, 0));
                Assert.AreSame(e[2], MeleeComboRules.EnderFor(c, 3, 0));
                Assert.AreSame(e[2], MeleeComboRules.EnderFor(c, 6, 0));
                Assert.AreSame(e[3], MeleeComboRules.EnderFor(c, 0, 1));
                Assert.IsTrue(e[1].Knockdown, "the second ending throws the enemy up");
                Assert.GreaterOrEqual(e[2].Arc, 170f, "the third ending is wide");
            }
        }

        [Test]
        public void TheSoftLockFollowsTheStickAndKeepsItsTarget()
        {
            float ahead = MeleeComboRules.SoftScore(3f, 0f, 90f, true, false), side = MeleeComboRules.SoftScore(3f, 90f, 0f, true, false);
            Assert.Less(side, ahead, "the stick says more than the camera");
            Assert.Less(MeleeComboRules.SoftScore(2f, 10f, 0f, false, false), MeleeComboRules.SoftScore(4f, 10f, 0f, false, false));
            Assert.Less(MeleeComboRules.SoftScore(3f, 10f, 0f, false, true), MeleeComboRules.SoftScore(2.8f, 10f, 0f, false, false));
        }

        [Test]
        public void SwingsCloseTheGapButNotTheStreet()
        {
            MeleeMove light = MeleeMoves.Lights(MeleeClass.Katana)[0];
            Assert.AreEqual(light.Lunge, MeleeComboRules.Reach(light, -1f), 0.001f);
            Assert.AreEqual(2f, MeleeComboRules.Reach(light, 2f), 0.001f);
            Assert.LessOrEqual(MeleeComboRules.Reach(light, 9f), 2.7f);
        }

        [Test]
        public void HammeringTheGuardGivesNoParry()
        {
            Assert.IsTrue(MeleeComboRules.ParryArmed(10f, 5f));
            Assert.IsFalse(MeleeComboRules.ParryArmed(10f, 9.8f));
        }

        [Test]
        public void FinishersConnectInsideTheirBeatsAndStayShort()
        {
            foreach (MeleeClass c in Classes)
                for (int v = 0; v < 2; v++)
                    foreach (bool gun in new[] { false, true })
                        foreach (bool beast in new[] { false, true })
                        {
                            FinishBeat[] beats = MeleeComboRules.Finisher(c, gun, beast, v);
                            Assert.GreaterOrEqual(beats.Length, 1);
                            Assert.LessOrEqual(MeleeComboRules.Length(beats), 1.4f);
                            foreach (FinishBeat b in beats) Assert.Less(b.HitAt + 0.03f, b.Seconds - 0.1f);
                        }
            Assert.Greater(MeleeComboRules.FinishShare(false, false), 1f);
            Assert.Less(MeleeComboRules.FinishShare(true, true), 0.1f);
        }

        [Test]
        public void PausesStayBetweenFiftyAndAHundredAndTwentyMilliseconds()
        {
            foreach (MoveKind k in new[] { MoveKind.Light, MoveKind.Heavy, MoveKind.Running, MoveKind.Roll, MoveKind.Riposte })
                foreach (bool kill in new[] { false, true })
                {
                    float s = MeleeComboRules.Pause(k, kill, kill, false);
                    Assert.GreaterOrEqual(s, 0.05f);
                    Assert.LessOrEqual(s, 0.12f);
                    Assert.Less(MeleeComboRules.Pause(k, kill, kill, true), s);
                }
        }

        [Test]
        public void BodiesArePushedTheWayTheWeaponWent()
        {
            Vector3 away = Vector3.forward;
            Assert.Less(MeleeComboRules.HitDirection(away, MeleeAnim.SlashRight, false).x, -0.3f);
            Assert.Greater(MeleeComboRules.HitDirection(away, MeleeAnim.SlashRight, true).x, 0.3f);
            Assert.Greater(MeleeComboRules.HitDirection(away, MeleeAnim.Uppercut, false).y, 0.5f);
            Assert.Less(MeleeComboRules.HitDirection(away, MeleeAnim.Overhead, false).y, 0f);
            Assert.Greater(MeleeComboRules.HitDirection(away, MeleeAnim.Kick, false).z, 0.95f);
            foreach (MeleeAnim a in (MeleeAnim[])System.Enum.GetValues(typeof(MeleeAnim)))
            {
                Vector3 d = MeleeComboRules.HitDirection(new Vector3(3f, 1f, -2f), a, false);
                Assert.AreEqual(1f, d.magnitude, 0.001f);
                Assert.Greater(Vector3.Dot(d, new Vector3(3f, 0f, -2f).normalized), 0.3f, a + " must push away from the attacker");
            }
        }

        [Test]
        public void TheComboBonusHasALimit()
        {
            Assert.AreEqual(1f, MeleeComboRules.ComboBonus(0), 0.0001f);
            Assert.AreEqual(1.25f, MeleeComboRules.ComboBonus(500), 0.0001f);
        }

        [Test]
        public void NewPosesStayFiniteAndOnTheGround()
        {
            RigLayout rig = RigLayout.From(Appearance.Malik());
            foreach (MeleeAnim anim in new[] { MeleeAnim.Kick, MeleeAnim.RisingSlash })
                for (int two = 0; two < 2; two++)
                {
                    HumanoidPose pose = new HumanoidPose(rig);
                    for (int f = 0; f <= 60; f++)
                    {
                        PoseInput p = PoseInput.Idle();
                        p.AttackT = f / 60f;
                        p.AttackAnim = anim;
                        p.AttackWindup = 0.3f;
                        p.AttackActive = 0.18f;
                        p.TwoHanded = two == 1;
                        Check(pose, p, anim + " " + f);
                    }
                }
        }

        [Test]
        public void ReelingAndDazedBodiesStayFiniteInEveryDirection()
        {
            RigLayout rig = RigLayout.From(Appearance.Malik());
            Vector3[] dirs = { Vector3.forward, Vector3.back, Vector3.left, Vector3.right, Vector3.up, new Vector3(0.6f, -0.5f, -0.6f).normalized };
            foreach (Vector3 d in dirs)
                foreach (float power in new[] { 0.6f, 1.1f, 1.5f })
                {
                    HumanoidPose pose = new HumanoidPose(rig);
                    for (int f = 0; f <= 60; f++)
                    {
                        PoseInput p = PoseInput.Idle();
                        p.StaggerT = f / 60f;
                        p.StaggerDir = d;
                        p.StaggerPower = power;
                        Check(pose, p, d + " " + power + " " + f);
                    }
                }
        }

        private static void Check(HumanoidPose pose, PoseInput input, string what)
        {
            pose.Solve(ref input, 1f / 60f);
            for (int i = 0; i < pose.Local.Length; i++) Assert.IsTrue(TestData.Finite(pose.Local[i]), RigLayout.Names[i] + " at " + what);
            Assert.IsTrue(TestData.Finite(pose.HipsPosition), "hips at " + what);
            Quaternion[] rot;
            Vector3[] world = TestData.PoseWorld(pose, Vector3.zero, 0f, out rot);
            float low = Mathf.Min(world[RigLayout.FootL].y, world[RigLayout.FootR].y);
            Assert.Greater(low, 0.03f, "a foot sinks into the ground at " + what);
            Assert.Greater(world[RigLayout.Head].y, 0.9f, "the head drops too low at " + what);
        }
    }
}
