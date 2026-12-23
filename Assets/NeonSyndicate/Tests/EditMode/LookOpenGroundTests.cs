using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The giant hotel block is gone, nothing that counts places noticed, and one switch brings it back.</summary>
    public sealed class LookOpenGroundTests
    {
        private static CityLayout World(int seed, bool giant)
        {
            OpenGroundR2.Compare = giant;
            try
            {
                CityLayout world = new CityLayout(seed);
                world.Generate();
                List<VenueBinding04C> venues = InhabitedCityBindings04C.Select(world, InhabitedCityBindings04CTests.ReadCatalog());
                Assert.That(world.ApplyProfile04O(CityRevision04O.GothicCivicH5, venues), Is.True);
                return world;
            }
            finally { OpenGroundR2.Compare = null; }
        }

        private static Lot Giant(CityLayout world)
        {
            foreach (Block block in world.Blocks) foreach (Lot lot in block.Lots) if (lot.PoiName == OpenGroundR2.GiantName) return lot;
            return null;
        }

        [Test]
        public void TheGiantIsGoneAndTheSwitchBringsItBack()
        {
            CityLayout open = World(61724, false), old = World(61724, true);
            Assert.That(Giant(old).Buildings, Has.Count.EqualTo(2));
            Assert.That(Giant(old).Buildings[1].Height, Is.GreaterThan(100f));
            Assert.That(old.OpenGardenR2.Valid, Is.False);
            Assert.That(Giant(open).Buildings, Has.Count.EqualTo(1));
            Assert.That(Giant(open).Buildings[0].Height, Is.LessThan(10f));
            Assert.That(open.OpenGardenR2.Area, Is.GreaterThan(12000f));
            Assert.That(OpenGroundR2.KeepGiant, Is.False);
        }

        [Test]
        public void ChestsSatchelsServicesAndFindsKeepTheirPlaces()
        {
            CityLayout open = World(61724, false), old = World(61724, true);
            List<LootChestSite> a = LootWorldLayout.Chests(open, 61724), b = LootWorldLayout.Chests(old, 61724);
            Assert.That(a.Count, Is.EqualTo(b.Count));
            for (int i = 0; i < a.Count; i++) Assert.That(Vector3.Distance(a[i].Pos, b[i].Pos), Is.LessThan(0.01f), "chest " + i);
            List<LootCacheSite> c = LootWorldLayout.Caches(open, 61724), d = LootWorldLayout.Caches(old, 61724);
            Assert.That(c.Count, Is.EqualTo(d.Count));
            for (int i = 0; i < c.Count; i++) Assert.That(Vector3.Distance(c[i].Pos, d[i].Pos), Is.LessThan(0.01f), "satchel " + i);
            Assert.That(open.Pois.Count, Is.EqualTo(old.Pois.Count));
            for (int i = 0; i < open.Pois.Count; i++) Assert.That(open.Pois[i].Position, Is.EqualTo(old.Pois[i].Position));
            CollectionAssert.AreEqual(old.DataChipSpots, open.DataChipSpots);
            CollectionAssert.AreEqual(old.CrystalShardSpots, open.CrystalShardSpots);
            CollectionAssert.AreEqual(old.SpellStoneSpots, open.SpellStoneSpots);
        }

        [Test]
        public void TheWayThroughIsFree()
        {
            CityLayout open = World(61724, false);
            int points = 0;
            foreach (RealmRoute04OB route in open.RealmRoutes04OB)
            {
                if (!route.Id.StartsWith(OpenGroundR2.PathId)) continue;
                for (int i = 1; i < route.Points.Count; i++)
                    for (int k = 0; k <= 20; k++)
                    {
                        Assert.That(open.IsInsideBuilding(Vector3.Lerp(route.Points[i - 1], route.Points[i], k / 20f), route.Width * 0.5f), Is.False, route.Id);
                        points++;
                    }
            }
            Assert.That(points, Is.GreaterThan(100));
        }
    }
}
