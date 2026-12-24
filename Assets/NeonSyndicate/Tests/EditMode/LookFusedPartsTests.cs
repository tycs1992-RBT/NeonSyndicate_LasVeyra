using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The carved pieces of the fused bikes and the service parts: every file is readable, keeps to its budget, fits its place and stays away from the rider.</summary>
    public class LookFusedPartsTests
    {
        /// <summary>One level of a part, read the way LookGear reads it.</summary>
        private sealed class Level
        {
            public Vector3[] Points, Normals;
            public string[] Slots;
            public int[] Faces;
        }

        private static readonly Dictionary<string, Level[]> Read = new Dictionary<string, Level[]>();

        private static List<string> All()
        {
            List<string> all = new List<string>(LookFusedRules.Files);
            all.AddRange(LookFusedRules.ServiceFiles);
            return all;
        }

        [Test]
        public void EveryPartFileLoadsAndHasASensibleSize()
        {
            string kit = Kit();
            foreach (string name in All())
            {
                Level[] levels = Load(kit, name);
                Assert.AreEqual(2, levels.Length, name + " has a near and a far level");
                for (int l = 0; l < 2; l++)
                {
                    Level level = levels[l];
                    Assert.That(level.Points.Length, Is.InRange(4, name == "air_body" ? 9000 : 4500), name + " points");
                    Assert.AreEqual(0, level.Faces.Length % 3, name);
                    Vector3 lo = Vector3.one * 99f, hi = Vector3.one * -99f;
                    for (int i = 0; i < level.Points.Length; i++)
                    {
                        Assert.IsTrue(MathUtil.IsFinite(level.Points[i]), name + " point " + i);
                        Assert.AreEqual(1f, level.Normals[i].magnitude, 0.03f, name + " normal " + i);
                        lo = Vector3.Min(lo, level.Points[i]);
                        hi = Vector3.Max(hi, level.Points[i]);
                    }
                    Vector3 size = hi - lo;
                    Assert.That(Mathf.Max(size.x, Mathf.Max(size.y, size.z)), Is.InRange(0.08f, name.StartsWith("air_") ? 10.6f : 2.1f), name + " size " + size.ToString("F2"));
                    foreach (int f in level.Faces) Assert.IsTrue(f >= 0 && f < level.Points.Length, name + " corner");
                    foreach (string slot in level.Slots) CollectionAssert.Contains(LookFusedRules.Slots, slot, name);
                }
                Assert.Less(levels[1].Points.Length, levels[0].Points.Length, name + " is thinner far away");
            }
        }

        [Test]
        public void EveryFormKeepsToItsPointsNearAndFar()
        {
            string kit = Kit();
            foreach (string form in FusionIds.Forms)
            foreach (string cls in FusionIds.ChassisClasses)
            {
                FormBlueprint bp = FusionFormGeometry.Build(form, cls, false);
                for (int level = 0; level < 2; level++)
                {
                    int points = 0;
                    for (int i = 0; i < bp.Parts.Count; i++)
                        foreach (FusedPiece piece in LookFusedRules.Pieces(bp, i)) points += Load(kit, piece.Part)[level].Points.Length;
                    Assert.That(points, Is.InRange(level == 0 ? 6000 : 900, level == 0 ? 14000 : 3500), form + " on " + cls + " level " + level);
                }
            }
        }

        [Test]
        public void EveryMovingPartHasItsPieceAndEveryFileIsUsed()
        {
            HashSet<string> used = new HashSet<string>();
            foreach (string form in FusionIds.Forms)
            {
                List<string> files = LookFusedRules.FilesOf(form);
                Assert.Greater(files.Count, 5, form);
                foreach (string cls in FusionIds.ChassisClasses)
                foreach (bool low in new[] { false, true })
                {
                    FormBlueprint bp = FusionFormGeometry.Build(form, cls, low);
                    for (int i = 0; i < bp.Parts.Count; i++)
                    {
                        List<FusedPiece> pieces = LookFusedRules.Pieces(bp, i);
                        Assert.Greater(pieces.Count, 0, form + " " + bp.Parts[i].Name + " would vanish");
                        foreach (FusedPiece piece in pieces)
                        {
                            CollectionAssert.Contains(files, piece.Part, form);
                            Assert.Greater(Mathf.Min(Mathf.Abs(piece.Scale.x), Mathf.Min(piece.Scale.y, piece.Scale.z)), 0.05f, piece.Part);
                            used.Add(piece.Part);
                        }
                    }
                }
            }
            Assert.AreEqual(LookFusedRules.Files.Length, used.Count);
            Assert.AreEqual(0, LookFusedRules.FilesOf("nothing").Count);
        }

        [Test]
        public void CarvedPiecesStayClearOfTheRiderAndTheRoad()
        {
            string kit = Kit();
            FormPoseInput[] poses =
            {
                new FormPoseInput { Spread = FormPose.IdleSpread, Unfold = 1f, Pulse = 1f },
                new FormPoseInput { Spread = 0.6f, Unfold = 1f, Steer = 1f, Vane = 1f, Brace = 1f, Flare = 1f, Pulse = 1f },
                new FormPoseInput { Spread = 1f, Glide = 1f, Unfold = 1f, Steer = -1f, Vane = -1f, Pulse = 1f }
            };
            StringBuilder bad = new StringBuilder();
            foreach (string form in FusionIds.Forms)
            foreach (string cls in FusionIds.ChassisClasses)
            {
                FormBlueprint bp = FusionFormGeometry.Build(form, cls, false);
                Vector3 rmin, rmax, lmin, lmax;
                bp.Frame.RiderKeepout(out rmin, out rmax);
                bp.Frame.LegKeepout(out lmin, out lmax);
                foreach (FormPoseInput pose in poses)
                for (int i = 0; i < bp.Parts.Count; i++)
                foreach (FusedPiece piece in LookFusedRules.Pieces(bp, i))
                {
                    int rider = 0, legs = 0, road = 0;
                    Vector3 worst = Vector3.zero;
                    foreach (Vector3 p in Load(kit, piece.Part)[0].Points)
                    {
                        Vector3 v = World(bp, i, pose, piece.Place(p));
                        if (Inside(v, rmin, rmax)) { rider++; worst = v; }
                        if (Inside(v, lmin, lmax)) { legs++; worst = v; }
                        if (v.y < 0.13f) { road++; worst = v; }
                    }
                    if (rider + legs + road > 0) bad.AppendLine(form + " " + cls + " spread " + pose.Spread + " " + piece.Part + " rider " + rider + " legs " + legs + " road " + road + " at " + worst.ToString("F2"));
                }
            }
            Assert.AreEqual(0, bad.Length, bad.ToString());
        }

        [Test]
        public void BothSidesAreMirrored()
        {
            foreach (string form in FusionIds.Forms)
            {
                FormBlueprint bp = FusionFormGeometry.Build(form, FusionIds.Sport, false);
                for (int i = 0; i < bp.Parts.Count; i++)
                {
                    if (bp.Parts[i].Side >= 0) continue;
                    foreach (FusedPiece piece in LookFusedRules.Pieces(bp, i)) Assert.Less(piece.Scale.x, 0f, bp.Parts[i].Name);
                }
            }
        }

        [Test]
        public void FacetsOfCrystalDifferInToneAndStayFullyClear()
        {
            HashSet<byte> tones = new HashSet<byte>();
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6f;
                Color32 c = LookFusedRules.Facet(new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f), 200, "crystal");
                Assert.AreEqual(200, c.r);
                Assert.AreEqual(255, c.a, "below 0.7 the shader would draw lightning");
                tones.Add(c.b);
            }
            Assert.Greater(tones.Count, 6);
            Assert.IsTrue(LookFusedRules.IsCut("membrane") && !LookFusedRules.IsCut("stone"));
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>A point of a moving part in the space of the form root, the way FusionFormView poses it.</summary>
        private static Vector3 World(FormBlueprint bp, int index, FormPoseInput pose, Vector3 v)
        {
            for (int i = index; i >= 0; i = bp.Parts[i].Parent)
            {
                FormPart part = bp.Parts[i];
                Vector3 move;
                Quaternion turn;
                float scale;
                FormPose.Offset(part.Role, part.Side, part.Index, pose, out move, out turn, out scale);
                v = part.Rotation * turn * (v * scale) + part.Position + move;
            }
            return v;
        }

        private static bool Inside(Vector3 v, Vector3 lo, Vector3 hi)
        {
            return v.x > lo.x && v.x < hi.x && v.y > lo.y && v.y < hi.y && v.z > lo.z && v.z < hi.z;
        }

        private static Level[] Load(string kit, string name)
        {
            Level[] levels;
            if (Read.TryGetValue(name, out levels)) return levels;
            string path = Path.Combine(kit, name + ".bytes");
            Assert.IsTrue(File.Exists(path), name + " is missing");
            byte[] d = File.ReadAllBytes(path);
            Assert.AreEqual("LKM1", Encoding.ASCII.GetString(d, 0, 4), name);
            int at = 8;
            levels = new Level[System.BitConverter.ToInt32(d, 4)];
            for (int l = 0; l < levels.Length; l++)
            {
                int n = System.BitConverter.ToInt32(d, at), slots = System.BitConverter.ToInt32(d, at + 4), total = 0;
                at += 8;
                Level level = new Level { Points = new Vector3[n], Normals = new Vector3[n], Slots = new string[slots] };
                for (int s = 0; s < slots; s++)
                {
                    int length = System.BitConverter.ToInt32(d, at);
                    level.Slots[s] = Encoding.ASCII.GetString(d, at + 4, length);
                    total += System.BitConverter.ToInt32(d, at + 8 + length);
                    at += 12 + length;
                }
                for (int v = 0; v < n; v++, at += 24)
                {
                    level.Points[v] = new Vector3(System.BitConverter.ToSingle(d, at), System.BitConverter.ToSingle(d, at + 4), System.BitConverter.ToSingle(d, at + 8));
                    level.Normals[v] = new Vector3((sbyte)d[at + 12], (sbyte)d[at + 13], (sbyte)d[at + 14]) / 127f;
                }
                level.Faces = new int[total];
                for (int i = 0; i < total; i++, at += 4) level.Faces[i] = System.BitConverter.ToInt32(d, at);
                levels[l] = level;
            }
            Assert.AreEqual(d.Length, at, name + " has a tail");
            Read[name] = levels;
            return levels;
        }

        /// <summary>The kit folder, found upward from where the tests run.</summary>
        private static string Kit()
        {
            foreach (string start in new[] { TestContext.CurrentContext.TestDirectory, Path.GetDirectoryName(typeof(LookFusedPartsTests).Assembly.Location), Directory.GetCurrentDirectory() })
            {
                for (DirectoryInfo d = string.IsNullOrEmpty(start) ? null : new DirectoryInfo(start); d != null; d = d.Parent)
                {
                    string kit = Path.Combine(d.FullName, "Assets/NeonSyndicate/Resources/Look/Kit");
                    if (File.Exists(Path.Combine(kit, LookFusedRules.Files[0] + ".bytes"))) return kit;
                }
            }
            Assert.Ignore("the kit folder is not next to the tests");
            return null;
        }
    }
}
