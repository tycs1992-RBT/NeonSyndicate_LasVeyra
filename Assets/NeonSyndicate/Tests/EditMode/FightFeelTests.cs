using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The feel rules of a fight: remembered presses, breaking an attack off, hit pauses, slow moments and flashes of the whole screen.</summary>
    public sealed class FightFeelTests
    {
        [Test]
        public void APressAQuarterSecondEarlyIsRemembered()
        {
            Assert.AreEqual(0.25f, FightFeelRules.Memory, 0.0001f);
            Assert.AreEqual(FightFeelRules.Memory, CombatResponse04G.DodgeBuffer, 0.0001f, "dodge, swap, special and far move use the same memory");
            Assert.IsTrue(FightFeelRules.Remembered(10.25f, 10f));
            Assert.IsTrue(FightFeelRules.Remembered(10f, 10f));
            Assert.IsFalse(FightFeelRules.Remembered(10.3f, 10f));
            Assert.IsFalse(FightFeelRules.Remembered(10f, -9f), "nothing was pressed");
        }

        [Test]
        public void EveryAttackOfEveryWeaponBreaksOffRightAfterItsHit()
        {
            foreach (MeleeClass c in (MeleeClass[])System.Enum.GetValues(typeof(MeleeClass)))
            {
                MeleeMove[] lights = MeleeMoves.Lights(c);
                if (lights == null) continue;
                foreach (MeleeMove m in lights)
                {
                    if (m == null) continue;
                    Assert.AreEqual(m.Windup + m.Active, CombatResponse04G.DefenseTime(m, c), 0.0001f, c + " " + m.Name);
                    Assert.IsFalse(CombatResponse04G.CanDefend(m, m.Windup * 0.5f, c), "not before the hit");
                    Assert.IsTrue(CombatResponse04G.CanDefend(m, m.Windup + m.Active + 0.001f, c), "at once after it");
                }
            }
        }

        [Test]
        public void HitPausesAreFiftyToAHundredAndTwentyMillisecondsByWeight()
        {
            foreach (float asked in new[] { 0.012f, 0.03f, 0.045f, 0.06f, 0.1f, 0.3f })
                Assert.That(FightFeelRules.Pause(asked, false, 9f), Is.InRange(FightFeelRules.PauseMin, FightFeelRules.PauseMax));
            Assert.AreEqual(0f, FightFeelRules.Pause(0f, false, 9f));
            Assert.Less(FightFeelRules.Pause(0.06f, false, 9f), FightFeelRules.Pause(0.1f, false, 9f), "a heavier hit pauses longer");
            Assert.AreEqual(0f, FightFeelRules.Pause(0.03f, false, 0.08f), "a flurry of light ticks does not stutter");
            Assert.AreEqual(0.07f, FightFeelRules.Pause(0.07f, false, 0.08f), 0.0001f, "a real blow always pauses");
            Assert.AreEqual(0.015f, FightFeelRules.Pause(0.015f, true, 9f), 0.0001f, "reduced effects keep their short pauses");
            float light = FightFeelRules.BlowPause(false, false, false, false), heavy = FightFeelRules.BlowPause(true, false, false, false), counter = FightFeelRules.BlowPause(false, true, false, false);
            Assert.AreEqual(0.05f, light, 0.0001f);
            Assert.Less(light, heavy);
            Assert.Less(heavy, counter);
            Assert.LessOrEqual(FightFeelRules.BlowPause(false, true, true, true), 0.12f);
            Assert.Greater(FightFeelRules.BlowPause(true, false, true, false), heavy, "a kill weighs more");
        }

        [Test]
        public void SlowMomentsNeverAddUp()
        {
            Assert.IsTrue(FightFeelRules.SlowAllowed(100f, -99f, false));
            Assert.IsFalse(FightFeelRules.SlowAllowed(101f, 100f, false), "one second after the last one");
            Assert.IsFalse(FightFeelRules.SlowAllowed(102.4f, 100f, false));
            Assert.IsTrue(FightFeelRules.SlowAllowed(102.5f, 100f, false));
            Assert.IsTrue(FightFeelRules.SlowAllowed(100.1f, 100f, true), "a Slip is earned and never refused");
            Assert.LessOrEqual(FightFeelRules.SlowSeconds(5f, false), 0.6f, "a slow moment is short");
            Assert.AreEqual(0.4f, FightFeelRules.SlowSeconds(0.4f, false), 0.0001f);
            Assert.LessOrEqual(FightFeelRules.BigSeconds, FightFeelRules.SlowLongest);
            Assert.GreaterOrEqual(FightFeelRules.BigSpeed, FightFeelRules.SlowSlowest);
        }

        [Test]
        public void NoMoreThanThreeWholeScreenFlashesInTenSeconds()
        {
            float[] at = { -99f, -99f, -99f };
            int shown = 0;
            // Twenty hits, one every half second.
            for (int i = 0; i < 20; i++)
                if (FightFeelRules.FlashAllowed(at, 50f + i * 0.5f)) shown++;
            Assert.AreEqual(3, shown);
            Assert.IsFalse(FightFeelRules.FlashAllowed(at, 59.9f));
            Assert.IsTrue(FightFeelRules.FlashAllowed(at, 60.01f), "ten seconds after the first of the three");
            // In every window of ten seconds, whatever the rhythm.
            float[] b = { -99f, -99f, -99f };
            System.Collections.Generic.List<float> yes = new System.Collections.Generic.List<float>();
            for (float t = 0f; t < 60f; t += 0.37f)
                if (FightFeelRules.FlashAllowed(b, t)) yes.Add(t);
            for (int i = 3; i < yes.Count; i++) Assert.GreaterOrEqual(yes[i] - yes[i - 3], FightFeelRules.FlashWindow);
        }

        [Test]
        public void OnlyAStrongWideLightNearTheCameraCountsAsAFlash()
        {
            Assert.IsTrue(FightFeelRules.WholeScreen(9f, 15f, 6f));
            Assert.IsFalse(FightFeelRules.WholeScreen(0.75f, 3.4f, 4f), "the spark of a blow");
            Assert.IsFalse(FightFeelRules.WholeScreen(9f, 15f, 40f), "far away");
            Assert.IsFalse(FightFeelRules.WholeScreen(4f, 6f, 2f), "a parry's glint");
        }
    }
}
