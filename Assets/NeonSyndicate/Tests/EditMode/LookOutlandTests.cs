using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The outland houses: every part has its file, crowns never repeat beside each other, roofs keep their pitch, and nothing new and solid stands in the middle of a site.</summary>
    public class LookOutlandTests
    {
        private static readonly OutRect InnMain = new OutRect(1300f, -392f, 1332f, -305f, 7.15f);
        private static readonly OutRect InnSide = new OutRect(1262f, -392f, 1300f, -376f, 6.65f);
        private static readonly OutRect North = new OutRect(450f, 1485f, 490f, 1490f, 6.15f);
        private static readonly OutRect West = new OutRect(450f, 1450f, 455f, 1485f, 4.65f);
        private static readonly OutRect East = new OutRect(485f, 1458f, 490f, 1485f, 3.35f);

        private static List<OutPiece> Inn(float lower = 0f)
        {
            List<OutPiece> p = new List<OutPiece>();
            OutRect a = InnMain, b = InnSide;
            a.Top -= lower; b.Top -= lower;
            LookOutlandRules.Wayhouse(a, b, 1290f, -350f, p);
            return p;
        }

        private static List<OutPiece> Ruin()
        {
            List<OutPiece> p = new List<OutPiece>();
            LookOutlandRules.Manor(North, West, East, 470f, 1470f, p);
            return p;
        }

        private static int Count(List<OutPiece> pieces, string part)
        {
            int n = 0;
            foreach (OutPiece p in pieces) if (p.Part == part) n++;
            return n;
        }

        [Test]
        public void EveryPartHasItsFile()
        {
            string folder = Path.Combine(Directory.GetCurrentDirectory(), "Assets", "NeonSyndicate", "Resources", "Look", "Kit");
            if (!Directory.Exists(folder)) Assert.Ignore("No kit folder here.");
            foreach (string part in LookOutlandRules.Parts)
            {
                FileInfo f = new FileInfo(Path.Combine(folder, part + ".bytes"));
                Assert.IsTrue(f.Exists, part);
                Assert.Less(f.Length, 1024 * 1024, part);
            }
        }

        [Test]
        public void OnlyLowFlatBoxesGetACrown()
        {
            Assert.IsTrue(LookOutlandRules.Crownable(3.4f, true));
            Assert.IsTrue(LookOutlandRules.Crownable(4.5f, true));
            Assert.IsFalse(LookOutlandRules.Crownable(4.6f, true));
            Assert.IsFalse(LookOutlandRules.Crownable(3.4f, false));
            Assert.IsFalse(LookOutlandRules.Crownable(14f, true));
        }

        [Test]
        public void NoTwoNeighboursWearTheSameCrownAndAllSixAreWorn()
        {
            HashSet<OutCrown> seen = new HashSet<OutCrown>();
            for (int run = 0; run < 40; run++)
            {
                List<float> x = new List<float>(), z = new List<float>();
                List<int> seed = new List<int>();
                // Rows of boxes 18 m apart, like the trailer park, with every seed pattern, also all the same.
                for (int i = 0; i < 12; i++) { x.Add((i % 6) * 18f); z.Add((i / 6) * 22f); seed.Add(run % 4 == 0 ? 7 : 40 + i * (run + 1)); }
                OutCrown[] kinds = LookOutlandRules.Crowns(x, z, seed);
                OutCrown[] again = LookOutlandRules.Crowns(x, z, seed);
                for (int i = 0; i < kinds.Length; i++)
                {
                    Assert.AreEqual(kinds[i], again[i]);
                    seen.Add(kinds[i]);
                    for (int j = 0; j < i; j++)
                    {
                        float d = Mathf.Sqrt((x[i] - x[j]) * (x[i] - x[j]) + (z[i] - z[j]) * (z[i] - z[j]));
                        if (d < LookOutlandRules.Neighbour) Assert.AreNotEqual(kinds[i], kinds[j], "run " + run + " boxes " + i + " and " + j);
                    }
                }
            }
            Assert.AreEqual(6, seen.Count);
        }

        [Test]
        public void RoofsCoverTheirBoxAndKeepTheirPitch()
        {
            OutRect[] rects = { new OutRect(0f, 0f, 5f, 14f, 3.4f), InnMain, InnSide, new OutRect(0f, 0f, 9f, 9f, 4f), new OutRect(-20f, 5f, 40f, 30f, 4f) };
            foreach (OutRect r in rects)
            {
                List<OutPiece> p = new List<OutPiece>();
                int n = LookOutlandRules.Roofs(r, "out_roof", p);
                Assert.AreEqual(n, p.Count);
                float covered = 0f;
                foreach (OutPiece roof in p)
                {
                    Assert.AreEqual(roof.Sy, roof.Sz, 1e-5f, "span and height scale together");
                    Assert.LessOrEqual(roof.Sz * 10f, 14.5f, "no span wider than a steep roof can carry");
                    Assert.AreEqual(r.Top, roof.Y, 1e-5f);
                    Assert.IsTrue(roof.X > r.X0 && roof.X < r.X1 && roof.Z > r.Z0 && roof.Z < r.Z1);
                    covered += roof.Sx * 10f * roof.Sz * 10f;
                }
                Assert.AreEqual(r.Width * r.Depth, covered, 0.01f * r.Width * r.Depth);
            }
        }

        [Test]
        public void EveryCrownFitsItsBox()
        {
            OutRect box = new OutRect(-1272f, -745f, -1267f, -731f, 3.55f);
            foreach (OutCrown kind in new[] { OutCrown.Steep, OutCrown.Broken, OutCrown.Crystal, OutCrown.Bell, OutCrown.Lantern, OutCrown.Turf })
            {
                for (int seed = 40; seed < 50; seed++)
                {
                    List<OutPiece> p = new List<OutPiece>();
                    LookOutlandRules.Crown(box, kind, seed, p);
                    Assert.GreaterOrEqual(p.Count, 1, kind.ToString());
                    foreach (OutPiece piece in p)
                    {
                        Assert.Contains(piece.Part, LookOutlandRules.Parts);
                        Assert.IsFalse(piece.Ground);
                        Assert.IsTrue(piece.X >= box.X0 && piece.X <= box.X1 && piece.Z >= box.Z0 && piece.Z <= box.Z1, kind + " leaves its box");
                        Assert.GreaterOrEqual(piece.Y, box.Top - 0.2f);
                    }
                    Assert.Greater(LookOutlandRules.Outline(p), box.Top + 0.7f, kind + " hides the flat top");
                }
            }
        }

        [Test]
        public void TheWayhouseHasAllItsPieces()
        {
            foreach (float lower in new[] { 0f, 3f })
            {
                List<OutPiece> p = Inn(lower);
                Assert.AreEqual(1, Count(p, "out_tower"));
                Assert.AreEqual(1, Count(p, "out_board"));
                Assert.AreEqual(1, Count(p, "out_quartz"));
                Assert.AreEqual(1, Count(p, "out_roof_broken"));
                Assert.GreaterOrEqual(Count(p, "out_roof"), 8);
                Assert.GreaterOrEqual(Count(p, "out_gallery"), 12);
                Assert.GreaterOrEqual(Count(p, "out_chimney"), 3);
                Assert.GreaterOrEqual(Count(p, "out_flags"), 9);
                foreach (OutPiece piece in p)
                {
                    Assert.Contains(piece.Part, LookOutlandRules.Parts);
                    // The gallery stands on the yard face of the main wing, clear of the side wing and of the tower.
                    if (piece.Part == "out_gallery") { Assert.AreEqual(1300f, piece.X, 0.01f); Assert.Greater(piece.Z, -376f + 1.5f); Assert.Less(piece.Z, -305f - 4f); Assert.AreEqual(-90f, piece.Yaw, 0.01f); }
                    if (piece.Part == "out_tower") { Assert.AreEqual(1300f, piece.X, 0.01f); Assert.AreEqual(-305f, piece.Z, 0.01f); Assert.GreaterOrEqual(piece.Sy * 14.9f, 14f); }
                    if (piece.Part == "out_quartz") Assert.GreaterOrEqual(piece.Sy * 9.6f, 9f);
                }
            }
        }

        [Test]
        public void NothingNewAndSolidStandsInTheMiddleOfASite()
        {
            Assert.GreaterOrEqual(LookOutlandRules.Clearance(Inn(), 1290f, -350f), LookOutlandRules.Clear);
            List<OutPiece> ruin = Ruin();
            Assert.GreaterOrEqual(LookOutlandRules.Clearance(ruin, 470f, 1470f), LookOutlandRules.Clear);
            // Everything else of the ruin with a solid stands on a wall that was solid before.
            foreach (OutPiece p in ruin)
            {
                if (p.Ground || LookOutlandRules.Solids(p.Part).Length == 0) continue;
                bool onWall = false;
                foreach (OutRect w in new[] { North, West, East }) onWall |= p.X >= w.X0 && p.X <= w.X1 && p.Z >= w.Z0 && p.Z <= w.Z1;
                Assert.IsTrue(onWall, p.Part);
            }
            foreach (OutPiece p in Inn())
            {
                if (p.Ground || LookOutlandRules.Solids(p.Part).Length == 0) continue;
                bool onHouse = false;
                foreach (OutRect w in new[] { InnMain, InnSide }) onHouse |= p.X >= w.X0 && p.X <= w.X1 && p.Z >= w.Z0 && p.Z <= w.Z1;
                Assert.IsTrue(onHouse, p.Part);
            }
        }

        [Test]
        public void EachSiteShowsAnOutlineAboveEightMetres()
        {
            Assert.Greater(LookOutlandRules.Outline(Inn()), 14f);
            Assert.Greater(LookOutlandRules.Outline(Inn(3f)), 14f);
            float ruin = LookOutlandRules.Outline(Ruin());
            Assert.Greater(ruin, 8f);
            Assert.Less(ruin, 13f);
        }

        [Test]
        public void SolidsAreSimpleAndTheSoftThingsHaveNone()
        {
            foreach (string part in new[] { "out_gallery", "out_board", "out_flags", "out_ivy", "out_lantern" }) Assert.AreEqual(0, LookOutlandRules.Solids(part).Length, part);
            foreach (string part in new[] { "out_roof", "out_roof_low", "out_roof_broken", "out_turf", "out_tower", "out_gable", "out_lancet", "out_arch", "out_stair", "out_quartz" }) Assert.Greater(LookOutlandRules.Solids(part).Length, 0, part);
            // A fighter and a bike pass under the arch: nothing of it is lower than four metres between the piers.
            foreach (OutSolid s in LookOutlandRules.Solids("out_arch"))
                if (Mathf.Abs(s.X) < 2f) Assert.GreaterOrEqual(s.Y - s.Sy * 0.5f, 4f);
        }
    }
}
