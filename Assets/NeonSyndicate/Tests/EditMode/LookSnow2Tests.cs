using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The snow land: the part files keep their limits, and the groups stand legal, varied and close enough on the real city.</summary>
    public class LookSnow2Tests
    {
        private static CityLayout _city;
        private static WildsLayout.Grid _grid;
        private static List<WildsLayout.Reserved> _places;
        private static List<Snow2Group> _plan;

        private static void Ready()
        {
            if (_plan != null) return;
            _city = new CityLayout(61724);
            _city.Generate();
            _grid = WildsLayout.Obstacles(_city, null);
            _places = new List<WildsLayout.Reserved>();
            foreach (SpecialSite s in _city.Sites) _places.Add(new WildsLayout.Reserved(s.Position, s.Radius));
            // A stand-in for a hidden place the running game would report.
            _places.Add(new WildsLayout.Reserved(new Vector3(-400f, 0f, 1300f), 12f));
            _plan = LookSnow2Rules.Plan(_grid.Blocked, _places, _city.PineSpots, 61724);
        }

        /// <summary>Triangles of every level of an LKM1 file.</summary>
        private static int[] Triangles(string file)
        {
            byte[] d = File.ReadAllBytes(file);
            int at = 8, levels = BitConverter.ToInt32(d, 4);
            int[] tris = new int[levels];
            for (int l = 0; l < levels; l++)
            {
                int vertices = BitConverter.ToInt32(d, at), slots = BitConverter.ToInt32(d, at + 4), total = 0;
                at += 8;
                for (int s = 0; s < slots; s++)
                {
                    at += 4 + BitConverter.ToInt32(d, at);
                    total += BitConverter.ToInt32(d, at + 4);
                    at += 8;
                }
                at += vertices * 24 + total * 4;
                tris[l] = total / 3;
            }
            return tris;
        }

        [Test]
        public void PartFilesKeepTheirLimits()
        {
            string folder = Path.Combine(Directory.GetCurrentDirectory(), "Assets", "NeonSyndicate", "Resources", "Look", "Kit");
            if (!Directory.Exists(folder)) Assert.Ignore("No kit folder here.");
            List<string> parts = new List<string>(LookSnow2Rules.Big);
            parts.AddRange(LookSnow2Rules.Drifts);
            foreach (string part in parts)
            {
                string file = Path.Combine(folder, part + ".bytes");
                Assert.IsTrue(File.Exists(file), part + " is missing");
                Assert.Less(new FileInfo(file).Length, 1000000, part);
                int[] tris = Triangles(file);
                Assert.AreEqual(3, tris.Length, part);
                Assert.LessOrEqual(tris[0], 1500, part + " near");
                Assert.LessOrEqual(tris[2], 200, part + " far");
            }
        }

        [Test]
        public void EveryBigPartHasASolid()
        {
            foreach (string part in LookSnow2Rules.Big) Assert.IsNotNull(LookSolidRules.Boxes(part), part);
            foreach (string part in LookSnow2Rules.Drifts) Assert.IsNull(LookSolidRules.Boxes(part), part);
        }

        [Test]
        public void GroupsStandOnFreeSnow()
        {
            Ready();
            Assert.GreaterOrEqual(_plan.Count, 40);
            Assert.LessOrEqual(_plan.Count, LookSnow2Rules.MaxGroups);
            foreach (Snow2Group g in _plan)
            {
                Assert.IsTrue(CityLayout.IsSnowGround(g.X, g.Z), "group " + g.Index + " is off the snow");
                Assert.IsTrue(LookSnow2Rules.Free(g.X, g.Z, _grid.Blocked, _places, _city.PineSpots), "group " + g.Index);
                Assert.IsFalse(_city.NearAnyRoad(new Vector3(g.X, 0f, g.Z), LookSnow2Rules.Room), "group " + g.Index + " touches a road");
                foreach (WildsLayout.Reserved f in LookSnow2Rules.Fixed)
                    Assert.Greater(MathUtil.FlatDistance(f.Point, new Vector3(g.X, 0f, g.Z)), f.Radius, "group " + g.Index + " stands in a fixed place");
                Assert.GreaterOrEqual(LookSnow2Rules.Nearest(_plan, g.X, g.Z, g.Index), LookSnow2Rules.FillGap - 0.01f, "group " + g.Index + " crowds another");
            }
        }

        [Test]
        public void ThePinesAreLeftAlone()
        {
            Ready();
            Assert.AreEqual(565, _city.PineSpots.Count, "the list of pines changed");
            foreach (Snow2Group g in _plan) Assert.IsFalse(LookSnow2Rules.NearPine(g.X, g.Z, _city.PineSpots, LookSnow2Rules.PineClear), "group " + g.Index);
        }

        [Test]
        public void NeighboursNeverShareABigPart()
        {
            Ready();
            int[] used = new int[LookSnow2Rules.Big.Length];
            for (int i = 0; i < _plan.Count; i++)
            {
                used[_plan[i].Big]++;
                for (int j = 0; j < i; j++)
                {
                    float dx = _plan[i].X - _plan[j].X, dz = _plan[i].Z - _plan[j].Z;
                    if (dx * dx + dz * dz < LookSnow2Rules.Neighbour * LookSnow2Rules.Neighbour) Assert.AreNotEqual(_plan[i].Big, _plan[j].Big, "groups " + j + " and " + i);
                }
            }
            for (int k = 0; k < used.Length; k++) Assert.Greater(used[k], 2, LookSnow2Rules.Big[k] + " is hardly used");
        }

        [Test]
        public void TwoGroupsAreInViewFromTheOpenSnow()
        {
            Ready();
            int open = 0, two = 0;
            for (float z = LookSnow2Rules.South; z <= WildsLayout.Outer; z += LookSnow2Rules.FillStep)
                for (float x = -WildsLayout.Outer; x <= WildsLayout.Outer; x += LookSnow2Rules.FillStep)
                {
                    if (!LookSnow2Rules.Free(x, z, _grid.Blocked, _places, _city.PineSpots)) continue;
                    open++;
                    int n = LookSnow2Rules.Around(_plan, x, z, LookSnow2Rules.Near);
                    Assert.GreaterOrEqual(n, 1, "nothing in view at " + x + ", " + z);
                    if (n >= 2) two++;
                }
            Assert.Greater(open, 500);
            Assert.GreaterOrEqual(two, open * 0.97f, two + " of " + open + " open points see two groups");
        }

        [Test]
        public void TheCopiesStayUnderTheLimit()
        {
            Ready();
            List<Snow2Piece> pieces = new List<Snow2Piece>();
            int copies = 0;
            foreach (Snow2Group g in _plan)
            {
                pieces.Clear();
                LookSnow2Rules.Pieces(g, pieces);
                Assert.LessOrEqual(pieces.Count, LookSnow2Rules.MaxPieces);
                Assert.AreEqual(0, pieces[0].Role);
                Assert.AreEqual(LookSnow2Rules.Big[g.Big], pieces[0].Part);
                foreach (Snow2Piece p in pieces)
                {
                    Assert.LessOrEqual(Mathf.Sqrt(p.X * p.X + p.Z * p.Z), LookSnow2Rules.Room + 1.1f, p.Part);
                    if (p.Role == 1 && p.Part.StartsWith("snow2_", StringComparison.Ordinal)) Assert.AreNotEqual(LookSnow2Rules.Big[g.Big], p.Part, "the small brother is the big part again");
                }
                copies += pieces.Count;
            }
            Assert.LessOrEqual(copies, LookSnow2Rules.MaxCopies);
        }

        [Test]
        public void ThePlanIsTheSameEveryTime()
        {
            Ready();
            List<Snow2Group> again = LookSnow2Rules.Plan(_grid.Blocked, _places, _city.PineSpots, 61724);
            Assert.AreEqual(_plan.Count, again.Count);
            for (int i = 0; i < again.Count; i++)
            {
                Assert.AreEqual(_plan[i].X, again[i].X);
                Assert.AreEqual(_plan[i].Z, again[i].Z);
                Assert.AreEqual(_plan[i].Big, again[i].Big);
            }
        }
    }
}
