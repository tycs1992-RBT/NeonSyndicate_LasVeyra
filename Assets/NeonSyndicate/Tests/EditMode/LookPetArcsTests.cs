using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The pet's lightning arcs: ends, short pieces, no straight runs, the same roll for the same seed, forks and the triangle budget.</summary>
    public class LookPetArcsTests
    {
        private const int Seeds = 600;

        private static float Span(int seed)
        {
            return 0.3f + (30f - 0.3f) * (seed % 97) / 96f;
        }

        /// <summary>A direction that is different for every seed and covers every slant, straight up and straight along included.</summary>
        private static Vector3 Dir(int seed)
        {
            if (seed % 50 == 0) return Vector3.up;
            if (seed % 50 == 1) return Vector3.down;
            if (seed % 50 == 2) return Vector3.right;
            if (seed % 50 == 3) return Vector3.forward;
            float z = LookPetArcsRules.Rand(seed, 1, 2, 900) * 2f - 1f;
            float a = LookPetArcsRules.Rand(seed, 3, 4, 901) * 6.2831853f;
            float ring = Mathf.Sqrt(Mathf.Max(0f, 1f - z * z));
            return new Vector3(ring * Mathf.Cos(a), z, ring * Mathf.Sin(a));
        }

        private static Vector3 Start(int seed)
        {
            return new Vector3(LookPetArcsRules.Rand(seed, 0, 0, 902) - 0.5f, LookPetArcsRules.Rand(seed, 0, 0, 903), LookPetArcsRules.Rand(seed, 0, 0, 904) - 0.5f) * 60f;
        }

        private static void CheckPieces(Vector3[] p, int n, string what)
        {
            for (int i = 1; i < n; i++)
                Assert.LessOrEqual((p[i] - p[i - 1]).magnitude, LookPetArcsRules.MostPiece + 0.0001f, what + ": piece " + i);
            for (int i = 1; i < n - 1; i++)
            {
                float chord;
                float off = LookPetArcsRules.Off(p[i - 1], p[i], p[i + 1], out chord);
                Assert.GreaterOrEqual(off, LookPetArcsRules.StandOff * chord - 0.0001f, what + ": point " + i + " lies in the line of its neighbours");
            }
            // No straight run: pieces that follow each other within 5 degrees count as one run.
            float run = (p[1] - p[0]).magnitude;
            for (int i = 2; i < n; i++)
            {
                Vector3 a = p[i - 1] - p[i - 2];
                Vector3 b = p[i] - p[i - 1];
                float cos = Vector3.Dot(a, b) / Mathf.Max(0.0000001f, a.magnitude * b.magnitude);
                run = cos > Mathf.Cos(5f * Mathf.Deg2Rad) ? run + b.magnitude : b.magnitude;
                Assert.LessOrEqual(run, LookPetArcsRules.MostPiece + 0.0001f, what + ": straight run at " + i);
            }
        }

        [Test]
        public void EveryArcEndsOnItsEndsAndHasOnlyShortBentPieces()
        {
            Vector3[] p = new Vector3[LookPetArcsRules.MostPoints];
            for (int seed = 0; seed < Seeds; seed++)
            {
                float len = Span(seed);
                Vector3 from = Start(seed);
                Vector3 to = from + Dir(seed) * len;
                for (int arc = 0; arc < 5; arc++)
                {
                    int n = LookPetArcsRules.Roll(from, to, seed, arc, p);
                    Assert.AreEqual(LookPetArcsRules.Points((to - from).magnitude), n, "seed " + seed);
                    Assert.AreEqual(from, p[0]);
                    Assert.AreEqual(to, p[n - 1]);
                    Assert.IsTrue(LookPetArcsRules.Valid(p, n), "seed " + seed + " arc " + arc);
                    CheckPieces(p, n, "seed " + seed + " arc " + arc + " span " + len);
                }
            }
        }

        [Test]
        public void HalfSizeArcsKeepTheRulesToo()
        {
            Vector3[] p = new Vector3[LookPetArcsRules.MostPoints];
            for (int seed = 0; seed < Seeds; seed++)
            {
                float len = 0.2f + 3f * (seed % 31) / 30f;
                Vector3 from = Start(seed);
                Vector3 to = from + Dir(seed) * len;
                int n = LookPetArcsRules.Roll(from, to, seed, seed % 2, p, 0.5f);
                Assert.AreEqual(to, p[n - 1]);
                CheckPieces(p, n, "half size seed " + seed);
            }
        }

        [Test]
        public void TheKinksStayNearTheLine()
        {
            Vector3[] p = new Vector3[LookPetArcsRules.MostPoints];
            for (int seed = 0; seed < Seeds; seed++)
            {
                float len = Span(seed);
                Vector3 from = Start(seed);
                Vector3 dir = Dir(seed);
                Vector3 to = from + dir * len;
                int n = LookPetArcsRules.Roll(from, to, seed, 1, p);
                for (int i = 0; i < n; i++)
                {
                    Vector3 rel = p[i] - from;
                    float side = (rel - dir * Vector3.Dot(rel, dir)).magnitude;
                    // The bow (0.45 m at most) plus the kinks (about 0.19 m) plus what the repair may add.
                    Assert.Less(side, 0.85f, "seed " + seed + " point " + i);
                }
            }
        }

        [Test]
        public void TheSameSeedGivesTheSameArcAndAnotherSeedOrFrameAnother()
        {
            Vector3[] a = new Vector3[LookPetArcsRules.MostPoints];
            Vector3[] b = new Vector3[LookPetArcsRules.MostPoints];
            for (int seed = 0; seed < Seeds; seed++)
            {
                float len = Span(seed);
                Vector3 from = Start(seed);
                Vector3 to = from + Dir(seed) * len;
                int n = LookPetArcsRules.Roll(from, to, seed, 2, a);
                Assert.AreEqual(n, LookPetArcsRules.Roll(from, to, seed, 2, b));
                for (int i = 0; i < n; i++) Assert.AreEqual(a[i], b[i], "same seed " + seed);
                LookPetArcsRules.Roll(from, to, seed + 1, 2, b);
                Assert.IsTrue(Differs(a, b, n), "another seed " + seed);
                LookPetArcsRules.Roll(from, to, seed, 3, b);
                Assert.IsTrue(Differs(a, b, n), "another arc " + seed);
                // The game mixes the roll number into the seed: the next frame is another arc.
                float time = (60 + seed + 0.5f) * LookPetArcsRules.Step;
                int f0 = LookPetArcsRules.Frame(time);
                int f1 = LookPetArcsRules.Frame(time + LookPetArcsRules.Step);
                Assert.AreEqual(60 + seed, f0);
                Assert.AreEqual(f0 + 1, f1);
                LookPetArcsRules.Roll(from, to, 7919 + f0, 0, a);
                LookPetArcsRules.Roll(from, to, 7919 + f1, 0, b);
                Assert.IsTrue(Differs(a, b, n), "next frame " + seed);
            }
            Assert.AreEqual(LookPetArcsRules.Frame(1.01f), LookPetArcsRules.Frame(1.04f), "inside one step nothing rolls");
        }

        private static bool Differs(Vector3[] a, Vector3[] b, int n)
        {
            for (int i = 1; i < n - 1; i++)
                if ((a[i] - b[i]).magnitude > 0.0005f) return true;
            return false;
        }

        [Test]
        public void ForksLeaveNearHalfLengthRunOnwardAndKeepThePieceRule()
        {
            Vector3[] p = new Vector3[LookPetArcsRules.MostPoints];
            Vector3[] f = new Vector3[LookPetArcsRules.ForkMost];
            bool four = false, five = false;
            for (int seed = 0; seed < Seeds; seed++)
            {
                float len = Span(seed);
                Vector3 from = Start(seed);
                Vector3 dir = Dir(seed);
                Vector3 to = from + dir * len;
                int n = LookPetArcsRules.Roll(from, to, seed, 0, p);
                int fn = LookPetArcsRules.Fork(p, n, seed, f);
                Assert.IsTrue(fn == 4 || fn == 5, "fork points " + fn);
                if (fn == 4) four = true; else five = true;
                float leaves = Vector3.Dot(f[0] - from, dir) / len;
                Assert.GreaterOrEqual(leaves, 0.35f, "seed " + seed);
                Assert.LessOrEqual(leaves, 0.65f, "seed " + seed);
                bool onArc = false;
                for (int i = 1; i < n - 1; i++) if (p[i] == f[0]) onArc = true;
                Assert.IsTrue(onArc, "the fork starts on a point of the arc");
                CheckPieces(f, fn, "fork seed " + seed);
                float onward = Vector3.Dot(f[fn - 1] - f[0], dir);
                float reach = (f[fn - 1] - f[0]).magnitude;
                Assert.Greater(onward, 0f, "onward, seed " + seed);
                Assert.LessOrEqual(reach, len * 0.45f + 0.0001f, "not longer than 40 percent and a kink, seed " + seed);
                Assert.GreaterOrEqual(reach, Mathf.Min(len * 0.2f, 1.0f), "long enough to be seen, seed " + seed);
                Vector3 end = f[fn - 1] - from;
                Assert.Greater((end - dir * Vector3.Dot(end, dir)).magnitude, 0.02f * Mathf.Min(len, 3f), "it ends in the air, off the line");
            }
            Assert.IsTrue(four && five);
        }

        [Test]
        public void SparksAreTinyAndStartAtTheLandingPoint()
        {
            Vector3[] s = new Vector3[LookPetArcsRules.SparkPoints];
            for (int seed = 0; seed < Seeds; seed++)
            {
                Vector3 at = Start(seed);
                for (int k = 0; k < 8; k++)
                {
                    Assert.AreEqual(3, LookPetArcsRules.Spark(at, Dir(seed), seed, k, s));
                    Assert.Less((s[0] - at).magnitude, 0.03f);
                    float len = (s[2] - at).magnitude;
                    Assert.GreaterOrEqual(len, 0.099f);
                    Assert.LessOrEqual(len, 0.2501f);
                }
            }
        }

        [Test]
        public void TheBudgetHoldsForEverySpan()
        {
            for (float len = 0f; len < 120f; len += 0.07f)
            {
                int arcs = LookPetArcsRules.Arcs(len, LookPetArcsRules.MostTriangles);
                int points = LookPetArcsRules.Points(len);
                Assert.LessOrEqual(LookPetArcsRules.Triangles(arcs, points, true, 8), LookPetArcsRules.MostTriangles, "span " + len);
                Assert.LessOrEqual(arcs, 5);
                if (len >= 0.05f && len <= 16f) Assert.GreaterOrEqual(arcs, 3, "span " + len);
                if (len < 0.049f) Assert.AreEqual(0, arcs);
                if (len > 0f) Assert.LessOrEqual(len / (points - 1), 0.40f, "axis step, span " + len);
                // A small pool gives fewer arcs and never more than it pays for.
                for (int free = 0; free <= 400; free += 37)
                {
                    int few = LookPetArcsRules.Arcs(len, free);
                    Assert.LessOrEqual(few, arcs);
                    if (few > 0) Assert.LessOrEqual(LookPetArcsRules.Triangles(few, points, true, 8), free);
                }
            }
            Assert.AreEqual(8, LookPetArcsRules.Points(0.3f));
            Assert.AreEqual(8, LookPetArcsRules.Points(1f));
            Assert.AreEqual(8, LookPetArcsRules.Points(2.5f));
            Assert.Greater(LookPetArcsRules.Points(7f), 8);
            Assert.AreEqual(5, LookPetArcsRules.Arcs(2f, 400));
            Assert.AreEqual(4, LookPetArcsRules.Arcs(7f, 400));
            Assert.AreEqual(3, LookPetArcsRules.Arcs(16f, 400));
            Assert.AreEqual(0, LookPetArcsRules.Arcs(7f, 0));
            Assert.AreEqual(0, LookPetArcsRules.Roll(Vector3.zero, new Vector3(0.04f, 0f, 0f), 1, 0, new Vector3[16]), "a span under 0.05 m gives no arc");
            Assert.AreEqual(0, LookPetArcsRules.Roll(Vector3.zero, new Vector3(9f, 0f, 0f), 1, 0, new Vector3[8]), "too small an array is refused, not overrun");
        }

        [Test]
        public void TheFadeIsFullThenDropsQuicklyAndTheProfileHasACoreAHaloAndARim()
        {
            Assert.AreEqual(1f, LookPetArcsRules.Fade(0f, 0.4f));
            Assert.AreEqual(1f, LookPetArcsRules.Fade(0.27f, 0.4f));
            Assert.Less(LookPetArcsRules.Fade(0.36f, 0.4f), 0.75f);
            Assert.AreEqual(0f, LookPetArcsRules.Fade(0.4f, 0.4f));
            Assert.AreEqual(0f, LookPetArcsRules.Fade(0.1f, 0f));
            Color core = LookPetArcsRules.Profile(0f);
            Assert.AreEqual(1f, core.a, 0.001f);
            Assert.Greater(core.r, 0.8f);
            Color halo = LookPetArcsRules.Profile(0.3f);
            Assert.Less(halo.r, 0.25f, "the halo is teal, not white");
            Assert.Greater(halo.g, 0.7f);
            Assert.Less(halo.a, 0.5f);
            Color rim = LookPetArcsRules.Profile(0.86f);
            Assert.Less(rim.g, 0.2f, "the rim is dark");
            Assert.AreEqual(0f, LookPetArcsRules.Profile(1f).a, 0.001f);
            Assert.AreEqual(LookPetArcsRules.Core, LookPetArcsRules.CoreShare * LookPetArcsRules.Halo, 0.002f);
        }
    }

    /// <summary>The pure rules of the pets' helper: heart steps, the turn of the head and the shadow under the body.</summary>
    public class LookPetGrowTests
    {
        [Test]
        public void EveryHeartLevelShowsOneMoreStep()
        {
            Assert.AreEqual(0, LookPetGrow.Steps(1));
            for (int level = 2; level <= 5; level++) Assert.AreEqual(LookPetGrow.Steps(level - 1) + 1, LookPetGrow.Steps(level));
            Assert.AreEqual(0, LookPetGrow.Steps(-3));
            Assert.AreEqual(4, LookPetGrow.Steps(99));
        }

        [Test]
        public void TheHeadTurnsALittleAndNeverBackwards()
        {
            Assert.AreEqual(0f, LookPetGrow.Turn(140f, 5f, 1f));
            Assert.AreEqual(0f, LookPetGrow.Turn(30f, 0.1f, 1f));
            Assert.AreEqual(0f, LookPetGrow.Turn(30f, 5f, 0f));
            Assert.AreEqual(10f, LookPetGrow.Turn(10f, 5f, 1f), 1e-4f);
            for (float off = 0f; off <= 180f; off += 3f)
                for (float w = 0f; w <= 1.5f; w += 0.25f) Assert.LessOrEqual(LookPetGrow.Turn(off, 4f, w), LookPetGrow.MostTurn + 1e-4f);
        }

        [Test]
        public void TheShadowFadesAsThePetRises()
        {
            Assert.AreEqual(0.42f, LookPetGrow.ShadowShare(0f), 1e-4f);
            Assert.AreEqual(0.42f, LookPetGrow.ShadowShare(-1f), 1e-4f);
            Assert.AreEqual(0f, LookPetGrow.ShadowShare(3f), 1e-4f);
            Assert.Greater(LookPetGrow.ShadowShare(1f), LookPetGrow.ShadowShare(2f));
        }
    }
}
