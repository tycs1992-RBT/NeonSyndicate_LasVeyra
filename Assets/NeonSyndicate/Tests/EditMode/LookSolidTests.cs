using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The solids of the drawn parts: legs and walls stop a body, arches stay open, leaves stay soft.</summary>
    public sealed class LookSolidTests
    {
        private static bool Inside(string part, Vector3 p)
        {
            foreach (Bounds b in LookSolidRules.Boxes(part)) if (b.Contains(p)) return true;
            return false;
        }

        [Test]
        public void ATowerStandsOnFourLegsWithOpenArchesAboveTheRailing()
        {
            Assert.IsTrue(Inside("spire_base", new Vector3(0.35f, 0.1f, 0.35f)));
            Assert.IsTrue(Inside("spire_base", new Vector3(-0.46f, 0.02f, 0.46f)), "the feet reach further than the legs");
            Assert.IsFalse(Inside("spire_base", new Vector3(0.12f, 0.05f, 0.345f)), "the arches are open down to the street");
            Assert.IsTrue(Inside("spire_base", new Vector3(0f, 0.05f, 0.345f)), "the middle post");
            Assert.IsTrue(Inside("spire_bay", new Vector3(0.12f, 0.1f, 0.345f)), "the railing of the storeys above");
            Assert.IsFalse(Inside("spire_base", new Vector3(0f, 0.3f, 0f)), "the middle of the tower");
        }

        [Test]
        public void WhatIsTakenAwayAlwaysHasASolidOfItsOwn()
        {
            foreach (string note in new[] { "spire_bay", "spire_base", "cluster", "solo", "rock", "outcrop", "cliff", "hoodoo", "tree" })
            {
                Assert.IsTrue(LookSolidRules.Carries(note), note);
                string part = note == "tree" ? "tree_1" : note.StartsWith("spire_") ? note : note + "_1";
                Assert.IsTrue(LookSolidRules.Boxes(part) != null || LookSolidRules.UsesMesh(part), part);
            }
            Assert.IsFalse(LookSolidRules.Carries("hall_window"), "walls keep their old solid");
        }

        [Test]
        public void PlantsAndTrimStaySoft()
        {
            foreach (string part in new[] { "bush_1", "ivywall_1", "ivyhang_2", "fern_1", "grass_1", "kerb", "plinth", "cornice", "quoin", "keel_roof", "cluster_column_x" })
                Assert.IsTrue(LookSolidRules.Boxes(part) == null, part);
            foreach (string part in new[] { "bush_1", "ivywall_1", "fern_1", "grass_1", "kerb", "plinth", "cornice", "quoin" })
                Assert.IsFalse(LookSolidRules.UsesMesh(part), part);
            Assert.IsFalse(LookSolidRules.Natural("cluster_column"));
            Assert.IsTrue(LookSolidRules.Natural("cluster_3"));
        }

        [Test]
        public void TrunksAreSlimAndStandAtTheRoot()
        {
            foreach (string part in new[] { "tree_1", "tree_2", "tree_3", "island", "jacaranda", "pine_1", "pine_2", "palm_1", "palm_2" })
            {
                Bounds[] b = LookSolidRules.Boxes(part);
                Assert.AreEqual(1, b.Length, part);
                Assert.IsTrue(b[0].size.x < 1f && b[0].size.z < 1f && b[0].min.y <= 0.01f, part);
                Assert.IsTrue(Mathf.Abs(b[0].center.x) < 0.25f && Mathf.Abs(b[0].center.z) < 0.25f, part);
            }
        }

        [Test]
        public void StreetFurnitureStandsOnTheGroundAndOnThePavingButNeverInTheAir()
        {
            CityLayout layout = LiveWorldLayout();
            int down = 0, up = 0;
            foreach (PropSpot p in layout.Props)
            {
                Vector3 q = layout.Stand(p.Pos);
                Assert.AreEqual(p.Pos.x, q.x);
                Assert.AreEqual(p.Pos.z, q.z);
                if (Mathf.Abs(p.Pos.y - CityLayout.CurbHeight) > 0.02f) { Assert.AreEqual(p.Pos.y, q.y); continue; }
                if (layout.RaisedAt(p.Pos)) { Assert.AreEqual(p.Pos.y, q.y); up++; }
                else { Assert.AreEqual(0f, q.y); down++; }
            }
            Assert.IsTrue(down > 1000, "most of the city has no raised pavement: " + down);
            Assert.IsTrue(up > 10, "pads and paved ways are raised: " + up);
        }

        private static CityLayout LiveWorldLayout()
        {
            CityLayout layout = new CityLayout(61724);
            layout.Generate();
            Assert.IsTrue(layout.ApplyProfile04O(CityRevision04O.GothicCivicH5, InhabitedCityBindings04C.Select(layout, InhabitedCityBindings04CTests.ReadCatalog())));
            return layout;
        }
    }
}
