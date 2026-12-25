using System.Collections.Generic;
using System.Runtime.InteropServices;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// Makes one mesh out of many placed kit pieces that wear the same surface. Unity's own joining cannot read the packed
    /// normals of kit meshes: it leaves them out, and stone turns into white stripes. Here the packed vertices of LookKit
    /// (place, normal, shade, uv: 24 bytes) are moved and copied as they are.
    /// </summary>
    public static class LookJoin
    {
        /// <summary>The vertex of a kit file, exactly as LookKit lays it out.</summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct Packed
        {
            public Vector3 At;
            public uint Normal, Shade, Uv;
        }

        private const int Stride = 24;
        private const MeshUpdateFlags Quiet = MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontRecalculateBounds;

        /// <summary>
        /// The same list as Mesh.CombineMeshes takes (mesh, submesh, matrix), one mesh with one submesh back. Only the
        /// vertices that a piece really uses are copied. A mesh of another kind is left out with one warning. With "sized"
        /// the first texture coordinate tells how tall the piece is, in metres (crystals: their pattern grows with them).
        /// </summary>
        public static Mesh Pieces(string name, List<CombineInstance> pieces, bool sized = false)
        {
            Mesh mesh = new Mesh { name = name };
            Into(mesh, pieces, sized);
            return mesh;
        }

        /// <summary>The same into a mesh that exists already; what it held is gone.</summary>
        public static void Into(Mesh mesh, List<CombineInstance> pieces, bool sized = false)
        {
            if (mesh == null) return;
            string name = mesh.name;
            mesh.Clear();
            List<Packed> vertices = new List<Packed>(4096);
            List<uint> indices = new List<uint>(8192);
            Vector3 lo = Vector3.one * float.MaxValue, hi = Vector3.one * float.MinValue;
            int left = 0;
            for (int i = 0; pieces != null && i < pieces.Count; i++)
            {
                Mesh from = pieces[i].mesh;
                if (from == null) continue;
                if (!from.isReadable || from.GetVertexBufferStride(0) != Stride || from.GetVertexAttributeFormat(VertexAttribute.Normal) != VertexAttributeFormat.SNorm8)
                {
                    left++;
                    continue;
                }
                using (Mesh.MeshDataArray all = Mesh.AcquireReadOnlyMeshData(from))
                    Add(all[0], pieces[i].subMeshIndex, pieces[i].transform, sized, from.bounds.size, vertices, indices, ref lo, ref hi);
            }
            if (left > 0) Log.Warn("Look join " + name + ": " + left + " pieces are no kit meshes and were left out.");
            mesh.SetVertexBufferParams(vertices.Count,
                new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
                new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4),
                new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float16, 2));
            mesh.SetIndexBufferParams(indices.Count, IndexFormat.UInt32);
            if (vertices.Count == 0) return;
            mesh.SetVertexBufferData(vertices, 0, 0, vertices.Count, 0, Quiet);
            mesh.SetIndexBufferData(indices, 0, 0, indices.Count, Quiet);
            Bounds bounds = new Bounds((lo + hi) * 0.5f, hi - lo);
            mesh.subMeshCount = 1;
            SubMeshDescriptor whole = new SubMeshDescriptor(0, indices.Count);
            whole.bounds = bounds;
            whole.vertexCount = vertices.Count;
            mesh.SetSubMesh(0, whole, Quiet);
            mesh.bounds = bounds;
        }

        /// <summary>
        /// Adds one submesh of a kit mesh to plain lists, moved by a matrix: for things that are put together anew from kit
        /// parts, such as the sculpted guns. False when the mesh is of another kind.
        /// </summary>
        public static bool Read(Mesh from, int submesh, Matrix4x4 at, List<Vector3> points, List<Vector3> normals, List<Color32> shades, List<Vector2> uvs, List<int> indices)
        {
            if (from == null || !from.isReadable || from.GetVertexBufferStride(0) != Stride || from.GetVertexAttributeFormat(VertexAttribute.Normal) != VertexAttributeFormat.SNorm8) return false;
            if (submesh < 0 || submesh >= from.subMeshCount) return false;
            Matrix4x4 turn = at.inverse.transpose;
            bool mirrored = at.determinant < 0f;
            using (Mesh.MeshDataArray all = Mesh.AcquireReadOnlyMeshData(from))
            {
                NativeArray<Packed> source = all[0].GetVertexData<Packed>(0);
                NativeArray<uint> index = all[0].GetIndexData<uint>();
                SubMeshDescriptor range = all[0].GetSubMesh(submesh);
                int[] place = new int[source.Length];
                for (int k = 0; k < range.indexCount; k++)
                {
                    int corner = !mirrored ? k : k - k % 3 + (k % 3 == 1 ? 2 : k % 3 == 2 ? 1 : 0);
                    int v = (int)index[range.indexStart + corner] + range.baseVertex;
                    if (place[v] == 0)
                    {
                        Packed p = source[v];
                        Vector3 n = turn.MultiplyVector(Unpacked(p.Normal));
                        float length = n.magnitude;
                        points.Add(at.MultiplyPoint3x4(p.At));
                        normals.Add(length > 1e-6f ? n / length : Vector3.up);
                        shades.Add(new Color32((byte)p.Shade, (byte)(p.Shade >> 8), (byte)(p.Shade >> 16), (byte)(p.Shade >> 24)));
                        uvs.Add(new Vector2(Mathf.HalfToFloat((ushort)p.Uv), Mathf.HalfToFloat((ushort)(p.Uv >> 16))));
                        place[v] = points.Count;
                    }
                    indices.Add(place[v] - 1);
                }
            }
            return true;
        }

        /// <summary>How tall a kit crystal of this modelled size stands under a matrix. A slim one counts by its width.</summary>
        public static float Tall(Matrix4x4 at, Vector3 size)
        {
            float high = ((Vector3)at.GetColumn(1)).magnitude * size.y;
            float wide = Mathf.Max(((Vector3)at.GetColumn(0)).magnitude * size.x, ((Vector3)at.GetColumn(2)).magnitude * size.z);
            return Mathf.Min(high, wide * 3f);
        }

        private static void Add(Mesh.MeshData from, int submesh, Matrix4x4 at, bool sized, Vector3 size, List<Packed> vertices, List<uint> indices, ref Vector3 lo, ref Vector3 hi)
        {
            if (submesh < 0 || submesh >= from.subMeshCount) return;
            NativeArray<Packed> source = from.GetVertexData<Packed>(0);
            NativeArray<uint> index = from.GetIndexData<uint>();
            SubMeshDescriptor range = from.GetSubMesh(submesh);
            Matrix4x4 turn = at.inverse.transpose;
            // A mirrored piece must also turn its triangles round, or one looks at their backs.
            bool mirrored = at.determinant < 0f;
            uint tall = sized ? Mathf.FloatToHalf(Tall(at, size)) : 0u;
            int[] place = new int[source.Length];
            for (int k = 0; k < range.indexCount; k++)
            {
                int corner = !mirrored ? k : k - k % 3 + (k % 3 == 1 ? 2 : k % 3 == 2 ? 1 : 0);
                int v = (int)index[range.indexStart + corner] + range.baseVertex;
                if (place[v] == 0)
                {
                    Packed p = source[v];
                    p.At = at.MultiplyPoint3x4(p.At);
                    p.Normal = Turned(p.Normal, turn);
                    if (sized) p.Uv = (p.Uv & 0xffff0000u) | tall;
                    lo = Vector3.Min(lo, p.At);
                    hi = Vector3.Max(hi, p.At);
                    vertices.Add(p);
                    place[v] = vertices.Count;
                }
                indices.Add((uint)(place[v] - 1));
            }
        }

        /// <summary>A packed normal turned by a matrix. The fourth byte stays as it is.</summary>
        public static uint Turned(uint packed, Matrix4x4 turn)
        {
            Vector3 n = Unpacked(packed);
            n = turn.MultiplyVector(n);
            float length = n.magnitude;
            n = length > 1e-6f ? n / length : Vector3.up;
            return (uint)(byte)(sbyte)Mathf.RoundToInt(n.x * 127f) | (uint)(byte)(sbyte)Mathf.RoundToInt(n.y * 127f) << 8
                | (uint)(byte)(sbyte)Mathf.RoundToInt(n.z * 127f) << 16 | (packed & 0xff000000u);
        }

        /// <summary>The direction in a packed normal.</summary>
        public static Vector3 Unpacked(uint packed)
        {
            return new Vector3((sbyte)(byte)(packed & 255u) / 127f, (sbyte)(byte)((packed >> 8) & 255u) / 127f, (sbyte)(byte)((packed >> 16) & 255u) / 127f);
        }
    }
}
