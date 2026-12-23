using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The surfaces of the own pieces, and the step from a finished builder to one drawn object.</summary>
    public static class AvenueLook
    {
        private static Material[] _mats;

        /// <summary>Forgets the materials (called by Avenues.ResetStatics).</summary>
        public static void ResetStatics() { _mats = null; }

        /// <summary>The sixteen shared materials in the order of AvenueMat; the first ten are those of the street life.</summary>
        public static Material[] Materials
        {
            get
            {
                if (_mats != null && _mats[0] != null) return _mats;
                _mats = new Material[AvenueMeshes.Surfaces];
                Material[] life = LookLifeProps.Materials;
                for (int i = 0; i < life.Length && i < (int)AvenueMat.Gilt; i++) _mats[i] = life[i];
                _mats[(int)AvenueMat.Gilt] = LookMats.For("a_gilt");
                _mats[(int)AvenueMat.Violet] = LookMats.GearGlow(new Color(0.62f, 0.30f, 1f), 1.7f);
                _mats[(int)AvenueMat.Sea] = LookMats.GearGlow(new Color(0.16f, 0.86f, 0.80f), 1.5f);
                _mats[(int)AvenueMat.Soil] = LookMats.For("a_soil");
                _mats[(int)AvenueMat.Pale] = LookMats.For("a_trim");
                LookRow water = new LookRow { Map = "StoneTrim", Tile = 3f, Desat = 1f, Bump = 0.05f, Smooth = 1f, SmoothAdd = 0.55f, Macro = 0.3f, Grime = 0f, Moss = 0f, Dust = 0f, Snow = 0.4f, Wet = 1f };
                _mats[(int)AvenueMat.Water] = LookMats.Make("Look puddle", water, LookMats.TintTo(water, new Color(0.035f, 0.042f, 0.05f)));
                for (int i = 0; i < _mats.Length; i++) if (_mats[i] == null) _mats[i] = Mats.DarkMetal;
                return _mats;
            }
        }

        /// <summary>Makes one object that uses only the surfaces it needs. Null when nothing was built.</summary>
        public static MeshRenderer Draw(MeshBuilder b, Transform root, ref int faces)
        {
            if (b.VertexCount == 0) return null;
            List<Material> used = new List<Material>();
            List<List<int>> parts = new List<List<int>>();
            for (int i = 0; i < b.SubmeshCount; i++)
            {
                if (!b.HasGeometry(i)) continue;
                used.Add(Materials[i]);
                IReadOnlyList<int> t = b.Triangles(i);
                parts.Add(t as List<int> ?? new List<int>(t));
                faces += t.Count / 3;
            }
            Mesh mesh = new Mesh { name = "Avenue pieces" };
            if (b.VertexCount > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(b.Vertices);
            mesh.SetNormals(b.Normals);
            mesh.SetUVs(0, b.UVs);
            mesh.subMeshCount = parts.Count;
            for (int i = 0; i < parts.Count; i++) mesh.SetTriangles(parts[i], i, false);
            mesh.RecalculateBounds();
            GameObject go = Shapes.MeshObject("Avenue pieces", mesh, used.ToArray(), root, false);
            OwnedMeshes.Track(go, mesh);
            mesh.UploadMeshData(true);
            return go.GetComponent<MeshRenderer>();
        }
    }
}
