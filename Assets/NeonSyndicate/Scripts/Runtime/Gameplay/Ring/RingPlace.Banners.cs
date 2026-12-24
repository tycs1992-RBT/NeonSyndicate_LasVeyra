using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NeonSyndicate
{
    /// <summary>
    /// The four hanging banners behind the rim. The kit holds them inside the one mesh of the ring; here they are cut out, so
    /// that a banner between the camera and Malik can step out of the view by itself (RingPlace.View.cs).
    /// </summary>
    public sealed partial class RingPlace
    {
        /// <summary>Cuts the banners out of a mesh of the ring, places them on their own and gives back what is left.</summary>
        private Mesh CutBanners(Mesh from, Material[] mats, string name, bool shadows)
        {
            if (from == null || !from.isReadable) return from;
            try
            {
                Vector3[] at = from.vertices;
                int subs = from.subMeshCount, banners = RingLayout.Banners;
                List<int>[] rest = Lists(subs);
                List<int>[][] cut = new List<int>[banners][];
                bool any = false;
                for (int b = 0; b < banners; b++) cut[b] = Lists(subs);
                for (int s = 0; s < subs; s++)
                {
                    int[] t = from.GetTriangles(s);
                    for (int i = 0; i + 2 < t.Length; i += 3)
                    {
                        Vector3 mid = (at[t[i]] + at[t[i + 1]] + at[t[i + 2]]) / 3f;
                        int b = RingLayout.BannerNear(mid);
                        List<int> to = b < 0 ? rest[s] : cut[b][s];
                        to.Add(t[i]);
                        to.Add(t[i + 1]);
                        to.Add(t[i + 2]);
                        any |= b >= 0;
                    }
                }
                if (!any) return from;
                for (int b = 0; b < banners; b++)
                {
                    Mesh piece = Piece(from, at, cut[b], name + " banner " + b);
                    if (piece == null) continue;
                    GameObject go = Shapes.MeshObject(piece.name, piece, mats, transform, shadows);
                    go.isStatic = false;
                    NoteTall(go.GetComponent<Renderer>());
                }
                return Piece(from, at, rest, name + " without banners") ?? from;
            }
            catch (Exception e)
            {
                Log.Exception("Proving Ring banners", e);
                return from;
            }
        }

        private static List<int>[] Lists(int count)
        {
            List<int>[] l = new List<int>[count];
            for (int i = 0; i < count; i++) l[i] = new List<int>();
            return l;
        }

        /// <summary>A mesh of only these triangles, with every channel the look reads.</summary>
        private Mesh Piece(Mesh from, Vector3[] at, List<int>[] tris, string name)
        {
            int[] map = new int[at.Length];
            for (int i = 0; i < map.Length; i++) map[i] = -1;
            List<int> used = new List<int>();
            for (int s = 0; s < tris.Length; s++)
                for (int i = 0; i < tris[s].Count; i++)
                {
                    int v = tris[s][i];
                    if (map[v] < 0)
                    {
                        map[v] = used.Count;
                        used.Add(v);
                    }
                    tris[s][i] = map[v];
                }
            if (used.Count == 0) return null;
            Mesh m = Own(new Mesh { name = name, indexFormat = used.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 });
            m.SetVertices(Pick(at, used));
            if (from.normals.Length == at.Length) m.SetNormals(Pick(from.normals, used));
            if (from.tangents.Length == at.Length) m.SetTangents(Pick(from.tangents, used));
            if (from.colors.Length == at.Length) m.SetColors(Pick(from.colors, used));
            List<Vector4> uv = new List<Vector4>();
            for (int c = 0; c < 4; c++)
            {
                from.GetUVs(c, uv);
                if (uv.Count == at.Length) m.SetUVs(c, Pick(uv, used));
            }
            m.subMeshCount = tris.Length;
            for (int s = 0; s < tris.Length; s++) m.SetTriangles(tris[s], s, false);
            m.RecalculateBounds();
            return m;
        }

        private static List<T> Pick<T>(IReadOnlyList<T> all, List<int> used)
        {
            List<T> l = new List<T>(used.Count);
            for (int i = 0; i < used.Count; i++) l.Add(all[used[i]]);
            return l;
        }
    }
}
