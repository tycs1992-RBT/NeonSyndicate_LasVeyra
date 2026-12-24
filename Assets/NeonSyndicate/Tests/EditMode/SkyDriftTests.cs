using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The drifting crystal of the sky (SkyDriftRules): 24 pieces in three rings, never lower than the design says,
    /// never over the playable heart, inside the design's band of distance, and out of a flyer's reach. Pure, offline.
    /// </summary>
    public sealed class SkyDriftTests
    {
        [Test]
        public void CountsAndSizesFollowTheDesign()
        {
            Assert.That(SkyDriftRules.Count, Is.EqualTo(24));
            Assert.That(SkyDriftRules.Rings * SkyDriftRules.PerRing, Is.EqualTo(SkyDriftRules.Count));
            int arches = 0;
            int[] perRing = new int[SkyDriftRules.Rings];
            for (int i = 0; i < SkyDriftRules.Count; i++)
            {
                SkyShard s = SkyDriftRules.Get(i, 1f);
                Assert.That(s.Ring, Is.InRange(0, SkyDriftRules.Rings - 1));
                Assert.That(s.Shape, Is.InRange(0, SkyDriftRules.Shapes - 1));
                Assert.That(s.Length, Is.InRange(SkyDriftRules.MinLength, SkyDriftRules.MaxLength), "piece " + i);
                perRing[s.Ring]++;
                if (s.Shape >= SkyDriftRules.FirstArch) arches++;
            }
            for (int r = 0; r < perRing.Length; r++) Assert.That(perRing[r], Is.EqualTo(SkyDriftRules.PerRing));
            Assert.That(arches, Is.EqualTo(6), "two broken arches a ring");
        }

        [Test]
        public void NeverLowerThanTheDesignSays()
        {
            float[] reaches = { 1f, 0.6f };
            for (int q = 0; q < reaches.Length; q++)
                for (int i = 0; i < SkyDriftRules.Count; i++)
                {
                    SkyShard s = SkyDriftRules.Get(i, reaches[q]);
                    Assert.That(SkyDriftRules.Bottom(s), Is.GreaterThanOrEqualTo(SkyDriftRules.Lowest - 0.01f), "piece " + i);
                    Assert.That(s.Height + SkyDriftRules.HalfTall(s), Is.LessThanOrEqualTo(SkyDriftRules.Highest + 0.01f), "piece " + i);
                }
        }

        [Test]
        public void NeverOverThePlayableHeart()
        {
            float[] reaches = { 1f, 0.6f };
            for (int q = 0; q < reaches.Length; q++)
                for (int i = 0; i < SkyDriftRules.Count; i++)
                {
                    SkyShard s = SkyDriftRules.Get(i, reaches[q]);
                    Assert.That(SkyDriftRules.Inner(s), Is.GreaterThanOrEqualTo(SkyDriftRules.HeartRadius), "piece " + i);
                    // The rings only turn about the map middle, so the distance holds at every moment.
                    for (float turn = 0f; turn < 360f; turn += 45f)
                    {
                        Vector3 p = SkyDriftRules.Position(s, turn);
                        float flat = Mathf.Sqrt(p.x * p.x + p.z * p.z);
                        Assert.That(flat, Is.EqualTo(s.Radius).Within(0.05f));
                        Assert.That(p.y, Is.EqualTo(s.Height).Within(0.001f));
                    }
                }
        }

        [Test]
        public void FullReachKeepsTheBandOfTheDesign()
        {
            for (int i = 0; i < SkyDriftRules.Count; i++)
            {
                SkyShard s = SkyDriftRules.Get(i, 1f);
                Assert.That(SkyDriftRules.Inner(s), Is.GreaterThanOrEqualTo(SkyDriftRules.Near), "piece " + i);
                Assert.That(s.Radius, Is.LessThanOrEqualTo(SkyDriftRules.Far), "piece " + i);
            }
            Assert.That(SkyDriftRules.Reach(700f), Is.EqualTo(0.6f));
            Assert.That(SkyDriftRules.Reach(1000f), Is.EqualTo(1f));
            Assert.That(SkyDriftRules.Reach(2200f), Is.EqualTo(1f));
        }

        [Test]
        public void AFlyerNeverReachesAPiece()
        {
            Assert.That(SkyDriftRules.Lift(1.7f), Is.EqualTo(0f));
            Assert.That(SkyDriftRules.Lift(-40f), Is.EqualTo(0f), "the Underheart");
            Assert.That(SkyDriftRules.Lift(1201f), Is.EqualTo(0f), "rooms stand far above the sky");
            for (float h = 0f; h <= TravelMath.SoftCeiling + TravelMath.CeilingBand; h += 10f)
            {
                float lowest = SkyDriftRules.Lowest + SkyDriftRules.Lift(h);
                Assert.That(lowest - h, Is.GreaterThanOrEqualTo(100f), "camera at " + h);
            }
            float last = 0f;
            for (float h = 0f; h <= 700f; h += 5f)
            {
                float now = SkyDriftRules.Lift(h);
                Assert.That(now - last, Is.InRange(0f, 5.01f), "no jump at " + h);
                last = now;
            }
        }

        [Test]
        public void RainTakesThePiecesWithoutAJump()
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
        public void AxesAreSquareAndTheSamePieceEveryTime()
        {
            for (int i = 0; i < SkyDriftRules.Count; i++)
            {
                SkyShard s = SkyDriftRules.Get(i, 1f), again = SkyDriftRules.Get(i, 1f);
                Assert.That(again.Angle, Is.EqualTo(s.Angle));
                Assert.That(again.Height, Is.EqualTo(s.Height));
                Vector3 x, y, z;
                SkyDriftRules.Axes(s, out x, out y, out z);
                Assert.That(x.magnitude, Is.EqualTo(1f).Within(1e-4f));
                Assert.That(y.magnitude, Is.EqualTo(1f).Within(1e-4f));
                Assert.That(Vector3.Dot(x, y), Is.EqualTo(0f).Within(1e-4f));
                Assert.That(Vector3.Dot(x, z), Is.EqualTo(0f).Within(1e-4f));
                Assert.That(Vector3.Dot(Vector3.Cross(x, y), z), Is.EqualTo(1f).Within(1e-4f), "right handed, so faces keep looking outwards");
                Assert.That(Mathf.Abs(x.y), Is.EqualTo(Mathf.Abs(Mathf.Sin(s.Pitch * Mathf.Deg2Rad))).Within(1e-4f));
            }
        }
    }
}
