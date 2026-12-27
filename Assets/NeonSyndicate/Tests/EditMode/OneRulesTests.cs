using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>Becoming one with the pet, in numbers (Gameplay/Bonds/OneRules).</summary>
    public sealed class OneRulesTests
    {
        private static readonly string[] Pets = { BondIds.QuartzGuide, BondIds.AshWarden, BondIds.StormSkimmer, BondIds.NeonJackal, BondIds.VioletWyvern };

        [Test]
        public void TheBlendGoesDeeperWithEveryStage()
        {
            Assert.AreEqual(0, OneRules.Depth(PetStageRules.Baby));
            Assert.AreEqual(1, OneRules.Depth(PetStageRules.Junior));
            Assert.AreEqual(2, OneRules.Depth(PetStageRules.Senior));
            Assert.AreEqual(3, OneRules.Depth(PetStageRules.Master));
            for (int s = PetStageRules.Junior; s < PetStageRules.Master; s++)
            {
                Assert.IsFalse(OneRules.AtWill(s));
                Assert.Less(OneRules.Power(s), OneRules.Power(s + 1));
            }
            Assert.IsTrue(OneRules.AtWill(PetStageRules.Master));
            Assert.AreEqual(PetBattleRules.FormPower, OneRules.Power(PetStageRules.Junior), 1e-4f);
        }

        [Test]
        public void OutsideAFightItHoldsWithoutAnEndAndAFullBarLastsAWholeFight()
        {
            Assert.AreEqual(0.4f, OneRules.Drain(0.4f, 60f, false), 1e-5f);
            float bar = 1f, t = 0f;
            while (bar > 0f && t < 100f)
            {
                bar = OneRules.Drain(bar, 0.05f, true);
                t += 0.05f;
            }
            Assert.AreEqual(OneRules.FightSeconds, t, 0.2f);
            Assert.IsTrue(OneRules.Enough(0f, false));
            Assert.IsFalse(OneRules.Enough(0.1f, true));
            Assert.IsTrue(OneRules.Enough(OneRules.Needs, true));
            // A fight that finds them one always leaves them some seconds.
            Assert.GreaterOrEqual(OneRules.Begins(0f) * OneRules.FightSeconds, 6f);
            Assert.AreEqual(0.9f, OneRules.Begins(0.9f), 1e-5f);
        }

        [Test]
        public void EveryPetHasANameAWordAndItsOwnWayToMove()
        {
            for (int i = 0; i < Pets.Length; i++)
            {
                Assert.IsNotEmpty(OneRules.Name(Pets[i]));
                Assert.IsNotEmpty(OneRules.Text(Pets[i]));
                for (int k = 0; k < i; k++) Assert.AreNotEqual(OneRules.Name(Pets[i]), OneRules.Name(Pets[k]));
                Assert.Greater(OneRules.Run(Pets[i]), 1f);
                Assert.Greater(OneRules.JumpSpeed(Pets[i]), 5.3f);
                Assert.Less(OneRules.Takes(Pets[i]), 1f);
                Assert.AreEqual(PetRideRules.Flies(Pets[i]), OneRules.Flies(Pets[i]));
                Assert.AreEqual(OneRules.Flies(Pets[i]), OneRules.FlySpeed(Pets[i]) > 1f);
            }
            Assert.Greater(OneRules.Run(BondIds.NeonJackal), OneRules.Run(BondIds.StormSkimmer));
            Assert.Less(OneRules.Takes(BondIds.AshWarden), OneRules.Takes(BondIds.QuartzGuide));
        }

        [Test]
        public void HisOwnJumpOnlyThrowsUpARingWithTheWarden()
        {
            for (int i = 0; i < Pets.Length; i++)
                Assert.AreEqual(Pets[i] == BondIds.AshWarden, OneRules.JumpSpeed(Pets[i]) >= OneRules.LandsHard(Pets[i]), Pets[i]);
            Assert.Greater(OneRules.LandWorth(BondIds.QuartzGuide, 30f), OneRules.LandWorth(BondIds.QuartzGuide, 17f));
        }

        [Test]
        public void HeGrowsFromHisOwnSizeALittlePastTheNewOneAndSettles()
        {
            Assert.AreEqual(1f, OneRules.Growing(0f), 1e-4f);
            Assert.AreEqual(OneRules.Grow, OneRules.Growing(1f), 1e-4f);
            Assert.AreEqual(OneRules.Grow, OneRules.Growing(7f), 1e-4f);
            float most = 0f, last = 1f;
            for (int i = 1; i <= 60; i++)
            {
                float g = OneRules.Growing(i / 60f);
                Assert.Less(Mathf.Abs(g - last), 0.03f, "a jump at " + i);
                most = Mathf.Max(most, g);
                last = g;
            }
            Assert.Greater(most, OneRules.Grow);
            Assert.Less(most, OneRules.Grow * 1.08f);
            for (int i = 0; i < Pets.Length; i++)
            {
                float size = OneRules.Size(Pets[i]);
                Assert.Greater(OneRules.Tall(size), 2.9f, Pets[i] + " is a giant");
                Assert.AreEqual(size, OneRules.Growing(1f, size), 1e-4f);
                Assert.AreEqual(size, OneRules.Fitting(Pets[i], 9f), 1e-4f, "under the open sky he is as large as he gets");
                Assert.AreEqual(OneRules.Grow, OneRules.Fitting(Pets[i], 1.9f), 1e-4f, "never smaller than before");
                Assert.LessOrEqual(OneRules.Tall(OneRules.Fitting(Pets[i], 2.8f)), 2.8f, "he fits under a roof");
            }
            Assert.AreEqual(0f, OneRules.CameraRise(1f), 1e-5f, "his own size keeps his own camera");
            Assert.Greater(OneRules.Size(BondIds.AshWarden), OneRules.Size(BondIds.VioletWyvern));
        }
    }
}
