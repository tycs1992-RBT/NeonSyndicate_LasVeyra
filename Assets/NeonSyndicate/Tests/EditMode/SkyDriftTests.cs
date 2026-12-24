using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The crystal islands of the sky (SkyDriftRules): five to seven in three sizes, low enough to be seen from the
    /// street, inside the view, slow, and out of a flyer's reach. Pure, offline.
    /// </summary>
    public sealed class SkyDriftTests
    {
        private static readonly float[] Views = { 1000f, 1500f, 2200f };

        [Test]
        public void FiveToSevenIslandsInThreeSizes()
        {
            Assert.That(SkyDriftRules.Count + SkyDriftRules.Riders, Is.InRange(5, 7));
            Assert.That(SkyDriftRules.Count, Is.LessThanOrEqualTo(6), "one draw call an island, six at most");
            int large = 0, middle = 0;
            for (int i = 0; i < SkyDriftRules.Count; i++)
            {
                SkyIsle s = SkyDriftRules.Get(i);
                Assert.That(s.Shape, Is.InRange(0, SkyDriftRules.Shapes - 1));
                Assert.That(s.Family, Is.InRange(0, SkyDriftRules.Families - 1));
                if (s.Size >= 120f && s.Size <= 200f) { large++; Assert.That(s.Shape, Is.LessThan(2), "a large island wears a large shape"); }
                else if (s.Size >= 50f && s.Size <= 90f) { middle++; Assert.That(s.Shape, Is.GreaterThanOrEqualTo(2)); }
                else Assert.Fail("island " + i + " has a size outside the design: " + s.Size);
            }
            Assert.That(large, Is.EqualTo(2));
            Assert.That(middle, Is.EqualTo(3));
            for (int i = 0; i < SkyDriftRules.Riders; i++) Assert.That(SkyDriftRules.RiderSize(i), Is.InRange(8f, 20f));
        }

        [Test]
        public void SeenFromTheStreetAndInsideTheView()
        {
            for (int i = 0; i < SkyDriftRules.Count; i++)
            {
                SkyIsle s = SkyDriftRules.Get(i);
                Assert.That(s.Elevation, Is.InRange(18f, 45f), "island " + i);
                Assert.That(Mathf.Abs(s.Drift), Is.InRange(0.3f, 0.8f), "island " + i);
                Assert.That(SkyDriftRules.Distance(s, 1500f), Is.InRange(700f, 1600f), "island " + i);
                Assert.That(SkyDriftRules.Distance(s, 2200f), Is.InRange(700f, 1600f), "island " + i);
                for (int v = 0; v < Views.Length; v++)
                {
                    Assert.That(SkyDriftRules.Outer(s, Views[v]), Is.LessThan(Views[v] * 0.95f), "island " + i + " ends before the view does at " + Views[v]);
                    Assert.That(SkyDriftRules.Bottom(s, Views[v]), Is.GreaterThan(140f), "island " + i + " clears the tallest roofs");
                    Vector3 p = SkyDriftRules.Position(s, Views[v], 0f);
                    Assert.That(p.magnitude, Is.EqualTo(SkyDriftRules.Distance(s, Views[v])).Within(0.05f));
                    Assert.That(Mathf.Asin(p.y / p.magnitude) * Mathf.Rad2Deg, Is.EqualTo(s.Elevation).Within(0.01f));
                }
            }
            Assert.That(SkyDriftRules.Reach(700f), Is.EqualTo(0.64f));
            Assert.That(SkyDriftRules.Reach(1500f), Is.EqualTo(1f));
        }

        [Test]
        public void TheyDriftSlowlyAndKeepTheirHeight()
        {
            for (int i = 0; i < SkyDriftRules.Count; i++)
            {
                SkyIsle s = SkyDriftRules.Get(i);
                for (int v = 0; v < Views.Length; v++)
                {
                    Vector3 a = SkyDriftRules.Position(s, Views[v], 1000f), b = SkyDriftRules.Position(s, Views[v], 1010f);
                    Assert.That((b - a).magnitude, Is.EqualTo(Mathf.Abs(s.Drift) * 10f).Within(0.05f), "island " + i);
                    Assert.That(b.y, Is.EqualTo(a.y).Within(0.001f));
                    Vector3 late = SkyDriftRules.Position(s, Views[v], 36000f);
                    Assert.That(late.magnitude, Is.EqualTo(SkyDriftRules.Distance(s, Views[v])).Within(0.1f), "after ten hours it is as far as ever");
                }
            }
        }

        [Test]
        public void TheyFollowTheEyeOverTheGround()
        {
            Vector3 c = SkyDriftRules.Centre(1000f, -400f);
            Assert.That(c.x, Is.EqualTo(1000f * SkyDriftRules.Follow).Within(0.001f));
            Assert.That(c.y, Is.EqualTo(0f));
            Assert.That(c.z, Is.EqualTo(-400f * SkyDriftRules.Follow).Within(0.001f));
            // From the far corner of the map the nearest island is still a far sight, never overhead.
            float corner = 1600f * 1.4143f * (1f - SkyDriftRules.Follow);
            for (int i = 0; i < SkyDriftRules.Count; i++)
                Assert.That(SkyDriftRules.Flat(SkyDriftRules.Get(i), 1000f) - corner, Is.GreaterThan(100f), "island " + i);
        }

        [Test]
        public void AFlyerNeverReachesAnIsland()
        {
            Assert.That(SkyDriftRules.Lift(1.7f), Is.EqualTo(0f));
            Assert.That(SkyDriftRules.Lift(-40f), Is.EqualTo(0f), "the Underheart");
            Assert.That(SkyDriftRules.Lift(1201f), Is.EqualTo(0f), "rooms stand far above the sky");
            for (int v = 0; v < Views.Length; v++)
                for (int i = 0; i < SkyDriftRules.Count; i++)
                    for (float h = 0f; h <= TravelMath.SoftCeiling + TravelMath.CeilingBand; h += 10f)
                    {
                        float lowest = SkyDriftRules.Bottom(SkyDriftRules.Get(i), Views[v]) + SkyDriftRules.Lift(h);
                        Assert.That(lowest - h, Is.GreaterThanOrEqualTo(50f), "island " + i + ", camera at " + h);
                    }
            float last = 0f;
            for (float h = 0f; h <= 700f; h += 5f)
            {
                float now = SkyDriftRules.Lift(h);
                Assert.That(now - last, Is.InRange(0f, 6.26f), "no jump at " + h);
                last = now;
            }
        }

        [Test]
        public void RainTakesTheIslandsWithoutAJump()
        {
            Assert.That(SkyDriftRules.RainRise(0f), Is.EqualTo(0f));
            Assert.That(SkyDriftRules.RainRise(0.15f), Is.EqualTo(0f), "a drizzle leaves them be");
            Assert.That(SkyDriftRules.RainRise(SkyDriftRules.RainGone), Is.EqualTo(1200f).Within(0.01f));
            Assert.That(SkyDriftRules.RainRise(1f), Is.EqualTo(1200f).Within(0.01f));
            float last = 0f;
            for (float rain = 0f; rain <= 1f; rain += 0.01f)
            {
                float now = SkyDriftRules.RainRise(rain);
                Assert.That(now, Is.GreaterThanOrEqualTo(last - 0.001f), "only ever up with more rain");
                Assert.That(now - last, Is.LessThan(45f), "no jump at " + rain);
                last = now;
            }
        }

        [Test]
        public void TheirOwnLightIsDividedByTheOpenEye()
        {
            Assert.That(SkyDriftRules.EyeDim(1f), Is.EqualTo(1f).Within(1e-5f));
            Assert.That(SkyDriftRules.EyeDim(0f), Is.EqualTo(1f).Within(1e-5f), "an eye that was never set counts as day");
            Assert.That(SkyDriftRules.EyeDim(3.5f), Is.InRange(0.38f, 0.45f));
            Assert.That(SkyDriftRules.EyeDim(3.5f) * 3.5f, Is.LessThan(1.6f), "the open eye does not turn the roots into lamps");
        }
    }
}
