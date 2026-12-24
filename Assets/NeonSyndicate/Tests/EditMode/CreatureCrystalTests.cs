using System.Collections.Generic;
using NUnit.Framework;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The family crystals that creatures, bosses, held nights and won keeps leave (CreatureCrystals, FamilyCrystals.OfKeep,
    /// ShatterNightRules.Crystals): every species in the table exists, a boss always pays ten of the family on its card,
    /// ordinary ones only now and then, harmless ones never. Engine-free.
    /// </summary>
    public sealed class CreatureCrystalTests
    {
        private static int Leaves(string species, string name, bool elite, float roll, out WarFamily family)
        {
            CreatureSpecies sp = CreatureSpeciesDb.Get(species);
            Assert.That(sp, Is.Not.Null, species + " is no species");
            return CreatureCrystals.Drop(sp, name, elite, roll, out family);
        }

        [Test]
        public void EverySpeciesInTheTableExistsOnce()
        {
            HashSet<string> seen = new HashSet<string>();
            HashSet<WarFamily> families = new HashSet<WarFamily>();
            foreach (CreatureCrystals.Vein v in CreatureCrystals.All)
            {
                CreatureSpecies sp = CreatureSpeciesDb.Get(v.Species);
                Assert.That(sp, Is.Not.Null, v.Species + " is no species");
                Assert.That(sp.Boss, Is.False, v.Species + ": the family of a boss comes from its card");
                Assert.That(seen.Add(v.Species), Is.True, v.Species + " is there twice");
                Assert.That(v.Often, Is.InRange(0f, 1f), v.Species);
                families.Add(v.Family);
            }
            Assert.That(families.Count, Is.EqualTo(FamilyCrystals.Families), "every family can be hunted");
        }

        [Test]
        public void EveryBossBreaksIntoTenCrystalsOfItsCard()
        {
            int bosses = 0;
            foreach (CreatureSpecies sp in CreatureSpeciesDb.All)
            {
                if (!sp.Boss) continue;
                bosses++;
                BossEntry card = BossCatalog.Find(sp.Id);
                Assert.That(card, Is.Not.Null, sp.Id + " has no card");
                WarFamily f;
                Assert.That(CreatureCrystals.Drop(sp, sp.Name, false, 0.99f, out f), Is.EqualTo(10), sp.Id);
                Assert.That(f, Is.EqualTo(card.Look), sp.Id);
            }
            Assert.That(bosses, Is.GreaterThan(0));
            int under = 0;
            foreach (BossEntry e in BossCatalog.All)
            {
                if (e.Kind != BossKind.Under) continue;
                under++;
                WarFamily f;
                Assert.That(CreatureCrystals.OfBoss(e, out f), Is.EqualTo(10), e.Id);
                Assert.That(f, Is.EqualTo(e.Look), e.Id);
            }
            Assert.That(under, Is.EqualTo(4), "the four bosses of the Underheart");
            WarFamily none;
            Assert.That(CreatureCrystals.OfBoss(null, out none), Is.EqualTo(0));
        }

        [Test]
        public void ABossOfANightIsKnownByItsName()
        {
            for (int nights = 0; nights < 6; nights++)
            {
                NightBoss b = ShatterNightRules.Boss(nights, 1);
                WarFamily f;
                Assert.That(Leaves(b.Species, b.Name, true, 0.99f, out f), Is.EqualTo(10), b.Name);
                Assert.That(f, Is.EqualTo(BossCatalog.Find(b.Name.ToLowerInvariant()).Look), b.Name);
                Assert.That(Leaves(b.Species, "", true, 0.99f, out f), Is.LessThan(10), "the same creature in the wild is no boss");
            }
        }

        [Test]
        public void BigOnesAndElitesAlwaysPayAndOrdinaryOnesNowAndThen()
        {
            WarFamily f;
            foreach (CreatureCrystals.Vein v in CreatureCrystals.All)
            {
                bool great = CreatureSpeciesDb.Get(v.Species).GreatBeast;
                Assert.That(Leaves(v.Species, null, true, 0.999f, out f), Is.EqualTo(great ? 4 : 2), v.Species);
                Assert.That(f, Is.EqualTo(v.Family), v.Species);
                Assert.That(Leaves(v.Species, null, false, 0.999f, out f), Is.EqualTo(great ? 4 : 0), v.Species);
                Assert.That(Leaves(v.Species, null, false, 0f, out f), Is.EqualTo(great ? 4 : v.Often > 0f ? 1 : 0), v.Species);
            }
            Assert.That(CreatureCrystals.Drop(null, "Gatebreaker", true, 0f, out f), Is.EqualTo(0));
        }

        [Test]
        public void AHandlersBeastHasTheCrystalOfItsHandler()
        {
            for (int i = 0; i < FamilyCrystals.Families; i++)
            {
                CreatureCrystals.Vein v;
                Assert.That(CreatureCrystals.Find(CrewRules.Beast((WarFamily)i), out v), Is.True);
                Assert.That(v.Family, Is.EqualTo((WarFamily)i));
            }
        }

        [Test]
        public void HarmlessAnimalsLeaveNothing()
        {
            foreach (string id in new[] { "cinder_moth", "kiln_crab", "ember_hatchling" })
            {
                WarFamily f;
                Assert.That(Leaves(id, "", true, 0f, out f), Is.EqualTo(0), id);
            }
        }

        [Test]
        public void AHeldNightPaysMoreTheLongerItWas()
        {
            Assert.That(ShatterNightRules.Crystals(ShatterNightRules.MinWaves, false), Is.EqualTo(3));
            Assert.That(ShatterNightRules.Crystals(ShatterNightRules.MaxWaves, false), Is.EqualTo(6));
            Assert.That(ShatterNightRules.Crystals(ShatterNightRules.MinWaves, true), Is.EqualTo(4));
            Assert.That(ShatterNightRules.Crystals(ShatterNightRules.MaxWaves, true), Is.EqualTo(8));
            Assert.That(ShatterNightRules.Crystals(0, false), Is.EqualTo(3), "never less than the shortest night");
            Assert.That(ShatterNightRules.Crystals(99, false), Is.EqualTo(6), "never more than the longest");
        }

        [Test]
        public void AWonKeepPaysLikeABossAndAHeldOneLikeACaptain()
        {
            Assert.That(FamilyCrystals.OfKeep(1, true), Is.EqualTo(FamilyCrystals.Drop(FamilyCrystals.Boss)));
            Assert.That(FamilyCrystals.OfKeep(1, false), Is.EqualTo(FamilyCrystals.Drop(FamilyCrystals.Captain)));
            for (int level = 2; level <= SiegeBook.MaxLevel; level++)
            {
                Assert.That(FamilyCrystals.OfKeep(level, true), Is.EqualTo(FamilyCrystals.OfKeep(level - 1, true) + 2));
                Assert.That(FamilyCrystals.OfKeep(level, false), Is.EqualTo(FamilyCrystals.OfKeep(level - 1, false) + 1));
            }
            Assert.That(FamilyCrystals.OfKeep(-4, true), Is.EqualTo(FamilyCrystals.OfKeep(1, true)));
            Assert.That(FamilyCrystals.OfKeep(99, true), Is.EqualTo(FamilyCrystals.OfKeep(SiegeBook.MaxLevel, true)));
        }
    }
}
