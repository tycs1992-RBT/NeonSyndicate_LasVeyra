using System.Collections.Generic;
using NUnit.Framework;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The home base's rules: module prices and strengths, the clock of the Shatter Nights, the waves and their roles, the
    /// ward's numbers, the repeating War Clock and the save block. All engine-free.
    /// </summary>
    public sealed class LookHearthTests
    {
        // ================================================================== modules

        [Test]
        public void EveryLevelHasAPriceAndGivesMore()
        {
            for (int m = 0; m < HearthRules.Modules; m++)
            {
                HearthModule module = (HearthModule)m;
                int last = 0;
                HashSet<string> said = new HashSet<string>();
                Assert.That(HearthRules.CostOf(module, 0), Is.Null);
                Assert.That(HearthRules.CostOf(module, HearthRules.MaxLevel + 1), Is.Null);
                for (int l = 1; l <= HearthRules.MaxLevel; l++)
                {
                    HearthCost c = HearthRules.CostOf(module, l);
                    Assert.That(c, Is.Not.Null, module + " " + l);
                    Assert.That(c.Money, Is.GreaterThan(last), module + " gets dearer");
                    last = c.Money;
                    Assert.That(c.Materials.Length, Is.EqualTo(c.Counts.Length));
                    for (int i = 0; i < c.Materials.Length; i++)
                    {
                        Assert.That(MaterialDb.Get(c.Materials[i]), Is.Not.Null, c.Materials[i]);
                        Assert.That(c.Counts[i], Is.GreaterThan(0));
                    }
                    Assert.That(said.Add(HearthRules.Gives(module, l)), Is.True, "every level says something new");
                }
            }
        }

        [Test]
        public void StrengthsGrowWithTheLevel()
        {
            for (int l = 1; l <= HearthRules.MaxLevel; l++)
            {
                Assert.That(HearthRules.WardStrength(1, l), Is.GreaterThan(HearthRules.WardStrength(1, l - 1)));
                Assert.That(HearthRules.GateStrength(l), Is.GreaterThan(HearthRules.GateStrength(l - 1)));
                Assert.That(HearthRules.TowerRange(l), Is.GreaterThan(HearthRules.TowerRange(l - 1)));
                Assert.That(HearthRules.TowerDamage(l, 1), Is.GreaterThan(HearthRules.TowerDamage(l - 1, 1)));
                Assert.That(HearthRules.TowerDamage(l, 5), Is.GreaterThan(HearthRules.TowerDamage(l, 1)));
                Assert.That(HearthRules.TowerStrength(l), Is.GreaterThan(HearthRules.TowerStrength(l - 1)));
                Assert.That(HearthRules.RestSpeed(l), Is.GreaterThan(HearthRules.RestSpeed(l - 1)));
                Assert.That(HearthRules.GuardDamage(l), Is.GreaterThan(HearthRules.GuardDamage(l - 1)));
            }
            Assert.That(HearthRules.WardStrength(3, 0), Is.GreaterThan(HearthRules.WardStrength(1, 0)), "the core level counts too");
            Assert.That(HearthRules.TowerCount(0), Is.EqualTo(0));
            Assert.That(HearthRules.TowerCount(2), Is.EqualTo(1));
            Assert.That(HearthRules.TowerCount(3), Is.EqualTo(2), "a second turret at level 3");
            Assert.That(HearthRules.GateStrength(0), Is.EqualTo(0f), "no Bulwark, no barricade");
            Assert.That(HearthRules.WaygateWait(3), Is.LessThan(HearthRules.WaygateWait(1)));
            Assert.That(HearthRules.RepairCost(0), Is.EqualTo(0));
            Assert.That(HearthRules.RepairCost(12), Is.LessThanOrEqualTo(3000));
        }

        [Test]
        public void OfflineModulesCountAsNothingUntilRepaired()
        {
            HearthBook b = new HearthBook();
            Assert.That(b.Raise(HearthModule.Watchtower), Is.True);
            Assert.That(b.Raise(HearthModule.Bulwark), Is.True);
            Assert.That(b.Start(5, false), Is.True);
            Assert.That(b.Raise(HearthModule.Bulwark), Is.False, "nothing is built during a night");
            b.End(false);
            Assert.That(b.Offline, Is.True);
            Assert.That(b.Level(HearthModule.Watchtower), Is.EqualTo(0));
            Assert.That(b.Built(HearthModule.Watchtower), Is.EqualTo(1), "nothing is destroyed for good");
            Assert.That(b.Raise(HearthModule.Watchtower), Is.False, "repair first");
            Assert.That(b.Repair(), Is.True);
            Assert.That(b.Level(HearthModule.Watchtower), Is.EqualTo(1));
            for (int i = 0; i < 5; i++) b.Raise(HearthModule.Watchtower);
            Assert.That(b.Built(HearthModule.Watchtower), Is.EqualTo(HearthRules.MaxLevel));
        }

        // ================================================================== the night clock

        private static NightCue At(HearthBook b, int day, float hour, bool busy = false, bool home = false, bool ready = true)
        {
            return b.Tick(day, hour, ready, busy, home);
        }

        [Test]
        public void ANightIsAnnouncedAtDawnCallsAtDuskAndComesEveryThirdDay()
        {
            HearthBook b = new HearthBook();
            Assert.That(At(b, 4, 5f), Is.EqualTo(NightCue.None), "not before dawn");
            Assert.That(At(b, 4, 6.1f, ready: false), Is.EqualTo(NightCue.None), "never before the first echo is infused");
            Assert.That(At(b, 4, 6.1f), Is.EqualTo(NightCue.Announce));
            Assert.That(At(b, 4, 6.2f), Is.EqualTo(NightCue.None), "only once");
            Assert.That(At(b, 4, 19.6f), Is.EqualTo(NightCue.CallHome));
            Assert.That(At(b, 4, 20f, home: true), Is.EqualTo(NightCue.None), "the ward is tested at nine");
            Assert.That(At(b, 4, 21f), Is.EqualTo(NightCue.None), "it waits for him");
            Assert.That(At(b, 4, 21.5f, home: true), Is.EqualTo(NightCue.Begin));
            Assert.That(b.Start(4, false), Is.True);
            Assert.That(At(b, 5, 0.5f), Is.EqualTo(NightCue.None), "midnight does not end a running night");
            b.End(true);
            Assert.That(b.NightsWon, Is.EqualTo(1));
            Assert.That(b.LastNightDay, Is.EqualTo(4));
            for (int day = 5; day < 7; day++) Assert.That(At(b, day, 7f), Is.EqualTo(NightCue.None), "a rest of two nights");
            Assert.That(At(b, 7, 7f), Is.EqualTo(NightCue.Announce));
        }

        [Test]
        public void StayingAwayCostsLittleAndBeingBusyCostsNothing()
        {
            HearthBook b = new HearthBook();
            At(b, 1, 7f);
            At(b, 1, 19.6f);
            Assert.That(At(b, 1, 23.6f), Is.EqualTo(NightCue.Skipped));
            Assert.That(b.LastNightDay, Is.EqualTo(1));
            Assert.That(b.NightsLost, Is.EqualTo(0), "a skipped night is no defeat");
            Assert.That(ShatterNightRules.Loss(true), Is.LessThan(ShatterNightRules.Loss(false)));
            Assert.That(ShatterNightRules.Loss(false), Is.LessThanOrEqualTo(WarClockRules.LossCap));

            HearthBook c = new HearthBook();
            At(c, 1, 7f);
            At(c, 1, 19.6f);
            Assert.That(At(c, 1, 22f, busy: true, home: true), Is.EqualTo(NightCue.None), "never during a mission");
            Assert.That(At(c, 1, 23.6f), Is.EqualTo(NightCue.Passed), "he was busy: no loss");
            Assert.That(At(c, 2, 7f), Is.EqualTo(NightCue.Announce), "and it comes again the next day");
        }

        [Test]
        public void ABusyMorningDelaysTheAnnouncementAndASleptNightIsForgotten()
        {
            HearthBook b = new HearthBook();
            Assert.That(At(b, 3, 6.5f, busy: true), Is.EqualTo(NightCue.None));
            Assert.That(At(b, 3, 12f), Is.EqualTo(NightCue.Announce), "later the same day");
            Assert.That(At(b, 4, 8f), Is.EqualTo(NightCue.None), "he slept through it");
            Assert.That(b.LastNightDay, Is.EqualTo(-1));
            Assert.That(At(b, 4, 8.1f), Is.EqualTo(NightCue.Announce));
            HearthBook late = new HearthBook();
            Assert.That(At(late, 3, 18f), Is.EqualTo(NightCue.None), "too late today");
        }

        [Test]
        public void HeMayCallANightEarlyOncePerDay()
        {
            HearthBook b = new HearthBook();
            Assert.That(b.MayCallEarly(2), Is.True);
            Assert.That(b.Start(2, true), Is.True);
            Assert.That(b.Early, Is.True);
            Assert.That(b.Start(2, true), Is.False, "one at a time");
            b.End(true);
            Assert.That(b.MayCallEarly(2), Is.False, "once per night");
            Assert.That(b.MayCallEarly(3), Is.True);
            b.DebugFreshDay();
            Assert.That(b.MayCallEarly(2), Is.True, "the debug page may start as many as it likes");
            Assert.That(ShatterNightRules.Money(5, 1, true), Is.GreaterThan(ShatterNightRules.Money(5, 1, false)));
        }

        [Test]
        public void TheChestGetsBetterAndIsTakenOnce()
        {
            HearthBook b = new HearthBook();
            int last = -1;
            for (int n = 0; n < 11; n++)
            {
                Assert.That(b.Start(n * 3 + 1, false), Is.True);
                b.End(true);
                int gun = b.TakeChest();
                Assert.That(gun, Is.GreaterThanOrEqualTo(last));
                Assert.That(b.TakeChest(), Is.EqualTo(-1), "once per night");
                last = gun;
            }
            Assert.That(last, Is.EqualTo((int)Rarity.Mythic));
        }

        // ================================================================== waves

        [Test]
        public void WavesGrowFromFiveToEight()
        {
            Assert.That(ShatterNightRules.Waves(1, 1), Is.EqualTo(5));
            Assert.That(ShatterNightRules.Waves(5, 5), Is.EqualTo(8));
            for (int t = 1; t < 5; t++) Assert.That(ShatterNightRules.Waves(t + 1, 1), Is.GreaterThanOrEqualTo(ShatterNightRules.Waves(t, 1)));
        }

        [Test]
        public void EveryRoleIsMetAloneFirstAndIsARealCreature()
        {
            int[] w = new int[ShatterNightRules.Roles];
            HashSet<string> species = new HashSet<string>();
            for (int i = 0; i < ShatterNightRules.Roles; i++)
            {
                NightRole role = (NightRole)i;
                Assert.That(CreatureSpeciesDb.Get(ShatterNightRules.SpeciesOf(role)), Is.Not.Null, role.ToString());
                Assert.That(species.Add(ShatterNightRules.SpeciesOf(role)), Is.True);
                int first = ShatterNightRules.FirstWave(role);
                if (first > 0)
                {
                    ShatterNightRules.Weights(first - 1, w);
                    Assert.That(w[i], Is.EqualTo(0), role + " waits for its wave");
                }
                ShatterNightRules.Weights(first, w);
                Assert.That(w[i], Is.GreaterThan(0));
                Assert.That(first, Is.LessThan(ShatterNightRules.MinWaves), "even a short night shows every role");
                Assert.That(ShatterNightRules.MostAlive(role, 0), Is.GreaterThan(0));
            }
        }

        [Test]
        public void EveryRoleHasItsOwnLetterHintAndNeverHitsTheWardSofterThanItStrikes()
        {
            HashSet<string> letters = new HashSet<string>(), hints = new HashSet<string>();
            for (int i = 0; i < ShatterNightRules.Roles; i++)
            {
                NightRole role = (NightRole)i;
                Assert.That(ShatterNightRules.LetterOf(role).Length, Is.EqualTo(1));
                Assert.That(letters.Add(ShatterNightRules.LetterOf(role)), Is.True, "one letter each on the minimap");
                Assert.That(hints.Add(ShatterNightRules.HintOf(role)), Is.True);
                Assert.That(ShatterNightRules.WardHit(role, 20f), Is.GreaterThanOrEqualTo(20f));
                Assert.That(ShatterNightRules.WardHit(role, 20f), Is.LessThan(HearthRules.WardStrength(1, 0) * 0.1f), "no single blow takes a tenth of the weakest ward");
            }
        }

        [Test]
        public void BossesTakeTurnsAndGrow()
        {
            HashSet<string> names = new HashSet<string>();
            for (int n = 0; n < 3; n++)
            {
                NightBoss b = ShatterNightRules.Boss(n, 1), later = ShatterNightRules.Boss(n + 3, 1);
                Assert.That(names.Add(b.Name), Is.True);
                Assert.That(later.Name, Is.EqualTo(b.Name));
                Assert.That(later.HealthScale, Is.GreaterThan(b.HealthScale));
                Assert.That(CreatureSpeciesDb.Get(b.Species), Is.Not.Null);
                Assert.That(CreatureSpeciesDb.Get(b.Species).Boss, Is.False, "never a story boss: its first win stays untouched");
            }
        }

        [Test]
        public void TheWardFallsAtZeroAndMendsOnlyWhileItStands()
        {
            NightFight f = new NightFight(1, 1, 3, 5);
            Assert.That(f.TurretUp(0) && f.TurretUp(1), Is.True);
            Assert.That(f.HitGate(f.GateMax - 1f), Is.False);
            Assert.That(f.HitGate(5f), Is.True, "this blow broke it");
            Assert.That(f.HitGate(5f), Is.False, "it breaks once");
            Assert.That(f.HitWard(f.WardMax * 0.5f), Is.False);
            f.Mend(ShatterNightRules.MendShare);
            Assert.That(f.WardShare, Is.EqualTo(0.5f + ShatterNightRules.MendShare).Within(1e-3f));
            Assert.That(f.HitWard(float.NaN), Is.False);
            Assert.That(f.HitWard(f.WardMax), Is.True);
            f.Mend(1f);
            Assert.That(f.Fallen, Is.True, "a fallen ward stays down");
            Assert.That(f.HitTurret(0, 1e6f), Is.True);
            Assert.That(f.TurretUp(0), Is.False);
            Assert.That(f.TurretUp(1), Is.True);
            NightFight bare = new NightFight(1, 0, 0, 5);
            Assert.That(bare.GateUp, Is.False);
            Assert.That(bare.TurretUp(0), Is.False);
            Assert.That(ShatterNightRules.WardHit(NightRole.Leech, 3f), Is.GreaterThan(3f), "leeches are after the ward");
        }

        // ================================================================== the repeating War Clock

        [Test]
        public void AttacksRepeatADayOrTwoLaterAndKeepApart()
        {
            List<float> others = new List<float> { 130f, 140f, -1f };
            HashSet<int> hours = new HashSet<int>();
            for (int i = 0; i < 200; i++)
            {
                float at = WarRepeatRules.NextAttackAt(100f, new WarRandom(i), others);
                Assert.That(at, Is.InRange(100f + WarRepeatRules.MinHours, 100f + WarRepeatRules.MaxHours + 2f * WarRepeatRules.ApartHours));
                Assert.That(System.Math.Abs(at - 130f), Is.GreaterThanOrEqualTo(WarRepeatRules.ApartHours));
                Assert.That(System.Math.Abs(at - 140f), Is.GreaterThanOrEqualTo(WarRepeatRules.ApartHours));
                hours.Add((int)at);
            }
            Assert.That(hours.Count, Is.GreaterThan(8), "not always the same hour");
            List<float> seven = new List<float> { 110f, 120f, 130f, 140f, 150f, 160f, 170f };
            for (int i = 0; i < 50; i++)
                Assert.That(WarRepeatRules.NextAttackAt(100f, new WarRandom(i), seven), Is.GreaterThanOrEqualTo(100f + WarRepeatRules.MinHours + 4f * WarRepeatRules.HoursPerKeep), "eight keeps: longer pauses");
            Assert.That(WarRepeatRules.MinHours, Is.GreaterThanOrEqualTo(WarClockRules.AftershockHours), "the aftershock ward is kept");
        }

        [Test]
        public void AKeepIsAttackedAgainAndAgain()
        {
            SiegeBook b = new SiegeBook(CrystalWarSiegeBookTests.ReadCatalog(), TestData.DefaultSeed);
            const string id = "keep_ember_court";
            b.Begin(id, true, false);
            for (int i = 0; i < 4; i++) b.DestroyPylon(id, i);
            b.DebugFillSiphon(id);
            Assert.That(b.Choose(id, SiegeChoice.Claim, 0f), Is.True);
            int announced = 0, lost = 0;
            float last = -100f;
            List<WarEvent> events = new List<WarEvent>();
            for (float h = 0f; h < 240f; h += 0.25f)
            {
                events.Clear();
                b.Tick(1f, h, null, false, events);
                foreach (WarEvent e in events)
                {
                    if (e.Kind == WarEventKind.AttackAnnounced) announced++;
                    if (e.Kind != WarEventKind.AttackLost) continue;
                    lost++;
                    Assert.That(h - last, Is.GreaterThanOrEqualTo(24f - 0.3f));
                    last = h;
                }
            }
            Assert.That(lost, Is.InRange(4, 11), "ten in-game days");
            Assert.That(announced, Is.GreaterThanOrEqualTo(lost));
            Assert.That(b.TakeTribute(id, 0.25f), Is.GreaterThan(0f));
            Assert.That(b.TakeTribute("nothing", 1f), Is.EqualTo(0f));
        }

        [Test]
        public void AnOldSaveWithItsOneAttackBehindItGetsTheNextOne()
        {
            SiegeBook b = new SiegeBook(CrystalWarSiegeBookTests.ReadCatalog(), TestData.DefaultSeed);
            CrystalWarSave s = new CrystalWarSave();
            s.Keeps.Add(new CrystalWarKeepSave { Id = "keep_ember_court", State = (int)SiegeState.Claimed, Attacks = 1, AttackAt = -1f, ClaimedAt = 3f });
            b.Restore(s);
            b.Tick(1f, 200f, null, false, null);
            Assert.That(b.Status("keep_ember_court").AttackAt, Is.GreaterThanOrEqualTo(200f + WarRepeatRules.MinHours - 0.01f));
        }

        [Test]
        public void StreetFightsAndSurgesHaveTheirHours()
        {
            Assert.That(WarRepeatRules.SkirmishDue(3, 12f, 2), Is.True);
            Assert.That(WarRepeatRules.SkirmishDue(3, 12f, 3), Is.False, "once a day");
            Assert.That(WarRepeatRules.SkirmishDue(3, 22f, 2), Is.False, "never in the night");
            Assert.That(WarRepeatRules.SurgeDue(3, 14f, 2), Is.False);
            Assert.That(WarRepeatRules.SurgeDue(4, 14f, 2), Is.True);
        }

        // ================================================================== saves

        [Test]
        public void TheHomeBaseSurvivesASaveAndAnOldSaveStartsEmpty()
        {
            HearthBook b = new HearthBook();
            b.Raise(HearthModule.Watchtower);
            b.Raise(HearthModule.Watchtower);
            b.Raise(HearthModule.FlightDais);
            b.Start(6, false);
            b.End(true);
            b.GuardUid = 3;
            b.LastReportDay = 7;
            CrystalWarSave s = new CrystalWarSave();
            b.Capture(s);
            HearthBook c = new HearthBook();
            c.Restore(s);
            Assert.That(c.Built(HearthModule.Watchtower), Is.EqualTo(2));
            Assert.That(c.Built(HearthModule.FlightDais), Is.EqualTo(1));
            Assert.That(c.NightsWon, Is.EqualTo(1));
            Assert.That(c.LastNightDay, Is.EqualTo(6));
            Assert.That(c.Chest, Is.EqualTo((int)Rarity.Rare), "an unopened chest waits");
            Assert.That(c.GuardUid, Is.EqualTo(3));
            Assert.That(c.LastReportDay, Is.EqualTo(7));
            HearthBook old = new HearthBook();
            old.Restore(new CrystalWarSave());
            Assert.That(old.Sum, Is.EqualTo(0));
            Assert.That(old.LastNightDay, Is.EqualTo(-1));
            Assert.That(old.Chest, Is.EqualTo(-1));
            old.Restore(new CrystalWarSave { HearthLevels = null, NightChest = 99 });
            Assert.That(old.Sum, Is.EqualTo(0));
            Assert.That(old.Chest, Is.EqualTo(-1));
        }
    }
}
