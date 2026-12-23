using System;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The triggers of the ordinary guns: every kind kills an ordinary enemy in about a second, heats up like a magazine and costs the same charge per second.</summary>
    public sealed class LookGunActionTests
    {
        /// <summary>Health and armour of an ordinary armed enemy.</summary>
        private const float Enemy = 165f;

        private static WeaponDef Gun(LootArchetype kind, int maker, int level, Rarity rarity)
        {
            return LootGenerator.ToWeaponDef(LootGenerator.Generate(5200 + maker * 31 + (int)kind, level, rarity, (int)kind, maker), WeaponId.Loot1);
        }

        private static float SecondsToKill(WeaponDef d, float health)
        {
            GunAction a = GunActionRules.Of(d);
            int shots = Mathf.CeilToInt(health / Mathf.Max(0.01f, d.ShotDamage * d.Pellets));
            float charge = a == GunAction.Pulse ? 0.45f : 0f;
            return charge + (shots - 1) * d.Interval;
        }

        [Test]
        public void EveryKindAndMakerKillsAnOrdinaryEnemyInAboutASecond()
        {
            foreach (LootArchetype kind in Enum.GetValues(typeof(LootArchetype)))
                for (int maker = 0; maker < LootGenerator.MakerCount; maker++)
                {
                    WeaponDef d = Gun(kind, maker, 3, Rarity.Uncommon);
                    Assert.That(SecondsToKill(d, Enemy), Is.InRange(0f, 1.75f), kind + " of maker " + maker + " damage " + d.ShotDamage + " x" + d.Pellets + " every " + d.Interval);
                }
        }

        [Test]
        public void AFullMagazineIsOneOverheatAndLastsLongEnough()
        {
            foreach (LootArchetype kind in Enum.GetValues(typeof(LootArchetype)))
                for (int maker = 0; maker < LootGenerator.MakerCount; maker++)
                {
                    WeaponDef d = Gun(kind, maker, 5, Rarity.Rare);
                    float shots = 1f / d.HeatPerShot;
                    Assert.That(shots, Is.GreaterThanOrEqualTo(3f), kind.ToString());
                    Assert.That(shots * d.Interval, Is.InRange(1.4f, 9f), kind + " of maker " + maker + " fires this many seconds before it vents");
                    Assert.That(shots * d.ShotDamage * d.Pellets, Is.GreaterThan(Enemy * 1.5f), kind + ": one magazine is worth more than one enemy");
                }
        }

        [Test]
        public void EveryGunCostsTheSameChargePerSecond()
        {
            foreach (LootArchetype kind in Enum.GetValues(typeof(LootArchetype)))
            {
                WeaponDef d = Gun(kind, 2, 5, Rarity.Rare);
                float cost = CrystalCombatPolicy04F.ShotCost(d, CrystalCombatPolicy04F.Behavior(d), false);
                Assert.That(cost / d.Interval, Is.InRange(6f, 13f), kind.ToString());
                Assert.That(CrystalCombatPolicy04F.ShotCost(d, CrystalCombatPolicy04F.Behavior(d), true), Is.GreaterThan(cost));
            }
        }

        [Test]
        public void HoldingTheTriggerFiresSubmachineGunsAndRifles()
        {
            Assert.That(Gun(LootArchetype.Smg, 0, 5, Rarity.Rare).Fire, Is.EqualTo(FireKind.Auto));
            Assert.That(Gun(LootArchetype.AssaultRifle, 0, 5, Rarity.Rare).Fire, Is.EqualTo(FireKind.Auto));
            Assert.That(Gun(LootArchetype.Pistol, 0, 5, Rarity.Rare).Fire, Is.EqualTo(FireKind.Semi));
            Assert.That(Gun(LootArchetype.Shotgun, 0, 5, Rarity.Rare).Pellets, Is.InRange(5, 9));
            Assert.That(60f / Gun(LootArchetype.Smg, 3, 5, Rarity.Rare).Interval, Is.GreaterThan(500f), "rounds a minute");
        }

        [Test]
        public void SignatureFociAndBladesKeepTheirOwnTriggers()
        {
            for (int unique = 17; unique <= 22; unique++)
            {
                LootGun g = LootGenerator.Generate(900 + unique, 10, Rarity.Mythic);
                g.Unique = unique;
                WeaponDef d = LootGenerator.ToWeaponDef(g, WeaponId.Loot2);
                Assert.That(GunActionRules.Of(d), Is.EqualTo(GunAction.None), d.Name);
                Assert.That(d.GunScale, Is.EqualTo(1f));
                Assert.That(CrystalCombatPolicy04F.ShotCost(d, CrystalCombatPolicy04F.Behavior(d), false), Is.EqualTo(CrystalCombatPolicy04F.ShotCost(CrystalCombatPolicy04F.Behavior(d), false)));
            }
            Assert.That(GunActionRules.Of(Weapons.Get(WeaponId.VoltKatana)), Is.EqualTo(GunAction.None));
            Assert.That(GunActionRules.Of((WeaponDef)null), Is.EqualTo(GunAction.None));
        }

        [Test]
        public void TheFixedGunsHitHarderForThePlayerOnly()
        {
            for (int i = (int)WeaponId.VectorSidearm; i <= 15; i++)
            {
                WeaponDef d = Weapons.Get((WeaponId)i);
                Assert.That(d.GunScale, Is.InRange(0.3f, 6f), d.Name);
                Assert.That(d.ShotDamage, Is.EqualTo(d.Damage * d.GunScale).Within(0.001f));
                // What other people shoot with stays inside the old bounds of the conversion.
                Assert.That(d.Damage, Is.InRange(5f, 145f), d.Name);
            }
        }

        [Test]
        public void TheCloudHasAMiddleAndNoHole()
        {
            for (int shot = 0; shot < 12; shot++)
            {
                Assert.That(GunActionRules.Cloud(0, 8, shot), Is.EqualTo(Vector2.zero));
                Vector2 sum = Vector2.zero;
                for (int i = 1; i < 8; i++)
                {
                    Vector2 at = GunActionRules.Cloud(i, 8, shot);
                    Assert.That(at.magnitude, Is.InRange(0.5f, 1.001f));
                    sum += at;
                }
                Assert.That(sum.magnitude, Is.LessThan(1.6f), "the cloud is centred");
            }
        }

        [Test]
        public void EveryActionHasALineACrystalAndAHandlingRow()
        {
            foreach (GunAction a in Enum.GetValues(typeof(GunAction)))
            {
                if (a == GunAction.None) continue;
                Assert.That(GunActionRules.Line(a), Is.Not.Empty);
                Assert.That(GunActionRules.Crystal(a), Is.Not.EqualTo(CrystalBehavior.None));
                Assert.That(GunActionRules.FeelRow(a, GunActionRules.Crystal(a)), Is.InRange(1, GunFeelRules.KindRows - 1));
                Assert.That(GunActionRules.Magazine(a, 0), Is.GreaterThan(2));
            }
        }
    }
}
