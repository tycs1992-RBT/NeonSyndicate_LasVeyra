using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The children of the town and Luma: every child of the game finds one of the four looks, only the name Luma finds Luma, the files are
    /// sound and small enough, the clothes close in the whole body, only head, neck and hands are skin, the proportions are those of a
    /// child, and everything sits on the rig.
    /// </summary>
    public sealed class LookKidsTests
    {
        private sealed class Level
        {
            public Vector3[] Points;
            public Vector3[] Normals;
            public byte[] Bones, Weights;
            public int[] Cloth, Skin, Hair;
        }

        private sealed class Child
        {
            public float Rig;
            public KidCover Cover;
            public Vector3[] Joints;
            public string[] Slots;
            public Level[] Levels;
        }

        private static readonly Dictionary<string, Child> Loaded = new Dictionary<string, Child>();

        [Test]
        public void EveryChildOfTheTownFindsALookOfItsSexAndSize()
        {
            HashSet<string> seen = new HashSet<string>();
            for (int i = 0; i < 400; i++)
            {
                Appearance a = Appearance.Child(new System.Random(i));
                KidLook look = LookKidsRules.For(a.Female, a.Height);
                Assert.IsNotNull(look, "child " + i);
                Assert.AreEqual(a.Female, look.Girl, "child " + i);
                Assert.AreEqual(a.Height >= LookKidsRules.OlderFrom, look.Years > 8, "child " + i);
                Assert.That(LookKidsRules.Fit(look, a.Height), Is.InRange(0.93f, 1.07f), "child " + i + " is never stretched far");
                seen.Add(look.Name);
            }
            Assert.AreEqual(LookKidsRules.Looks.Length, seen.Count, "all of them are met in the streets");
        }

        [Test]
        public void ChildrenOfOneAgeAreNotTwins()
        {
            Dictionary<string, int> young = new Dictionary<string, int>();
            int boys = 0;
            for (int i = 0; i < 1200; i++)
            {
                Appearance a = Appearance.Child(new System.Random(i));
                int seed = LookKidsRules.Seed(a.Shirt, a.ShirtRow, a.Pants, a.Hair, a.Skin);
                KidLook look = LookKidsRules.For(a.Female, a.Height, seed);
                Assert.AreEqual(a.Female, look.Girl, "child " + i);
                Assert.AreNotSame(LookKidsRules.Luma, look, "child " + i);
                Assert.AreSame(look, LookKidsRules.For(a.Female, a.Height, seed), "child " + i + " always looks the same");
                Assert.That(LookKidsRules.Fit(look, a.Height), Is.InRange(0.82f, 1.22f), "child " + i + " is drawn to its own size");
                if (a.Female || a.Height >= LookKidsRules.OlderFrom) continue;
                boys++;
                int n;
                young.TryGetValue(look.Name, out n);
                young[look.Name] = n + 1;
            }
            Assert.AreEqual(2, young.Count, "small boys wear both looks");
            foreach (KeyValuePair<string, int> p in young) Assert.Greater(p.Value, boys / 5, p.Key);
        }

        [Test]
        public void TheLooksAreTwoGirlsAndTwoBoysOfTwoAgesInsideTheHeightsOfAChild()
        {
            int girls = 0, older = 0;
            foreach (KidLook look in LookKidsRules.Looks)
            {
                if (look.Girl) girls++;
                if (look.Years > 8) older++;
                Assert.That(look.Rig, Is.InRange(LiveCrowdRules.MinChildHeight, LiveCrowdRules.MaxChildHeight), look.Name);
                Assert.AreSame(look, LookKidsRules.For(look.Girl, look.Rig), look.Name + " is found by its own size");
            }
            Assert.AreEqual(2, girls);
            Assert.AreEqual(2, older);
        }

        [Test]
        public void OnlyThePersonNamedLumaIsLuma()
        {
            Assert.AreSame(LookKidsRules.Luma, LookKidsRules.Named("Luma"));
            foreach (string name in new[] { null, "", " ", "luma", "LUMA", "Luma ", "Lumara", "Malik", "Dante", "Child", "Resident" })
                Assert.IsNull(LookKidsRules.Named(name), "'" + name + "' is somebody else");
            foreach (KidLook look in LookKidsRules.Looks)
            {
                Assert.AreNotSame(LookKidsRules.Luma, look);
                Assert.IsNull(look.Person, look.Name + " is no particular person");
                Assert.IsNull(LookKidsRules.Named(look.Name), look.Name + " is a file, not a person");
            }
            for (float height = 0.4f; height < 1.2f; height += 0.01f)
            {
                Assert.AreNotSame(LookKidsRules.Luma, LookKidsRules.For(true, height), "a girl of " + height);
                Assert.AreNotSame(LookKidsRules.Luma, LookKidsRules.For(false, height), "a boy of " + height);
            }
            for (int i = 0; i < 200; i++)
            {
                Appearance a = Appearance.Child(new System.Random(i));
                Assert.AreNotSame(LookKidsRules.Luma, LookKidsRules.For(a.Female, a.Height), "child " + i);
            }
        }

        [Test]
        public void LumaIsTheSameInEveryScene()
        {
            KidLook luma = LookKidsRules.Luma;
            Appearance a = Appearance.Luma();
            Assert.AreEqual(luma.Rig, a.Height, 0.001f, "sewn for her own size");
            Assert.AreEqual(luma.Girl, a.Female);
            Assert.AreEqual(HumanoidCreature.None, a.Creature);
            Assert.LessOrEqual(a.Height, LookKidsRules.NamedUpTo, "small enough to be asked for her name");
            Assert.AreEqual(1f, LookKidsRules.Fit(luma, a.Height), 0.001f);
            Child c = Load(luma.Name);
            CollectionAssert.DoesNotContain(c.Slots, "metal", "nothing of metal on her");
            CollectionAssert.IsSubsetOf(new[] { "coat", "cloth", "scarf", "denim", "leather", "crystal" }, c.Slots);
            foreach (string slot in c.Slots)
                for (int set = 1; set < LookKidsRules.Sets; set++)
                    Assert.AreEqual(LookKidsRules.Dye(luma, slot, 0), LookKidsRules.Dye(luma, slot, set), slot + ": one dress for her, in every scene");
        }

        [Test]
        public void EveryFileIsSoundAndKeepsToItsBudget()
        {
            foreach (KidLook look in LookKidsRules.Everyone)
            {
                Child c = Load(look.Name);
                Assert.AreEqual(look.Rig, c.Rig, 0.001f, look.Name);
                Assert.AreEqual(2, c.Levels.Length, look.Name + ": one for near, one for far");
                Assert.LessOrEqual(c.Levels[0].Points.Length, LookKidsRules.NearPoints, look.Name + " near");
                Assert.LessOrEqual(c.Levels[1].Points.Length, LookKidsRules.FarPoints, look.Name + " far");
                foreach (Level l in c.Levels)
                {
                    Assert.Greater(l.Cloth.Length, 300, look.Name + " wears something");
                    Assert.Greater(l.Skin.Length, 300, look.Name + " has a face");
                    Assert.Greater(l.Hair.Length, 60, look.Name + " has hair");
                    foreach (int[] part in new[] { l.Cloth, l.Skin, l.Hair })
                    {
                        Assert.AreEqual(0, part.Length % 3, look.Name);
                        foreach (int i in part) Assert.Less(i, l.Points.Length, look.Name);
                    }
                    for (int i = 0; i < l.Points.Length; i++)
                    {
                        Vector3 p = l.Points[i];
                        Assert.IsFalse(float.IsNaN(p.x + p.y + p.z) || p.magnitude > 2f || p.y < -0.02f, look.Name + " point " + i + " " + p);
                        Assert.AreEqual(1f, l.Normals[i].magnitude, 0.03f, look.Name + " normal " + i);
                        int sum = 0;
                        for (int k = 0; k < 4; k++)
                        {
                            Assert.Less(l.Bones[i * 4 + k], RigLayout.BodyBoneCount, look.Name + " bone of point " + i);
                            sum += l.Weights[i * 4 + k];
                        }
                        Assert.AreEqual(255, sum, look.Name + " weights of point " + i);
                    }
                }
            }
        }

        [Test]
        public void TheClothesCloseInTheWholeBody()
        {
            foreach (KidLook look in LookKidsRules.Everyone)
            {
                Child c = Load(look.Name);
                Assert.AreEqual(KidCover.All, c.Cover, look.Name + ": the flags in the file");
                for (int i = 0; i < c.Levels.Length; i++)
                    Assert.AreEqual(KidCover.All, LookKidsRules.Covered(c.Levels[i].Points, c.Levels[i].Cloth, c.Joints, LookKidsRules.Closed), look.Name + " level " + i + ": looked at again here");
            }
        }

        [Test]
        public void TheCheckForOpenClothesFindsAnOpenPlace()
        {
            Child c = Load("wren");
            Level l = c.Levels[0];
            List<int> open = new List<int>();
            // Without everything below the knees the shins and feet are open, and nothing else is.
            float knee = c.Joints[RigLayout.ShinL].y;
            for (int i = 0; i < l.Cloth.Length; i += 3)
                if (l.Points[l.Cloth[i]].y > knee) { open.Add(l.Cloth[i]); open.Add(l.Cloth[i + 1]); open.Add(l.Cloth[i + 2]); }
            KidCover left = LookKidsRules.Covered(l.Points, open.ToArray(), c.Joints, LookKidsRules.Closed);
            Assert.AreEqual(KidCover.None, left & (KidCover.Shins | KidCover.Feet));
            Assert.AreEqual(KidCover.Chest | KidCover.Belly | KidCover.UpperArms | KidCover.LowerArms, left & (KidCover.Chest | KidCover.Belly | KidCover.UpperArms | KidCover.LowerArms));
            Assert.AreEqual(KidCover.None, LookKidsRules.Covered(l.Points, new int[0], c.Joints, LookKidsRules.Closed));
        }

        [Test]
        public void OnlyHeadNeckAndHandsAreSkin()
        {
            foreach (KidLook look in LookKidsRules.Everyone)
            {
                Child c = Load(look.Name);
                float neck = c.Joints[RigLayout.Neck].y - 0.125f * look.Rig; // down to the pit of the throat, in the open collar
                foreach (Level l in c.Levels)
                    foreach (int i in l.Skin)
                    {
                        Vector3 p = l.Points[i];
                        Vector3 wrist = c.Joints[p.x < 0f ? RigLayout.HandL : RigLayout.HandR];
                        bool hand = (p - wrist).magnitude < 0.23f * look.Rig && p.y < wrist.y + 0.08f; // a stump of the wrist hides in the sleeve
                        Assert.IsTrue(p.y > neck || hand, look.Name + " has skin at " + p);
                    }
            }
        }

        [Test]
        public void TheProportionsAreThoseOfAChild()
        {
            foreach (KidLook look in LookKidsRules.Everyone)
            {
                Child c = Load(look.Name);
                float crown = 0f, low = 9f;
                foreach (int i in c.Levels[0].Hair) crown = Mathf.Max(crown, c.Levels[0].Points[i].y);
                foreach (int i in c.Levels[0].Cloth) low = Mathf.Min(low, c.Levels[0].Points[i].y);
                Assert.That(crown, Is.InRange(1.15f, 1.55f), look.Name + " is as tall as a child");
                Assert.AreEqual(0f, low, 0.02f, look.Name + " stands on the ground");
                float heads = LookKidsRules.Heads(look, crown);
                Assert.That(heads, look.Years > 8 ? Is.InRange(5.6f, 6.9f) : Is.InRange(5.0f, 6.3f), look.Name + ": a child has a big head for its height (a grown-up is 7.5 heads tall)");
            }
        }

        [Test]
        public void TheClothesWereSewnOnTheBonesOfTheGame()
        {
            foreach (KidLook look in LookKidsRules.Everyone)
            {
                Child c = Load(look.Name);
                Appearance a = look == LookKidsRules.Luma ? Appearance.Luma() : Appearance.Child(new System.Random(1));
                a.Female = look.Girl;
                a.Height = look.Rig;
                if (look != LookKidsRules.Luma) a.Bulk = 0.875f;
                RigLayout rig = RigLayout.From(a);
                for (int bone = 0; bone < RigLayout.BodyBoneCount; bone++)
                {
                    int root = bone >= RigLayout.UpperArmL && bone <= RigLayout.HandL ? RigLayout.UpperArmL : bone >= RigLayout.UpperArmR && bone <= RigLayout.HandR ? RigLayout.UpperArmR : bone;
                    // The arms were spread while sewing: turned back at the shoulder they hang straight down, as they do on the rig.
                    Vector3 at = c.Joints[root] + Turned(c.Joints[bone] - c.Joints[root], -LookKidsRules.Turn(bone));
                    Assert.Less((at - rig.World[bone]).magnitude, 0.004f, look.Name + " " + RigLayout.Names[bone]);
                }
                Vector3 hand = Vector3.zero;
                int count = 0;
                Level l = c.Levels[0];
                foreach (int i in l.Skin)
                    if (l.Bones[i * 4] == RigLayout.HandL) { hand += Turned(l.Points[i] - c.Joints[RigLayout.HandL], -LookKidsRules.Turn(RigLayout.HandL)); count++; }
                hand /= Mathf.Max(1, count);
                Assert.Greater(count, 60, look.Name + " has a left hand");
                Assert.Less(hand.y, -0.03f, look.Name + ": the hand hangs below the wrist");
                Assert.Less(Mathf.Abs(hand.x), 0.02f, look.Name + ": and straight below it");
            }
        }

        [Test]
        public void EveryKindOfClothHasAQuietDyeInEverySet()
        {
            foreach (KidLook look in LookKidsRules.Everyone)
                foreach (string slot in Load(look.Name).Slots)
                {
                    Assert.IsTrue(LookKidsRules.Knows(slot), look.Name + " wears " + slot);
                    for (int set = 0; set < LookKidsRules.Sets; set++)
                    {
                        Vector3 d = LookKidsRules.Dye(look, slot, set);
                        float high = Mathf.Max(d.x, Mathf.Max(d.y, d.z)), least = Mathf.Min(d.x, Mathf.Min(d.y, d.z));
                        Assert.That(least, Is.InRange(0.1f, 1f), look.Name + " " + slot);
                        bool fathers = look == LookKidsRules.Luma && slot == "scarf"; // the stronger blue of Malik's own neck cloth
                        if (slot != "crystal" && !fathers) Assert.Less(1f - least / high, 0.62f, look.Name + " " + slot + " set " + set + ": plant dyes, never a loud colour");
                    }
                }
        }

        [Test]
        public void ChildrenWithOneLookWearDifferentDyes()
        {
            int[] sets = new int[LookKidsRules.Sets], shades = new int[LookKidsRules.Shades];
            for (int i = 0; i < 600; i++)
            {
                Appearance a = Appearance.Child(new System.Random(i));
                int seed = LookKidsRules.Seed(a.Shirt, a.ShirtRow, a.Pants, a.Hair, a.Skin);
                sets[LookKidsRules.SetOf(seed)]++;
                shades[LookKidsRules.ShadeOf(seed)]++;
            }
            foreach (int n in sets) Assert.Greater(n, 90);
            foreach (int n in shades) Assert.Greater(n, 90);
        }

        [Test]
        public void TheLightVersionNeverFlickers()
        {
            Assert.AreEqual(0, LookKidsRules.Level(0, LookKidsRules.Far - 0.1f));
            Assert.AreEqual(1, LookKidsRules.Level(0, LookKidsRules.Far + 0.1f));
            Assert.AreEqual(1, LookKidsRules.Level(1, LookKidsRules.Near + 0.1f));
            Assert.AreEqual(0, LookKidsRules.Level(1, LookKidsRules.Near - 0.1f));
            Assert.Greater(LookKidsRules.Far, LookKidsRules.Near + 1f);
        }

        // ---------------------------------------------------------------- reading

        /// <summary>Turns a vector round the axis that points forward.</summary>
        private static Vector3 Turned(Vector3 v, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            return new Vector3(v.x * c - v.y * s, v.x * s + v.y * c, v.z);
        }

        private static Child Load(string name)
        {
            Child c;
            if (Loaded.TryGetValue(name, out c)) return c;
            string path = Find("kids_" + name + ".bytes");
            if (path == null) Assert.Ignore("no project folder next to the tests");
            using (BinaryReader r = new BinaryReader(File.OpenRead(path)))
            {
                Assert.AreEqual("LKK1", Encoding.ASCII.GetString(r.ReadBytes(4)), name);
                c = new Child { Rig = r.ReadSingle() };
                for (int i = 0; i < 6; i++) Assert.That(r.ReadSingle(), Is.InRange(0f, 1.5f), name + " colour of skin and hair");
                c.Cover = (KidCover)r.ReadInt32();
                c.Joints = new Vector3[RigLayout.BodyBoneCount];
                for (int i = 0; i < c.Joints.Length; i++) c.Joints[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                c.Slots = new string[r.ReadInt32()];
                Assert.That(c.Slots.Length, Is.InRange(1, 10), name + ": the shader knows ten kinds of cloth");
                for (int i = 0; i < c.Slots.Length; i++) c.Slots[i] = Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
                c.Levels = new Level[r.ReadInt32()];
                for (int i = 0; i < c.Levels.Length; i++) c.Levels[i] = ReadLevel(r);
                Assert.AreEqual(r.BaseStream.Length, r.BaseStream.Position, name + " ends where it should");
            }
            Loaded[name] = c;
            return c;
        }

        private static Level ReadLevel(BinaryReader r)
        {
            int n = r.ReadInt32();
            Assert.That(n, Is.InRange(3, 65535));
            int cloth = r.ReadInt32(), skin = r.ReadInt32(), hair = r.ReadInt32();
            Level l = new Level { Points = new Vector3[n], Normals = new Vector3[n], Bones = new byte[n * 4], Weights = new byte[n * 4] };
            for (int i = 0; i < n; i++)
            {
                l.Points[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                l.Normals[i] = new Vector3(r.ReadSByte() / 127f, r.ReadSByte() / 127f, r.ReadSByte() / 127f);
                r.ReadBytes(1 + 4 + 8 + 4);
                r.Read(l.Bones, i * 4, 4);
                r.Read(l.Weights, i * 4, 4);
            }
            l.Cloth = Corners(r, cloth);
            l.Skin = Corners(r, skin);
            l.Hair = Corners(r, hair);
            return l;
        }

        private static int[] Corners(BinaryReader r, int count)
        {
            int[] f = new int[count];
            for (int i = 0; i < count; i++) f[i] = r.ReadUInt16();
            return f;
        }

        private static string Find(string file)
        {
            string[] roots = { TestContext.CurrentContext.TestDirectory, Path.GetDirectoryName(typeof(LookKidsTests).Assembly.Location), Directory.GetCurrentDirectory() };
            foreach (string root in roots)
                for (DirectoryInfo d = string.IsNullOrEmpty(root) ? null : new DirectoryInfo(root); d != null; d = d.Parent)
                {
                    string path = Path.Combine(d.FullName, "Assets/NeonSyndicate/Resources/Look/Kids/" + file);
                    if (File.Exists(path)) return path;
                }
            return null;
        }
    }
}
