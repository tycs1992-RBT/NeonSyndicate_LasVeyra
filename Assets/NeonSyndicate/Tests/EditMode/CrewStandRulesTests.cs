using NUnit.Framework;

namespace NeonSyndicate.Tests
{
    /// <summary>A crew that stands together takes less from a plain blow, and more again with everyone who falls.</summary>
    public sealed class CrewStandRulesTests
    {
        [Test]
        public void OneAloneTakesTheWholeBlow()
        {
            Assert.AreEqual(1f, CrewStandRules.Worth(1), 1e-5f);
            Assert.AreEqual(1f, CrewStandRules.Worth(0), 1e-5f);
        }

        [Test]
        public void EveryoneWhoFallsMakesTheRestWeaker()
        {
            for (int n = 2; n <= CrewStandRules.MostFriends + 1; n++) Assert.Less(CrewStandRules.Worth(n), CrewStandRules.Worth(n - 1), "standing " + n);
        }

        [Test]
        public void AFullCrewIsHardButABlowStillCounts()
        {
            float five = CrewStandRules.Worth(5);
            Assert.That(five, Is.InRange(0.45f, 0.65f));
            Assert.AreEqual(five, CrewStandRules.Worth(40), 1e-5f, "a crowd is not harder than a crew of five");
        }

        [Test]
        public void TheLinkedHandHurtsButDoesNotEndAFreshEnemy()
        {
            Assert.That(CrewStandRules.LinkedHand, Is.InRange(0.4f, 0.8f));
            Assert.Greater(MeleeComboRules.FinishShare(false, false), 1f, "the full finish of a swaying enemy still ends him");
        }
    }
}
