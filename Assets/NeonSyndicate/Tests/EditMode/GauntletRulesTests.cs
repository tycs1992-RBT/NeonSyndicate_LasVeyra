using NUnit.Framework;

namespace NeonSyndicate.Tests
{
    /// <summary>Run 3: the twelve forms of the crystal gauntlets, their mastery and the wheel of four families.</summary>
    public sealed class GauntletRulesTests
    {
        [Test]
        public void EveryFormHasANameAFamilyAndASource()
        {
            Assert.That(GauntletRules.Names.Length, Is.EqualTo(GauntletRules.Forms));
            Assert.That(GauntletRules.Blurbs.Length, Is.EqualTo(GauntletRules.Forms));
            int[] perFamily = new int[4];
            for (int i = 0; i < GauntletRules.Forms; i++)
            {
                Assert.That(GauntletRules.Names[i], Is.Not.Empty);
                Assert.That(GauntletRules.Blurbs[i].Length, Is.LessThan(75), GauntletRules.Names[i]);
                perFamily[(int)GauntletRules.Family((ArmKind)i)]++;
            }
            Assert.That(perFamily, Is.EqualTo(new[] { 3, 3, 3, 3 }), "three forms for each family");
            for (int i = 0; i < 4; i++) Assert.That(GauntletRules.Source((ArmKind)i), Is.EqualTo(FormSource.Story));
            Assert.That(GauntletRules.Family(ArmKind.EmberMaul), Is.EqualTo(WarFamily.Ember));
            Assert.That(GauntletRules.Family(ArmKind.GlassFans), Is.EqualTo(WarFamily.Glass));
        }

        [Test]
        public void MasteryGrowsInFiveLevels()
        {
            Assert.That(GauntletRules.Level(0), Is.EqualTo(1));
            int before = 0;
            for (int level = 2; level <= GauntletRules.MasteryLevels; level++)
            {
                int need = GauntletRules.PointsFor(level);
                Assert.That(need, Is.GreaterThan(before));
                Assert.That(GauntletRules.Level(need - 1), Is.EqualTo(level - 1));
                Assert.That(GauntletRules.Level(need), Is.EqualTo(level));
                before = need;
            }
            Assert.That(GauntletRules.Progress(0), Is.EqualTo(0f));
            Assert.That(GauntletRules.Progress(99999), Is.EqualTo(1f));
        }

        [Test]
        public void TheWheelGoesRoundOnce()
        {
            WarFamily f = WarFamily.Ember;
            for (int i = 0; i < 4; i++)
            {
                WarFamily next = GauntletRules.Beats(f);
                Assert.That(GauntletRules.Edge(f, next), Is.EqualTo(1));
                Assert.That(GauntletRules.Edge(next, f), Is.EqualTo(-1));
                Assert.That(GauntletRules.Edge(f, f), Is.EqualTo(0));
                Assert.That(GauntletRules.WardFactor(f, next), Is.GreaterThan(1.8f));
                Assert.That(GauntletRules.WardFactor(next, f), Is.LessThan(0.7f));
                f = next;
            }
            Assert.That(f, Is.EqualTo(WarFamily.Ember), "four steps come back to the start");
            Assert.That(GauntletRules.Beats(WarFamily.Ember), Is.EqualTo(WarFamily.Glass));
            Assert.That(GauntletRules.Beats(WarFamily.Glass), Is.EqualTo(WarFamily.Storm));
            Assert.That(GauntletRules.Beats(WarFamily.Storm), Is.EqualTo(WarFamily.Void));
            Assert.That(GauntletRules.Beats(WarFamily.Void), Is.EqualTo(WarFamily.Ember));
        }
    }
}
