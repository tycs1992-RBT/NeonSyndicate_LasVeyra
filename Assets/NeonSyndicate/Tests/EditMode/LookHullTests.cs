using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The seven skiff hulls: every file is readable, keeps to the old box and to its triangle budget, has its lantern
    /// claws and ember cradle where the game puts the crystals, keeps its fins low and its door on the old hinge.
    /// </summary>
    public class LookHullTests
    {
        private static readonly BodyStyle[] Styles = { BodyStyle.Sedan, BodyStyle.Hatch, BodyStyle.Coupe, BodyStyle.Wedge, BodyStyle.SUV, BodyStyle.Pickup, BodyStyle.Van };

        /// <summary>One level of a part, read the way LookGear reads it.</summary>
        private sealed class Level
        {
            public Vector3[] Points;
            public Vector3[] Normals;
            public byte[] Alpha;
            public string[] Slots;
            public int[] Faces;
        }

        private static readonly Dictionary<string, Level[]> Read = new Dictionary<string, Level[]>();

        [Test]
        public void SevenStylesAreSkiffsAndNothingElseIs()
        {
            int n = 0;
            foreach (BodyStyle s in System.Enum.GetValues(typeof(BodyStyle)))
            {
                bool want = System.Array.IndexOf(Styles, s) >= 0;
                Assert.AreEqual(want, LookHullRules.Has(s), s.ToString());
                if (!want) continue;
                n++;
                Vector3 box = LookHullRules.Box(s), lamp = LookHullRules.Lantern(s), ember = LookHullRules.Ember(s);
                Assert.Greater(box.x * box.y * box.z, 5f, s.ToString());
                Assert.Less(lamp.x, 0.60f, s + ": the lanterns stand close together at the stem");
                Assert.AreEqual(0f, lamp.x, 0.001f, s + ": one lantern on the foredeck, not a pair of lamps");
                Assert.Greater(lamp.z, box.z * 0.5f - 0.30f, s + ": lanterns at the stem");
                Assert.Less(lamp.z, box.z * 0.5f + LookHullRules.TipSlack, s.ToString());
                Assert.Less(ember.z, -box.z * 0.5f + 0.02f, s + ": ember at the stern");
                Assert.Greater(ember.z, -box.z * 0.5f - LookHullRules.TipSlack, s.ToString());
                Assert.Less(ember.x, box.x * 0.25f, s + ": one crystal in the middle, not two lamps at the corners");
                Assert.Greater(lamp.y, LookHullRules.Clearance(s) + 0.2f, s.ToString());
                Assert.Less(lamp.y + LookHullRules.LanternHeight * 0.5f, box.y + LookHullRules.BoxSlack, s.ToString());
                Assert.AreEqual("car_" + s.ToString().ToLowerInvariant(), LookHullRules.Part(s));
            }
            Assert.AreEqual(7, n);
            Assert.Greater(LookHullRules.MiddleBelow, LookHullRules.FarBelow);
            Assert.Greater(LookHullRules.FarBelow, LookHullRules.GoneBelow);
            Assert.AreEqual(LookHullRules.NearTriangles, LookHullRules.Budget(0));
            Assert.AreEqual(LookHullRules.FarTriangles, LookHullRules.Budget(2));
            Assert.AreEqual(7, LookCarPartsRules.RowStyles.Length);
        }

        [Test]
        public void EveryHullIsReadableKeepsItsBudgetAndStaysUnderOneMegabyte()
        {
            string kit = Kit();
            foreach (BodyStyle s in Styles)
            {
                string name = LookHullRules.Part(s);
                Level[] hull = Load(kit, name), door = Load(kit, name + "_door");
                Assert.AreEqual(3, hull.Length, name + " has three levels");
                Assert.AreEqual(2, door.Length, name + " door has two levels");
                Assert.Less(new FileInfo(Path.Combine(kit, name + ".bytes")).Length, 1000000L, name);
                for (int level = 0; level < 3; level++)
                {
                    int triangles = hull[level].Faces.Length / 3 + (level < 2 ? 2 * (door[level].Faces.Length / 3) : 0);
                    Assert.LessOrEqual(triangles, LookHullRules.Budget(level), name + " level " + level);
                    Assert.Greater(triangles, level == 0 ? 3000 : level == 1 ? 500 : 120, name + " level " + level + " is not empty");
                }
                foreach (Level l in new[] { hull[0], hull[1], hull[2], door[0], door[1] })
                {
                    for (int i = 0; i < l.Points.Length; i++)
                    {
                        Assert.IsFalse(Broken(l.Points[i]), name + " point " + i);
                        Assert.AreEqual(1f, l.Normals[i].magnitude, 0.03f, name + " normal " + i);
                        Assert.GreaterOrEqual(l.Alpha[i], (byte)191, name + ": no crystal alpha under 0.75");
                    }
                    foreach (int f in l.Faces) Assert.IsTrue(f >= 0 && f < l.Points.Length, name + " corner");
                    foreach (string slot in l.Slots)
                        Assert.IsTrue(slot == "paint" || slot == "glass" || slot == "chrome" || slot == "dark" || slot == "leather" || slot == "glow", name + " slot " + slot + " has no material on a car");
                }
                Assert.Contains("glow", hull[0].Slots, name + " has its keel crystal");
                Assert.Contains("glass", hull[0].Slots, name);
                Assert.Contains("chrome", hull[0].Slots, name + " has its brass");
            }
        }

        [Test]
        public void HullsFillTheOldBoxAndOnlyThinTipsStandOut()
        {
            string kit = Kit();
            foreach (BodyStyle s in Styles)
            {
                Vector3 box = LookHullRules.Box(s);
                float c = LookHullRules.Clearance(s);
                Level[] hull = Load(kit, LookHullRules.Part(s));
                for (int level = 0; level < 3; level++)
                {
                    Vector3 lo = Vector3.one * 99f, hi = Vector3.one * -99f;
                    float fin = 0f;
                    foreach (Vector3 p in hull[level].Points)
                    {
                        lo = Vector3.Min(lo, p);
                        hi = Vector3.Max(hi, p);
                        if (p.z < LookHullRules.CabinBack(s) - 0.06f) fin = Mathf.Max(fin, p.y);
                    }
                    string what = s + " level " + level;
                    Assert.Less(hi.x, box.x * 0.5f + LookHullRules.BoxSlack, what + " right");
                    Assert.Greater(hi.x, box.x * 0.5f - LookHullRules.BoxSlack, what + " is not too narrow");
                    Assert.AreEqual(-hi.x, lo.x, 0.01f, what + " is mirrored");
                    Assert.Less(hi.y, box.y + LookHullRules.BoxSlack + 0.01f, what + " top");
                    Assert.Greater(hi.y, box.y - LookHullRules.BoxSlack, what + " is not too low");
                    Assert.Greater(lo.y, c - 0.09f, what + " keeps off the road");
                    Assert.Less(hi.z, box.z * 0.5f + LookHullRules.TipSlack + 0.005f, what + " stem tip");
                    Assert.Greater(lo.z, -box.z * 0.5f - LookHullRules.TipSlack - 0.005f, what + " stern tip");
                    Assert.Greater(hi.z, box.z * 0.5f - LookHullRules.BoxSlack, what + " is not too short ahead");
                    Assert.Less(lo.z, -box.z * 0.5f + LookHullRules.BoxSlack, what + " is not too short behind");
                    if (LookHullRules.OldDeck(s) < box.y - 0.01f)
                        Assert.Less(fin, LookHullRules.OldDeck(s) + LookHullRules.FinRise + 0.005f, what + " fins");
                }
            }
        }

        [Test]
        public void LanternClawsAndEmberCradleAreWhereTheGamePutsTheCrystals()
        {
            string kit = Kit();
            foreach (BodyStyle s in Styles)
            {
                Level near = Load(kit, LookHullRules.Part(s))[0];
                Vector3 lamp = LookHullRules.Lantern(s), ember = LookHullRules.Ember(s);
                for (int side = -1; side <= 1; side += 2)
                {
                    // The cup of the claws lies under the crystal, the caps of the cradle at both ends of the ember.
                    Vector3 foot = new Vector3(side * lamp.x, lamp.y - LookHullRules.LanternHeight * 0.5f, lamp.z);
                    Assert.Less(Nearest(near, foot), 0.09f, s + " lantern claws");
                    Assert.Less(Nearest(near, new Vector3(side * ember.x, ember.y, ember.z)), 0.09f, s + " ember cradle");
                }
            }
        }

        [Test]
        public void DoorsKeepTheOldHingeAndCut()
        {
            string kit = Kit();
            float[] front = { 0.70f, 0.46f, 0.56f, 0.76f, 0.50f, 0.80f, 0.78f }, back = { -0.42f, -0.70f, -0.62f, -0.42f, -0.74f, -0.22f, -0.42f };
            for (int i = 0; i < Styles.Length; i++)
            {
                Vector3 box = LookHullRules.Box(Styles[i]);
                foreach (Level l in Load(kit, LookHullRules.Part(Styles[i]) + "_door"))
                {
                    Vector3 lo = Vector3.one * 99f, hi = Vector3.one * -99f;
                    foreach (Vector3 p in l.Points) { lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); }
                    string what = Styles[i] + " door";
                    Assert.Greater(lo.x, 0.3f, what + " is the right hand door");
                    Assert.Less(hi.x, box.x * 0.5f + LookHullRules.BoxSlack, what);
                    Assert.Less(hi.z, front[i] + 0.03f, what + " ends at its hinge");
                    Assert.Greater(lo.z, back[i] - 0.03f, what + " keeps the old cut");
                    Assert.Greater(hi.z - lo.z, 0.9f, what + " is wide enough to step through");
                    Assert.Less(hi.y, box.y + 0.02f, what);
                }
            }
        }

        // ------------------------------------------------------------------ helpers

        private static bool Broken(Vector3 v) { return float.IsNaN(v.x + v.y + v.z) || float.IsInfinity(v.x + v.y + v.z) || v.magnitude > 20f; }

        private static float Nearest(Level l, Vector3 at)
        {
            float best = 99f;
            foreach (Vector3 p in l.Points) best = Mathf.Min(best, (p - at).magnitude);
            return best;
        }

        private static Level[] Load(string kit, string name)
        {
            Level[] levels;
            if (Read.TryGetValue(name, out levels)) return levels;
            string path = Path.Combine(kit, name + ".bytes");
            Assert.IsTrue(File.Exists(path), path);
            byte[] b = File.ReadAllBytes(path);
            Assert.AreEqual("LKM1", Encoding.ASCII.GetString(b, 0, 4), name);
            int at = 8;
            levels = new Level[System.BitConverter.ToInt32(b, 4)];
            for (int i = 0; i < levels.Length; i++)
            {
                Level l = levels[i] = new Level();
                int n = System.BitConverter.ToInt32(b, at), slots = System.BitConverter.ToInt32(b, at + 4), total = 0;
                at += 8;
                l.Slots = new string[slots];
                for (int s = 0; s < slots; s++)
                {
                    int length = System.BitConverter.ToInt32(b, at);
                    l.Slots[s] = Encoding.ASCII.GetString(b, at + 4, length);
                    at += 4 + length;
                    total += System.BitConverter.ToInt32(b, at + 4);
                    at += 8;
                }
                l.Points = new Vector3[n];
                l.Normals = new Vector3[n];
                l.Alpha = new byte[n];
                for (int v = 0; v < n; v++, at += 24)
                {
                    l.Points[v] = new Vector3(System.BitConverter.ToSingle(b, at), System.BitConverter.ToSingle(b, at + 4), System.BitConverter.ToSingle(b, at + 8));
                    l.Normals[v] = new Vector3((sbyte)b[at + 12] / 127f, (sbyte)b[at + 13] / 127f, (sbyte)b[at + 14] / 127f);
                    l.Alpha[v] = b[at + 19];
                }
                l.Faces = new int[total];
                for (int f = 0; f < total; f++, at += 4) l.Faces[f] = (int)System.BitConverter.ToUInt32(b, at);
            }
            Assert.AreEqual(b.Length, at, name + " ends where it should");
            Read[name] = levels;
            return levels;
        }

        /// <summary>The folder with the hull parts: the stage they were made in, or the project.</summary>
        private static string Kit()
        {
            string[] roots = { TestContext.CurrentContext.TestDirectory, Path.GetDirectoryName(typeof(LookHullTests).Assembly.Location), Directory.GetCurrentDirectory() };
            foreach (string root in roots)
            {
                for (DirectoryInfo d = string.IsNullOrEmpty(root) ? null : new DirectoryInfo(root); d != null; d = d.Parent)
                {
                    string kit = Path.Combine(d.FullName, "Assets", "NeonSyndicate", "Resources", "Look", "Kit");
                    if (File.Exists(Path.Combine(kit, "car_sedan.bytes"))) return kit;
                }
            }
            Assert.Ignore("no project folder next to the tests");
            return null;
        }
    }
}
