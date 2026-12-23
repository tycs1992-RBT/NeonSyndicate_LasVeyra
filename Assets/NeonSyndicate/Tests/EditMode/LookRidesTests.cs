using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The pure rules of the kept rides: what can be stored, prices, and that old or broken saves load.</summary>
    public sealed class LookRidesTests
    {
        private static string Keep(bool police = false, bool job = false, bool wreck = false, bool others = false, float speed = 0f, bool onJob = false, int stars = 0, bool kept = false, int count = 0, int price = 9000)
        {
            return RideRules.WhyNotKeep(police, job, wreck, others, speed, onJob, stars, kept, count, price);
        }

        [Test]
        public void AnOrdinaryParkedCarCanBeKept()
        {
            Assert.That(Keep(), Is.EqualTo(""));
            Assert.That(RideRules.Places, Is.GreaterThanOrEqualTo(6));
        }

        [Test]
        public void SomeVehiclesAndMomentsAreRefusedWithAReason()
        {
            Assert.That(Keep(police: true), Is.Not.Empty);
            Assert.That(Keep(job: true), Is.Not.Empty);
            Assert.That(Keep(wreck: true), Is.Not.Empty);
            Assert.That(Keep(others: true), Is.Not.Empty);
            Assert.That(Keep(speed: 6f), Is.Not.Empty);
            Assert.That(Keep(onJob: true), Is.Not.Empty);
            Assert.That(Keep(stars: 1), Is.Not.Empty);
            Assert.That(Keep(price: 0), Is.Not.Empty);
            Assert.That(Keep(count: RideRules.Places), Is.Not.Empty);
            Assert.That(Keep(count: RideRules.Places, kept: true), Is.EqualTo(""), "a ride that has its place always fits");
        }

        [Test]
        public void RepairCostsMoneyOnlyWhenSomethingIsBroken()
        {
            RideRecord r = new RideRecord { Model = "A", Health01 = 1f };
            Assert.That(RideRules.RepairPrice(r, 20000), Is.EqualTo(0));
            r.Health01 = 0.5f;
            int half = RideRules.RepairPrice(r, 20000);
            Assert.That(half, Is.GreaterThan(0));
            r.Flat = 5;
            Assert.That(RideRules.FlatCount(r.Flat), Is.EqualTo(2));
            Assert.That(RideRules.RepairPrice(r, 20000), Is.GreaterThan(half));
            r.Wrecked = true;
            r.Health01 = 0f;
            Assert.That(RideRules.RepairPrice(r, 20000), Is.GreaterThan(half));
        }

        [Test]
        public void SellingNeverPaysMoreThanJaxTakesForACar()
        {
            int jax = 0;
            foreach (PhoneService s in PhoneRules.Services) if (s.Job == PhoneJob.Car) jax = s.Price;
            foreach (int price in new[] { 7500, 60000, 480000 })
            {
                int sale = RideRules.SalePrice(new RideRecord { Model = "A" }, price);
                Assert.That(sale, Is.GreaterThan(0).And.LessThan(jax));
                Assert.That(RideRules.SalePrice(new RideRecord { Model = "A", Wrecked = true, Health01 = 0f }, price), Is.LessThan(sale));
            }
        }

        [Test]
        public void OldSavesLoadWithAnEmptyGarage()
        {
            GarageSave s = new GarageSave { Rides = null, Notes = null, Tricks = null, BestTrickName = null, NextRide = 0 };
            RideRules.Normalize(s, null);
            Assert.That(s.Rides, Is.Empty);
            Assert.That(s.Notes, Is.Empty);
            Assert.That(s.Tricks, Is.Empty);
            Assert.That(s.BestTrickName, Is.EqualTo(""));
            Assert.That(RideRules.NextUid(s), Is.EqualTo(1));
        }

        [Test]
        public void BrokenListsAreRepaired()
        {
            GarageSave s = new GarageSave();
            s.Rides.Add(null);
            s.Rides.Add(new RideRecord { Uid = 3, Model = "Good", Health01 = float.NaN, EngineUpgrade = 99, Flat = 255, PaintR = -4f });
            s.Rides.Add(new RideRecord { Uid = 3, Model = "Good" });
            s.Rides.Add(new RideRecord { Uid = 5, Model = "Unknown" });
            for (int i = 0; i < 20; i++) s.Rides.Add(new RideRecord { Uid = 10 + i, Model = "Good" });
            RideRules.Normalize(s, name => name == "Good");
            Assert.That(s.Rides.Count, Is.EqualTo(RideRules.Places));
            HashSet<int> seen = new HashSet<int>();
            foreach (RideRecord r in s.Rides) Assert.That(seen.Add(r.Uid), Is.True, "number " + r.Uid + " twice");
            Assert.That(s.Rides[0].Health01, Is.EqualTo(1f));
            Assert.That(s.Rides[0].EngineUpgrade, Is.LessThanOrEqualTo((int)GarageRules.EngineUpgradeMax));
            Assert.That(s.Rides[0].Flat, Is.EqualTo(15));
            Assert.That(s.Rides[0].PaintR, Is.InRange(0f, 1f));
            int uid = RideRules.NextUid(s);
            Assert.That(seen.Contains(uid), Is.False);
        }

        [Test]
        public void TheSaveCopyKeepsEverythingAndSharesNothing()
        {
            GarageSave a = new GarageSave { NextRide = 7, BestTrick = 450, BestTrickName = "Barrel roll" };
            a.Tricks.Add("Roll1");
            a.Rides.Add(new RideRecord { Uid = 6, Model = "A", PaintG = 0.9f, Health01 = 0.4f, EngineUpgrade = 2, ArmorUpgrade = 1, Nitro = 3, HardTires = true, Flat = 2, Wrecked = false });
            a.Notes.Add(new PhoneNote { Who = "Luma", Text = "Hello", Day = 4, Hour = 3f, HasSpot = true, X = 5f, Z = 6f });
            GarageSave b = new GarageSave();
            RideRules.CopyAdded(a, b);
            Assert.That(b.NextRide, Is.EqualTo(7));
            Assert.That(b.BestTrick, Is.EqualTo(450));
            Assert.That(b.BestTrickName, Is.EqualTo("Barrel roll"));
            Assert.That(b.Tricks, Is.EqualTo(a.Tricks));
            foreach (System.Reflection.FieldInfo f in typeof(RideRecord).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
                Assert.That(f.GetValue(b.Rides[0]), Is.EqualTo(f.GetValue(a.Rides[0])), f.Name);
            foreach (System.Reflection.FieldInfo f in typeof(PhoneNote).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
                Assert.That(f.GetValue(b.Notes[0]), Is.EqualTo(f.GetValue(a.Notes[0])), f.Name);
            b.Rides[0].Health01 = 1f;
            Assert.That(a.Rides[0].Health01, Is.EqualTo(0.4f));
        }

        [Test]
        public void TheSaveFieldsOfARideStay()
        {
            string[] want =
            {
                "Uid:Int32", "Model:String", "PaintR:Single", "PaintG:Single", "PaintB:Single", "Health01:Single", "EngineUpgrade:Int32", "ArmorUpgrade:Int32",
                "Nitro:Int32", "HardTires:Boolean", "Flat:Int32", "Wrecked:Boolean"
            };
            List<string> have = new List<string>();
            foreach (System.Reflection.FieldInfo f in typeof(RideRecord).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)) have.Add(f.Name + ":" + f.FieldType.Name);
            Assert.That(have, Is.SupersetOf(want));
        }
    }
}
