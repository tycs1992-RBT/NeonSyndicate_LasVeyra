using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The fight over the streets: fair, seeded, never a snowball, and gentle with what the player holds.</summary>
    public sealed class LookTurfTests
    {
        private static readonly int[] Rivals = { 3, 6, -1, 0, -1, 7, 1, 5 };

        private static TurfBook Book(int seed = 61724) { return new TurfBook(seed, Rivals); }

        private static int Land(string id) { return TurfMap.IndexOf(id); }

        // ------------------------------------------------------------------ the map

        [Test]
        public void EveryLandHasANameNeighboursAndNoOverlap()
        {
            HashSet<string> ids = new HashSet<string>(), names = new HashSet<string>();
            foreach (TurfLand l in TurfMap.All)
            {
                Assert.That(ids.Add(l.Id) && names.Add(l.Name), Is.True, l.Id);
                Assert.That(l.Neighbours.Count, Is.GreaterThan(1), l.Id + " has neighbours");
                foreach (int k in l.Neighbours) Assert.That(TurfMap.All[k].Neighbours, Does.Contain(l.Index), l.Id + " both ways");
                foreach (TurfLand o in TurfMap.All)
                    if (o != l) Assert.That(o.Contains(l.Middle.x, l.Middle.z), Is.False, l.Id + " and " + o.Id);
            }
            for (int g = 0; g < 8; g++) Assert.That(Array.FindAll(TurfMap.All, l => l.Home == g).Length, Is.InRange(2, 3), "gang " + g);
        }

        [Test]
        public void LandsFollowTheDistrictsOfTheirSyndicates()
        {
            for (float x = -1500f; x <= 1500f; x += 37f)
                for (float z = -1500f; z <= 1500f; z += 41f)
                {
                    int land = TurfMap.LandAt(x, z);
                    District d = CityLayout.DistrictAt(x, z);
                    if (d == District.LasVeyraCore || d == District.Frostline) { Assert.That(land, Is.EqualTo(-1), d + " is neutral"); continue; }
                    Assert.That(land, Is.GreaterThanOrEqualTo(0), d + " at " + x + ", " + z);
                    GangDef home = Gangs.ForDistrict(d);
                    if (d == District.QuartzBadlands) continue;
                    Assert.That(TurfMap.All[land].Home, Is.EqualTo(home != null ? home.Id : TurfRules.Nobody), d + " at " + x + ", " + z);
                }
        }

        [Test]
        public void TheHomeCourtIsNeutral()
        {
            for (float a = 0f; a < 360f; a += 10f)
                Assert.That(TurfMap.LandAt(140f * Mathf.Cos(a * Mathf.Deg2Rad), 140f * Mathf.Sin(a * Mathf.Deg2Rad)), Is.EqualTo(-1));
        }

        // ------------------------------------------------------------------ the city by itself

        [Test]
        public void LandReallyMovesAndNobodyRunsAway()
        {
            for (int seed = 1; seed <= 25; seed++)
            {
                TurfBook b = Book(seed * 977);
                List<TurfEvent> events = new List<TurfEvent>();
                int most = 0;
                HashSet<int> moved = new HashSet<int>();
                const int days = 30;
                for (int h = 0; h < days * 24; h++)
                {
                    events.Clear();
                    b.Advance(1f, events);
                    foreach (TurfEvent e in events) if (e.Kind == TurfEventKind.Taken) moved.Add(e.Land * 1000 + h);
                    most = Mathf.Max(most, b.Most());
                    for (int g = 0; g < 8; g++) Assert.That(b.LandsOf(g), Is.GreaterThan(0), "gang " + g + " keeps a street, seed " + seed);
                }
                Assert.That(moved.Count / (float)days, Is.InRange(0.8f, 4.5f), "changes a day, seed " + seed);
                Assert.That(most, Is.LessThanOrEqualTo(6), "no snowball, seed " + seed);
            }
        }

        [Test]
        public void TheSameSeedGivesTheSameCity()
        {
            TurfBook a = Book(5), b = Book(5), c = Book(6);
            for (int i = 0; i < 400; i++)
            {
                a.Advance(0.5f, null);
                b.Advance(0.5f, null);
                c.Advance(0.5f, null);
            }
            bool other = false;
            for (int i = 0; i < a.Count; i++)
            {
                Assert.That(b.Owner(i), Is.EqualTo(a.Owner(i)));
                Assert.That(b.State(i).Strength, Is.EqualTo(a.State(i).Strength));
                other |= c.Owner(i) != a.Owner(i);
            }
            Assert.That(other, Is.True, "another seed is another city");
        }

        [Test]
        public void TheLeaderIsAttackedMoreAndStandsWeaker()
        {
            Assert.That(TurfRules.TargetWeight(50f, 0, 5, false), Is.GreaterThan(2f * TurfRules.TargetWeight(50f, 0, 2, false)));
            Assert.That(TurfRules.PusherWeight(5, true), Is.EqualTo(0f), "five lands are enough");
            Assert.That(TurfRules.PusherWeight(3, true), Is.LessThan(TurfRules.PusherWeight(3, false)));
            for (int n = 1; n < 8; n++)
            {
                Assert.That(TurfRules.HoldCap(0, n + 1), Is.LessThanOrEqualTo(TurfRules.HoldCap(0, n)));
                Assert.That(TurfRules.HoldCap(TurfRules.Player, n + 1), Is.LessThanOrEqualTo(TurfRules.HoldCap(TurfRules.Player, n)));
            }
            Assert.That(TurfRules.PushForce(1f, 1) * TurfRules.PushHours, Is.LessThan(TurfRules.HoldCap(0, 1)), "a last street holds");
        }

        // ------------------------------------------------------------------ the player's land

        [Test]
        public void ThePlayersLandIsWarnedTwoHoursAheadEveryTime()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                TurfBook b = Book(seed * 31);
                Dictionary<int, float> warned = new Dictionary<int, float>();
                List<TurfEvent> events = new List<TurfEvent>();
                int warnings = 0, lost = 0;
                foreach (string id in new[] { "strip_middle", "strip_north", "sky_south" }) b.Give(Land(id), TurfRules.Player, 45f);
                for (float h = 0f; h < 24f * 20f; h += 0.05f)
                {
                    events.Clear();
                    b.Advance(0.05f, events);
                    foreach (TurfEvent e in events)
                    {
                        if (e.Kind == TurfEventKind.Warned) { warned[e.Land] = h; warnings++; Assert.That(e.From, Is.EqualTo(TurfRules.Player)); }
                        if (e.From != TurfRules.Player) continue;
                        if (e.Kind == TurfEventKind.PushStarted) Assert.That(h - warned[e.Land], Is.GreaterThanOrEqualTo(TurfRules.WarnHours - 0.11f));
                        if (e.Kind != TurfEventKind.Taken) continue;
                        lost++;
                        Assert.That(h - warned[e.Land], Is.GreaterThan(TurfRules.WarnHours));
                    }
                }
                Assert.That(warnings, Is.InRange(1, 41), "at most one push each peace, seed " + seed);
                Assert.That(b.Won, Is.EqualTo(0));
                Assert.That(lost, Is.LessThanOrEqualTo(3));
            }
        }

        [Test]
        public void SleepingNeverCostsThePlayerLand()
        {
            TurfBook b = Book();
            List<TurfEvent> events = new List<TurfEvent>();
            int land = Land("strip_middle");
            b.Give(land, TurfRules.Player, 20f);
            b.Force(land, 7, events);
            Assert.That(b.State(land).Phase, Is.EqualTo(TurfPhase.Warned));
            for (int i = 0; i < 40; i++) b.Advance(8f, events);
            Assert.That(b.Owner(land), Is.EqualTo(TurfRules.Player));
            Assert.That(b.State(land).Phase, Is.EqualTo(TurfPhase.Warned), "the warning waits until he is awake");
        }

        [Test]
        public void LostLandPausesIncomeAndDeletesNothing()
        {
            TurfBook b = Book();
            int land = Land("strip_middle");
            b.Give(land, TurfRules.Player, 80f);
            Assert.That(b.DayIncome(), Is.EqualTo(TurfMap.All[land].Income));
            b.Advance(0.9f, null);
            float pot = b.Pot;
            Assert.That(pot, Is.GreaterThan(10f));
            b.Give(land, 2, 50f);
            b.Advance(0.9f, null);
            Assert.That(b.Pot, Is.EqualTo(pot).Within(0.001f), "the money stays");
            Assert.That(b.DayIncome(), Is.EqualTo(0));
            for (int i = 0; i < 30 && b.Owner(land) != TurfRules.Player; i++) b.Kill(land, 2, 1, null);
            Assert.That(b.Owner(land), Is.EqualTo(TurfRules.Player), "and it can be won back");
        }

        [Test]
        public void IncomeIsCappedPerDayAndInThePot()
        {
            TurfBook b = Book();
            for (int i = 0; i < b.Count; i++) b.Give(i, TurfRules.Player, 100f);
            Assert.That(b.DayIncome(), Is.EqualTo(TurfRules.DayCap));
            for (int i = 0; i < 24 * 9; i++)
            {
                for (int k = 0; k < b.Count; k++) b.Give(k, TurfRules.Player, 100f);
                b.Advance(1f, null);
            }
            Assert.That(b.Pot, Is.EqualTo(TurfRules.PotCap).Within(1f));
            Assert.That(b.Collect(), Is.InRange(TurfRules.PotCap - 1, TurfRules.PotCap));
            Assert.That(b.Collect(), Is.EqualTo(0));
        }

        // ------------------------------------------------------------------ the player's hands

        [Test]
        public void BeatingTheOwnersPeopleWinsTheLand()
        {
            TurfBook b = Book();
            List<TurfEvent> events = new List<TurfEvent>();
            int land = Land("grave_east"), n = 0;
            Assert.That(b.Kill(land, 2, 1, events), Is.False, "strangers there count for nothing");
            while (b.Owner(land) == 4 && n < 60) { b.Kill(land, 4, 1, events); n++; }
            Assert.That(b.Owner(land), Is.EqualTo(TurfRules.Player));
            Assert.That(n, Is.InRange(10, 20), "a good evening's work");
            Assert.That(events[events.Count - 1].ByPlayer, Is.True);
            Assert.That(b.News[0], Does.Contain("Signal Hill"));
        }

        [Test]
        public void BeatingTheAttackersBreaksThePush()
        {
            TurfBook b = Book();
            List<TurfEvent> events = new List<TurfEvent>();
            int land = Land("strip_middle");
            b.Give(land, TurfRules.Player, 60f);
            Assert.That(b.Force(land, 7, events), Is.True);
            for (int i = 0; i < 45; i++) b.Advance(0.05f, events);
            Assert.That(b.State(land).Phase, Is.EqualTo(TurfPhase.Pushed));
            int n = 0;
            while (b.State(land).Phase == TurfPhase.Pushed && n < 20) { b.Kill(land, 7, 1, events); n++; }
            Assert.That(n, Is.InRange(4, 10));
            Assert.That(events[events.Count - 1].Kind, Is.EqualTo(TurfEventKind.PushBroken));
            Assert.That(b.State(land).Strength, Is.GreaterThan(60f));
            Assert.That(b.State(land).Rest, Is.GreaterThan(5f), "then there is peace");
        }

        [Test]
        public void AStreetFightHasAReasonAndAnEnd()
        {
            for (int seed = 1; seed < 40; seed++)
                foreach (string id in new[] { "silver_south", "strip_middle", "sunken_east", "glass_west" })
                {
                    TurfBook b = Book(seed);
                    List<TurfEvent> events = new List<TurfEvent>();
                    int land = Land(id), pusher, defender, owner = b.Owner(land);
                    Assert.That(b.Stage(land, out pusher, out defender, events), Is.True, id);
                    Assert.That(pusher, Is.InRange(0, 7));
                    Assert.That(defender, Is.InRange(0, 7));
                    Assert.That(pusher, Is.Not.EqualTo(defender));
                    int winner = seed % 3 == 0 ? pusher : seed % 3 == 1 ? defender : TurfRules.Player;
                    b.Settle(land, winner, true, events);
                    Assert.That(b.Owner(land), Is.EqualTo(winner));
                    Assert.That(b.State(land).Phase, Is.EqualTo(TurfPhase.Quiet));
                    Assert.That(b.State(land).Strength, Is.GreaterThanOrEqualTo(40f), id + " " + owner);
                    Assert.That(b.Stage(land, out pusher, out defender, events), Is.False, "and rest after it");
                }
        }

        [Test]
        public void AStreetFightNeverSurprisesThePlayersLand()
        {
            TurfBook b = Book();
            int land = Land("strip_middle"), a, d;
            b.Give(land, TurfRules.Player, 60f);
            Assert.That(b.Stage(land, out a, out d, null), Is.False);
            b.Force(land, 7, null);
            Assert.That(b.Stage(land, out a, out d, null), Is.False, "announced only");
            for (int i = 0; i < 45; i++) b.Advance(0.05f, null);
            Assert.That(b.Stage(land, out a, out d, null), Is.True);
            Assert.That(a, Is.EqualTo(7));
            Assert.That(d, Is.EqualTo(TurfRules.Player));
        }

        [Test]
        public void ASyndicateWithoutAStreetComesHome()
        {
            TurfBook b = Book();
            for (int i = 0; i < b.Count; i++) if (b.Owner(i) == 5) b.Give(i, TurfRules.Player, 5f);
            Assert.That(b.LandsOf(5), Is.EqualTo(0));
            bool back = false;
            for (int i = 0; i < 24 * 20 * 4 && !back; i++) { b.Advance(0.25f, null); back = b.LandsOf(5) > 0; }
            Assert.That(back, Is.True);
        }

        // ------------------------------------------------------------------ save

        private static readonly string[] SaveFields =
        {
            "Ids:List<String>", "Owners:List<Int32>", "Strengths:List<Single>", "Phases:List<Int32>", "Pushers:List<Int32>", "Left:List<Single>",
            "Forces:List<Single>", "Rests:List<Single>", "Pot:Single", "Wait:Single", "Peace:Single", "Serial:Int32", "News:List<String>",
            "NewsHours:List<Single>", "Won:Int32"
        };

        [Test]
        public void SaveFieldsAreOnlyEverAppended()
        {
            Assert.That(Attribute.IsDefined(typeof(TurfSave), typeof(SerializableAttribute)), Is.True);
            foreach (string entry in SaveFields)
            {
                string[] parts = entry.Split(':');
                FieldInfo f = typeof(TurfSave).GetField(parts[0]);
                Assert.That(f, Is.Not.Null, parts[0] + " was renamed or removed");
                Type t = f.FieldType;
                Assert.That(t.IsGenericType ? "List<" + t.GetGenericArguments()[0].Name + ">" : t.Name, Is.EqualTo(parts[1]), parts[0]);
            }
        }

        [Test]
        public void ASaveBringsTheSameStreetsBack()
        {
            TurfBook a = Book(9);
            a.Give(Land("strip_north"), TurfRules.Player, 71f);
            for (int i = 0; i < 300; i++) a.Advance(0.25f, null);
            TurfSave d = new TurfSave();
            a.Capture(d);
            TurfBook b = Book(9);
            b.Restore(d);
            Assert.That(b.News, Is.EqualTo(a.News));
            for (int k = 0; k < 200; k++) { a.Advance(0.25f, null); b.Advance(0.25f, null); }
            for (int i = 0; i < a.Count; i++)
            {
                Assert.That(b.Owner(i), Is.EqualTo(a.Owner(i)), TurfMap.All[i].Id);
                Assert.That(b.State(i).Strength, Is.EqualTo(a.State(i).Strength).Within(0.001f));
            }
            Assert.That(b.Pot, Is.EqualTo(a.Pot).Within(0.01f));
        }

        [Test]
        public void OldAndBrokenSavesStartWithFreshStreets()
        {
            TurfBook fresh = Book(), b = Book();
            b.Restore(new FactionSave().Turf);
            for (int i = 0; i < b.Count; i++) Assert.That(b.Owner(i), Is.EqualTo(fresh.Owner(i)));
            b.Restore(null);
            TurfSave bad = new TurfSave { Pot = float.NaN, Wait = float.PositiveInfinity, Serial = -4 };
            bad.Ids.Add("strip_north"); bad.Owners.Add(99); bad.Strengths.Add(float.NaN); bad.Phases.Add(7); bad.Pushers.Add(12);
            bad.Ids.Add("gone_land"); bad.Owners.Add(1);
            b.Restore(bad);
            Assert.That(b.Owner(Land("strip_north")), Is.InRange(-1, 8));
            Assert.That(b.State(Land("strip_north")).Phase, Is.EqualTo(TurfPhase.Quiet));
            Assert.That(b.Pot, Is.EqualTo(0f));
            for (int i = 0; i < 100; i++) b.Advance(1f, null);
        }
    

        // ================================================================== turf fights

        [Test]
        public void ATurfFightBringsSixToTenPeopleInTwoOrThreeWaves()
        {
            for (int tier = 0; tier <= 12; tier++)
                foreach (float room in new[] { 6f, 9f, 14f, 24f })
                {
                    int each = TurfFightRules.Total(tier, room, false), alone = TurfFightRules.Total(tier, room, true);
                    Assert.IsTrue(each * 2 >= 6 && each * 2 <= 10, "two crews " + each * 2);
                    Assert.IsTrue(alone >= 6 && alone <= 10, "attackers alone " + alone);
                    foreach (int total in new[] { each, alone })
                    {
                        int waves = TurfFightRules.Waves(total), sum = 0;
                        Assert.IsTrue(waves == 2 || waves == 3);
                        for (int w = 0; w < waves; w++)
                        {
                            Assert.Greater(TurfFightRules.InWave(total, waves, w), 0);
                            sum += TurfFightRules.InWave(total, waves, w);
                        }
                        Assert.AreEqual(total, sum);
                        Assert.AreEqual(0, TurfFightRules.InWave(total, waves, waves));
                    }
                }
        }

        [Test]
        public void TheNextWaveComesWhenTheFirstIsNearlyDownOrTimeIsUp()
        {
            Assert.IsFalse(TurfFightRules.NextWave(2, 1, 3f));
            Assert.IsTrue(TurfFightRules.NextWave(0, 1, 0.1f));
            Assert.IsTrue(TurfFightRules.NextWave(1, 1, 6f));
            Assert.IsTrue(TurfFightRules.NextWave(3, 1, TurfFightRules.WaveEvery + 1f));
            Assert.IsFalse(TurfFightRules.NextWave(0, 0, 99f));
        }

        [Test]
        public void ThePlayerGetsTheStreetOnlyWhenHeDidTheWork()
        {
            Assert.IsTrue(TurfFightRules.TakesBoth(2, 1, 8));
            Assert.IsTrue(TurfFightRules.TakesBoth(5, 0, 8));
            Assert.IsFalse(TurfFightRules.TakesBoth(1, 0, 8));
            Assert.IsFalse(TurfFightRules.TakesBoth(0, 0, 8));
            Assert.IsTrue(TurfFightRules.Helped(2, 0));
            Assert.IsFalse(TurfFightRules.Helped(0, 0));
            Assert.IsFalse(TurfFightRules.Helped(1, 3));
        }

        [Test]
        public void AStreetFightNeverTakesThePlayersLand()
        {
            TurfBook book = new TurfBook(5, null);
            List<TurfEvent> events = new List<TurfEvent>();
            int land = TurfMap.IndexOf("ash_east");
            book.Give(land, TurfRules.Player, 50f);
            book.Settle(land, 0, false, events);
            Assert.AreEqual(TurfRules.Player, book.Owner(land));
            book.Rush(land, events);
            Assert.AreEqual(TurfPhase.Pushed, book.State(land).Phase);
            book.Settle(land, book.State(land).Pusher, false, events);
            Assert.AreEqual(TurfRules.Player, book.Owner(land));
            book.Settle(land, TurfRules.Player, true, events);
            Assert.AreEqual(TurfPhase.Quiet, book.State(land).Phase);
            Assert.AreEqual(TurfEventKind.PushBroken, events[events.Count - 1].Kind);
        }

        [Test]
        public void TheClockDoesNotDecideAStreetThatIsFoughtOver()
        {
            TurfBook book = new TurfBook(5, null);
            List<TurfEvent> events = new List<TurfEvent>();
            int land = TurfMap.IndexOf("ash_east");
            book.Give(land, TurfRules.Player, 12f);
            book.Rush(land, events);
            for (int i = 0; i < 2000; i++)
            {
                book.KeepOpen(land);
                book.Advance(0.01f, events);
            }
            Assert.AreEqual(TurfRules.Player, book.Owner(land));
            Assert.AreEqual(TurfPhase.Pushed, book.State(land).Phase);
        }

        [Test]
        public void TheMapDrawsEveryLandOnceAndNeverTheFrostline()
        {
            for (int i = 0; i < TurfMap.All.Length; i++)
            {
                RectF[] pieces = TurfMap.Pieces(i);
                Assert.Greater(pieces.Length, 0, TurfMap.All[i].Id);
                foreach (RectF r in pieces)
                {
                    float x = (r.X0 + r.X1) * 0.5f, z = (r.Z0 + r.Z1) * 0.5f;
                    Assert.IsTrue(r.X1 > r.X0 && r.Z1 > r.Z0);
                    Assert.AreEqual(i, TurfMap.LandAt(x, z), TurfMap.All[i].Id + " at " + x + ", " + z);
                }
            }
        }
    

        [Test]
        public void EveryLandHasAStreetPlaceOfItsOwn()
        {
            CityLayout city = LookKeepsWorld.City;
            Assert.AreEqual("desert_east", TurfMap.All[TurfMap.FirstBadlands].Id);
            for (int i = 0; i < TurfMap.All.Length; i++)
            {
                Vector3 p = TurfRoads.Heart(city, i);
                Assert.AreEqual(i, TurfMap.LandAt(p), TurfMap.All[i].Name + " " + p);
                Assert.IsFalse(city.IsInsideBuilding(p, 1f), TurfMap.All[i].Name);
                Assert.IsTrue(Mathf.Abs(p.x) < 1400f && Mathf.Abs(p.z) < 1450f, TurfMap.All[i].Name + " " + p);
            }
        }

        [Test]
        public void TheBadlandsHaveFightPlacesBesideTheirRoads()
        {
            CityLayout city = LookKeepsWorld.City;
            List<Vector3> all = new List<Vector3>();
            TurfRoads.Beside(city, Vector3.zero, 3000f, all);
            int[] n = new int[TurfMap.All.Length];
            foreach (Vector3 p in all)
            {
                n[TurfMap.LandAt(p)]++;
                Assert.IsNull(city.RoadAt(p, 0f), "on the road " + p);
                Assert.IsFalse(city.IsInsideBuilding(p, 2.5f), "in a building " + p);
            }
            for (int i = 0; i < n.Length; i++) Assert.IsTrue(i < TurfMap.FirstBadlands ? n[i] == 0 : n[i] >= 20, TurfMap.All[i].Name + " has " + n[i]);
        }
    }
}
