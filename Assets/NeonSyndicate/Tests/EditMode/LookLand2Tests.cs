using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The open land: the part files keep their limits, and the groups stand legal, varied and close enough on the real city.</summary>
    public class LookLand2Tests
    {
        private static CityLayout _city;
        private static WildsLayout.Grid _grid;
        private static List<WildsLayout.Reserved> _places, _arenas;
        private static List<Land2Group> _plan;

        private static void Ready()
        {
            if (_plan != null) return;
            _city = new CityLayout(61724);
            _city.Generate();
            _grid = WildsLayout.Obstacles(_city, null);
            _places = new List<WildsLayout.Reserved>();
            foreach (SpecialSite s in _city.Sites) _places.Add(new WildsLayout.Reserved(s.Position, s.Radius));
            // Stand-ins for a landmark, a breach spot and a hidden place, and two boss arenas.
            _places.Add(new WildsLayout.Reserved(new Vector3(-1200f, 0f, 300f), 30f));
            _places.Add(new WildsLayout.Reserved(new Vector3(200f, 0f, -1300f), 12f));
            _places.Add(new WildsLayout.Reserved(new Vector3(-400f, 0f, 1250f), 0f));
            _arenas = new List<WildsLayout.Reserved> { new WildsLayout.Reserved(new Vector3(-1350f, 0f, -200f), 60f), new WildsLayout.Reserved(new Vector3(100f, 0f, -1150f), 45f) };
            _plan = LookLand2Rules.Plan(_grid.Blocked, _places, _arenas, 61724);
        }

        private static string Kit()
        {
            string folder = Path.Combine(Directory.GetCurrentDirectory(), "Assets", "NeonSyndicate", "Resources", "Look", "Kit");
            if (!Directory.Exists(folder)) Assert.Ignore("No kit folder here.");
            return folder;
        }

        /// <summary>Triangles of every level and the size of the first one, read straight from an LKM1 file; also checks the crystal corners.</summary>
        private static int[] Read(string file, out Vector3 size, out int badCrystal)
        {
            byte[] d = File.ReadAllBytes(file);
            int at = 8, levels = BitConverter.ToInt32(d, 4);
            int[] tris = new int[levels];
            size = Vector3.zero;
            badCrystal = 0;
            for (int l = 0; l < levels; l++)
            {
                int vertices = BitConverter.ToInt32(d, at), slots = BitConverter.ToInt32(d, at + 4), total = 0, first = -1, count = 0;
                at += 8;
                for (int s = 0; s < slots; s++)
                {
                    int length = BitConverter.ToInt32(d, at);
                    string slot = System.Text.Encoding.ASCII.GetString(d, at + 4, length);
                    at += 4 + length;
                    if (slot == "crystal") { first = BitConverter.ToInt32(d, at); count = BitConverter.ToInt32(d, at + 4); }
                    total += BitConverter.ToInt32(d, at + 4);
                    at += 8;
                }
                if (l == 0)
                {
                    Vector3 lo = Vector3.one * 1e9f, hi = -lo;
                    for (int v = 0; v < vertices; v++)
                    {
                        Vector3 p = new Vector3(BitConverter.ToSingle(d, at + v * 24), BitConverter.ToSingle(d, at + v * 24 + 4), BitConverter.ToSingle(d, at + v * 24 + 8));
                        lo = Vector3.Min(lo, p);
                        hi = Vector3.Max(hi, p);
                    }
                    size = hi - lo;
                }
                int indices = at + vertices * 24;
                for (int i = 0; first >= 0 && i < count; i++)
                {
                    int alpha = d[at + BitConverter.ToInt32(d, indices + (first + i) * 4) * 24 + 19];
                    if (alpha < 189) badCrystal++;
                }
                at = indices + total * 4;
                tris[l] = total / 3;
            }
            return tris;
        }

        [Test]
        public void EveryPartKeepsItsLimits()
        {
            string folder = Kit();
            List<string> parts = new List<string>(LookLand2Rules.Big);
            parts.AddRange(LookLand2Rules.Grounds);
            foreach (string part in parts)
            {
                string file = Path.Combine(folder, part + ".bytes");
                Assert.IsTrue(File.Exists(file), part + " has no file");
                Assert.Less(new FileInfo(file).Length, 1024 * 1024, part + " is over 1 MB");
                Vector3 size;
                int bad;
                int[] tris = Read(file, out size, out bad);
                Assert.AreEqual(3, tris.Length, part);
                Assert.LessOrEqual(tris[0], 6000, part + " near level");
                Assert.Less(tris[2], 300, part + " far level");
                Assert.AreEqual(0, bad, part + " has crystal corners under 0.75");
                if (Array.IndexOf(LookLand2Rules.Big, part) < 0) continue;
                // An outline that reads at 200 m: at least 2 m tall and 4 m in its longest measure (about 20 pixels at 1080p).
                Assert.GreaterOrEqual(size.y, 2f, part + " is too low to read from afar");
                Assert.GreaterOrEqual(Mathf.Max(size.x, size.y, size.z), 4f, part + " is too small to read from afar");
                Assert.LessOrEqual(Mathf.Max(size.x, size.y, size.z), 9.8f, part + " is far over 9 m");
            }
        }

        [Test]
        public void GroupsStandOnlyWhereTheyMay()
        {
            Ready();
            TestContext.WriteLine("groups " + _plan.Count);
            Assert.Greater(_plan.Count, 80);
            int[] lands = new int[5];
            foreach (Land2Group g in _plan)
            {
                Assert.IsTrue(LookLand2Rules.InLands(g.X, g.Z), "group " + g.Index + " left the three lands");
                Assert.IsFalse(_grid.Blocked(g.X, g.Z, LookLand2Rules.GridClear), "group " + g.Index + " is on a road, lot or spot");
                foreach (WildsLayout.Reserved r in _places)
                    Assert.GreaterOrEqual(Vector2.Distance(new Vector2(g.X, g.Z), new Vector2(r.Point.x, r.Point.z)), r.Radius + LookLand2Rules.PlaceClear - 0.01f, "group " + g.Index + " is near a place");
                foreach (WildsLayout.Reserved r in _arenas)
                    Assert.GreaterOrEqual(Vector2.Distance(new Vector2(g.X, g.Z), new Vector2(r.Point.x, r.Point.z)), r.Radius + LookLand2Rules.Room - 0.01f, "group " + g.Index + " is in an arena");
                lands[(int)g.Land]++;
            }
            TestContext.WriteLine("badlands " + lands[(int)WildBiome.HoodooBadlands] + ", dunes " + lands[(int)WildBiome.DuneSea] + ", steppe " + lands[(int)WildBiome.ScrubSteppe]);
            Assert.Greater(lands[(int)WildBiome.HoodooBadlands], 15);
            Assert.Greater(lands[(int)WildBiome.DuneSea], 15);
            Assert.Greater(lands[(int)WildBiome.ScrubSteppe], 15);
        }

        [Test]
        public void NeighboursNeverWearTheSamePart()
        {
            Ready();
            int[] used = new int[LookLand2Rules.Big.Length];
            for (int i = 0; i < _plan.Count; i++)
            {
                used[_plan[i].Big]++;
                for (int j = i + 1; j < _plan.Count; j++)
                {
                    float d = Vector2.Distance(new Vector2(_plan[i].X, _plan[i].Z), new Vector2(_plan[j].X, _plan[j].Z));
                    Assert.GreaterOrEqual(d, LookLand2Rules.Room * 2f, "groups " + i + " and " + j + " overlap");
                    if (d < LookLand2Rules.Neighbour) Assert.AreNotEqual(_plan[i].Big, _plan[j].Big, "neighbours " + i + " and " + j + " both wear " + LookLand2Rules.Big[_plan[i].Big]);
                }
            }
            TestContext.WriteLine("uses per part " + string.Join(", ", used));
            foreach (int n in used) Assert.Greater(n, _plan.Count / 25, "one big part is hardly ever used");
        }

        [Test]
        public void TwoGroupsStandNearEveryOpenPoint()
        {
            Ready();
            int open = 0, served = 0, far = 0;
            for (float x = -WildsLayout.Outer; x <= WildsLayout.Outer; x += 30f)
                for (float z = -WildsLayout.Outer; z <= WildsLayout.Outer; z += 30f)
                {
                    if (!LookLand2Rules.InLands(x, z)) continue;
                    // Open land: nothing of the wilds grid, no place and no arena within 70 m, and 70 m inside the three lands.
                    if (_grid.Blocked(x, z, 70f) || !LookLand2Rules.Free(x, z, null, Wider(_places, 30f), Wider(_arenas, 60f))) continue;
                    if (!LookLand2Rules.InLands(x + 70f, z) || !LookLand2Rules.InLands(x - 70f, z) || !LookLand2Rules.InLands(x, z + 70f) || !LookLand2Rules.InLands(x, z - 70f)) continue;
                    open++;
                    int n = LookLand2Rules.Around(_plan, x, z, LookLand2Rules.Near);
                    if (n >= 2) served++;
                    if (n == 0) far++;
                }
            TestContext.WriteLine("open points " + open + ", with two groups within 160 m " + served + ", with none " + far);
            Assert.Greater(open, 400);
            Assert.AreEqual(0, far, "an open point sees no group at all");
            Assert.GreaterOrEqual(served, open * 0.99f, "too many open points see fewer than two groups");
        }

        private static List<WildsLayout.Reserved> Wider(List<WildsLayout.Reserved> list, float by)
        {
            List<WildsLayout.Reserved> wide = new List<WildsLayout.Reserved>();
            foreach (WildsLayout.Reserved r in list) wide.Add(new WildsLayout.Reserved(r.Point, r.Radius + by));
            return wide;
        }

        [Test]
        public void EveryGroupHoldsWhatItShould()
        {
            Ready();
            List<Land2Piece> pieces = new List<Land2Piece>();
            HashSet<Land2Ground> grounds = new HashSet<Land2Ground>();
            foreach (Land2Group g in _plan)
            {
                pieces.Clear();
                LookLand2Rules.Pieces(g, pieces);
                int[] roles = new int[5];
                foreach (Land2Piece p in pieces)
                {
                    roles[p.Role]++;
                    Assert.IsFalse(string.IsNullOrEmpty(p.Part) || string.IsNullOrEmpty(p.Style), "a piece without part or style in group " + g.Index);
                    Assert.LessOrEqual(Mathf.Sqrt(p.X * p.X + p.Z * p.Z), LookLand2Rules.Room, "a piece leaves the room of group " + g.Index);
                    Assert.Greater(Mathf.Min(p.Sx, Mathf.Min(p.Sy, p.Sz)), 0.2f);
                }
                Assert.AreEqual(1, roles[0]);
                Assert.That(roles[1], Is.InRange(2, 4));
                Assert.GreaterOrEqual(roles[2], 5);
                Assert.GreaterOrEqual(roles[3], 5);
                Assert.AreEqual(3, roles[4]);
                Assert.AreEqual(LookLand2Rules.Big[g.Big], pieces[0].Part);
                Assert.AreNotEqual(pieces[0].Part, pieces[1].Part, "the small brother repeats the big part");
                grounds.Add(g.Ground);
            }
            Assert.AreEqual(4, grounds.Count, "not every ground is used");
            for (int k = 0; k < LookLand2Rules.Big.Length; k++) Assert.Greater(LookLand2Rules.Solids(k).Length, 0);
        }

        [Test]
        public void ThePlanIsTheSameEveryTime()
        {
            Ready();
            List<Land2Group> again = LookLand2Rules.Plan(_grid.Blocked, _places, _arenas, 61724);
            Assert.AreEqual(_plan.Count, again.Count);
            for (int i = 0; i < again.Count; i++)
            {
                Assert.AreEqual(_plan[i].X, again[i].X);
                Assert.AreEqual(_plan[i].Big, again[i].Big);
                Assert.AreEqual(_plan[i].Ground, again[i].Ground);
            }
        }
    }
}
