using System;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The maker's gun in the hand: which weapons get one, and the light that lives in it.</summary>
    public class LookGunHeldTests
    {
        [Test]
        public void EveryOrdinaryGunHasAMakerAndNothingElseDoes()
        {
            foreach (WeaponId id in Enum.GetValues(typeof(WeaponId)))
            {
                if (id == WeaponId.Count || Weapons.IsLoot(id)) continue;
                WeaponDef d = Weapons.Get(id);
                if (d == null) continue;
                LootGun g = LootGunModels.StoryLook(id);
                Assert.AreEqual(d.IsGun, g != null, id + ": a gun is drawn as its maker's, a blade or a bomb never");
                if (g == null) continue;
                Assert.AreEqual(CrystalBehavior.None, CrystalFocusDb.BehaviorOfUnique(g.Unique), id + " is not one of the six named foci");
                Assert.AreEqual(Rarity.Common, g.Rarity, id + " stays plain beside a gun he won");
            }
        }

        [Test]
        public void TheHandsFitTheGun()
        {
            // A gun held with one hand must not be built as a long gun, and a long one needs a place for the second hand.
            foreach (WeaponId id in Enum.GetValues(typeof(WeaponId)))
            {
                if (id == WeaponId.Count || Weapons.IsLoot(id)) continue;
                LootGun g = LootGunModels.StoryLook(id);
                if (g == null) continue;
                LootGunModels.Whole w = LootGunModels.BuildWholeData(g);
                Assert.Greater(w.Muzzle.z, 0.1f, id + " fires forward");
                if (!LootGunModels.IsTwoHanded(g)) continue;
                Assert.Greater(w.Foregrip.z, 0.08f, id + ": the second hand holds it in front of the first");
                Assert.Less(w.Foregrip.z, w.Muzzle.z, id + ": and behind its mouth");
            }
        }

        [Test]
        public void ChargeShotAndHeatComeAndGo()
        {
            Vector4 life = Vector4.zero;
            for (int i = 0; i < 30; i++) life = LookGunRig.Step(life, 1f, true, 0.2f, false, 1f / 60f);
            Assert.AreEqual(1f, life.x, 0.001f, "a full charge shows in half a second");
            Assert.AreEqual(1f, life.z, 0.001f, "a running beam shows");
            Assert.AreEqual(0f, life.w, 0.001f, "a cool gun is not red");
            life.y = 1f;
            for (int i = 0; i < 60; i++) life = LookGunRig.Step(life, 0f, false, 1f, true, 1f / 60f);
            Assert.AreEqual(0f, life.x, 0.001f);
            Assert.AreEqual(0f, life.y, 0.001f, "the kick of a shot is over within a second");
            Assert.AreEqual(1f, life.w, 0.001f, "too hot burns red");
            for (int i = 0; i < 90; i++) life = LookGunRig.Step(life, 0f, false, 0f, false, 1f / 60f);
            Assert.AreEqual(Vector4.zero, life, "at rest nothing is left, so the gun is drawn together with the others again");
        }
    }
}
