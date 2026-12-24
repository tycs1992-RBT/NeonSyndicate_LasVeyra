using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The paths of the flying life (SkyLifeRules): rays never fly lower than 8 m over their ground, never through
    /// their landmark and never into each other; the drifter crosses near the middle of the map in its height band,
    /// first within two minutes and then every five; moths come back after a fright. Pure, offline.
    /// </summary>
    public sealed class SkyLifeTests
    {
        private static RayFlock Sample(int land, bool sweep)
        {
            Vector3 centre = new Vector3(120f + land * 40f, 3f + land, -80f + land * 25f);
            RayFlock f = SkyLifeRules.Flock(land, centre, 14f + land * 3f, 20f + land * 12f);
            if (sweep)
            {
                // A road that passes the landmark 90 m to its side, a little higher than its foot.
                Vector3 a = centre + new Vector3(-140f, 2f, 90f + land * 6f), b = centre + new Vector3(150f, 4f, 95f);
                Assert.That(SkyLifeRules.SetSweep(ref f, a, b), Is.True, "the sample road must be accepted");
            }
            return f;
        }

        [Test]
        public void Budget_and_flock_sizes_follow_the_design()
        {
            Assert.That(SkyLifeRules.MaxFlyers, Is.EqualTo(40));
            Assert.That(SkyLifeRules.MaxMoths, Is.EqualTo(24));
            int all = 0;
            for (int land = 0; land < 7; land++)
            {
                int n = SkyLifeRules.FlockSize(land);
                Assert.That(n, Is.InRange(5, 9));
                all += n;
                RayFlock f = Sample(land, false);
                Assert.That(f.Height, Is.InRange(SkyLifeRules.OrbitLow, SkyLifeRules.OrbitHigh));
                Assert.That(f.Radius, Is.GreaterThan(f.Keep + 8f));
                for (int i = 0; i < n; i++) Assert.That(SkyLifeRules.Span(land, i), Is.InRange(3f, 5f), "a ray is 3 to 5 m across");
            }
            Assert.That(all, Is.GreaterThanOrEqualTo(40), "the flocks together can fill the forty");
        }

        [Test]
        public void Rays_stay_over_the_floor_out_of_the_landmark_and_apart()
        {
            for (int land = 0; land < 7; land++)
            {
                for (int pass = 0; pass < 2; pass++)
                {
                    RayFlock f = Sample(land, pass == 1);
                    float floor = SkyLifeRules.Ground(f) + SkyLifeRules.FloorClear - 0.01f, cycle = SkyLifeRules.Cycle(f);
                    Vector3[] at = new Vector3[f.Count];
                    for (float t = 0f; t < cycle * 2.2f; t += 0.37f)
                    {
                        for (int i = 0; i < f.Count; i++)
                        {
                            Vector3 p = SkyLifeRules.Ray(f, i, t);
                            at[i] = p;
                            Assert.That(p.y, Is.GreaterThanOrEqualTo(floor), "land " + land + " ray " + i + " too low at " + t);
                            float dx = p.x - f.Centre.x, dz = p.z - f.Centre.z;
                            Assert.That(Mathf.Sqrt(dx * dx + dz * dz), Is.GreaterThanOrEqualTo(f.Keep - 0.01f), "land " + land + " ray " + i + " in the landmark at " + t);
                            Assert.That(float.IsNaN(p.x) || float.IsNaN(p.y) || float.IsNaN(p.z), Is.False);
                        }
                        for (int i = 0; i < f.Count; i++)
                            for (int j = i + 1; j < f.Count; j++)
                                Assert.That((at[i] - at[j]).magnitude, Is.GreaterThan(4f), "land " + land + " rays " + i + " and " + j + " too close at " + t);
                    }
                }
            }
        }

        [Test]
        public void On_the_circle_the_flock_keeps_its_band_and_a_sweep_comes_down_to_fifteen_metres()
        {
            for (int land = 0; land < 7; land++)
            {
                RayFlock f = Sample(land, true);
                float cycle = SkyLifeRules.Cycle(f), lowest = float.MaxValue;
                bool overRoad = false;
                for (float t = 0f; t < cycle; t += 0.25f)
                {
                    Vector3 p = SkyLifeRules.Lead(f, t);
                    float over = p.y - f.Centre.y;
                    if (SkyLifeRules.SweepShare(f, t) <= 0f) Assert.That(over, Is.InRange(SkyLifeRules.OrbitLow, SkyLifeRules.OrbitHigh));
                    if (SkyLifeRules.SweepShare(f, t) > 0.999f)
                    {
                        lowest = Mathf.Min(lowest, p.y - Mathf.Lerp(f.SweepA.y, f.SweepB.y, 0.5f));
                        if (SkyLifeRules.SegmentDistance(p, f.SweepA, f.SweepB) < 1f) overRoad = true;
                    }
                }
                Assert.That(lowest, Is.InRange(SkyLifeRules.SweepHeight - 3f, SkyLifeRules.SweepHeight + 3f), "land " + land);
                Assert.That(overRoad, Is.True, "the sweep follows the road");
            }
        }

        [Test]
        public void The_path_has_no_jump_where_a_sweep_begins_and_ends()
        {
            for (int land = 0; land < 7; land++)
            {
                RayFlock f = Sample(land, true);
                float cycle = SkyLifeRules.Cycle(f);
                Vector3 before = SkyLifeRules.Ray(f, 3, 0f);
                for (float t = 0.05f; t < cycle * 2.05f; t += 0.05f)
                {
                    Vector3 p = SkyLifeRules.Ray(f, 3, t);
                    Assert.That((p - before).magnitude, Is.LessThan(2.6f), "land " + land + " jumps at " + t);
                    before = p;
                    Vector3 h = SkyLifeRules.Heading(f, 3, t);
                    Assert.That(h.magnitude, Is.InRange(0.99f, 1.01f));
                    Assert.That(SkyLifeRules.Beat(f, 3, t), Is.InRange(0f, 1f));
                }
            }
        }

        [Test]
        public void A_road_through_the_landmark_or_too_short_is_refused()
        {
            RayFlock f = Sample(2, false);
            Assert.That(SkyLifeRules.SetSweep(ref f, f.Centre + new Vector3(-100f, 0f, 5f), f.Centre + new Vector3(100f, 0f, 5f)), Is.False);
            Assert.That(SkyLifeRules.SetSweep(ref f, f.Centre + new Vector3(80f, 0f, 80f), f.Centre + new Vector3(100f, 0f, 80f)), Is.False);
            Assert.That(f.HasSweep, Is.False);
            Assert.That(SkyLifeRules.SweepShare(f, 12f), Is.EqualTo(0f));
        }

        [Test]
        public void The_drifter_crosses_near_the_middle_in_its_band_every_five_minutes()
        {
            Vector3 middle = new Vector3(0f, 2f, 0f);
            Vector3[] players = { Vector3.zero, new Vector3(900f, 0f, -1200f), new Vector3(-150f, 0f, 60f) };
            float[] views = { 800f, 1400f, 2200f };
            for (int v = 0; v < views.Length; v++)
            {
                float half = SkyLifeRules.DrifterHalf(views[v]);
                Assert.That(half, Is.LessThanOrEqualTo(Mathf.Max(views[v], 700f)));
                for (int k = 0; k < players.Length; k++)
                {
                    for (int n = 0; n < 9; n++)
                    {
                        float mid = SkyLifeRules.DrifterFirstMiddle + n * SkyLifeRules.DrifterPeriod;
                        DrifterSpot s = SkyLifeRules.Drifter(mid, middle, players[k], half);
                        Assert.That(s.Visible, Is.True);
                        Assert.That(s.Crossing, Is.EqualTo(n));
                        Assert.That(Mathf.Abs(s.Along), Is.LessThan(0.001f));
                        float dx = s.Position.x - middle.x, dz = s.Position.z - middle.z;
                        Assert.That(Mathf.Sqrt(dx * dx + dz * dz), Is.LessThanOrEqualTo(SkyLifeRules.MiddleReach), "crossing " + n + " misses the middle");
                        // From one edge of the map to the other, at a steady pace, inside the height band.
                        DrifterSpot a = SkyLifeRules.Drifter(Mathf.Max(mid - SkyLifeRules.DrifterCross * 0.49f, 0f), middle, players[k], half);
                        DrifterSpot b = SkyLifeRules.Drifter(mid + SkyLifeRules.DrifterCross * 0.49f, middle, players[k], half);
                        Assert.That(a.Visible && b.Visible, Is.True);
                        Vector3 flat = b.Position - a.Position;
                        flat.y = 0f;
                        Assert.That(flat.magnitude, Is.GreaterThan(half * (b.Along - a.Along) * 0.999f));
                        Assert.That(b.Along - a.Along, Is.GreaterThan(n == 0 ? 1.7f : 1.9f), "from one edge of sight to the other");
                        Assert.That(Vector3.Dot(flat.normalized, s.Forward), Is.GreaterThan(0.999f));
                        for (float t = -99f; t <= 99f; t += 9f)
                        {
                            float y = SkyLifeRules.Drifter(mid + t, middle, players[k], half).Position.y - middle.y;
                            Assert.That(y, Is.InRange(SkyLifeRules.DrifterLow, SkyLifeRules.DrifterHigh));
                        }
                    }
                }
            }
        }

        [Test]
        public void The_first_crossing_is_in_the_sky_from_the_first_second_and_it_calls_once()
        {
            float half = SkyLifeRules.DrifterHalf(1400f);
            Assert.That(SkyLifeRules.DrifterFirstMiddle, Is.LessThan(120f), "overhead within two minutes");
            Assert.That(SkyLifeRules.Drifter(0f, Vector3.zero, Vector3.zero, half).Visible, Is.True);
            Assert.That(SkyLifeRules.Drifter(1f, Vector3.zero, Vector3.zero, half).Crossing, Is.EqualTo(0));
            int calls = 0, seen = 0, gone = 0;
            float before = SkyLifeRules.Drifter(0f, Vector3.zero, Vector3.zero, half).Along;
            int crossing = 0;
            for (float t = 0.5f; t < SkyLifeRules.DrifterPeriod * 3f; t += 0.5f)
            {
                DrifterSpot s = SkyLifeRules.Drifter(t, Vector3.zero, Vector3.zero, half);
                if (s.Crossing != crossing) { crossing = s.Crossing; before = -1f; }
                if (s.Visible) { seen++; if (SkyLifeRules.CallDue(before, s.Along)) calls++; before = s.Along; }
                else gone++;
            }
            Assert.That(calls, Is.EqualTo(3), "one call a crossing");
            Assert.That(seen, Is.GreaterThan(gone), "it is in the sky more often than not");
            Assert.That(gone, Is.GreaterThan(0), "and between two crossings it is away");
        }

        [Test]
        public void The_shadow_lies_under_the_drifter_and_only_in_sunshine()
        {
            Vector3 d = new Vector3(100f, 300f, -40f);
            Vector3 s = SkyLifeRules.ShadowSpot(d, Vector3.up, 4f);
            Assert.That(s, Is.EqualTo(new Vector3(100f, 4f, -40f)));
            Vector3 low = SkyLifeRules.ShadowSpot(d, new Vector3(0.99f, 0.05f, 0f).normalized, 4f);
            Assert.That(Mathf.Abs(low.x - d.x), Is.LessThan(900f), "a low sun does not throw it across the map");
            Assert.That(SkyLifeRules.ShadowStrength(0.8f, 0f, 0f), Is.GreaterThan(0.9f));
            Assert.That(SkyLifeRules.ShadowStrength(0.8f, 1f, 0f), Is.EqualTo(0f));
            Assert.That(SkyLifeRules.ShadowStrength(0.8f, 0f, 1f), Is.EqualTo(0f));
            Assert.That(SkyLifeRules.ShadowStrength(0.05f, 0f, 0f), Is.EqualTo(0f));
        }

        [Test]
        public void Moths_keep_to_their_light_scatter_and_come_back()
        {
            Vector3 light = new Vector3(10f, 3f, -5f), away = new Vector3(1f, 0f, 0f);
            Assert.That(SkyLifeRules.MothsOut(0.9f, false), Is.True);
            Assert.That(SkyLifeRules.MothsOut(0.9f, true), Is.False, "not with reduced effects");
            Assert.That(SkyLifeRules.MothsOut(0.2f, false), Is.False);
            Assert.That(SkyLifeRules.DragonfliesOut(0.2f), Is.True);
            Assert.That(SkyLifeRules.DragonfliesOut(0.9f), Is.False);
            Assert.That(SkyLifeRules.Startles(6f, 4f, false), Is.True);
            Assert.That(SkyLifeRules.Startles(1.5f, 4f, false), Is.False, "walking by does not frighten them");
            Assert.That(SkyLifeRules.Startles(0f, 8f, true), Is.True);
            Assert.That(SkyLifeRules.Startles(6f, 30f, true), Is.False);
            Assert.That(SkyLifeRules.Scatter(-1f), Is.EqualTo(0f));
            Assert.That(SkyLifeRules.Scatter(1f), Is.GreaterThan(0.95f));
            Assert.That(SkyLifeRules.Scatter(6f), Is.LessThan(0.01f));
            for (int i = 0; i < SkyLifeRules.MaxMoths; i++)
            {
                float calm = 0f, flung = 0f;
                int steps = 0;
                for (float t = 0f; t < 40f; t += 0.7f)
                {
                    float near = (SkyLifeRules.Moth(light, i, t, 0f, away) - light).magnitude;
                    Assert.That(near, Is.LessThan(2.2f), "a calm moth stays at its light");
                    Vector3 gone = SkyLifeRules.Moth(light, i, t, 1f, away) - light;
                    Assert.That(gone.magnitude, Is.LessThan(9f), "a startled moth is not flung out of sight");
                    Assert.That(gone.y, Is.GreaterThan(0.5f), "it goes up");
                    Assert.That(Vector3.Dot(gone, away), Is.GreaterThan(-0.5f), "and away from the player, not at him");
                    Assert.That((SkyLifeRules.Moth(light, i, t + 0.02f, 0f, away) - SkyLifeRules.Moth(light, i, t, 0f, away)).magnitude, Is.LessThan(0.2f));
                    calm += near;
                    flung += gone.magnitude;
                    steps++;
                }
                Assert.That(flung / steps, Is.GreaterThan(calm / steps + 1.5f), "moth " + i + " is flung well away from its light");
            }
            Vector3 patch = new Vector3(-20f, 1f, 30f);
            for (int i = 0; i < SkyLifeRules.MaxDragonflies; i++)
            {
                for (float t = 0f; t < 30f; t += 0.31f)
                {
                    Vector3 p = SkyLifeRules.Dragonfly(patch, i, t);
                    Assert.That(p.y - patch.y, Is.InRange(0.4f, 1.8f));
                    Assert.That(new Vector2(p.x - patch.x, p.z - patch.z).magnitude, Is.LessThan(5.2f));
                }
            }
        }
    }
}
