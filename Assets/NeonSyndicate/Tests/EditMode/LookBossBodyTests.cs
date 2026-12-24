using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The made bodies of five bosses: every piece has its file, the files are sound and small enough, a piece stays within the old shape and
    /// a small margin (the colliders do not change), every weak point can shine, and only the two bosses wear the bodies of the two kingdoms.
    /// </summary>
    public sealed class LookBossBodyTests
    {
        private sealed class Level
        {
            public Vector3[] Points, Normals;
            public readonly Dictionary<string, int[]> Faces = new Dictionary<string, int[]>();
        }

        private static readonly Dictionary<string, Level[]> Loaded = new Dictionary<string, Level[]>();
        private static readonly string[] Machines = { LookBossBodyRules.Valve, LookBossBodyRules.Vault, LookBossBodyRules.King };
        private static readonly string[] Walkers = { LookBossBodyRules.Castellan, LookBossBodyRules.Sovereign };
        private static readonly HashSet<string> Known = new HashSet<string> { "iron", "brass", "gild", "stone", "root", "moss", "glass", "crystal", "coals", "core", "gem", "heart" };

        private static string Where(string file)
        {
            foreach (string root in new[] { "", "Builds/LookTools/stage/bossbody/" })
                if (File.Exists(root + "Assets/NeonSyndicate/Resources/Look/" + file)) return root + "Assets/NeonSyndicate/Resources/Look/" + file;
            Assert.Fail("missing: " + file);
            return null;
        }

        private static Level[] Load(string name)
        {
            Level[] all;
            if (Loaded.TryGetValue(name, out all)) return all;
            byte[] d = File.ReadAllBytes(Where("Kit/" + name + ".bytes"));
            Assert.AreEqual("LKM1", Encoding.ASCII.GetString(d, 0, 4), name);
            all = new Level[BitConverter.ToInt32(d, 4)];
            int at = 8;
            for (int l = 0; l < all.Length; l++)
            {
                Level v = all[l] = new Level();
                int n = BitConverter.ToInt32(d, at), slots = BitConverter.ToInt32(d, at + 4), total = 0;
                at += 8;
                string[] names = new string[slots];
                int[] first = new int[slots], count = new int[slots];
                for (int s = 0; s < slots; s++)
                {
                    int length = BitConverter.ToInt32(d, at);
                    names[s] = Encoding.ASCII.GetString(d, at + 4, length);
                    first[s] = BitConverter.ToInt32(d, at + 4 + length);
                    count[s] = BitConverter.ToInt32(d, at + 8 + length);
                    at += 12 + length;
                    total += count[s];
                }
                v.Points = new Vector3[n];
                v.Normals = new Vector3[n];
                for (int i = 0; i < n; i++, at += 24)
                {
                    v.Points[i] = new Vector3(BitConverter.ToSingle(d, at), BitConverter.ToSingle(d, at + 4), BitConverter.ToSingle(d, at + 8));
                    v.Normals[i] = new Vector3((sbyte)d[at + 12], (sbyte)d[at + 13], (sbyte)d[at + 14]) / 127f;
                }
                for (int s = 0; s < slots; s++)
                {
                    int[] f = new int[count[s]];
                    for (int i = 0; i < f.Length; i++) f[i] = BitConverter.ToInt32(d, at + (first[s] + i) * 4);
                    v.Faces[names[s]] = f;
                }
                at += total * 4;
            }
            Assert.AreEqual(d.Length, at, name + " ends where its table says");
            Loaded[name] = all;
            return all;
        }

        private static MachineSpec Spec(string boss)
        {
            return boss == LookBossBodyRules.Valve ? UnderBossShapes04E.ValveGuardian() : boss == LookBossBodyRules.Vault ? UnderBossShapes04E.Vaultbreaker() : UnderBossShapes04E.KilnRegent();
        }

        /// <summary>Every file of a boss with how often it is worn.</summary>
        private static Dictionary<string, int> Files(string boss)
        {
            Dictionary<string, int> worn = new Dictionary<string, int>();
            BossPiece[] suit = LookBossBodyRules.SuitOf(boss);
            if (suit != null) foreach (BossPiece p in suit) worn[p.File] = worn.ContainsKey(p.File) ? worn[p.File] + 1 : 1;
            else foreach (MachinePartSpec p in Spec(boss).Parts)
            {
                string file;
                bool mirror;
                Assert.IsTrue(LookBossBodyRules.Piece(boss, p.Name, out file, out mirror), boss + " " + p.Name);
                worn[file] = worn.ContainsKey(file) ? worn[file] + 1 : 1;
            }
            return worn;
        }

        private static IEnumerable<string> Bosses()
        {
            foreach (string b in Machines) yield return b;
            foreach (string b in Walkers) yield return b;
        }

        [Test]
        public void EveryPieceOfEveryBossHasASoundFile()
        {
            foreach (string boss in Bosses())
                foreach (string file in Files(boss).Keys)
                {
                    Level[] all = Load(file);
                    Assert.AreEqual(2, all.Length, file + " has a near and a far level");
                    foreach (Level v in all)
                    {
                        Assert.That(v.Points.Length, Is.InRange(8, LookBossBodyRules.FilePoints), file);
                        foreach (KeyValuePair<string, int[]> s in v.Faces)
                        {
                            Assert.IsTrue(Known.Contains(s.Key), file + " has the slot " + s.Key);
                            Assert.AreEqual(0, s.Value.Length % 3, file);
                            foreach (int i in s.Value) Assert.That(i, Is.InRange(0, v.Points.Length - 1), file);
                        }
                        for (int i = 0; i < v.Points.Length; i++)
                        {
                            Vector3 p = v.Points[i];
                            Assert.IsTrue(Mathf.Abs(p.x) < 12f && Mathf.Abs(p.y) < 12f && Mathf.Abs(p.z) < 12f, file + " point " + i);
                            Assert.That(v.Normals[i].magnitude, Is.InRange(0.9f, 1.1f), file + " normal " + i);
                        }
                    }
                }
        }

        [Test]
        public void AWholeBossKeepsToItsPoints()
        {
            long bytes = 0;
            foreach (string boss in Bosses())
            {
                int near = 0, far = 0;
                foreach (KeyValuePair<string, int> f in Files(boss))
                {
                    Level[] all = Load(f.Key);
                    near += all[0].Points.Length * f.Value;
                    far += all[1].Points.Length * f.Value;
                    bytes += new FileInfo(Where("Kit/" + f.Key + ".bytes")).Length;
                }
                TestContext.Progress.WriteLine(boss + " near " + near + " far " + far);
                Assert.LessOrEqual(near, LookBossBodyRules.NearPoints, boss + " close by");
                Assert.LessOrEqual(far, LookBossBodyRules.FarPoints, boss + " far away");
            }
            foreach (string boss in Walkers) bytes += new FileInfo(Where("Beasts/" + LookBossBodyRules.Under(boss) + ".bytes")).Length;
            bytes += new FileInfo(Where("Beasts/" + LookBossBodyRules.Ice + ".bytes")).Length;
            Assert.LessOrEqual(bytes, LookBossBodyRules.AllBytes, "all files together");
        }

        [Test]
        public void MachinePiecesStayWithinTheOldShapeAndASmallMargin()
        {
            foreach (string boss in Machines)
            {
                float margin = LookBossBodyRules.Margin(boss);
                List<string> wrong = new List<string>();
                MachineSpec spec = Spec(boss);
                Assert.LessOrEqual(margin, spec.Height * 0.06f, boss + " has a small margin");
                foreach (MachinePartSpec p in spec.Parts)
                {
                    string file;
                    bool mirror;
                    LookBossBodyRules.Piece(boss, p.Name, out file, out mirror);
                    if (p.Mesh.VertexCount == 0) continue;
                    Vector3 lo = Vector3.one * 99f, hi = -lo, a = lo, b = hi;
                    foreach (Vector3 v in p.Mesh.Vertices) { lo = Vector3.Min(lo, v); hi = Vector3.Max(hi, v); }
                    foreach (Vector3 v in Load(file)[0].Points)
                    {
                        Vector3 q = mirror ? new Vector3(-v.x, v.y, v.z) : v;
                        a = Vector3.Min(a, q);
                        b = Vector3.Max(b, q);
                    }
                    for (int k = 0; k < 3; k++)
                    {
                        float over = Mathf.Max(lo[k] - a[k], b[k] - hi[k]);
                        if (over > margin) wrong.Add(p.Name + " " + "xyz"[k] + " " + over.ToString("0.00"));
                    }
                    // And it fills the old one: a piece much smaller than its collider would be hit beside its shape.
                    for (int k = 0; k < 3; k++)
                        if (b[k] - a[k] < (hi[k] - lo[k]) * 0.70f) wrong.Add(p.Name + " " + "xyz"[k] + " fills only " + ((b[k] - a[k]) / (hi[k] - lo[k])).ToString("0.00"));
                }
                Assert.IsEmpty(wrong, boss + " (margin " + margin + "): " + string.Join(", ", wrong.ToArray()));
            }
        }

        [Test]
        public void EveryWeakPointCanShineAndGoDark()
        {
            foreach (string boss in Machines)
                foreach (MachinePartSpec p in Spec(boss).Parts)
                {
                    string file;
                    bool mirror;
                    LookBossBodyRules.Piece(boss, p.Name, out file, out mirror);
                    bool lit = false, metal = false;
                    Level v = Load(file)[0];
                    foreach (string s in v.Faces.Keys)
                    {
                        lit |= LookBossBodyRules.Lit(s) && v.Faces[s].Length > 0;
                        metal |= !LookBossBodyRules.Lit(s);
                        if (!LookBossBodyRules.Lit(s)) continue;
                        // Lit faces stay on the piece's own renderer, which is never mirrored: both sides must be alike.
                        float low = 99f, high = -99f;
                        foreach (int i in v.Faces[s]) { low = Mathf.Min(low, v.Points[i].x); high = Mathf.Max(high, v.Points[i].x); }
                        if (mirror) Assert.That(low + high, Is.InRange(-0.04f, 0.04f), file + " " + s);
                    }
                    Assert.IsTrue(metal, file + " has a body");
                    if (p.Glow || p.Name == "Hull" || p.Name == "Torso") Assert.IsTrue(lit, boss + " " + p.Name + " is lit by the fight");
                }
            foreach (string boss in Walkers)
            {
                Assert.IsTrue(Load("boss_" + boss + "_chest")[0].Faces.ContainsKey("heart"), boss + " has a heart");
                Assert.IsTrue(Load("boss_" + boss + "_head")[0].Faces.ContainsKey("heart"), boss + " has eyes");
            }
            Assert.That(LookBossBodyRules.Shine(1f, 0f, false), Is.EqualTo(1f).Within(0.001f));
            Assert.That(LookBossBodyRules.Shine(2.5f, 0f, false), Is.GreaterThan(2f), "a blow being wound up");
            Assert.That(LookBossBodyRules.Shine(2.5f, 0f, true), Is.LessThan(1.4f), "calm effects");
            Assert.That(LookBossBodyRules.Shine(1f, 1f, false), Is.LessThan(0.1f), "dark after death");
        }

        [Test]
        public void LeftPiecesAreTheRightOnesInAMirror()
        {
            string file;
            bool mirror;
            Assert.IsTrue(LookBossBodyRules.Piece(LookBossBodyRules.Vault, "ThighFL", out file, out mirror));
            Assert.AreEqual("boss_vault_thigh", file);
            Assert.IsTrue(mirror);
            Assert.IsTrue(LookBossBodyRules.Piece(LookBossBodyRules.Vault, "ArmR", out file, out mirror));
            Assert.AreEqual("boss_vault_arm", file);
            Assert.IsFalse(mirror);
            Assert.IsTrue(LookBossBodyRules.Piece(LookBossBodyRules.King, "Regulator", out file, out mirror));
            Assert.AreEqual("boss_king_regulator", file);
            Assert.IsFalse(mirror);
            Assert.IsFalse(LookBossBodyRules.Piece(LookBossBodyRules.Castellan, "Hull", out file, out mirror));
            Assert.IsFalse(LookBossBodyRules.Piece("somebody", "Hull", out file, out mirror));
        }

        [Test]
        public void OnlyTheTwoBossesWearTheBodiesOfTheKingdoms()
        {
            Assert.AreEqual(LookBossBodyRules.Castellan, LookBossBodyRules.WalkerOf(HumanoidCreature.GolemForeman, 2.2f, 7));
            Assert.AreEqual(LookBossBodyRules.Sovereign, LookBossBodyRules.WalkerOf(HumanoidCreature.GlacierTitan, 2.8f, 9));
            for (int seed = 0; seed < 60; seed++)
            {
                foreach (HumanoidCreature kind in (HumanoidCreature[])Enum.GetValues(typeof(HumanoidCreature)))
                {
                    if (kind == HumanoidCreature.None) continue;
                    Appearance a = Appearance.ForCreature(kind, new System.Random(seed));
                    Assert.IsNull(LookBossBodyRules.WalkerOf(a.Creature, a.CreatureScale, a.ArmorColor), kind + " " + seed);
                }
                Appearance person = Appearance.Random(new System.Random(seed));
                Assert.IsNull(LookBossBodyRules.WalkerOf(person.Creature, person.CreatureScale, person.ArmorColor));
            }
        }

        [Test]
        public void TheSuitsSitOnTheRigAndStayNearTheOldBody()
        {
            foreach (string boss in Walkers)
            {
                bool castle = boss == LookBossBodyRules.Castellan;
                Appearance look = Appearance.ForCreature(castle ? HumanoidCreature.GolemForeman : HumanoidCreature.GlacierTitan, new System.Random(3));
                look.CreatureScale = castle ? 2.2f : 2.8f;
                look.ArmorColor = castle ? 7 : 9;
                RigLayout rig = RigLayout.From(look);
                HashSet<int> bones = new HashSet<int>();
                Vector3 lo = Vector3.one * 99f, hi = -lo;
                foreach (BossPiece p in LookBossBodyRules.SuitOf(boss))
                {
                    bones.Add(p.Bone);
                    if (p.Vane != 0 || p.Falls) continue;
                    Level v = Load(p.File)[0];
                    foreach (KeyValuePair<string, int[]> s in v.Faces)
                    {
                        if (s.Key == "crystal" || s.Key == "root" || s.Key == "moss") continue;
                        foreach (int i in s.Value)
                        {
                            Vector3 q = v.Points[i];
                            if (p.Mirror) q.x = -q.x;
                            q += rig.World[p.Bone];
                            lo = Vector3.Min(lo, q);
                            hi = Vector3.Max(hi, q);
                        }
                    }
                }
                Assert.AreEqual(RigLayout.BodyBoneCount, bones.Count, boss + " covers every bone");
                Vector3[] at;
                Vector3 a, b;
                Under(LookBossBodyRules.Under(boss), rig, out at, out a, out b);
                // The golem the boss wore before, at the boss's size.
                Vector3 oldLow, oldHigh;
                Under(castle ? "GolemForeman" : "GlacierTitan", null, out at, out oldLow, out oldHigh);
                float grow = rig.World[RigLayout.Head].y / at[RigLayout.Head].y, margin = LookBossBodyRules.Margin(boss);
                oldLow *= grow;
                oldHigh *= grow;
                for (int k = 0; k < 3; k++)
                {
                    Assert.That(lo[k], Is.GreaterThan(oldLow[k] - margin), boss + " low " + "xyz"[k]);
                    Assert.That(hi[k], Is.LessThan(oldHigh[k] + margin), boss + " high " + "xyz"[k]);
                    Assert.That(a[k], Is.GreaterThan(oldLow[k] - margin), boss + " body low " + "xyz"[k]);
                    Assert.That(b[k], Is.LessThan(oldHigh[k] + margin), boss + " body high " + "xyz"[k]);
                }
                Assert.That(lo.y, Is.InRange(-0.12f, 0.06f), boss + " stands on the ground");
            }
        }

        [Test]
        public void TheTitanInIceKeepsItsShape()
        {
            byte[] was = Inflate("GlacierTitan"), now = Inflate(LookBossBodyRules.Ice);
            Assert.AreEqual(was.Length, now.Length);
            Assert.AreEqual(LookBossBodyRules.TitanUnit, BitConverter.ToSingle(now, 4), 0.001f, "the measure its cover is laid in");
            int o = 12;
            for (int i = 0; i < RigLayout.BodyBoneCount; i++) o += 16 + BitConverter.ToInt32(now, o);
            int points = BitConverter.ToInt32(now, o + 4), stone = 0, ice = 0, grey = 0;
            for (int i = 0; i < o + 12; i++) Assert.AreEqual(was[i], now[i]);
            o += 12;
            for (int i = 0; i < points; i++, o += 32)
            {
                for (int k = 0; k < 15; k++) Assert.AreEqual(was[o + k], now[o + k], "place and normal of point " + i);
                for (int k = 24; k < 32; k++) Assert.AreEqual(was[o + k], now[o + k], "bones of point " + i);
                int before = was[o + 21], after = now[o + 21];
                Vector2 cell = new Vector2(BitConverter.ToUInt16(now, o + 16) / 65535f, BitConverter.ToUInt16(now, o + 18) / 65535f);
                if (after == 4) stone++;
                if (after == 12 && (cell - LookBossBodyRules.VeinCell).magnitude > 0.001f) grey++;
                if (before == 4 && after == 12)
                {
                    ice++;
                    Assert.AreEqual(LookBossBodyRules.IceTint, now[o + 15]);
                }
                else Assert.AreEqual(before, after);
            }
            Assert.AreEqual(0, grey, "no plain grey crystal is left");
            Assert.That(ice, Is.InRange(1000, 3000));
            Assert.Greater(stone, ice * 2, "most of it stays stone");
            for (; o < now.Length; o++) Assert.AreEqual(was[o], now[o]);
        }

        private static byte[] Inflate(string name)
        {
            byte[] d;
            using (DeflateStream z = new DeflateStream(File.OpenRead(Where("Beasts/" + name + ".bytes")), CompressionMode.Decompress))
            using (MemoryStream m = new MemoryStream())
            {
                z.CopyTo(m);
                d = m.ToArray();
            }
            Assert.AreEqual("LKB1", Encoding.ASCII.GetString(d, 0, 4), name);
            return d;
        }

        /// <summary>Reads a bending body (LKB1) and checks its bones against a rig, when one is given.</summary>
        private static void Under(string name, RigLayout rig, out Vector3[] at, out Vector3 lo, out Vector3 hi)
        {
            byte[] d = Inflate(name);
            int bones = BitConverter.ToInt32(d, 8), o = 12;
            Assert.AreEqual(RigLayout.BodyBoneCount, bones, name);
            at = new Vector3[bones];
            for (int i = 0; i < bones; i++)
            {
                int length = BitConverter.ToInt32(d, o);
                Assert.AreEqual(RigLayout.Names[i], Encoding.UTF8.GetString(d, o + 4, length), name);
                o += 4 + length;
                at[i] = new Vector3(BitConverter.ToSingle(d, o), BitConverter.ToSingle(d, o + 4), BitConverter.ToSingle(d, o + 8));
                o += 12;
                if (rig != null) Assert.That((at[i] - rig.World[i]).magnitude, Is.LessThan(0.01f), name + " " + RigLayout.Names[i]);
            }
            int points = BitConverter.ToInt32(d, o + 4), triangles = BitConverter.ToInt32(d, o + 8);
            o += 12;
            lo = Vector3.one * 99f;
            hi = -lo;
            for (int i = 0; i < points; i++, o += 32)
            {
                Vector3 p = new Vector3(BitConverter.ToSingle(d, o), BitConverter.ToSingle(d, o + 4), BitConverter.ToSingle(d, o + 8));
                lo = Vector3.Min(lo, p);
                hi = Vector3.Max(hi, p);
                Assert.AreEqual(255, d[o + 28] + d[o + 29] + d[o + 30] + d[o + 31], name + " weights of point " + i);
                for (int k = 24; k < 28; k++) Assert.Less(d[o + k], bones, name);
            }
            for (int i = 0; i < triangles * 3; i++) Assert.That(BitConverter.ToInt32(d, o + i * 4), Is.InRange(0, points - 1), name);
            Assert.AreEqual(d.Length, o + triangles * 12, name);
        }
    }
}
