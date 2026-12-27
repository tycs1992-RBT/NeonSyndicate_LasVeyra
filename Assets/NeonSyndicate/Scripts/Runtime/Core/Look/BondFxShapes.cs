using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The shared shapes and small helpers of the Link, the mirror moves and the signs in the air. Light shapes carry only
    /// corners and a strength in the corner colour (strong in the middle, nothing at the rim), so they glow softly without
    /// a picture; they are made once and kept. Pieces are drawn by the pooled kit of the big pet effects.
    /// </summary>
    internal static class BondFxShapes
    {
        /// <summary>The owner numbers of the pieces in the pooled kit.</summary>
        internal const int OwnerLine = 21, OwnerMirror = 22, OwnerSky = 23;

        private static void Row(List<Vector3> p, List<Color32> c, Vector3 mid, Vector3 side, float half, float strength)
        {
            byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(strength * 255f), 0, 255);
            p.Add(mid - side * half); p.Add(mid); p.Add(mid + side * half);
            c.Add(new Color32(255, 255, 255, 0)); c.Add(new Color32(255, 255, 255, a)); c.Add(new Color32(255, 255, 255, 0));
        }

        private static void Join(List<int> t, int a, int b)
        {
            for (int k = 0; k < 2; k++)
            {
                t.Add(a + k); t.Add(b + k); t.Add(a + k + 1);
                t.Add(a + k + 1); t.Add(b + k); t.Add(b + k + 1);
            }
        }

        private static Mesh Make(string name, System.Action<List<Vector3>, List<Color32>, List<int>> build)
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

        /// <summary>A bar of light from the origin one unit up, one unit wide: three crossed soft strips, so it is never seen edge-on.</summary>
        internal static Mesh Beam()
        {
            return Make("bond beam", (p, c, t) =>
            {
                float[] y = { 0f, 0.05f, 0.5f, 0.95f, 1f }, al = { 0f, 1f, 0.9f, 1f, 0f };
                for (int s = 0; s < 3; s++)
                {
                    float a = s * 1.0472f + 0.2f;
                    Vector3 side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    int o = p.Count;
                    for (int r = 0; r < y.Length; r++) Row(p, c, Vector3.up * y[r], side, 0.5f, al[r]);
                    for (int r = 0; r < y.Length - 1; r++) Join(t, o + r * 3, o + (r + 1) * 3);
                }
            });
        }

        /// <summary>A streak of light one unit long along y, centred, one unit wide at its belly and pointed at both ends (the head is the blunter one).</summary>
        internal static Mesh Streak()
        {
            return Make("bond streak", (p, c, t) =>
            {
                float[] y = { -0.5f, -0.2f, 0.2f, 0.4f, 0.5f }, w = { 0.02f, 0.3f, 0.5f, 0.34f, 0.02f }, al = { 0f, 0.7f, 1f, 1f, 0.2f };
                for (int s = 0; s < 3; s++)
                {
                    float a = s * 1.0472f + 0.5f;
                    Vector3 side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    int o = p.Count;
                    for (int r = 0; r < y.Length; r++) Row(p, c, Vector3.up * y[r], side, w[r], al[r]);
                    for (int r = 0; r < y.Length - 1; r++) Join(t, o + r * 3, o + (r + 1) * 3);
                }
            });
        }

        /// <summary>A hoop of light of radius one lying flat: a flat band and an upright band, each 0.1 wide and soft at its rims.</summary>
        internal static Mesh Hoop()
        {
            return Make("bond hoop", (p, c, t) =>
            {
                const int N = 36;
                for (int band = 0; band < 2; band++)
                {
                    int o = p.Count;
                    for (int i = 0; i <= N; i++)
                    {
                        float a = i * Mathf.PI * 2f / N;
                        Vector3 r = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                        Row(p, c, r, band == 0 ? r : Vector3.up, 0.05f, 1f);
                    }
                    for (int i = 0; i < N; i++) Join(t, o + i * 3, o + (i + 1) * 3);
                }
            });
        }

        /// <summary>Half a hoop (an arch) of radius one standing in the plane of x and y, feet on the x axis: a band 0.1 wide, twice crossed.</summary>
        internal static Mesh Arch()
        {
            return Make("bond arch", (p, c, t) =>
            {
                const int N = 24;
                for (int band = 0; band < 2; band++)
                {
                    int o = p.Count;
                    for (int i = 0; i <= N; i++)
                    {
                        float a = i * Mathf.PI / N;
                        Vector3 r = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                        Row(p, c, r, band == 0 ? r : Vector3.forward, 0.05f, 1f);
                    }
                    for (int i = 0; i < N; i++) Join(t, o + i * 3, o + (i + 1) * 3);
                }
            });
        }

        /// <summary>Where the picture is taken from (the origin when there is no camera).</summary>
        internal static Vector3 Eye()
        {
            PlayerCamera cam = Game.Cam;
            if (cam != null) return cam.transform.position;
            Camera main = Camera.main;
            return main != null ? main.transform.position : Vector3.zero;
        }

        /// <summary>A turn that looks along a direction, safe for a direction of no length or straight up.</summary>
        internal static Quaternion Face(Vector3 way)
        {
            if (way.sqrMagnitude < 1e-8f) return Quaternion.identity;
            way.Normalize();
            return Quaternion.LookRotation(way, Mathf.Abs(way.y) > 0.98f ? Vector3.forward : Vector3.up);
        }

        /// <summary>Any direction at a right angle to this one.</summary>
        internal static Vector3 Aside(Vector3 way)
        {
            Vector3 s = Vector3.Cross(Mathf.Abs(way.y) > 0.9f ? Vector3.forward : Vector3.up, way);
            return s.sqrMagnitude < 1e-8f ? Vector3.right : s.normalized;
        }

        /// <summary>The grown crystal of a family that stands on its foot: blade, prong or tooth.</summary>
        internal static Mesh Grown(WarFamily f)
        {
            return f == WarFamily.Ember ? BigShapes.Blade() : f == WarFamily.Storm ? BigShapes.Prong() : BigShapes.Tooth();
        }

        /// <summary>A piece of light that stands where it is: it snaps open, holds, and leaves. y of the mesh points along the direction.</summary>
        internal static void Light(Mesh mesh, float delay, Vector3 at, Vector3 along, float length, float wide, float hold, float outT, int exit, Color c)
        {
            BigKit.Add(mesh, BattleFx.LineMat, delay, BigKit.Stay, at, at, 0.05f, hold, outT, exit, new Vector3(wide, length, wide), BigKit.Along(along), c);
            BigKit.From(new Vector3(wide * 2.2f, length * 0.4f, wide * 2.2f));
        }

        /// <summary>A piece of light that flies from a to b, its y along the way.</summary>
        internal static void Fly(Mesh mesh, float delay, Vector3 a, Vector3 b, float seconds, float length, float wide, float outT, int exit, Color c)
        {
            BigKit.Add(mesh, BattleFx.LineMat, delay, BigKit.Fly, a, b, seconds, 0f, outT, exit, new Vector3(wide, length, wide), BigKit.Along(b - a), c);
        }

        /// <summary>A soft round glow that looks at the camera: it swells and is gone.</summary>
        internal static void Flash(float delay, Vector3 at, float size, float seconds, Color c)
        {
            BigKit.Add(BattleFx.Square(), BattleFx.DotMat, delay, BigKit.Stay, at, at, 0.04f, 0f, seconds, BigKit.Swell, new Vector3(size, size, size), Face(Eye() - at), c);
            BigKit.From(new Vector3(size * 0.3f, size * 0.3f, size * 0.3f));
        }

        /// <summary>A solid crystal of a family that flies from a to b with its foot behind it, then breaks away.</summary>
        internal static void Thrown(Mesh mesh, WarFamily f, float delay, Vector3 a, Vector3 b, float seconds, Vector3 size, Vector3 after)
        {
            Material m = BigMats.Lit(f);
            if (m == null) return;
            BigKit.Add(mesh, m, delay, BigKit.Fly, a, b, seconds, 0f, 0.5f, BigKit.Scatter, size, BigKit.Along(a - b), Color.white);
            BigKit.Via(after);
            BigKit.Spin(Vector3.up, 300f);
        }
    }
}
