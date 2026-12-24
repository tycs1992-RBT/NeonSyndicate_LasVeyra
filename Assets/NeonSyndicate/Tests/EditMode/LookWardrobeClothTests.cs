using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The clothes of the townspeople: the dyes stay inside the range of the townspeople picture, the levels switch without
    /// flicker, and every baked outfit keeps its budget, its outline and the pieces that tell the trade in the thin clothes.
    /// </summary>
    public class LookWardrobeClothTests
    {
        private static readonly string[] Bodies = { "men", "women", "elder", "heavy" };

        [Test]
        public void EveryDyeLiesInTheRangeOfThePicture()
        {
            int count = 0;
            foreach (ClothDye dye in LookClothRules.AllDyes())
            {
                string why;
                Assert.IsTrue(LookClothRules.InRange(dye.Rgb, out why), dye.Name + " " + dye.Rgb + ": " + why);
                Assert.IsTrue(LookClothRules.InRange(LookClothRules.Dip(dye.Rgb, true), out why), dye.Name + " after the dip: " + why);
                Assert.IsTrue(LookClothRules.InRange(LookClothRules.Dip(dye.Rgb, false), out why), dye.Name + " as leather: " + why);
                count++;
            }
            Assert.Greater(count, 30);
        }

        [Test]
        public void TheRangeRefusesPinkWhiteAndLoudColours()
        {
            string why;
            Assert.IsFalse(LookClothRules.InRange(new Vector3(0.38f, 0.21f, 0.28f), out why), "the old pink scarf");
            Assert.IsFalse(LookClothRules.InRange(new Vector3(0.33f, 0.21f, 0.27f), out why), "the old pink tunic");
            Assert.IsFalse(LookClothRules.InRange(new Vector3(0.95f, 0.95f, 0.95f), out why), "white");
            Assert.IsFalse(LookClothRules.InRange(new Vector3(0.90f, 0.10f, 0.10f), out why), "signal red");
            Assert.IsFalse(LookClothRules.InRange(new Vector3(0.10f, 0.50f, 0.90f), out why), "bright blue");
            Assert.IsFalse(LookClothRules.InRange(new Vector3(0.20f, 0.80f, 0.30f), out why), "bright green");
            Assert.IsFalse(LookClothRules.InRange(new Vector3(0.95f, 0.55f, 0.75f), out why), "rose");
        }

        [Test]
        public void EveryPieceOfEveryOutfitGetsADyeFromTheTables()
        {
            string[] slots = { "cloth", "cloth2", "vest", "scarf", "linen", "denim", "coat", "leather", "leather2", "straw" };
            foreach (string outfit in LookClothRules.AllOutfits)
                foreach (string slot in slots)
                    for (int seed = 0; seed < 240; seed++)
                    {
                        Vector3 rgb;
                        string why;
                        Assert.IsTrue(LookClothRules.Dye(outfit, slot, seed, out rgb), outfit + " " + slot);
                        Assert.IsTrue(LookClothRules.InRange(rgb, out why), outfit + " " + slot + " seed " + seed + ": " + why);
                        Vector3 dipped = LookClothRules.Dip(rgb, true);
                        Assert.LessOrEqual(Mathf.Max(dipped.x, Mathf.Max(dipped.y, dipped.z)), 0.7401f, "no cloth turns white in the sun");
                    }
        }

        [Test]
        public void AShirtNeverComesOutWhiteAndAPinIsAStone()
        {
            Vector3 white = LookClothRules.Dip(new Vector3(1f, 1f, 1f), true);
            Assert.LessOrEqual(white.x, 0.7401f);
            Vector3 pin = LookClothRules.Pin(new Vector3(0.20f, 0.93f, 0.86f));
            Assert.Less(pin.y, 0.90f);
            Assert.Greater(pin.y, pin.x + 0.3f, "the pin keeps the family colour");
        }

        [Test]
        public void EveryClothKindIsWornBySomeone()
        {
            HashSet<ClothWeave> seen = new HashSet<ClothWeave>();
            string[] slots = { "cloth", "cloth2", "vest", "scarf", "linen", "denim", "coat", "straw" };
            foreach (string outfit in LookClothRules.AllOutfits) foreach (string slot in slots) seen.Add(LookClothRules.Weave(outfit, slot));
            foreach (ClothWeave weave in new[] { ClothWeave.Linen, ClothWeave.Wool, ClothWeave.Canvas, ClothWeave.Felt, ClothWeave.Silk, ClothWeave.Straw }) Assert.IsTrue(seen.Contains(weave), weave.ToString());
            Assert.AreEqual(ClothWeave.Plain, LookClothRules.Weave("worker", "leather"));
            Assert.Greater(LookClothRules.Smooth(ClothWeave.Silk), LookClothRules.Smooth(ClothWeave.Wool) + 0.3f);
            Assert.AreEqual(0f, LookClothRules.Patches("gown", "cloth"), "a lady's gown has no patches");
            Assert.Greater(LookClothRules.Patches("artisan", "denim"), 0.5f, "a smith's trousers are patched");
        }

        [Test]
        public void TheLevelsSwitchAtTwentyTwoAndFortyMetresWithoutFlicker()
        {
            Assert.AreEqual(0, LookClothRules.Level(0, 21.9f));
            Assert.AreEqual(1, LookClothRules.Level(0, 22.1f));
            Assert.AreEqual(1, LookClothRules.Level(1, 20.5f), "it stays thin until 20 m");
            Assert.AreEqual(0, LookClothRules.Level(1, 19.9f));
            Assert.AreEqual(2, LookClothRules.Level(1, 40.1f));
            Assert.AreEqual(2, LookClothRules.Level(2, 38f), "it stays far until 37 m");
            Assert.AreEqual(1, LookClothRules.Level(2, 36.9f));
            Assert.AreEqual(0, LookClothRules.Level(2, 5f));
            Assert.AreEqual(2, LookClothRules.Level(0, 60f));
            for (float away = 0f; away < 70f; away += 0.25f)
                for (int now = 0; now < 3; now++)
                {
                    int next = LookClothRules.Level(now, away);
                    Assert.AreEqual(next, LookClothRules.Level(next, away), "settled at " + away);
                }
        }

        [Test]
        public void EveryOutfitKeepsItsBudgetAtEveryLevel()
        {
            int files = 0;
            foreach (KeyValuePair<string, byte[]> pair in All())
            {
                LookWardrobeFile file = LookWardrobeFile.Read(pair.Value);
                Assert.AreEqual(3, file.Triangles.Length, pair.Key + " has near, thin and far clothes");
                Assert.LessOrEqual(file.Triangles[0], LookClothRules.NearTriangles, pair.Key + " near");
                Assert.LessOrEqual(file.Triangles[1], LookClothRules.ThinTriangles, pair.Key + " thin");
                Assert.LessOrEqual(file.Triangles[2], LookClothRules.FarTriangles, pair.Key + " far");
                Assert.Greater(file.Triangles[0], 6000, pair.Key + " is not starved close up");
                Assert.Less(pair.Value.Length, 1000000, pair.Key + " stays under one megabyte");
                Assert.LessOrEqual(file.Slots.Length, 10, pair.Key);
                files++;
            }
            Assert.AreEqual(20, files, "eight outfits for men, eight for women, two for the elder, two for the heavy");
        }

        [Test]
        public void TheThinClothesKeepEveryPieceThatTellsTheTrade()
        {
            foreach (KeyValuePair<string, byte[]> pair in All())
            {
                LookWardrobeFile file = LookWardrobeFile.Read(pair.Value);
                string outfit = pair.Key.Substring(pair.Key.IndexOf('_') + 1);
                Assert.Greater(file.Tells.Length, 0, pair.Key + " says what tells its trade");
                foreach (string tell in LookClothRules.Tells(outfit)) Assert.GreaterOrEqual(Array.IndexOf(file.Tells, tell), 0, pair.Key + " has its " + tell);
                for (int t = 0; t < file.Tells.Length; t++)
                {
                    Assert.Greater(file.Kept[t][0], 0, pair.Key + " " + file.Tells[t] + " near");
                    Assert.GreaterOrEqual(file.Kept[t][1], 12, pair.Key + " keeps its " + file.Tells[t] + " in the thin clothes");
                    Assert.GreaterOrEqual(file.Kept[t][2], 8, pair.Key + " keeps its " + file.Tells[t] + " far away");
                }
            }
        }

        [Test]
        public void TheOutlineAndTheSharesOfClothStayTheSameAcrossTheSwitch()
        {
            foreach (KeyValuePair<string, byte[]> pair in All())
            {
                LookWardrobeFile file = LookWardrobeFile.Read(pair.Value);
                Assert.AreEqual(3, file.Low.Length, pair.Key);
                for (int level = 1; level < 3; level++)
                {
                    float gap = level == 1 ? 0.06f : 0.10f;
                    for (int a = 0; a < 3; a++)
                    {
                        Assert.Less(Mathf.Abs(file.Low[level][a] - file.Low[0][a]), gap, pair.Key + " low side " + a + " level " + level);
                        Assert.Less(Mathf.Abs(file.High[level][a] - file.High[0][a]), gap, pair.Key + " high side " + a + " level " + level);
                    }
                }
                float[] near = Shares(file, pair.Value, 0);
                for (int level = 1; level < 3; level++)
                {
                    float[] other = Shares(file, pair.Value, level);
                    for (int s = 0; s < 10; s++) Assert.Less(Mathf.Abs(other[s] - near[s]), level == 1 ? 0.10f : 0.13f, pair.Key + " share of piece " + s + " at level " + level);
                }
            }
        }

        [Test]
        public void AlmostNoFaceLooksInward()
        {
            foreach (KeyValuePair<string, byte[]> pair in All())
            {
                LookWardrobeFile file = LookWardrobeFile.Read(pair.Value);
                for (int level = 0; level < file.Triangles.Length; level++)
                {
                    Vector3[] at, normal;
                    int[] slot, tri;
                    file.Level(pair.Value, level, out at, out normal, out slot, out tri);
                    float all = 0f, inward = 0f;
                    for (int i = 0; i < tri.Length; i += 3)
                    {
                        Assert.Less(tri[i], at.Length, pair.Key);
                        Vector3 face = Vector3.Cross(at[tri[i + 1]] - at[tri[i]], at[tri[i + 2]] - at[tri[i]]);
                        float area = face.magnitude * 0.5f;
                        all += area;
                        if (Vector3.Dot(face, normal[tri[i]] + normal[tri[i + 1]] + normal[tri[i + 2]]) < 0f) inward += area;
                    }
                    Assert.Greater(all, 0.5f, pair.Key + " level " + level + " has cloth");
                    Assert.Less(inward / all, 0.06f, pair.Key + " level " + level + ": faces that look inward, by area");
                }
            }
        }

        private static float[] Shares(LookWardrobeFile file, byte[] raw, int level)
        {
            Vector3[] at, normal;
            int[] slot, tri;
            file.Level(raw, level, out at, out normal, out slot, out tri);
            float[] share = new float[10];
            float all = 0f;
            for (int i = 0; i < tri.Length; i += 3)
            {
                float area = Vector3.Cross(at[tri[i + 1]] - at[tri[i]], at[tri[i + 2]] - at[tri[i]]).magnitude * 0.5f;
                share[slot[tri[i]]] += area;
                all += area;
            }
            for (int s = 0; s < 10; s++) share[s] /= Mathf.Max(all, 1e-6f);
            return share;
        }

        private static IEnumerable<KeyValuePair<string, byte[]>> All()
        {
            string folder = Find();
            Assert.IsNotNull(folder, "the folder Resources/Look/Kit/Cloth with the baked outfits");
            foreach (string body in Bodies)
                foreach (string outfit in LookClothRules.AllOutfits)
                {
                    string path = Path.Combine(folder, body + "_" + outfit + ".bytes");
                    if (File.Exists(path)) yield return new KeyValuePair<string, byte[]>(body + "_" + outfit, File.ReadAllBytes(path));
                }
        }

        private static string Find()
        {
            string[] roots = { TestContext.CurrentContext.TestDirectory, Path.GetDirectoryName(typeof(LookWardrobeClothTests).Assembly.Location), Directory.GetCurrentDirectory() };
            foreach (string root in roots)
                for (DirectoryInfo d = string.IsNullOrEmpty(root) ? null : new DirectoryInfo(root); d != null; d = d.Parent)
                {
                    string path = Path.Combine(d.FullName, "Assets/NeonSyndicate/Resources/Look/Kit/Cloth");
                    if (Directory.Exists(path)) return path;
                }
            return null;
        }
    }
}
