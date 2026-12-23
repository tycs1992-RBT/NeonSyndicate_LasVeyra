using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The trucks, the coach and their parts: every file is readable, keeps to its budget and to the old size, and every body style is drawn.</summary>
    public class LookFleetTests
    {
        private static readonly string[] Parts =
        {
            "fleet_cab", "fleet_cab_door", "fleet_box", "fleet_tarp", "fleet_vault", "fleet_bus", "fleet_pod", "fleet_rack", "fleet_canister", "fleet_lantern", "fleet_stack", "fleet_mirror", "fleet_vanback"
        };

        /// <summary>One level of a part, read the way LookGear reads it.</summary>
        private sealed class Level
        {
            public Vector3[] Points;
            public Vector3[] Normals;
            public string[] Slots;
            public int[] First, Count;
            public int[] Faces;
        }

        private static readonly Dictionary<string, Level[]> Read = new Dictionary<string, Level[]>();

        [Test]
        public void EveryPartIsReadableAndHasNoBrokenNumbers()
        {
            string kit = Kit();
            foreach (string name in Parts)
            {
                Level[] levels = Load(kit, name);
                Assert.Greater(levels.Length, 1, name + " has a far level");
                foreach (Level l in levels)
                {
                    Assert.Less(l.Points.Length, 65535, name);
                    Assert.Greater(l.Points.Length, 3, name);
                    for (int i = 0; i < l.Points.Length; i++)
                    {
                        Assert.IsFalse(Broken(l.Points[i]) || l.Points[i].magnitude > 20f, name + " point " + i);
                        Assert.AreEqual(1f, l.Normals[i].magnitude, 0.03f, name + " normal " + i);
                    }
                    foreach (int f in l.Faces) Assert.IsTrue(f >= 0 && f < l.Points.Length, name + " corner");
                    foreach (string slot in l.Slots) Assert.IsTrue(slot == "glow" || slot == "lamp" || LookFleetRules.PlaceOf(slot, 0) >= 0, name + " slot " + slot);
                }
            }
        }

        [Test]
        public void LargeVehiclesKeepTheirOldSizeWithinSixPercent()
        {
            string kit = Kit();
            int seen = 0;
            foreach (VehicleDef d in VehicleDb.All)
            {
                if (!LookFleetRules.Covers(d.Body)) continue;
                foreach (Color paint in d.Paints)
                {
                    FleetLoad load = LookFleetRules.LoadOf(d.Body, d.Class, paint);
                    for (int level = 0; level < 3; level++)
                    {
                        Vector3 lo = Vector3.one * 99f, hi = Vector3.one * -99f;
                        int triangles = 0;
                        foreach (FleetPiece piece in LookFleetRules.Pieces(load, d.Length, d.Width, d.Height, d.Clearance)) triangles += Grow(kit, piece, level, ref lo, ref hi);
                        string what = d.Name + " " + load + " level " + level;
                        Assert.Less(hi.x, d.Width * 0.5f * 1.06f, what + " right");
                        Assert.Greater(lo.x, -d.Width * 0.5f * 1.06f, what + " left");
                        Assert.Greater(hi.x, d.Width * 0.5f * 0.94f, what + " is not too narrow");
                        Assert.Less(hi.y, d.Height * 1.06f, what + " top");
                        Assert.Greater(hi.y, d.Height * 0.94f, what + " is not too low");
                        Assert.Greater(lo.y, d.Clearance * 0.85f, what + " keeps off the road");
                        Assert.Less(hi.z - lo.z, d.Length * 1.06f, what + " length");
                        Assert.Greater(hi.z - lo.z, d.Length * 0.97f, what + " is not too short");
                        Assert.Less(triangles, level == 0 ? 17500 : level == 1 ? 4600 : 950, what + " triangles");
                        seen++;
                    }
                }
            }
            Assert.Greater(seen, 8);
        }

        [Test]
        public void EveryBodyStyleHasADrawing()
        {
            string kit = Kit(), game = GameKit(kit);
            foreach (BodyStyle s in System.Enum.GetValues(typeof(BodyStyle)))
            {
                if (LookFleetRules.Covers(s))
                {
                    foreach (VehicleDef d in VehicleDb.All)
                        if (d.Body == s) foreach (Color c in d.Paints) Assert.IsTrue(File.Exists(Path.Combine(kit, LookFleetRules.PartOf(LookFleetRules.LoadOf(s, d.Class, c)) + ".bytes")), s.ToString());
                    continue;
                }
                string part = s == BodyStyle.Bike ? "bike_sport" : "car_" + s.ToString().ToLowerInvariant();
                Assert.IsTrue(File.Exists(Path.Combine(game, part + ".bytes")), s + " has no Blender body");
            }
        }

        [Test]
        public void PaintDecidesTheLoadAndBothKindsOfTruckDrive()
        {
            Dictionary<FleetLoad, int> count = new Dictionary<FleetLoad, int>();
            foreach (VehicleDef d in VehicleDb.All)
            {
                if (!LookFleetRules.Covers(d.Body)) continue;
                foreach (Color c in d.Paints)
                {
                    FleetLoad load = LookFleetRules.LoadOf(d.Body, d.Class, c);
                    Assert.AreEqual(load, LookFleetRules.LoadOf(d.Body, d.Class, c));
                    int n;
                    count.TryGetValue(load, out n);
                    count[load] = n + 1;
                    Assert.AreEqual(d.Body == BodyStyle.Bus, load == FleetLoad.Coach, d.Name);
                    Assert.AreEqual(d.Class == VehicleClass.Armored, load == FleetLoad.Vault, d.Name);
                }
            }
            foreach (FleetLoad load in System.Enum.GetValues(typeof(FleetLoad))) Assert.IsTrue(count.ContainsKey(load), load + " never drives");
            Assert.Greater(count[FleetLoad.Tarp], 2);
            Assert.Greater(count[FleetLoad.Box], 2);
        }

        [Test]
        public void LampsSitInTheirHousesAndDoorsOnTheirHinges()
        {
            string kit = Kit();
            foreach (VehicleDef d in VehicleDb.All)
            {
                if (!LookFleetRules.Covers(d.Body)) continue;
                FleetLoad load = LookFleetRules.LoadOf(d.Body, d.Class, d.Paints[0]);
                List<Vector3> points = new List<Vector3>();
                foreach (FleetPiece piece in LookFleetRules.Pieces(load, d.Length, d.Width, d.Height, d.Clearance))
                    foreach (Vector3 v in Load(kit, piece.Part)[0].Points) points.Add(Vector3.Scale(v, piece.Scale) + piece.At);
                for (int s = -1; s <= 1; s += 2)
                {
                    Assert.Less(Nearest(points, LookFleetRules.Headlight(load, s, d.Length, d.Width)), 0.035f, d.Name + " headlight");
                    Assert.Less(Nearest(points, LookFleetRules.Taillight(load, s, d.Length, d.Width, d.Height, d.Clearance)), 0.035f, d.Name + " tail light");
                    if (load == FleetLoad.Coach) continue;
                    Vector3 hinge = LookFleetRules.Hinge(s, d.Length, d.Width);
                    foreach (Vector3 v in Load(kit, LookFleetRules.Door)[0].Points)
                    {
                        float z = v.z + d.Length * 0.5f - hinge.z, x = s * v.x * d.Width / 2.4f - hinge.x;
                        Assert.IsTrue(z < 0.05f && z > -1.25f && Mathf.Abs(x) < 0.18f, d.Name + " door reaches " + x + " " + z);
                    }
                }
            }
        }

        [Test]
        public void MaterialsKeepTheGlassSecondAndWordsAreShort()
        {
            Assert.AreEqual(0, LookFleetRules.PlaceOf("paint", 0));
            Assert.AreEqual(1, LookFleetRules.PlaceOf("glass", 2), "a wreck paints the second material black");
            Assert.AreEqual(-1, LookFleetRules.PlaceOf("glow", 0));
            for (int level = 0; level < 3; level++)
                foreach (string slot in new[] { "paint", "glass", "chrome", "dark", "leather", "accent", "steel", "brass", "canvas" })
                    Assert.Less(LookFleetRules.PlaceOf(slot, level), LookFleetRules.Places);
            for (int i = -3; i < 20; i++)
            {
                Assert.Less(LookFleetRules.Company(i).Length, 22);
                Assert.Less(LookFleetRules.Route(i).Length, 22);
            }
        }

        [Test]
        public void VansGetTheirSmallPartsAndNothingElseDoes()
        {
            foreach (VehicleDef d in VehicleDb.All)
            {
                List<FleetPiece> list = LookFleetRules.AddOns(d.Body, d.Class, d.Length, d.Width, d.Height, d.Clearance);
                Assert.AreEqual(d.Body != BodyStyle.Van ? 0 : d.Class == VehicleClass.Van ? 5 : d.Class == VehicleClass.Ambulance ? 4 : 1, list.Count, d.Name);
                foreach (FleetPiece piece in list)
                {
                    Vector3 lo = Vector3.one * 99f, hi = Vector3.one * -99f;
                    Grow(Kit(), piece, 0, ref lo, ref hi);
                    Assert.Less(hi.x, d.Width * 0.5f * 1.08f, d.Name + " " + piece.Part);
                    Assert.Less(hi.y, d.Height * 1.10f, d.Name + " " + piece.Part);
                    Assert.Greater(lo.z, -d.Length * 0.5f * 1.06f, d.Name + " " + piece.Part);
                }
                Vector3 pod = LookFleetRules.PodScale(d.WheelRadius, LookFleetRules.Covers(d.Body) ? 0.34f : 0.24f);
                Assert.Less(0.454f * pod.z, d.Length * 0.12f, d.Name + " pod length");
            }
        }

        // ------------------------------------------------------------------ helpers

        private static bool Broken(Vector3 v) { return float.IsNaN(v.x + v.y + v.z) || float.IsInfinity(v.x + v.y + v.z); }

        private static float Nearest(List<Vector3> points, Vector3 at)
        {
            float best = 99f;
            foreach (Vector3 p in points) best = Mathf.Min(best, (p - at).magnitude);
            return best;
        }

        private static int Grow(string kit, FleetPiece piece, int level, ref Vector3 lo, ref Vector3 hi)
        {
            Level[] levels = Load(kit, piece.Part);
            Level l = levels[Mathf.Min(level, levels.Length - 1)];
            foreach (Vector3 v in l.Points)
            {
                Vector3 p = Vector3.Scale(v, piece.Scale);
                if (piece.Yaw > 45f) p = new Vector3(p.z, p.y, -p.x);
                p += piece.At;
                lo = Vector3.Min(lo, p);
                hi = Vector3.Max(hi, p);
            }
            return l.Faces.Length / 3;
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
                l.First = new int[slots];
                l.Count = new int[slots];
                for (int s = 0; s < slots; s++)
                {
                    int length = System.BitConverter.ToInt32(b, at);
                    l.Slots[s] = Encoding.ASCII.GetString(b, at + 4, length);
                    at += 4 + length;
                    l.First[s] = System.BitConverter.ToInt32(b, at);
                    l.Count[s] = System.BitConverter.ToInt32(b, at + 4);
                    total += l.Count[s];
                    at += 8;
                }
                l.Points = new Vector3[n];
                l.Normals = new Vector3[n];
                for (int v = 0; v < n; v++, at += 24)
                {
                    l.Points[v] = new Vector3(System.BitConverter.ToSingle(b, at), System.BitConverter.ToSingle(b, at + 4), System.BitConverter.ToSingle(b, at + 8));
                    l.Normals[v] = new Vector3((sbyte)b[at + 12] / 127f, (sbyte)b[at + 13] / 127f, (sbyte)b[at + 14] / 127f);
                }
                l.Faces = new int[total];
                for (int f = 0; f < total; f++, at += 4) l.Faces[f] = (int)System.BitConverter.ToUInt32(b, at);
            }
            Assert.AreEqual(b.Length, at, name + " ends where it should");
            Read[name] = levels;
            return levels;
        }

        /// <summary>The folder with the fleet parts: the stage they were made in, or the project.</summary>
        private static string Kit()
        {
            string kit = Find("fleet_box.bytes");
            if (kit == null) Assert.Ignore("no project folder next to the tests");
            return kit;
        }

        private static string GameKit(string kit) { return Find("car_van.bytes") ?? kit; }

        private static string Find(string file)
        {
            string[] roots = { TestContext.CurrentContext.TestDirectory, Path.GetDirectoryName(typeof(LookFleetTests).Assembly.Location), Directory.GetCurrentDirectory() };
            foreach (string root in roots)
            {
                for (DirectoryInfo d = string.IsNullOrEmpty(root) ? null : new DirectoryInfo(root); d != null; d = d.Parent)
                {
                    string kit = Path.Combine(d.FullName, "Assets", "NeonSyndicate", "Resources", "Look", "Kit");
                    if (File.Exists(Path.Combine(kit, file))) return kit;
                }
            }
            return null;
        }
    }
}
