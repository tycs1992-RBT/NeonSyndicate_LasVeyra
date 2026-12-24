using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The numbers behind a body that turns to crystal and breaks into pieces of its own outline: how many pieces, how
    /// they are cut, that every face looks outwards, the times of turn, hold and break, and what it may cost.
    /// </summary>
    public class ShatterCutTests
    {
        /// <summary>A rough person of points: a trunk, a head, two arms and two legs, each with a bone number of its own.</summary>
        private static int Person(Vector3[] pts, int[] label, bool bones)
        {
            int n = 0;
            System.Random r = new System.Random(7);
            // bone, middle x y z, half sizes x y z, points
            float[] parts =
            {
                0, 0f, 1.20f, 0f, 0.20f, 0.30f, 0.12f, 900,
                1, 0f, 1.68f, 0f, 0.10f, 0.12f, 0.10f, 300,
                2, -0.30f, 1.15f, 0f, 0.05f, 0.32f, 0.05f, 250,
                3, 0.30f, 1.15f, 0f, 0.05f, 0.32f, 0.05f, 250,
                4, -0.10f, 0.45f, 0f, 0.08f, 0.45f, 0.08f, 350,
                5, 0.10f, 0.45f, 0f, 0.08f, 0.45f, 0.08f, 350,
                6, -0.30f, 0.80f, 0f, 0.02f, 0.03f, 0.02f, 3,
            };
            for (int p = 0; p < parts.Length / 8; p++)
            {
                for (int i = 0; i < (int)parts[p * 8 + 7]; i++)
                {
                    pts[n] = new Vector3(parts[p * 8 + 1] + parts[p * 8 + 4] * ((float)r.NextDouble() * 2f - 1f),
                        parts[p * 8 + 2] + parts[p * 8 + 5] * ((float)r.NextDouble() * 2f - 1f),
                        parts[p * 8 + 3] + parts[p * 8 + 6] * ((float)r.NextDouble() * 2f - 1f));
                    label[n] = bones ? (int)parts[p * 8] * 40 + 300 : 0;
                    n++;
                }
            }
            return n;
        }

        [Test]
        public void APersonBreaksIntoFourteenToTwentyFourPieces()
        {
            WarFamily[] all = { WarFamily.Ember, WarFamily.Storm, WarFamily.Void, WarFamily.Glass };
            float[] sizes = { 0.4f, 1f, 1.2f, 1.5f, 3f };
            for (int f = 0; f < all.Length; f++)
                for (int s = 0; s < sizes.Length; s++)
                    for (int calm = 0; calm < 2; calm++)
                        Assert.That(ShatterRules.Pieces(all[f], sizes[s], calm == 1), Is.InRange(14, 24));
            Assert.AreEqual(16, ShatterRules.Pieces(WarFamily.Ember, 1f, false));
            Assert.AreEqual(20, ShatterRules.Pieces(WarFamily.Storm, 1.2f, false));
            Assert.AreEqual(24, ShatterRules.Pieces(WarFamily.Void, 1.5f, false));
            Assert.Less(ShatterRules.Pieces(WarFamily.Glass, 1.5f, false), ShatterRules.Pieces(WarFamily.Ember, 1.5f, false), "Glass breaks into fewer, larger panes");
            Assert.AreEqual(0, ShatterRules.Sprouts(WarFamily.Void, false), "Void stays smooth");
            Assert.Greater(ShatterRules.Sprouts(WarFamily.Storm, false), ShatterRules.Sprouts(WarFamily.Ember, false), "Storm carries the needles");
        }

        [Test]
        public void AFullBreakStaysInsideItsBudget()
        {
            WarFamily[] all = { WarFamily.Ember, WarFamily.Storm, WarFamily.Void, WarFamily.Glass };
            for (int f = 0; f < all.Length; f++)
                Assert.LessOrEqual(ShatterRules.FullTriangles(all[f], 3f, false), ShatterRules.FullTriangleBudget);
            Assert.AreEqual(2500, ShatterRules.FullTriangleBudget);
            Assert.AreEqual(20, ShatterRules.PieceTriangles);
            Assert.AreEqual(ShatterCut.Faces, ShatterRules.PieceTriangles);
            // Every body that can be full at once, with its pieces still alive when the next six break, fits the pool.
            Assert.GreaterOrEqual(ShatterRules.CutCap, ShatterRules.FullCap * ShatterRules.PiecesMax);
            Assert.LessOrEqual(ShatterRules.CutCap * ShatterCut.Faces * 3, 65535, "the pieces fit one mesh with short indices");
            // The small shapes of one family still fit one instanced call.
            Assert.LessOrEqual(ShatterRules.StumpCap * ShatterRules.StumpCrystals + ShatterRules.ShardCap + ShatterRules.GemCap + 192, 1023);
            // Cheap tiers stay cheap: forty quick falls throw 480 small shapes, forty pops 240, and cut nothing.
            Assert.AreEqual(480, 40 * ShatterRules.Shards(ShatterTier.Quick, false));
            Assert.AreEqual(240, 40 * ShatterRules.Shards(ShatterTier.Pop, false));
            Assert.LessOrEqual(ShatterRules.Shards(ShatterTier.Full, false), 16);
        }

        [Test]
        public void TurnHoldAndBreakFollowTheOrder()
        {
            Assert.That(ShatterRules.TurnSeconds, Is.InRange(0.18f, 0.25f));
            Assert.AreEqual(0.12f, ShatterRules.HoldSeconds, 1e-5f);
            Assert.AreEqual(0f, ShatterRules.BreakSeconds(ShatterTier.Pop), 1e-5f);
            Assert.AreEqual(ShatterRules.QuickStoneSeconds, ShatterRules.BreakSeconds(ShatterTier.Quick), 1e-5f);
            Assert.Less(ShatterRules.BreakSeconds(ShatterTier.Quick), ShatterRules.TurnSeconds, "a quick body has no hold");
            Assert.AreEqual(0f, ShatterRules.Front(0f), 1e-5f);
            Assert.AreEqual(1f, ShatterRules.Front(ShatterRules.TurnSeconds), 1e-5f);
            Assert.Greater(ShatterRules.Front(ShatterRules.TurnSeconds * 0.5f), 0.5f, "fast at first");
            float last = -1f;
            for (int i = 0; i <= 20; i++)
            {
                float front = ShatterRules.Front(ShatterRules.TurnSeconds * i / 20f);
                Assert.GreaterOrEqual(front, last);
                last = front;
            }
        }

        [Test]
        public void AStumpHasBladesOfDifferentLengthAndGoesDark()
        {
            for (int count = 3; count <= ShatterRules.StumpCrystals; count++)
            {
                float before = 1.01f;
                for (int k = 0; k < count; k++)
                {
                    float low = ShatterRules.StumpBlade(k, count, 1f), high = ShatterRules.StumpBlade(k, count, 0f);
                    Assert.Less(high, before, "blade " + k + " of " + count + " is shorter than the one before");
                    Assert.GreaterOrEqual(low, 0.3f);
                    before = low;
                }
            }
            Assert.AreEqual(6, ShatterRules.StumpCrystals);
            Assert.AreEqual(1f, ShatterRules.StumpGlow(0f), 1e-5f);
            Assert.AreEqual(1f, ShatterRules.StumpGlow(ShatterRules.StumpRiseSeconds), 1e-5f);
            Assert.That(ShatterRules.StumpGlow(4f), Is.InRange(0.3f, 0.7f));
            Assert.AreEqual(0f, ShatterRules.StumpGlow(ShatterRules.StumpSeconds - 0.5f), 1e-4f, "dark before it sinks");
            Assert.AreEqual(0f, ShatterRules.StumpGlow(ShatterRules.StumpSeconds + 0.5f), 1e-5f);
        }

        [Test]
        public void EmberCoolsAndVoidIsPulledInward()
        {
            Assert.AreEqual(1f, ShatterRules.Cool(0f, 1f), 1e-5f);
            Assert.Less(ShatterRules.Cool(0.5f, 1f), 0.2f);
            Assert.AreEqual(0f, ShatterRules.Cool(0.8f, 1f), 1e-5f, "black before it is gone");
            float share, size;
            Assert.IsTrue(ShatterRules.Inward(0f, out share, out size));
            Assert.AreEqual(0f, share, 1e-5f);
            Assert.AreEqual(1f, size, 1e-5f);
            Assert.IsFalse(ShatterRules.Inward(ShatterRules.InwardSeconds, out share, out size));
            Assert.Greater(share, 0.8f, "nearly at the middle");
            Assert.Less(share, 1f);
            Assert.AreEqual(ShatterRules.InwardShrink, size, 1e-5f);
        }

        [Test]
        public void ThePieceShapeIsClosed()
        {
            Assert.AreEqual(12, ShatterCut.Dirs.Length);
            Assert.AreEqual(60, ShatterCut.Tris.Length);
            for (int i = 0; i < 12; i++) Assert.AreEqual(1f, ShatterCut.Dirs[i].magnitude, 1e-4f);
            // Every edge is used by exactly two faces, once in each direction.
            int[,] used = new int[12, 12];
            for (int t = 0; t < 20; t++)
                for (int e = 0; e < 3; e++)
                    used[ShatterCut.Tris[t * 3 + e], ShatterCut.Tris[t * 3 + (e + 1) % 3]]++;
            int edges = 0;
            for (int a = 0; a < 12; a++)
                for (int b = 0; b < 12; b++)
                {
                    Assert.LessOrEqual(used[a, b], 1);
                    if (used[a, b] == 1) { Assert.AreEqual(1, used[b, a]); edges++; }
                }
            Assert.AreEqual(60, edges);
        }

        [Test]
        public void ABodyWithBonesIsCutAlongItsLimbs()
        {
            Vector3[] pts = new Vector3[4096];
            int[] label = new int[4096];
            int n = Person(pts, label, true);
            ShatterCut cut = new ShatterCut();
            int groups = cut.Group(pts, label, n, 16);
            Assert.AreEqual(16, groups);
            int[] seen = new int[groups];
            for (int i = 0; i < n; i++)
            {
                Assert.That(label[i], Is.InRange(0, groups - 1));
                seen[label[i]]++;
            }
            for (int g = 0; g < groups; g++)
            {
                Assert.AreEqual(seen[g], cut.Count(g));
                Assert.Greater(seen[g], 12, "no crumbs: the three points of the stray bone went to a neighbour");
            }
            // The head (the last 300 of the first 1200 points) is not in a group with a leg.
            int head = label[1000];
            for (int i = 1700; i < 2400; i++) Assert.AreNotEqual(head, label[i]);
            // Left and right arm stay apart.
            for (int i = 1200; i < 1450; i++) for (int j = 1450; j < 1700; j += 25) Assert.AreNotEqual(label[i], label[j]);
        }

        [Test]
        public void ABodyWithoutBonesIsStillCut()
        {
            Vector3[] pts = new Vector3[4096];
            int[] label = new int[4096];
            int n = Person(pts, label, false);
            ShatterCut cut = new ShatterCut();
            Assert.AreEqual(14, cut.Group(pts, label, n, 14));
            Assert.AreEqual(24, cut.Group(pts, label, n, 24), "also from the groups of the last time");
            // Too few points for the wish: it gives what it can and never loops.
            for (int i = 0; i < 6; i++) label[i] = 0;
            Assert.That(cut.Group(pts, label, 6, 20), Is.InRange(1, 6));
        }

        [Test]
        public void EveryFaceOfEveryPieceLooksOutwardsAndStaysInsideTheBody()
        {
            Vector3[] pts = new Vector3[4096];
            int[] label = new int[4096];
            int n = Person(pts, label, true);
            ShatterCut cut = new ShatterCut();
            int groups = cut.Group(pts, label, n, 20);
            Vector3[] corners = new Vector3[groups * ShatterCut.Corners];
            cut.Find(pts, label, n, groups, 1, corners);
            Vector3[] p = new Vector3[60], nrm = new Vector3[60];
            int faces = 0;
            for (int g = 0; g < groups; g++)
            {
                Vector3 middle;
                int made = ShatterCut.Build(corners, g * ShatterCut.Corners, Vector3.forward, 1f, 1f, p, nrm, 0, out middle);
                Assert.That(made, Is.InRange(36, 60), "a piece of a body has at least twelve faces");
                Assert.AreEqual(0, made % 3);
                faces += made / 3;
                for (int i = 0; i < made; i += 3)
                {
                    Vector3 normal = Vector3.Cross(p[i + 1] - p[i], p[i + 2] - p[i]).normalized;
                    Assert.Greater(Vector3.Dot(normal, nrm[i]), 0.999f, "the normal is the one of the face");
                    Assert.GreaterOrEqual(Vector3.Dot(normal, p[i] + p[i + 1] + p[i + 2]), 0f, "it looks away from the middle");
                }
                // The corners are points of the body itself: the piece is no larger than its group.
                for (int i = 0; i < made; i++) Assert.Less(p[i].magnitude, 0.75f);
                // Pressed to a pane it is thin; pulled to a needle it is long.
                Vector3[] pane = new Vector3[60], pn = new Vector3[60];
                int flat = ShatterCut.Build(corners, g * ShatterCut.Corners, Vector3.forward, 0.3f, 1f, pane, pn, 0, out middle);
                float deep = 0f, deepPane = 0f;
                for (int i = 0; i < made; i++) deep = Mathf.Max(deep, Mathf.Abs(p[i].z));
                for (int i = 0; i < flat; i++) deepPane = Mathf.Max(deepPane, Mathf.Abs(pane[i].z));
                Assert.LessOrEqual(deepPane, deep * 0.3f + 1e-4f);
            }
            Assert.LessOrEqual(faces, groups * ShatterRules.PieceTriangles);
            Assert.LessOrEqual(faces * 1, ShatterRules.FullTriangleBudget);
        }
    }
}
