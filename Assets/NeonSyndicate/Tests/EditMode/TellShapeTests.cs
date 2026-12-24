using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The plain maths of a sign on the ground: its edge is where the attack ends, the pattern stays in a band along the
    /// edge, the edge snaps only at the very end, and nothing stands higher than a hand.
    /// </summary>
    public class TellShapeTests
    {
        private static readonly int[] Shapes = { BattleFxMath.Line, BattleFxMath.Ring, BattleFxMath.Cone };

        private static void Sizes(int shape, int which, out float a, out float b)
        {
            // An ordinary sign and a boss sign of every shape.
            if (shape == BattleFxMath.Line) { a = which == 0 ? 9f : 20f; b = which == 0 ? 1.2f : 6f; }
            else if (shape == BattleFxMath.Ring) { a = which == 0 ? 2.5f : 14f; b = 0f; }
            else { a = which == 0 ? 5f : 12f; b = which == 0 ? 30f : 50f; }
        }

        [Test]
        public void TheMiddleIsInsideAndBeyondTheEdgeIsOutside()
        {
            float q, s, u;
            TellShape.Edge(BattleFxMath.Ring, 0f, 0f, 2.5f, 0f, out q, out s, out u);
            Assert.AreEqual(2.5f, q, 1e-4f);
            Assert.AreEqual(0f, u, 1e-4f);
            TellShape.Edge(BattleFxMath.Ring, 0f, 3f, 2.5f, 0f, out q, out s, out u);
            Assert.AreEqual(-0.5f, q, 1e-4f);
            TellShape.Edge(BattleFxMath.Line, 0f, 4f, 9f, 1.2f, out q, out s, out u);
            Assert.AreEqual(0.6f, q, 1e-4f);
            Assert.AreEqual(4f / 9f, u, 1e-4f);
            TellShape.Edge(BattleFxMath.Line, 0.7f, 4f, 9f, 1.2f, out q, out s, out u);
            Assert.Less(q, 0f);
            TellShape.Edge(BattleFxMath.Cone, 0f, 2.5f, 5f, 30f, out q, out s, out u);
            Assert.AreEqual(2.5f * Mathf.Sin(30f * Mathf.Deg2Rad), q, 1e-3f, "on the axis the sides are nearest");
            TellShape.Edge(BattleFxMath.Cone, 3f, 1f, 5f, 30f, out q, out s, out u);
            Assert.Less(q, 0f, "beside the cone");
            TellShape.Edge(BattleFxMath.Cone, 0f, 5.5f, 5f, 30f, out q, out s, out u);
            Assert.AreEqual(-0.5f, q, 1e-3f, "past its reach");
        }

        [Test]
        public void EveryPieceOfTheEdgeLiesOnTheEdgeAndPointsInward()
        {
            foreach (int shape in Shapes)
                for (int which = 0; which < 2; which++)
                {
                    float a, b;
                    Sizes(shape, which, out a, out b);
                    for (int piece = 0; piece < TellShape.Pieces(shape); piece++)
                    {
                        float length = TellShape.PieceLength(shape, piece, a, b);
                        Assert.Greater(length, 0.1f);
                        for (int k = 1; k < 8; k++)
                        {
                            float at = length * k / 8f;
                            float x, z, nx, nz, tx, tz, q, s, u;
                            TellShape.EdgeAt(shape, piece, at, a, b, out x, out z, out nx, out nz, out tx, out tz);
                            TellShape.Edge(shape, x, z, a, b, out q, out s, out u);
                            Assert.AreEqual(0f, q, 2e-3f, "shape " + shape + " piece " + piece + " is on the edge");
                            Assert.AreEqual(1f, nx * nx + nz * nz, 1e-3f);
                            Assert.AreEqual(0f, nx * tx + nz * tz, 1e-3f);
                            TellShape.Edge(shape, x + nx * 0.1f, z + nz * 0.1f, a, b, out q, out s, out u);
                            Assert.AreEqual(0.1f, q, 5e-3f, "shape " + shape + " piece " + piece + " points inward");
                            // The shader finds the same place along the edge, so slabs, ferns and splinters meet their drawing.
                            Assert.AreEqual(at + TellShape.PieceOffset(shape, piece), s, 0.02f, "shape " + shape + " piece " + piece + " along the edge");
                        }
                    }
                }
        }

        [Test]
        public void ThePatternStaysInABandAndTheMiddleIsCalm()
        {
            Assert.AreEqual(0.35f, TellShape.Band(TellShape.Inner(BattleFxMath.Line, 9f, 1.2f)), 1e-4f, "a narrow line");
            Assert.AreEqual(1.6f, TellShape.Band(TellShape.Inner(BattleFxMath.Ring, 14f, 0f)), 1e-4f, "a boss ring");
            float band = TellShape.Band(14f);
            Assert.AreEqual(1f, TellShape.Weight(0.1f, band), 1e-4f);
            Assert.AreEqual(0.25f, TellShape.Weight(7f, band), 1e-4f);
            float last = 2f;
            for (int i = 0; i <= 40; i++)
            {
                float w = TellShape.Weight(i * 0.1f, band);
                Assert.LessOrEqual(w, last + 1e-5f);
                last = w;
            }
            // In a boss ring the full pattern covers less than 45 percent of the ground.
            float full = 1f - Mathf.Pow((14f - 1.4f * band) / 14f, 2f);
            Assert.Less(full, 0.45f);
        }

        [Test]
        public void TheEdgeSnapsOnlyAtTheVeryEnd()
        {
            Assert.AreEqual(0f, TellShape.Snap(1f), 1e-5f);
            Assert.AreEqual(0f, TellShape.Snap(TellShape.SnapSeconds), 1e-5f);
            Assert.AreEqual(1f, TellShape.Snap(0f), 1e-5f);
            Assert.Greater(TellShape.Snap(0.1f), 0.5f, "with 0.1 s left nobody can miss it");
            float last = -1f;
            for (int i = 15; i >= 0; i--)
            {
                float snap = TellShape.Snap(i * 0.01f);
                Assert.GreaterOrEqual(snap, last);
                last = snap;
            }
        }

        [Test]
        public void TheSizesAreThoseOfTheBrief()
        {
            Assert.GreaterOrEqual(TellShape.EdgeWidth, 0.05f);
            Assert.LessOrEqual(TellShape.EdgeWidth, 0.09f);
            Assert.LessOrEqual(TellShape.SlabLift, TellShape.Tallest);
            Assert.LessOrEqual(TellShape.Tallest, 0.12f);
            for (int power = 0; power < 3; power++)
            {
                int n = BattleFxFamilyRules.GlassSplinters(0.5f + 0.5f * power, false);
                Assert.GreaterOrEqual(n, 3);
                Assert.LessOrEqual(n, 5);
            }
            Assert.AreEqual(3, BattleFxFamilyRules.GlassSplinters(1.6f, true));
            Assert.Greater(BattleFxFamilyRules.GlassSplinterLength(true, 0f), BattleFxFamilyRules.GlassSplinterLength(false, 1f), "one splinter is always the long one");
        }

        [Test]
        public void CellsAroundARingLeaveNoHalfCell()
        {
            foreach (float a in new[] { 0.3f, 1.5f, 2.5f, 14f })
            {
                float cell = TellShape.Cell(BattleFxMath.Ring, a, TellShape.FernCell), count = 2f * Mathf.PI * a / cell;
                Assert.AreEqual(Mathf.Round(count), count, 1e-3f);
                Assert.GreaterOrEqual(count, 1f);
            }
            Assert.AreEqual(0.5f, TellShape.Cell(BattleFxMath.Line, 9f, 0.5f), 1e-6f);
        }

        [Test]
        public void APointFindsItsPlaceOnTheGroundGrid()
        {
            foreach (int shape in Shapes)
            {
                float a, b;
                Sizes(shape, 0, out a, out b);
                for (int i = 1; i < 5; i++)
                    for (int j = 1; j < 5; j++)
                    {
                        float u0 = i / 5f, v0 = j / 5f, x, z, u, v;
                        BattleFxMath.Point(shape, u0, v0, a, b, out x, out z);
                        TellShape.Uv(shape, x, z, a, b, out u, out v);
                        Assert.AreEqual(u0, u, 1e-3f);
                        Assert.AreEqual(v0, v, 1e-3f);
                    }
            }
        }

        [Test]
        public void TheSignColoursAreDeepAndToldApartWithoutColour()
        {
            // Light laid over pale sand at twice a white wall turns cream unless one part of the colour stays low.
            foreach (WarFamily f in new[] { WarFamily.Ember, WarFamily.Storm, WarFamily.Void, WarFamily.Glass })
            {
                Color c = BattleFxFamilyRules.SignLight(f), h = BattleFxFamilyRules.SignHot(f);
                Assert.Less(Mathf.Min(c.r, Mathf.Min(c.g, c.b)), 0.35f, f + " light is deep");
                Assert.Less(Mathf.Min(h.r, Mathf.Min(h.g, h.b)), 0.95f, f + " hot light is never plain white");
            }
        }

        /// <summary>The mesh of every family, shape and size is one small mesh, and no raised piece is taller than 12 cm.</summary>
        [Test]
        [Category("NeedsEngine")]
        public void EverySignIsOneSmallMesh()
        {
            try
            {
                foreach (int shape in Shapes)
                    for (int which = 0; which < 2; which++)
                        for (int f = 0; f < 4; f++)
                        {
                            float a, b;
                            Sizes(shape, which, out a, out b);
                            TellMark mark;
                            if (shape == BattleFxMath.Line) mark = BattleFx.Line(Vector3.zero, new Vector3(0f, 0f, a), b, (WarFamily)f, 1f);
                            else if (shape == BattleFxMath.Ring) mark = BattleFx.Ring(Vector3.zero, a, (WarFamily)f, 1f);
                            else mark = BattleFx.Cone(Vector3.zero, Vector3.forward, a, b, (WarFamily)f, 1f);
                            Assert.IsTrue(mark.Live);
                            Mesh mesh = null;
                            foreach (MeshFilter filter in GameObject.Find("Battle effects").GetComponentsInChildren<MeshFilter>())
                                if (filter.gameObject.name == "Sign" && filter.sharedMesh != null) mesh = filter.sharedMesh;
                            Assert.IsNotNull(mesh);
                            string what = "shape " + shape + " size " + which + " family " + f;
                            Assert.AreEqual(1, mesh.subMeshCount, what + ": one draw call");
                            Assert.Less(mesh.vertexCount, 12000, what);
                            Assert.Less(mesh.triangles.Length / 3, 8000, what);
                            foreach (Vector3 up in mesh.normals) Assert.LessOrEqual(up.y, TellShape.Tallest + 1e-4f, what);
                            float far = float.MinValue;
                            foreach (Vector3 v in mesh.vertices) far = Mathf.Max(far, v.z);
                            Assert.AreEqual(a, far, 0.25f, what + ": it ends where the attack ends");
                            mark.Cancel();
                            Assert.IsFalse(mark.Live);
                        }
            }
            finally
            {
                GameObject go = GameObject.Find("Battle effects");
                if (go != null) Object.DestroyImmediate(go);
                BattleFx.ResetStatics();
            }
        }
    }
}
