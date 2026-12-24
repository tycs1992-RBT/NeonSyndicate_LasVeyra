using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Cuts a body into the pieces it breaks into. Every corner of the body belongs to one bone; bones are joined until
    /// the wanted number of groups is left (fingers go to the hand, small parts to their neighbour), and groups that are
    /// too large (a chest, a coat) are cut in two across their longest side. Each group then becomes one faceted crystal
    /// of twenty faces whose twelve corners are real points of the body, so the pieces keep the body's own outline.
    /// Plain maths only: no engine calls. One instance holds its own work space and is used again and again.
    /// </summary>
    public sealed class ShatterCut
    {
        /// <summary>The corners of a piece, the faces of a piece, and the most groups the work space holds.</summary>
        public const int Corners = 12, Faces = 20, GroupCap = 256;

        /// <summary>The twelve directions a piece looks for its corners in (the corners of a regular solid of twenty faces).</summary>
        public static readonly Vector3[] Dirs = MakeDirs();

        /// <summary>The twenty faces of a piece, three corners each.</summary>
        public static readonly int[] Tris =
        {
            0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11,
            1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
            3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9,
            4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
        };

        private readonly int[] _count = new int[GroupCap], _to = new int[GroupCap];
        private readonly Vector3[] _sum = new Vector3[GroupCap], _min = new Vector3[GroupCap], _max = new Vector3[GroupCap];
        private readonly float[] _best = new float[GroupCap * Corners];

        private static Vector3[] MakeDirs()
        {
            const float g = 1.6180339f;
            Vector3[] d =
            {
                new Vector3(-1f, g, 0f), new Vector3(1f, g, 0f), new Vector3(-1f, -g, 0f), new Vector3(1f, -g, 0f),
                new Vector3(0f, -1f, g), new Vector3(0f, 1f, g), new Vector3(0f, -1f, -g), new Vector3(0f, 1f, -g),
                new Vector3(g, 0f, -1f), new Vector3(g, 0f, 1f), new Vector3(-g, 0f, -1f), new Vector3(-g, 0f, 1f)
            };
            float m = 1f / Mathf.Sqrt(1f + g * g);
            for (int i = 0; i < d.Length; i++) d[i] = d[i] * m;
            return d;
        }

        /// <summary>
        /// Sorts n points into groups. On the way in, label holds a number for each point (its bone; any number from 0
        /// up, all 0 for a body without bones); on the way out it holds the group, from 0 to the answer less one.
        /// The answer is the number of groups: want, unless the body has too few points for that.
        /// </summary>
        public int Group(Vector3[] pts, int[] label, int n, int want)
        {
            if (pts == null || label == null || n <= 0) return 0;
            want = Mathf.Clamp(want, 1, GroupCap / 2);
            int groups = 0;
            for (int i = 0; i < GroupCap; i++) { _to[i] = -1; _count[i] = 0; _sum[i] = Vector3.zero; }
            // Every number that is used gets a group of its own (numbers beyond the work space share).
            for (int i = 0; i < n; i++)
            {
                int raw = label[i] < 0 ? 0 : label[i] % GroupCap;
                if (_to[raw] < 0) _to[raw] = groups++;
                int g = _to[raw];
                _count[g]++;
                _sum[g] += pts[i];
            }
            // Join the smallest group to its nearest neighbour until few enough are left and none is a crumb.
            int crumb = Mathf.Max(4, n / (want * 6));
            while (groups > 1)
            {
                int small = 0;
                for (int g = 1; g < groups; g++) if (_count[g] < _count[small]) small = g;
                if (groups <= want && _count[small] >= crumb) break;
                Vector3 c = _sum[small] / _count[small];
                int near = -1;
                float nearest = float.MaxValue;
                for (int g = 0; g < groups; g++)
                {
                    if (g == small) continue;
                    float d = (_sum[g] / _count[g] - c).sqrMagnitude;
                    if (d < nearest) { nearest = d; near = g; }
                }
                _count[near] += _count[small];
                _sum[near] += _sum[small];
                int last = groups - 1;
                for (int i = 0; i < GroupCap; i++)
                {
                    if (_to[i] == small) _to[i] = near;
                }
                if (small != last)
                {
                    _count[small] = _count[last];
                    _sum[small] = _sum[last];
                    for (int i = 0; i < GroupCap; i++) if (_to[i] == last) _to[i] = small;
                }
                groups--;
            }
            for (int i = 0; i < n; i++) label[i] = _to[label[i] < 0 ? 0 : label[i] % GroupCap];
            // Cut the largest group in two across its longest side until there are enough.
            while (groups < want)
            {
                for (int g = 0; g < groups; g++)
                {
                    _min[g] = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
                    _max[g] = new Vector3(float.MinValue, float.MinValue, float.MinValue);
                }
                for (int i = 0; i < n; i++)
                {
                    int g = label[i];
                    _min[g] = Vector3.Min(_min[g], pts[i]);
                    _max[g] = Vector3.Max(_max[g], pts[i]);
                }
                int big = -1;
                float widest = 0f;
                for (int g = 0; g < groups; g++)
                {
                    if (_count[g] < 2 * crumb) continue;
                    Vector3 e = _max[g] - _min[g];
                    float w = Mathf.Max(e.x, Mathf.Max(e.y, e.z));
                    if (w > widest) { widest = w; big = g; }
                }
                if (big < 0 || widest < 0.0001f) break;
                Vector3 ext = _max[big] - _min[big], mid = _sum[big] / _count[big];
                int axis = ext.x >= ext.y && ext.x >= ext.z ? 0 : ext.y >= ext.z ? 1 : 2;
                float at = axis == 0 ? mid.x : axis == 1 ? mid.y : mid.z;
                int moved = 0;
                Vector3 sum = Vector3.zero;
                for (int i = 0; i < n; i++)
                {
                    if (label[i] != big) continue;
                    float v = axis == 0 ? pts[i].x : axis == 1 ? pts[i].y : pts[i].z;
                    if (v <= at) continue;
                    label[i] = groups;
                    moved++;
                    sum += pts[i];
                }
                if (moved == 0 || moved == _count[big])
                {
                    // Every point on one side: this group cannot be cut. Put it back and stop.
                    if (moved > 0) for (int i = 0; i < n; i++) if (label[i] == groups) label[i] = big;
                    break;
                }
                _count[groups] = moved;
                _sum[groups] = sum;
                _count[big] -= moved;
                _sum[big] -= sum;
                groups++;
            }
            return groups;
        }

        /// <summary>The middle of a group after Group.</summary>
        public Vector3 Middle(int group)
        {
            return _count[group] > 0 ? _sum[group] / _count[group] : Vector3.zero;
        }

        /// <summary>How many points a group holds after Group.</summary>
        public int Count(int group) { return _count[group]; }

        /// <summary>
        /// Finds the twelve corners of every group: for each direction the point of the group that lies furthest that
        /// way. Corners gets twelve points for each group, group after group (it must hold groups times twelve).
        /// Only every step-th point is looked at, for bodies with very many points.
        /// </summary>
        public void Find(Vector3[] pts, int[] label, int n, int groups, int step, Vector3[] corners)
        {
            if (step < 1) step = 1;
            for (int g = 0; g < groups; g++)
            {
                Vector3 c = Middle(g);
                for (int k = 0; k < Corners; k++) { _best[g * Corners + k] = float.MinValue; corners[g * Corners + k] = c; }
            }
            for (int i = 0; i < n; i += step)
            {
                int g = label[i];
                if (g < 0 || g >= groups) continue;
                Vector3 p = pts[i];
                int at = g * Corners;
                for (int k = 0; k < Corners; k++)
                {
                    Vector3 d = Dirs[k];
                    float far = p.x * d.x + p.y * d.y + p.z * d.z;
                    if (far > _best[at + k]) { _best[at + k] = far; corners[at + k] = p; }
                }
            }
        }

        /// <summary>
        /// Builds the faces of one piece from its twelve corners (starting at first in corners), around the middle of
        /// those corners. Out go corner points measured from that middle, three for each face, and the flat normal of
        /// each face, written from at on. Every face looks outwards (the game draws one side only): the turn from the
        /// first corner over the second to the third, as cross(b - a, c - a), points away from the middle. Faces without
        /// size are left out. Squeeze scales the piece along the direction flat (1 leaves it), for panes; stretch does
        /// the same along the longest side of the piece and thins it across, for needles. The answer is the number of
        /// points written (three for each face, at most sixty).
        /// </summary>
        public static int Build(Vector3[] corners, int first, Vector3 flat, float squeeze, float stretch, Vector3[] outP, Vector3[] outN, int at, out Vector3 middle)
        {
            Vector3 mid = Vector3.zero;
            for (int k = 0; k < Corners; k++) mid += corners[first + k];
            mid /= Corners;
            middle = mid;
            Vector3 longest = Vector3.up;
            float far = 0f;
            if (stretch != 1f)
            {
                for (int k = 0; k < Corners; k++)
                {
                    Vector3 o = corners[first + k] - mid;
                    if (o.sqrMagnitude > far) { far = o.sqrMagnitude; longest = o; }
                }
                longest = far > 1e-8f ? longest / Mathf.Sqrt(far) : Vector3.up;
            }
            int made = 0;
            for (int t = 0; t < Faces; t++)
            {
                Vector3 a = Shape(corners[first + Tris[t * 3]] - mid, flat, squeeze, longest, stretch);
                Vector3 b = Shape(corners[first + Tris[t * 3 + 1]] - mid, flat, squeeze, longest, stretch);
                Vector3 c = Shape(corners[first + Tris[t * 3 + 2]] - mid, flat, squeeze, longest, stretch);
                Vector3 n = Vector3.Cross(b - a, c - a);
                float area = n.magnitude;
                if (area < 1e-7f) continue;
                n /= area;
                if (Vector3.Dot(n, a + b + c) < 0f)
                {
                    Vector3 swap = b;
                    b = c;
                    c = swap;
                    n = -n;
                }
                outP[at + made] = a; outP[at + made + 1] = b; outP[at + made + 2] = c;
                outN[at + made] = n; outN[at + made + 1] = n; outN[at + made + 2] = n;
                made += 3;
            }
            return made;
        }

        private static Vector3 Shape(Vector3 o, Vector3 flat, float squeeze, Vector3 longest, float stretch)
        {
            if (squeeze != 1f) o += flat * (Vector3.Dot(o, flat) * (squeeze - 1f));
            if (stretch != 1f)
            {
                float along = Vector3.Dot(o, longest);
                Vector3 across = o - longest * along;
                o = longest * (along * stretch) + across * (1f / stretch) * 0.75f;
            }
            return o;
        }
    }
}
