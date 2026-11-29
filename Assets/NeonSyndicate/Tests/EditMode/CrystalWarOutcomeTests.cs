using NUnit.Framework;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The payouts and costs of the choice at a full siphon (WarOutcomeRules): the Shatter loot burst grows with the keep
    /// level and stays inside its range, and the reputation swing is a large loss with a smaller gain. Engine-free.
    /// </summary>
    public sealed class CrystalWarOutcomeTests
    {
        [Test]
        public void AShatterBurstGrowsWithTheKeepLevel()
        {
            Assert.That(WarOutcomeRules.ShatterGuns(1), Is.EqualTo(2));
            Assert.That(WarOutcomeRules.ShatterGuns(2), Is.EqualTo(2));
            Assert.That(WarOutcomeRules.ShatterGuns(3), Is.EqualTo(3));
            Assert.That(WarOutcomeRules.ShatterGuns(SiegeBook.MaxLevel), Is.EqualTo(3));
            Assert.That(WarOutcomeRules.ShatterMoney(1, 450), Is.EqualTo(1350), "three days of tribute at level 1");
            Assert.That(WarOutcomeRules.ShatterMoney(5, 450), Is.EqualTo(3150));
            Assert.That(WarOutcomeRules.ShatterMaterial(2, 2), Is.EqualTo(8));
            for (int level = 1; level < SiegeBook.MaxLevel; level++)
                Assert.That(WarOutcomeRules.ShatterMoney(level + 1, 500), Is.GreaterThan(WarOutcomeRules.ShatterMoney(level, 500)));
        }

        [Test]
        public void OutOfRangeLevelsAndTributesAreClamped()
        {
            Assert.That(WarOutcomeRules.ShatterGuns(0), Is.EqualTo(2));
            Assert.That(WarOutcomeRules.ShatterGuns(99), Is.EqualTo(3));
            Assert.That(WarOutcomeRules.ShatterMoney(99, 450), Is.EqualTo(WarOutcomeRules.ShatterMoney(SiegeBook.MaxLevel, 450)));
            Assert.That(WarOutcomeRules.ShatterMoney(1, -50), Is.EqualTo(0));
            Assert.That(WarOutcomeRules.ShatterMaterial(1, -3), Is.EqualTo(0));
        }

        [Test]
        public void AShatterCostsMoreReputationThanTheRivalGives()
        {
            Assert.That(WarOutcomeRules.ShatterRepLoss, Is.GreaterThan(WarOutcomeRules.ShatterRivalGain));
            Assert.That(WarOutcomeRules.ShatterRivalGain, Is.GreaterThan(0));
            Assert.That(WarOutcomeRules.ShatterRepLoss, Is.LessThanOrEqualTo(100), "reputation runs from -100 to 100");
        }
    }
}
