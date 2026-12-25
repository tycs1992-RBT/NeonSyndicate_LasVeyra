using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The hills on the freed lots: soft slopes, a level rim, and the very triangles one stands on.</summary>
    public sealed class LookHillsTests
    {
        private static MeshBuilder Hill()
        {
            MeshBuilder b = new MeshBuilder(1);
            Vector3 top = new Vector3(0f, 3f, 0f);
            Vector3[] rim = { new Vector3(-9f, LookHills.Rim, -9f), new Vector3(-9f, LookHills.Rim, 9f), new Vector3(9f, LookHills.Rim, 9f), new Vector3(9f, LookHills.Rim, -9f) };
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = rim[i], c = rim[(i + 1) % 4];
                b.Triangle(0, a, c, top, Vector3.Cross(c - a, top - a).normalized, Vector2.zero, Vector2.zero, Vector2.zero);
            }
            return b;
        }

        [Test]
        public void TheRimLooksUpAndTheTopIsOneSoftPoint()
        {
            MeshBuilder b = Hill();
            Vector3[] before = b.Vertices.ToArray();
            LookHills.Soften(b);
            CollectionAssert.AreEqual(before, b.Vertices.ToArray(), "what one sees stays what one stands on");
            for (int i = 0; i < b.VertexCount; i++)
            {
                Assert.AreEqual(1f, b.Normals[i].magnitude, 1e-3f);
                Assert.Greater(b.Normals[i].y, 0.999f, "rim and summit of an even hill look straight up");
            }
        }

        [Test]
        public void TheSmithGoesBareheadedAndTheOthersKeepTheirHats()
        {
            Assert.IsTrue(LookClothRules.BareHeaded("men_artisan"));
            Assert.IsTrue(LookClothRules.BareHeaded("artisan"));
            Assert.IsFalse(LookClothRules.BareHeaded("men_trader"));
            Assert.IsFalse(LookClothRules.BareHeaded("robe"));
            Assert.IsFalse(LookClothRules.BareHeaded(null));
        }
    }
}
