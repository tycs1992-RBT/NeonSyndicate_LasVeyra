using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The signs of the eight syndicates as flat plates in a square from -1 to 1, seen from both sides. They hang on the
    /// keep's banners and, large and glowing, over its gate. Built from simple convex pieces; engine-free.
    /// </summary>
    public static partial class KeepGeometry
    {
        /// <summary>Half the thickness of a sigil plate before it is scaled.</summary>
        public const float SigilDepth = 0.12f;

        /// <summary>One sigil (submesh 0), facing both -z and +z.</summary>
        public static void BuildSigil(MeshBuilder m, KeepSigil sigil)
        {
            switch (sigil)
            {
                case KeepSigil.Flame:
                    // Three tongues that rise from one root, the middle one tallest.
                    Plate(m, 0.02f, 0.98f, -0.24f, 0.3f, -0.32f, -0.3f, 0f, -0.92f, 0.32f, -0.3f, 0.24f, 0.3f);
                    Plate(m, -0.62f, 0.5f, -0.78f, -0.05f, -0.68f, -0.5f, -0.18f, -0.92f, -0.42f, -0.3f);
                    Plate(m, 0.58f, 0.66f, 0.42f, -0.3f, 0.18f, -0.92f, 0.68f, -0.5f, 0.78f, 0f);
                    break;
                case KeepSigil.Bolt:
                    Plate(m, 0.12f, 0.95f, -0.5f, 0.02f, -0.02f, 0.02f, 0.5f, 0.95f);
                    Plate(m, 0.02f, 0.12f, -0.38f, -0.95f, 0.5f, 0.12f);
                    for (int s = -1; s <= 1; s += 2) Bar(m, s * 0.7f, 0.5f, s * 0.7f, -0.5f, 0.1f);
                    break;
                case KeepSigil.Anchor:
                    Arc(m, 0f, 0.7f, 0.14f, 0.27f, 0f, 360f, 14);
                    Bar(m, 0f, 0.46f, 0f, -0.75f, 0.17f);
                    Bar(m, -0.42f, 0.24f, 0.42f, 0.24f, 0.13f);
                    Arc(m, 0f, -0.12f, 0.62f, 0.8f, 200f, 340f, 12);
                    Plate(m, -0.98f, -0.3f, -0.72f, -0.62f, -0.55f, -0.12f);
                    Plate(m, 0.98f, -0.3f, 0.55f, -0.12f, 0.72f, -0.62f);
                    break;
                case KeepSigil.Scales:
                    Bar(m, 0f, 0.78f, 0f, -0.7f, 0.12f);
                    Bar(m, -0.78f, 0.56f, 0.78f, 0.56f, 0.1f);
                    Bar(m, -0.42f, -0.78f, 0.42f, -0.78f, 0.16f);
                    Plate(m, 0f, 0.98f, -0.13f, 0.8f, 0f, 0.62f, 0.13f, 0.8f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Bar(m, s * 0.66f, 0.54f, s * 0.92f, -0.12f, 0.045f);
                        Bar(m, s * 0.66f, 0.54f, s * 0.4f, -0.12f, 0.045f);
                        Plate(m, s * 0.66f - 0.32f, -0.1f, s * 0.66f - 0.18f, -0.32f, s * 0.66f + 0.18f, -0.32f, s * 0.66f + 0.32f, -0.1f);
                    }
                    break;
                case KeepSigil.Crown:
                    Bar(m, -0.72f, -0.62f, 0.72f, -0.62f, 0.22f);
                    Plate(m, -0.72f, -0.46f, -0.24f, -0.46f, -0.86f, 0.42f);
                    Plate(m, 0.72f, -0.46f, 0.86f, 0.42f, 0.24f, -0.46f);
                    Plate(m, -0.4f, -0.46f, 0.4f, -0.46f, 0f, 0.74f);
                    Disc(m, 0f, 0.84f, 0.13f, 8);
                    for (int s = -1; s <= 1; s += 2) Disc(m, s * 0.86f, 0.52f, 0.12f, 8);
                    break;
                case KeepSigil.Mask:
                    // Horns, brows, eyes and fangs: a face without a face.
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Plate(m, s * 0.3f, 0.36f, s * 0.62f, 0.28f, s * 0.86f, 0.6f, s * 0.78f, 0.98f);
                        Plate(m, s * 0.08f, 0.1f, s * 0.7f, 0.34f, s * 0.72f, 0.18f, s * 0.12f, -0.06f);
                        Plate(m, s * 0.18f, -0.14f, s * 0.6f, 0.06f, s * 0.5f, -0.2f);
                        Plate(m, s * 0.24f, -0.52f, s * 0.44f, -0.5f, s * 0.38f, -0.94f);
                    }
                    Bar(m, -0.56f, -0.46f, 0.56f, -0.46f, 0.1f);
                    Plate(m, 0f, -0.06f, -0.1f, -0.32f, 0.1f, -0.32f);
                    break;
                case KeepSigil.Lotus:
                    for (int i = -3; i <= 3; i++)
                    {
                        float a = i * 27f * Mathf.Deg2Rad, len = 1.45f - Mathf.Abs(i) * 0.13f;
                        Vector2 dir = new Vector2(Mathf.Sin(a), Mathf.Cos(a)), side = new Vector2(dir.y, -dir.x) * 0.15f, foot = new Vector2(0f, -0.58f);
                        Vector2 low = foot + dir * (len * 0.3f), mid = foot + dir * (len * 0.68f), tip = foot + dir * len;
                        Plate(m, low.x, low.y, mid.x - side.x, mid.y - side.y, tip.x, tip.y, mid.x + side.x, mid.y + side.y);
                    }
                    Arc(m, 0f, -0.2f, 0.62f, 0.74f, 215f, 325f, 10);
                    break;
                default:
                    // Five pipes sing over two waves.
                    for (int i = -2; i <= 2; i++) Bar(m, i * 0.3f, -0.05f, i * 0.3f, 0.88f - Mathf.Abs(i) * 0.24f, 0.17f);
                    for (int row = 0; row < 2; row++)
                        for (int i = -1; i <= 1; i++) Arc(m, i * 0.56f, -0.22f - row * 0.36f, 0.22f, 0.34f, 200f, 340f, 7);
                    break;
            }
        }

        // ================================================================== flat pieces

        /// <summary>A convex plate through the given x, y pairs (any direction round), with a front and a back.</summary>
        private static void Plate(MeshBuilder m, params float[] xy)
        {
            int n = xy.Length / 2;
            float area = 0f;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                area += xy[i * 2] * xy[j * 2 + 1] - xy[j * 2] * xy[i * 2 + 1];
            }
            for (int i = 1; i < n - 1; i++)
            {
                int b = area >= 0f ? i : i + 1, c = area >= 0f ? i + 1 : i;
                Vector3 p0 = new Vector3(xy[0], xy[1], SigilDepth), p1 = new Vector3(xy[b * 2], xy[b * 2 + 1], SigilDepth), p2 = new Vector3(xy[c * 2], xy[c * 2 + 1], SigilDepth);
                Facet(m, 0, p0, p1, p2);
                Vector3 back = new Vector3(0f, 0f, -2f * SigilDepth);
                Facet(m, 0, p0 + back, p2 + back, p1 + back);
            }
        }

        private static void Bar(MeshBuilder m, float x0, float y0, float x1, float y1, float width)
        {
            Vector2 d = new Vector2(x1 - x0, y1 - y0).normalized * (width * 0.5f);
            Plate(m, x0 - d.y, y0 + d.x, x0 + d.y, y0 - d.x, x1 + d.y, y1 - d.x, x1 - d.y, y1 + d.x);
        }

        private static void Disc(MeshBuilder m, float cx, float cy, float r, int sides)
        {
            float[] xy = new float[sides * 2];
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                xy[i * 2] = cx + Mathf.Cos(a) * r;
                xy[i * 2 + 1] = cy + Mathf.Sin(a) * r;
            }
            Plate(m, xy);
        }

        /// <summary>Part of a flat ring between two angles (degrees, 0 to the right, 90 up).</summary>
        private static void Arc(MeshBuilder m, float cx, float cy, float inner, float outer, float from, float to, int steps)
        {
            for (int i = 0; i < steps; i++)
            {
                float a = Mathf.Lerp(from, to, i / (float)steps) * Mathf.Deg2Rad, b = Mathf.Lerp(from, to, (i + 1) / (float)steps) * Mathf.Deg2Rad;
                Plate(m, cx + Mathf.Cos(a) * inner, cy + Mathf.Sin(a) * inner, cx + Mathf.Cos(a) * outer, cy + Mathf.Sin(a) * outer,
                      cx + Mathf.Cos(b) * outer, cy + Mathf.Sin(b) * outer, cx + Mathf.Cos(b) * inner, cy + Mathf.Sin(b) * inner);
            }
        }
    }
}
