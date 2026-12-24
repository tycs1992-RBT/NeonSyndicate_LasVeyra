using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The soft edges between two kinds of ground: the border of the snow and the foot of a rise of the land.</summary>
    public sealed class GroundHemTests
    {
        [Test]
        public void TheSnowIsWholeOnItsLineAndGoneOutside()
        {
            foreach (float level in new[] { 0f, CityLayout.SnowThinBand })
            {
                // LookPatch.shader: whole from about 0.43 up, gone below 0.2.
                Assert.GreaterOrEqual(SnowMesher.HemShare(level, level), 0.45f, "the straight edge of the ground below must stay hidden");
                Assert.AreEqual(0f, SnowMesher.HemShare(level - SnowMesher.Fray, level), 1e-4f);
                Assert.AreEqual(1f, SnowMesher.HemShare(level + SnowMesher.Fray, level), 1e-4f);
                Assert.Less(SnowMesher.HemShare(level - 7f, level), 0.2f, "seven metres outside nothing is left");
            }
        }

        [Test]
        public void TheEdgeOfTheSnowGetsASkinAndTheRestNone()
        {
            const float size = 40f;
            int edges = 0, bare = 0, deep = 0;
            for (float x = -1600f; x < 400f; x += size)
                for (float z = 400f; z < 1600f; z += size)
                {
                    float least = float.MaxValue, most = float.MinValue;
                    for (int i = 0; i <= 10; i++)
                        for (int j = 0; j <= 10; j++)
                        {
                            float v = CityLayout.SnowCover(x + i * 4f, z + j * 4f);
                            least = Mathf.Min(least, v);
                            most = Mathf.Max(most, v);
                        }
                    MeshBuilder m = new MeshBuilder(1);
                    bool any = SnowMesher.Hem(x, z, x + size, z + size, 0f, 0f, m);
                    Assert.AreEqual(any, m.VertexCount > 0);
                    if (most < -SnowMesher.Fray) { bare++; Assert.IsFalse(any, "bare sand at " + x + ", " + z); }
                    else if (least > SnowMesher.Step) { deep++; Assert.IsFalse(any, "deep snow at " + x + ", " + z); }
                    else if (least < 0f && most > 0f) { edges++; Assert.IsTrue(any, "the edge at " + x + ", " + z); }
                    if (any) LooksUp(m, 0, x + "," + z);
                }
            Assert.Greater(edges, 10);
            Assert.Greater(bare, 10);
            Assert.Greater(deep, 10);
        }

        [Test]
        public void ARiseOfTheLandRunsOutPastItsFoot()
        {
            WildPiece p = new WildPiece { Kind = WildPieceKind.Swell, Position = new Vector3(20f, 0f, -30f), Yaw = 35f, Size = new Vector3(100f, 4f, 70f), Seed = 4711 };
            Assert.IsTrue(WildsShapes.HasSkin(p.Kind));
            MeshBuilder m = new MeshBuilder(WildsShapes.MatCount);
            WildsShapes.Skin(m, p);
            int sub = (int)WildsShapes.SkinOf(p);
            Assert.Greater(m.Triangles(sub).Count, 0);
            LooksUp(m, sub, "swell");
            float far = 0f;
            Quaternion back = QMath.AY(-p.Yaw);
            foreach (Vector3 v in m.Vertices)
            {
                Vector3 l = back * (v - p.Position);
                far = Mathf.Max(far, Mathf.Sqrt(l.x * l.x / 2500f + l.z * l.z / 1225f));
            }
            Assert.Greater(far, 1.03f, "past the foot of the rise");
            Assert.Less(far, 1.30f, "and not across the land");
        }

        private static void LooksUp(MeshBuilder m, int sub, string what)
        {
            for (int t = 0; t < m.Triangles(sub).Count; t += 3)
            {
                Vector3 a = m.Vertices[m.Triangles(sub)[t]], b = m.Vertices[m.Triangles(sub)[t + 1]], c = m.Vertices[m.Triangles(sub)[t + 2]];
                Assert.Greater(Vector3.Cross(b - a, c - a).y, 0f, what + ": triangle " + t / 3 + " looks down");
            }
        }
    

        /// <summary>With the look, the rises of the frost land are earth that the snow of the map lies on; without it they are snow.</summary>
        [Test]
        public void RisesOfTheFrostLandAreEarthWhereTheMapLaysTheSnow()
        {
            bool was = WildsShapes.SnowFromRegion;
            try
            {
                WildsShapes.SnowFromRegion = false;
                Assert.AreEqual(WildMat.Snow, WildsShapes.GroundOf(WildBiome.FrostTaiga), "without the look");
                WildMat steppe = WildsShapes.GroundOf(WildBiome.ScrubSteppe);
                WildsShapes.SnowFromRegion = true;
                Assert.AreEqual(steppe, WildsShapes.GroundOf(WildBiome.FrostTaiga), "the same earth as the steppe beside it");
                Assert.AreEqual(steppe, WildsShapes.GroundOf(WildBiome.ScrubSteppe), "the other lands stay as they were");
            }
            finally { WildsShapes.SnowFromRegion = was; }
        }
    }
}
