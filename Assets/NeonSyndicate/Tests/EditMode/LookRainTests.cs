using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The rain: it never falls into a room, puddles fill and dry, storms are heavier and thunder comes late.</summary>
    public sealed class LookRainTests
    {
        /// <summary>A street at height 0 with a flat roof 6 m up over x 0 to 9, looked at cell by cell.</summary>
        private static float Street(float x, float z) { return x > 0f && x < 9f && z > -12f && z < 12f ? 6f : 0f; }

        private static LookRainGrid Map(float x, float z)
        {
            LookRainGrid g = new LookRainGrid();
            g.Move(x, z);
            Fill(g);
            return g;
        }

        private static int Fill(LookRainGrid g)
        {
            int looks = 0, slot;
            float x, z;
            while (!g.Full && g.Next(out slot, out x, out z)) { g.Set(slot, Street(x, z)); looks++; if (looks > 5000) break; }
            return looks;
        }

        [Test]
        public void UnknownPlacesCountAsRoofedSoNoDropFallsIntoARoom()
        {
            LookRainGrid g = new LookRainGrid();
            Assert.That(g.Covered(Vector3.zero), Is.True);
            g.Move(0f, 0f);
            Assert.That(g.Covered(Vector3.zero), Is.True);
            int slot;
            float x, z;
            Assert.That(g.Next(out slot, out x, out z), Is.True);
            Assert.That(Mathf.Abs(x) < 2f && Mathf.Abs(z) < 2f, Is.True, "the nearest cell comes first");
        }

        [Test]
        public void TheRoofIsDryBelowAndWetAbove()
        {
            LookRainGrid g = Map(-4f, 0f);
            Assert.That(g.Full, Is.True);
            Assert.That(g.Covered(new Vector3(4f, 1.7f, 0f)), Is.True);
            Assert.That(g.Covered(new Vector3(4f, 7.5f, 0f)), Is.False);
            Assert.That(g.Covered(new Vector3(-6f, 1.7f, 0f)), Is.False);
            Assert.That(g.Cover(new Vector3(4f, 1.7f, 0f)), Is.EqualTo(1f));
            Assert.That(g.Cover(new Vector3(-9f, 1.7f, 0f)), Is.EqualTo(0f));
            float door = g.Cover(new Vector3(0.1f, 1.7f, 0f));
            Assert.That(door > 0.2f && door < 0.8f, Is.True, "a doorway is half open");
        }

        [Test]
        public void WalkingOnlyLooksAtTheNewCellsAndKeepsTheRest()
        {
            LookRainGrid g = Map(-4f, 0f);
            for (int step = 1; step <= 60; step++)
            {
                g.Move(-4f + step * 0.6f, step * 0.35f);
                Assert.That(Fill(g), Is.LessThan(LookRainGrid.Size * 2 + 1));
                for (float x = -20f; x < 20f; x += 3.7f)
                {
                    float px = -4f + step * 0.6f + x, pz = step * 0.35f + x * 0.5f;
                    float cx = (Mathf.Floor(px / LookRainGrid.Cell) + 0.5f) * LookRainGrid.Cell, cz = (Mathf.Floor(pz / LookRainGrid.Cell) + 0.5f) * LookRainGrid.Cell;
                    Assert.That(g.At(px, pz), Is.EqualTo(Street(cx, cz)), "step " + step);
                }
            }
            Assert.That(g.At(500f, 0f), Is.EqualTo(LookRainGrid.Closed));
        }

        [Test]
        public void WaterRunsOffTheRoofEdgeOnly()
        {
            LookRainGrid g = Map(-4f, 0f);
            int found = 0;
            for (int i = 0; i < 620; i++)
            {
                Vector3 high, low;
                if (!g.Edge(i, 1.7f, out high, out low)) continue;
                found++;
                Assert.That(high.y, Is.EqualTo(6f));
                Assert.That(low.y, Is.EqualTo(0f));
                Assert.That(Street(high.x, high.z), Is.EqualTo(6f));
                Assert.That(Street(low.x, low.z), Is.EqualTo(0f));
                Assert.That(Vector3.Distance(new Vector3(high.x, 0f, high.z), new Vector3(low.x, 0f, low.z)), Is.LessThan(LookRainGrid.Cell + 0.01f));
            }
            Assert.That(found, Is.GreaterThan(10));
            Vector3 a, b;
            for (int i = 0; i < 620; i++) Assert.That(g.Edge(i, 60f, out a, out b), Is.False, "edges far below the eye are left alone");
        }

        [Test]
        public void PuddlesGrowInTheRainAndDryAfterwards()
        {
            float steady = 0f, storm = 0f, t = 0f;
            for (; t < 40f; t += 0.1f) { steady = LookRainRules.Fill(steady, 1f, 0f, 0.1f); storm = LookRainRules.Fill(storm, 1f, 1f, 0.1f); }
            Assert.That(steady > 0.3f && steady < 0.7f, Is.True, "not full after 40 seconds: " + steady);
            Assert.That(storm, Is.GreaterThan(steady));
            for (; t < 200f; t += 0.1f) { steady = LookRainRules.Fill(steady, 1f, 0f, 0.1f); storm = LookRainRules.Fill(storm, 1f, 1f, 0.1f); }
            Assert.That(steady, Is.EqualTo(0.72f).Within(0.01f));
            Assert.That(storm, Is.EqualTo(1f).Within(0.01f));
            float dry = storm;
            for (t = 0f; t < 60f; t += 0.1f) dry = LookRainRules.Fill(dry, 0f, 0f, 0.1f);
            Assert.That(dry > 0.6f && dry < storm, Is.True, "still wet a minute later");
            for (; t < 300f; t += 0.1f) dry = LookRainRules.Fill(dry, 0f, 0f, 0.1f);
            Assert.That(dry, Is.EqualTo(0f));
        }

        [Test]
        public void StormsAreHeavierAndThePresetsStayInBudget()
        {
            Assert.That(LookRainRules.Density(1f, 1f), Is.EqualTo(1f));
            Assert.That(LookRainRules.Density(1f, 0f), Is.LessThan(0.7f));
            Assert.That(LookRainRules.Density(0f, 1f), Is.EqualTo(0f));
            LookRainAmount medium = LookRainRules.Amount(GraphicsPreset.Medium), high = LookRainRules.Amount(GraphicsPreset.High), ultra = LookRainRules.Amount(GraphicsPreset.Ultra);
            Assert.That(medium.Quads < high.Quads && high.Quads < ultra.Quads, Is.True);
            Assert.That(ultra.Quads * 4, Is.LessThan(65000));
            Assert.That(ultra.Edges, Is.LessThanOrEqualTo(LookRainRules.MaxEdges));
            Assert.That(high.Rays, Is.LessThanOrEqualTo(32));
            for (float t = 0f; t < 500f; t += 3.3f)
            {
                float calm = LookRainRules.Wind(t, 0f).magnitude, wild = LookRainRules.Wind(t, 1f).magnitude;
                Assert.That(wild > calm && wild < 6f && calm > 0.05f, Is.True);
            }
        }

        [Test]
        public void DropsStayExactAfterHoursOfRain()
        {
            Vector3 moved = Vector3.zero, speed = new Vector3(2f, -9f, -1f);
            for (int i = 0; i < 20000; i++) moved = LookRainRules.Drift(moved, speed, LookRainRules.NearBox, 0.016f);
            Assert.That(moved.x >= 0f && moved.x <= LookRainRules.NearBox.x && moved.y >= 0f && moved.y <= LookRainRules.NearBox.y && moved.z >= 0f && moved.z <= LookRainRules.NearBox.z, Is.True);
        }

        [Test]
        public void ThunderComesLateAndFarStrikesAreSofter()
        {
            Assert.That(LookRainRules.StrikeDistance(0f), Is.EqualTo(LookRainRules.NearestStrike).Within(0.1f));
            Assert.That(LookRainRules.StrikeDistance(1f), Is.EqualTo(LookRainRules.FarthestStrike).Within(0.1f));
            Assert.That(LookRainRules.ThunderDelay(686f), Is.EqualTo(2f).Within(0.01f));
            Assert.That(LookRainRules.ThunderVolume(300f), Is.GreaterThan(LookRainRules.ThunderVolume(2000f)));
            Assert.That(LookRainRules.ThunderKind(300f), Is.EqualTo(0));
            Assert.That(LookRainRules.ThunderKind(2500f), Is.EqualTo(2));
            Assert.That(LookRainRules.Flicker(0f), Is.EqualTo(1f));
            Assert.That(LookRainRules.Flicker(0.10f), Is.GreaterThan(LookRainRules.Flicker(0.085f)), "it flickers");
            Assert.That(LookRainRules.Flicker(2f), Is.EqualTo(0f));
        }

        [Test]
        public void TheBoltReachesTheGroundAndItsArmsEnd()
        {
            Vector4[] p = new Vector4[LookRainRules.BoltPoints];
            Vector3 foot = new Vector3(100f, 2f, 300f);
            LookRainRules.Bolt(p, foot, 200f, Vector3.right, 5);
            Assert.That(Vector3.Distance(p[13], foot), Is.LessThan(0.01f));
            Assert.That(p[0].y, Is.GreaterThan(190f));
            Assert.That(p[13].w, Is.EqualTo(0f));
            Assert.That(p[19].w, Is.EqualTo(0f));
            Assert.That(p[25].w, Is.EqualTo(0f));
            for (int i = 0; i < p.Length; i++) Assert.That(float.IsNaN(p[i].x) || p[i].y < -40f, Is.False);
        }

        [Test]
        public void ARoofMufflesTheRainAndDrums()
        {
            Assert.That(LookRainRules.OpenSound(0f), Is.EqualTo(1f));
            Assert.That(LookRainRules.OpenSound(1f), Is.LessThan(0.4f));
            Assert.That(LookRainRules.RoofSound(0f, 1f, 1f), Is.EqualTo(0f));
            Assert.That(LookRainRules.RoofSound(1f, 1f, 1f), Is.GreaterThan(LookRainRules.RoofSound(1f, 1f, 0f)));
            float run = 0f;
            for (int i = 0; i < 100; i++) run = LookRainRules.RunOff(run, 1f, 0.1f);
            Assert.That(run, Is.EqualTo(1f));
            for (int i = 0; i < 100; i++) run = LookRainRules.RunOff(run, 0f, 0.1f);
            Assert.That(run > 0.5f && run < 1f, Is.True, "edges keep dripping after the rain");
        }
    }
}
