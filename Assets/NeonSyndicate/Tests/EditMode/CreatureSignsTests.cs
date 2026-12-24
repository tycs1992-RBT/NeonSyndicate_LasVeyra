using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The danger signs of creatures wear one of the four crystal lights.</summary>
    public sealed class CreatureSignsTests
    {
        [Test]
        public void ACreatureShowsTheFamilyOfItsVein()
        {
            foreach (CreatureCrystals.Vein v in CreatureCrystals.All)
            {
                CreatureSpecies s = CreatureSpeciesDb.Get(v.Species);
                Assert.IsNotNull(s, v.Species);
                Assert.AreEqual(v.Family, CreatureSigns.Of(s, CombatTellsH8S.DodgeColor), v.Species);
            }
        }

        [Test]
        public void AnyOtherSignTakesTheNearestLight()
        {
            Assert.AreEqual(WarFamily.Ember, CreatureSigns.Of(null, CombatTellsH8S.DodgeColor));
            Assert.AreEqual(WarFamily.Ember, CreatureSigns.Of(new Color(1f, 0.1f, 0.1f)));
            Assert.AreEqual(WarFamily.Ember, CreatureSigns.Of(new Color(1f, 0.85f, 0.2f)));
            Assert.AreEqual(WarFamily.Storm, CreatureSigns.Of(new Color(0.2f, 0.93f, 0.86f)));
            Assert.AreEqual(WarFamily.Storm, CreatureSigns.Of(new Color(0.3f, 1f, 0.3f)));
            Assert.AreEqual(WarFamily.Void, CreatureSigns.Of(new Color(0.56f, 0.22f, 1f)));
            Assert.AreEqual(WarFamily.Void, CreatureSigns.Of(new Color(1f, 0.55f, 0.85f)));
            Assert.AreEqual(WarFamily.Glass, CreatureSigns.Of(new Color(0.3f, 0.6f, 1f)));
            Assert.AreEqual(WarFamily.Glass, CreatureSigns.Of(Color.white));
            Assert.AreEqual(WarFamily.Glass, CreatureSigns.Of(Color.black));
        }
    }
}
