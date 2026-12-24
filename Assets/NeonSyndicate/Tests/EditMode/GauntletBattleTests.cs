using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The crystal gauntlets in a fight: every form has a full set of moves, marks fill at the right pace, the quick buttons and the form wheel find their targets, and a broken save is repaired.</summary>
    public class GauntletBattleTests
    {
        [Test]
        public void EveryFormHasAFullAndQuickSetOfMoves()
        {
            for (int i = 0; i < GauntletRules.Forms; i++)
            {
                ArmKind k = (ArmKind)i;
                MeleeClass c = GauntletMoves.ClassOf(k);
                Assert.IsTrue(GauntletMoves.Is(c), k.ToString());
                Assert.AreEqual(k, GauntletMoves.FormOf(c));
                MeleeMove[] one = GauntletMoves.Lights(c, 1), two = GauntletMoves.Lights(c, 2);
                Assert.GreaterOrEqual(one.Length, k == ArmKind.EmberMaul ? 2 : 3, k + " has a chain (the maul has two great swings)");
                Assert.AreEqual(one.Length + 1, two.Length, "mastery level 2 makes the chain of " + k + " longer");
                Assert.Greater(GauntletMoves.BaseDamage(k), 5f);
                List<MeleeMove> all = new List<MeleeMove>(two) { MeleeMoves.Heavy(c), MeleeMoves.Running(c), MeleeMoves.RollAttack(c), MeleeMoves.Riposte(c), GauntletMoves.InAir(c, false), GauntletMoves.InAir(c, true) };
                all.AddRange(MeleeComboRules.Enders(c));
                foreach (MeleeMove m in all)
                {
                    Assert.IsNotNull(m, k.ToString());
                    Assert.Greater(m.Range, 0.8f, k + " " + m.Name);
                    Assert.Greater(m.Total, 0.15f, k + " " + m.Name);
                    // Every move can be broken off as soon as its hit is out.
                    Assert.LessOrEqual(CombatResponse04G.DefenseTime(m, c), m.Windup + m.Active + 0.001f, k + " " + m.Name);
                }
                Assert.Greater(MeleeMoves.Heavy(c).ChargeMax, 0.3f, k + " can charge");
                Assert.AreEqual(MoveKind.Air, GauntletMoves.InAir(c, true).Kind);
                Assert.IsTrue(GauntletMoves.InAir(c, true).Area, "a plunge hits all round");
            }
        }

        [Test]
        public void AButtonIsAnsweredWithinATenthOfASecondAndRememberedForAQuarter()
        {
            for (int i = 0; i < GauntletRules.Forms; i++)
                foreach (MeleeMove m in GauntletMoves.Lights(GauntletMoves.ClassOf((ArmKind)i), 1)) Assert.Less(m.Windup, 0.36f, "a light hit of form " + i + " is quick");
            Assert.AreEqual(0.25f, CombatResponse04G.DodgeBuffer, 0.001f);
        }

        [Test]
        public void AMarkNeedsAboutThreeLightHitsAndGoesOffOnlyNowAndThen()
        {
            float p = 0f;
            int hits = 0;
            while (p < MarkRules.Need && hits < 10) { p = MarkRules.Add(p, true, 0.4f, GauntletHit.Light); hits++; }
            Assert.AreEqual(3, hits);
            Assert.GreaterOrEqual(MarkRules.Add(0f, true, 9f, GauntletHit.Charged), MarkRules.Need, "a charged hit marks at once");
            Assert.AreEqual(1f, MarkRules.Add(2f, false, 0.4f, GauntletHit.Light), "another family starts again");
            Assert.AreEqual(1f, MarkRules.Add(2f, true, MarkRules.Keep + 1f, GauntletHit.Light), "a long pause starts again");
            Assert.Greater(MarkRules.Spent, MarkRules.Gap);
            Assert.Greater(MarkRules.SetOffDamage(40f, false, true), MarkRules.SetOffDamage(40f, false, false));
            Assert.Less(MarkRules.SetOffDamage(40f, true, false), MarkRules.SetOffDamage(40f, false, false));
        }

        [Test]
        public void TheQuickButtonsNeverCastALockedPowerOrOneTwice()
        {
            bool[] open = new bool[17];
            int[] quick = { 0, 3, 14, 15 };
            for (int s = 0; s < 4; s++) Assert.AreEqual(-1, QuickPowerRules.Resolve(quick, s, open), "nothing is unlocked");
            open[2] = open[5] = open[12] = true;
            HashSet<int> used = new HashSet<int>();
            for (int s = 0; s < 4; s++)
            {
                int power = QuickPowerRules.Resolve(quick, s, open);
                if (power < 0) continue;
                Assert.IsTrue(open[power]);
                Assert.IsTrue(used.Add(power), "power " + power + " sits on two buttons");
            }
            Assert.AreEqual(3, used.Count, "every unlocked power is on a button");
            for (int i = 0; i < open.Length; i++) open[i] = true;
            for (int s = 0; s < 4; s++) Assert.AreEqual(quick[s], QuickPowerRules.Resolve(quick, s, open));
            QuickPowerRules.Put(quick, 0, 15);
            CollectionAssert.AreEqual(new[] { 15, 3, 14, 0 }, quick, "two powers change places");
        }

        [Test]
        public void TheFormWheelFindsEveryFormWhereItIsDrawn()
        {
            for (int i = 0; i < GauntletRules.Forms; i++)
            {
                float a = FormWheelRules.Angle((ArmKind)i) * Mathf.Deg2Rad;
                Assert.AreEqual(i, FormWheelRules.Pick(Mathf.Sin(a), Mathf.Cos(a), 0.5f, -1), GauntletRules.Names[i]);
            }
            Assert.AreEqual(7, FormWheelRules.Pick(0.1f, 0.1f, 0.5f, 7), "the middle changes nothing");
        }

        [Test]
        public void EveryOffHandHasASpecialThatFitsItsCooldownAndCost()
        {
            HashSet<string> names = new HashSet<string>();
            for (int i = 0; i < GauntletRules.Forms; i++)
            {
                HandSpecial s = SpecialRules.Of((ArmKind)i);
                Assert.IsTrue(names.Add(s.Name), s.Name);
                Assert.Less(s.At, s.Whole);
                Assert.Less(s.Windup + s.Active, 1f, s.Name);
                Assert.LessOrEqual(s.Cost, 12f);
                Assert.GreaterOrEqual(s.Wait, 4f);
                Assert.LessOrEqual(s.Wait, 8f);
                Assert.Less(s.Text.Length, 60, "fits in the wheel");
            }
        }

        [Test]
        public void ABrokenBattleBlockIsRepairedAndAGoodOneIsKept()
        {
            BattleSave bad = new BattleSave { Main = 99, Off = -4, FormUse = null, Quick = new[] { 40 }, Facet = new int[3], PetXp = null, TrialBest = null };
            BattleSave good = BattleSave.Fixed(bad);
            Assert.That(good.Main, Is.InRange(0, 11));
            Assert.That(good.Off, Is.InRange(0, 11));
            Assert.AreEqual(12, good.FormUse.Length);
            Assert.AreEqual(4, good.Quick.Length);
            Assert.AreEqual(17, good.Facet.Length);
            Assert.AreEqual(8, good.PetXp.Length);
            foreach (int q in good.Quick) Assert.That(q, Is.InRange(-1, 16));
            BattleSave mine = new BattleSave { Main = 2, Off = 3, Fusions = 12 };
            mine.FormUse[2] = 500;
            BattleSave copy = BattleSave.Fixed(mine);
            Assert.AreEqual(2, copy.Main);
            Assert.AreEqual(3, copy.Off);
            Assert.AreEqual(12, copy.Fusions);
            Assert.AreEqual(500, copy.FormUse[2]);
            Assert.AreNotSame(mine.FormUse, copy.FormUse);
            Assert.IsNotNull(BattleSave.Fixed(null));
        }
    }
}
