using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The kept meshes of the great attacks and the rival: the head and jaw of a sire, the rift, the whirl, the half dome,
    /// the scythe and the danger lane. Each is built once with fixed numbers and then only moved, scaled and faded.
    /// </summary>
    internal static class GreatShapes
    {
        private static readonly Vector3 Up = Vector3.up;

        private static Vector3 Dir(float a) { return new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); }

        private static float Rnd(int i) { return BigKit.Rnd(i + 900); }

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

        private static void Squash(List<Vector3> p, List<Vector3> n, int from, Vector3 s)
        {
            for (int i = from; i < p.Count; i++)
            {
                p[i] = Vector3.Scale(p[i], s);
                n[i] = new Vector3(n[i].x / s.x, n[i].y / s.y, n[i].z / s.z).normalized;
            }
        }

        private static Mesh Lightmesh(string name, System.Action<List<Vector3>, List<Color32>, List<int>> build)
        {
            return BattleFx.Kept(name, () =>
            {
                List<Vector3> p = new List<Vector3>();
                List<Color32> c = new List<Color32>();
                List<int> t = new List<int>();
                build(p, c, t);
                Mesh m = new Mesh();
                m.name = name;
                m.SetVertices(p);
                m.SetColors(c);
                m.SetTriangles(t, 0);
                m.RecalculateBounds();
                return m;
            });
        }

        /// <summary>A quad from the edge a to b (one brightness) to the edge d to e (another), seen from both sides.</summary>
        private static void Quad(List<Vector3> p, List<Color32> c, List<int> t, Vector3 a, Vector3 b, Vector3 d, Vector3 e, float ab, float de)
        {
            int o = p.Count;
            p.Add(a); p.Add(b); p.Add(d); p.Add(e);
            Color32 ca = new Color32(255, 255, 255, (byte)Mathf.Clamp(Mathf.RoundToInt(ab * 255f), 0, 255)), cd = new Color32(255, 255, 255, (byte)Mathf.Clamp(Mathf.RoundToInt(de * 255f), 0, 255));
            c.Add(ca); c.Add(ca); c.Add(cd); c.Add(cd);
            t.Add(o); t.Add(o + 2); t.Add(o + 1); t.Add(o + 1); t.Add(o + 2); t.Add(o + 3);
        }

        /// <summary>The skull of a sire: one unit long, the snout along z, two horns back and up, two cheek blades.</summary>
        internal static Mesh Head()
        {
            return Solid("great head", (p, n, t) =>
            {
                LookGear.Shard(p, n, t, new Vector3(0f, 0f, -0.45f), Vector3.forward, 0.30f, 1.0f, 0.3f);
                Squash(p, n, 0, new Vector3(1f, 0.72f, 1f));
                for (int s = -1; s <= 1; s += 2)
                {
                    LookGear.Shard(p, n, t, new Vector3(0.16f * s, 0.10f, -0.22f), new Vector3(0.28f * s, 0.72f, -0.62f).normalized, 0.085f, 0.62f, 1f + s);
                    LookGear.Shard(p, n, t, new Vector3(0.20f * s, -0.04f, -0.36f), new Vector3(0.45f * s, -0.05f, 0.88f).normalized, 0.11f, 0.52f, 2f + s);
                    LookGear.Shard(p, n, t, new Vector3(0.10f * s, 0.12f, 0.02f), new Vector3(0.2f * s, 0.9f, -0.3f).normalized, 0.05f, 0.2f, 3f + s);
                }
            });
        }

        /// <summary>The lower jaw of a sire: 0.85 long along z from the hinge at the origin, four teeth up.</summary>
        internal static Mesh Jaw()
        {
            return Solid("great jaw", (p, n, t) =>
            {
                LookGear.Shard(p, n, t, new Vector3(0f, 0f, -0.05f), Vector3.forward, 0.20f, 0.9f, 0.6f);
                Squash(p, n, 0, new Vector3(1f, 0.42f, 1f));
                for (int k = 0; k < 4; k++)
                {
                    float side = (k & 1) == 0 ? 1f : -1f, z = k < 2 ? 0.30f : 0.55f;
                    LookGear.Shard(p, n, t, new Vector3(0.085f * side, 0.03f, z), new Vector3(0.1f * side, 1f, 0.1f).normalized, 0.035f, 0.2f, k);
                }
            });
        }

        /// <summary>A rift in a floor: from the origin one unit along z, at most one wide, torn edges, brightest down its middle.</summary>
        internal static Mesh Rift()
        {
            return Lightmesh("great rift", (p, c, t) =>
            {
                const int seg = 18;
                Vector3 lastL = new Vector3(-0.05f, 0.05f, 0f), lastM = new Vector3(0f, 0.05f, 0f), lastR = new Vector3(0.05f, 0.05f, 0f);
                for (int i = 1; i <= seg; i++)
                {
                    float z = i / (float)seg, mid = (Rnd(i * 3) - 0.5f) * 0.30f * (1f - z * 0.5f);
                    float w = i == seg ? 0.01f : 0.5f * (0.38f + 0.62f * Rnd(i * 7 + 1)) * (1f - 0.75f * z * z);
                    Vector3 m = new Vector3(mid, 0.05f, z), l = new Vector3(mid - w, 0.05f, z - 0.02f * Rnd(i)), r = new Vector3(mid + w, 0.05f, z + 0.02f * Rnd(i + 5));
                    Quad(p, c, t, lastL, l, lastM, m, 0f, 1f);
                    Quad(p, c, t, lastM, m, lastR, r, 1f, 0f);
                    lastL = l; lastM = m; lastR = r;
                }
            });
        }

        /// <summary>The floor of a whirl: seven bent arms of light from the middle to radius one, lying flat.</summary>
        internal static Mesh Swirl()
        {
            return Lightmesh("great swirl", (p, c, t) =>
            {
                const int seg = 14;
                for (int arm = 0; arm < 7; arm++)
                {
                    float a0 = arm * 0.8976f + Rnd(arm) * 0.3f;
                    for (int i = 0; i < seg; i++)
                    {
                        float s0 = i / (float)seg, s1 = (i + 1) / (float)seg;
                        float r0 = 0.10f + 0.90f * s0, r1 = 0.10f + 0.90f * s1, w0 = 0.012f + 0.06f * Mathf.Sin(Mathf.PI * s0), w1 = 0.012f + 0.06f * Mathf.Sin(Mathf.PI * s1);
                        Vector3 d0 = Dir(a0 + s0 * 2.3f), d1 = Dir(a0 + s1 * 2.3f), lift = Up * 0.06f;
                        float al0 = Mathf.Pow(Mathf.Sin(Mathf.PI * s0), 0.6f), al1 = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * s1)), 0.6f);
                        Quad(p, c, t, d0 * (r0 - w0) + lift, d1 * (r1 - w1) + lift, d0 * r0 + lift, d1 * r1 + lift, 0f, 1f);
                        Quad(p, c, t, d0 * r0 + lift, d1 * r1 + lift, d0 * (r0 + w0 * 0.4f) + lift, d1 * (r1 + w1 * 0.4f) + lift, al0, 0f);
                        if (al1 < 0f) break;
                    }
                }
            });
        }

        /// <summary>The wall of a whirl: eleven streaks that climb round a ring of radius one, one unit high in all.</summary>
        internal static Mesh Gale()
        {
            return Lightmesh("great gale", (p, c, t) =>
            {
                const int seg = 8;
                for (int k = 0; k < 11; k++)
                {
                    float a0 = k * 0.5712f + Rnd(k + 20) * 0.3f, y0 = Rnd(k + 30) * 0.55f, rad = 1f - 0.14f * Rnd(k + 40), wide = 0.035f + 0.04f * Rnd(k + 50);
                    for (int i = 0; i < seg; i++)
                    {
                        float s0 = i / (float)seg, s1 = (i + 1) / (float)seg;
                        Vector3 b0 = Dir(a0 + s0 * 1.0f) * rad + Up * (y0 + 0.42f * s0), b1 = Dir(a0 + s1 * 1.0f) * rad + Up * (y0 + 0.42f * s1);
                        float al0 = Mathf.Sin(Mathf.PI * s0), al1 = Mathf.Sin(Mathf.PI * s1), w0 = wide * (0.3f + al0), w1 = wide * (0.3f + al1);
                        Quad(p, c, t, b0, b1, b0 + Up * w0, b1 + Up * w1, al0 * 0.5f + 0.5f * al1, 0f);
                        Quad(p, c, t, b0, b1, b0 - Up * w0 * 0.5f, b1 - Up * w1 * 0.5f, al0 * 0.5f + 0.5f * al1, 0f);
                    }
                }
            });
        }

        /// <summary>
        /// Half of the dome of night (the side of x above zero), radius one: seven bones of light from the ground to the top,
        /// a thin skin between them and a bright hem on the ground. Two of them, one turned half round, close the dome.
        /// </summary>
        internal static Mesh HalfDome()
        {
            return Lightmesh("great half dome", (p, c, t) =>
            {
                const int rows = 6, cols = 12;
                for (int j = 0; j < cols; j++)
                {
                    float a0 = -1.5708f + j * Mathf.PI / cols, a1 = -1.5708f + (j + 1) * Mathf.PI / cols;
                    for (int i = 0; i < rows; i++)
                    {
                        float e0 = i * 1.5708f / rows, e1 = (i + 1) * 1.5708f / rows;
                        Vector3 p00 = Dir(a0) * Mathf.Cos(e0) + Up * Mathf.Sin(e0), p10 = Dir(a1) * Mathf.Cos(e0) + Up * Mathf.Sin(e0);
                        Vector3 p01 = Dir(a0) * Mathf.Cos(e1) + Up * Mathf.Sin(e1), p11 = Dir(a1) * Mathf.Cos(e1) + Up * Mathf.Sin(e1);
                        // The skin sags between two bones like the web of a wing.
                        Quad(p, c, t, p00, p10, p01, p11, i == 0 ? 0.30f : 0.07f + 0.03f * i, 0.07f + 0.03f * (i + 1));
                        if ((j & 1) == 0 || j == cols - 1)
                        {
                            float w = 0.022f * (1.3f - 0.8f * i / rows);
                            Vector3 side = Dir(a0 + 1.5708f) * w, edge0 = j == cols - 1 && (j & 1) != 0 ? p10 : p00, edge1 = j == cols - 1 && (j & 1) != 0 ? p11 : p01;
                            Quad(p, c, t, edge0 - side, edge0 + side, edge1 - side, edge1 + side, 0.95f - 0.07f * i, 0.95f - 0.07f * (i + 1));
                        }
                    }
                    Vector3 f0 = Dir(a0), f1 = Dir(a1);
                    Quad(p, c, t, f0 * 0.97f + Up * 0.004f, f1 * 0.97f + Up * 0.004f, f0 * 1.02f + Up * 0.004f, f1 * 1.02f + Up * 0.004f, 0.2f, 1f);
                    // A claw on the hem at every second bone.
                    if ((j & 1) == 0) Quad(p, c, t, f0 * 1.0f, Dir(a0 + 0.05f) * 1.0f, f0 * 0.9f + Up * 0.01f, f0 * 0.9f + Up * 0.01f, 1f, 0.3f);
                }
            });
        }

        /// <summary>The scythe: a flat crescent on a ring of radius one, 150 degrees long, sharp outside, soft inside.</summary>
        internal static Mesh Scythe()
        {
            return Lightmesh("great scythe", (p, c, t) =>
            {
                const int seg = 18;
                for (int i = 0; i < seg; i++)
                {
                    float s0 = i / (float)seg, s1 = (i + 1) / (float)seg, a0 = s0 * 2.6f, a1 = s1 * 2.6f;
                    float w0 = 0.26f * Mathf.Sin(Mathf.PI * s0 * 0.5f + 0.02f) * (1f - 0.25f * s0), w1 = 0.26f * Mathf.Sin(Mathf.PI * s1 * 0.5f + 0.02f) * (1f - 0.25f * s1);
                    Quad(p, c, t, Dir(a0), Dir(a1), Dir(a0) * (1f - w0), Dir(a1) * (1f - w1), 0.3f + 0.7f * s0, 0f);
                    Quad(p, c, t, Dir(a0) * 1.012f, Dir(a1) * 1.012f, Dir(a0), Dir(a1), 0f, 0.3f + 0.7f * s1);
                }
            });
        }

        /// <summary>The body of a danger lane: one wide (x), one long (z) from the origin, a faint floor with eight arrow heads that point away.</summary>
        internal static Mesh LaneBody()
        {
            return Lightmesh("great lane body", (p, c, t) =>
            {
                Vector3 lift = Up * 0.05f;
                Quad(p, c, t, new Vector3(-0.5f, 0f, 0f) + lift, new Vector3(-0.5f, 0f, 1f) + lift, lift, new Vector3(0f, 0f, 1f) + lift, 0.10f, 0.32f);
                Quad(p, c, t, lift, new Vector3(0f, 0f, 1f) + lift, new Vector3(0.5f, 0f, 0f) + lift, new Vector3(0.5f, 0f, 1f) + lift, 0.32f, 0.10f);
                for (int k = 0; k < 8; k++)
                {
                    float z = 0.04f + k * 0.118f;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Vector3 tip = new Vector3(0f, 0.06f, z + 0.085f), wing = new Vector3(0.40f * s, 0.06f, z), back = new Vector3(0f, 0f, -0.035f);
                        Quad(p, c, t, tip, wing, tip + back, wing + back, 0.95f, 0.15f);
                    }
                }
            });
        }

        /// <summary>The two edges of a danger lane: a hard line and saw teeth that point inward, one wide, one long from the origin.</summary>
        internal static Mesh LaneEdge()
        {
            return Lightmesh("great lane edge", (p, c, t) =>
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = 0.5f * s;
                    Quad(p, c, t, new Vector3(x, 0.07f, 0f), new Vector3(x, 0.07f, 1f), new Vector3(x - 0.035f * s, 0.07f, 0f), new Vector3(x - 0.035f * s, 0.07f, 1f), 1f, 0.9f);
                    for (int k = 0; k < 22; k++)
                    {
                        float z0 = k / 22f, z1 = (k + 0.8f) / 22f, zt = (k + 0.9f) / 22f, deep = (k & 1) == 0 ? 0.15f : 0.09f;
                        Vector3 tip = new Vector3(x - deep * s, 0.07f, zt);
                        Quad(p, c, t, new Vector3(x - 0.03f * s, 0.07f, z0), new Vector3(x - 0.03f * s, 0.07f, z1), tip, tip, 1f, 0.45f);
                    }
                    // A low fence of light on the edge, so it also reads from the side.
                    Quad(p, c, t, new Vector3(x, 0.02f, 0f), new Vector3(x, 0.02f, 1f), new Vector3(x, 0.30f, 0f), new Vector3(x, 0.30f, 1f), 0.8f, 0f);
                }
            });
        }
    }
}
