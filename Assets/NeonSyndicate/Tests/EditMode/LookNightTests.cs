using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The pure rules of the night look and of the small things of the empty lands (F4).</summary>
    public class LookNightTests
    {
        [Test]
        public void EveryFamilyTurnsDarkAtNightAndLaysAPoolOfItsOwnColour()
        {
            foreach (string f in new[] { "ember", "storm", "void", "glass" })
            {
                NightFamilyLook look = LookNightRules.Family(f);
                Assert.That(look.Dark, Is.InRange(0.9f, 1f), f);
                Assert.Greater(look.Look.z, 0.5f, f + " keeps a heart");
                Assert.That(look.Look.w, Is.InRange(0.5f, 0.95f), f + " dies toward the tip but never to black");
                Assert.Greater(Mathf.Max(look.Pool.x, Mathf.Max(look.Pool.y, look.Pool.z)), 1f, f);
                Assert.AreEqual(f, LookNightRules.FamilyName(LookNightRules.FamilyIndex(f)));
            }
            Assert.Greater(LookNightRules.Family("ember").Pool.x, LookNightRules.Family("ember").Pool.z * 5f, "ember light is warm");
            Assert.Greater(LookNightRules.Family("void").Pool.z, LookNightRules.Family("void").Pool.y * 5f, "void light is violet");
            Assert.Greater(LookNightRules.Family("ember").Look.x, 0.5f, "ember has a crust");
            Assert.Greater(LookNightRules.Family("storm").Look.y, 0.5f, "storm has threads");
            Assert.AreEqual(0f, LookNightRules.Family("glass").Look.x + LookNightRules.Family("glass").Look.y);
        }

        [Test]
        public void AnUnknownStyleKeepsItsDayLook()
        {
            NightFamilyLook look = LookNightRules.Family("brass");
            Assert.AreEqual(0f, look.Dark);
            Assert.AreEqual(new Vector4(0f, 0f, 1f, 0f), look.Look, "the shader's own default");
            Assert.AreEqual(Vector3.zero, look.Pool);
        }

        [Test]
        public void TheMoonFillIsNothingByDayCoolAtNightAndGoneUnderARoof()
        {
            Assert.AreEqual(Vector4.zero, LookNightRules.Moon(0f, 0f));
            Assert.AreEqual(Vector4.zero, LookNightRules.Moon(0.2f, 0f), "dusk has light of its own");
            Vector4 full = LookNightRules.Moon(1f, 0f);
            Assert.AreEqual(LookNightRules.MoonFill.z, full.z, 1e-5f);
            Assert.Greater(full.z, full.x * 1.8f, "cool: far more blue than red");
            Assert.Less(full.z, 0.08f, "a fill, not a second day");
            Assert.AreEqual(Vector4.zero, LookNightRules.Moon(1f, 1f));
            float last = 0f;
            for (float n = 0f; n <= 1.001f; n += 0.05f)
            {
                float now = LookNightRules.Moon(n, 0f).y;
                Assert.GreaterOrEqual(now, last - 1e-6f, "never dims as the night deepens");
                last = now;
            }
        }

        [Test]
        public void TheFillNeverComesFromBelowTheGround()
        {
            Assert.Greater(LookNightRules.MoonFrom(new Vector3(0.6f, -0.8f, 0f)).y, 0.3f);
            Assert.AreEqual(1f, LookNightRules.MoonFrom(new Vector3(0.3f, 0.5f, -0.4f)).magnitude, 1e-4f);
            Assert.AreEqual(Vector3.up, LookNightRules.MoonFrom(new Vector3(0f, -1f, 0f)).normalized);
        }

        [Test]
        public void OnlyGrownCrystalsGlow()
        {
            Assert.IsTrue(LookNightRules.Glows("cluster_4"));
            Assert.IsTrue(LookNightRules.Glows("solo_9"));
            Assert.IsTrue(LookNightRules.Glows("wild_sprout_2"));
            Assert.IsFalse(LookNightRules.Glows("cluster"));
            Assert.IsFalse(LookNightRules.Glows("wild_column_1"));
            Assert.IsFalse(LookNightRules.Glows("rock_1"));
            Assert.IsFalse(LookNightRules.Glows(null));
        }

        [Test]
        public void TheNearestEightGetAPoolAndTheNinthFadesInWithoutAPop()
        {
            List<Vector4> spots = new List<Vector4>();
            for (int i = 0; i < 12; i++) spots.Add(new Vector4(3f + i * 4f, 0f, 0f, 2f));
            List<int> picks = new List<int>();
            List<float> dist = new List<float>();
            float cut = LookNightRules.Pick(Vector3.zero, spots, null, LookNightRules.MostPools, picks, dist);
            Assert.AreEqual(LookNightRules.MostPools, picks.Count);
            for (int i = 0; i < picks.Count; i++) Assert.AreEqual(i, picks[i], "nearest first");
            Assert.AreEqual(3f + 8 * 4f - 2f, cut, 1e-4f, "the ninth sets the cut");
            Assert.AreEqual(1f, LookNightRules.PoolFade(dist[0], cut), 1e-4f, "the nearest is drawn in full");
            Assert.Less(LookNightRules.PoolFade(dist[7], cut), 0.5f, "the last one kept is already faint");
            Assert.AreEqual(0f, LookNightRules.PoolFade(cut, cut), 1e-5f, "a crystal at the cut has no light to lose");

            // With few crystals the cut is how far pools are seen at all.
            spots.RemoveRange(3, 9);
            cut = LookNightRules.Pick(Vector3.zero, spots, null, LookNightRules.MostPools, picks, dist);
            Assert.AreEqual(3, picks.Count);
            Assert.AreEqual(LookNightRules.PoolSight, cut);
            Assert.AreEqual(0f, LookNightRules.PoolFade(LookNightRules.PoolSight + 5f, cut));
        }

        [Test]
        public void ACandidateListLimitsThePick()
        {
            List<Vector4> spots = new List<Vector4> { new Vector4(1f, 0f, 0f, 1f), new Vector4(5f, 0f, 0f, 1f), new Vector4(9f, 0f, 0f, 1f) };
            List<int> picks = new List<int>();
            List<float> dist = new List<float>();
            LookNightRules.Pick(Vector3.zero, spots, new List<int> { 2, 1 }, 8, picks, dist);
            Assert.AreEqual(new[] { 1, 2 }, picks.ToArray());
        }

        [Test]
        public void PoolAndSootReachStayInBounds()
        {
            Assert.AreEqual(1.2f, LookNightRules.PoolReach(0.1f));
            Assert.AreEqual(3f, LookNightRules.PoolReach(2f), 1e-5f);
            Assert.AreEqual(14f, LookNightRules.PoolReach(100f));
            Assert.That(LookNightRules.SootReach(0.9f), Is.InRange(1.5f, 2.5f));
            Assert.AreNotEqual(LookNightRules.Key(10f, 10f), LookNightRules.Key(-10f, 10f));
            Assert.AreEqual(LookNightRules.Key(1f, 1f), LookNightRules.Key(39f, 39f));
        }

        // ------------------------------------------------------------------ the empty lands

        private static List<WildDetail> PlanAll(int seed, out int sights, System.Predicate<Vector3> free = null)
        {
            List<WildDetail> all = new List<WildDetail>();
            sights = 0;
            int cells = LookWildRules.Cells;
            for (int cx = 0; cx < cells; cx++)
                for (int cz = 0; cz < cells; cz++)
                {
                    Vector3 sight;
                    LookWildRules.Plan(cx, cz, seed, free, free, all, out sight);
                    if (sight.y >= 0f) sights++;
                }
            return all;
        }

        [Test]
        public void TheSameSeedGivesTheSameLandAndAnotherSeedAnotherLand()
        {
            int a, b, c;
            List<WildDetail> one = PlanAll(61724, out a), two = PlanAll(61724, out b), other = PlanAll(7, out c);
            Assert.AreEqual(one.Count, two.Count);
            for (int i = 0; i < one.Count; i += 97)
            {
                Assert.AreEqual(one[i].Position, two[i].Position);
                Assert.AreEqual(one[i].Kind, two[i].Kind);
                Assert.AreEqual(one[i].Scale, two[i].Scale);
            }
            Assert.AreNotEqual(one[100].Position, other[100].Position);
        }

        [Test]
        public void EverythingLiesInTheWildsOnTheGroundAndNeverInTheSnow()
        {
            int sights;
            List<WildDetail> all = PlanAll(61724, out sights);
            Assert.Greater(sights, 1500, "a sight in nearly every square of the open land");
            Assert.Less(all.Count, 60000, "a bounded number of copies");
            int ruins = 0, sprouts = 0;
            foreach (WildDetail d in all)
            {
                Assert.AreEqual(0f, d.Position.y);
                Assert.Less(Mathf.Max(Mathf.Abs(d.Position.x), Mathf.Abs(d.Position.z)), WildsLayout.Outer + 12f);
                Assert.AreNotEqual(WildBiome.FrostTaiga, d.Biome);
                Assert.Greater(d.Scale, 0.1f);
                Assert.Less(d.Scale, 4.5f);
                Assert.IsNotNull(LookWildRules.Part(d));
                Assert.IsNotNull(LookWildRules.Style(d));
                if (d.Kind >= WildDetailKind.ColumnFallen) ruins++;
                if (d.Kind == WildDetailKind.Sprout) sprouts++;
            }
            Assert.That(ruins, Is.InRange(200, 1400), "ruins at a few hundred places");
            Assert.Greater(sprouts, ruins, "crystal is the common sight, the old kingdom the rare one");
        }

        [Test]
        public void ATakenPlaceGetsNothing()
        {
            int sights;
            List<WildDetail> none = PlanAll(61724, out sights, p => false);
            Assert.AreEqual(0, sights);
            Assert.AreEqual(0, none.Count);
            // Half the map taken: nothing may stand in that half.
            List<WildDetail> half = PlanAll(61724, out sights, p => p.x > 0f);
            Assert.Greater(sights, 500);
            foreach (WildDetail d in half) Assert.Greater(d.Position.x, -LookWildRules.SightRoom - 14f, d.Kind.ToString());
        }

        [Test]
        public void SproutsTakeTheShapeAndColourOfTheLandsFamily()
        {
            WildDetail d = new WildDetail { Kind = WildDetailKind.Sprout, Family = WarFamily.Ember, Scale = 2f };
            Assert.AreEqual("wild_sprout_1", LookWildRules.Part(d));
            Assert.AreEqual("ember", LookWildRules.Style(d));
            d.Family = WarFamily.Glass;
            Assert.AreEqual("wild_sprout_4", LookWildRules.Part(d));
            Assert.AreEqual("glass", LookWildRules.Style(d));
            Assert.IsTrue(LookNightRules.Glows(LookWildRules.Part(d)));
            Assert.AreEqual(Vector3.one * 2f, LookWildRules.Size(d), "a sprout's scale is its height");
        }

        [Test]
        public void OnlyWhatIsTallerThanAKneeStopsABody()
        {
            WildDetail d = new WildDetail { Kind = WildDetailKind.Sprout, Scale = 0.4f };
            Assert.AreEqual(0, LookWildRules.Boxes(d).Length);
            d.Scale = 1.8f;
            Assert.AreEqual(1, LookWildRules.Boxes(d).Length);
            foreach (WildDetailKind k in new[] { WildDetailKind.Clay, WildDetailKind.Track, WildDetailKind.Tuft, WildDetailKind.Pebbles })
                Assert.AreEqual(0, LookWildRules.Boxes(new WildDetail { Kind = k, Scale = 1.5f }).Length, k.ToString());
            foreach (WildDetailKind k in new[] { WildDetailKind.ColumnFallen, WildDetailKind.ColumnStump, WildDetailKind.Hand, WildDetailKind.Head })
            {
                Bounds[] boxes = LookWildRules.Boxes(new WildDetail { Kind = k, Scale = 1f });
                Assert.Greater(boxes.Length, 0, k.ToString());
                foreach (Bounds b in boxes) Assert.GreaterOrEqual(b.min.y, -0.0501f, "a box stands on the ground");
            }
        }

        [Test]
        public void EveryLandGetsAllItsKindsOfSight()
        {
            foreach (WildBiome b in new[] { WildBiome.ScrubSteppe, WildBiome.CrystalBarrens, WildBiome.HoodooBadlands, WildBiome.DuneSea })
            {
                bool[] seen = new bool[4];
                for (float r = 0.005f; r < 1f; r += 0.01f) seen[LookWildRules.SightKind(b, r)] = true;
                Assert.IsTrue(seen[0], b + " has ruins");
                Assert.IsTrue(seen[1], b + " has groves");
                Assert.IsTrue(seen[3], b + " has trails");
                Assert.AreEqual(b != WildBiome.DuneSea, seen[2], b + ": clay pans lie everywhere but in the dunes");
            }
            Assert.IsFalse(LookWildRules.Land(WildBiome.FrostTaiga));
        }

        [Test]
        public void ATrailStepIsAStepInTheCompassDirection()
        {
            Assert.AreEqual(3f, LookWildRules.Turn(0f, 3f).z, 1e-4f, "0 degrees is north");
            Assert.AreEqual(3f, LookWildRules.Turn(90f, 3f).x, 1e-4f, "90 degrees is east");
        }
    }
}
