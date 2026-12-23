using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The shape of the Veil's broken moon: a ball of radius 1 whose upper right side has burst. Big pieces have moved out and
    /// tilted, small ones drift away in an arc, and the torn faces show the fire inside (uv.x 1).
    /// </summary>
    public static class LookVeilMoon
    {
        /// <summary>The way each piece leaves, how far it went, and how strongly it claims the surface around it.</summary>
        private static readonly Vector4[] Pieces =
        {
            new Vector4(-0.55f, -0.30f, 0.30f, 0f), new Vector4(0.86f, 0.30f, 0.34f, 0.46f), new Vector4(0.36f, 0.90f, 0.20f, 0.36f),
            new Vector4(0.90f, -0.32f, 0.22f, 0.27f), new Vector4(0.74f, 0.66f, -0.05f, 0.86f), new Vector4(0.60f, 0.52f, 0.66f, 0.20f)
        };
        private static readonly float[] Claim = { 0.60f, 0f, -0.02f, -0.05f, 0.02f, -0.07f };

        /// <summary>The shape as plain lists.</summary>
        public sealed class Data
        {
            public readonly List<Vector3> Points = new List<Vector3>(), Normals = new List<Vector3>();
            public readonly List<Vector2> Marks = new List<Vector2>();
            public readonly List<int> Triangles = new List<int>();
        }

        /// <summary>The piece a point of the surface belongs to.</summary>
        public static int PieceOf(Vector3 n)
        {
            int best = 0;
            float most = float.MinValue;
            for (int i = 0; i < Pieces.Length; i++)
            {
                Vector3 way = new Vector3(Pieces[i].x, Pieces[i].y, Pieces[i].z).normalized;
                // A rough edge: the border between two pieces wanders.
                float k = Vector3.Dot(n, way) + Claim[i] + 0.07f * Mathf.Sin(n.x * 11f + i * 1.7f) * Mathf.Cos(n.y * 13f - i) + 0.04f * Mathf.Sin(n.z * 23f + n.y * 17f + i);
                if (k <= most) continue;
                most = k;
                best = i;
            }
            return best;
        }

        /// <summary>Vertices, normals, marks and triangles, without any Unity object, so a worker thread can make them.</summary>
        public static Data Make()
        {
            Data data = new Data();
            List<Vector3> v = data.Points, n = data.Normals;
            List<Vector2> uv = data.Marks;
            List<int> t = data.Triangles;
            const int rings = 64, sides = 120;
            const float inner = 0.60f;
            Vector3[,] ball = new Vector3[rings + 1, sides + 1];
            for (int r = 0; r <= rings; r++)
                for (int s = 0; s <= sides; s++)
                {
                    float a = r * Mathf.PI / rings, b = s * Mathf.PI * 2f / sides;
                    ball[r, s] = new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b));
                }
            int[,] own = new int[rings, sides];
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < sides; s++) own[r, s] = PieceOf((ball[r, s] + ball[r + 1, s] + ball[r + 1, s + 1] + ball[r, s + 1]).normalized);
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < sides; s++)
                {
                    int p = own[r, s];
                    Vector3 a = ball[r, s], b = ball[r, s + 1], c = ball[r + 1, s + 1], d = ball[r + 1, s];
                    Skin(p, a, b, c, d, v, n, uv, t);
                    // Where the neighbour belongs to another piece there is a torn wall down into the ball.
                    if (own[r, (s + 1) % sides] != p) Torn(p, b, c, inner, v, n, uv, t);
                    if (own[r, (s + sides - 1) % sides] != p) Torn(p, d, a, inner, v, n, uv, t);
                    if (r > 0 && own[r - 1, s] != p) Torn(p, a, b, inner, v, n, uv, t);
                    if (r < rings - 1 && own[r + 1, s] != p) Torn(p, c, d, inner, v, n, uv, t);
                }
            // The burning heart, seen through the gaps.
            for (int r = 0; r < rings; r += 2)
                for (int s = 0; s < sides; s += 2)
                    Face(ball[r, s] * inner * 1.02f, ball[r, s + 2] * inner * 1.02f, ball[r + 2, s + 2] * inner * 1.02f, ball[r + 2, s] * inner * 1.02f, 1f, v, n, uv, t);
            // Splinters on their way out.
            uint seed = 21;
            for (int i = 0; i < 64; i++)
            {
                float far = 1.22f + 1.45f * Next(ref seed) * Next(ref seed), a = Mathf.Lerp(-0.42f, 1.60f, Next(ref seed)) - (far - 1.2f) * 0.35f;
                Vector3 at = new Vector3(Mathf.Cos(a) * far, Mathf.Sin(a) * far, (Next(ref seed) - 0.5f) * 0.55f);
                Rock(at, Mathf.Lerp(0.018f, 0.085f, Next(ref seed) * Next(ref seed)) * (i < 7 ? 2.1f : 1f), ref seed, v, n, uv, t);
            }
            return data;
        }

        /// <summary>The mesh of a finished shape (main thread only).</summary>
        public static Mesh Build(Data d)
        {
            Mesh m = new Mesh { name = "Broken moon" };
            if (d.Points.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(d.Points);
            m.SetNormals(d.Normals);
            m.SetUVs(0, d.Marks);
            m.SetTriangles(d.Triangles, 0, false);
            return m;
        }

        /// <summary>Where a point of a piece lies after the burst: moved out and tilted a little about its own middle.</summary>
        private static Vector3 Out(int piece, Vector3 p)
        {
            Vector4 w = Pieces[piece];
            if (w.w <= 0f) return p;
            Vector3 way = new Vector3(w.x, w.y, w.z).normalized, middle = way * 0.82f;
            Quaternion turn = QMath.AZ(-20f + piece * 11f) * QMath.AX(16f - piece * 6f);
            // They spread to the side more than toward the player, so the gaps can be seen from the ground, and lost some size.
            Vector3 aside = new Vector3(way.x, way.y, way.z * 0.25f).normalized;
            return middle + turn * (p - middle) * 0.90f + aside * w.w;
        }

        private static void Skin(int piece, Vector3 a, Vector3 b, Vector3 c, Vector3 d, List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t)
        {
            int i = v.Count;
            Vector3[] q = { a, b, c, d };
            Vector3 zero = Out(piece, Vector3.zero);
            for (int k = 0; k < 4; k++)
            {
                v.Add(Out(piece, q[k]));
                n.Add((Out(piece, q[k]) - zero).normalized);
                uv.Add(Vector2.zero);
            }
            Turn(i, (q[0] + q[1] + q[2] + q[3]).normalized, piece, v, t);
        }

        private static void Torn(int piece, Vector3 a, Vector3 b, float inner, List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t)
        {
            Vector3 p = Out(piece, a), q = Out(piece, b), r = Out(piece, b * inner), s = Out(piece, a * inner);
            // The edge of the wall keeps the colour of stone, deeper down it burns.
            int i = v.Count;
            Vector3 normal = Vector3.Cross(q - p, s - p).normalized;
            v.Add(p); v.Add(q); v.Add(r); v.Add(s);
            for (int k = 0; k < 4; k++) { n.Add(normal); uv.Add(new Vector2(k < 2 ? 0.12f : 1f, 0f)); }
            // Both sides, because the direction of the border changes.
            t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3);
            t.Add(i); t.Add(i + 2); t.Add(i + 1); t.Add(i); t.Add(i + 3); t.Add(i + 2);
        }

        private static void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float mark, List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t)
        {
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            for (int k = 0; k < 4; k++) { n.Add(v[i + k].normalized); uv.Add(new Vector2(mark, 0f)); }
            Turn(i, (a + b + c + d).normalized, 0, v, t);
        }

        /// <summary>Two triangles whose front looks outward, whatever order the corners have.</summary>
        private static void Turn(int i, Vector3 outward, int piece, List<Vector3> v, List<int> t)
        {
            Vector3 front = Vector3.Cross(v[i + 2] - v[i], v[i + 3] - v[i + 1]);
            bool ok = Vector3.Dot(front, outward) > 0f;
            t.Add(i); t.Add(ok ? i + 1 : i + 2); t.Add(ok ? i + 2 : i + 1);
            t.Add(i); t.Add(ok ? i + 2 : i + 3); t.Add(ok ? i + 3 : i + 2);
        }

        private static void Rock(Vector3 at, float size, ref uint seed, List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t)
        {
            Vector3[] p = new Vector3[6];
            Vector3[] way = { Vector3.up, Vector3.right, Vector3.forward, Vector3.left, Vector3.back, Vector3.down };
            Quaternion q = QMath.AY(Next(ref seed) * 360f) * QMath.AX(Next(ref seed) * 360f);
            for (int i = 0; i < 6; i++) p[i] = at + q * way[i] * (size * (0.55f + 0.75f * Next(ref seed)));
            int[] f = { 0, 1, 2, 0, 2, 3, 0, 3, 4, 0, 4, 1, 5, 2, 1, 5, 3, 2, 5, 4, 3, 5, 1, 4 };
            for (int i = 0; i < f.Length; i += 3)
            {
                int k = v.Count;
                Vector3 a = p[f[i]], b = p[f[i + 1]], c = p[f[i + 2]], normal = Vector3.Cross(b - a, c - a).normalized;
                bool ok = Vector3.Dot(normal, (a + b + c) / 3f - at) > 0f;
                v.Add(a); v.Add(ok ? b : c); v.Add(ok ? c : b);
                for (int j = 0; j < 3; j++) { n.Add(ok ? normal : -normal); uv.Add(new Vector2(i == 0 ? 0.6f : 0f, 0f)); }
                t.Add(k); t.Add(k + 1); t.Add(k + 2);
            }
        }

        private static float Next(ref uint s)
        {
            s ^= s << 13;
            s ^= s >> 17;
            s ^= s << 5;
            return (s & 0xffffff) / 16777216f;
        }
    }
}
