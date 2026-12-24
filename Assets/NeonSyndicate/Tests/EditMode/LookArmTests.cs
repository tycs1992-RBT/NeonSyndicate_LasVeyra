using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The four arm weapons: when they are earned, what they cost, what the shield stops, how they grow, and that every part file is there.</summary>
    public class LookArmTests
    {
        private static readonly ArmKind[] All = { ArmKind.Ember, ArmKind.Storm, ArmKind.Void, ArmKind.Glass };

        [Test]
        public void TheBladeIsThereFromTheStartOneMoreAfterEachChapterAndFreeRoamHasAll()
        {
            for (int done = 0; done <= 10; done++)
            {
                int count = 0;
                foreach (ArmKind k in All) if (ArmRules.Unlocked(k, done, false)) count++;
                Assert.AreEqual(Mathf.Min(done + 1, 4), count, "after " + done);
                Assert.AreEqual(count, ArmRules.Owned(done, false));
            }
            Assert.IsTrue(ArmRules.Unlocked(ArmKind.Ember, 0, false), "the blade is awake for the first duel");
            Assert.IsFalse(ArmRules.Unlocked(ArmKind.Storm, 0, false), "the second gauntlet wakes after the prologue");
            Assert.AreEqual(4, ArmRules.Owned(0, true));
            foreach (ArmKind k in All) Assert.IsTrue(ArmRules.Unlocked(k, 0, true));
        }

        [Test]
        public void EveryWeaponHasItsOwnFamilyMarkAndWords()
        {
            HashSet<string> families = new HashSet<string>();
            HashSet<ResonanceState> marks = new HashSet<ResonanceState>();
            foreach (ArmKind k in All)
            {
                families.Add(ArmRules.Family(k));
                marks.Add(ArmRules.Mark(k));
                Assert.Greater(ArmRules.Names[(int)k].Length, 3);
                Assert.Less(ArmRules.Blurbs[(int)k].Length, 60, "fits in the wheel");
                Assert.Less(ArmRules.Lessons[(int)k].Length, 150, "fits on the card");
            }
            Assert.AreEqual(4, families.Count);
            Assert.AreEqual(4, marks.Count);
            Assert.IsFalse(marks.Contains(ResonanceState.None));
        }

        [Test]
        public void AFullEnergyBarPaysForSeveralUsesAndAFollowUpIsCheaper()
        {
            foreach (ArmKind k in All)
            {
                float cost = ArmRules.Cost(k, 1f, false);
                Assert.Greater(cost, 0f);
                Assert.LessOrEqual(cost, 25f, k + " is not dearer than a power");
                Assert.LessOrEqual(ArmRules.Cost(k, 1f, true), cost);
                Assert.Greater(ArmRules.Cooldown(k, 1f), 0.4f);
                Assert.Less(ArmRules.Cooldown(k, 1f), 5f);
            }
            Assert.Less(ArmRules.Cost(ArmKind.Storm, 0f, false), ArmRules.Cost(ArmKind.Storm, 1f, false));
        }

        [Test]
        public void HoldingTheCannonLongerHitsHarderAndJumpsFurther()
        {
            Assert.AreEqual(0f, ArmRules.Charge(0.1f), "a tap is a small bolt");
            Assert.AreEqual(1f, ArmRules.Charge(ArmRules.FullCharge), 0.001f);
            float last = 0f;
            for (float t = 0f; t < 1.6f; t += 0.1f)
            {
                float damage = ArmRules.BoltDamage(ArmRules.Charge(t));
                Assert.GreaterOrEqual(damage, last);
                last = damage;
            }
            Assert.AreEqual(0, ArmRules.Jumps(0f));
            Assert.AreEqual(3, ArmRules.Jumps(1f));
            Assert.Less(ArmRules.JumpDamage(1f, 0), ArmRules.BoltDamage(1f));
            Assert.Less(ArmRules.JumpDamage(1f, 2), ArmRules.JumpDamage(1f, 1));
        }

        [Test]
        public void ThreeCutsLeftRightOverheadAndTheLastIsTheHeaviest()
        {
            Assert.AreEqual(3, ArmRules.Slashes.Length);
            Assert.AreEqual(MeleeAnim.SlashRight, ArmRules.Slashes[0].Anim);
            Assert.AreEqual(MeleeAnim.SlashLeft, ArmRules.Slashes[1].Anim);
            Assert.AreEqual(MeleeAnim.Overhead, ArmRules.Slashes[2].Anim);
            foreach (ArmSlash s in ArmRules.Slashes)
            {
                Assert.Less(s.Windup + s.Active, 1f);
                Assert.LessOrEqual(s.Damage, ArmRules.Slashes[2].Damage);
                Assert.LessOrEqual(s.Poise, ArmRules.Slashes[2].Poise);
            }
        }

        [Test]
        public void TheShieldStopsTheFrontButNotTheBackNorAFall()
        {
            Vector3 ahead = Vector3.forward;
            Assert.IsTrue(ArmRules.Frontal(ahead, Vector3.back), "a bullet that flies at his face");
            Assert.IsTrue(ArmRules.Frontal(ahead, new Vector3(-0.7f, -0.4f, -0.7f)), "from the front right and above");
            Assert.IsFalse(ArmRules.Frontal(ahead, Vector3.forward), "a shot in the back");
            Assert.IsFalse(ArmRules.Frontal(ahead, new Vector3(1f, 0f, 0.2f)), "from behind on the left");
            Assert.AreEqual(0f, ArmRules.PastShield(DamageType.Bullet, false));
            Assert.AreEqual(0f, ArmRules.PastShield(DamageType.Melee, false));
            Assert.Less(ArmRules.PastShield(DamageType.Explosion, false), 0.5f);
            Assert.AreEqual(1f, ArmRules.PastShield(DamageType.Fall, false));
            Assert.AreEqual(1f, ArmRules.PastShield(DamageType.Vehicle, false));
            Assert.AreEqual(0.5f, ArmRules.PastShield(DamageType.Melee, true), "a blow nobody can block still hurts by half");
            Assert.AreEqual(1f, ArmRules.PastShield(DamageType.Fall, true));
            Assert.AreEqual(1f, ArmRules.Cracks(ArmRules.ShieldStrength * 2f));
        }

        [Test]
        public void ThePunchStopsAtArmsLengthAndTheSlamPullsInwards()
        {
            Assert.AreEqual(0f, ArmRules.Lunge(0.8f, true));
            Assert.AreEqual(ArmRules.LungeLength, ArmRules.Lunge(20f, true));
            Assert.Greater(ArmRules.Lunge(0f, false), 3f);
            Vector3 pull = ArmRules.Pull(Vector3.zero, new Vector3(4f, 0f, 0f));
            Assert.Less(pull.x, -1f);
            Assert.Greater(pull.y, 0f);
            Assert.Less(pull.magnitude, 11f);
            Assert.AreEqual(0f, ArmRules.Pull(Vector3.zero, new Vector3(0.1f, 0f, 0f)).x, 0.001f);
        }

        [Test]
        public void TheWheelHasOneQuarterForEach()
        {
            Assert.AreEqual(0, ArmRules.Pick(0f, 1f, 0.5f, 3));
            Assert.AreEqual(1, ArmRules.Pick(1f, 0f, 0.5f, 3));
            Assert.AreEqual(2, ArmRules.Pick(0f, -1f, 0.5f, 3));
            Assert.AreEqual(3, ArmRules.Pick(-1f, 0f, 0.5f, 0));
            Assert.AreEqual(0, ArmRules.Pick(-0.3f, 1f, 0.5f, 2), "a little left of up is still up");
            Assert.AreEqual(2, ArmRules.Pick(0.1f, 0.1f, 0.5f, 2), "the middle keeps the old pick");
        }

        [Test]
        public void EveryPieceGrowsFromNothingToFullSizeOneAfterAnother()
        {
            foreach (ArmKind k in All)
            {
                ArmPiece[] pieces = LookArmRules.Pieces(k);
                Assert.Greater(pieces.Length, 2);
                float last = -1f;
                foreach (ArmPiece p in pieces)
                {
                    Assert.AreEqual(Vector3.zero, LookArmRules.Size(p, 0f), p.Part);
                    Assert.AreEqual(1f, LookArmRules.Size(p, 1f).y, 0.001f, p.Part);
                    Assert.AreEqual(1f, LookArmRules.Size(p, 1f).x, 0.001f, p.Part);
                    Assert.Greater(p.To, p.From);
                    Assert.LessOrEqual(p.To, 1f);
                    if (p.Bone == pieces[0].Bone) Assert.GreaterOrEqual(p.From, last, p.Part + " waits for the one before");
                    if (p.Bone == pieces[0].Bone) last = p.From;
                    for (float g = 0f; g <= 1f; g += 0.05f) Assert.Less(LookArmRules.Size(p, g).y, 1.15f, p.Part + " does not swell");
                }
            }
        }

        [Test]
        public void EverySoundIsCleanLoudEnoughAndEndsQuietly()
        {
            for (int i = 0; i < (int)ArmSounds.Clip.Count; i++)
            {
                ArmSounds.Clip clip = (ArmSounds.Clip)i;
                float[] b = ArmSounds.Make(clip);
                float peak = 0f, sum = 0f;
                for (int s = 0; s < b.Length; s++)
                {
                    Assert.IsFalse(float.IsNaN(b[s]) || float.IsInfinity(b[s]), clip.ToString());
                    peak = Mathf.Max(peak, Mathf.Abs(b[s]));
                    sum += b[s] * b[s];
                }
                Assert.AreEqual(0.9f, peak, 0.02f, clip + " peak");
                Assert.Greater(Mathf.Sqrt(sum / b.Length), 0.015f, clip + " has a body");
                Assert.Less(Mathf.Abs(b[b.Length - 1]), 0.08f, clip + " does not click at its end");
            }
        }

        [Test]
        public void EveryPartFileIsThereReadableAndNotTooHeavy()
        {
            string kit = Kit();
            if (kit == null) Assert.Ignore("no project folder next to the tests");
            foreach (ArmKind k in All)
            {
                int near = 0;
                foreach (ArmPiece p in LookArmRules.Pieces(k)) near += Points(Path.Combine(kit, p.Part + ".bytes"));
                if (k == ArmKind.Glass) near += Points(Path.Combine(kit, LookArmRules.Disc + ".bytes"));
                Assert.Less(near, 16000, k + " near level");
                Assert.Greater(near, 4000, k + " near level");
            }
        }

        /// <summary>Checks the head of an LKM1 file and gives back the points of its near level.</summary>
        private static int Points(string path)
        {
            Assert.IsTrue(File.Exists(path), path);
            byte[] b = File.ReadAllBytes(path);
            Assert.AreEqual("LKM1", Encoding.ASCII.GetString(b, 0, 4), path);
            Assert.AreEqual(3, System.BitConverter.ToInt32(b, 4), path + " has three levels");
            int points = System.BitConverter.ToInt32(b, 8);
            Assert.Less(points, 65535, path);
            Assert.Greater(points, 50, path);
            return points;
        }

        private static string Kit()
        {
            string[] roots = { System.Environment.GetEnvironmentVariable("NS_STAGE"), Directory.GetCurrentDirectory(), TestContext.CurrentContext.TestDirectory };
            foreach (string root in roots)
            {
                for (DirectoryInfo d = string.IsNullOrEmpty(root) ? null : new DirectoryInfo(root); d != null; d = d.Parent)
                {
                    string kit = Path.Combine(d.FullName, "Assets", "NeonSyndicate", "Resources", "Look", "Kit");
                    if (File.Exists(Path.Combine(kit, "arm_ember_blade.bytes"))) return kit;
                }
            }
            return null;
        }
    }
}
