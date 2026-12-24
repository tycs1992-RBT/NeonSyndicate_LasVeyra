using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The carpenter of the rooms: boxes with worn edges, mouldings, turned posts, bars, rings and pointed arches, gathered
    /// into one mesh. Everything is given in a local frame (right along the wall, up, out of the wall), so the same code
    /// builds all four walls. Picture coordinates are metres and follow the grain of the wood. No engine calls.
    /// </summary>
    public sealed class InteriorMesh
    {
        /// <summary>The gathered corners and, for every material slot, its triangles.</summary>
        public sealed class Store
        {
            /// <summary>Corners and the way each one faces, in room coordinates.</summary>
            public readonly List<Vector3> Vertices = new List<Vector3>(8192), Normals = new List<Vector3>(8192);
            /// <summary>Picture coordinates in metres.</summary>
            public readonly List<Vector2> UVs = new List<Vector2>(8192);
            private readonly List<int>[] _faces;

            /// <summary>An empty store with room for so many material slots.</summary>
            public Store(int slots)
            {
                _faces = new List<int>[slots];
                for (int i = 0; i < slots; i++) _faces[i] = new List<int>();
            }

            /// <summary>How many material slots there are.</summary>
            public int SubmeshCount { get { return _faces.Length; } }
            /// <summary>True when a slot has at least one triangle.</summary>
            public bool HasGeometry(int slot) { return _faces[slot].Count > 0; }
            /// <summary>The triangles of a slot, three corner numbers each.</summary>
            public List<int> Triangles(int slot) { return _faces[slot]; }

            /// <summary>Adds a corner and gives its number.</summary>
            public int Add(Vector3 p, Vector3 n, Vector2 uv)
            {
                Vertices.Add(p);
                Normals.Add(n);
                UVs.Add(uv);
                return Vertices.Count - 1;
            }
        }

        /// <summary>Which way the grain of a piece of timber runs, in the local frame.</summary>
        public const int GrainX = 0, GrainY = 1, GrainZ = 2;
        /// <summary>Faces of a box: right, left, top, bottom, front (out of the wall) and back.</summary>
        public const int PosX = 1, NegX = 2, Top = 4, Bottom = 8, Front = 16, Back = 32, All = 63, OnWall = 31, OnFloor = 55;

        /// <summary>What has been built so far.</summary>
        public readonly Store Mesh;
        /// <summary>One tone per corner: it multiplies the scanned surface, so every board and cloth has its own colour.</summary>
        public readonly List<Color32> Tones = new List<Color32>(8192);
        private Color32 _tone = new Color32(255, 255, 255, 255);
        private Vector3 _o = Vector3.zero, _x = Vector3.right, _y = Vector3.up, _z = Vector3.back;
        private readonly Vector3[] _keep = new Vector3[4];
        private readonly int[] _corner = new int[24];
        private float _shift;

        /// <summary>An empty mesh with so many material slots.</summary>
        public InteriorMesh(int slots) { Mesh = new Store(slots); }

        /// <summary>How many corners there are.</summary>
        public int Count { get { return Mesh.Vertices.Count; } }

        /// <summary>Sets the local frame: where it starts, its right, its up and the way out of the wall.</summary>
        public void Frame(Vector3 origin, Vector3 right, Vector3 up, Vector3 outward) { _o = origin; _x = right; _y = up; _z = outward; }

        /// <summary>The frame of the room itself: x right, y up, z from the street door into the room.</summary>
        public void Room() { Frame(Vector3.zero, Vector3.right, Vector3.up, Vector3.forward); }

        /// <summary>The frame of the room, moved to a point and turned round: out is towards the street door.</summary>
        public void Stand(Vector3 at) { Frame(at, Vector3.right, Vector3.up, Vector3.back); }

        /// <summary>A frame that stands at a point and faces a direction (flat, one of the four room directions).</summary>
        public void Face(Vector3 at, Vector3 outward) { Frame(at, new Vector3(-outward.z, 0f, outward.x), Vector3.up, outward); }

        /// <summary>The colour (as the eye sees it) that multiplies the surface from here on.</summary>
        public void Tone(Color c) { _tone = new Color32(Lin(c.r), Lin(c.g), Lin(c.b), 255); }

        /// <summary>A grey tone: 1 leaves the surface as it is.</summary>
        public void Tone(float v) { Tone(new Color(v, v, v)); }

        private static byte Lin(float v) { return (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.Pow(Mathf.Clamp01(v), 2.2f) * 255f), 0, 255); }

        /// <summary>A point of the local frame as a point of the room.</summary>
        public Vector3 World(Vector3 p) { return _o + _x * p.x + _y * p.y + _z * p.z; }

        /// <summary>A direction of the local frame as a direction of the room.</summary>
        public Vector3 Way(Vector3 d) { return _x * d.x + _y * d.y + _z * d.z; }

        /// <summary>Remembers the frame, so that a piece can be turned for a moment (Return brings it back).</summary>
        public void Keep() { _keep[0] = _o; _keep[1] = _x; _keep[2] = _y; _keep[3] = _z; }

        /// <summary>Goes back to the frame that Keep remembered.</summary>
        public void Return() { _o = _keep[0]; _x = _keep[1]; _y = _keep[2]; _z = _keep[3]; }

        private void Fill() { while (Tones.Count < Mesh.Vertices.Count) Tones.Add(_tone); }

        private static Vector3 Axis(int a) { return a == 0 ? Vector3.right : a == 1 ? Vector3.up : Vector3.forward; }

        /// <summary>A flat face with corners in order around it; hint says which side is seen.</summary>
        public void Quad(int slot, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 hint, int grain)
        {
            Vector3 g = Axis(grain), n = hint.normalized;
            if (Mathf.Abs(Vector3.Dot(n, g)) > 0.9f) g = Axis(grain == 0 ? 1 : 0);
            Vector3 v = Vector3.Cross(n, g).normalized;
            Vector2 ua = Uv(a, g, v), ub = Uv(b, g, v), uc = Uv(c, g, v), ud = Uv(d, g, v);
            Vector3 wa = World(a), wb = World(b), wc = World(c), wd = World(d), way = Way(n);
            Vector3 real = Vector3.Cross(wb - wa, wc - wa);
            if (real.sqrMagnitude < 1e-12f) real = Vector3.Cross(wc - wa, wd - wa);
            bool turned = Vector3.Dot(real, way) < 0f;
            Vector3 face = turned ? -real.normalized : real.normalized;
            int i = Mesh.Add(wa, face, ua), j = Mesh.Add(wb, face, ub), k = Mesh.Add(wc, face, uc), l = Mesh.Add(wd, face, ud);
            Side(slot, i, j, k, turned);
            Side(slot, i, k, l, turned);
            Fill();
        }

        /// <summary>A flat triangle; hint says which side is seen.</summary>
        public void Tri(int slot, Vector3 a, Vector3 b, Vector3 c, Vector3 hint, int grain)
        {
            Vector3 g = Axis(grain), n = hint.normalized;
            if (Mathf.Abs(Vector3.Dot(n, g)) > 0.9f) g = Axis(grain == 0 ? 1 : 0);
            Vector3 v = Vector3.Cross(n, g).normalized;
            Vector3 wa = World(a), wb = World(b), wc = World(c), real = Vector3.Cross(wb - wa, wc - wa);
            if (real.sqrMagnitude < 1e-14f) return;
            bool turned = Vector3.Dot(real, Way(n)) < 0f;
            Vector3 face = turned ? -real.normalized : real.normalized;
            Side(slot, Mesh.Add(wa, face, Uv(a, g, v)), Mesh.Add(wb, face, Uv(b, g, v)), Mesh.Add(wc, face, Uv(c, g, v)), turned);
            Fill();
        }

        private Vector2 Uv(Vector3 p, Vector3 g, Vector3 v) { return new Vector2(Vector3.Dot(p, g) + _shift, Vector3.Dot(p, v) + _shift * 0.37f); }

        private void Side(int slot, int a, int b, int c, bool turned)
        {
            List<int> t = Mesh.Triangles(slot);
            t.Add(a);
            t.Add(turned ? c : b);
            t.Add(turned ? b : c);
        }

        /// <summary>A bent sheet: rows of corners (all the same length) joined into one smooth surface; out gives the seen side of every row.</summary>
        public void Sheet(int slot, IList<Vector3> line, IList<Vector3> outward, Vector3 way, float length, int parts)
        {
            int first = Mesh.Vertices.Count, n = line.Count;
            for (int k = 0; k <= parts; k++)
            {
                float along = 0f, at = length * k / parts;
                for (int i = 0; i < n; i++)
                {
                    if (i > 0) along += (line[i] - line[i - 1]).magnitude;
                    Mesh.Add(World(line[i] + way * at), Way(outward[i]).normalized, new Vector2(at, along));
                }
            }
            Fill();
            for (int k = 0; k < parts; k++) Skin(slot, first + k * n, first + (k + 1) * n, n - 1);
        }

        /// <summary>Joins two rows of corners with one skin; every triangle turns its face the way its corners' normals point.</summary>
        private void Skin(int slot, int row0, int row1, int parts)
        {
            for (int k = 0; k < parts; k++)
            {
                Wrap(slot, row0 + k, row1 + k, row1 + k + 1);
                Wrap(slot, row0 + k, row1 + k + 1, row0 + k + 1);
            }
        }

        private void Wrap(int slot, int a, int b, int c)
        {
            Vector3 real = Vector3.Cross(Mesh.Vertices[b] - Mesh.Vertices[a], Mesh.Vertices[c] - Mesh.Vertices[a]);
            if (real.sqrMagnitude < 1e-15f) return;
            Side(slot, a, b, c, Vector3.Dot(real, Mesh.Normals[a] + Mesh.Normals[b] + Mesh.Normals[c]) < 0f);
        }

        /// <summary>A box from corner to corner; bevel softens every edge between two faces that are drawn.</summary>
        public void Box(int slot, float x0, float x1, float y0, float y1, float z0, float z1, int grain, float bevel = 0f, int faces = All)
        {
            _shift = (_shift + 0.6180f) % 7f;
            Vector3 lo = new Vector3(Mathf.Min(x0, x1), Mathf.Min(y0, y1), Mathf.Min(z0, z1)), hi = new Vector3(Mathf.Max(x0, x1), Mathf.Max(y0, y1), Mathf.Max(z0, z1));
            float b = Mathf.Min(bevel, Mathf.Min(hi.x - lo.x, Mathf.Min(hi.y - lo.y, hi.z - lo.z)) * 0.45f);
            for (int a = 0; a < 3; a++)
                for (int s = -1; s <= 1; s += 2)
                {
                    if (!Has(faces, a, s)) continue;
                    int p = (a + 1) % 3, q = (a + 2) % 3;
                    float p0 = lo[p] + (Has(faces, p, -1) ? b : 0f), p1 = hi[p] - (Has(faces, p, 1) ? b : 0f), q0 = lo[q] + (Has(faces, q, -1) ? b : 0f), q1 = hi[q] - (Has(faces, q, 1) ? b : 0f);
                    float at = s > 0 ? hi[a] : lo[a];
                    int first = Mesh.Vertices.Count;
                    Quad(slot, At(a, at, p, p0, q, q0), At(a, at, p, p0, q, q1), At(a, at, p, p1, q, q1), At(a, at, p, p1, q, q0), Axis(a) * s, grain);
                    // Quad keeps the order of its corners: low low, low high, high high, high low.
                    _corner[Key(a, s, -1, -1)] = first;
                    _corner[Key(a, s, -1, 1)] = first + 1;
                    _corner[Key(a, s, 1, 1)] = first + 2;
                    _corner[Key(a, s, 1, -1)] = first + 3;
                }
            if (b <= 0f) return;
            // The bevels borrow the corners of the faces they join: soft light along every edge at no extra cost.
            for (int a = 0; a < 3; a++)
            {
                int p = (a + 1) % 3;
                for (int s = -1; s <= 1; s += 2)
                    for (int t = -1; t <= 1; t += 2)
                    {
                        if (!Has(faces, a, s) || !Has(faces, p, t)) continue;
                        int e = _corner[Key(a, s, t, -1)], f = _corner[Key(a, s, t, 1)], g = _corner[Key(p, t, 1, s)], h = _corner[Key(p, t, -1, s)];
                        Wrap(slot, e, f, g);
                        Wrap(slot, e, g, h);
                    }
            }
            for (int i = 0; i < 8; i++)
            {
                int sx = (i & 1) == 0 ? -1 : 1, sy = (i & 2) == 0 ? -1 : 1, sz = (i & 4) == 0 ? -1 : 1;
                if (Has(faces, 0, sx) && Has(faces, 1, sy) && Has(faces, 2, sz)) Wrap(slot, _corner[Key(0, sx, sy, sz)], _corner[Key(1, sy, sz, sx)], _corner[Key(2, sz, sx, sy)]);
            }
        }

        private static int Key(int axis, int sign, int p, int q) { return (axis * 2 + (sign > 0 ? 1 : 0)) * 4 + (p > 0 ? 2 : 0) + (q > 0 ? 1 : 0); }

        private static bool Has(int faces, int axis, int sign) { return (faces & (axis == 0 ? (sign > 0 ? PosX : NegX) : axis == 1 ? (sign > 0 ? Top : Bottom) : (sign > 0 ? Front : Back))) != 0; }

        private static Vector3 At(int a, float av, int b, float bv, int c, float cv)
        {
            Vector3 v = Vector3.zero;
            v[a] = av; v[b] = bv; v[c] = cv;
            return v;
        }

        /// <summary>A raised (or, with a negative depth, sunk) field with sloping sides on a face at depth z.</summary>
        public void Panel(int slot, float x0, float x1, float y0, float y1, float z, float depth, float slope, int grain)
        {
            _shift = (_shift + 0.6180f) % 7f;
            float s = Mathf.Min(slope, Mathf.Min(x1 - x0, y1 - y0) * 0.45f), f = z + depth, side = depth > 0f ? 1f : -1f;
            Vector3 a = new Vector3(x0, y0, z), b = new Vector3(x0, y1, z), c = new Vector3(x1, y1, z), d = new Vector3(x1, y0, z);
            Vector3 e = new Vector3(x0 + s, y0 + s, f), g = new Vector3(x0 + s, y1 - s, f), h = new Vector3(x1 - s, y1 - s, f), i = new Vector3(x1 - s, y0 + s, f);
            Quad(slot, e, g, h, i, Vector3.forward, grain);
            Quad(slot, a, b, g, e, new Vector3(-side, 0f, 1f), grain);
            Quad(slot, b, c, h, g, new Vector3(0f, side, 1f), grain);
            Quad(slot, c, d, i, h, new Vector3(side, 0f, 1f), grain);
            Quad(slot, d, a, e, i, new Vector3(0f, -side, 1f), grain);
        }

        /// <summary>A moulding along x: pairs of depth and height, from the bottom up.</summary>
        public void Mould(int slot, float x0, float x1, params float[] zy)
        {
            _shift = (_shift + 0.6180f) % 7f;
            for (int i = 0; i + 3 < zy.Length; i += 2)
            {
                float z0 = zy[i], y0 = zy[i + 1], z1 = zy[i + 2], y1 = zy[i + 3];
                Quad(slot, new Vector3(x0, y0, z0), new Vector3(x0, y1, z1), new Vector3(x1, y1, z1), new Vector3(x1, y0, z0), new Vector3(0f, z0 - z1, y1 - y0), GrainX);
            }
        }

        /// <summary>A turned shape standing at a point: pairs of radius and height from the bottom up.</summary>
        public void Lathe(int slot, Vector3 at, int sides, params float[] ry) { Oval(slot, at, sides, 1f, 1f, ry); }

        /// <summary>A turned shape that is wider one way than the other (bodies, bundles): sx and sz stretch it.</summary>
        public void Oval(int slot, Vector3 at, int sides, float sx, float sz, float[] ry)
        {
            _shift = (_shift + 0.6180f) % 7f;
            int n = ry.Length / 2, before = -1;
            Vector2[] normal = new Vector2[Mathf.Max(1, n - 1)];
            float along = 0f, wide = 0f;
            for (int i = 0; i < n; i++) wide = Mathf.Max(wide, ry[i * 2]);
            for (int i = 0; i + 1 < n; i++) normal[i] = new Vector2(ry[i * 2 + 3] - ry[i * 2 + 1], ry[i * 2] - ry[i * 2 + 2]).normalized;
            for (int i = 0; i + 1 < n; i++)
            {
                float r0 = ry[i * 2], y0 = ry[i * 2 + 1], r1 = ry[i * 2 + 2], y1 = ry[i * 2 + 3], len = Mathf.Sqrt((r1 - r0) * (r1 - r0) + (y1 - y0) * (y1 - y0));
                if (len < 1e-5f) { before = -1; continue; }
                bool soft0 = i > 0 && before >= 0 && Vector2.Dot(normal[i - 1], normal[i]) > 0.55f, soft1 = i + 2 < n && Vector2.Dot(normal[i + 1], normal[i]) > 0.55f;
                int row0 = soft0 ? before : Row(slot, at, sides, sx, sz, r0, y0, normal[i], along, wide);
                along += len;
                before = Row(slot, at, sides, sx, sz, r1, y1, soft1 ? (normal[i] + normal[i + 1]).normalized : normal[i], along, wide);
                Skin(slot, row0, before, sides);
                if (!soft1) before = -1;
            }
        }

        private int Row(int slot, Vector3 at, int sides, float sx, float sz, float r, float y, Vector2 n, float along, float wide)
        {
            int first = Mesh.Vertices.Count;
            for (int k = 0; k <= sides; k++)
            {
                float a = Mathf.PI * 2f * k / sides, c = Mathf.Cos(a), s = Mathf.Sin(a);
                Mesh.Add(World(at + new Vector3(c * r * sx, y, s * r * sz)), Way(new Vector3(c * n.x / sx, n.y, s * n.x / sz)).normalized, new Vector2(along + _shift, a * wide));
            }
            Fill();
            return first;
        }

        /// <summary>A squared bar along a path (braces, arches, ribs): side is the way its width runs, depth lies across it.</summary>
        public void Rib(int slot, IList<Vector3> path, Vector3 side, float width, float depth)
        {
            _shift = (_shift + 0.6180f) % 7f;
            Vector3 w = side.normalized * (width * 0.5f);
            for (int f = 0; f < 4; f++)
            {
                // Four long faces, each smooth along the bend: over, under and the two cheeks.
                int first = Mesh.Vertices.Count;
                for (int row = 0; row < 2; row++)
                {
                    float along = 0f;
                    for (int i = 0; i < path.Count; i++)
                    {
                        Vector3 t = (path[Mathf.Min(path.Count - 1, i + 1)] - path[Mathf.Max(0, i - 1)]).normalized, n = Vector3.Cross(t, side.normalized).normalized * (depth * 0.5f);
                        if (i > 0) along += (path[i] - path[i - 1]).magnitude;
                        Vector3 face = f == 0 ? n : f == 1 ? -n : f == 2 ? w : -w, across = f < 2 ? w : n;
                        Mesh.Add(World(path[i] + face + across * (row == 0 ? -1f : 1f)), Way(face).normalized, new Vector2(along + _shift, (row == 0 ? 0f : f < 2 ? width : depth) + f * 0.31f + _shift * 0.37f));
                    }
                }
                Fill();
                Skin(slot, first, first + path.Count, path.Count - 1);
            }
        }

        /// <summary>A round bar through the points; closed joins the last to the first.</summary>
        public void Tube(int slot, IList<Vector3> points, float radius, int sides, bool closed = false)
        {
            _shift = (_shift + 0.6180f) % 7f;
            int n = points.Count, last = closed ? n : n - 1, before = -1;
            Vector3 keep = Vector3.up, firstA = Vector3.zero;
            float along = 0f;
            for (int i = 0; i <= last; i++)
            {
                Vector3 p = points[i % n], back = closed ? points[(i + n - 1) % n] : points[Mathf.Max(0, i - 1)], next = closed ? points[(i + 1) % n] : points[Mathf.Min(n - 1, i + 1)];
                Vector3 t = (next - back).normalized;
                if (i == 0) keep = Mathf.Abs(t.y) < 0.9f ? Vector3.up : Vector3.right;
                Vector3 a = (keep - t * Vector3.Dot(keep, t)).normalized;
                keep = a;
                if (i == 0) firstA = a;
                else if (closed && i == last) a = firstA;
                Vector3 b = Vector3.Cross(t, a);
                if (i > 0) along += (p - points[i - 1]).magnitude;
                int row = Mesh.Vertices.Count;
                for (int k = 0; k <= sides; k++)
                {
                    float angle = Mathf.PI * 2f * k / sides;
                    Vector3 u = a * Mathf.Cos(angle) + b * Mathf.Sin(angle);
                    Mesh.Add(World(p + u * radius), Way(u).normalized, new Vector2(along + _shift, radius * angle));
                }
                Fill();
                if (before >= 0) Skin(slot, before, row, sides);
                before = row;
            }
        }

        /// <summary>A straight round bar.</summary>
        public void Bar(int slot, Vector3 from, Vector3 to, float radius, int sides) { Tube(slot, new[] { from, to }, radius, sides); }

        /// <summary>A ring of round bar. upright: it hangs like a door ring; otherwise it lies flat like a chandelier.</summary>
        public void Ring(int slot, Vector3 center, float radius, float bar, int parts, int sides, bool upright)
        {
            Vector3[] p = new Vector3[parts];
            for (int i = 0; i < parts; i++)
            {
                float a = Mathf.PI * 2f * i / parts;
                p[i] = center + (upright ? new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0f) : new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius));
            }
            Tube(slot, p, bar, sides, true);
        }

        /// <summary>A board cut to an outline (in x and y) between two depths. The outline must be seen whole from its middle.</summary>
        public void Cut(int slot, IList<Vector2> outline, float z0, float z1, int grain, bool back = true)
        {
            _shift = (_shift + 0.6180f) % 7f;
            Vector2 mid = Vector2.zero;
            for (int i = 0; i < outline.Count; i++) mid += outline[i] / outline.Count;
            for (int i = 0; i < outline.Count; i++)
            {
                Vector2 a = outline[i], b = outline[(i + 1) % outline.Count], half = (a + b) * 0.5f - mid;
                Tri(slot, new Vector3(mid.x, mid.y, z1), new Vector3(a.x, a.y, z1), new Vector3(b.x, b.y, z1), Vector3.forward, grain);
                if (back) Tri(slot, new Vector3(mid.x, mid.y, z0), new Vector3(a.x, a.y, z0), new Vector3(b.x, b.y, z0), Vector3.back, grain);
                Vector2 edge = b - a;
                Vector3 n = new Vector3(edge.y, -edge.x, 0f);
                if (n.x * half.x + n.y * half.y < 0f) n = -n;
                Quad(slot, new Vector3(a.x, a.y, z0), new Vector3(a.x, a.y, z1), new Vector3(b.x, b.y, z1), new Vector3(b.x, b.y, z0), n, grain);
            }
        }

        /// <summary>The line of a pointed arch from its left foot over the tip to its right foot.</summary>
        public static Vector2[] Pointed(float cx, float y0, float half, float rise, int parts)
        {
            Vector2[] p = new Vector2[parts * 2 + 1];
            bool wide = rise < half * 1.02f;
            float r = (half * half + rise * rise) / (2f * half), end = Mathf.Atan2(rise, half - r);
            for (int i = 0; i <= parts; i++)
            {
                float t = i / (float)parts, dx, dy;
                if (wide)
                {
                    // A wide arch keeps its tip: a curve that leaves the wall upright and still climbs at the middle.
                    dx = -half * (1f - t * t);
                    dy = rise * (1.5f * t * (1f - t) + t * t);
                }
                else
                {
                    float a = Mathf.Lerp(Mathf.PI, end, t);
                    dx = -half + r + Mathf.Cos(a) * r;
                    dy = Mathf.Sin(a) * r;
                }
                p[i] = new Vector2(cx + dx, y0 + dy);
                p[parts * 2 - i] = new Vector2(cx - dx, y0 + dy);
            }
            return p;
        }

        /// <summary>A pointed arch of a given width of stone or timber, standing out from z0 to z1.</summary>
        public void Arch(int slot, float cx, float y0, float half, float rise, float width, float z0, float z1, int parts)
        {
            Vector2[] a = Pointed(cx, y0, half, rise, parts), b = Pointed(cx, y0, half + width, rise + width * 1.35f, parts);
            for (int i = 0; i + 1 < a.Length; i++)
            {
                Vector2 mid = (a[i] + a[i + 1]) * 0.5f, up = (b[i] + b[i + 1]) * 0.5f - mid;
                Quad(slot, V(a[i], z1), V(b[i], z1), V(b[i + 1], z1), V(a[i + 1], z1), Vector3.forward, GrainX);
                Quad(slot, V(a[i], z0), V(a[i], z1), V(a[i + 1], z1), V(a[i + 1], z0), new Vector3(-up.x, -up.y, 0f), GrainZ);
                Quad(slot, V(b[i], z0), V(b[i], z1), V(b[i + 1], z1), V(b[i + 1], z0), new Vector3(up.x, up.y, 0f), GrainZ);
            }
        }

        /// <summary>The field inside a pointed arch.</summary>
        public void ArchField(int slot, float cx, float y0, float half, float rise, float z, int parts)
        {
            Vector2[] a = Pointed(cx, y0, half, rise, parts);
            for (int i = 0; i + 1 < a.Length; i++) Tri(slot, new Vector3(cx, y0, z), V(a[i], z), V(a[i + 1], z), Vector3.forward, GrainX);
        }

        /// <summary>A cut stone or crystal: a ring of corners with a point below and one above, every face flat.</summary>
        public void Gem(int slot, Vector3 at, float radius, float down, float up, int sides)
        {
            Vector3 lo = at - Vector3.up * down, hi = at + Vector3.up * up;
            for (int i = 0; i < sides; i++)
            {
                float a0 = Mathf.PI * 2f * i / sides, a1 = Mathf.PI * 2f * (i + 1) / sides;
                Vector3 e0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)), e1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                Tri(slot, at + e0 * radius, hi, at + e1 * radius, e0 + e1 + Vector3.up * 0.2f, GrainY);
                Tri(slot, at + e0 * radius, lo, at + e1 * radius, e0 + e1 - Vector3.up * 0.2f, GrainY);
            }
        }

        /// <summary>A flat field split into small squares, so that baked shade can run softly across it.</summary>
        public void Field(int slot, float x0, float x1, float y0, float y1, float z, float cell, int grain)
        {
            int nx = Mathf.Max(1, Mathf.CeilToInt((x1 - x0) / cell)), ny = Mathf.Max(1, Mathf.CeilToInt((y1 - y0) / cell)), first = Mesh.Vertices.Count;
            Vector3 g = Axis(grain), v = Vector3.Cross(Vector3.forward, g).normalized, face = Way(Vector3.forward);
            for (int i = 0; i <= nx; i++)
                for (int j = 0; j <= ny; j++)
                {
                    Vector3 at = new Vector3(Mathf.Lerp(x0, x1, i / (float)nx), Mathf.Lerp(y0, y1, j / (float)ny), z);
                    Mesh.Add(World(at), face, Uv(at, g, v));
                }
            Fill();
            for (int i = 0; i < nx; i++) Skin(slot, first + i * (ny + 1), first + (i + 1) * (ny + 1), ny);
        }

        /// <summary>A flat point lifted to a depth.</summary>
        public static Vector3 V(Vector2 p, float z) { return new Vector3(p.x, p.y, z); }
    }
}
