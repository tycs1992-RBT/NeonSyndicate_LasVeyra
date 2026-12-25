using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Makes the drawn Blender parts of the open world solid, so what you see is what stops you. LookField notes every part
    /// it places; at the end of the city build the notes become one collision mesh per square of ground. Parts with an owner
    /// (rooms, keeps, the wilds) keep the collision of that owner.
    /// </summary>
    public static class LookSolid
    {
        private const float Cell = 48f;

        private sealed class Coarse { public Vector3[] Points; public int[] Faces; }

        private sealed class Batch
        {
            public readonly List<Vector3> Points = new List<Vector3>(512);
            public readonly List<int> Faces = new List<int>(1536);
        }

        private static readonly List<KeyValuePair<string, Matrix4x4>> Notes = new List<KeyValuePair<string, Matrix4x4>>(4096);
        private static readonly Dictionary<string, Coarse> Meshes = new Dictionary<string, Coarse>(System.StringComparer.Ordinal);
        private static Transform _root;
        private static bool _closed;

        /// <summary>What the last build made, for the debug tools.</summary>
        public static int Squares, Copies, Triangles;

        public static void ResetStatics()
        {
            Notes.Clear();
            Meshes.Clear();
            _root = null;
            _closed = false;
            Squares = Copies = Triangles = 0;
        }

        /// <summary>Remembers one placed part (called by LookField for parts without an owner).</summary>
        public static void Note(string part, Matrix4x4 m)
        {
            if (_closed || (LookSolidRules.Boxes(part) == null && !LookSolidRules.UsesMesh(part))) return;
            float y = m.m13;
            if (y > 700f || y < -30f) return;
            Notes.Add(new KeyValuePair<string, Matrix4x4>(part, m));
        }

        /// <summary>Gives the placed arches near home a solid of their own shape (called once, when all of them stand).</summary>
        public static void Stand(Transform root)
        {
            if (root == null || !LookKit.On) return;
            foreach (MeshFilter f in root.GetComponentsInChildren<MeshFilter>())
            {
                MeshRenderer r = f.GetComponent<MeshRenderer>();
                if (!LookSolidRules.Stands(f.name) || r == null || !r.enabled || f.sharedMesh == null || !f.sharedMesh.isReadable || f.transform.position.y > 100f) continue;
                GameObject go = new GameObject("Look solid arch");
                go.layer = Layers.World;
                go.transform.SetParent(f.transform, false);
                go.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh;
            }
        }

        /// <summary>Turns the notes so far into collision. The last call of the boot closes the book: later parts are effects.</summary>
        public static void Build(bool last)
        {
            if (Notes.Count > 0)
            {
                float t0 = Time.realtimeSinceStartup;
                Dictionary<long, Batch> cells = new Dictionary<long, Batch>();
                for (int i = 0; i < Notes.Count; i++) Add(cells, Notes[i].Key, Notes[i].Value);
                Raise(cells);
                Log.Info("[LOOK] solid parts: " + Copies + " copies, " + Squares + " squares, " + Triangles + " triangles, " + Mathf.RoundToInt((Time.realtimeSinceStartup - t0) * 1000f) + " ms");
            }
            Notes.Clear();
            _closed = last;
            if (last) Meshes.Clear();
        }

        private static void Add(Dictionary<long, Batch> cells, string part, Matrix4x4 m)
        {
            LookPart p = LookKit.Get(part);
            if (p == null) return;
            if (part.StartsWith(MountRules.Style, System.StringComparison.Ordinal)) { Mount(cells, part, p, m); return; }
            float high = p.Bounds.size.y * ((Vector3)m.GetColumn(1)).magnitude;
            if (LookSolidRules.Natural(part) && high < LookSolidRules.LowestRock) return;
            Vector3 c = m.MultiplyPoint3x4(p.Bounds.center);
            long key = ((long)Mathf.FloorToInt(c.x / Cell) << 32) ^ (uint)Mathf.FloorToInt(c.z / Cell);
            Batch b;
            if (!cells.TryGetValue(key, out b)) { b = new Batch(); cells.Add(key, b); }
            // A part placed mirrored has its faces turned round.
            bool turned = Vector3.Dot(Vector3.Cross(m.GetColumn(0), m.GetColumn(1)), m.GetColumn(2)) < 0f;
            Bounds[] boxes = LookSolidRules.Boxes(part);
            if (boxes != null)
                for (int i = 0; i < boxes.Length; i++) Box(b, m, boxes[i], turned);
            if (LookSolidRules.UsesMesh(part))
            {
                Coarse s = Shape(part, p);
                int from = b.Points.Count;
                for (int i = 0; i < s.Points.Length; i++) b.Points.Add(m.MultiplyPoint3x4(s.Points[i]));
                for (int i = 0; i + 2 < s.Faces.Length; i += 3) Face(b, from + s.Faces[i], from + s.Faces[i + 1], from + s.Faces[i + 2], turned);
            }
            Copies++;
        }

        /// <summary>A mountain: its slopes inside the map feel exactly as they look, everything beyond the border needs no solid.</summary>
        private static void Mount(Dictionary<long, Batch> cells, string part, LookPart p, Matrix4x4 m)
        {
            Coarse s = Shape(part, p, 0);
            const float most = CityLayout.MapHalf + 12f;
            int[] at = new int[s.Points.Length];
            Vector3[] w = new Vector3[s.Points.Length];
            for (int i = 0; i < w.Length; i++) { w[i] = m.MultiplyPoint3x4(s.Points[i]); at[i] = -1; }
            Batch b = null;
            for (int i = 0; i + 2 < s.Faces.Length; i += 3)
            {
                bool inside = false;
                for (int k = 0; k < 3 && !inside; k++) { Vector3 v = w[s.Faces[i + k]]; inside = v.y > -3f && Mathf.Abs(v.x) < most && Mathf.Abs(v.z) < most; }
                if (!inside) continue;
                if (b == null)
                {
                    long key = ((long)Mathf.FloorToInt(m.m03 / Cell) << 32) ^ (uint)Mathf.FloorToInt(m.m23 / Cell);
                    if (!cells.TryGetValue(key, out b)) { b = new Batch(); cells.Add(key, b); }
                }
                for (int k = 0; k < 3; k++)
                {
                    int v = s.Faces[i + k];
                    if (at[v] < 0) { at[v] = b.Points.Count; b.Points.Add(w[v]); }
                    b.Faces.Add(at[v]);
                }
            }
            if (b != null) Copies++;
        }

        private static Coarse Shape(string part, LookPart p, int level = 2)
        {
            Coarse s;
            if (Meshes.TryGetValue(part, out s)) return s;
            Mesh mesh = p.Levels[Mathf.Min(level, p.Levels.Length - 1)];
            s = new Coarse { Points = mesh.vertices, Faces = mesh.triangles };
            Meshes.Add(part, s);
            return s;
        }

        private static void Face(Batch b, int i, int j, int k, bool turned)
        {
            b.Faces.Add(i);
            b.Faces.Add(turned ? k : j);
            b.Faces.Add(turned ? j : k);
        }

        private static readonly int[] Sides = { 0, 2, 3, 0, 3, 1, 4, 5, 7, 4, 7, 6, 0, 1, 5, 0, 5, 4, 2, 6, 7, 2, 7, 3, 0, 4, 6, 0, 6, 2, 1, 3, 7, 1, 7, 5 };

        private static void Box(Batch b, Matrix4x4 m, Bounds box, bool turned)
        {
            int from = b.Points.Count;
            Vector3 lo = box.min, hi = box.max;
            for (int i = 0; i < 8; i++) b.Points.Add(m.MultiplyPoint3x4(new Vector3((i & 1) == 0 ? lo.x : hi.x, (i & 2) == 0 ? lo.y : hi.y, (i & 4) == 0 ? lo.z : hi.z)));
            for (int i = 0; i < Sides.Length; i += 3) Face(b, from + Sides[i], from + Sides[i + 1], from + Sides[i + 2], turned);
        }

        /// <summary>Makes the meshes on this thread, bakes them for the physics on all threads, then switches them on.</summary>
        private static void Raise(Dictionary<long, Batch> cells)
        {
            if (_root == null) _root = new GameObject("Look solids").transform;
            List<Mesh> meshes = new List<Mesh>(cells.Count);
            foreach (KeyValuePair<long, Batch> cell in cells)
            {
                Batch b = cell.Value;
                if (b.Faces.Count == 0) continue;
                Mesh mesh = new Mesh { name = "Look solid", indexFormat = b.Points.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
                mesh.SetVertices(b.Points);
                mesh.SetTriangles(b.Faces, 0);
                meshes.Add(mesh);
                Triangles += b.Faces.Count / 3;
            }
            int[] ids = new int[meshes.Count];
            for (int i = 0; i < ids.Length; i++) ids[i] = meshes[i].GetInstanceID();
            Parallel.For(0, ids.Length, i => Physics.BakeMesh(ids[i], false));
            for (int i = 0; i < meshes.Count; i++)
            {
                GameObject go = new GameObject("Look solid");
                go.layer = Layers.World;
                go.transform.SetParent(_root, false);
                go.AddComponent<MeshCollider>().sharedMesh = OwnedMeshes.Track(go, meshes[i]);
                go.isStatic = true;
                Squares++;
            }
        }
    }
}
