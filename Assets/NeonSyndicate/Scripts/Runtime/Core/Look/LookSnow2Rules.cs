using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>One group of the snow land: where it stands and which big part leads it.</summary>
    public sealed class Snow2Group
    {
        public int Index, Big, Seed;
        public float X, Z, Yaw;
    }

    /// <summary>One piece of a group, as an offset from the middle of the group (metres, degrees).</summary>
    public struct Snow2Piece
    {
        public string Part, Style;
        public float X, Z, Yaw, Sx, Sy, Sz, Sink;
        /// <summary>0 the big part, 1 a middle part, 2 a drift of snow, 3 a small stone.</summary>
        public int Role;
    }

    /// <summary>
    /// Where the groups of the snow land (the Rimewood) stand and what each holds. Pure rules: a jittered honeycomb over
    /// the deep snow, every spot tested against the blocked grid of the wilds (roads, sites, lots, Pois), the fixed places
    /// of the Frostline, a list of further places and the pines; then a second pass fills what the honeycomb left open.
    /// </summary>
    public static class LookSnow2Rules
    {
        /// <summary>The nine big parts, in the order of Snow2Group.Big.</summary>
        public static readonly string[] Big =
        {
            "snow2_wave", "snow2_hand", "snow2_fins", "snow2_tree", "snow2_belfry", "snow2_lanterns", "snow2_cairn", "snow2_sledge", "snow2_pool"
        };

        /// <summary>The three drifts of snow, small to large.</summary>
        public static readonly string[] Drifts = { "snow2_drift_1", "snow2_drift_2", "snow2_drift_3" };

        /// <summary>Metres between two groups of the honeycomb, and how far a group may slide from its point at first.</summary>
        public const float Spacing = 90f, Jitter = 9f;
        public const int Tries = 6;
        /// <summary>The radius a group fills, the clear metres to the rim of a listed place, and the snow depth a group needs.</summary>
        public const float Room = 10f, PlaceClear = 30f, MinSnow = 6f;
        /// <summary>Honeycomb groups keep this far apart; a group of the second pass may come this close.</summary>
        public const float MinGap = 70f, FillGap = 48f, FillStep = 15f;
        /// <summary>Two groups closer than this never share a big part.</summary>
        public const float Neighbour = 110f;
        /// <summary>From any open point of the snow two groups stand within this.</summary>
        public const float Near = 120f;
        /// <summary>No pine stands this close to the middle of a group; smaller pieces keep PineStep from every pine.</summary>
        public const float PineClear = 7f, PineStep = 2.5f;
        /// <summary>Every drift lies along one wind (degrees), give or take 15.</summary>
        public const float WindYaw = 35f;
        /// <summary>Never more groups than this, and never more pieces in a group: 118 times 12 stays under 1,500 copies.</summary>
        public const int MaxGroups = 118, MaxPieces = 12, MaxCopies = 1500;
        /// <summary>The southern edge of the search (the snow starts north of it).</summary>
        public const float South = 880f;

        /// <summary>The places of the Frostline a group keeps out of: the wardens' outpost, Titan Hollow, the frozen lake, the gate of Rimehollow, the Rime Crown and the burial ground.</summary>
        public static readonly WildsLayout.Reserved[] Fixed =
        {
            new WildsLayout.Reserved(new Vector3(-330f, 0f, 1185f), 60f), new WildsLayout.Reserved(new Vector3(-1050f, 0f, 1255f), 70f),
            new WildsLayout.Reserved(new Vector3(-760f, 0f, 1330f), 84f), new WildsLayout.Reserved(new Vector3(-1041f, 0f, 1072f), 70f),
            new WildsLayout.Reserved(new Vector3(-814f, 0f, 1446f), 60f), new WildsLayout.Reserved(new Vector3(-588f, 0f, 700f), 60f)
        };

        /// <summary>True on deep snow inside the walls.</summary>
        public static bool InSnow(float x, float z)
        {
            return Mathf.Abs(x) <= WildsLayout.Outer && Mathf.Abs(z) <= WildsLayout.Outer && CityLayout.SnowCover(x, z) >= MinSnow;
        }

        /// <summary>True where a group may stand: deep snow, off the blocked grid, clear of the fixed and the listed places and of every pine.</summary>
        public static bool Free(float x, float z, Func<float, float, float, bool> blocked, IList<WildsLayout.Reserved> places, IList<Vector3> pines)
        {
            if (!InSnow(x, z)) return false;
            if (blocked != null && blocked(x, z, Room)) return false;
            if (Within(x, z, Fixed, Room) || Within(x, z, places, PlaceClear)) return false;
            return !NearPine(x, z, pines, PineClear);
        }

        private static bool Within(float x, float z, IList<WildsLayout.Reserved> list, float extra)
        {
            if (list == null) return false;
            for (int i = 0; i < list.Count; i++)
            {
                float dx = list[i].Point.x - x, dz = list[i].Point.z - z, r = list[i].Radius + extra;
                if (r > 0f && dx * dx + dz * dz < r * r) return true;
            }
            return false;
        }

        /// <summary>True when a pine stands within a distance of a point.</summary>
        public static bool NearPine(float x, float z, IList<Vector3> pines, float within)
        {
            if (pines == null) return false;
            float w = within * within;
            for (int i = 0; i < pines.Count; i++)
            {
                float dx = pines[i].x - x, dz = pines[i].z - z;
                if (dx * dx + dz * dz < w) return true;
            }
            return false;
        }

        /// <summary>Every group of the snow land, the same for the same seed.</summary>
        public static List<Snow2Group> Plan(Func<float, float, float, bool> blocked, IList<WildsLayout.Reserved> places, IList<Vector3> pines, int seed)
        {
            List<Snow2Group> groups = new List<Snow2Group>();
            float row = Spacing * 0.8660254f, edge = WildsLayout.Outer;
            int rows = Mathf.CeilToInt((edge - South) / row), cols = Mathf.CeilToInt(2f * edge / Spacing);
            for (int r = 0; r <= rows; r++)
                for (int c = 0; c <= cols; c++)
                {
                    float bx = -edge + c * Spacing + ((r & 1) == 1 ? Spacing * 0.5f : 0f), bz = South + r * row;
                    for (int t = 0; t < Tries && groups.Count < MaxGroups; t++)
                    {
                        float reach = Jitter + (Spacing * 0.3f - Jitter) * t / (Tries - 1f);
                        float x = bx + (WildsLayout.Hash01(c * 16 + t, r, seed) - 0.5f) * 2f * reach;
                        float z = bz + (WildsLayout.Hash01(c * 16 + t, r, seed + 7) - 0.5f) * 2f * reach;
                        if (!Free(x, z, blocked, places, pines) || Nearest(groups, x, z) < MinGap) continue;
                        Add(groups, x, z, seed * 31 + r * 977 + c * 131, WildsLayout.Hash01(c, r, seed + 3) * 360f);
                        break;
                    }
                }
            // The second pass: any open point that still sees fewer than two groups gets one of its own.
            int n = 0;
            for (float z = South; z <= edge; z += FillStep)
                for (float x = -edge; x <= edge; x += FillStep, n++)
                {
                    if (groups.Count >= MaxGroups) break;
                    if (!InSnow(x, z) || Around(groups, x, z, Near - FillStep) >= 2 || Nearest(groups, x, z) < FillGap) continue;
                    if (!Free(x, z, blocked, places, pines)) continue;
                    Add(groups, x, z, seed * 37 + n * 613, WildsLayout.Hash01(n, 5, seed + 3) * 360f);
                }
            for (int i = 0; i < groups.Count; i++) groups[i].Big = Choose(groups, i);
            return groups;
        }

        private static void Add(List<Snow2Group> groups, float x, float z, int seed, float yaw)
        {
            groups.Add(new Snow2Group { Index = groups.Count, X = x, Z = z, Seed = seed, Yaw = yaw });
        }

        private static int Choose(List<Snow2Group> groups, int at)
        {
            Snow2Group g = groups[at];
            int best = 0;
            float bestScore = -1e9f;
            for (int k = 0; k < Big.Length; k++)
            {
                // The nearest earlier group that already wears this part: under the neighbour reach it is out.
                float nearest = 1e9f;
                for (int j = 0; j < at; j++)
                {
                    if (groups[j].Big != k) continue;
                    float dx = groups[j].X - g.X, dz = groups[j].Z - g.Z;
                    nearest = Mathf.Min(nearest, dx * dx + dz * dz);
                }
                nearest = Mathf.Sqrt(nearest);
                float score = WildsLayout.Hash01(g.Seed, k, 41) + Mathf.Min(nearest, Neighbour * 3f) / Neighbour * 0.3f;
                if (nearest < Neighbour) score -= 100f - nearest / Neighbour;
                if (score > bestScore) { bestScore = score; best = k; }
            }
            return best;
        }

        /// <summary>Everything a group holds: one big part, two or three middle ones, three or four drifts along the wind and a few stones.</summary>
        public static void Pieces(Snow2Group g, List<Snow2Piece> into)
        {
            float size = 0.95f + 0.25f * R(g, 1);
            into.Add(new Snow2Piece { Part = Big[g.Big], Style = "ice", Yaw = g.Yaw, Sx = size, Sy = size, Sz = size, Sink = 0.05f, Role = 0 });
            int mids = R(g, 2) > 0.5f ? 3 : 2;
            float turn = R(g, 3) * 360f;
            for (int i = 0; i < mids; i++)
            {
                float a = (turn + i * 120f + (R(g, 10 + i) - 0.5f) * 46f) * Mathf.Deg2Rad, d = 7.5f + 2.5f * R(g, 20 + i);
                Snow2Piece p = new Snow2Piece { X = Mathf.Cos(a) * d, Z = Mathf.Sin(a) * d, Yaw = R(g, 30 + i) * 360f, Role = 1 };
                if (i == 0)
                {
                    // A small brother of another big part, so a group is never one thing in a ring of plain rocks.
                    float s = 0.42f + 0.13f * R(g, 5);
                    p.Part = Big[(g.Big + 2 + (int)(R(g, 4) * 5.99f)) % Big.Length]; p.Style = "ice"; p.Sx = p.Sy = p.Sz = s; p.Sink = 0.03f;
                }
                else if (i == 1)
                {
                    float w = 1.8f + 1.2f * R(g, 40);
                    p.Part = "rock_" + (1 + (int)(R(g, 50) * 7.99f)); p.Style = "frost"; p.Sx = w; p.Sz = w * (0.75f + 0.4f * R(g, 60)); p.Sy = w * (0.55f + 0.35f * R(g, 70)); p.Sink = p.Sy * 0.14f;
                }
                else
                {
                    float h = 1.8f + R(g, 41);
                    p.Part = "cluster_" + (1 + (int)(R(g, 51) * 8.99f)); p.Style = "ice"; p.Sx = p.Sz = h * 0.85f; p.Sy = h; p.Sink = h * 0.05f;
                }
                into.Add(p);
            }
            int drifts = R(g, 6) > 0.4f ? 4 : 3;
            for (int i = 0; i < drifts; i++)
            {
                float a = (turn + 57f + i * 360f / drifts + (R(g, 80 + i) - 0.5f) * 40f) * Mathf.Deg2Rad, d = i == 0 ? 6.5f : 5.5f + 5.5f * R(g, 90 + i), s = 0.85f + 0.35f * R(g, 100 + i);
                into.Add(new Snow2Piece
                {
                    Part = Drifts[i == 0 ? 2 : i == 3 ? 0 : 1], Style = "frost", X = Mathf.Cos(a) * d, Z = Mathf.Sin(a) * d, Yaw = WindYaw + (R(g, 110 + i) - 0.5f) * 30f,
                    Sx = s, Sy = s, Sz = s, Sink = 0.02f, Role = 2
                });
            }
            int stones = 3 + (int)(R(g, 7) * 1.99f);
            for (int i = 0; i < stones; i++)
            {
                float a = R(g, 120 + i) * 6.2832f, d = 3f + (Room - 3f) * R(g, 130 + i), w = 0.4f + 0.5f * R(g, 140 + i);
                into.Add(new Snow2Piece { Part = "rock_" + (1 + (int)(R(g, 160 + i) * 7.99f)), Style = "frost", X = Mathf.Cos(a) * d, Z = Mathf.Sin(a) * d, Yaw = R(g, 180 + i) * 360f, Sx = w, Sy = w * 0.7f, Sz = w * 0.9f, Sink = w * 0.12f, Role = 3 });
            }
        }

        private static float R(Snow2Group g, int n) { return WildsLayout.Hash01(g.Seed, n, 977); }

        /// <summary>How many groups stand within a distance of a point.</summary>
        public static int Around(IList<Snow2Group> groups, float x, float z, float within)
        {
            int n = 0;
            for (int i = 0; i < groups.Count; i++)
            {
                float dx = groups[i].X - x, dz = groups[i].Z - z;
                if (dx * dx + dz * dz <= within * within) n++;
            }
            return n;
        }

        /// <summary>Metres from a point to the nearest group other than `skip` (a huge number when there is none).</summary>
        public static float Nearest(IList<Snow2Group> groups, float x, float z, int skip = -1)
        {
            float best = 1e18f;
            for (int i = 0; i < groups.Count; i++)
            {
                if (i == skip) continue;
                float dx = groups[i].X - x, dz = groups[i].Z - z;
                best = Mathf.Min(best, dx * dx + dz * dz);
            }
            return Mathf.Sqrt(best);
        }
    }
}
