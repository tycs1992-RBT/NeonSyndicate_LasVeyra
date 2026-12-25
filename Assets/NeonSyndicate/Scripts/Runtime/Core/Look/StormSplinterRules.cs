using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The splinters that fly in the storm round a hidden place: a crystal broken to a point at both ends, one metre long from
    /// its tail (zero) to its tip (one). Pure shape, no engine calls, so a test can prove that no splinter has a hole. The corner
    /// colours are the ones the crystal shader reads: open sky, worn edge, a tone for each facet, the way from root to tip.
    /// </summary>
    public static class StormSplinterRules
    {
        /// <summary>Slim ones that lead and stout ones between them.</summary>
        public const int Shapes = 2;

        private struct Cut
        {
            public int Sides;
            public float LowAt, HighAt, Low, High, Uneven;
        }

        private static readonly Cut[] Cuts =
        {
            new Cut { Sides = 5, LowAt = 0.20f, HighAt = 0.60f, Low = 0.052f, High = 0.082f, Uneven = 0.05f },
            new Cut { Sides = 6, LowAt = 0.15f, HighAt = 0.50f, Low = 0.095f, High = 0.130f, Uneven = 0.07f }
        };

        /// <summary>The widest a splinter of a shape gets to either side, in shares of its length.</summary>
        public static float Reach(int shape) { return Cuts[Mathf.Clamp(shape, 0, Shapes - 1)].High * 1.25f; }

        /// <summary>Three corners for each triangle, every facet with corners of its own (flat faces, sharp edges).</summary>
        public static void Build(int shape, List<Vector3> corners, List<Vector3> normals, List<Color32> colors)
        {
            Cut c = Cuts[Mathf.Clamp(shape, 0, Shapes - 1)];
            corners.Clear();
            normals.Clear();
            colors.Clear();
            Vector3 tail = Vector3.zero, tip = new Vector3(0f, 1f, 0f);
            Vector3[] low = new Vector3[c.Sides], high = new Vector3[c.Sides];
            for (int i = 0; i < c.Sides; i++)
            {
                float turn = (i + 0.34f * (Share(shape, i, 1) - 0.5f)) * Mathf.PI * 2f / c.Sides, wide = 0.80f + 0.42f * Share(shape, i, 2);
                Vector3 way = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn));
                low[i] = way * (c.Low * wide) + Vector3.up * (c.LowAt + c.Uneven * (Share(shape, i, 3) * 2f - 1f));
                high[i] = way * (c.High * wide) + Vector3.up * (c.HighAt + c.Uneven * (Share(shape, i, 4) * 2f - 1f));
            }
            for (int i = 0; i < c.Sides; i++)
            {
                int n = (i + 1) % c.Sides;
                byte side = (byte)(70 + 150 * Share(shape, i, 5)), end = (byte)(70 + 150 * Share(shape, i, 6)), back = (byte)(60 + 110 * Share(shape, i, 7));
                Face(corners, normals, colors, tail, low[i], low[n], back);
                Face(corners, normals, colors, low[i], high[i], high[n], side);
                Face(corners, normals, colors, low[i], high[n], low[n], side);
                Face(corners, normals, colors, high[i], tip, high[n], end);
            }
        }

        private static void Face(List<Vector3> corners, List<Vector3> normals, List<Color32> colors, Vector3 a, Vector3 b, Vector3 c, byte tone)
        {
            Vector3 n = Vector3.Cross(b - a, c - a).normalized, middle = (a + b + c) / 3f;
            if (n.x * middle.x + n.z * middle.z < 0f)
            {
                Vector3 swap = b;
                b = c;
                c = swap;
                n = -n;
            }
            corners.Add(a);
            corners.Add(b);
            corners.Add(c);
            for (int i = corners.Count - 3; i < corners.Count; i++)
            {
                normals.Add(n);
                float up = Mathf.Clamp01(corners[i].y);
                colors.Add(new Color32(255, (byte)(up < 0.01f || up > 0.99f ? 170 : 140), tone, (byte)Mathf.RoundToInt(255f * (0.75f + 0.25f * up))));
            }
        }

        // A fixed share from 0 to 1 for a side of a shape.
        private static float Share(int shape, int side, int what)
        {
            return Mathf.Repeat((shape * 7 + side * 3 + what * 11 + 1) * 0.61803f + side * side * 0.127f, 1f);
        }
    }
}
