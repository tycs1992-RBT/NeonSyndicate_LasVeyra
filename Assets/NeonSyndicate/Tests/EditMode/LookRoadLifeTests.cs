using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The stops along the open roads: enough of them, on free flat ground, far from everything important.</summary>
    public sealed class LookRoadLifeTests
    {
        private static CityLayout _world;
        private static WildsPlan _wilds;
        private static List<LookRoadStop> _stops;

        [OneTimeSetUp]
        public void Build()
        {
            _world = new CityLayout(61724);
            _world.Generate();
            List<VenueBinding04C> venues = InhabitedCityBindings04C.Select(_world, InhabitedCityBindings04CTests.ReadCatalog());
            Assert.That(_world.ApplyProfile04O(CityRevision04O.GothicCivicH5, venues), Is.True);
            _wilds = WildsLayout.Plan(_world, null);
            _stops = LookRoadPlan.Plan(_world, _wilds, null);
        }

        [Test]
        public void EnoughStopsAndEveryKind()
        {
            Assert.That(_stops.Count, Is.InRange(LookRoadPlan.Least, LookRoadPlan.Most));
            HashSet<LookRoadKind> kinds = new HashSet<LookRoadKind>();
            foreach (LookRoadStop s in _stops) kinds.Add(s.Kind);
            Assert.That(kinds.Count, Is.EqualTo(6));
        }

        [Test]
        public void StopsKeepTheirDistance()
        {
            for (int i = 0; i < _stops.Count; i++)
                for (int j = i + 1; j < _stops.Count; j++)
                    Assert.That(MathUtil.FlatDistance(_stops[i].Position, _stops[j].Position), Is.GreaterThanOrEqualTo(LookRoadPlan.Apart));
        }

        [Test]
        public void StopsStandOnFreeGround()
        {
            foreach (LookRoadStop s in _stops)
            {
                Assert.That(_world.IsInsideBuilding(s.Position, LookRoadPlan.Room), Is.False, "building at " + s.Position);
                Assert.That(LookRoadPlan.NearestRoad(_world, s.Position), Is.GreaterThanOrEqualTo(LookRoadPlan.Room), "road at " + s.Position);
                Assert.That(OpenGroundR2.OnPath(_world, s.Position, 8f), Is.False);
                Assert.That(MathUtil.FlatDistance(s.Position, _world.RealmCourt04OB), Is.GreaterThan(LookRoadPlan.CourtRoom - 1f));
                foreach (SpecialSite site in _world.Sites)
                    Assert.That(MathUtil.FlatDistance(s.Position, site.Position), Is.GreaterThan(site.Radius + 8f), site.Name);
                foreach (WildSite site in _wilds.Sites)
                    Assert.That(MathUtil.FlatDistance(s.Position, site.Center), Is.GreaterThan(site.Radius), site.Name);
                foreach (Poi poi in _world.Pois)
                    Assert.That(MathUtil.FlatDistance(s.Position, poi.Position), Is.GreaterThan(12f), poi.Name);
            }
        }

        [Test]
        public void FrontLooksAtTheRoadAndTheRoadIsNear()
        {
            foreach (LookRoadStop s in _stops)
            {
                Vector3 front = new Vector3(Mathf.Sin(s.Yaw * Mathf.Deg2Rad), 0f, Mathf.Cos(s.Yaw * Mathf.Deg2Rad));
                Vector3 to = MathUtil.Flat(s.Road - s.Position);
                Assert.That(Vector3.Dot(front, to.normalized), Is.GreaterThan(0.999f));
                Assert.That(to.magnitude, Is.LessThan(s.RoadWidth * 0.5f + 14f));
            }
        }

        [Test]
        public void ReservedPlacesAreKept()
        {
            List<WildsLayout.Reserved> keep = new List<WildsLayout.Reserved>();
            foreach (LookRoadStop s in _stops) keep.Add(new WildsLayout.Reserved(s.Position, 20f));
            List<LookRoadStop> others = LookRoadPlan.Plan(_world, _wilds, keep);
            foreach (LookRoadStop s in others)
                foreach (WildsLayout.Reserved r in keep)
                    Assert.That(MathUtil.FlatDistance(s.Position, r.Point), Is.GreaterThan(20f));
        }

        [Test]
        public void SameCityGivesTheSameStops()
        {
            List<LookRoadStop> again = LookRoadPlan.Plan(_world, _wilds, null);
            Assert.That(again.Count, Is.EqualTo(_stops.Count));
            for (int i = 0; i < again.Count; i++)
            {
                Assert.That(again[i].Position, Is.EqualTo(_stops[i].Position));
                Assert.That(again[i].Kind, Is.EqualTo(_stops[i].Kind));
            }
        }

        [Test]
        public void StreamingHasALimitAndASlack()
        {
            Assert.That(LookRoadPlan.Build(150f, 0, false), Is.True);
            Assert.That(LookRoadPlan.Build(150f, LookRoadPlan.MaxAlive, false), Is.False);
            Assert.That(LookRoadPlan.Build(150f, 0, true), Is.False);
            Assert.That(LookRoadPlan.Build(200f, 0, false), Is.False);
            Assert.That(LookRoadPlan.Remove(200f, false), Is.False);
            Assert.That(LookRoadPlan.Remove(240f, false), Is.True);
            Assert.That(LookRoadPlan.Remove(10f, true), Is.True);
        }

        [Test]
        public void PushingTakesAFewSecondsAndPaysALittle()
        {
            float k = 0f, t = 0f;
            while (k < 1f && t < 10f) { k = LookRoadPlan.Push(k, true, 0.02f); t += 0.02f; }
            Assert.That(t, Is.InRange(2.5f, 4f));
            Assert.That(LookRoadPlan.Push(0.5f, false, 0.1f), Is.LessThan(0.5f));
            for (int day = 0; day < 40; day++) Assert.That(LookRoadPlan.PushCash(day, 3), Is.InRange(60, 140));
        }

        [Test]
        public void FeetStayOnTheGroundInEveryPose()
        {
            foreach (LookJob job in new[] { LookJob.Sit, LookJob.SitGround, LookJob.Dance })
                for (int seed = 0; seed < 8; seed++)
                    for (float t = 0f; t < 6f; t += 0.13f)
                    {
                        LookPose p = LookActorPose.Solve(job, t, 0.45f, seed);
                        Assert.That(p.Legs, Is.True);
                        Assert.That(LookActorPose.AnkleHeight(p, true), Is.InRange(0.02f, 0.17f), job + " left " + seed);
                        Assert.That(LookActorPose.AnkleHeight(p, false), Is.InRange(0.02f, 0.17f), job + " right " + seed);
                    }
        }

        [Test]
        public void HandsMeetWhenClapping()
        {
            float closest = 1f, widest = 0f;
            for (float t = 0f; t < 3f; t += 0.01f)
            {
                LookPose p = LookActorPose.Solve(LookJob.Clap, t, 0f, 0);
                float left = -0.19f + (p.UpL.normalized * 0.29f + p.ForeL.normalized * 0.26f).x, right = 0.19f + (p.UpR.normalized * 0.29f + p.ForeR.normalized * 0.26f).x;
                closest = Mathf.Min(closest, right - left);
                widest = Mathf.Max(widest, right - left);
            }
            Assert.That(closest, Is.InRange(-0.03f, 0.10f));
            Assert.That(widest, Is.GreaterThan(0.15f));
        }

        [Test]
        public void CompassWordsAreRight()
        {
            Assert.That(LookRoadPlan.Compass(Vector3.zero, new Vector3(0f, 0f, 10f)), Is.EqualTo("north"));
            Assert.That(LookRoadPlan.Compass(Vector3.zero, new Vector3(10f, 0f, 0f)), Is.EqualTo("east"));
            Assert.That(LookRoadPlan.Compass(Vector3.zero, new Vector3(-10f, 0f, -10f)), Is.EqualTo("south-west"));
        }
    }
}
