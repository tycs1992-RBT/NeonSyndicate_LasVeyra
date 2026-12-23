using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The three rampages stand by rule at free, reachable places of the real default city, not at fixed old numbers.</summary>
    public class LookRampageSpotTests
    {
        private static readonly int[] Gang = { 0, 3, 4 };

        private static List<Vector3> Spots()
        {
            List<Vector3> all = new List<Vector3>();
            foreach (int gang in Gang)
            {
                Vector3 at;
                Assert.IsTrue(RampageSpots.Find(LookKeepsWorld.City, gang, all, null, out at), "gang " + gang);
                all.Add(at);
            }
            return all;
        }

        [Test]
        public void EveryRampageStandsInItsGangsHomeStreets()
        {
            List<Vector3> all = Spots();
            for (int i = 0; i < all.Count; i++) Assert.AreEqual(Gang[i], TurfMap.All[TurfMap.LandAt(all[i])].Home);
        }

        [Test]
        public void EveryRampageHasOpenGroundAndAFreeWayToTheStreet()
        {
            CityLayout city = LookKeepsWorld.City;
            foreach (Vector3 p in Spots())
            {
                Assert.IsFalse(city.IsInsideBuilding(p, RampageSpots.FromWalls), p.ToString());
                Assert.IsNull(city.RoadAt(p, 0.4f), "stands on the road: " + p);
                float way = RampageSpots.WayToStreet(city, p);
                Assert.IsTrue(way > 0f && way <= RampageSpots.ToStreet, p + " way " + way);
                Assert.GreaterOrEqual(RampageSpots.Open(city, p), 0.75f, p.ToString());
            }
        }

        [Test]
        public void TheStreetBesideItLeadsToTheRestOfTheCity()
        {
            CityLayout city = LookKeepsWorld.City;
            int[] part = Parts(city);
            int home = part[city.NearestNode(new Vector3(0f, 0f, -31f))];
            foreach (Vector3 p in Spots())
            {
                RoadEdge road = null;
                for (int k = 0; k < 16 && road == null; k++)
                    for (float d = 0.5f; d <= RampageSpots.ToStreet && road == null; d += 0.5f)
                        road = city.RoadAt(p + new Vector3(Mathf.Sin(k * Mathf.PI / 8f), 0f, Mathf.Cos(k * Mathf.PI / 8f)) * d, 0f);
                Assert.IsNotNull(road);
                Assert.AreEqual(home, part[road.A], "no way by road from home to " + p);
            }
        }

        [Test]
        public void TheyKeepAwayFromHomeFromShopsAndFromEachOther()
        {
            CityLayout city = LookKeepsWorld.City;
            List<Vector3> all = Spots();
            for (int i = 0; i < all.Count; i++)
            {
                Assert.Greater(MathUtil.FlatDistance(all[i], Vector3.zero), RampageSpots.FromHome);
                foreach (Poi poi in city.Pois) Assert.GreaterOrEqual(MathUtil.FlatDistance(poi.Position, all[i]), RampageSpots.FromPlaces, poi.Name);
                for (int k = 0; k < i; k++) Assert.Greater(MathUtil.FlatDistance(all[i], all[k]), RampageSpots.FromEachOther);
            }
        }

        [Test]
        public void AClaimedPlaceIsAvoidedAndTheSameCityGivesTheSamePlace()
        {
            Vector3 first, again, other;
            Assert.IsTrue(RampageSpots.Find(LookKeepsWorld.City, 0, null, null, out first));
            Assert.IsTrue(RampageSpots.Find(LookKeepsWorld.City, 0, null, null, out again));
            Assert.AreEqual(first, again);
            Vector3 kept = first;
            Assert.IsTrue(RampageSpots.Find(LookKeepsWorld.City, 0, null, p => MathUtil.FlatDistance(p, kept) < 40f, out other));
            Assert.Greater(MathUtil.FlatDistance(first, other), 40f);
        }

        [Test]
        public void OtherSeedsHaveAPlaceToo()
        {
            foreach (int seed in new[] { 7, 4711 })
            {
                CityLayout city = new CityLayout(seed);
                city.Generate();
                foreach (int gang in Gang)
                {
                    Vector3 at;
                    Assert.IsTrue(RampageSpots.Find(city, gang, null, null, out at), "seed " + seed + " gang " + gang);
                }
            }
        }

        private static int[] Parts(CityLayout city)
        {
            int[] part = new int[city.Nodes.Count];
            for (int i = 0; i < part.Length; i++) part[i] = i;
            for (bool moved = true; moved;)
            {
                moved = false;
                foreach (RoadEdge e in city.Edges)
                {
                    int low = Mathf.Min(part[e.A], part[e.B]);
                    if (part[e.A] == low && part[e.B] == low) continue;
                    part[e.A] = part[e.B] = low;
                    moved = true;
                }
            }
            return part;
        }
    }
}
