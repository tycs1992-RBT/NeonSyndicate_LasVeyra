using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The loot guns changed their outlines in F4 (prongs, wings, shard wheels, quills, a shell coil, a coil cage), but a
    /// hand must still find them: the muzzle and the support hand's point of every archetype and maker stay where they
    /// were before, every gun stays inside its budget and every corner names a surface the shader knows.
    /// </summary>
    public class LootGunHoldTests
    {
        private struct Hold
        {
            public LootArchetype A;
            public LootMaker M;
            public float MuzzleY, MuzzleZ, ForeY, ForeZ;

            public Hold(LootArchetype a, LootMaker m, float muzzleY, float muzzleZ, float foreY, float foreZ)
            {
                A = a; M = m; MuzzleY = muzzleY; MuzzleZ = muzzleZ; ForeY = foreY; ForeZ = foreZ;
            }
        }

        /// <summary>Measured on the guns as they were before F4 (every part at its plain shape).</summary>
        private static readonly Hold[] Before =
        {
            new Hold(LootArchetype.AssaultRifle, LootMaker.Brassjaw, 0.09415f, 0.5136f, 0.05315f, 0.3336f),
            new Hold(LootArchetype.AssaultRifle, LootMaker.Cinderline, 0.082775f, 0.4816f, 0.041774996f, 0.3016f),
            new Hold(LootArchetype.AssaultRifle, LootMaker.Dunehold, 0.087325f, 0.52f, 0.046325f, 0.34f),
            new Hold(LootArchetype.AssaultRifle, LootMaker.Oddwire, 0.078225f, 0.53599995f, 0.037225f, 0.35599998f),
            new Hold(LootArchetype.AssaultRifle, LootMaker.Saltglass, 0.073675f, 0.5584f, 0.032674998f, 0.3784f),
            new Hold(LootArchetype.AssaultRifle, LootMaker.Veyra, 0.0805f, 0.52f, 0.039499998f, 0.34f),
            new Hold(LootArchetype.CrystalCaster, LootMaker.Brassjaw, 0.098375f, 0.41400003f, 0.02f, 0.29000002f),
            new Hold(LootArchetype.CrystalCaster, LootMaker.Cinderline, 0.086187504f, 0.384f, 0.020000003f, 0.26f),
            new Hold(LootArchetype.CrystalCaster, LootMaker.Dunehold, 0.0910625f, 0.42000002f, 0.02f, 0.296f),
            new Hold(LootArchetype.CrystalCaster, LootMaker.Oddwire, 0.0813125f, 0.435f, 0.02f, 0.311f),
            new Hold(LootArchetype.CrystalCaster, LootMaker.Saltglass, 0.0764375f, 0.45600003f, 0.02f, 0.33200002f),
            new Hold(LootArchetype.CrystalCaster, LootMaker.Veyra, 0.08375001f, 0.42000002f, 0.020000003f, 0.296f),
            new Hold(LootArchetype.HandCannon, LootMaker.Brassjaw, 0.073025f, 0.3078f, 0.02f, 0.1473f),
            new Hold(LootArchetype.HandCannon, LootMaker.Cinderline, 0.0657125f, 0.29680002f, 0.019999996f, 0.1363f),
            new Hold(LootArchetype.HandCannon, LootMaker.Dunehold, 0.0686375f, 0.31f, 0.019999996f, 0.14950001f),
            new Hold(LootArchetype.HandCannon, LootMaker.Oddwire, 0.0627875f, 0.31550002f, 0.02f, 0.155f),
            new Hold(LootArchetype.HandCannon, LootMaker.Saltglass, 0.059862506f, 0.3232f, 0.020000003f, 0.1627f),
            new Hold(LootArchetype.HandCannon, LootMaker.Veyra, 0.06425f, 0.31f, 0.02f, 0.14950001f),
            new Hold(LootArchetype.Launcher, LootMaker.Brassjaw, 0.10725f, 0.43600002f, 0.037249997f, 0.23600002f),
            new Hold(LootArchetype.Launcher, LootMaker.Cinderline, 0.099125f, 0.416f, 0.029124998f, 0.216f),
            new Hold(LootArchetype.Launcher, LootMaker.Dunehold, 0.102375f, 0.44f, 0.032375f, 0.24f),
            new Hold(LootArchetype.Launcher, LootMaker.Oddwire, 0.095875f, 0.45f, 0.025875002f, 0.24999999f),
            new Hold(LootArchetype.Launcher, LootMaker.Saltglass, 0.092625f, 0.46400002f, 0.022625f, 0.264f),
            new Hold(LootArchetype.Launcher, LootMaker.Veyra, 0.0975f, 0.44f, 0.027499996f, 0.24f),
            new Hold(LootArchetype.Pistol, LootMaker.Brassjaw, 0.064575f, 0.1912f, 0.020000003f, 0.1717f),
            new Hold(LootArchetype.Pistol, LootMaker.Cinderline, 0.058887497f, 0.1722f, 0.019999996f, 0.15269999f),
            new Hold(LootArchetype.Pistol, LootMaker.Dunehold, 0.061162498f, 0.195f, 0.019999996f, 0.17549999f),
            new Hold(LootArchetype.Pistol, LootMaker.Oddwire, 0.0566125f, 0.20449999f, 0.019999996f, 0.18499999f),
            new Hold(LootArchetype.Pistol, LootMaker.Saltglass, 0.054337498f, 0.21779999f, 0.019999996f, 0.19829999f),
            new Hold(LootArchetype.Pistol, LootMaker.Veyra, 0.05775f, 0.195f, 0.020000003f, 0.17549999f),
            new Hold(LootArchetype.Shotgun, LootMaker.Brassjaw, 0.089925f, 0.5856f, 0.044924997f, 0.2556f),
            new Hold(LootArchetype.Shotgun, LootMaker.Cinderline, 0.0793625f, 0.5636f, 0.034362495f, 0.2336f),
            new Hold(LootArchetype.Shotgun, LootMaker.Dunehold, 0.0835875f, 0.59f, 0.038587496f, 0.26000002f),
            new Hold(LootArchetype.Shotgun, LootMaker.Oddwire, 0.0751375f, 0.60099995f, 0.030137504f, 0.271f),
            new Hold(LootArchetype.Shotgun, LootMaker.Saltglass, 0.070912495f, 0.6164f, 0.025912495f, 0.28640002f),
            new Hold(LootArchetype.Shotgun, LootMaker.Veyra, 0.07725f, 0.59f, 0.032249995f, 0.26000002f),
            new Hold(LootArchetype.Smg, LootMaker.Brassjaw, 0.0857f, 0.26520002f, 0.020000003f, 0.2132f),
            new Hold(LootArchetype.Smg, LootMaker.Cinderline, 0.07595f, 0.2412f, 0.019999996f, 0.1892f),
            new Hold(LootArchetype.Smg, LootMaker.Dunehold, 0.07985f, 0.26999998f, 0.02f, 0.218f),
            new Hold(LootArchetype.Smg, LootMaker.Oddwire, 0.072050005f, 0.28199998f, 0.020000003f, 0.22999997f),
            new Hold(LootArchetype.Smg, LootMaker.Saltglass, 0.06815f, 0.2988f, 0.02f, 0.24679999f),
            new Hold(LootArchetype.Smg, LootMaker.Veyra, 0.074f, 0.26999998f, 0.019999996f, 0.218f),
            new Hold(LootArchetype.Sniper, LootMaker.Brassjaw, 0.08738999f, 0.8032f, 0.045389988f, 0.3632f),
            new Hold(LootArchetype.Sniper, LootMaker.Cinderline, 0.077315f, 0.76919997f, 0.035315f, 0.3292f),
            new Hold(LootArchetype.Sniper, LootMaker.Dunehold, 0.081345f, 0.80999994f, 0.039344996f, 0.37f),
            new Hold(LootArchetype.Sniper, LootMaker.Oddwire, 0.073285f, 0.82699996f, 0.031284995f, 0.387f),
            new Hold(LootArchetype.Sniper, LootMaker.Saltglass, 0.069255f, 0.8508f, 0.027255f, 0.4108f),
            new Hold(LootArchetype.Sniper, LootMaker.Veyra, 0.0753f, 0.80999994f, 0.033299997f, 0.37f),
        };

        private static LootGun Gun(LootArchetype a, LootMaker m, Rarity r, int variant)
        {
            LootGun g = new LootGun { Archetype = a, Maker = m, Rarity = r, Element = (Element)(1 + ((int)m + (int)r) % 4) };
            for (int p = 0; p < g.Parts.Length; p++) g.Parts[p] = variant == 0 ? 0 : (variant * 7 + p * (variant + 1)) % 4;
            return g;
        }

        [Test]
        public void MuzzleAndSupportHandStayWhereTheyWere()
        {
            for (int i = 0; i < Before.Length; i++)
            {
                Hold h = Before[i];
                MeshBuilder b = new MeshBuilder(5);
                Vector3 muzzle, foregrip;
                LootGunModels.BuildGeometry(Gun(h.A, h.M, Rarity.Epic, 0), b, out muzzle, out foregrip);
                string who = h.A + " " + h.M;
                Assert.AreEqual(0f, muzzle.x, 1e-5f, who);
                Assert.AreEqual(h.MuzzleY, muzzle.y, 1e-4f, who + " muzzle height");
                Assert.AreEqual(h.MuzzleZ, muzzle.z, 1e-4f, who + " muzzle reach");
                Assert.AreEqual(0f, foregrip.x, 1e-5f, who);
                Assert.AreEqual(h.ForeY, foregrip.y, 1e-4f, who + " support hand height");
                Assert.AreEqual(h.ForeZ, foregrip.z, 1e-4f, who + " support hand reach");
            }
        }

        [Test]
        public void RarityNeverMovesAHoldPoint()
        {
            for (int a = 0; a < 8; a++)
                for (int m = 0; m < 6; m++)
                {
                    LootGunModels.Whole common = LootGunModels.BuildWholeData(Gun((LootArchetype)a, (LootMaker)m, Rarity.Common, 0));
                    LootGunModels.Whole mythic = LootGunModels.BuildWholeData(Gun((LootArchetype)a, (LootMaker)m, Rarity.Mythic, 0));
                    Assert.Less((common.Muzzle - mythic.Muzzle).magnitude, 1e-5f);
                    Assert.Less((common.Foregrip - mythic.Foregrip).magnitude, 1e-5f);
                }
        }

        [Test]
        public void EveryGunStaysInsideItsBudgetAndFacesOutward()
        {
            for (int a = 0; a < 8; a++)
                for (int m = 0; m < 6; m++)
                    for (int v = 0; v < 4; v++)
                    {
                        LootGun g = Gun((LootArchetype)a, (LootMaker)m, Rarity.Mythic, v);
                        LootGunModels.Whole w = LootGunModels.BuildWholeData(g);
                        string who = g.Archetype + " " + g.Maker + " variant " + v;
                        Assert.Less(w.Triangles.Length / 3, 4000, who);
                        Assert.AreEqual(w.Points.Length, w.Uv.Length, who);
                        int against = 0;
                        for (int i = 0; i + 2 < w.Triangles.Length; i += 3)
                        {
                            Vector3 p0 = w.Points[w.Triangles[i]], p1 = w.Points[w.Triangles[i + 1]], p2 = w.Points[w.Triangles[i + 2]];
                            Vector3 n = Vector3.Cross(p1 - p0, p2 - p0);
                            // The game draws one side only: the winding of a face must agree with the normal it was given.
                            if (n.magnitude > 1e-9f && Vector3.Dot(n, w.Normals[w.Triangles[i]]) < 0f) against++;
                        }
                        Assert.AreEqual(0, against, who + " has faces wound against their normals");
                    }
        }

        [Test]
        public void EveryCornerNamesASurfaceTheShaderKnows()
        {
            for (int m = 0; m < 6; m++)
            {
                LootGunModels.Whole w = LootGunModels.BuildWholeData(Gun(LootArchetype.AssaultRifle, (LootMaker)m, Rarity.Mythic, 0));
                bool loose = false;
                for (int i = 0; i < w.Uv.Length; i++)
                {
                    Vector4 uv = w.Uv[i];
                    Assert.IsTrue(uv.x >= 1f && uv.x <= 17f && Mathf.Abs(uv.x - Mathf.Round(uv.x)) < 1e-4f, (LootMaker)m + " surface " + uv.x);
                    Assert.IsTrue(uv.y >= 0f && uv.y <= 4f, "part");
                    Assert.IsTrue(uv.z >= 0f && uv.z < 1.01f, "phase");
                    if (uv.z > 0f) loose = true;
                }
                // A Mythic of any maker has splinters that float; the Veyra's wheel floats at every rarity.
                Assert.IsTrue(loose, (LootMaker)m + " Mythic has no loose pieces");
            }
            LootGunModels.Whole veyra = LootGunModels.BuildWholeData(Gun(LootArchetype.AssaultRifle, LootMaker.Veyra, Rarity.Common, 0));
            int floating = 0;
            for (int i = 0; i < veyra.Uv.Length; i++) if (veyra.Uv[i].z > 0f) floating++;
            Assert.Greater(floating, 40);
        }

        [Test]
        public void SurfacesFollowTheMakerUnlessAPieceAsks()
        {
            Assert.AreEqual(1, LootGunModels.SurfaceOf(LootMaker.Saltglass, 0, 0.5f));
            Assert.AreEqual(3, LootGunModels.SurfaceOf(LootMaker.Brassjaw, 1, 0.5f));
            Assert.AreEqual(12, LootGunModels.SurfaceOf(LootMaker.Veyra, 2, 0.5f));
            Assert.AreEqual(13, LootGunModels.SurfaceOf(LootMaker.Dunehold, 3, 0.5f));
            Assert.AreEqual(14, LootGunModels.SurfaceOf(LootMaker.Oddwire, 4, 0.5f));
            Assert.AreEqual(10, LootGunModels.SurfaceOf(LootMaker.Dunehold, 2, 10f));
        }
    }
}
