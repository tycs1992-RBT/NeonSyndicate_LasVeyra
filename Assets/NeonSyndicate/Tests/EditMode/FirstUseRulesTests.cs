using NUnit.Framework;

namespace NeonSyndicate.Tests
{
    /// <summary>What is made ready before its first use, and what a frame may spend on it.</summary>
    public sealed class FirstUseRulesTests
    {
        [Test]
        public void NothingIsPreparedWhileHeFights()
        {
            Assert.AreEqual(0f, FirstUseRules.Budget(true, true));
            Assert.AreEqual(0f, FirstUseRules.Budget(false, true));
        }

        [Test]
        public void AWalkingFrameSpendsLittleAndAStandingOneMore()
        {
            Assert.LessOrEqual(FirstUseRules.Budget(true, false), 1.5f, "a frame at 60 lasts 16.7 thousandths of a second");
            Assert.Greater(FirstUseRules.Budget(false, false), FirstUseRules.Budget(true, false));
            Assert.Less(FirstUseRules.Budget(false, false), 8f, "the title screen still moves");
        }

        [Test]
        public void TheFightIsOnTheListAndTheCityIsNot()
        {
            Assert.IsTrue(FirstUseRules.Wanted("ArmWeapons"));
            Assert.IsTrue(FirstUseRules.Wanted("BattleFx+Ring"));
            Assert.IsTrue(FirstUseRules.Wanted("HandLightRules"));
            Assert.IsTrue(FirstUseRules.Wanted("Fx"));
            Assert.IsTrue(FirstUseRules.Wanted("LinkSign+<>c"));
            Assert.IsFalse(FirstUseRules.Wanted("CityBuilder"));
            Assert.IsFalse(FirstUseRules.Wanted("FxNothing"), "a short name counts only whole");
            Assert.IsFalse(FirstUseRules.Wanted("CityBuilder+ArmWeapons"), "the outer name counts");
            Assert.IsFalse(FirstUseRules.Wanted(""));
        }
    }
}
