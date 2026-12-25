using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>Kit pieces joined into one mesh keep their surface directions, their faces and their size.</summary>
    public sealed class LookJoinTests
    {
        [Test]
        public void APackedNormalTurnsWithItsPiece()
        {
            uint up = 127u << 8 | 0x7f000000u;
            uint turned = LookJoin.Turned(up, Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, -90f)).inverse.transpose);
            Assert.That(Vector3.Distance(LookJoin.Unpacked(turned), Vector3.right), Is.LessThan(0.02f));
            Assert.That(turned & 0xff000000u, Is.EqualTo(0x7f000000u), "the fourth byte stays");
        }

        [Test]
        public void ACrystalKnowsHowTallItStands()
        {
            Assert.That(LookJoin.Tall(Matrix4x4.TRS(Vector3.one, Quaternion.Euler(20f, 40f, 0f), Vector3.one * 7f), Vector3.one), Is.EqualTo(7f).Within(0.01f));
            // Modelled in metres and set down as it is: its own height counts.
            Assert.That(LookJoin.Tall(Matrix4x4.Translate(Vector3.one), new Vector3(9f, 11f, 7f)), Is.EqualTo(11f).Within(0.01f));
            // A slim one, ten metres high and one wide: its pattern follows the width, or no band would cross it.
            Assert.That(LookJoin.Tall(Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(1f, 10f, 1f)), Vector3.one), Is.EqualTo(3f).Within(0.01f));
        }

        [Test, Category("NeedsEngine")]
        public void SizedPiecesCarryTheirHeight()
        {
            LookPart part = LookKit.Get("cluster_4");
            Assert.That(part, Is.Not.Null);
            List<CombineInstance> list = new List<CombineInstance>();
            list.Add(new CombineInstance { mesh = part.Levels[0], subMeshIndex = 0, transform = Matrix4x4.Scale(Vector3.one * 2f) });
            list.Add(new CombineInstance { mesh = part.Levels[0], subMeshIndex = 0, transform = Matrix4x4.TRS(Vector3.right * 40f, Quaternion.identity, Vector3.one * 9f) });
            Mesh mesh = LookJoin.Pieces("test", list, true);
            try
            {
                Vector3[] at = mesh.vertices;
                Vector2[] uv = mesh.uv;
                Assert.That(uv.Length, Is.EqualTo(at.Length));
                float whole = LookJoin.Tall(Matrix4x4.identity, part.Levels[0].bounds.size);
                for (int i = 0; i < at.Length; i++) Assert.That(uv[i].x, Is.EqualTo(whole * (at[i].x > 20f ? 9f : 2f)).Within(0.02f));
            }
            finally
            {
                Object.DestroyImmediate(mesh);
            }
        }

        [Test, Category("NeedsEngine")]
        public void JoinedPiecesKeepNormalsFacesAndBounds()
        {
            LookPart part = LookKit.Get("place_choir_stone");
            Assert.That(part, Is.Not.Null);
            List<CombineInstance> list = new List<CombineInstance>();
            Matrix4x4 far = Matrix4x4.TRS(new Vector3(20f, 3f, 0f), Quaternion.Euler(0f, 130f, 0f), new Vector3(1f, 1f, 2f));
            list.Add(new CombineInstance { mesh = part.Levels[0], subMeshIndex = 0, transform = Matrix4x4.identity });
            list.Add(new CombineInstance { mesh = part.Levels[0], subMeshIndex = 0, transform = far });
            list.Add(new CombineInstance { mesh = part.Levels[0], subMeshIndex = 0, transform = Matrix4x4.TRS(new Vector3(-20f, 0f, 0f), Quaternion.identity, new Vector3(-1f, 1f, 1f)) });
            Mesh mesh = LookJoin.Pieces("test", list);
            try
            {
                Assert.That(mesh.GetIndexCount(0), Is.EqualTo(part.Levels[0].GetIndexCount(0) * 3));
                Vector3[] at = mesh.vertices, normal = mesh.normals;
                int[] t = mesh.triangles;
                Assert.That(normal.Length, Is.EqualTo(at.Length));
                int with = 0, against = 0;
                for (int i = 0; i + 2 < t.Length; i += 3)
                {
                    Vector3 face = Vector3.Cross(at[t[i + 1]] - at[t[i]], at[t[i + 2]] - at[t[i]]);
                    if (face.sqrMagnitude < 1e-10f) continue;
                    if (Vector3.Dot(face, normal[t[i]] + normal[t[i + 1]] + normal[t[i + 2]]) >= 0f) with++; else against++;
                }
                Assert.That(against, Is.LessThan(with / 20 + 1), "faces that look against their normals: " + against + " of " + (with + against));
                Assert.That(mesh.bounds.max.x, Is.GreaterThan(19f));
                Assert.That(mesh.bounds.min.x, Is.LessThan(-19f));
            }
            finally
            {
                Object.DestroyImmediate(mesh);
            }
        }
    }
}
