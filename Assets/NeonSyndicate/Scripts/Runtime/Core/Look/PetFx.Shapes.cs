using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The solid shapes of the pet effects, each made once per heart with fixed seeds. A layout is a set of crystal units;
    /// the unit is the heart's own form: a broad Ember blade, a kinked Storm blade, a Void sphere with a ring and lifted
    /// stones, a thin Glass pane with a needle. Each layout gives two meshes: the stone and the lit core inside it.
    /// </summary>
    public static partial class PetFx
    {
        private const int LFan = 0, LTeeth = 1, LBurst = 2, LClaw3 = 3, LClaw2 = 4, LLance = 5, LLump = 6, LCrescent = 7, LLanceRing = 8, LDome = 9, LShell = 10, LGem = 11, Layouts = 12;
        private static readonly string[] LayoutNames = { "fan", "teeth", "burst", "claw3", "claw2", "lance", "lump", "crescent", "lance ring", "dome", "shell", "gem" };

        private sealed class Solid
        {
            public readonly List<Vector3> P = new List<Vector3>(512), N = new List<Vector3>(512);
            public readonly List<int> T = new List<int>(512);
            public void Clear() { P.Clear(); N.Clear(); T.Clear(); }
        }

        private static readonly Mesh[] _solid = new Mesh[Layouts * 4 * 2];
        private static Solid _st, _lt;

        private static void ResetShapes()
        {
            for (int i = 0; i < _solid.Length; i++) { Kill(_solid[i]); _solid[i] = null; }
            for (int i = 0; i < _lightMeshes.Length; i++) { Kill(_lightMeshes[i]); _lightMeshes[i] = null; }
            _st = null;
            _lt = null;
        }

        /// <summary>The stone of a layout in the form of a heart.</summary>
        private static Mesh Stone(int layout, WarFamily f)
        {
            int i = (layout * 4 + ((int)f & 3)) * 2;
            if (_solid[i] == null) Build(layout, f);
            return _solid[i];
        }

        /// <summary>The lit core of a layout in the form of a heart.</summary>
        private static Mesh Core(int layout, WarFamily f)
        {
            int i = (layout * 4 + ((int)f & 3)) * 2;
            if (_solid[i + 1] == null) Build(layout, f);
            return _solid[i + 1];
        }

        private static void Build(int layout, WarFamily f)
        {
            if (_st == null) { _st = new Solid(); _lt = new Solid(); }
            _st.Clear();
            _lt.Clear();
            Lay(layout, f);
            int i = (layout * 4 + ((int)f & 3)) * 2;
            string name = "pet " + LayoutNames[layout] + " " + f;
            _solid[i] = BattleFx.Kept(name, () => BattleFx.Bake(_st.P, _st.N, _st.T));
            _solid[i + 1] = BattleFx.Kept(name + " core", () => BattleFx.Bake(_lt.P, _lt.N, _lt.T));
        }

        private static float H(int a, int b) { return BattleFxFamilyRules.Hash(a, b); }

        private static float Sg(int a, int b) { return BattleFxFamilyRules.Hash(a, b) * 2f - 1f; }

        private static Vector3 Polar(float degrees, float r, float y)
        {
            float a = degrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
        }

        // ------------------------------------------------------------------ the layouts

        private static void Lay(int layout, WarFamily f)
        {
            switch (layout)
            {
                case LFan:
                    for (int i = -2; i <= 2; i++)
                    {
                        float lean = i * 13f * Mathf.Deg2Rad, n = Mathf.Abs(i);
                        Unit(f, new Vector3(i * 0.12f, -0.05f, -0.04f * n), new Vector3(Mathf.Sin(lean), Mathf.Cos(lean), 0.14f), 1.05f - 0.17f * n, 0.26f, 10 + i);
                    }
                    for (int i = 0; i < 4; i++)
                        Unit(f, new Vector3(-0.27f + i * 0.18f, -0.03f, 0.10f * Sg(i, 3)), new Vector3(Sg(i, 4) * 0.5f, 1f, Sg(i, 5) * 0.5f), 0.30f + 0.1f * H(i, 6), 0.14f, 20 + i);
                    break;
                case LTeeth:
                    for (int k = 0; k < 6; k++)
                    {
                        Vector3 o = Polar(k * 60f, 1f, 0f);
                        Unit(f, o + Vector3.down * 0.03f, o * 0.5f + Vector3.up, 0.40f + 0.06f * Sg(k, 1), 0.17f, 30 + k);
                        Vector3 s = Polar(k * 60f + 30f, 0.96f, 0f);
                        Unit(f, s + Vector3.down * 0.02f, s * 0.85f + Vector3.up, 0.20f + 0.05f * H(k, 2), 0.10f, 40 + k);
                    }
                    break;
                case LBurst:
                    Unit(f, Vector3.up * 0.05f, Vector3.up, 1.0f, 0.2f, 50);
                    for (int k = 0; k < 4; k++)
                    {
                        Vector3 a = Polar(k * 90f + 20f, 0.64f, 0.77f), b = Polar(k * 90f + 65f, 0.96f, 0.27f);
                        Unit(f, a * 0.08f, a, 0.9f, 0.19f, 51 + k);
                        Unit(f, b * 0.08f, b, 0.8f, 0.17f, 55 + k);
                    }
                    break;
                case LClaw3: Claws(f, 3); break;
                case LClaw2: Claws(f, 2); break;
                case LLance:
                    Unit(f, new Vector3(0f, 0f, -0.5f), Vector3.forward, 1.0f, 0.20f, 60);
                    for (int k = 0; k < 3; k++)
                    {
                        Vector3 o = Polar(k * 120f + 30f, 1f, 0f);
                        Unit(f, new Vector3(o.x * 0.03f, o.z * 0.03f, -0.28f), new Vector3(o.x, o.z, -1.3f), 0.30f, 0.08f, 61 + k);
                    }
                    break;
                case LLump:
                    if (f == WarFamily.Void) { Orb(_st, Vector3.zero, 0.5f, 70); VoidRing(_lt, Vector3.zero, new Vector3(0.3f, 1f, 0.2f).normalized, 0.72f, 0.07f); break; }
                    Unit(f, Vector3.down * 0.05f, Vector3.up, 0.5f, 0.34f, 70);
                    Unit(f, Vector3.up * 0.05f, Vector3.down, 0.45f, 0.32f, 71);
                    for (int k = 0; k < 5; k++)
                    {
                        Vector3 o = Polar(k * 72f, 1f, 0.35f * Sg(k, 7));
                        Unit(f, -o * 0.05f, o, 0.42f + 0.08f * H(k, 8), 0.30f, 72 + k);
                    }
                    break;
                case LCrescent:
                    for (int i = -3; i <= 3; i++)
                    {
                        float a = i * 17f * Mathf.Deg2Rad, n = Mathf.Abs(i);
                        Unit(f, new Vector3(Mathf.Sin(a) * 0.55f, 0f, Mathf.Cos(a) * 0.55f - 0.45f), new Vector3(Mathf.Sin(a) * 0.6f, 0.18f * ((i & 1) == 0 ? 1f : -1f), Mathf.Cos(a)), 0.36f - 0.035f * n, 0.11f, 80 + i);
                    }
                    break;
                case LLanceRing:
                    for (int k = 0; k < 5; k++)
                    {
                        Vector3 o = Polar(k * 72f, 1f, 0f);
                        Unit(f, o * 1.25f + Vector3.up * 0.84f, -o * 0.28f - Vector3.up * 0.96f, 0.88f, 0.27f, 90 + k);
                    }
                    break;
                case LDome:
                    {
                        int sides = f == WarFamily.Ember ? 5 : f == WarFamily.Storm ? 6 : f == WarFamily.Void ? 4 : 3;
                        float wide = f == WarFamily.Glass ? 1.3f : 1f;
                        int[] count = { 8, 6, 4 };
                        float[] rise = { 22f, 47f, 70f }, radius = { 0.23f, 0.25f, 0.24f };
                        for (int row = 0; row < 3; row++)
                            for (int k = 0; k < count[row]; k++)
                            {
                                float e = rise[row] * Mathf.Deg2Rad;
                                Vector3 n = Polar(k * 360f / count[row] + row * 23f, Mathf.Cos(e), Mathf.Sin(e));
                                float turn = H(k, 100 + row) * 6.28f;
                                Slab(_st, n, n, radius[row] * wide, 0.035f, sides, turn);
                                Slab(_lt, n, n, radius[row] * wide * 1.13f, 0.012f, sides, turn);
                            }
                    }
                    break;
                case LShell:
                    for (int k = 0; k < 20; k++)
                    {
                        float y = 1f - (k + 0.5f) / 10f, r = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
                        Vector3 o = Polar(k * 137.5f, r, y);
                        Vector3 at = new Vector3(o.x * 0.3f, o.y * 0.5f, o.z * 0.3f);
                        Unit(f, at, o * 0.5f + Vector3.up * 0.6f + new Vector3(Sg(k, 9), 0f, Sg(k, 10)) * 0.4f, 0.20f + 0.06f * H(k, 11), 0.085f, 110 + k);
                    }
                    break;
                default:
                    if (f == WarFamily.Void) { Orb(_st, Vector3.zero, 0.42f, 130); VoidRing(_lt, Vector3.zero, new Vector3(0.25f, 1f, 0f).normalized, 0.62f, 0.07f); break; }
                    Unit(f, Vector3.down * 0.05f, Vector3.up, 0.60f, 0.5f, 130);
                    Unit(f, Vector3.up * 0.05f, Vector3.down, 0.45f, 0.46f, 131);
                    break;
            }
        }

        /// <summary>Two or three scratches side by side in the upright plane, one long: rows of crystal along each curve.</summary>
        private static void Claws(WarFamily f, int n)
        {
            for (int j = 0; j < n; j++)
            {
                float side = (j - (n - 1) * 0.5f) * 0.24f;
                for (int k = 0; k < 5; k++)
                {
                    float t = 0.1f + k * 0.2f, bulge = Mathf.Sin(t * Mathf.PI);
                    Vector3 at = ClawPoint(t, side), tan = (ClawPoint(t + 0.05f, side) - ClawPoint(t - 0.05f, side)).normalized;
                    Unit(f, at - tan * 0.13f, tan + new Vector3(0f, 0f, 0.12f * Sg(j * 5 + k, 12)), 0.30f * (0.6f + 0.4f * bulge), 0.10f * (0.5f + 0.5f * bulge), 140 + j * 5 + k);
                }
            }
        }

        private static Vector3 ClawPoint(float t, float side)
        {
            return new Vector3(Mathf.Lerp(-0.34f, 0.34f, t) + side * 0.72f, Mathf.Lerp(0.37f, -0.37f, t) + 0.16f * Mathf.Sin(t * Mathf.PI) + side * 0.69f, 0f);
        }

        // ------------------------------------------------------------------ the unit of each heart

        private static readonly float[] _h = new float[4], _a = new float[4], _b = new float[4], _o = new float[4];

        /// <summary>One crystal of a heart from a base point along a direction: stone into the first list, its lit core into the second.</summary>
        private static void Unit(WarFamily f, Vector3 at, Vector3 dir, float length, float width, int seed)
        {
            Vector3 d = dir.sqrMagnitude < 1e-6f ? Vector3.up : dir.normalized;
            Vector3 u = Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up).normalized, v = Vector3.Cross(d, u);
            float roll = H(seed, 1) * 6.28f, c = Mathf.Cos(roll), s = Mathf.Sin(roll);
            Vector3 uu = u * c + v * s, vv = v * c - u * s;
            float L = length, W = width, bend = Sg(seed, 2);
            switch (f)
            {
                case WarFamily.Ember:
                    Set(0, 0f, 0.28f * W, 0.13f * W, 0f); Set(1, 0.38f * L, 0.5f * W, 0.24f * W, 0.05f * W * bend);
                    Spike(_st, at, d, uu, vv, 2, -0.1f * L, L, 0.1f * W * bend);
                    Set(0, 0f, 0.10f * W, 0.20f * W, 0f); Set(1, 0.42f * L, 0.12f * W, 0.31f * W, 0.05f * W * bend);
                    Spike(_lt, at, d, uu, vv, 2, -0.05f * L, 1.05f * L, 0.1f * W * bend);
                    break;
                case WarFamily.Storm:
                    Set(0, 0f, 0.28f * W, 0.18f * W, 0f); Set(1, 0.25f * L, 0.42f * W, 0.26f * W, 0f); Set(2, 0.62f * L, 0.24f * W, 0.16f * W, 0.24f * W * bend);
                    Spike(_st, at, d, uu, vv, 3, -0.1f * L, L, -0.08f * W * bend);
                    Set(0, 0f, 0.09f * W, 0.24f * W, 0f); Set(1, 0.25f * L, 0.10f * W, 0.33f * W, 0f); Set(2, 0.62f * L, 0.07f * W, 0.21f * W, 0.24f * W * bend);
                    Spike(_lt, at, d, uu, vv, 3, -0.05f * L, 1.05f * L, -0.08f * W * bend);
                    break;
                case WarFamily.Void:
                    {
                        float r = Mathf.Min(0.62f * W, 0.30f * L), stem = L - 2f * r;
                        Vector3 mid = at + d * (L - r);
                        Orb(_st, mid, r, seed);
                        VoidRing(_lt, mid, (d + uu * 0.55f).normalized, r * 1.45f, r * 0.13f);
                        // Lifted stones under the sphere.
                        for (int k = 0; k < 2 && stem > 0.12f * L; k++)
                        {
                            Vector3 rock = at + d * (stem * (0.2f + 0.45f * k)) + uu * (0.3f * W * Sg(seed, 5 + k));
                            float size = 0.22f * W * (1f - 0.3f * k);
                            Set(0, 0f, size, size * 0.8f, 0f);
                            Spike(k == 0 ? _st : _lt, rock, d, uu, vv, 1, -size * 0.8f, size, size * 0.3f);
                        }
                    }
                    break;
                default:
                    Set(0, 0f, 0.32f * W, 0.07f * W, 0f); Set(1, 0.55f * L, 0.5f * W, 0.07f * W, 0f); Set(2, 0.85f * L, 0.3f * W, 0.05f * W, 0.2f * W * bend);
                    Spike(_st, at, d, uu, vv, 3, -0.08f * L, L, 0.42f * W * bend);
                    Set(0, 0f, 0.06f * W, 0.13f * W, 0f); Set(1, 0.6f * L, 0.06f * W, 0.13f * W, 0.05f * W * bend);
                    Spike(_lt, at, d, uu, vv, 2, -0.05f * L, 1.12f * L, 0.2f * W * bend);
                    break;
            }
        }

        private static void Set(int ring, float height, float a, float b, float off) { _h[ring] = height; _a[ring] = a; _b[ring] = b; _o[ring] = off; }

        /// <summary>A crystal with four edges: a tail point, rings of four corners (from Set) and a tip, every face flat.</summary>
        private static void Spike(Solid m, Vector3 at, Vector3 d, Vector3 u, Vector3 v, int rings, float tail, float tip, float tipOff)
        {
            Vector3 inside = at + d * ((tail + tip) * 0.5f);
            Vector3 end = at + d * tail, top = at + d * tip + u * tipOff;
            for (int k = 0; k < 4; k++)
            {
                int n = (k + 1) & 3;
                Tri(m, end, Corner(at, d, u, v, 0, k), Corner(at, d, u, v, 0, n), inside);
                for (int r = 0; r + 1 < rings; r++)
                {
                    Vector3 a = Corner(at, d, u, v, r, k), b = Corner(at, d, u, v, r, n), c = Corner(at, d, u, v, r + 1, n), e = Corner(at, d, u, v, r + 1, k);
                    Tri(m, a, b, c, inside);
                    Tri(m, a, c, e, inside);
                }
                Tri(m, Corner(at, d, u, v, rings - 1, k), Corner(at, d, u, v, rings - 1, n), top, inside);
            }
        }

        private static Vector3 Corner(Vector3 at, Vector3 d, Vector3 u, Vector3 v, int ring, int k)
        {
            Vector3 mid = at + d * _h[ring] + u * _o[ring];
            switch (k)
            {
                case 0: return mid + u * _a[ring];
                case 1: return mid + v * _b[ring];
                case 2: return mid - u * _a[ring];
                default: return mid - v * _b[ring];
            }
        }

        /// <summary>A sphere cut into 24 flat faces, a little uneven.</summary>
        private static void Orb(Solid m, Vector3 mid, float r, int seed)
        {
            Vector3 top = mid + Vector3.up * r, low = mid - Vector3.up * r;
            for (int k = 0; k < 6; k++)
            {
                int n = (k + 1) % 6;
                Vector3 a = mid + Polar(k * 60f, 0.86f, 0.5f) * (r * (0.94f + 0.12f * H(seed, k))), b = mid + Polar(n * 60f, 0.86f, 0.5f) * (r * (0.94f + 0.12f * H(seed, n)));
                Vector3 c = mid + Polar(k * 60f + 30f, 0.86f, -0.5f) * (r * (0.94f + 0.12f * H(seed, 6 + k))), e = mid + Polar(n * 60f + 30f, 0.86f, -0.5f) * (r * (0.94f + 0.12f * H(seed, 6 + n)));
                Tri(m, top, a, b, mid);
                Tri(m, a, c, b, mid);
                Tri(m, b, c, e, mid);
                Tri(m, low, c, e, mid);
            }
        }

        /// <summary>The ring round a Void sphere: eight flat bars in a tilted circle.</summary>
        private static void VoidRing(Solid m, Vector3 mid, Vector3 axis, float r, float thick)
        {
            Vector3 u = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.9f ? Vector3.right : Vector3.up).normalized, v = Vector3.Cross(axis, u);
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI / 4f, b = (k + 0.82f) * Mathf.PI / 4f;
                Vector3 pa = mid + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * r, pb = mid + (u * Mathf.Cos(b) + v * Mathf.Sin(b)) * r;
                Vector3 outA = (pa - mid).normalized * thick, outB = (pb - mid).normalized * thick, up = axis * (thick * 0.6f), inside = (pa + pb) * 0.5f;
                Tri(m, pa + outA, pb + outB, pb + up, inside); Tri(m, pa + outA, pb + up, pa + up, inside);
                Tri(m, pa + outA, pb + outB, pb - up, inside); Tri(m, pa + outA, pb - up, pa - up, inside);
                Tri(m, pa - outA, pb - outB, pb + up, inside); Tri(m, pa - outA, pb + up, pa + up, inside);
                Tri(m, pa - outA, pb - outB, pb - up, inside); Tri(m, pa - outA, pb - up, pa - up, inside);
            }
        }

        /// <summary>A flat plate with a number of sides, lying against a direction.</summary>
        private static void Slab(Solid m, Vector3 mid, Vector3 normal, float radius, float thick, int sides, float turn)
        {
            Vector3 u = Vector3.Cross(normal, Mathf.Abs(normal.y) > 0.9f ? Vector3.right : Vector3.up).normalized, v = Vector3.Cross(normal, u);
            Vector3 up = normal * (thick * 0.5f);
            for (int k = 0; k < sides; k++)
            {
                float a = turn + k * Mathf.PI * 2f / sides, b = turn + (k + 1) * Mathf.PI * 2f / sides;
                Vector3 pa = mid + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * radius, pb = mid + (u * Mathf.Cos(b) + v * Mathf.Sin(b)) * radius;
                Tri(m, mid + up * 1.6f, pa + up, pb + up, mid);
                Tri(m, mid - up * 1.6f, pa - up, pb - up, mid);
                Tri(m, pa + up, pb + up, pb - up, mid);
                Tri(m, pa + up, pb - up, pa - up, mid);
            }
        }

        /// <summary>One flat face that looks away from the inside point.</summary>
        private static void Tri(Solid m, Vector3 a, Vector3 b, Vector3 c, Vector3 inside)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-12f) return;
            n.Normalize();
            if (Vector3.Dot(n, (a + b + c) / 3f - inside) < 0f)
            {
                Vector3 keep = b;
                b = c;
                c = keep;
                n = -n;
            }
            int i = m.P.Count;
            m.P.Add(a); m.P.Add(b); m.P.Add(c);
            m.N.Add(n); m.N.Add(n); m.N.Add(n);
            m.T.Add(i); m.T.Add(i + 1); m.T.Add(i + 2);
        }
    }
}
