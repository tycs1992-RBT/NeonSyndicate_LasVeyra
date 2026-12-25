using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The four grounds a group of the open land can stand on.</summary>
    public enum Land2Ground { Clay = 0, Gravel = 1, Salt = 2, Glass = 3 }

    /// <summary>One group of the open land: where it stands, which big part leads it and what ground lies under it.</summary>
    public sealed class Land2Group
    {
        public int Index, Big, Seed;
        public float X, Z, Yaw;
        public WildBiome Land;
        public Land2Ground Ground;
    }

    /// <summary>One piece of a group, as an offset from the middle of the group (metres, degrees).</summary>
    public struct Land2Piece
    {
        public string Part, Style;
        public float X, Z, Yaw, Sx, Sy, Sz, Sink;
        /// <summary>0 the big part, 1 a middle part, 2 a small stone, 3 dry grass, 4 a piece of the ground.</summary>
        public int Role;
    }

    /// <summary>A box a player cannot walk through, in the space of the big part (y up, z is the depth of the model).</summary>
    public struct Land2Box
    {
        public float X, Y, Z, Sx, Sy, Sz;
        public Land2Box(float x, float y, float z, float sx, float sy, float sz) { X = x; Y = y; Z = z; Sx = sx; Sy = sy; Sz = sz; }
    }

    /// <summary>
    /// Where the groups of the open land stand and what each holds. Pure rules: a jittered honeycomb over the Redspire
    /// Badlands, the Dune Sea and the Saltbrush Steppe, every spot tested against the blocked grid of the wilds (roads,
    /// sites, lots, spots), a list of places (sites, landmarks, breach spots, hidden places) and the boss arenas.
    /// </summary>
    public static class LookLand2Rules
    {
        /// <summary>The ten big parts, in the order of Land2Group.Big.</summary>
        public static readonly string[] Big =
        {
            "land2_geode", "land2_ribs", "land2_fins", "land2_tree", "land2_waystones",
            "land2_stair", "land2_basalt", "land2_spring", "land2_glasscrest", "land2_cairn"
        };

        /// <summary>The two grounds made for this kit (the clay plates of the wilds are used as well).</summary>
        public static readonly string[] Grounds = { "land2_gravel", "land2_splinter" };

        /// <summary>Metres between two groups. 125 keeps two groups within 160 m of any open point; 240 would give about 90 groups.</summary>
        public const float Spacing = 125f;
        /// <summary>How far a group may slide from its honeycomb point at first, and how often it may try again further out.</summary>
        public const float Jitter = 14f;
        public const int Tries = 7;
        /// <summary>The radius a group fills, the clear metres to a road edge and to the rim of any place.</summary>
        public const float Room = 11f, RoadClear = 14f, PlaceClear = 40f;
        /// <summary>The blocked grid of the wilds already holds every road with 7 m of verge: this much more keeps the rim of a group 14 m off the road.</summary>
        public const float GridClear = RoadClear + Room - 7f;
        /// <summary>Two groups closer than this are neighbours and never share a big part.</summary>
        public const float Neighbour = Spacing * 1.45f;
        /// <summary>From any open point two groups stand within this.</summary>
        public const float Near = 160f;
        /// <summary>Radius of the soft skin of other ground under a group.</summary>
        public const float PatchRadius = 12f;

        /// <summary>True in the three lands this kit fills.</summary>
        public static bool InLands(float x, float z)
        {
            if (!WildsLayout.InWilds(x, z)) return false;
            WildBiome b = WildsLayout.BiomeAt(x, z);
            return b == WildBiome.HoodooBadlands || b == WildBiome.DuneSea || b == WildBiome.ScrubSteppe;
        }

        /// <summary>True where a group may stand: in the three lands, off the blocked grid, 40 m from every place and outside every arena.</summary>
        public static bool Free(float x, float z, Func<float, float, float, bool> blocked, IList<WildsLayout.Reserved> places, IList<WildsLayout.Reserved> arenas)
        {
            if (!InLands(x, z)) return false;
            if (blocked != null && blocked(x, z, GridClear)) return false;
            if (Within(x, z, places, PlaceClear)) return false;
            return !Within(x, z, arenas, Room);
        }

        private static bool Within(float x, float z, IList<WildsLayout.Reserved> list, float extra)
        {
            if (list == null) return false;
            for (int i = 0; i < list.Count; i++)
            {
                float dx = list[i].Point.x - x, dz = list[i].Point.z - z, r = list[i].Radius + extra;
                if (dx * dx + dz * dz < r * r) return true;
            }
            return false;
        }

        /// <summary>Every group of the map, the same for the same seed.</summary>
        public static List<Land2Group> Plan(Func<float, float, float, bool> blocked, IList<WildsLayout.Reserved> places, IList<WildsLayout.Reserved> arenas, int seed)
        {
            List<Land2Group> groups = new List<Land2Group>();
            float row = Spacing * 0.8660254f, edge = WildsLayout.Outer;
            int rows = Mathf.CeilToInt(2f * edge / row), cols = Mathf.CeilToInt(2f * edge / Spacing);
            for (int r = 0; r <= rows; r++)
                for (int c = 0; c <= cols; c++)
                {
                    float bx = -edge + c * Spacing + ((r & 1) == 1 ? Spacing * 0.5f : 0f), bz = -edge + r * row;
                    for (int t = 0; t < Tries; t++)
                    {
                        float reach = Jitter + (Spacing * 0.36f - Jitter) * t / (Tries - 1f);
                        float x = bx + (WildsLayout.Hash01(c * 16 + t, r, seed) - 0.5f) * 2f * reach;
                        float z = bz + (WildsLayout.Hash01(c * 16 + t, r, seed + 7) - 0.5f) * 2f * reach;
                        if (!Free(x, z, blocked, places, arenas)) continue;
                        Land2Group g = new Land2Group { Index = groups.Count, X = x, Z = z, Land = WildsLayout.BiomeAt(x, z), Seed = seed * 31 + r * 977 + c * 131 };
                        g.Yaw = WildsLayout.Hash01(c, r, seed + 3) * 360f;
                        groups.Add(g);
                        break;
                    }
                }
            for (int i = 0; i < groups.Count; i++)
            {
                groups[i].Big = Choose(groups, i);
                groups[i].Ground = GroundOf(groups[i]);
            }
            return groups;
        }

        /// <summary>How well a big part suits a land (1 at home, 0.55 as a guest).</summary>
        public static float Suits(int big, WildBiome land)
        {
            switch (land)
            {
                case WildBiome.DuneSea: return big == 8 || big == 1 || big == 9 || big == 4 || big == 5 ? 1f : 0.55f;
                case WildBiome.HoodooBadlands: return big == 2 || big == 6 || big == 0 || big == 3 || big == 5 ? 1f : 0.55f;
                default: return big == 4 || big == 9 || big == 7 || big == 3 || big == 1 || big == 0 ? 1f : 0.55f;
            }
        }

        private static int Choose(List<Land2Group> groups, int at)
        {
            Land2Group g = groups[at];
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
                float score = Suits(k, g.Land) * (0.4f + WildsLayout.Hash01(g.Seed, k, 41)) + Mathf.Min(nearest, Neighbour * 2f) / Neighbour * 0.25f;
                if (nearest < Neighbour) score -= 100f - nearest / Neighbour;
                if (score > bestScore) { bestScore = score; best = k; }
            }
            return best;
        }

        private static Land2Ground GroundOf(Land2Group g)
        {
            if (g.Big == 8) return Land2Ground.Glass;
            if (g.Big == 7) return Land2Ground.Salt;
            float h = WildsLayout.Hash01(g.Seed, 5, 43);
            switch (g.Land)
            {
                case WildBiome.DuneSea: return h < 0.4f ? Land2Ground.Glass : h < 0.75f ? Land2Ground.Salt : Land2Ground.Gravel;
                case WildBiome.HoodooBadlands: return h < 0.45f ? Land2Ground.Clay : h < 0.8f ? Land2Ground.Gravel : Land2Ground.Glass;
                default: return h < 0.4f ? Land2Ground.Salt : h < 0.75f ? Land2Ground.Clay : Land2Ground.Gravel;
            }
        }

        /// <summary>The crystal family of a land (the kit colours stone and crystal by one style): dunes glass, badlands ember, steppe storm.</summary>
        public static string StyleOf(WildBiome land)
        {
            return land == WildBiome.DuneSea ? "glass" : land == WildBiome.HoodooBadlands ? "ember" : "storm";
        }

        /// <summary>The loose rock style of a land for the plain stones around a group.</summary>
        public static string RockOf(WildBiome land)
        {
            return land == WildBiome.HoodooBadlands ? "red" : "pale";
        }

        /// <summary>Everything a group holds: one big part, two to four middle ones, small stones, dry grass and its ground.</summary>
        public static void Pieces(Land2Group g, List<Land2Piece> into)
        {
            string style = StyleOf(g.Land), rock = RockOf(g.Land);
            float size = 0.92f + 0.3f * R(g, 1);
            into.Add(new Land2Piece { Part = Big[g.Big], Style = style, Yaw = g.Yaw, Sx = size, Sy = size, Sz = size, Sink = 0.05f, Role = 0 });
            int mids = 2 + Mathf.Min(2, (int)(R(g, 2) * 3f));
            float turn = R(g, 3) * 360f;
            for (int i = 0; i < mids; i++)
            {
                float a = (turn + i * 360f / mids + (R(g, 10 + i) - 0.5f) * 50f) * Mathf.Deg2Rad, d = 6.2f + 3.2f * R(g, 20 + i);
                Land2Piece p = new Land2Piece { X = Mathf.Cos(a) * d, Z = Mathf.Sin(a) * d, Yaw = R(g, 30 + i) * 360f, Role = 1 };
                if (i == 0)
                {
                    // A small brother of another big part, so a group never looks like one thing in a ring of plain rocks.
                    int other = (g.Big + 2 + (int)(R(g, 4) * 6f)) % Big.Length;
                    float s = other == 8 ? 0.34f : 0.4f + 0.14f * R(g, 5);
                    p.Part = Big[other]; p.Style = style; p.Sx = p.Sy = p.Sz = s; p.Sink = 0.03f;
                }
                else if (i == 1 && g.Land == WildBiome.HoodooBadlands)
                {
                    float w = 1.7f + 0.8f * R(g, 40);
                    p.Part = "hoodoo_" + (1 + (int)(R(g, 41) * 2.99f)); p.Style = rock; p.Sx = p.Sz = w; p.Sy = 3.4f + 2f * R(g, 42); p.Sink = 0.1f;
                }
                else
                {
                    float w = 1.6f + 1.3f * R(g, 40 + i);
                    p.Part = "rock_" + (1 + (int)(R(g, 50 + i) * 7.99f)); p.Style = rock; p.Sx = w; p.Sz = w * (0.75f + 0.4f * R(g, 60 + i)); p.Sy = w * (0.55f + 0.35f * R(g, 70 + i)); p.Sink = p.Sy * 0.14f;
                }
                into.Add(p);
            }
            int stones = 5 + (int)(R(g, 6) * 4f);
            for (int i = 0; i < stones; i++)
            {
                float a = R(g, 100 + i) * 6.2832f, d = 2.8f + (Room - 3.2f) * R(g, 120 + i), w = 0.3f + 0.55f * R(g, 140 + i);
                bool bed = i < 2;
                into.Add(new Land2Piece
                {
                    Part = bed ? "pebbles_" + (1 + i) : "rock_" + (1 + (int)(R(g, 160 + i) * 7.99f)), Style = rock, X = Mathf.Cos(a) * d, Z = Mathf.Sin(a) * d, Yaw = R(g, 180 + i) * 360f,
                    Sx = bed ? 2.6f : w, Sy = bed ? 1.6f : w * 0.7f, Sz = bed ? 2.6f : w * 0.9f, Sink = bed ? 0.01f : w * 0.12f, Role = 2
                });
            }
            int grass = 5 + (int)(R(g, 7) * 4f);
            for (int i = 0; i < grass; i++)
            {
                float a = R(g, 200 + i) * 6.2832f, d = 3.2f + (Room - 3.2f) * R(g, 220 + i), s = 0.8f + 0.6f * R(g, 240 + i);
                into.Add(new Land2Piece { Part = "tuft_" + (1 + (i & 1)), Style = rock, X = Mathf.Cos(a) * d, Z = Mathf.Sin(a) * d, Yaw = R(g, 260 + i) * 360f, Sx = s, Sy = s, Sz = s, Role = 3 });
            }
            for (int i = 0; i < 3; i++)
            {
                float a = (turn + 40f + i * 120f) * Mathf.Deg2Rad, d = i == 0 ? 0.5f : 5.2f + 1.5f * R(g, 300 + i), s;
                Land2Piece p = new Land2Piece { X = Mathf.Cos(a) * d, Z = Mathf.Sin(a) * d, Yaw = R(g, 310 + i) * 360f, Role = 4, Sink = -0.01f };
                switch (g.Ground)
                {
                    case Land2Ground.Gravel: s = i == 0 ? 1.7f : 0.9f + 0.3f * R(g, 320 + i); p.Part = Grounds[0]; p.Style = rock; break;
                    case Land2Ground.Glass: s = i == 0 ? 1.5f : 0.8f + 0.4f * R(g, 320 + i); p.Part = Grounds[1]; p.Style = style; break;
                    case Land2Ground.Salt: s = i == 0 ? 3.4f : 2.2f + 0.6f * R(g, 320 + i); p.Part = "wild_clay_" + (1 + (i & 1)); p.Style = "peak"; break;
                    default: s = i == 0 ? 3.2f : 2f + 0.6f * R(g, 320 + i); p.Part = "wild_clay_" + (1 + (i & 1)); p.Style = "pale"; break;
                }
                p.Sx = p.Sz = s; p.Sy = g.Ground == Land2Ground.Gravel || g.Ground == Land2Ground.Glass ? Mathf.Min(s, 1.2f) : 1f;
                into.Add(p);
            }
        }

        private static float R(Land2Group g, int n) { return WildsLayout.Hash01(g.Seed, n, 977); }

        /// <summary>The boxes of a big part that stop a player (none for the grounds).</summary>
        public static Land2Box[] Solids(int big)
        {
            switch (big)
            {
                case 0: return new[] { new Land2Box(-0.45f, 1.2f, 0.5f, 3f, 2.6f, 2.2f), new Land2Box(1.95f, 0.4f, -1f, 2.4f, 1.2f, 2.4f) };
                case 1: return new[] { new Land2Box(0.15f, 0.5f, -4.05f, 1.6f, 1.3f, 2.4f), new Land2Box(-2f, 1.2f, 0.3f, 0.6f, 2.4f, 6f), new Land2Box(2f, 1.2f, 0.3f, 0.6f, 2.4f, 6f) };
                case 2: return new[] { new Land2Box(0f, 3f, 0f, 4.4f, 6.2f, 0.9f), new Land2Box(1.9f, 2f, 1.7f, 3.2f, 4.4f, 0.8f), new Land2Box(-2.2f, 1.45f, -1.4f, 2.7f, 3.3f, 0.7f) };
                case 3: return new[] { new Land2Box(0.1f, 1.3f, 0f, 1.5f, 2.9f, 1.5f), new Land2Box(2.9f, 0.45f, 0.9f, 3f, 0.9f, 1.3f), new Land2Box(5.8f, 0.4f, 2.25f, 1.9f, 0.8f, 1.2f) };
                case 4: return new[] { new Land2Box(0.3f, 2.8f, 0.15f, 1.3f, 5.6f, 1.1f), new Land2Box(2f, 2.1f, 1.05f, 1.1f, 4.2f, 1f), new Land2Box(-1.6f, 1.6f, 1.25f, 1f, 3.2f, 1f) };
                case 5:
                {
                    // Eight steps a player can climb, the landing and the two piers.
                    Land2Box[] b = new Land2Box[11];
                    for (int i = 0; i < 8; i++) b[i] = new Land2Box(0f, 0.115f * (i + 1) - 0.25f, (i + 0.5f) * 0.45f, 2.7f, 0.23f * (i + 1) + 0.1f, 0.47f);
                    b[8] = new Land2Box(0f, 0.6f, 4.55f, 3.2f, 2.4f, 1.9f);
                    b[9] = new Land2Box(-1.05f, 3f, 4.5f, 0.85f, 2.3f, 0.85f);
                    b[10] = new Land2Box(1.05f, 3f, 4.5f, 0.85f, 2.3f, 0.85f);
                    return b;
                }
                case 6: return new[] { new Land2Box(0f, 1.1f, -0.7f, 6f, 2.2f, 2.2f), new Land2Box(0f, 2.5f, 1.2f, 5.4f, 5f, 2.4f) };
                case 7:
                {
                    Land2Box[] b = new Land2Box[9];
                    for (int i = 0; i < 8; i++) b[i] = new Land2Box(Mathf.Cos(i * 0.7854f) * 2.25f, 0.4f, Mathf.Sin(i * 0.7854f) * 2.25f, 1.3f, 1.5f, 1.3f);
                    b[8] = new Land2Box(0f, 0.4f, 0f, 0.9f, 0.8f, 0.9f);
                    return b;
                }
                case 8: return new[] { new Land2Box(0f, 0.9f, 0.5f, 5f, 1.8f, 2.2f), new Land2Box(-3f, 0.45f, 1.2f, 2.5f, 0.9f, 1.6f), new Land2Box(3f, 0.45f, 1.2f, 2.5f, 0.9f, 1.6f) };
                case 9: return new[] { new Land2Box(0f, 1.4f, 0f, 2.2f, 2.8f, 2f) };
                default: return new Land2Box[0];
            }
        }

        /// <summary>How many groups stand within a distance of a point.</summary>
        public static int Around(IList<Land2Group> groups, float x, float z, float within)
        {
            int n = 0;
            for (int i = 0; i < groups.Count; i++)
            {
                float dx = groups[i].X - x, dz = groups[i].Z - z;
                if (dx * dx + dz * dz <= within * within) n++;
            }
            return n;
        }
    }
}
