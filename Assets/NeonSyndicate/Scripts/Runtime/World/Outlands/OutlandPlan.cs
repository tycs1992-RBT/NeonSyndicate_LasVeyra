using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The five small places added to the Frostline.</summary>
    public enum FrostKind { Caravan, Cave, Tower, Spring, Wreck }

    /// <summary>One thing to do at a named place, with the free ground it uses.</summary>
    public sealed class OutlandSpot
    {
        public OutlandTask Task;
        public WildSite Site;
        /// <summary>Where it starts (on the ground) and which way it looks.</summary>
        public Vector3 At;
        public float Yaw;
        /// <summary>More free points on the ground: under the rings of a trail, over a buried song, where a pack was lost.</summary>
        public Vector3[] Points = new Vector3[0];
        /// <summary>The saved id: the id of the place.</summary>
        public string Id { get { return Site.Id; } }
    }

    /// <summary>A rest camp in the outer lands.</summary>
    public sealed class OutlandCampSpot
    {
        public string Id = "", Name = "";
        public Vector3 At;
        public float Yaw;
        /// <summary>A sleeping creature lies here instead of a person.</summary>
        public bool Sleeper;
        public string Who = "";
        /// <summary>What the person at the fire does.</summary>
        public LookJob Job = LookJob.Sit;
        public string[] Lines = new string[0];
    }

    /// <summary>A small place in the Frostline.</summary>
    public sealed class FrostSpot
    {
        public FrostKind Kind;
        public string Id = "", Name = "", About = "";
        public Vector3 At;
        public float Yaw, Radius;
        /// <summary>What lies there to be taken once (rarity of the gun, or -1).</summary>
        public int Money, Lumen, Count, Gun = -1;
        public string Material = "";
    }

    /// <summary>Everything the outer lands got: things to do, camps and the small Frostline places.</summary>
    public sealed class OutlandPlan
    {
        public readonly List<OutlandSpot> Spots = new List<OutlandSpot>();
        public readonly List<OutlandCampSpot> Camps = new List<OutlandCampSpot>();
        public readonly List<FrostSpot> Frost = new List<FrostSpot>();
    }

    /// <summary>
    /// Finds free ground for all of it from the finished plan of the wilds: nothing stands in a rock, a pond, a road, a
    /// fort, a quest point or in each other. The same world gives the same places. Engine-free (it runs on a worker
    /// thread) and tested offline.
    /// </summary>
    public static class OutlandPlanner
    {
        public const float CampRoom = 8f, CampSpacing = 300f, RoadGap = 32f, PlaceGap = 105f;

        /// <summary>Points of quests at the named places (offsets from the centre), kept free by the things to do.</summary>
        private static Vector2[] QuestPoints(WildSiteKind kind)
        {
            switch (kind)
            {
                case WildSiteKind.WindRelay: return new[] { new Vector2(14f, -25f), new Vector2(25f, 14f) };
                case WildSiteKind.SkyshipWreck: return new[] { new Vector2(38f, 0f), new Vector2(44f, 30f) };
                case WildSiteKind.Watchtower: return new[] { new Vector2(29f, 0f), new Vector2(25f, 0f) };
                case WildSiteKind.SunkenTemple: return new[] { new Vector2(48f, 0f), new Vector2(19f, 33f) };
                case WildSiteKind.GeyserFlats: return new[] { new Vector2(-2f, 28f), new Vector2(-2f, 30f) };
                case WildSiteKind.CrystalGrove: return new[] { new Vector2(-1f, -49f) };
                case WildSiteKind.FrozenWreck: return new[] { new Vector2(34f, 19f), new Vector2(34f, 15f) };
                case WildSiteKind.IceCave: return new[] { new Vector2(-38f, -1f), new Vector2(-38f, 3f) };
                case WildSiteKind.HotSpring: return new[] { new Vector2(-23f, 29f) };
                case WildSiteKind.RuinedVillage: return new[] { new Vector2(36f, 23f), new Vector2(-21f, 36f) };
                // The carved pavilion by the water.
                case WildSiteKind.Oasis: return new[] { new Vector2(34f, 0f), new Vector2(30f, 0f), new Vector2(38f, 0f) };
                default: return new Vector2[0];
            }
        }

        /// <summary>The free circle a kind needs around its start.</summary>
        public static float RoomOf(OutlandKind kind)
        {
            switch (kind)
            {
                case OutlandKind.Chimes: return 6.4f;
                case OutlandKind.Nest: return 6f;
                case OutlandKind.Waystone: return 7.5f;
                case OutlandKind.Traveller: return 5f;
                default: return 2.6f;
            }
        }

        // ------------------------------------------------------------------ the ground of the wilds, for quick questions

        /// <summary>The pieces of the wilds that stand in the way, sorted into squares.</summary>
        public sealed class Field
        {
            private const float Size = 24f;
            private readonly Dictionary<long, List<int>> _cells = new Dictionary<long, List<int>>();
            private readonly WildsPlan _plan;

            public Field(WildsPlan plan)
            {
                _plan = plan;
                for (int i = 0; i < plan.Pieces.Count; i++)
                {
                    WildPiece p = plan.Pieces[i];
                    if (!Stands(p)) continue;
                    float r = Foot(p);
                    int x0 = Mathf.FloorToInt((p.Position.x - r) / Size), x1 = Mathf.FloorToInt((p.Position.x + r) / Size);
                    int z0 = Mathf.FloorToInt((p.Position.z - r) / Size), z1 = Mathf.FloorToInt((p.Position.z + r) / Size);
                    for (int x = x0; x <= x1; x++)
                        for (int z = z0; z <= z1; z++)
                        {
                            long key = ((long)x << 32) ^ (uint)z;
                            List<int> l;
                            if (!_cells.TryGetValue(key, out l)) { l = new List<int>(); _cells.Add(key, l); }
                            l.Add(i);
                        }
                }
            }

            /// <summary>True for a piece nobody can stand in: rocks, ruins, water. Grass, pebbles and soft ground are free.</summary>
            public static bool Stands(WildPiece p)
            {
                switch (p.Kind)
                {
                    case WildPieceKind.Swell: case WildPieceKind.GroundPatch: case WildPieceKind.SaltPan: case WildPieceKind.Pebbles:
                    case WildPieceKind.GrassTuft: case WildPieceKind.Shrub: return false;
                    case WildPieceKind.Pond: case WildPieceKind.Geyser: case WildPieceKind.Reeds: case WildPieceKind.Campfire: return true;
                    default: return p.Solid || Mathf.Max(p.Size.x, p.Size.z) > 1.2f;
                }
            }

            public static float Foot(WildPiece p) { return Mathf.Max(p.Size.x, p.Size.z) * 0.55f + 0.2f; }

            /// <summary>How many standing pieces reach into a circle. With kept only those that stay (site scenery) count.</summary>
            public int Hits(float x, float z, float r, bool kept)
            {
                int n = 0;
                int x0 = Mathf.FloorToInt((x - r) / Size), x1 = Mathf.FloorToInt((x + r) / Size), z0 = Mathf.FloorToInt((z - r) / Size), z1 = Mathf.FloorToInt((z + r) / Size);
                for (int cx = x0; cx <= x1; cx++)
                    for (int cz = z0; cz <= z1; cz++)
                    {
                        List<int> l;
                        if (!_cells.TryGetValue(((long)cx << 32) ^ (uint)cz, out l)) continue;
                        for (int i = 0; i < l.Count; i++)
                        {
                            WildPiece p = _plan.Pieces[l[i]];
                            if (kept && LiveWildRulesL1.Clearable(p)) continue;
                            float dx = p.Position.x - x, dz = p.Position.z - z, reach = r + Foot(p);
                            if (dx * dx + dz * dz < reach * reach) n++;
                        }
                    }
                return n;
            }

            /// <summary>True when the ground is level across a circle.</summary>
            public bool Flat(float x, float z, float r)
            {
                float h = WildsLayout.SurfaceAt(_plan, x, z);
                for (int i = 0; i < 6; i++)
                {
                    float a = i * Mathf.PI / 3f;
                    if (Mathf.Abs(WildsLayout.SurfaceAt(_plan, x + Mathf.Cos(a) * r, z + Mathf.Sin(a) * r) - h) > 0.14f) return false;
                }
                return true;
            }
        }

        // ------------------------------------------------------------------ the plan

        /// <summary>Plans everything. Keep lists the places that must stay free (forts, courts, territories, chests, arenas).</summary>
        public static OutlandPlan Plan(CityLayout layout, WildsPlan wilds, IList<WildsLayout.Reserved> keep)
        {
            OutlandPlan plan = new OutlandPlan();
            if (layout == null || wilds == null) return plan;
            Field field = new Field(wilds);
            WildsLayout.Grid grid = WildsLayout.Obstacles(layout, keep);
            List<Vector4> taken = new List<Vector4>();
            foreach (FrostSpot f in FrostWants())
            {
                Vector3 at;
                if (!Choose(layout, wilds, field, grid, keep, taken, f.At, 260f, f.Radius, true, PlaceGap, 26f, out at)) continue;
                f.At = at;
                f.Yaw = MathUtil.YawOf(new Vector3(-420f, 0f, 1000f) - at);
                taken.Add(new Vector4(at.x, at.z, f.Radius, PlaceGap));
                plan.Frost.Add(f);
            }
            foreach (OutlandCampSpot c in CampWants())
            {
                Vector3 at;
                bool frost = CityLayout.IsFrostline(c.At.x, c.At.z);
                if (!Choose(layout, wilds, field, grid, keep, taken, c.At, 280f, CampRoom, frost, PlaceGap, RoadGap, out at)) continue;
                c.At = at;
                c.Yaw = MathUtil.Hash01(Mathf.RoundToInt(at.x), Mathf.RoundToInt(at.z)) * 360f;
                taken.Add(new Vector4(at.x, at.z, CampRoom, PlaceGap));
                plan.Camps.Add(c);
            }
            Dictionary<WildSiteKind, int> nth = new Dictionary<WildSiteKind, int>();
            foreach (WildSite site in wilds.Sites)
            {
                int n;
                nth.TryGetValue(site.Kind, out n);
                nth[site.Kind] = n + 1;
                OutlandTask task = OutlandRules.For(site.Kind, n);
                if (task == null) continue;
                OutlandSpot spot = Place(site, task, field, grid);
                if (spot != null) plan.Spots.Add(spot);
            }
            return plan;
        }

        private static Vector3 Dir(float degrees)
        {
            float a = degrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
        }

        private static bool Inside(Vector3 p, float room) { return Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z)) + room < WildsLayout.Outer; }

        private static OutlandSpot Place(WildSite site, OutlandTask task, Field field, WildsLayout.Grid grid)
        {
            float room = RoomOf(task.Kind);
            Vector2[] quest = QuestPoints(site.Kind);
            float turn = MathUtil.Hash01(site.Seed, task.Seed) * 360f;
            float from = task.Kind == OutlandKind.Waystone || task.Kind == OutlandKind.Chimes ? 4f : 9f;
            Vector3 at = Vector3.zero;
            bool found = false;
            for (float d = from; d <= site.Radius + 26f && !found; d += 2.5f)
            {
                int n = Mathf.Max(6, Mathf.RoundToInt(2f * Mathf.PI * d / 4f));
                for (int i = 0; i < n && !found; i++)
                {
                    Vector3 p = site.Center + Dir(turn + 360f * i / n) * d;
                    p.y = 0f;
                    if (!Inside(p, room) || NearQuest(site, quest, p, room + 5f) || field.Hits(p.x, p.z, room, false) > 0 || !field.Flat(p.x, p.z, room)) continue;
                    if (d > site.Radius && grid.Blocked(p.x, p.z, room)) continue;
                    at = p;
                    found = true;
                }
            }
            if (!found) return null;
            OutlandSpot s = new OutlandSpot { Task = task, Site = site, At = at, Yaw = MathUtil.YawOf(site.Center - at) };
            switch (task.Kind)
            {
                case OutlandKind.SkyTrail: s.Points = Trail(site, at, field); break;
                case OutlandKind.Singer: s.Points = Scatter(site, at, quest, field, grid, 10, 17f, 50f, 13f, 2f); break;
                case OutlandKind.Traveller: s.Points = Scatter(site, at, quest, field, grid, 4, 58f, 95f, 20f, 2.4f); break;
            }
            if (task.Kind == OutlandKind.Singer && s.Points.Length < OutlandRules.Songs + 1) return null;
            if (task.Kind == OutlandKind.Traveller && s.Points.Length == 0) return null;
            return s;
        }

        private static bool NearQuest(WildSite site, Vector2[] quest, Vector3 p, float gap)
        {
            for (int i = 0; i < quest.Length; i++)
            {
                float dx = p.x - site.Center.x - quest[i].x, dz = p.z - site.Center.z - quest[i].y;
                if (dx * dx + dz * dz < gap * gap) return true;
            }
            return false;
        }

        /// <summary>The ground under the rings: once around the place, each on free ground, starting a few steps from the start.</summary>
        private static Vector3[] Trail(WildSite site, Vector3 at, Field field)
        {
            Vector3[] rings = new Vector3[OutlandRules.TrailRings];
            float start = MathUtil.YawOf(at - site.Center), side = (site.Seed & 1) == 0 ? 1f : -1f;
            for (int i = 0; i < rings.Length; i++)
            {
                float a = start + side * (16f + i * (330f / rings.Length));
                float wish = site.Radius + 9f + 13f * MathUtil.Hash01(site.Seed + i * 7, 31);
                Vector3 best = site.Center + Dir(a) * wish;
                for (int k = 0; k < 24; k++)
                {
                    // Nearest free ground along the way out and a little to both sides.
                    float d = wish + (k / 3) * 2.5f * ((k & 1) == 0 ? 1f : -0.6f), b = a + (k % 3 - 1) * 5f;
                    Vector3 p = site.Center + Dir(b) * Mathf.Max(site.Radius * 0.7f, d);
                    if (!Inside(p, 4f) || field.Hits(p.x, p.z, 2.6f, false) > 0) continue;
                    best = p;
                    break;
                }
                best.x = Mathf.Clamp(best.x, -WildsLayout.Outer, WildsLayout.Outer);
                best.z = Mathf.Clamp(best.z, -WildsLayout.Outer, WildsLayout.Outer);
                rings[i] = best;
            }
            return rings;
        }

        private static Vector3[] Scatter(WildSite site, Vector3 at, Vector2[] quest, Field field, WildsLayout.Grid grid, int most, float near, float far, float apart, float room)
        {
            List<Vector3> list = new List<Vector3>();
            float turn = MathUtil.Hash01(site.Seed, 401) * 360f;
            for (int i = 0; i < 400 && list.Count < most; i++)
            {
                // The golden angle spreads the points all around.
                Vector3 p = at + Dir(turn + i * 137.508f) * Mathf.Lerp(near, far, MathUtil.Hash01(site.Seed + i, 7));
                p.y = 0f;
                if (!Inside(p, room) || NearQuest(site, quest, p, 5f) || field.Hits(p.x, p.z, room, false) > 0 || !field.Flat(p.x, p.z, room)) continue;
                if (MathUtil.FlatDistance(p, site.Center) > site.Radius && grid.Blocked(p.x, p.z, room)) continue;
                bool free = true;
                for (int k = 0; k < list.Count && free; k++) free = MathUtil.FlatDistance(list[k], p) >= apart;
                if (free) list.Add(p);
            }
            return list.ToArray();
        }

        /// <summary>The best free ground near a wished point: level, clear of roads, places, forts and the others; the fewer loose rocks the better.</summary>
        private static bool Choose(CityLayout layout, WildsPlan wilds, Field field, WildsLayout.Grid grid, IList<WildsLayout.Reserved> keep, List<Vector4> taken, Vector3 wish, float reach, float room, bool frost, float apart, float road, out Vector3 at)
        {
            at = wish;
            float best = float.MaxValue;
            const float step = 9f;
            int n = Mathf.CeilToInt(reach / step);
            for (int ix = -n; ix <= n; ix++)
                for (int iz = -n; iz <= n; iz++)
                {
                    float x = wish.x + ix * step, z = wish.z + iz * step, off = Mathf.Sqrt(ix * ix + iz * iz) * step;
                    if (off > reach || off * 0.05f >= best) continue;
                    Vector3 p = new Vector3(x, 0f, z);
                    if (!WildsLayout.InWilds(x, z) || !Inside(p, room + 12f) || (frost && CityLayout.FrostDepth(x, z) < room + 24f) || (!frost && CityLayout.FrostDepth(x, z) > -room)) continue;
                    if (grid.Blocked(x, z, room + 1f) || field.Hits(x, z, room, true) > 0) continue;
                    bool free = true;
                    for (int i = 0; i < taken.Count && free; i++)
                    {
                        float dx = taken[i].x - x, dz = taken[i].y - z, gap = Mathf.Max(apart, taken[i].w) + room;
                        free = dx * dx + dz * dz >= gap * gap;
                    }
                    for (int i = 0; i < wilds.Sites.Count && free; i++) free = MathUtil.FlatDistance(wilds.Sites[i].Center, p) >= wilds.Sites[i].Radius + room + 34f;
                    if (keep != null) for (int i = 0; i < keep.Count && free; i++) free = MathUtil.FlatDistance(keep[i].Point, p) >= keep[i].Radius + room;
                    if (!free) continue;
                    float score = off * 0.05f + field.Hits(x, z, room, false) * 3f;
                    if (score >= best || !field.Flat(x, z, room) || RoadDistance(layout, p) < road + room) continue;
                    best = score;
                    at = p;
                }
            return best < float.MaxValue;
        }

        /// <summary>Metres from a point to the edge of the nearest road.</summary>
        public static float RoadDistance(CityLayout layout, Vector3 p)
        {
            float best = float.MaxValue;
            for (int i = 0; i < layout.Edges.Count; i++)
            {
                RoadEdge e = layout.Edges[i];
                Vector3 a = layout.Nodes[e.A].Pos, b = layout.Nodes[e.B].Pos;
                float t;
                best = Mathf.Min(best, MathUtil.FlatDistance(p, MathUtil.ClosestPointOnSegment(MathUtil.Flat(a), MathUtil.Flat(b), MathUtil.Flat(p), out t)) - e.Width * 0.5f);
            }
            return best;
        }

        // ------------------------------------------------------------------ what is wished for, and roughly where

        private static FrostSpot[] FrostWants()
        {
            return new[]
            {
                new FrostSpot { Kind = FrostKind.Caravan, Id = "frost-caravan", Name = "The Frozen Caravan", Radius = 11f, At = new Vector3(-60f, 0f, 1430f), About = "Three wagons that never reached the pass. One lantern still burns.", Money = 1100, Lumen = 80, Material = "shard_chunk", Count = 6 },
                new FrostSpot { Kind = FrostKind.Cave, Id = "frost-cave", Name = "The Lantern Cave", Radius = 13f, At = new Vector3(-1310f, 0f, 1380f), About = "A cave in the ice with warm light inside.", Money = 700, Lumen = 120, Material = "frost_essence", Count = 4 },
                new FrostSpot { Kind = FrostKind.Tower, Id = "frost-tower", Name = "The Rimewatch", Radius = 8f, At = new Vector3(-430f, 0f, 1370f), About = "An old watch tower. Climb it for the view and the chest.", Money = 600, Lumen = 100, Gun = (int)Rarity.Rare },
                new FrostSpot { Kind = FrostKind.Spring, Id = "frost-spring", Name = "The Warm Well", Radius = 10f, At = new Vector3(-930f, 0f, 1470f), About = "A small hot spring. Its water warms and heals." },
                new FrostSpot { Kind = FrostKind.Wreck, Id = "frost-wreck", Name = "The Fallen Courier", Radius = 12f, At = new Vector3(-1420f, 0f, 1130f), About = "A freight skiff that came down in the snow. Its hold is still shut.", Money = 900, Lumen = 80, Material = "glacier_shard", Count = 4 },
            };
        }

        private static OutlandCampSpot[] CampWants()
        {
            return new[]
            {
                new OutlandCampSpot { Id = "camp-ashlight", Name = "Ashlight Camp", At = new Vector3(-1300f, 0f, 640f), Who = "Ansa the Walker", Lines = new[] {
                    "Sit down, the fire is for everybody. Out here nobody asks for your name.",
                    "The red towers sing at night. Do not look for the singer alone.",
                    "Sleep here and I will keep watch. The jackals know me." } },
                new OutlandCampSpot { Id = "camp-dunelee", Name = "Dunelee Camp", At = new Vector3(-640f, 0f, -1450f), Sleeper = true },
                new OutlandCampSpot { Id = "camp-glasslee", Name = "Glasslee Camp", At = new Vector3(1460f, 0f, -60f), Who = "Doro Quill", Lines = new[] {
                    "Every crystal out here has a note. I write them all down.",
                    "Stones with four empty sockets want power, not hands. Try the colour they glow in.",
                    "The city looks small from here. I like it better that way." } },
                new OutlandCampSpot { Id = "camp-saltbrush", Name = "Saltbrush Camp", At = new Vector3(800f, 0f, 1460f), Who = "Hale Morrow", Job = LookJob.Cook, Lines = new[] {
                    "Stew is hot. The road north is not, so eat first.",
                    "Emberfall was a good village once. Something moved into the ovens.",
                    "The old relay still turns. Light runs around it on some evenings." } },
                new OutlandCampSpot { Id = "camp-pinehollow", Name = "Pinehollow Camp", At = new Vector3(-420f, 0f, 1490f), Sleeper = true },
                new OutlandCampSpot { Id = "camp-lakewatch", Name = "Lakewatch Camp", At = new Vector3(-1120f, 0f, 1440f), Who = "Ivo of the Wardens", Job = LookJob.Warm, Lines = new[] {
                    "The lake is thick enough to walk on. The hollow behind it is not a place for a walk.",
                    "Follow the warm light if a storm catches you. There is a cave with a lantern.",
                    "Paleclaw took two of our sleds this winter. Somebody should pay her a visit." } },
            };
        }
    }
}
