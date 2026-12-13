using System.Collections.Generic;
using NUnit.Framework;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The keep catalog's references against the live game databases (factions, creature species, materials): every
    /// faction, wave creature and tribute material exists, the wave creatures are not bosses, and every garrison role is
    /// a squad role the garrison can raise. Engine-free in Unity (the databases are plain tables); Unity NOT RUN here.
    /// </summary>
    public sealed class CrystalWarCatalogDataTests
    {
        [Test]
        public void EveryReferenceInTheCatalogExists()
        {
            List<string> factions = new List<string>(), species = new List<string>(), materials = new List<string>();
            foreach (FactionDef f in FactionDb.All) factions.Add(f.Id);
            foreach (CreatureSpecies s in CreatureSpeciesDb.All) species.Add(s.Id);
            foreach (MaterialDef m in MaterialDb.All) materials.Add(m.Id);
            KeepCatalog c = CrystalWarSiegeBookTests.ReadCatalog();
            List<string> errors = new List<string>();
            Assert.That(c.Validate(factions, species, materials, errors), Is.True, string.Join("\n", errors.ToArray()));
            foreach (KeepDefinition k in c.keeps)
            {
                FactionDef f = FactionDb.Get(k.faction);
                Assert.That(f.Kind, Is.EqualTo(FactionKind.Syndicate), k.id + " is held by a syndicate");
                Assert.That(Gangs.Get(f.GangId), Is.Not.Null, k.id + " has a gang with a Turf");
                if (!string.IsNullOrEmpty(k.waveCreature)) Assert.That(CreatureSpeciesDb.Get(k.waveCreature).Boss, Is.False, k.waveCreature);
            }
        }

        [Test]
        public void EveryCatalogRoleIsASquadRoleTheGarrisonCanRaise()
        {
            foreach (string name in KeepCatalog.Roles)
            {
                EnemyRole role;
                Assert.That(KeepGarrison.TryRole(name, out role), Is.True, name);
                Assert.That(NpcController.RoleName(role), Is.EqualTo(name), "the role keeps its name");
            }
            EnemyRole none;
            Assert.That(KeepGarrison.TryRole("Sniper", out none), Is.False);
            Assert.That(none, Is.EqualTo(EnemyRole.None));
        }
    }
}
