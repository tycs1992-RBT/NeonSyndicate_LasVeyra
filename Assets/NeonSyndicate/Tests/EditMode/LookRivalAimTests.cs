using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>Two crews hit each other often enough for a street fight to end, and never always.</summary>
    public class LookRivalAimTests
    {
        private const float Body = 0.45f;

        private static float Miss(Vector3 velocity, float roll, float side)
        {
            Vector3 from = new Vector3(0f, 1.3f, 0f), chest = new Vector3(2f, 1.3f, 14f);
            Vector3 aim = RivalAim.Point(from, chest, velocity, 25f, roll, side);
            Vector3 dir = (aim - from).normalized;
            float best = float.MaxValue;
            for (float t = 0f; t < 1.5f; t += 0.005f)
                best = Mathf.Min(best, (from + dir * 25f * t - (chest + velocity * t)).magnitude);
            return best;
        }

        [Test]
        public void LedShotsHitWalkingAndRunningRivals()
        {
            Vector3[] ways = { Vector3.zero, new Vector3(1.6f, 0f, 0f), new Vector3(-1.6f, 0f, 0.6f), new Vector3(4.5f, 0f, 0f), new Vector3(0f, 0f, -4.5f) };
            foreach (Vector3 v in ways) Assert.That(Miss(v, 0.1f, 0.3f), Is.LessThan(Body), "velocity " + v);
        }

        [Test]
        public void TheOtherShotsGoWideOnBothSides()
        {
            Vector3 v = new Vector3(1.6f, 0f, 0f);
            Assert.That(Miss(v, 0.9f, 0.2f), Is.GreaterThan(Body));
            Assert.That(Miss(v, 0.9f, -0.7f), Is.GreaterThan(Body));
        }

        [Test]
        public void StrangeNumbersStayFinite()
        {
            Vector3 p = RivalAim.Point(Vector3.zero, Vector3.zero, new Vector3(50f, 9f, 0f), 0f, 1f, 1f);
            Assert.That(float.IsNaN(p.x) || float.IsInfinity(p.x), Is.False);
            Assert.That(p.magnitude, Is.LessThan(80f));
        }
    }
}
