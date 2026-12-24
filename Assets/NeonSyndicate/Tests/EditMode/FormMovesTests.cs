using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The far moves and off hand specials of the eight newer forms of the gauntlets: every form has its own, its numbers stay near the first four, and the small rules of bow, fans and hook hold.</summary>
    public class FormMovesTests
    {
        private static float PerSecond(ArmKind k) { return FormMoveRules.OneEnemy(k) / FormMoveRules.Of(k).Wait; }

        [Test]
        public void EveryNewerFormHasItsOwnFarMove()
        {
            HashSet<string> names = new HashSet<string>();
            for (int i = 0; i < GauntletRules.Forms; i++)
            {
                ArmKind k = (ArmKind)i;
                Assert.AreEqual(i >= 4, FormMoveRules.Has(k), GauntletRules.Names[i]);
                if (i < 4) continue;
                FormFar f = FormMoveRules.Of(k);
                Assert.IsFalse(string.IsNullOrEmpty(f.Name), GauntletRules.Names[i]);
                Assert.IsTrue(names.Add(f.Name), "two forms share the far move " + f.Name);
                Assert.That(f.Reach, Is.InRange(5f, 60f), f.Name);
                Assert.That(f.Cost, Is.InRange(4f, 12f), f.Name);
                Assert.That(f.Wait, Is.InRange(1f, 3f), f.Name);
                Assert.Greater(f.Whole, f.At, f.Name);
                Assert.GreaterOrEqual(f.Hits, 1, f.Name);
            }
        }

        [Test]
        public void FarDamageStaysNearTheFirstFour()
        {
            // The first four, to one enemy for each second of their cooldown: the wave, the full bolt, the punch, the pane there and back.
            float[] old =
            {
                ArmRules.WaveDamage / ArmRules.Cooldown(ArmKind.Ember, 0f), ArmRules.BoltDamage(1f) / (ArmRules.FullCharge + ArmRules.Cooldown(ArmKind.Storm, 1f)),
                ArmRules.PunchDamage / ArmRules.Cooldown(ArmKind.Void, 0f), 2f * ArmRules.DiscDamage / ArmRules.Cooldown(ArmKind.Glass, 0f)
            };
            float least = Mathf.Min(Mathf.Min(old[0], old[1]), Mathf.Min(old[2], old[3])), most = Mathf.Max(Mathf.Max(old[0], old[1]), Mathf.Max(old[2], old[3]));
            float crowd = 0f, single = 0f;
            int crowds = 0, singles = 0;
            for (int i = 4; i < GauntletRules.Forms; i++)
            {
                ArmKind k = (ArmKind)i;
                float each = k == ArmKind.GlassBow ? FormMoveRules.ArrowDamage(1f) / (FormMoveRules.DrawSeconds + FormMoveRules.ArrowWait(1f)) : PerSecond(k);
                Assert.That(each, Is.InRange(least * 0.6f, most * 1.5f), GauntletRules.Names[i]);
                if (FormMoveRules.Of(k).Crowd) { crowd += each; crowds++; }
                else { single += each; singles++; }
            }
            Assert.AreEqual(4, crowds);
            Assert.AreEqual(4, singles);
            Assert.Less(crowd / crowds, single / singles, "a crowd form does less to one enemy than a form made for one");
            // A tapped arrow is no better than a tapped bolt.
            Assert.LessOrEqual(FormMoveRules.ArrowDamage(0f) / FormMoveRules.ArrowWait(0f), ArmRules.BoltDamage(0f) / ArmRules.Cooldown(ArmKind.Storm, 0f) + 0.01f);
        }

        [Test]
        public void EveryFormHasItsOwnSpecial()
        {
            HashSet<string> names = new HashSet<string>();
            for (int i = 0; i < GauntletRules.Forms; i++)
            {
                HandSpecial row = SpecialRules.Of((ArmKind)i);
                Assert.IsTrue(names.Add(row.Name), "two forms share the special " + row.Name);
                Assert.That(row.Text.Length, Is.InRange(8, 48), row.Name);
                Assert.That(row.Damage, Is.InRange(18f, 64f), row.Name);
                Assert.That(row.Cost, Is.InRange(7f, 12f), row.Name);
                Assert.That(row.Wait, Is.InRange(4.5f, 7.5f), row.Name);
                Assert.Greater(row.Whole, row.At, row.Name);
                if (i < 4) continue;
                HandSpecial family = SpecialRules.Of((ArmKind)(i % 4));
                Assert.IsTrue(row.Anim != family.Anim || !Mathf.Approximately(row.Reach, family.Reach) || !Mathf.Approximately(row.Damage, family.Damage), row.Name + " is its family's special again");
            }
        }

        [Test]
        public void BowDrawsCostsAndPierces()
        {
            Assert.AreEqual(0f, FormMoveRules.Draw(0f));
            Assert.AreEqual(0f, FormMoveRules.Draw(FormMoveRules.DrawFrom));
            Assert.AreEqual(1f, FormMoveRules.Draw(FormMoveRules.DrawSeconds));
            Assert.IsFalse(FormMoveRules.Pierces(0.5f));
            Assert.IsTrue(FormMoveRules.Pierces(1f));
            float last = 0f;
            for (int i = 0; i <= 10; i++)
            {
                float damage = FormMoveRules.ArrowDamage(i / 10f);
                Assert.Greater(damage, last);
                last = damage;
            }
            Assert.AreEqual(FormMoveRules.Of(ArmKind.GlassBow).Damage, FormMoveRules.ArrowDamage(1f), 0.001f);
            Assert.Less(FormMoveRules.ArrowCost(0f), FormMoveRules.ArrowCost(1f));
            Assert.AreEqual(0.55f, FormMoveRules.Weak, 0.0001f);
        }

        [Test]
        public void FansLeaveAndComeHome()
        {
            Assert.AreEqual(0f, FormMoveRules.FanPoint(0f, 1f, 9f).magnitude, 0.001f);
            Assert.AreEqual(0f, FormMoveRules.FanPoint(1f, 1f, 9f).magnitude, 0.001f);
            Vector2 far = FormMoveRules.FanPoint(0.5f, 1f, 9f);
            Assert.AreEqual(9f, far.y, 0.001f);
            Assert.AreEqual(0f, far.x, 0.001f);
            Vector2 right = FormMoveRules.FanPoint(0.25f, 1f, 9f), left = FormMoveRules.FanPoint(0.25f, -1f, 9f);
            Assert.Greater(right.x, 0.5f);
            Assert.AreEqual(-right.x, left.x, 0.001f);
            Assert.AreEqual(right.y, left.y, 0.001f);
        }

        [Test]
        public void HookWhipAndLeapChooseWhoMoves()
        {
            Assert.IsTrue(FormMoveRules.HookBrings(0.4f, false));
            Assert.IsFalse(FormMoveRules.HookBrings(0.4f, true));
            Assert.IsFalse(FormMoveRules.HookBrings(2f, false));
            Assert.IsTrue(FormMoveRules.WhipDrags(0.4f, false));
            Assert.IsFalse(FormMoveRules.WhipDrags(1.5f, false));
            Assert.AreEqual(0f, FormMoveRules.Leap(0.5f, true, 1f, 8f));
            Assert.AreEqual(4f, FormMoveRules.Leap(5f, true, 1f, 8f), 0.001f);
            Assert.AreEqual(8f, FormMoveRules.Leap(30f, true, 1f, 8f), 0.001f);
            Assert.Greater(FormMoveRules.Leap(0f, false, 1f, 8f), 0f);
        }

        [Test]
        public void EveryFormSoundsItsOwn()
        {
            for (int what = 0; what < 4; what++)
                for (int a = 0; a < GauntletRules.Forms; a++)
                    for (int b = a + 1; b < GauntletRules.Forms; b++)
                    {
                        ArmSounds.FormSound x = ArmSounds.Recipe((ArmKind)a, what), y = ArmSounds.Recipe((ArmKind)b, what);
                        bool same = x.A == y.A && x.B == y.B && Mathf.Abs(x.PitchA - y.PitchA) < 0.08f;
                        Assert.IsFalse(same, GauntletRules.Names[a] + " and " + GauntletRules.Names[b] + " sound alike for " + what);
                    }
        }

        [Test]
        public void CloseReachFitsTheShapeOnTheArm()
        {
            for (int i = 0; i < GauntletRules.Forms; i++)
            {
                ArmKind k = (ArmKind)i;
                MeleeMove first = GauntletMoves.Lights(GauntletMoves.ClassOf(k), 1)[0];
                // Reach is the tip of the form past the elbow, plus the upper arm, the turn of the body and a step.
                Assert.That(first.Range - LookArmRules.Tip(k), Is.InRange(0.4f, 1.6f), GauntletRules.Names[i]);
            }
        }

        [Test]
        public void MasteryReachesAllTwelve()
        {
            for (int i = 0; i < GauntletRules.Forms; i++)
            {
                ArmKind k = (ArmKind)i;
                MeleeClass c = GauntletMoves.ClassOf(k);
                Assert.Greater(GauntletMoves.Lights(c, 2).Length, GauntletMoves.Lights(c, 1).Length, GauntletRules.Names[i] + ": level 2 makes the light chain longer");
                Assert.Greater(GauntletMoves.Heavy(c).ChargeMax, 0f, GauntletRules.Names[i] + ": the heavy hit can be charged (levels 3 and 5 hang on it)");
                for (int level = 1; level <= GauntletRules.MasteryLevels; level++)
                    Assert.AreEqual(level - 1, LookArmRules.Ranks(GauntletRules.Family(k), level).Length, GauntletRules.Names[i] + ": one more cluster for each level");
            }
        }
    }
}
