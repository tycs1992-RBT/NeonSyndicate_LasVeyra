using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The places of the street life on the Strip and in the home court, and the loops of its music.</summary>
    public sealed class LookStreetLifeTests
    {
        private static CityLayout _world;

        private static CityLayout World()
        {
            if (_world != null) return _world;
            CityLayout w = new CityLayout(61724);
            w.Generate();
            List<VenueBinding04C> venues = InhabitedCityBindings04C.Select(w, InhabitedCityBindings04CTests.ReadCatalog());
            Assert.That(w.ApplyProfile04O(CityRevision04O.GothicCivicH5, venues), Is.True);
            _world = w;
            return w;
        }

        private static IEnumerable<Vector3> StripPosts(LookStreetPlan.StripPlaces p)
        {
            foreach (Vector3 q in p.Queue) yield return q;
            foreach (Vector3 q in p.Watchers) yield return q;
            yield return p.Guard;
            yield return p.Player;
            yield return p.Dancer;
            yield return p.Stand;
        }

        [Test]
        public void TheStripHasAClubDoorOnTheStreet()
        {
            LookStreetPlan.StripPlaces p = LookStreetPlan.Strip(World());
            Assert.That(p, Is.Not.Null);
            Assert.That(CityLayout.DistrictAt(p.Door), Is.EqualTo(District.MirageStrip));
            Assert.That(World().IsInsideBuilding(p.Door + p.Out * 1.5f, 0.3f), Is.False, "the way out of the door is free");
            foreach (Poi poi in World().Pois) Assert.That(MathUtil.FlatDistance(poi.Position, p.Door), Is.GreaterThan(6f), poi.Name);
        }

        [Test]
        public void NobodyOnTheStripStandsInAWallOrInTheWay()
        {
            LookStreetPlan.StripPlaces p = LookStreetPlan.Strip(World());
            List<Vector3> all = new List<Vector3>(StripPosts(p));
            for (int i = 0; i < all.Count; i++)
            {
                Assert.That(World().IsInsideBuilding(all[i], 0.4f), Is.False, "post " + i);
                foreach (Poi poi in World().Pois) Assert.That(MathUtil.FlatDistance(poi.Position, all[i]), Is.GreaterThan(3f), "post " + i + " " + poi.Name);
                foreach (WildScenery04OC s in World().WildScenery04OC) Assert.That(MathUtil.FlatDistance(s.Position, all[i]), Is.GreaterThan(s.Size.x * 0.5f), "post " + i);
                for (int k = i + 1; k < all.Count; k++) Assert.That(MathUtil.FlatDistance(all[i], all[k]), Is.GreaterThan(0.8f), i + " and " + k);
            }
        }

        [Test]
        public void CruisersHaveAFreeRoundRoad()
        {
            LookStreetPlan.StripPlaces p = LookStreetPlan.Strip(World());
            float length = LookStreetPlan.LoopLength(p), yaw, before;
            Assert.That(length, Is.GreaterThan(300f));
            Vector3 last = LookStreetPlan.Lane(p, 0f, out before);
            for (float s = 0.25f; s <= length; s += 0.25f)
            {
                Vector3 at = LookStreetPlan.Lane(p, s, out yaw);
                Assert.That(MathUtil.FlatDistance(at, last), Is.LessThan(0.27f), "jump at " + s);
                Assert.That(Mathf.Abs(Mathf.DeltaAngle(yaw, before)), Is.LessThan(12f), "turn at " + s);
                Vector3 way = at - last;
                Vector3 nose = new Vector3(Mathf.Sin(yaw * Mathf.Deg2Rad), 0f, Mathf.Cos(yaw * Mathf.Deg2Rad));
                Assert.That(Vector3.Dot(way.normalized, nose), Is.GreaterThan(0.97f), "drives forward at " + s);
                Assert.That(World().IsInsideBuilding(at, 1.4f), Is.False, "wall at " + at);
                foreach (WildScenery04OC w in World().WildScenery04OC) Assert.That(MathUtil.FlatDistance(w.Position, at), Is.GreaterThan(w.Size.x * 0.5f + 1f), "scenery at " + at);
                last = at;
                before = yaw;
            }
        }

        [Test]
        public void TheCourtPlacesAreFreeAndApart()
        {
            LookStreetPlan.CourtPlaces p = LookStreetPlan.Court(World());
            Assert.That(p.HasStall && p.HasBench && p.HasPlay, Is.True);
            Assert.That(p.Sweep.Count, Is.GreaterThanOrEqualTo(3));
            Vector3 c = World().RealmCourt04OB;
            foreach (Vector3 at in new[] { p.Stall, p.Bench, p.Play })
            {
                Assert.That(MathUtil.FlatDistance(at, c), Is.InRange(6f, 46f));
                Assert.That(LookStreetPlan.Clear(World(), at, 1f), Is.True);
            }
            Assert.That(MathUtil.FlatDistance(p.Stall, p.Bench), Is.GreaterThan(5f));
            Assert.That(MathUtil.FlatDistance(p.Stall, p.Play), Is.GreaterThan(5f));
        }

        [Test]
        public void NightAndChildrenHaveTheirHours()
        {
            Assert.That(LookStreetPlan.StripNight(0.3f, false), Is.False);
            Assert.That(LookStreetPlan.StripNight(0.3f, true), Is.True, "it does not flicker at dusk");
            Assert.That(LookStreetPlan.StripNight(1f, false), Is.True);
            Assert.That(LookStreetPlan.ChildrenOut(12f), Is.True);
            Assert.That(LookStreetPlan.ChildrenOut(23f), Is.False);
            Assert.That(LookStreetPlan.Arc(0f, 5f), Is.EqualTo(0f).Within(0.0001f));
            Assert.That(LookStreetPlan.Arc(0.5f, 5f), Is.GreaterThan(0.8f));
        }

        [Test]
        public void MusicLoopsAreCleanAndCloseOnThemselves([Values(0, 1, 2)] int tune)
        {
            float[] s = LookStreetMusic.Samples((LookStreetMusic.Tune)tune);
            Assert.That(s.Length, Is.GreaterThan(AudioSynth.Rate * 8));
            float peak = 0f, step = 0f;
            double sum = 0;
            for (int i = 0; i < s.Length; i++)
            {
                Assert.That(float.IsNaN(s[i]) || float.IsInfinity(s[i]), Is.False);
                peak = Mathf.Max(peak, Mathf.Abs(s[i]));
                sum += s[i] * (double)s[i];
                if (i > 0) step = Mathf.Max(step, Mathf.Abs(s[i] - s[i - 1]));
            }
            Assert.That(peak, Is.InRange(0.3f, 0.95f));
            Assert.That(System.Math.Sqrt(sum / s.Length), Is.GreaterThan(0.03));
            Assert.That(Mathf.Abs(s[0] - s[s.Length - 1]), Is.LessThanOrEqualTo(step + 0.02f), "no click at the seam");
        }
    }
}
