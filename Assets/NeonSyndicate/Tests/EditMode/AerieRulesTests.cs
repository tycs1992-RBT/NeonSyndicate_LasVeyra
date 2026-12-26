using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The three aeries in the sky: where they hang, what each gives and that a gift is given once.</summary>
    public sealed class AerieRulesTests
    {
        [Test]
        public void ThreeIslandsWithTheirOwnNameCrystalShapeAndGift()
        {
            HashSet<string> words = new HashSet<string>();
            HashSet<WarFamily> crystals = new HashSet<WarFamily>();
            for (int i = 0; i < AerieRules.Count; i++)
            {
                Assert.That(words.Add(AerieRules.Name(i)) && words.Add(AerieRules.Part(i)) && words.Add(AerieRules.Gift(i)) && words.Add(AerieRules.Text(i)), Is.True, AerieRules.Name(i));
                Assert.That(crystals.Add(AerieRules.Family(i)), Is.True, "one crystal each");
                Assert.That(AerieRules.Text(i).Length, Is.LessThan(120), "it fits under a title");
            }
        }

        [Test]
        public void EachHangsInFreeSkyOverTheLand()
        {
            CityLayout city = LookKeepsWorld.City;
            List<Building> all = new List<Building>();
            foreach (Block b in city.Blocks) foreach (Lot l in b.Lots) all.AddRange(l.Buildings);
            foreach (Lot l in city.DesertLots) all.AddRange(l.Buildings);
            float under = AerieRules.High - AerieRules.Deep;
            for (int i = 0; i < AerieRules.Count; i++)
            {
                Vector3 p = AerieRules.Place(i);
                string name = AerieRules.Name(i);
                Assert.That(p.y, Is.EqualTo(AerieRules.High));
                Assert.That(Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z)) + AerieRules.Wide, Is.LessThan(WildsLayout.Outer), name + " hangs over the land");
                foreach (Building b in all)
                {
                    float dx = Mathf.Max(b.Footprint.X0 - p.x, 0f, p.x - b.Footprint.X1), dz = Mathf.Max(b.Footprint.Z0 - p.z, 0f, p.z - b.Footprint.Z1);
                    if (Mathf.Sqrt(dx * dx + dz * dz) < AerieRules.Wide + 25f) Assert.That(b.Height, Is.LessThan(under - 30f), name + " over a roof");
                }
                for (int k = 0; k < LandmarkRules.Count; k++)
                {
                    LandmarkSpec s = LandmarkRules.Get(k);
                    Assert.That(MathUtil.FlatDistance(s.Target, p), Is.GreaterThan(AerieRules.Wide + s.Room + 60f), name + " beside " + s.Name);
                }
                foreach (PlaceSite s in PlaceTests.Plan.Sites)
                    if (s != null) Assert.That(MathUtil.FlatDistance(s.Origin, p), Is.GreaterThan(200f), name + " near " + s.Name);
                for (int k = 0; k < i; k++) Assert.That(MathUtil.FlatDistance(AerieRules.Place(k), p), Is.GreaterThan(600f), "far apart");
            }
        }

        [Test]
        public void ItsOpenSideLooksAtTheCityAndTheWayUpIsUnderTheCeiling()
        {
            for (int i = 0; i < AerieRules.Count; i++)
            {
                Vector3 p = AerieRules.Place(i), front = -MathUtil.DirFromYaw(AerieRules.Yaw(i));
                Assert.That(Vector3.Dot(front, -MathUtil.Flat(p).normalized), Is.GreaterThan(0.95f), AerieRules.Name(i));
                Assert.That(p.y + 40f, Is.LessThan(TravelMath.SoftCeiling), "he can fly over it");
            }
            Assert.That(MathUtil.Flat(AerieRules.Place(0)).magnitude, Is.LessThan(520f), "the first is seen from home");
            Assert.That(AerieRules.High - AerieRules.Deep, Is.LessThan(120f).And.GreaterThan(90f), "the search for the ground 120 m over the land starts under the floor of an island");
        }

        [Test]
        public void AGiftIsWonOnceAndStays()
        {
            int have = 0;
            Assert.That(AerieRules.Pace(have) == 1f && AerieRules.Might(have) == 1f && AerieRules.Lasts(have) == 1f, Is.True, "nothing without a gift");
            for (int i = 0; i < AerieRules.Count; i++)
            {
                Assert.That(AerieRules.Has(have, i), Is.False);
                have = AerieRules.With(have, i);
                Assert.That(AerieRules.With(have, i), Is.EqualTo(have), "twice is once");
                Assert.That(AerieRules.Has(have, i), Is.True);
                Assert.That(AerieRules.Number(have), Is.EqualTo(i + 1));
                StringAssert.Contains(AerieRules.Gift(i), AerieRules.Line(have));
            }
            Assert.That(have, Is.EqualTo(AerieRules.All));
            Assert.That(AerieRules.Pace(have), Is.InRange(1.1f, 1.25f));
            Assert.That(AerieRules.Might(have), Is.InRange(1.2f, 1.4f));
            Assert.That(AerieRules.Lasts(have), Is.InRange(1.3f, 1.6f));
            Assert.That(AerieRules.With(have, 9) == have && !AerieRules.Has(have, 9) && !AerieRules.Has(have, -1), Is.True, "there are three");
        }

        [Test]
        public void TheGiftsAreSavedAndAnOldSaveHasNone()
        {
            Assert.That(new BondSave().Aeries, Is.EqualTo(0));
            BondSave s = BondRoster.CopyForSave(new BondSave { Aeries = 5 });
            Assert.That(s.Aeries, Is.EqualTo(5));
        }
    }
}
