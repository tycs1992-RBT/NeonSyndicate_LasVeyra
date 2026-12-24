using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    public static partial class BattleFx
    {
        // The mesh of a sign: a bed that lies on the ground (the shader draws on it) and the raised pieces of its family.
        // Each corner carries its place in the sign in metres (uv), for a raised piece the way up in metres (normal) and
        // kind, tip, seed and side (uv2). The shader moves and paints everything: after it was laid the mesh is not touched.
        internal const int TellGridCap = 128;
        private const int StopCap = 64, TellPieceCap = 420;
        private const float EdgeStop = 0.09f;

        private static readonly List<Vector3> _tv = new List<Vector3>(1024), _tn = new List<Vector3>(1024);
        private static readonly List<Color32> _tc = new List<Color32>(1024);
        private static readonly List<Vector2> _tuv = new List<Vector2>(1024);
        private static readonly List<Vector4> _tuv1 = new List<Vector4>(1024);
        private static readonly List<int> _tt = new List<int>(4096);
        private static readonly float[] _stu = new float[StopCap], _sdu = new float[StopCap], _stv = new float[StopCap], _sdv = new float[StopCap];
        private static readonly bool[] _seu = new bool[StopCap], _sev = new bool[StopCap];
        private static int _nu, _nv;

        // What the build in hand reads (set by BuildSign, used by the small helpers below).
        private static int _bShape, _bGu, _bGv;
        private static float _bA, _bB;
        private static float[] _bGrid;
        private static Vector3 _bRight, _bAhead;

        private static void ResetTellBuild()
        {
            _tv.Clear(); _tn.Clear(); _tc.Clear(); _tuv.Clear(); _tuv1.Clear(); _tt.Clear();
            _nu = 0; _nv = 0;
            _bGrid = null;
        }

        private static void StopU(float u, float du, bool edge) { if (_nu < StopCap) { _stu[_nu] = u; _sdu[_nu] = du; _seu[_nu] = edge; _nu++; } }

        private static void StopV(float v, float dv, bool edge) { if (_nv < StopCap) { _stv[_nv] = v; _sdv[_nv] = dv; _sev[_nv] = edge; _nv++; } }

        /// <summary>How high the ground lies at a point of the sign in hand, with the small lift that keeps it off the ground.</summary>
        private static float SignHeight(float x, float z)
        {
            float u, v;
            TellShape.Uv(_bShape, x, z, _bA, _bB, out u, out v);
            return BattleFxMath.Height(_bGrid, _bGu, _bGv, _bShape == BattleFxMath.Ring, u, v) + Lift;
        }

        /// <summary>A corner of a raised piece: where it stands, the way up, the place its paint is read at, tip, side, seed.</summary>
        private static int Raised(float x, float z, float upX, float upY, float upZ, float atX, float atZ, float tip, float side, float seed)
        {
            _tv.Add(_bRight * x + _bAhead * z + new Vector3(0f, SignHeight(x, z), 0f));
            _tn.Add(_bRight * upX + _bAhead * upZ + new Vector3(0f, upY, 0f));
            _tc.Add(new Color32(0, 0, 0, 0));
            _tuv.Add(new Vector2(atX, atZ));
            _tuv1.Add(new Vector4(1f, tip, seed, side));
            return _tv.Count - 1;
        }

        private static void Tri(int a, int b, int c) { _tt.Add(a); _tt.Add(b); _tt.Add(c); }

        /// <summary>
        /// Lays a sign into a mesh: the bed over a grid of ground heights (gu by gv, as BattleFxMath.Height reads it) and
        /// the raised pieces of the family. Plain is the look without the sign shader: a dark bed with a bright edge.
        /// </summary>
        internal static void BuildSign(Mesh mesh, int shape, WarFamily f, float a, float b, float[] grid, int gu, int gv, Vector3 right, Vector3 ahead, bool plain)
        {
            if (mesh == null || grid == null) return;
            _bShape = shape; _bA = a; _bB = b; _bGrid = grid; _bGu = gu; _bGv = gv; _bRight = right; _bAhead = ahead;
            _tv.Clear(); _tn.Clear(); _tc.Clear(); _tuv.Clear(); _tuv1.Clear(); _tt.Clear();
            _nu = 0; _nv = 0;
            bool ring = shape == BattleFxMath.Ring, line = shape == BattleFxMath.Line;
            const float m = TellShape.Margin;
            int n;
            if (line)
            {
                StopU(0f, -m, true); StopU(0f, EdgeStop, true);
                n = Mathf.Clamp(Mathf.CeilToInt(a), 1, 24);
                for (int k = 1; k < n; k++) StopU(k / (float)n, 0f, false);
                StopU(1f, -EdgeStop, true); StopU(1f, m, true);
                StopV(0f, -m, true); StopV(0f, EdgeStop, true);
                if (b > 3f) StopV(0.25f, 0f, false);
                StopV(0.5f, 0f, false);
                if (b > 3f) StopV(0.75f, 0f, false);
                StopV(1f, -EdgeStop, true); StopV(1f, m, true);
            }
            else
            {
                const int around = 40;
                n = Mathf.Clamp(Mathf.CeilToInt(a / 1.2f), 2, 10);
                StopU(0f, 0f, false);
                for (int k = 1; k < n; k++) StopU(k / (float)n, 0f, false);
                StopU(1f, -EdgeStop, true);
                if (ring)
                {
                    // The rim is a polygon: it is pushed out until the true circle and its dark side fit inside it.
                    StopU(1f, (a + m) / Mathf.Cos(Mathf.PI / around) - a, true);
                    for (int k = 0; k <= around; k++) StopV(k / (float)around, 0f, false);
                }
                else
                {
                    int fan = Mathf.Clamp(Mathf.CeilToInt(b / 5f), 2, 36);
                    StopU(1f, (a + m) / Mathf.Cos(b * Mathf.Deg2Rad / fan) - a, true);
                    StopV(0f, -m, true); StopV(0f, EdgeStop, true);
                    for (int k = 1; k < fan; k++) StopV(k / (float)fan, 0f, false);
                    StopV(1f, -EdgeStop, true); StopV(1f, m, true);
                }
            }
            Color tint = BattleFxFamilyRules.SignLight(f);
            Color32 edge = new Color(tint.r, tint.g, tint.b, 0.9f), bed = new Color(tint.r * 0.05f, tint.g * 0.05f, tint.b * 0.05f, f == WarFamily.Void ? 0.5f : 0.32f);
            for (int i = 0; i < _nu; i++)
                for (int j = 0; j < _nv; j++)
                {
                    // An offset in metres never crosses the stop beside it, however small the sign is.
                    float u = _stu[i] + Mathf.Clamp(_sdu[i] / a, -0.45f, 0.45f);
                    float v = _stv[j] + (_sdv[j] == 0f ? 0f : Mathf.Clamp(_sdv[j] / BattleFxMath.Across(shape, Mathf.Clamp01(u), a, b), -0.45f, 0.45f));
                    float x, z;
                    BattleFxMath.Point(shape, u, v, a, b, out x, out z);
                    float y = BattleFxMath.Height(grid, gu, gv, ring, u, v) + Lift;
                    _tv.Add(right * x + ahead * z + new Vector3(0f, y, 0f));
                    _tn.Add(Vector3.zero);
                    _tc.Add(plain && (_seu[i] || _sev[j]) ? edge : bed);
                    _tuv.Add(new Vector2(x, z));
                    _tuv1.Add(Vector4.zero);
                }
            for (int i = 0; i + 1 < _nu; i++)
                for (int j = 0; j + 1 < _nv; j++)
                {
                    int o = i * _nv + j;
                    Tri(o, o + _nv, o + _nv + 1);
                    Tri(o, o + _nv + 1, o + 1);
                }
            if (!plain)
            {
                switch (f)
                {
                    case WarFamily.Ember: Tongues(); break;
                    case WarFamily.Storm: Sparks(); break;
                    case WarFamily.Void: Slabs(); break;
                    default: Splinters(); break;
                }
            }
            mesh.Clear();
            mesh.SetVertices(_tv);
            mesh.SetNormals(_tn);
            mesh.SetColors(_tc);
            mesh.SetUVs(0, _tuv);
            mesh.SetUVs(1, _tuv1);
            mesh.SetTriangles(_tt, 0, false);
        }

        /// <summary>How many corners and triangles the last sign that was laid has (for tests and the cost in the report).</summary>
        internal static void LastSignSize(out int corners, out int triangles)
        {
            corners = _tv.Count;
            triangles = _tt.Count / 3;
        }

        /// <summary>Ember: small flames that stand on the edge line and flicker.</summary>
        private static void Tongues()
        {
            float q, s, u;
            for (int piece = 0; piece < TellShape.Pieces(_bShape); piece++)
            {
                float length = TellShape.PieceLength(_bShape, piece, _bA, _bB), off = TellShape.PieceOffset(_bShape, piece);
                int n = Mathf.Clamp((int)(length / 0.2f), 1, TellPieceCap);
                for (int k = 0; k < n; k++)
                {
                    float seed = Mathf.Repeat(k * 0.618f + off * 0.01f, 1f);
                    float x, z, nx, nz, tx, tz;
                    TellShape.EdgeAt(_bShape, piece, (k + 0.5f + 0.3f * Mathf.Sin(k * 5.1f)) * length / n, _bA, _bB, out x, out z, out nx, out nz, out tx, out tz);
                    x += nx * 0.035f; z += nz * 0.035f;
                    TellShape.Edge(_bShape, x, z, _bA, _bB, out q, out s, out u);
                    if (q < 0.02f) continue;
                    float h = 0.05f + 0.05f * seed;
                    const float wide = 0.03f;
                    for (int c = 0; c < 2; c++)
                    {
                        float ux = c == 0 ? tx : nx, uz = c == 0 ? tz : nz;
                        int o = Raised(x - ux * wide, z - uz * wide, 0f, 0f, 0f, x, z, 0f, 0f, seed);
                        Raised(x + ux * wide, z + uz * wide, 0f, 0f, 0f, x, z, 0f, 1f, seed);
                        Raised(x, z, 0f, h, 0f, x, z, 1f, 0.5f, seed);
                        Tri(o, o + 1, o + 2);
                    }
                }
            }
        }

        /// <summary>Glass: clear splinters that push up out of the edge, one at the foot of every frost fern, leaning outward.</summary>
        private static void Splinters()
        {
            float q, s, u;
            float cell = TellShape.Cell(_bShape, _bA, TellShape.FernCell);
            for (int piece = 0; piece < TellShape.Pieces(_bShape); piece++)
            {
                float length = TellShape.PieceLength(_bShape, piece, _bA, _bB), off = TellShape.PieceOffset(_bShape, piece);
                int first = Mathf.FloorToInt(off / cell), last = Mathf.Min(Mathf.FloorToInt((off + length) / cell), first + TellPieceCap);
                for (int ci = first; ci <= last; ci++)
                {
                    float at = TellShape.Fern(ci, cell) - off;
                    if (at < 0.03f || at > length - 0.03f) continue;
                    float seed = 0.5f + 0.5f * Mathf.Sin(ci * 12.9f);
                    float x, z, nx, nz, tx, tz;
                    TellShape.EdgeAt(_bShape, piece, at, _bA, _bB, out x, out z, out nx, out nz, out tx, out tz);
                    x += nx * 0.035f; z += nz * 0.035f;
                    TellShape.Edge(_bShape, x, z, _bA, _bB, out q, out s, out u);
                    if (q < 0.02f) continue;
                    float h = 0.07f + 0.05f * seed;
                    const float wide = 0.028f;
                    for (int c = 0; c < 2; c++)
                    {
                        float ux = c == 0 ? tx : nx, uz = c == 0 ? tz : nz;
                        int o = Raised(x - ux * wide, z - uz * wide, 0f, 0f, 0f, x, z, 0f, 0f, seed);
                        Raised(x + ux * wide, z + uz * wide, 0f, 0f, 0f, x, z, 0f, 1f, seed);
                        Raised(x, z, -nx * 0.25f * h, h, -nz * 0.25f * h, x, z, 1f, 0.5f, seed);
                        Tri(o, o + 1, o + 2);
                    }
                }
            }
        }

        /// <summary>Void: the first row of black slabs is real. Each is hinged on its outer side and its inner side is levered up.</summary>
        private static void Slabs()
        {
            float band = TellShape.Band(TellShape.Inner(_bShape, _bA, _bB)), rs = TellShape.SlabScale(band);
            float q0 = TellShape.SlabFrom * rs, q1 = TellShape.SlabTo * rs, lift = TellShape.SlabLift * rs;
            if (q1 > TellShape.Inner(_bShape, _bA, _bB) * 0.85f) return;
            float cell = TellShape.Cell(_bShape, _bA, TellShape.SlabCell * rs);
            float q, s, u;
            for (int piece = 0; piece < TellShape.Pieces(_bShape); piece++)
            {
                float length = TellShape.PieceLength(_bShape, piece, _bA, _bB), off = TellShape.PieceOffset(_bShape, piece);
                int first = Mathf.FloorToInt(off / cell), last = Mathf.Min(Mathf.FloorToInt((off + length) / cell), first + TellPieceCap);
                for (int ci = first; ci <= last; ci++)
                {
                    float sa = ci * cell + TellShape.SlabGap - off, sb = (ci + 1) * cell - TellShape.SlabGap - off;
                    if (sa < 0f || sb > length) continue;
                    float x, z, nx, nz, tx, tz;
                    float ax, az, bx, bz, cx, cz, dx, dz;
                    bool good = true;
                    TellShape.EdgeAt(_bShape, piece, sa, _bA, _bB, out x, out z, out nx, out nz, out tx, out tz);
                    ax = x + nx * q0; az = z + nz * q0; dx = x + nx * q1; dz = z + nz * q1;
                    TellShape.EdgeAt(_bShape, piece, sb, _bA, _bB, out x, out z, out nx, out nz, out tx, out tz);
                    bx = x + nx * q0; bz = z + nz * q0; cx = x + nx * q1; cz = z + nz * q1;
                    // A slab that would reach into the ground of another side of the sign (a corner) is left out.
                    TellShape.Edge(_bShape, ax, az, _bA, _bB, out q, out s, out u); good &= Mathf.Abs(q - q0) < 0.03f;
                    TellShape.Edge(_bShape, bx, bz, _bA, _bB, out q, out s, out u); good &= Mathf.Abs(q - q0) < 0.03f;
                    TellShape.Edge(_bShape, cx, cz, _bA, _bB, out q, out s, out u); good &= Mathf.Abs(q - q1) < 0.03f;
                    TellShape.Edge(_bShape, dx, dz, _bA, _bB, out q, out s, out u); good &= Mathf.Abs(q - q1) < 0.03f;
                    if (!good) continue;
                    float seed = Mathf.Repeat(ci * 0.37f, 1f);
                    int a0 = Raised(ax, az, 0f, 0f, 0f, ax, az, 0f, 0f, seed);
                    int a1 = Raised(bx, bz, 0f, 0f, 0f, bx, bz, 0f, 1f, seed);
                    int b1 = Raised(cx, cz, 0f, lift, 0f, cx, cz, 1f, 1f, seed);
                    int b0 = Raised(dx, dz, 0f, lift, 0f, dx, dz, 1f, 0f, seed);
                    int g1 = Raised(cx, cz, 0f, 0f, 0f, cx, cz, 0.9f, 1f, seed);
                    int g0 = Raised(dx, dz, 0f, 0f, 0f, dx, dz, 0.9f, 0f, seed);
                    Tri(a0, a1, b1); Tri(a0, b1, b0);
                    Tri(b0, b1, g1); Tri(b0, g1, g0);
                    Tri(a0, b0, g0); Tri(a1, b1, g1);
                }
            }
        }

        /// <summary>Storm: a thin needle of light stands on every point of the lattice that lies in the edge band.</summary>
        private static void Sparks()
        {
            float band = TellShape.Band(TellShape.Inner(_bShape, _bA, _bB));
            float minX, maxX, minZ, maxZ;
            if (_bShape == BattleFxMath.Line) { minX = -_bB * 0.5f; maxX = _bB * 0.5f; minZ = 0f; maxZ = _bA; }
            else { minX = -_bA; maxX = _bA; minZ = -_bA; maxZ = _bA; }
            int x0 = Mathf.FloorToInt(minX / TellShape.NodeCell) - 1, x1 = Mathf.FloorToInt(maxX / TellShape.NodeCell) + 1;
            int z0 = Mathf.FloorToInt(minZ / TellShape.NodeCell) - 1, z1 = Mathf.FloorToInt(maxZ / TellShape.NodeCell) + 1;
            int made = 0;
            float q, s, u;
            for (int cz = z0; cz <= z1 && made < TellPieceCap; cz++)
                for (int cx = x0; cx <= x1 && made < TellPieceCap; cx++)
                {
                    float x, z;
                    TellShape.Node(cx, cz, out x, out z);
                    TellShape.Edge(_bShape, x, z, _bA, _bB, out q, out s, out u);
                    if (q < 0.05f || q > 1.4f * band) continue;
                    float seed = Mathf.Repeat(cx * 0.618f + cz * 0.414f, 1f), h = 0.09f + 0.03f * seed;
                    const float wide = 0.02f;
                    for (int c = 0; c < 2; c++)
                    {
                        float ux = c == 0 ? 1f : 0f, uz = c == 0 ? 0f : 1f;
                        int o = Raised(x - ux * wide, z - uz * wide, 0f, 0f, 0f, x, z, 0f, 0f, seed);
                        Raised(x + ux * wide, z + uz * wide, 0f, 0f, 0f, x, z, 0f, 1f, seed);
                        Raised(x + ux * wide, z + uz * wide, 0f, h, 0f, x, z, 1f, 1f, seed);
                        Raised(x - ux * wide, z - uz * wide, 0f, h, 0f, x, z, 1f, 0f, seed);
                        Tri(o, o + 1, o + 2); Tri(o, o + 2, o + 3);
                    }
                    made++;
                }
        }
    }
}
