using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The traits, parts and named guns on the live crystal guns: every sentence on the card is short and has its number, no
    /// trait makes a fight much shorter, many traits together stay inside their budget, every part changes something, and a
    /// gun still rebuilds from its seed.
    /// </summary>
    public sealed class LookGunTraitsTests
    {
        /// <summary>Health and armour of an ordinary armed enemy.</summary>
        private const float Enemy = 169f;
        private static readonly string[] OldWords = { "magazine", "reload", "bullet", "round", "rocket", "ammo" };

        private static LootGun Gun(int seed, LootArchetype kind, int maker, Rarity rarity)
        {
            return LootGenerator.Generate(91000 + seed * 977 + maker * 31 + (int)kind, 5, rarity, (int)kind, maker);
        }

        private static WeaponDef Def(LootGun g) { return LootGenerator.ToWeaponDef(g, WeaponId.Loot1); }

        /// <summary>At eight metres about nine of ten shards of a shotgun's cloud hit one body.</summary>
        private static float HealthFor(LootArchetype kind) { return kind == LootArchetype.Shotgun ? Enemy / 0.9f : Enemy; }

        private static void Clean(string text, int most, string who)
        {
            Assert.That(text.Length, Is.InRange(12, most), who + ": " + text);
            Assert.That(text.EndsWith("."), Is.True, who + " is a sentence");
            bool digit = false;
            foreach (char c in text)
            {
                Assert.That(c >= ' ' && c < 127, Is.True, who + " has a strange character");
                digit |= char.IsDigit(c);
            }
            Assert.That(digit || text.StartsWith("Silent"), Is.True, who + " says its number: " + text);
            foreach (string old in OldWords) Assert.That(text.ToLowerInvariant().Contains(old), Is.False, who + " speaks of a " + old + ": " + text);
        }

        [Test]
        public void EveryTraitSaysOneShortSentenceWithItsNumber()
        {
            HashSet<string> names = new HashSet<string>();
            Assert.That(Enum.GetValues(typeof(LootTrait)).Length, Is.EqualTo(GunTraitRules.Count));
            for (int t = 0; t < GunTraitRules.Count; t++)
            {
                string name = GunTraitRules.Name((LootTrait)t);
                Assert.That(names.Add(name), Is.True, name + " twice");
                Assert.That(LootGenerator.TraitName((LootTrait)t), Is.EqualTo(name));
                foreach (LootArchetype kind in Enum.GetValues(typeof(LootArchetype)))
                    if (GunTraitRules.Valid((LootTrait)t, kind)) Clean(GunTraitRules.Text((LootTrait)t, kind), 100, name + " on " + kind);
            }
        }

        [Test]
        public void TraitIdsKeepTheirOrderForTheSaves()
        {
            string[] order =
            {
                "Ricochet", "Piercing", "ExplosiveRounds", "ChainLightning", "HomingRockets", "SplitShot", "BurstFire", "ChargeShot", "DoubleBarrel", "RefillOnKill",
                "LifeSteal", "CritCascade", "EmptyNova", "Penetrator", "SpinUp"
            };
            for (int i = 0; i < order.Length; i++) Assert.That(((LootTrait)i).ToString(), Is.EqualTo(order[i]));
        }

        [Test]
        public void EveryNamedGunDoesOneThingOfItsOwn()
        {
            HashSet<string> lines = new HashSet<string>();
            for (int u = 0; u < GunUniqueRules.Count; u++)
            {
                Clean(GunUniqueRules.Line(u), 100, "unique " + u);
                Assert.That(lines.Add(GunUniqueRules.Line(u)), Is.True);
            }
            Assert.That(GunUniqueRules.Line(-1), Is.Empty);
            for (int u = GunUniqueRules.Count; LootUniques.Get(u) != null; u++) Assert.That(GunUniqueRules.Line(u), Is.Empty, "unique " + u + " has rules elsewhere");
            Assert.That(LootUniques.Get(GunUniqueRules.AlleySaint).Name, Does.Contain("Alley Saint"));
            Assert.That(LootUniques.Get(GunUniqueRules.DoorPrize).Name, Does.Contain("Door Prize"));
            Assert.That(LootUniques.Get(GunUniqueRules.Hoarfrost).Name, Does.Contain("Hoarfrost"));
            Assert.That(LootUniques.Get(GunUniqueRules.SkylineRequiem).Name, Does.Contain("Skyline Requiem"));
            Assert.That(GunUniqueRules.Heat(GunUniqueRules.DuskClock, 23f), Is.LessThan(1f));
            Assert.That(GunUniqueRules.Heat(GunUniqueRules.DuskClock, 12f), Is.EqualTo(1f));
            Assert.That(GunUniqueRules.Heat(GunUniqueRules.AlleySaint, 23f), Is.EqualTo(1f));
            Assert.That(GunUniqueRules.Streak(GunUniqueRules.Hoarfrost, 99), Is.EqualTo(1.3f).Within(0.001f));
        }

        [Test]
        public void TheTraitsOfTheNamedGunsAreWhatTheirLineNeeds()
        {
            Assert.That(Unique(GunUniqueRules.AlleySaint).HasTrait(LootTrait.Ricochet), Is.True);
            Assert.That(Unique(GunUniqueRules.MothSwarm).HasTrait(LootTrait.HomingRockets), Is.True);
            Assert.That(Unique(GunUniqueRules.PrismRiot).HasTrait(LootTrait.SplitShot), Is.True);
            Assert.That(Unique(GunUniqueRules.SkylineRequiem).HasTrait(LootTrait.SpinUp), Is.True);
            Assert.That(GunActionRules.Of(Unique(GunUniqueRules.RooftopSermon).Archetype), Is.EqualTo(GunAction.Orb));
            Assert.That(GunActionRules.Of(Unique(GunUniqueRules.Hoarfrost).Archetype), Is.EqualTo(GunAction.Pulse));
            Assert.That(1f / Def(Unique(GunUniqueRules.GutterChoir)).HeatPerShot, Is.GreaterThanOrEqualTo(GunUniqueRules.ChoirShots - 0.01f));
            Assert.That(GunPartRules.OrbRadius(Def(Unique(GunUniqueRules.RooftopSermon))), Is.GreaterThanOrEqualTo(1.4f));
        }

        private static LootGun Unique(int u) { return LootGenerator.Generate(4400 + u, 8, Rarity.Legendary, -1, -1, u); }

        [Test]
        public void NoTraitShortensAFightByMuchMoreThanAQuarter()
        {
            foreach (LootArchetype kind in Enum.GetValues(typeof(LootArchetype)))
            {
                float plain = 0f;
                float[] with = new float[GunTraitRules.Count];
                int n = 0;
                for (int s = 0; s < 30; s++)
                    for (int maker = 0; maker < LootGenerator.MakerCount; maker++)
                    {
                        WeaponDef d = Def(Gun(s, kind, maker, Rarity.Rare));
                        plain += GunTraitRules.SecondsToKill(d, 0, HealthFor(kind));
                        for (int t = 0; t < GunTraitRules.Count; t++) with[t] += GunTraitRules.SecondsToKill(d, 1 << t, HealthFor(kind));
                        n++;
                    }
                Assert.That(plain / n, Is.InRange(0.35f, 1.6f), kind + " without traits");
                for (int t = 0; t < GunTraitRules.Count; t++)
                    if (GunTraitRules.Valid((LootTrait)t, kind)) Assert.That(with[t] / plain, Is.InRange(0.73f, 1.001f), GunTraitRules.Name((LootTrait)t) + " on " + kind);
            }
        }

        [Test]
        public void AllTraitsOfAGunTogetherStayInsideTheBudget()
        {
            foreach (Rarity rarity in new[] { Rarity.Epic, Rarity.Legendary, Rarity.Mythic })
                foreach (LootArchetype kind in Enum.GetValues(typeof(LootArchetype)))
                {
                    float plain = 0f, with = 0f;
                    for (int s = 0; s < 40; s++)
                    {
                        LootGun g = Gun(s, kind, s % LootGenerator.MakerCount, rarity);
                        WeaponDef d = Def(g);
                        if (GunActionRules.Of(d) == GunAction.None) continue;
                        int mask = 0;
                        foreach (LootTrait t in g.Traits) mask |= 1 << (int)t;
                        // A tough enemy, so whole shots do not hide the difference.
                        plain += GunTraitRules.SecondsToKill(d, 0, 2500f);
                        with += GunTraitRules.SecondsToKill(d, mask, 2500f);
                    }
                    Assert.That(with / plain, Is.InRange(0.6f, 1.001f), rarity + " " + kind);
                }
        }

        [Test]
        public void TheBudgetHoldsOnTheTargetAndOnTheOthers()
        {
            GunTraitBudget b = new GunTraitBudget();
            b.Rate(100f);
            b.Clear();
            float got = 0f, plain = 0f;
            for (int i = 0; i < 50; i++)
            {
                b.Direct(7, 20f, 2f, i * 0.1f);
                plain += 20f;
                got += b.Allow(7, 30f, i * 0.1f);
            }
            Assert.That(got + 100f, Is.LessThanOrEqualTo(plain * (GunTraitRules.MaxTogether - 1f) + 0.01f), "the boosts count too");
            Assert.That(got, Is.GreaterThan(plain * 0.2f), "and the traits really do something");
            float area = 0f;
            for (int i = 0; i < 100; i++) area += b.Allow(8 + i % 5, 60f, 10f + i * 0.05f);
            Assert.That(area, Is.InRange(300f, 100f * GunTraitRules.AreaShare * 6.1f), "five seconds of damage to other enemies");
            Assert.That(b.Allow(7, 0f, 20f), Is.EqualTo(0f));
        }

        [Test]
        public void EveryPartChangesTheLiveGun()
        {
            foreach (LootArchetype kind in new[] { LootArchetype.AssaultRifle, LootArchetype.CrystalCaster, LootArchetype.Sniper, LootArchetype.Shotgun })
                for (int part = 0; part < LootGenerator.PartCount; part++)
                {
                    HashSet<string> seen = new HashSet<string>();
                    for (int v = 0; v < 3; v++)
                    {
                        LootGun g = Gun(3, kind, 1, Rarity.Rare);
                        g.Parts[part] = v;
                        LootGenerator.Refresh(g);
                        WeaponDef d = Def(g);
                        GunPartTotals p = GunPartRules.Of(g);
                        string live = d.ShotDamage.ToString("0.00") + "|" + d.Interval.ToString("0.000") + "|" + d.HeatPerShot.ToString("0.0000") + "|" + d.Range.ToString("0.0") + "|" + d.CritChance.ToString("0.000")
                            + "|" + d.CritMultiplier.ToString("0.00") + "|" + d.ElementChance.ToString("0.000") + "|" + p.Hip.ToString("0.00") + "|" + p.Aim.ToString("0.00") + "|" + p.Kick.ToString("0.00") + "|" + p.Reload.ToString("0.00") + "|" + g.Stats.Handling.ToString("0.00");
                        seen.Add(live);
                    }
                    Assert.That(seen.Count, Is.GreaterThanOrEqualTo(3), kind + " part " + part + ": two variants are the same gun in the hand");
                }
        }

        [Test]
        public void ReloadsAndReachStayInsideTheirLimits()
        {
            foreach (LootArchetype kind in Enum.GetValues(typeof(LootArchetype)))
                for (int s = 0; s < 40; s++)
                {
                    WeaponDef d = Def(Gun(s, kind, s % LootGenerator.MakerCount, Rarity.Epic));
                    CrystalBehavior b = CrystalCombatPolicy04F.Behavior(d);
                    float hot = GunPartRules.ReloadSeconds(d, b, 1f), cool = GunPartRules.ReloadSeconds(d, b, 0.2f);
                    Assert.That(hot, Is.InRange(GunPartRules.ShortestReload, GunReloadRules.LongestReload), kind.ToString());
                    Assert.That(cool, Is.LessThanOrEqualTo(hot));
                    Assert.That(GunPartRules.Spread(d, true), Is.LessThanOrEqualTo(GunPartRules.Spread(d, false)));
                    Assert.That(d.Range, Is.InRange(25f, 210f), kind.ToString());
                }
            LootGun g = Gun(4, LootArchetype.CrystalCaster, 0, Rarity.Rare);
            g.Parts[5] = 2;
            LootGenerator.Refresh(g);
            float quick = 1f / Def(g).HeatPerShot;
            g.Parts[5] = 3;
            LootGenerator.Refresh(g);
            Assert.That(1f / Def(g).HeatPerShot, Is.GreaterThan(quick * 1.3f), "bigger cells keep a beam on for longer");
        }

        [Test]
        public void BurstsAndSpinKeepTheirPace()
        {
            foreach (float interval in new[] { 0.09f, 0.12f, 0.18f, 0.25f })
            {
                float three = GunTraitRules.BurstPace(interval, 0) + GunTraitRules.BurstPace(interval, 1) + GunTraitRules.BurstPace(interval, 2);
                Assert.That(three, Is.EqualTo(interval * 3f * GunTraitRules.BurstPaceShare).Within(0.012f), "three shots every " + interval);
                Assert.That(GunTraitRules.BurstPace(interval, 0), Is.LessThan(GunTraitRules.BurstPace(interval, 2)), "one hears the burst");
            }
            float spin = 0f;
            for (int i = 0; i < 100; i++) spin = GunTraitRules.Spin(spin, true, 0.02f);
            Assert.That(spin, Is.EqualTo(1f));
            Assert.That(GunTraitRules.SpinPace(0.1f, spin), Is.EqualTo(0.08f).Within(0.0001f));
            Assert.That(GunTraitRules.Spin(1f, false, 0.6f), Is.EqualTo(0f));
        }

        [Test]
        public void AKillCoolsTheGunAndShortensItsVent()
        {
            CrystalHeat h = new CrystalHeat();
            h.Add(5, 0.6f, 2f);
            Assert.That(h.Cool(5, GunTraitRules.CoolKill), Is.EqualTo(0.35f).Within(0.001f));
            Assert.That(h.HeatOf(5), Is.EqualTo(0.25f).Within(0.001f));
            Assert.That(h.Cool(6, 0.35f), Is.EqualTo(0f), "a gun that is not hot");
            h.Add(5, 1f, 2f);
            Assert.That(h.IsVenting(5), Is.True);
            h.Cool(5, 0.35f);
            Assert.That(h.VentLeftOf(5), Is.EqualTo(1.3f).Within(0.01f));
            h.Cool(5, 1f);
            h.Tick(0.02f);
            Assert.That(h.CanFire(5), Is.True);
        }

        [Test]
        public void AGunStillRebuildsFromItsSeed()
        {
            for (int s = 0; s < 60; s++)
            {
                LootArchetype kind = (LootArchetype)(s % LootGenerator.ArchetypeCount);
                LootGun a = Gun(s, kind, s % LootGenerator.MakerCount, Rarity.Epic), b = Gun(s, kind, s % LootGenerator.MakerCount, Rarity.Epic);
                Assert.That(b.Traits, Is.EqualTo(a.Traits));
                Assert.That(b.Parts, Is.EqualTo(a.Parts));
                Assert.That(Def(b).ShotDamage, Is.EqualTo(Def(a).ShotDamage));
                Assert.That(Def(b).HeatPerShot, Is.EqualTo(Def(a).HeatPerShot));
            }
        }

        [Test]
        public void TheSoundsAreCleanAndShort()
        {
            for (int i = 0; i < (int)GunTraitSounds.Clip.Count; i++)
            {
                float[] b = GunTraitSounds.Make((GunTraitSounds.Clip)i);
                Assert.That(b.Length, Is.InRange(1000, AudioSynth.Rate * 2));
                float peak = 0f;
                for (int n = 0; n < b.Length; n++)
                {
                    Assert.That(float.IsNaN(b[n]) || float.IsInfinity(b[n]), Is.False);
                    peak = Mathf.Max(peak, Mathf.Abs(b[n]));
                }
                Assert.That(peak, Is.InRange(0.5f, 1f), ((GunTraitSounds.Clip)i).ToString());
                Assert.That(Mathf.Abs(b[b.Length - 1]), Is.LessThan(0.1f), (GunTraitSounds.Clip)i + " ends with a click");
            }
        }
    }
}
