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
