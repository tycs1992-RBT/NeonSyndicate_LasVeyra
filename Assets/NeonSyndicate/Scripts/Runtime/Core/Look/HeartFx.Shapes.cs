using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The few meshes of light that only Heartfall needs. All are one unit big, carry their brightness in the corners
    /// (alpha) and are made once and kept by BattleFx.
    /// </summary>
    internal static class HeartShapes
    {
        private static float Rnd(int i) { return BigKit.Rnd(i + 1700); }

        private static Mesh Make(string name, System.Action<List<Vector3>, List<Color32>, List<Vector2>, List<int>> build)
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

        private static Color32 Al(float a) { return new Color32(255, 255, 255, (byte)Mathf.Clamp(Mathf.RoundToInt(a * 255f), 0, 255)); }

        /// <summary>
        /// A soft ball of light of radius one: three balls inside each other, brighter towards the middle. With HeartFx.Soft their
        /// rims fade away, so a flash looks like a glow and not like a flat disc.
        /// </summary>
        internal static Mesh Glow()
        {
            return Make("heart glow", (p, c, u, t) =>
            {
                const int rings = 14, segs = 24;
                for (int shell = 0; shell < 3; shell++)
                {
                    float r = shell == 0 ? 1f : shell == 1 ? 0.72f : 0.44f, lit = shell == 0 ? 0.20f : shell == 1 ? 0.32f : 0.55f;
                    int first = p.Count;
                    for (int i = 0; i <= rings; i++)
                        for (int k = 0; k <= segs; k++)
                        {
                            float lat = Mathf.PI * i / rings, lon = Mathf.PI * 2f * k / segs;
                            p.Add(new Vector3(Mathf.Sin(lat) * Mathf.Cos(lon), Mathf.Cos(lat), Mathf.Sin(lat) * Mathf.Sin(lon)) * r);
                            c.Add(Al(lit));
                            u.Add(Vector2.zero);
                        }
                    for (int i = 0; i < rings; i++) Join(t, first + i * (segs + 1), first + (i + 1) * (segs + 1), segs);
                }
            });
        }

        /// <summary>Joins two rows of the same length (each cols + 1 corners) with quads.</summary>
        private static void Join(List<int> t, int a, int b, int cols)
        {
            for (int k = 0; k < cols; k++)
            {
                t.Add(a + k); t.Add(b + k); t.Add(a + k + 1);
                t.Add(a + k + 1); t.Add(b + k); t.Add(b + k + 1);
            }
        }

        /// <summary>
        /// A flat disc of light of radius one: a calm middle, streaks of brighter and darker light toward the rim, a bright
        /// broken rim and a soft fall-off outside it. The surface of the flood, the song of an anchor, the glow of a warning.
        /// </summary>
        internal static Mesh Disc()
        {
            return Make("heart disc", (p, c, u, t) =>
            {
                const int N = 56;
                float[] r = { 0f, 0.30f, 0.62f, 0.86f, 0.965f, 1.0f, 1.06f }, al = { 0.42f, 0.36f, 0.44f, 0.55f, 1f, 0.7f, 0f };
                for (int ring = 0; ring < r.Length; ring++)
                {
                    for (int i = 0; i <= N; i++)
                    {
                        int k = i % N;
                        float a = k * Mathf.PI * 2f / N, grain = ring == 0 ? 1f : 0.55f + 0.45f * Rnd(k * 3 + ring * 31), jag = ring >= 4 ? 0.955f + 0.09f * Rnd(k * 5 + 7) : 1f;
                        float rr = r[ring] * jag;
                        p.Add(new Vector3(Mathf.Cos(a) * rr, 0f, Mathf.Sin(a) * rr));
                        c.Add(Al(al[ring] * grain));
                        u.Add(new Vector2(i / (float)N * 8f, r[ring]));
                    }
                }
                for (int ring = 0; ring < r.Length - 1; ring++) Join(t, ring * (N + 1), (ring + 1) * (N + 1), N);
            });
        }

        /// <summary>
        /// One petal of the ward: a third of a dome of radius one, its middle toward z, the foot on the ground. Nearly clear,
        /// with a slow grain like ice (long streaks from foot to top), a bright seam on both sides and a hem on the ground.
        /// </summary>
        internal static Mesh Petal()
        {
            return Make("heart petal", (p, c, u, t) =>
            {
                const int Cols = 16, Rows = 9;
                for (int row = 0; row <= Rows; row++)
                {
                    float e = row / (float)Rows * Mathf.PI * 0.5f, v = row / (float)Rows;
                    for (int col = 0; col <= Cols; col++)
                    {
                        float s = col / (float)Cols, a = (s - 0.5f) * (Mathf.PI * 2f / 3f);
                        p.Add(new Vector3(Mathf.Sin(a) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Cos(a) * Mathf.Cos(e)));
                        float seam = Mathf.Pow(Mathf.Abs(s - 0.5f) * 2f, 6f), hem = Mathf.Pow(1f - v, 8f), top = Mathf.Pow(v, 10f);
                        float streak = Rnd(col * 11) > 0.62f ? 0.16f * (0.4f + 0.6f * Rnd(col * 3 + row / 3)) : 0.04f * Rnd(col + row * 17);
                        c.Add(Al(0.07f + streak + 0.75f * seam + 0.5f * hem + 0.6f * top));
                        u.Add(new Vector2(s * 3f, v));
                    }
                }
                for (int row = 0; row < Rows; row++) Join(t, row * (Cols + 1), (row + 1) * (Cols + 1), Cols);
            });
        }

        /// <summary>
        /// The tear in the sky: a ragged strip one unit long along z and one unit wide at its widest, lying flat, bright in
        /// the middle, clear at the torn edges, pointed at both ends.
        /// </summary>
        internal static Mesh Tear()
        {
            return Make("heart tear", (p, c, u, t) =>
            {
                const int N = 48;
                for (int i = 0; i <= N; i++)
                {
                    float s = i / (float)N, z = s - 0.5f;
                    float body = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * s)), 0.55f), wl = 0.5f * body * (0.45f + 0.55f * Rnd(i * 3)), wr = 0.5f * body * (0.45f + 0.55f * Rnd(i * 3 + 1));
                    float mid = (Rnd(i * 7 + 2) - 0.5f) * 0.22f * body;
                    p.Add(new Vector3(mid - wl, 0f, z)); c.Add(Al(0f)); u.Add(new Vector2(0f, s * 12f));
                    p.Add(new Vector3(mid - wl * 0.25f, 0f, z)); c.Add(Al(0.9f * body)); u.Add(new Vector2(0.35f, s * 12f));
                    p.Add(new Vector3(mid + wr * 0.25f, 0f, z)); c.Add(Al(0.9f * body)); u.Add(new Vector2(0.65f, s * 12f));
                    p.Add(new Vector3(mid + wr, 0f, z)); c.Add(Al(0f)); u.Add(new Vector2(1f, s * 12f));
                }
                for (int i = 0; i < N; i++) Join(t, i * 4, (i + 1) * 4, 3);
            });
        }

        /// <summary>
        /// The cloud wall: a ring of radius one and height one that stands on the ground, thick at the foot, torn at the top,
        /// with long hanging shreds. Two of them turning against each other make a wall that moves.
        /// </summary>
        internal static Mesh Wall()
        {
            return Make("heart wall", (p, c, u, t) =>
            {
                const int N = 64;
                float[] y = { 0f, 0.10f, 0.38f, 0.72f, 1f }, al = { 0.55f, 1f, 0.9f, 0.55f, 0f };
                for (int row = 0; row < y.Length; row++)
                {
                    for (int i = 0; i <= N; i++)
                    {
                        int k = i % N;
                        float a = k * Mathf.PI * 2f / N, bulge = 1f + 0.06f * (Rnd(k * 3 + row * 13) - 0.5f) + 0.05f * y[row];
                        float high = row >= 3 ? y[row] * (0.70f + 0.30f * Rnd(k * 5 + row)) : y[row];
                        p.Add(new Vector3(Mathf.Cos(a) * bulge, high, Mathf.Sin(a) * bulge));
                        c.Add(Al(al[row] * (0.88f + 0.12f * Rnd(k * 7 + row * 3))));
                        // For the fire paint: across 0.5 is its full body, 1 its torn rim, so the top of the wall is torn by the noise.
                        u.Add(new Vector2(0.5f + 0.5f * y[row], i / (float)N * 10f));
                    }
                }
                for (int row = 0; row < y.Length - 1; row++) Join(t, row * (N + 1), (row + 1) * (N + 1), N);
            });
        }

        /// <summary>A circle of radius one as points for a line, lying flat: fills a kept array and returns it.</summary>
        internal static Vector3[] Circle(Vector3[] into, Vector3 centre, float radius, float share)
        {
            int n = into.Length;
            float arc = Mathf.PI * 2f * Mathf.Clamp01(share);
            for (int i = 0; i < n; i++)
            {
                float a = arc * i / (n - 1);
                into[i] = centre + new Vector3(Mathf.Sin(a) * radius, 0f, Mathf.Cos(a) * radius);
            }
            return into;
        }
    }
}
