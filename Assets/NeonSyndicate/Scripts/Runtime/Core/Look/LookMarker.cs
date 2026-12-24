using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Fable F4 wayside: the look of a world marker. A slim cut stone hangs point down above head height in the marker's
    /// own colour, held in a brass collar, and a thin ring of light with twelve ticks lies on the ground under it. Two
    /// meshes for every marker of the game; the surfaces are the cached ones of their colour.
    /// </summary>
    public static class LookMarker
    {
        /// <summary>How high the point of the stone hangs: above every head.</summary>
        public const float Hang = 2.8f;
        /// <summary>The length of the stone before it grows with the distance.</summary>
        public const float Length = 0.95f;

        private static Mesh _stone, _ring;
        private static int _frame = -1;
        private static bool _hasEye;
        private static Vector3 _eye;

        /// <summary>Called through the reset hub.</summary>
        public static void ResetStatics()
        {
            _stone = null;
            _ring = null;
            _frame = -1;
            _hasEye = false;
        }

        /// <summary>Where the camera is this frame (looked up once a frame for all markers). False when there is none.</summary>
        public static bool Eye(out Vector3 eye)
        {
            if (_frame != Time.frameCount)
            {
                _frame = Time.frameCount;
                Camera cam = Camera.main;
                _hasEye = cam != null;
                if (_hasEye) _eye = cam.transform.position;
            }
            eye = _eye;
            return _hasEye;
        }

        /// <summary>
        /// Builds the ring and, when asked for, the hanging stone under a marker. False when the look is off or a surface
        /// is missing: the marker then draws its old shapes.
        /// </summary>
        public static bool Build(Transform root, Color color, float radius, bool hanging, out Transform stone, out Transform ring)
        {
            stone = null;
            ring = null;
            if (!LookWayside.On || root == null) return false;
            Material light = Mats.Marker(new Color(color.r, color.g, color.b, 0.62f));
            Material body = hanging ? LookMats.GearGlow(new Color(color.r, color.g, color.b, 1f), 2.3f) : null;
            if (light == null || (hanging && body == null)) return false;
            if (_ring == null) _ring = RingMesh();
            GameObject r = Shapes.MeshObject("Glow", _ring, new[] { light }, root, false);
            r.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            r.transform.localScale = new Vector3(radius, 1f, radius);
            ring = r.transform;
            if (!hanging) return true;
            if (_stone == null) _stone = StoneMesh();
            GameObject s = Shapes.MeshObject("Chevron", _stone, new[] { body, Mats.Chrome }, root, false);
            s.transform.localPosition = new Vector3(0f, Hang, 0f);
            stone = s.transform;
            return true;
        }

        private static Mesh RingMesh()
        {
            List<Vector2> flat = LookWaysideRules.MarkRing();
            MeshBuilder b = new MeshBuilder(1);
            for (int i = 0; i + 2 < flat.Count; i += 3)
                b.Triangle(0, new Vector3(flat[i].x, 0f, flat[i].y), new Vector3(flat[i + 1].x, 0f, flat[i + 1].y), new Vector3(flat[i + 2].x, 0f, flat[i + 2].y), Vector3.up, flat[i], flat[i + 1], flat[i + 2]);
            return b.ToMesh("Look marker ring");
        }

        /// <summary>
        /// The stone, one unit long, its point at the origin: six cut sides that widen to a girdle and close to a shoulder
        /// (slot 0, alpha 1 at the point down to 0.75 at the root), and above it a brass collar with a finial (slot 1).
        /// </summary>
        private static Mesh StoneMesh()
        {
            List<Vector3> points = new List<Vector3>(), normals = new List<Vector3>();
            List<Color32> shade = new List<Color32>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> crystal = new List<int>(), brass = new List<int>();
            float[] sy = { 0f, 0.60f, 0.90f }, sr = { 0f, 0.17f, 0.085f }, sa = { 1f, 0.9f, 0.75f };
            Lathe(points, normals, shade, uvs, crystal, sy, sr, sa, 6, 0f);
            float[] cy = { 0.86f, 0.97f, 0.985f, 1.02f, 1.12f }, cr = { 0.115f, 0.115f, 0.06f, 0.06f, 0f }, ca = { 1f, 1f, 1f, 1f, 1f };
            Lathe(points, normals, shade, uvs, brass, cy, cr, ca, 8, 22.5f);
            Mesh m = new Mesh { name = "Look marker stone" };
            m.SetVertices(points);
            m.SetNormals(normals);
            m.SetColors(shade);
            m.SetUVs(0, uvs);
            m.subMeshCount = 2;
            m.SetTriangles(crystal, 0, false);
            m.SetTriangles(brass, 1, false);
            m.RecalculateBounds();
            m.RecalculateTangents();
            return m;
        }

        /// <summary>Flat faces around the y axis from ring to ring; every face is turned so that it looks away from the axis.</summary>
        private static void Lathe(List<Vector3> points, List<Vector3> normals, List<Color32> shade, List<Vector2> uvs, List<int> tris, float[] y, float[] r, float[] alpha, int sides, float turn)
        {
            for (int k = 0; k + 1 < y.Length; k++)
            {
                for (int i = 0; i < sides; i++)
                {
                    float a = (turn + i * 360f / sides) * Mathf.Deg2Rad, b = (turn + (i + 1) * 360f / sides) * Mathf.Deg2Rad;
                    Vector3 p0 = new Vector3(Mathf.Cos(a) * r[k], y[k], Mathf.Sin(a) * r[k]), p1 = new Vector3(Mathf.Cos(b) * r[k], y[k], Mathf.Sin(b) * r[k]);
                    Vector3 q0 = new Vector3(Mathf.Cos(a) * r[k + 1], y[k + 1], Mathf.Sin(a) * r[k + 1]), q1 = new Vector3(Mathf.Cos(b) * r[k + 1], y[k + 1], Mathf.Sin(b) * r[k + 1]);
                    Vector3 middle = new Vector3(0f, (y[k] + y[k + 1]) * 0.5f, 0f);
                    if (r[k] > 0f) Face(points, normals, shade, uvs, tris, p0, p1, q1, alpha[k], alpha[k], alpha[k + 1], middle);
                    if (r[k + 1] > 0f) Face(points, normals, shade, uvs, tris, p0, q1, q0, alpha[k], alpha[k + 1], alpha[k + 1], middle);
                }
            }
        }

        private static void Face(List<Vector3> points, List<Vector3> normals, List<Color32> shade, List<Vector2> uvs, List<int> tris, Vector3 a, Vector3 b, Vector3 c, float aa, float ab, float ac, Vector3 middle)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-12f) return;
            if (Vector3.Dot(n, (a + b + c) / 3f - middle) < 0f)
            {
                Vector3 t = b; b = c; c = t;
                float ta = ab; ab = ac; ac = ta;
                n = -n;
            }
            n.Normalize();
            int i = points.Count;
            points.Add(a); points.Add(b); points.Add(c);
            normals.Add(n); normals.Add(n); normals.Add(n);
            shade.Add(new Color32(255, 255, 128, (byte)Mathf.RoundToInt(aa * 255f)));
            shade.Add(new Color32(255, 255, 128, (byte)Mathf.RoundToInt(ab * 255f)));
            shade.Add(new Color32(255, 255, 128, (byte)Mathf.RoundToInt(ac * 255f)));
            uvs.Add(new Vector2(a.x + a.z, a.y)); uvs.Add(new Vector2(b.x + b.z, b.y)); uvs.Add(new Vector2(c.x + c.z, c.y));
            tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
        }
    }
}
