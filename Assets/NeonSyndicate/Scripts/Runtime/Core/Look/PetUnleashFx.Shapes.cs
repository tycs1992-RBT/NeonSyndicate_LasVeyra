using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The kept meshes of the big pet effects, each one unit in size and built once with fixed numbers. Solid crystal
    /// has flat faces (normals per face); light shapes carry their brightness in the corner colours.
    /// </summary>
    internal static class BigShapes
    {
        private static readonly Vector3 Up = Vector3.up;

        private static Vector3 Dir(float a) { return new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); }

        private static void Squash(List<Vector3> p, List<Vector3> n, int from, Vector3 s)
        {
            for (int i = from; i < p.Count; i++)
            {
                p[i] = Vector3.Scale(p[i], s);
                n[i] = new Vector3(n[i].x / s.x, n[i].y / s.y, n[i].z / s.z).normalized;
            }
        }

        private static void Tri(List<Vector3> p, List<Vector3> n, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 inside)
        {
            Vector3 m = Vector3.Cross(b - a, c - a).normalized;
            bool turned = Vector3.Dot(m, (a + b + c) / 3f - inside) < 0f;
            int o = p.Count;
            p.Add(a); p.Add(turned ? c : b); p.Add(turned ? b : c);
            for (int i = 0; i < 3; i++) { n.Add(turned ? -m : m); t.Add(o + i); }
        }

        private static Mesh Solid(string name, System.Action<List<Vector3>, List<Vector3>, List<int>> build)
        {
            return BattleFx.Kept(name, () =>
            {
                List<Vector3> p = new List<Vector3>(), n = new List<Vector3>();
                List<int> t = new List<int>();
                build(p, n, t);
                return BattleFx.Bake(p, n, t);
            });
        }

        /// <summary>A lance one unit long: the tip at the origin, the tail up, three barbs.</summary>
        internal static Mesh Lance()
        {
            return Solid("big lance", (p, n, t) =>
            {
                LookGear.Shard(p, n, t, Up * 0.8f, -Up, 0.05f, 0.8f, 0f);
                LookGear.Shard(p, n, t, Up * 0.8f, Up, 0.05f, 0.2f, 0.5f);
                for (int k = 0; k < 3; k++) LookGear.Shard(p, n, t, Up * 0.62f, (Dir(k * 2.094f + 0.3f) * 0.7f + Up).normalized, 0.022f, 0.26f, k);
            });
        }

        /// <summary>A tooth of grown crystal one unit high with three smaller ones at its foot.</summary>
        internal static Mesh Tooth()
        {
            return Solid("big tooth", (p, n, t) =>
            {
                LookGear.Shard(p, n, t, Up * -0.05f, Up, 0.20f, 1.05f, 0.2f);
                LookGear.Shard(p, n, t, Dir(0.4f) * 0.16f, (Dir(0.4f) * 0.45f + Up).normalized, 0.11f, 0.62f, 1f);
                LookGear.Shard(p, n, t, Dir(2.6f) * 0.15f, (Dir(2.6f) * 0.6f + Up).normalized, 0.09f, 0.45f, 2f);
                LookGear.Shard(p, n, t, Dir(4.5f) * 0.10f, (Dir(4.5f) * 0.9f + Up * 0.6f).normalized, 0.06f, 0.30f, 3f);
            });
        }

        /// <summary>The Ember blade: the tooth pressed flat, so it has an edge.</summary>
        internal static Mesh Blade()
        {
            return Solid("big blade", (p, n, t) =>
            {
                LookGear.Shard(p, n, t, Up * -0.05f, Up, 0.24f, 1.05f, 0.2f);
                LookGear.Shard(p, n, t, Dir(0f) * 0.2f, (Dir(0f) * 0.5f + Up).normalized, 0.12f, 0.6f, 1f);
                LookGear.Shard(p, n, t, Dir(3.14f) * 0.2f, (Dir(3.14f) * 0.7f + Up).normalized, 0.10f, 0.42f, 2f);
                Squash(p, n, 0, new Vector3(1f, 1f, 0.4f));
            });
        }

        /// <summary>The Storm prong: a thin spike with four branches.</summary>
        internal static Mesh Prong()
        {
            return Solid("big prong", (p, n, t) =>
            {
                LookGear.Shard(p, n, t, Vector3.zero, Up, 0.09f, 1f, 0f);
                for (int k = 0; k < 4; k++) LookGear.Shard(p, n, t, Up * (0.22f + 0.14f * k), (Dir(k * 1.9f) * 0.9f + Up).normalized, 0.035f, 0.38f - 0.04f * k, k);
            });
        }

        /// <summary>The Void block: two blunt points base to base, one unit high, centred.</summary>
        internal static Mesh Block()
        {
            return Solid("big block", (p, n, t) =>
            {
                LookGear.Shard(p, n, t, Up * -0.5f, Up, 0.5f, 0.92f, 0.3f);
                LookGear.Shard(p, n, t, Up * 0.5f, -Up, 0.5f, 0.92f, 0.9f);
            });
        }

        /// <summary>The Glass pane: a flat clear plate one unit high, standing on the origin, thin along z.</summary>
        internal static Mesh Pane()
        {
            return Solid("big pane", (p, n, t) =>
            {
                LookGear.Shard(p, n, t, Vector3.zero, Up, 0.42f, 1f, 0.52f);
                Squash(p, n, 0, new Vector3(1f, 1f, 0.07f));
            });
        }

        /// <summary>
        /// A long shard of the bud of the rite: one unit high from the origin, 0.34 wide along x and 0.15 thick along z,
        /// with two short ones at its foot.
        /// </summary>
        internal static Mesh Petal()
        {
            return Solid("big petal", (p, n, t) =>
            {
                LookGear.Shard(p, n, t, Up * -0.02f, Up, 0.15f, 1.02f, 0.26f);
                LookGear.Shard(p, n, t, new Vector3(0.10f, 0f, 0f), new Vector3(0.35f, 1f, 0f).normalized, 0.07f, 0.34f, 1f);
                LookGear.Shard(p, n, t, new Vector3(-0.10f, 0f, 0f), new Vector3(-0.3f, 1f, 0f).normalized, 0.06f, 0.26f, 2f);
                Squash(p, n, 0, new Vector3(1f, 1f, 0.45f));
            });
        }

        /// <summary>
        /// One plate of the cocoon of the rite: a cut blade one unit long that swells outward (along z) in its middle, broad
        /// below and pointed at the top, with a ridge down its face. Ten of them close like the husk of a bud.
        /// </summary>
        internal static Mesh Husk()
        {
            return Solid("big husk", (p, n, t) =>
            {
                float[] at = { -0.04f, 0.13f, 0.30f, 0.47f, 0.65f, 0.83f, 1.02f }, wide = { 0.110f, 0.155f, 0.176f, 0.170f, 0.138f, 0.082f, 0.004f };
                for (int i = 0; i + 1 < at.Length; i++)
                {
                    Vector3[] a = Rib(at[i], wide[i], i), b = Rib(at[i + 1], wide[i + 1], i + 1);
                    Vector3 inside = (a[1] + a[3] + b[1] + b[3]) * 0.25f;
                    for (int k = 0; k < 4; k++)
                    {
                        int m = (k + 1) & 3;
                        Tri(p, n, t, a[k], a[m], b[m], inside);
                        Tri(p, n, t, a[k], b[m], b[k], inside);
                    }
                }
            });
        }

        /// <summary>One cut through the plate: left edge, ridge, right edge, back.</summary>
        private static Vector3[] Rib(float y, float w, int i)
        {
            float z = HuskSwell(y), cut = 0.05f * (BigKit.Rnd(i * 13 + 5) - 0.5f);
            return new[] { new Vector3(-w, y, z - 0.028f - w * 0.22f), new Vector3(cut, y + cut * 0.4f, z + 0.045f), new Vector3(w, y, z - 0.028f - w * 0.22f), new Vector3(0f, y, z - 0.085f) };
        }

        /// <summary>How far the plate stands out at this height (0 foot, 1 tip), in units of its width scale.</summary>
        internal static float HuskSwell(float y)
        {
            y = Mathf.Clamp01(y);
            return 0.25f * Mathf.Sin(Mathf.PI * Mathf.Pow(y, 0.82f));
        }

        /// <summary>One great crystal one unit high with a collar of six small ones.</summary>
        internal static Mesh Spike()
        {
            return Solid("big spike", (p, n, t) =>
            {
                LookGear.Shard(p, n, t, Up * -0.02f, Up, 0.13f, 1.02f, 0.1f);
                for (int k = 0; k < 6; k++) LookGear.Shard(p, n, t, Dir(k * 1.047f) * 0.09f, (Dir(k * 1.047f) * 0.55f + Up).normalized, 0.055f, 0.30f + 0.12f * BigKit.Rnd(k + 40), k);
            });
        }

        /// <summary>A cut ball of radius one: flat faces, slightly uneven.</summary>
        internal static Mesh Ball()
        {
            return Solid("big ball", (p, n, t) =>
            {
                const int rings = 6, segs = 10;
                Vector3[,] v = new Vector3[rings + 1, segs];
                for (int r = 0; r <= rings; r++)
                    for (int s = 0; s < segs; s++)
                    {
                        float lat = Mathf.PI * r / rings, lon = Mathf.PI * 2f * (s + 0.5f * (r & 1)) / segs;
                        float rad = r == 0 || r == rings ? 1f : 0.94f + 0.10f * BigKit.Rnd(r * 31 + s);
                        v[r, s] = new Vector3(Mathf.Sin(lat) * Mathf.Cos(lon), Mathf.Cos(lat), Mathf.Sin(lat) * Mathf.Sin(lon)) * rad;
                    }
                for (int r = 0; r < rings; r++)
                    for (int s = 0; s < segs; s++)
                    {
                        int s1 = (s + 1) % segs;
                        if (r > 0) Tri(p, n, t, v[r, s], v[r, s1], v[r + 1, s], Vector3.zero);
                        if (r < rings - 1) Tri(p, n, t, v[r, s1], v[r + 1, s1], v[r + 1, s], Vector3.zero);
                    }
            });
        }

        /// <summary>A smooth ball of radius one: a darkness whose rim of light is one clean ring.</summary>
        internal static Mesh Globe()
        {
            return Solid("big globe", (p, n, t) =>
            {
                const int rings = 16, segs = 28;
                int first = p.Count;
                for (int r = 0; r <= rings; r++)
                    for (int s = 0; s <= segs; s++)
                    {
                        float lat = Mathf.PI * r / rings, lon = Mathf.PI * 2f * s / segs;
                        Vector3 d = new Vector3(Mathf.Sin(lat) * Mathf.Cos(lon), Mathf.Cos(lat), Mathf.Sin(lat) * Mathf.Sin(lon));
                        p.Add(d);
                        n.Add(d);
                    }
                for (int r = 0; r < rings; r++)
                    for (int s = 0; s < segs; s++)
                    {
                        int a = first + r * (segs + 1) + s, b = a + segs + 1;
                        if (r > 0) { t.Add(a); t.Add(a + 1); t.Add(b); }
                        if (r < rings - 1) { t.Add(a + 1); t.Add(b + 1); t.Add(b); }
                    }
            });
        }

        /// <summary>A crown of radius one lying flat: a band of crystal with 24 teeth up and out.</summary>
        internal static Mesh Crown()
        {
            return Solid("big crown", (p, n, t) =>
            {
                for (int k = 0; k < 24; k++)
                {
                    float a = k * Mathf.PI * 2f / 24f;
                    Vector3 d = Dir(a), tan = Dir(a + Mathf.PI * 0.5f);
                    LookGear.Shard(p, n, t, d * 0.97f - tan * 0.01f, tan, 0.032f, 0.275f, k);
                    if ((k & 1) == 0) LookGear.Shard(p, n, t, d, (d * 0.5f + Up * 0.85f).normalized, 0.045f, 0.30f, k);
                    else LookGear.Shard(p, n, t, d, (d + Up * 0.15f).normalized, 0.035f, 0.17f, k);
                }
            });
        }

        /// <summary>A crescent one unit wide along x, bowed forward along z: thirteen blades, the tallest (one unit) in the middle.</summary>
        internal static Mesh Crescent()
        {
            return Solid("big crescent", (p, n, t) =>
            {
                for (int k = 0; k < 13; k++)
                {
                    float x = k / 12f - 0.5f, mid = 1f - 4f * x * x;
                    Vector3 at = new Vector3(x, 0f, 0.22f * mid);
                    LookGear.Shard(p, n, t, at, new Vector3(x * 0.5f, 0.86f, 0.5f).normalized, 0.045f, 0.50f + 0.5f * mid, k);
                    LookGear.Shard(p, n, t, at + Up * 0.03f, new Vector3(x * 0.8f, 0.18f, 1f).normalized, 0.03f, 0.24f, k + 3);
                }
            });
        }

        /// <summary>
        /// One of twelve plates of the egg of the rite: a strip from the foot (origin) to the tip (one unit up) with a
        /// ridge down its middle. Twelve of them, each turned 30 degrees on, close the egg (widest radius 0.42).
        /// </summary>
        internal static Mesh Gore()
        {
            return Solid("big gore", (p, n, t) =>
            {
                const int rows = 7;
                const float half = 0.235f;
                Vector3 mid = Up * 0.5f;
                for (int r = 0; r < rows; r++)
                {
                    float v0 = r / (float)rows, v1 = (r + 1) / (float)rows;
                    float r0 = EggRadius(v0), r1 = EggRadius(v1);
                    Vector3 l0 = Dir(-half) * r0 + Up * v0, m0 = Dir(0f) * (r0 * 1.07f) + Up * v0, e0 = Dir(half) * r0 + Up * v0;
                    Vector3 l1 = Dir(-half) * r1 + Up * v1, m1 = Dir(0f) * (r1 * 1.07f) + Up * (v1 + 0.02f), e1 = Dir(half) * r1 + Up * v1;
                    Vector3 far = mid + Dir(0f) * 3f;
                    Tri(p, n, t, l0, m0, l1, mid); Tri(p, n, t, m0, m1, l1, mid);
                    Tri(p, n, t, m0, e0, m1, mid); Tri(p, n, t, e0, e1, m1, mid);
                    // The inside, so a plate that flies off is not hollow.
                    Tri(p, n, t, l0, e0 * 0.94f, l1, far); Tri(p, n, t, e0 * 0.94f, e1 * 0.94f, l1, far);
                }
            });
        }

        /// <summary>The radius of the unit egg at a height share from 0 (foot) to 1 (tip).</summary>
        internal static float EggRadius(float v)
        {
            v = Mathf.Clamp01(v);
            // The sine of pi comes out a hair below zero as a float; a power of that is not a number (it gave the mesh NaN bounds).
            return 0.42f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Clamp(v * 0.94f + 0.06f, 0f, 1f))), 0.7f) * (1.12f - 0.3f * v);
        }

        // ------------------------------------------------------------------ shapes of light

        private static Mesh Lightmesh(string name, System.Action<List<Vector3>, List<Color32>, List<int>> build)
        {
            return BattleFx.Kept(name, () =>
            {
                List<Vector3> p = new List<Vector3>();
                List<Color32> c = new List<Color32>();
                List<int> t = new List<int>();
                build(p, c, t);
                Mesh m = new Mesh();
                m.SetVertices(p);
                m.SetColors(c);
                m.SetTriangles(t, 0);
                m.RecalculateBounds();
                return m;
            });
        }

        private static void Quad(List<Vector3> p, List<Color32> c, List<int> t, Vector3 a, Vector3 b, Vector3 d, Vector3 e, float ab, float de)
        {
            int o = p.Count;
            p.Add(a); p.Add(b); p.Add(d); p.Add(e);
            Color32 ca = new Color32(255, 255, 255, (byte)Mathf.Clamp(Mathf.RoundToInt(ab * 255f), 0, 255)), cd = new Color32(255, 255, 255, (byte)Mathf.Clamp(Mathf.RoundToInt(de * 255f), 0, 255));
            c.Add(ca); c.Add(ca); c.Add(cd); c.Add(cd);
            t.Add(o); t.Add(o + 2); t.Add(o + 1); t.Add(o + 1); t.Add(o + 2); t.Add(o + 3);
        }

        /// <summary>A mesh of strips of fire: every corner also tells its place across (0 to 1) and along its strip.</summary>
        private static Mesh Firemesh(string name, System.Action<List<Vector3>, List<Color32>, List<Vector2>, List<int>> build)
        {
            return BattleFx.Kept(name, () =>
            {
                List<Vector3> p = new List<Vector3>();
                List<Color32> c = new List<Color32>();
                List<Vector2> u = new List<Vector2>();
                List<int> t = new List<int>();
                build(p, c, u, t);
                Mesh m = new Mesh();
                m.SetVertices(p);
                m.SetColors(c);
                m.SetUVs(0, u);
                m.SetTriangles(t, 0);
                m.RecalculateBounds();
                return m;
            });
        }

        /// <summary>One piece of a strip from the low edge (a to b) to the high edge (d to e), v0 to v1 along it.</summary>
        private static void Strip(List<Vector3> p, List<Color32> c, List<Vector2> u, List<int> t, Vector3 a, Vector3 b, Vector3 d, Vector3 e, float ab, float de, float v0, float v1)
        {
            Quad(p, c, t, a, b, d, e, ab, de);
            u.Add(new Vector2(0f, v0)); u.Add(new Vector2(1f, v0)); u.Add(new Vector2(0f, v1)); u.Add(new Vector2(1f, v1));
        }

        /// <summary>
        /// A column of light: radius one at the foot, one unit high, strong below and gone at the top. Three crossed strips
        /// that the fire shader gives a torn rim and a hot heart, so it is a living beam and no bar.
        /// </summary>
        internal static Mesh Column()
        {
            return Firemesh("big column", (p, c, u, t) =>
            {
                float[] y = { 0f, 0.05f, 0.25f, 0.6f, 1f }, w = { 2.1f, 1.45f, 1.2f, 1.05f, 0.9f }, al = { 0.75f, 1f, 0.8f, 0.45f, 0f };
                for (int s = 0; s < 3; s++)
                {
                    Vector3 side = Dir(s * 1.0472f + 0.3f);
                    for (int b = 0; b < 4; b++)
                        Strip(p, c, u, t, -side * w[b] + Up * y[b], side * w[b] + Up * y[b], -side * w[b + 1] + Up * y[b + 1], side * w[b + 1] + Up * y[b + 1], al[b], al[b + 1], y[b], y[b + 1]);
                }
            });
        }

        /// <summary>A tongue of flame one unit high and one wide at the foot: three crossed strips that lean and end in a point.</summary>
        internal static Mesh Flame()
        {
            return Firemesh("big flame", (p, c, u, t) =>
            {
                float[] y = { 0f, 0.3f, 0.62f, 0.85f, 1f }, w = { 0.50f, 0.68f, 0.44f, 0.20f, 0f }, al = { 0.7f, 1f, 0.9f, 0.6f, 0f };
                for (int s = 0; s < 3; s++)
                {
                    Vector3 side = Dir(s * 1.047f + 0.2f);
                    for (int b = 0; b < 4; b++)
                    {
                        Vector3 lean0 = side * (0.10f * Mathf.Sin(b * 1.7f + s)), lean1 = side * (0.10f * Mathf.Sin((b + 1) * 1.7f + s));
                        Strip(p, c, u, t, lean0 - side * w[b] + Up * y[b], lean0 + side * w[b] + Up * y[b], lean1 - side * w[b + 1] + Up * y[b + 1], lean1 + side * w[b + 1] + Up * y[b + 1], al[b], al[b + 1], y[b], y[b + 1]);
                    }
                }
            });
        }

        /// <summary>A forked bolt from the origin one unit up: two crossed jagged ribbons 0.06 wide and three forks.</summary>
        internal static Mesh Bolt()
        {
            return Lightmesh("big bolt", (p, c, t) =>
            {
                const int pts = 15;
                Vector3[] line = new Vector3[pts];
                for (int i = 0; i < pts; i++)
                {
                    float edge = i == 0 || i == pts - 1 ? 0f : 1f;
                    line[i] = new Vector3((BigKit.Rnd(i * 3 + 1) - 0.5f) * 0.14f * edge, i / (float)(pts - 1), (BigKit.Rnd(i * 5 + 2) - 0.5f) * 0.14f * edge);
                }
                for (int i = 0; i < pts - 1; i++)
                {
                    Quad(p, c, t, line[i] - Vector3.right * 0.03f, line[i] + Vector3.right * 0.03f, line[i + 1] - Vector3.right * 0.03f, line[i + 1] + Vector3.right * 0.03f, 1f, 1f);
                    Quad(p, c, t, line[i] - Vector3.forward * 0.03f, line[i] + Vector3.forward * 0.03f, line[i + 1] - Vector3.forward * 0.03f, line[i + 1] + Vector3.forward * 0.03f, 1f, 1f);
                }
                for (int k = 0; k < 3; k++)
                {
                    Vector3 from = line[3 + k * 4], way = (Dir(k * 2.3f) * 0.8f - Up * 0.6f).normalized, bend = from + way * 0.09f + Dir(k * 2.3f + 1f) * 0.04f, end = from + way * 0.2f;
                    Vector3 wide = Vector3.Cross(way, Up).normalized * 0.016f;
                    Quad(p, c, t, from - wide, from + wide, bend - wide, bend + wide, 0.9f, 0.7f);
                    Quad(p, c, t, bend - wide, bend + wide, end - wide * 0.2f, end + wide * 0.2f, 0.7f, 0.1f);
                }
            });
        }

        /// <summary>Cracks in a floor: seven jagged arms with branches from the origin to radius one, lying flat.</summary>
        internal static Mesh Crack()
        {
            return Lightmesh("big crack", (p, c, t) =>
            {
                for (int arm = 0; arm < 7; arm++)
                {
                    float a = arm * 0.8976f + (BigKit.Rnd(arm + 70) - 0.5f) * 0.4f, reach = 0.72f + 0.28f * BigKit.Rnd(arm + 80);
                    Vector3 last = Dir(a) * 0.05f + Up * 0.03f;
                    float lastW = 0.034f;
                    for (int s = 1; s <= 6; s++)
                    {
                        float aa = a + (BigKit.Rnd(arm * 9 + s) - 0.5f) * 0.34f, r = reach * s / 6f, w = 0.034f * (1f - s / 6.4f);
                        Vector3 next = Dir(aa) * r + Up * 0.03f, side = Dir(aa + 1.5708f);
                        Quad(p, c, t, last - side * lastW, last + side * lastW, next - side * w, next + side * w, 1f - (s - 1) / 7f, 1f - s / 7f);
                        if (s == 3 || s == 5)
                        {
                            float ba = aa + (s == 3 ? 0.8f : -0.7f);
                            Vector3 tip = next + Dir(ba) * (0.22f * reach), bs = Dir(ba + 1.5708f);
                            Quad(p, c, t, next - bs * w * 0.7f, next + bs * w * 0.7f, tip - bs * 0.003f, tip + bs * 0.003f, 0.7f, 0.15f);
                        }
                        last = next;
                        lastW = w;
                    }
                }
            });
        }

        /// <summary>A wave that runs over a floor: a soft swell of light behind a thin bright edge at radius one.</summary>
        internal static Mesh Teeth()
        {
            return Lightmesh("big wave", (p, c, t) =>
            {
                float[] r = { 0.70f, 0.90f, 0.975f, 1.0f, 1.05f }, al = { 0f, 0.28f, 0.95f, 0.75f, 0f };
                Vector3 lift = Up * 0.004f;
                for (int k = 0; k < 48; k++)
                {
                    float a0 = k * 0.1309f, a1 = (k + 1) * 0.1309f;
                    for (int b = 0; b < 4; b++)
                        Quad(p, c, t, Dir(a0) * r[b] + lift, Dir(a1) * r[b] + lift, Dir(a0) * r[b + 1] + lift, Dir(a1) * r[b + 1] + lift, al[b], al[b + 1]);
                }
            });
        }

        /// <summary>The crest of that wave: tongues of fire that stand on the edge at radius one and lean outward, long and short in turn.</summary>
        internal static Mesh Crest()
        {
            return Firemesh("big crest", (p, c, u, t) =>
            {
                for (int k = 0; k < 30; k++)
                {
                    float a = k * 0.2094f + (BigKit.Rnd(k + 11) - 0.5f) * 0.12f, high = ((k & 1) == 0 ? 0.13f : 0.08f) * (0.8f + 0.5f * BigKit.Rnd(k + 41));
                    Vector3 foot = Dir(a) * 0.96f, side = Dir(a + 1.5708f) * (0.052f + 0.02f * BigKit.Rnd(k + 71)), top = Dir(a) * 1.04f + Up * high, mid = Vector3.Lerp(foot, top, 0.45f);
                    Strip(p, c, u, t, foot - side * 0.7f, foot + side * 0.7f, mid - side, mid + side, 0.9f, 1f, 0f, 0.45f);
                    Strip(p, c, u, t, mid - side, mid + side, top - side * 0.1f, top + side * 0.1f, 1f, 0f, 0.45f, 1f);
                }
            });
        }
    }
}
