using System;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The sculpted guns: every maker has every kind, in the measures the hands and the shots count on.</summary>
    public class LookGunCarvedTests
    {
        private static LootGun Gun(int maker, LootArchetype kind, int barrel = 0, int stock = 0, Rarity rarity = Rarity.Common)
        {
            LootGun g = new LootGun { Archetype = kind, Maker = (LootMaker)maker, Rarity = rarity, Element = Element.Ember, Name = "test" };
            g.Parts[(int)LootPart.Barrel] = barrel;
            g.Parts[(int)LootPart.Stock] = stock;
            return g;
        }

        private static Bounds BoundsOf(LootGunModels.Skin s)
        {
            Bounds b = new Bounds(s.Points[0], Vector3.zero);
            for (int i = 1; i < s.Points.Count; i++) b.Encapsulate(s.Points[i]);
            return b;
        }

        [Test]
        public void EveryMakerHasEveryKindAndEverySlotIsKnown([Values(0, 1, 2, 3, 4, 5)] int maker)
        {
            foreach (LootArchetype kind in Enum.GetValues(typeof(LootArchetype)))
            {
                string file = LootGunModels.CarvedFile(Gun(maker, kind));
                LookPart p = LookKit.Get(file);
                Assert.IsNotNull(p, file);
                Assert.AreEqual(2, p.Levels.Length, file + " has a near and a far mesh");
                for (int l = 0; l < 2; l++)
                    foreach (string slot in p.Slots[l])
                    {
                        int part;
                        Assert.Greater(LootGunModels.SlotSurface(slot, (LootMaker)maker, out part), 0, file + ": the slot " + slot + " has a surface");
                    }
            }
        }

        [Test]
        public void TheGunFitsTheHandsAndTheShot([Values(0, 1, 2, 3, 4, 5)] int maker)
        {
            foreach (LootArchetype kind in Enum.GetValues(typeof(LootArchetype)))
            {
                LootGun g = Gun(maker, kind);
                for (int level = 0; level < 2; level++)
                {
                    LootGunModels.Skin s = LootGunModels.BuildCarvedData(g, level);
                    string what = LootGunModels.CarvedFile(g) + " level " + level;
                    Bounds b = BoundsOf(s);
                    // The far gun (worn beyond nine metres) has few faces: its mouth may end a little earlier.
                    Assert.AreEqual(s.Muzzle.z, b.max.z, level == 0 ? 0.02f : 0.04f, what + ": the shot leaves at the end of the mouth");
                    Assert.Less(Mathf.Max(b.max.x, -b.min.x), 0.13f, what + " is not wider than a gun");
                    Assert.Greater(b.min.z, -0.34f, what + ": the butt stays before the shoulder");
                    Assert.Greater(b.min.y, -0.16f, what);
                    Assert.Less(b.max.y, 0.32f, what);
                    float palm = 9f, support = 9f;
                    for (int i = 0; i < s.Triangles.Count; i += 3)
                    {
                        Vector3 p = s.Points[s.Triangles[i]], q = s.Points[s.Triangles[i + 1]], r = s.Points[s.Triangles[i + 2]];
                        palm = Mathf.Min(palm, Away(new Vector3(0f, -0.02f, -0.002f), p, q, r));
                        support = Mathf.Min(support, Away(s.Foregrip, p, q, r));
                    }
                    Assert.Less(palm, 0.03f, what + ": there is a handle in the right hand");
                    if (LootGunModels.IsTwoHanded(g)) Assert.Less(support, level == 0 ? 0.045f : 0.06f, what + ": there is something for the left hand");
                }
            }
        }

        /// <summary>How far a point is from a face (its corners, its sides and its middle), not only from the nearest corner.</summary>
        private static float Away(Vector3 at, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            float size = n.sqrMagnitude;
            if (size > 1e-16f)
            {
                Vector3 p = at - n * (Vector3.Dot(at - a, n) / size);
                float u = Vector3.Dot(Vector3.Cross(b - p, c - p), n), v = Vector3.Dot(Vector3.Cross(c - p, a - p), n), w = Vector3.Dot(Vector3.Cross(a - p, b - p), n);
                if (u >= 0f && v >= 0f && w >= 0f) return (at - p).magnitude;
            }
            return Mathf.Min(Line(at, a, b), Mathf.Min(Line(at, b, c), Line(at, c, a)));
        }

        private static float Line(Vector3 at, Vector3 a, Vector3 b)
        {
            Vector3 d = b - a;
            float t = d.sqrMagnitude > 1e-12f ? Mathf.Clamp01(Vector3.Dot(at - a, d) / d.sqrMagnitude) : 0f;
            return (at - a - d * t).magnitude;
        }

        [Test]
        public void FarGunsAreCheap([Values(0, 1, 2, 3, 4, 5)] int maker)
        {
            foreach (LootArchetype kind in Enum.GetValues(typeof(LootArchetype)))
            {
                LootGun g = Gun(maker, kind, 0, 1, Rarity.Mythic);
                Assert.Less(LootGunModels.BuildCarvedData(g, 0).Triangles.Count / 3, 20000, g.Maker + " " + kind + " near");
                Assert.Less(LootGunModels.BuildCarvedData(g, 1).Triangles.Count / 3, 6500, g.Maker + " " + kind + " far");
            }
        }

        [Test]
        public void ALongBarrelIsDrawnOutAndItsMouthKeepsItsShape()
        {
            Assert.AreEqual(0.1f, LootGunModels.Drawn(0.1f, 0.2f, 0.3f, 0.1f), 1e-5f, "nothing before the barrel moves");
            Assert.AreEqual(0.3f, LootGunModels.Drawn(0.25f, 0.2f, 0.3f, 0.1f), 1e-5f, "the middle is stretched");
            Assert.AreEqual(0.5f, LootGunModels.Drawn(0.4f, 0.2f, 0.3f, 0.1f), 1e-5f, "the mouth only moves on");
            for (int maker = 0; maker < 6; maker++)
            {
                LootGunModels.Skin s = LootGunModels.BuildCarvedData(Gun(maker, LootArchetype.AssaultRifle, 1), 0);
                Assert.AreEqual(s.Muzzle.z, BoundsOf(s).max.z, 0.02f, (LootMaker)maker + ": the long mouth ends where the shot leaves");
            }
        }
    }
}
