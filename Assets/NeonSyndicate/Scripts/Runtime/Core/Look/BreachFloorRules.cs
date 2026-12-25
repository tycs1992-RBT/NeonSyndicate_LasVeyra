using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The plain maths of the four breach floors (Ember crust, Storm glass sand, Void slabs, Glass puddles): the small
    /// pattern picture all four read, the ragged edge, and the rings of the sheet that is laid over the land. No engine calls.
    /// </summary>
    public static class BreachFloorRules
    {
        /// <summary>Side of the pattern picture in dots, cells along one side, rings and spokes of the sheet.</summary>
        public const int Size = 256, Cells = 8, Rings = 10, Spokes = 28;
        /// <summary>How far the floor reaches from the tear, and how high it lies over the land, in metres.</summary>
        public const float Radius = 9f, Above = 0.04f;

        /// <summary>A number from 0 to 1 that depends only on a cell and a salt.</summary>
        public static float Hash(float x, float y, float salt)
        {
            float v = Mathf.Sin(x * 127.1f + y * 311.7f + salt * 74.7f) * 43758.5453f;
            return v - Mathf.Floor(v);
        }

        private static float Wrap(float v, int period)
        {
            float m = v % period;
            return m < 0f ? m + period : m;
        }

        /// <summary>Smooth noise from 0 to 1 that repeats after one picture.</summary>
        public static float Noise(float u, float v, int period, float salt)
        {
            float x = u * period, y = v * period, ix = Mathf.Floor(x), iy = Mathf.Floor(y), fx = x - ix, fy = y - iy;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            float a = Hash(Wrap(ix, period), Wrap(iy, period), salt), b = Hash(Wrap(ix + 1f, period), Wrap(iy, period), salt);
            float c = Hash(Wrap(ix, period), Wrap(iy + 1f, period), salt), d = Hash(Wrap(ix + 1f, period), Wrap(iy + 1f, period), salt);
            return (a * (1f - fx) + b * fx) * (1f - fy) + (c * (1f - fx) + d * fx) * fy;
        }

        /// <summary>
        /// One dot of the pattern at a place from 0 to 1: x how far it is from the edge of its plate (0 on the seam),
        /// y the random number of its plate, z smooth noise, w thin branching lines. It repeats without a seam.
        /// </summary>
        public static Vector4 Dot(float u, float v)
        {
            float x = u * Cells, y = v * Cells, ix = Mathf.Floor(x), iy = Mathf.Floor(y), f1 = 9f, f2 = 9f, id = 0f;
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    float cx = ix + dx, cy = iy + dy, wx = Wrap(cx, Cells), wy = Wrap(cy, Cells);
                    float px = cx + 0.15f + 0.7f * Hash(wx, wy, 1f) - x, py = cy + 0.15f + 0.7f * Hash(wx, wy, 2f) - y;
                    float d = Mathf.Sqrt(px * px + py * py);
                    if (d < f1) { f2 = f1; f1 = d; id = Hash(wx, wy, 3f); }
                    else if (d < f2) f2 = d;
                }
            }
            float n = (Noise(u, v, 4, 5f) * 2f + Noise(u, v, 8, 6f)) / 3f, m = (Noise(u, v, 6, 7f) * 2f + Noise(u, v, 12, 8f)) / 3f;
            return new Vector4(Mathf.Clamp01((f2 - f1) * 2f), id, n, Mathf.Clamp01(1f - Mathf.Abs(m - 0.5f) * 9f));
        }

        /// <summary>The whole pattern picture, four bytes a dot, row after row.</summary>
        public static byte[] Pattern()
        {
            byte[] bytes = new byte[Size * Size * 4];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    Vector4 d = Dot((x + 0.5f) / Size, (y + 0.5f) / Size);
                    int at = (y * Size + x) * 4;
                    bytes[at] = (byte)(d.x * 255f + 0.5f);
                    bytes[at + 1] = (byte)(d.y * 255f + 0.5f);
                    bytes[at + 2] = (byte)(d.z * 255f + 0.5f);
                    bytes[at + 3] = (byte)(d.w * 255f + 0.5f);
                }
            }
            return bytes;
        }

        /// <summary>How much of the floor is there at a share of its reach (0 middle, 1 rim): 1 inside, fading out raggedly with the noise.</summary>
        public static float Edge(float share, float noise)
        {
            float t = Mathf.Clamp01((share + (noise - 0.5f) * 0.5f - 0.55f) / 0.45f);
            return 1f - t * t * (3f - 2f * t);
        }

        /// <summary>The distance of a ring of the sheet from the middle: closer together near the tear.</summary>
        public static float RingAt(int ring)
        {
            float t = Mathf.Clamp01(ring / (float)Rings);
            return Radius * 1.08f * (0.35f * t + 0.65f * t * t);
        }
    }

    /// <summary>
    /// Which Spark Hounds of a pack are joined by a short bolt right now: two living hounds within reach, at most a few
    /// at a time, a new choice every tick. Plain maths, so it can be tested without the engine.
    /// </summary>
    public static class SwarmArcRules
    {
        /// <summary>Hounds closer than this are a pack; never more bolts than Most at a time.</summary>
        public const float Within = 5f;
        public const int Most = 8;

        /// <summary>Fills a and b with the pairs that spark in this tick and returns how many (at most Most and the room in a and b).</summary>
        public static int Pick(Vector3[] at, bool[] hound, int count, int tick, int[] a, int[] b)
        {
            if (at == null || hound == null || a == null || b == null) return 0;
            int n = 0, room = Mathf.Min(Most, Mathf.Min(a.Length, b.Length));
            if (count > at.Length) count = at.Length;
            if (count > hound.Length) count = hound.Length;
            for (int i = 0; i < count && n < room; i++)
            {
                if (!hound[i]) continue;
                for (int j = i + 1; j < count && n < room; j++)
                {
                    if (!hound[j] || (at[i] - at[j]).sqrMagnitude > Within * Within) continue;
                    if (((i * 31 + j * 17 + tick * 7) % 3) != 0) continue;
                    a[n] = i;
                    b[n] = j;
                    n++;
                }
            }
            return n;
        }
    }
}
