using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The keep catalog (Resources/CrystalWar/keeps_catalog.json, KeepCatalog) and keep placement's pure rules
    /// (KeepPlacementRules): the shipped file reads strictly and validates, its ids are the save contract, a misspelled
    /// field or a broken keep is refused with a reason, every anchor lies in the outskirts band, the candidate plots come
    /// nearest the Turf first in a fixed order, and the clearance test works. Engine-free; Unity NOT RUN here.
    /// </summary>
    public sealed class CrystalWarCatalogTests
    {
        private static string Text() { return File.ReadAllText(CrystalWarSiegeBookTests.CatalogPath); }

        private static List<string> Errors(string json)
        {
            List<string> errors = new List<string>();
            KeepCatalog c = KeepCatalog.Read(json, "test.json", errors);
            if (c != null) c.Validate(null, null, null, errors);
            return errors;
        }

        [Test]
        public void TheShippedCatalogReadsStrictlyAndValidates()
        {
            List<string> errors = new List<string>();
            KeepCatalog c = KeepCatalog.Read(Text(), "keeps_catalog.json", errors);
            Assert.That(errors, Is.Empty, string.Join("\n", errors.ToArray()));
            Assert.That(c.Validate(null, null, null, errors), Is.True, string.Join("\n", errors.ToArray()));
            Assert.That(c.version, Is.EqualTo(KeepCatalog.CatalogVersion));
        }

        [Test]
        public void TheThreeKeepsKeepTheirSaveContract()
        {
            KeepCatalog c = CrystalWarSiegeBookTests.ReadCatalog();
            string[] ids = { "keep_ember_court", "keep_static_saints", "keep_brass_union" };
            string[] factions = { "ember_court", "static_saints", "brass_union" };
            string[] strains = { StrainRules.Chainflare, StrainRules.Overclock, StrainRules.EventHorizon };
            WarFamily[] families = { WarFamily.Ember, WarFamily.Storm, WarFamily.Void };
            string[] powers = { "Ember Chain", "Static Lance", "Gravity Well" };
            Assert.That(c.keeps.Count, Is.EqualTo(8), "the first three, then the five of LookKeepsTests");
            for (int i = 0; i < 3; i++)
            {
                KeepDefinition k = c.keeps[i];
                Assert.That(k.id, Is.EqualTo(ids[i]), "keep ids are saved: never rename one");
                Assert.That(k.faction, Is.EqualTo(factions[i]));
                Assert.That(k.strain, Is.EqualTo(strains[i]));
                Assert.That(k.Family, Is.EqualTo(families[i]));
                Assert.That(k.power, Is.EqualTo(powers[i]));
                Assert.That(k.Crew, Is.InRange(3, 12));
                Assert.That(c.IndexOf(k.id), Is.EqualTo(i));
            }
            Assert.That(c.Find("keep_nobody"), Is.Null);
        }

        [Test]
        public void AMisspelledFieldIsAnErrorNotADefault()
        {
            string broken = Text().Replace("\"pylons\": 3", "\"pylon\": 3");
            List<string> errors = Errors(broken);
            Assert.That(errors.Exists(e => e.Contains("unknown field 'pylon'")), Is.True, string.Join("\n", errors.ToArray()));
        }

        [Test]
        public void BrokenKeepsAreRefusedWithAReason()
        {
            string good = Text();
            string[][] cases =
            {
                new[] { "\"id\": \"keep_static_saints\"", "\"id\": \"keep_ember_court\"", "used twice" },
                new[] { "\"strain\": \"overclock\"", "\"strain\": \"overcharge\"", "not a reserved Strain" },
                new[] { "\"strain\": \"overclock\"", "\"strain\": \"chainflare\"", "belongs to another keep" },
                new[] { "\"family\": \"Storm\"", "\"family\": \"Glass\"", "belongs to the Storm family" },
                new[] { "\"family\": \"Void\"", "\"family\": \"Shadow\"", "family must be" },
                new[] { "\"pylons\": 3", "\"pylons\": 5", "pylons must be 3 or 4" },
                new[] { "\"title\": \"Cinderhall\"", "\"title\": \"Cinder\u2014hall\"", "dash" },
                new[] { "\"x\": -1180, \"z\": -1180", "\"x\": 10, \"z\": 20", "outskirts band" },
                new[] { "\"faction\": \"brass_union\"", "\"faction\": \"ember_court\"", "already holds a keep" },
                new[] { "\"version\": \"CW1\"", "\"version\": \"CW9\"", "version must be" },
                new[] { "{ \"role\": \"Heavy\", \"count\": 1 }", "{ \"role\": \"Sniper\", \"count\": 1 }", "garrison role" },
            };
            foreach (string[] c in cases)
            {
                Assert.That(good.Contains(c[0]), Is.True, "fixture text missing: " + c[0]);
                List<string> errors = Errors(good.Replace(c[0], c[1]));
                Assert.That(errors.Exists(e => e.Contains(c[2])), Is.True, c[2] + " expected in: " + string.Join("\n", errors.ToArray()));
            }
        }

        [Test]
        public void CrossReferencesAreCheckedWhenTheDatabasesAreGiven()
        {
            KeepCatalog c = CrystalWarSiegeBookTests.ReadCatalog();
            List<string> errors = new List<string>();
            Assert.That(c.Validate(new[] { "ember_court" }, new[] { "neon_jackal" }, new[] { "ember_crystal" }, errors), Is.False);
            Assert.That(errors.Exists(e => e.Contains("static_saints") && e.Contains("not a known faction")), Is.True);
            Assert.That(errors.Exists(e => e.Contains("shard_golem") && e.Contains("not a known species")), Is.True);
            Assert.That(errors.Exists(e => e.Contains("void_thread") && e.Contains("not a known material")), Is.True);
        }

        [Test]
        public void EveryAnchorLiesInTheOutskirtsBand()
        {
            Assert.That(KeepPlacementRules.InOutskirts(0f, 0f), Is.False, "the city centre");
            Assert.That(KeepPlacementRules.InOutskirts(1050f, 0f), Is.False, "just outside the Beltway");
            Assert.That(KeepPlacementRules.InOutskirts(1200f, 300f), Is.True);
            Assert.That(KeepPlacementRules.InOutskirts(1550f, 0f), Is.False, "too close to the map edge");
            Assert.That(KeepPlacementRules.InOutskirts(float.NaN, 1200f), Is.False);
            foreach (KeepDefinition k in CrystalWarSiegeBookTests.ReadCatalog().keeps)
                foreach (KeepAnchor a in k.anchors) Assert.That(KeepPlacementRules.InOutskirts(a.x, a.z), Is.True, k.id);
        }

        [Test]
        public void CandidatePlotsComeNearestTheTurfFirstInAFixedOrder()
        {
            KeepDefinition k = CrystalWarSiegeBookTests.ReadCatalog().Find("keep_ember_court");
            Vector3 turf = new Vector3(-537f, 0f, -562f);
            List<Vector3> a = KeepPlacementRules.Candidates(k.anchors, turf), b = KeepPlacementRules.Candidates(k.anchors, turf);
            Assert.That(a.Count, Is.GreaterThan(100));
            Assert.That(b.Count, Is.EqualTo(a.Count));
            HashSet<string> seen = new HashSet<string>();
            float previous = -1f;
            for (int i = 0; i < a.Count; i++)
            {
                Assert.That(a[i], Is.EqualTo(b[i]), "same order every time");
                Assert.That(KeepPlacementRules.InOutskirts(a[i].x, a[i].z), Is.True);
                Assert.That(seen.Add(Mathf.Round(a[i].x) + "," + Mathf.Round(a[i].z)), Is.True, "no plot twice");
                float d = Mathf.Sqrt((a[i].x - turf.x) * (a[i].x - turf.x) + (a[i].z - turf.z) * (a[i].z - turf.z));
                Assert.That(d, Is.GreaterThanOrEqualTo(previous - 1e-3f), "nearest the Turf first");
                previous = d;
            }
            Assert.That(KeepPlacementRules.Candidates(null, turf), Is.Empty);
        }

        [Test]
        public void TheClearanceTestFindsObstaclesInThePlot()
        {
            List<KeepDisc> discs = new List<KeepDisc>
            {
                new KeepDisc(new Vector3(1300f, 0f, 1300f), 10f, "far"),
                new KeepDisc(new Vector3(1230f, 0f, 1200f), 8f, "corner"),
            };
            Vector3 plot = new Vector3(1200f, 0f, 1200f);
            Assert.That(KeepPlacementRules.Blocked(plot, discs, 24f), Is.EqualTo(1), "30 m east: reaches the 24 m half plot");
            Assert.That(KeepPlacementRules.Blocked(plot, discs, 20f), Is.EqualTo(-1), "a smaller plot clears it");
            Assert.That(KeepPlacementRules.Blocked(plot, null, 24f), Is.EqualTo(-1));
            Vector3 c = KeepPlacementRules.Centroid((x, z) => x > 100f && x < 300f && z > -300f && z < -100f, 800f, 10f);
            Assert.That(c.x, Is.EqualTo(200f).Within(6f));
            Assert.That(c.z, Is.EqualTo(-200f).Within(6f));
            Assert.That(KeepPlacementRules.Centroid((x, z) => false, 800f, 10f), Is.EqualTo(Vector3.zero));
        }
    }
}
