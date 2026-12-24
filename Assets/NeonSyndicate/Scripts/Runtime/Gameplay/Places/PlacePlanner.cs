using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The ground one place needs in its own frame (metres: x to the right, z in from the gate sill) and the reach of its
    /// storm: along the axis from StormFrom to StormTo, this far below and above the gate.
    /// </summary>
    public struct PlaceRoom
    {
        public float X0, X1, Z0, Z1, StormFrom, StormTo, Below, Above;
        public PlaceRoom(float x0, float x1, float z0, float z1, float from, float to, float below, float above)
        {
            X0 = x0; X1 = x1; Z0 = z0; Z1 = z1; StormFrom = from; StormTo = to; Below = below; Above = above;
        }

        /// <summary>The middle of the ground in the place's own frame.</summary>
        public Vector3 Middle { get { return new Vector3((X0 + X1) * 0.5f, 0f, (Z0 + Z1) * 0.5f); } }
    }

    /// <summary>Where the six places stand, and why a wished spot was refused.</summary>
    public sealed class PlacePlan
    {
        /// <summary>One entry for each PlaceId. A place without any free ground is null.</summary>
        public readonly PlaceSite[] Sites = new PlaceSite[PlacePlanner.Count];
        /// <summary>One line for each place: what was wrong with the wished spot, or how good it is.</summary>
        public readonly string[] Notes = new string[PlacePlanner.Count];
        /// <summary>How much the land under a place rises and falls, in metres.</summary>
        public readonly float[] Rough = new float[PlacePlanner.Count];

        public int Found
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Sites.Length; i++) if (Sites[i] != null) n++;
                return n;
            }
        }
    }

    /// <summary>
    /// Finds free ground for the six hidden places from the finished plan of the wilds, without moving anything that exists:
    /// named places, territories, forts, keeps, chests, roads and lots all stay where they are. Pure and seeded by the plan,
    /// so the same world always gives the same six spots. Carve takes only open scatter away from under a place. Tested
    /// offline on the real map (PlaceTests).
    /// </summary>
    public static partial class PlacePlanner
    {
        public const int Count = 6;
        /// <summary>The shard storm reaches this far round the axis of a place.</summary>
        public const float StormRadius = 75f;
        /// <summary>The floor of a place lies this much above the highest ground under it.</summary>
        public const float Lip = 0.6f;
        /// <summary>Gate and middle of a place stay this far from every named wild place and every keep; places from each other.</summary>
        public const float WildClear = 150f, KeepClear = 150f, Between = 420f;
        /// <summary>The ground of a place stays this far from the middle of a keep or fort (half a keep and its ring road).</summary>
        public const float KeepEdge = 85f;
        /// <summary>Free ground between a place and the rock foot of a giant crystal landmark (it may stand a little off its wish).</summary>
        public const float LandmarkEdge = 60f;
        /// <summary>The search ends this far from the wished spot. Steps between two tried spots, and turns tried on each.</summary>
        public const float SearchFar = 700f, SearchStep = 20f;
        public const int Turns = 24;
        /// <summary>The Hanging Choir hangs this high over the canal and may slide between these two.</summary>
        public const float ChoirHeight = 95f, ChoirFrom = -300f, ChoirTo = 200f;
        /// <summary>A kind no shape is built for: a carved piece keeps its place in the list and draws nothing.</summary>
        public const WildPieceKind Nothing = (WildPieceKind)255;

        public static readonly string[] Names = { "Cinderthroat Kiln", "The Hanging Choir", "The Tidegrave", "Stormcage Spire", "Rimehollow", "The Veilwell" };
        public static readonly string[] Files = { "kiln", "choir", "tide", "cage", "rime", "well" };
        public static readonly string[] Lands = { "Redspire Badlands", "Las Veyra", "Whispering Dune Sea", "Glasslight Barrens", "Rimewood", "Saltbrush Steppe" };
        /// <summary>The family of a place. The Veilwell belongs to all four; Void leads there.</summary>
        public static readonly WarFamily[] Families = { WarFamily.Ember, WarFamily.Glass, WarFamily.Void, WarFamily.Storm, WarFamily.Ember, WarFamily.Void };
        private static readonly WildBiome[] Biomes = { WildBiome.HoodooBadlands, WildBiome.ScrubSteppe, WildBiome.DuneSea, WildBiome.CrystalBarrens, WildBiome.FrostTaiga, WildBiome.ScrubSteppe };

        /// <summary>The ground of each place. The Kiln with its two ramps, the Choir and the Tidegrave are measured, the later ones have the length of the Kiln.</summary>
        public static readonly PlaceRoom[] Rooms =
        {
            new PlaceRoom(-30f, 46f, -40f, 124f, 0f, 113f, 30f, 150f),
            new PlaceRoom(-24f, 24f, -62f, 92f, -42f, 73f, 130f, 110f),
            new PlaceRoom(-36f, 36f, -33f, 155f, 0f, 146f, 40f, 130f),
            new PlaceRoom(-38f, 38f, -36f, 112f, 0f, 80f, 30f, 170f),
            new PlaceRoom(-38f, 38f, -36f, 126f, 0f, 112f, 40f, 140f),
            new PlaceRoom(-38f, 38f, -36f, 112f, 0f, 80f, 40f, 150f)
        };

        /// <summary>
        /// Wished gate spots (x, z) and yaws. They are the best free ground of the default city near the spots of the design
        /// (which lie on territories, forts, roads and landmarks), so the search ends at once there; PlaceTests prints it.
        /// </summary>
        public static readonly Vector3[] Wishes =
        {
            new Vector3(-1170f, -38f, 285f), new Vector3(-150f, -560f, 90f), new Vector3(-770f, -1330f, 180f),
            new Vector3(1141f, 284f, 90f), new Vector3(-1041f, 1072f, 75f), new Vector3(802f, 1224f, 75f)
        };

        /// <summary>
        /// The eight keeps of the default city (their search runs after this one and needs the built world, so its result is
        /// kept here; PlaceTests compares it with the keep search).
        /// </summary>
        public static readonly Vector3[] Keeps =
        {
            new Vector3(-908f, 0f, -1108f), new Vector3(-1072f, 0f, 480f), new Vector3(1116f, 0f, -452f), new Vector3(176f, 0f, 1088f),
            new Vector3(448f, 0f, -1088f), new Vector3(1088f, 0f, 704f), new Vector3(1120f, 0f, -64f), new Vector3(-64f, 0f, -1120f)
        };

        // ------------------------------------------------------------------ under the sand

        /// <summary>
        /// True for the place that lies under the ground: the Tidegrave brings its own land with a pit in it, so the desert must
        /// be flat there and leave an opening. Its yaw is a multiple of 90 degrees, which makes the opening a plain rectangle.
        /// </summary>
        public static bool Sinks(PlaceId id) { return id == PlaceId.Tide; }

        /// <summary>The land it brings, in its own frame, a hand's breadth smaller than its stone.</summary>
        private const float LandHalf = 34.9f, LandFrom = -11.9f, LandTo = 152.9f;

        /// <summary>
        /// The opening of the desert over the Tidegrave. The ground is laid long before the wilds are planned, so this place has
        /// one fixed spot, the wished one.
        /// </summary>
        public static RectF Opening()
        {
            Vector3 w = Wishes[(int)PlaceId.Tide], origin = new Vector3(w.x, 0f, w.y);
            Vector3 a = ToWorld(origin, w.z, new Vector3(-LandHalf, 0f, LandFrom)), b = ToWorld(origin, w.z, new Vector3(LandHalf, 0f, LandTo));
            return new RectF(a.x, a.z, b.x, b.z);
        }

        /// <summary>
        /// Takes the gentle rises that reach over the ground of the Tidegrave out of the wilds, so the one spot this place can
        /// stand on is always flat. What stood on them comes down with the land. Returns how many rises went.
        /// </summary>
        public static int Level(WildsPlan wilds)
        {
            if (wilds == null || wilds.Swells.Count == 0) return 0;
            Vector3 w = Wishes[(int)PlaceId.Tide], origin = new Vector3(w.x, 0f, w.y);
            PlaceRoom room = Rooms[(int)PlaceId.Tide];
            Vector3 a = ToWorld(origin, w.z, new Vector3(room.X0, 0f, room.Z0)), b = ToWorld(origin, w.z, new Vector3(room.X1, 0f, room.Z1));
            RectF open = Opening();
            float x0 = Mathf.Min(open.X0, Mathf.Min(a.x, b.x)), x1 = Mathf.Max(open.X1, Mathf.Max(a.x, b.x));
            float z0 = Mathf.Min(open.Z0, Mathf.Min(a.z, b.z)), z1 = Mathf.Max(open.Z1, Mathf.Max(a.z, b.z));
            List<WildPiece> gone = new List<WildPiece>();
            foreach (WildPiece s in wilds.Swells)
            {
                float dx = Mathf.Max(0f, Mathf.Max(x0 - s.Position.x, s.Position.x - x1)), dz = Mathf.Max(0f, Mathf.Max(z0 - s.Position.z, s.Position.z - z1));
                if (dx * dx + dz * dz < Foot(s) * Foot(s)) gone.Add(s);
            }
            if (gone.Count == 0) return 0;
            List<int> stood = new List<int>();
            List<float> high = new List<float>();
            for (int i = 0; i < wilds.Pieces.Count; i++)
            {
                WildPiece p = wilds.Pieces[i];
                if (p.Site >= 0 || p.Kind == WildPieceKind.Swell || p.Kind == WildPieceKind.GroundPatch) continue;
                bool on = false;
                foreach (WildPiece s in gone) on |= MathUtil.FlatDistance(s.Position, p.Position) < Foot(s);
                if (!on) continue;
                stood.Add(i);
                high.Add(WildsLayout.SurfaceAt(wilds, p.Position.x, p.Position.z));
            }
            wilds.Swells.RemoveAll(s => Among(gone, s));
            for (int i = 0; i < stood.Count; i++)
            {
                WildPiece p = wilds.Pieces[stood[i]];
                p.Position.y -= high[i] - WildsLayout.SurfaceAt(wilds, p.Position.x, p.Position.z);
                wilds.Pieces[stood[i]] = p;
            }
            wilds.Pieces.RemoveAll(p => p.Kind == WildPieceKind.Swell && Among(gone, p));
            return gone.Count;
        }

        /// <summary>How far a rise of the land reaches from its middle, with a little room.</summary>
        private static float Foot(WildPiece s) { return Mathf.Max(s.Size.x, s.Size.z) * 0.5f + 2f; }

        private static bool Among(List<WildPiece> list, WildPiece p)
        {
            foreach (WildPiece s in list) if (s.Seed == p.Seed && MathUtil.FlatDistance(s.Position, p.Position) < 0.01f) return true;
            return false;
        }

        /// <summary>True when the city leaves the ground of the Tidegrave free. Its spot was chosen for the default city.</summary>
        public static bool SunkFits(CityLayout city)
        {
            if (city == null) return false;
            WildsLayout.Grid taken = WildsLayout.Obstacles(city, null);
            RectF r = Opening();
            for (float x = r.X0; x <= r.X1; x += 5f)
                for (float z = r.Z0; z <= r.Z1; z += 5f)
                    if (taken.Blocked(x, z, 0f)) return false;
            return true;
        }

        // ------------------------------------------------------------------ frames

        /// <summary>A point of a place's own frame in the world (the same turn as Unity's, yaw in degrees).</summary>
        public static Vector3 ToWorld(Vector3 origin, float yaw, Vector3 local)
        {
            float c = Mathf.Cos(yaw * Mathf.Deg2Rad), s = Mathf.Sin(yaw * Mathf.Deg2Rad);
            return new Vector3(origin.x + local.x * c + local.z * s, origin.y + local.y, origin.z - local.x * s + local.z * c);
        }

        /// <summary>A point of the world in a place's own frame.</summary>
        public static Vector3 ToLocal(Vector3 origin, float yaw, Vector3 world)
        {
            float c = Mathf.Cos(yaw * Mathf.Deg2Rad), s = Mathf.Sin(yaw * Mathf.Deg2Rad), x = world.x - origin.x, z = world.z - origin.z;
            return new Vector3(x * c - z * s, world.y - origin.y, x * s + z * c);
        }

        /// <summary>The flat distance from a point to the ground of a place (0 inside it).</summary>
        public static float Outside(PlaceSite s, Vector3 p)
        {
            if (s == null) return float.MaxValue;
            PlaceRoom r = Rooms[(int)s.Id];
            Vector3 l = ToLocal(s.Origin, s.Yaw, p);
            float x = Mathf.Max(0f, Mathf.Max(r.X0 - l.x, l.x - r.X1)), z = Mathf.Max(0f, Mathf.Max(r.Z0 - l.z, l.z - r.Z1));
            return Mathf.Sqrt(x * x + z * z);
        }

        /// <summary>
        /// 1 in the middle of the storm of a place, 0 at its edge and outside. The storm is a long dome round the axis of the
        /// place, so that nobody flies in from the back either.
        /// </summary>
        public static float Storm(PlaceSite s, Vector3 p)
        {
            Vector3 way;
            float d = FromAxis(s, p, out way);
            return d >= StormRadius ? 0f : 1f - d / StormRadius;
        }

        /// <summary>
        /// How far a point is from the axis of a place, and the flat way out of its storm from there. Far more than the storm's
        /// reach when the point is far away, too high or too low.
        /// </summary>
        public static float FromAxis(PlaceSite s, Vector3 p, out Vector3 way)
        {
            way = Vector3.zero;
            if (s == null) return float.MaxValue;
            PlaceRoom r = Rooms[(int)s.Id];
            float far = StormRadius + Mathf.Max(Mathf.Abs(r.StormFrom), Mathf.Abs(r.StormTo)), dx = p.x - s.Origin.x, dy = p.y - s.Origin.y, dz = p.z - s.Origin.z;
            if (dx > far || dx < -far || dz > far || dz < -far || dy < -r.Below || dy > r.Above) return float.MaxValue;
            float c = Mathf.Cos(s.Yaw * Mathf.Deg2Rad), n = Mathf.Sin(s.Yaw * Mathf.Deg2Rad), x = dx * c - dz * n, z = dx * n + dz * c;
            z -= Mathf.Clamp(z, r.StormFrom, r.StormTo);
            float d = Mathf.Sqrt(x * x + z * z);
            if (d < 0.01f) { x = 1f; z = 0f; }
            else { x /= d; z /= d; }
            way = new Vector3(x * c + z * n, 0f, z * c - x * n);
            return d;
        }

        /// <summary>
        /// A point on the ring the shards of a storm turn on, in the frame of the place: a long loop round its axis. Along runs
        /// from 0 to StormLoop, the height is left at 0.
        /// </summary>
        public static Vector3 OnStormRing(PlaceRoom r, float radius, float along)
        {
            float l = r.StormTo - r.StormFrom, arc = Mathf.PI * radius, u = Mathf.Repeat(along, 2f * (l + arc));
            if (u < l) return new Vector3(radius, 0f, r.StormFrom + u);
            u -= l;
            if (u < arc) return new Vector3(radius * Mathf.Cos(u / radius), 0f, r.StormTo + radius * Mathf.Sin(u / radius));
            u -= arc;
            if (u < l) return new Vector3(-radius, 0f, r.StormTo - u);
            u -= l;
            return new Vector3(-radius * Mathf.Cos(u / radius), 0f, r.StormFrom - radius * Mathf.Sin(u / radius));
        }

        /// <summary>The length of that ring.</summary>
        public static float StormLoop(PlaceRoom r, float radius) { return 2f * (r.StormTo - r.StormFrom + Mathf.PI * radius); }

        // ------------------------------------------------------------------ the search

        /// <summary>What the search asks again and again.</summary>
        private sealed class Ground
        {
            public CityLayout City;
            public WildsLayout.Grid Taken;
            public WildsPlan Wilds;
            public readonly List<Vector3> Keeps = new List<Vector3>();
            public readonly List<PlaceSite> Placed = new List<PlaceSite>();
        }

        /// <summary>A direction in degrees from 0 to under 360. Repeat alone gives 360 itself for a hair under zero.</summary>
        public static float Turn(float yaw)
        {
            float t = Mathf.Repeat(yaw, 360f);
            return t < 360f ? t : 0f;
        }

        /// <summary>
        /// All six spots. Reserved is the same list the wilds were planned round (forts, courts, territories, chests).
        /// </summary>
        public static PlacePlan Plan(CityLayout city, WildsPlan wilds, IList<WildsLayout.Reserved> reserved)
        {
            PlacePlan plan = new PlacePlan();
            if (city == null || wilds == null) return plan;
            Ground g = new Ground { City = city, Taken = WildsLayout.Obstacles(city, reserved), Wilds = wilds };
            g.Keeps.AddRange(Keeps);
            if (reserved != null) foreach (WildsLayout.Reserved r in reserved) if (r.Radius >= 110f) g.Keeps.Add(r.Point);
            for (int i = 0; i < Count; i++)
            {
                PlaceId id = (PlaceId)i;
                float rough = 0f;
                string note;
                PlaceSite s = id == PlaceId.Choir ? OverCanal(city, out note) : OnLand(g, id, out note, out rough);
                plan.Sites[i] = s;
                plan.Notes[i] = note;
                plan.Rough[i] = rough;
                if (s != null) g.Placed.Add(s);
            }
            return plan;
        }

        private static PlaceSite Site(PlaceId id, Vector3 origin, float yaw)
        {
            return new PlaceSite { Id = id, Name = Names[(int)id], Family = Families[(int)id], Origin = origin, Yaw = Turn(yaw) };
        }

        /// <summary>
        /// The best free spot near the wish: rings of tried spots grow outwards, every one with all turns, and the search ends
        /// as soon as a farther ring cannot win any more.
        /// </summary>
        private static PlaceSite OnLand(Ground g, PlaceId id, out string note, out float rough)
        {
            Vector3 wish = Wishes[(int)id], best = Vector3.zero;
            float score = float.MaxValue, turn = 0f;
            rough = 0f;
            string refused = Refuse(g, id, wish.x, wish.y, wish.z);
            if (refused == null)
            {
                float low, high;
                Heights(g, id, wish.x, wish.y, wish.z, out low, out high);
                rough = high - low;
                bool sinks = Sinks(id);
                if (!sinks || high < 0.05f)
                {
                    note = "the wished spot";
                    return Site(id, new Vector3(wish.x, sinks ? 0f : high + Lip, wish.y), wish.z);
                }
                refused = "a dune of " + high.ToString("0.0") + " m";
            }
            if (Sinks(id))
            {
                // Its opening is cut before anything else is known: it stands there or nowhere.
                note = "no flat ground at its one spot (" + refused + ")";
                return null;
            }
            for (int ring = 0; ring * SearchStep <= SearchFar && ring * SearchStep < score; ring++)
            {
                int spots = ring == 0 ? 1 : ring * 6;
                for (int n = 0; n < spots; n++)
                {
                    float a = n * 2f * Mathf.PI / spots, x = wish.x + Mathf.Sin(a) * ring * SearchStep, z = wish.y + Mathf.Cos(a) * ring * SearchStep;
                    if (Refuse(g, id, x, z) != null) continue;
                    for (int t = 0; t < Turns; t++)
                    {
                        float yaw = wish.z + t * 360f / Turns;
                        if (Refuse(g, id, x, z, yaw) != null) continue;
                        float least, most;
                        Heights(g, id, x, z, yaw, out least, out most);
                        float value = ring * SearchStep + (most - least) * 9f + Away(x, z, yaw) * 160f + (t == 0 ? 0f : 4f);
                        if (value >= score) continue;
                        score = value;
                        rough = most - least;
                        best = new Vector3(x, most + Lip, z);
                        turn = yaw;
                    }
                }
            }
            if (score == float.MaxValue)
            {
                note = "no free ground within " + SearchFar.ToString("0") + " m of the wish (" + refused + ")";
                return null;
            }
            note = "wish refused (" + refused + "), " + MathUtil.FlatDistance(best, new Vector3(wish.x, 0f, wish.y)).ToString("0") + " m from it";
            return Site(id, best, turn);
        }

        /// <summary>0 when the gate looks to the middle of the city, 1 when it looks away from it.</summary>
        private static float Away(float x, float z, float yaw)
        {
            float length = Mathf.Sqrt(x * x + z * z);
            if (length < 1f) return 0f;
            float outX = -Mathf.Sin(yaw * Mathf.Deg2Rad), outZ = -Mathf.Cos(yaw * Mathf.Deg2Rad);
            return 0.5f - 0.5f * (outX * -x + outZ * -z) / length;
        }

        /// <summary>What speaks against a gate at this spot whichever way it looks, or null.</summary>
        private static string Refuse(Ground g, PlaceId id, float x, float z)
        {
            if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) > WildsLayout.Outer) return "the edge of the map";
            if (g.Taken.Blocked(x, z, 6f)) return "taken ground at the gate";
            Vector3 p = new Vector3(x, 0f, z);
            for (int i = 0; i < g.Wilds.Sites.Count; i++) if (MathUtil.FlatDistance(g.Wilds.Sites[i].Center, p) < WildClear) return g.Wilds.Sites[i].Name;
            for (int i = 0; i < g.Keeps.Count; i++) if (MathUtil.FlatDistance(g.Keeps[i], p) < KeepClear) return "a keep or fort";
            for (int i = 0; i < g.Placed.Count; i++) if (MathUtil.FlatDistance(g.Placed[i].Origin, p) < Between) return g.Placed[i].Name;
            return WildsLayout.BiomeAt(x, z) == Biomes[(int)id] ? null : "another land";
        }

        /// <summary>What speaks against the whole ground of a place that looks this way, or null when all of it is free.</summary>
        private static string Refuse(Ground g, PlaceId id, float x, float z, float yaw)
        {
            string gate = Refuse(g, id, x, z);
            if (gate != null) return gate;
            PlaceRoom r = Rooms[(int)id];
            Vector3 origin = new Vector3(x, 0f, z), middle = ToWorld(origin, yaw, r.Middle);
            if (WildsLayout.BiomeAt(middle.x, middle.z) != Biomes[(int)id]) return "another land";
            PlaceSite s = Site(id, origin, yaw);
            for (int i = 0; i < g.Wilds.Sites.Count; i++)
            {
                WildSite w = g.Wilds.Sites[i];
                if (MathUtil.FlatDistance(w.Center, middle) < WildClear || Outside(s, w.Center) < w.Radius + 30f) return w.Name;
            }
            for (int i = 0; i < g.Keeps.Count; i++)
                if (MathUtil.FlatDistance(g.Keeps[i], middle) < KeepClear || Outside(s, g.Keeps[i]) < KeepEdge) return "a keep or fort";
            for (int i = 0; i < LandmarkRules.Count; i++)
            {
                LandmarkSpec l = LandmarkRules.Get(i);
                if (Outside(s, l.Target) < l.Room + LandmarkEdge) return "the landmark " + l.Name;
            }
            const float step = 5.5f;
            int nx = Mathf.CeilToInt((r.X1 - r.X0) / step), nz = Mathf.CeilToInt((r.Z1 - r.Z0) / step);
            for (int i = 0; i <= nx; i++)
                for (int j = 0; j <= nz; j++)
                {
                    Vector3 p = ToWorld(origin, yaw, new Vector3(Mathf.Lerp(r.X0, r.X1, i / (float)nx), 0f, Mathf.Lerp(r.Z0, r.Z1, j / (float)nz)));
                    if (Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z)) > WildsLayout.Outer + 15f) return "the edge of the map";
                    if (g.Taken.Blocked(p.x, p.z, 0f)) return "taken ground";
                }
            return null;
        }

        /// <summary>The lowest and the highest ground under a place, as the world is planned (never a ray: the chunks may not stand yet).</summary>
        private static void Heights(Ground g, PlaceId id, float x, float z, float yaw, out float least, out float most)
        {
            PlaceRoom r = Rooms[(int)id];
            Vector3 origin = new Vector3(x, 0f, z);
            least = float.MaxValue;
            most = float.MinValue;
            for (int i = 0; i <= 6; i++)
                for (int j = 0; j <= 14; j++)
                {
                    Vector3 p = ToWorld(origin, yaw, new Vector3(Mathf.Lerp(r.X0, r.X1, i / 6f), 0f, Mathf.Lerp(r.Z0, r.Z1, j / 14f)));
                    float y = LookRoadPlan.GroundAt(g.City, g.Wilds, p);
                    if (y < least) least = y;
                    if (y > most) most = y;
                }
        }

        // ------------------------------------------------------------------ over the canal

        /// <summary>The Choir slides along the canal until its stones and its glass way miss every bridge and no tower reaches its bells.</summary>
        private static PlaceSite OverCanal(CityLayout city, out string note)
        {
            Vector3 wish = Wishes[(int)PlaceId.Choir];
            string refused = null;
            for (float off = 0f; off <= ChoirTo - ChoirFrom; off += 5f)
                for (int side = 0; side < (off > 0f ? 2 : 1); side++)
                {
                    float x = wish.x + (side == 0 ? off : -off);
                    if (x < ChoirFrom || x > ChoirTo) continue;
                    string why = OverCanal(city, x, wish.z);
                    if (why == null)
                    {
                        note = refused == null ? "the wished spot" : "wish refused (" + refused + "), " + off.ToString("0") + " m along the canal";
                        return Site(PlaceId.Choir, new Vector3(x, ChoirHeight, CityLayout.CanalZ), wish.z);
                    }
                    if (refused == null) refused = why;
                }
            note = "no free air over the canal (" + refused + ")";
            return null;
        }

        /// <summary>What is in the way of the Choir with its gate at this x, or null.</summary>
        private static string OverCanal(CityLayout city, float x, float yaw)
        {
            PlaceRoom r = Rooms[(int)PlaceId.Choir];
            Vector3 origin = new Vector3(x, 0f, CityLayout.CanalZ), middle = ToWorld(origin, yaw, new Vector3(0f, 0f, 30f));
            float way = Mathf.Sin(yaw * Mathf.Deg2Rad) >= 0f ? 1f : -1f;
            for (int i = 0; i < city.Edges.Count; i++)
            {
                RoadEdge e = city.Edges[i];
                Vector3 a = city.Nodes[e.A].Pos, b = city.Nodes[e.B].Pos;
                if (Mathf.Min(a.z, b.z) > CityLayout.CanalZ + 4f || Mathf.Max(a.z, b.z) < CityLayout.CanalZ - 4f) continue;
                float t = Mathf.Abs(b.z - a.z) > 0.01f ? Mathf.Clamp01((CityLayout.CanalZ - a.z) / (b.z - a.z)) : 0.5f, z = (Mathf.Lerp(a.x, b.x, t) - x) * way, half = e.Width * 0.5f + 4f;
                // The stones of the way up and the end of the glass way hang low; the rock itself is far above every bridge.
                if ((z > r.Z0 - half && z < -20f + half) || (z > 52f - half && z < r.Z1 + half)) return "a bridge at x " + Mathf.Lerp(a.x, b.x, t).ToString("0");
            }
            for (int i = 0; i < city.Blocks.Count; i++)
                foreach (Lot lot in city.Blocks[i].Lots)
                    foreach (Building b in lot.Buildings)
                        if (b.Height > ChoirHeight - 18f && ToRect(b.Footprint, middle) < 52f) return "a tower of " + b.Height.ToString("0") + " m";
            return null;
        }

        private static float ToRect(RectF r, Vector3 p)
        {
            float x = Mathf.Max(0f, Mathf.Max(r.X0 - p.x, p.x - r.X1)), z = Mathf.Max(0f, Mathf.Max(r.Z0 - p.z, p.z - r.Z1));
            return Mathf.Sqrt(x * x + z * z);
        }

        // ------------------------------------------------------------------ making room

        /// <summary>
        /// The same plan for the builder, with the open scatter under the places taken away. The given plan is not touched and
        /// every piece keeps its number: later planners (keeps, camps, road life) go on reading the whole plan, so nothing of
        /// theirs moves.
        /// </summary>
        public static WildsPlan Carve(WildsPlan plan, PlacePlan places, out int carved)
        {
            carved = 0;
            if (plan == null || places == null || places.Found == 0) return plan;
            WildsPlan made = new WildsPlan();
            made.Sites.AddRange(plan.Sites);
            made.Swells.AddRange(plan.Swells);
            made.Pieces.AddRange(plan.Pieces);
            for (int i = 0; i < made.Pieces.Count; i++)
            {
                WildPiece p = made.Pieces[i];
                if (p.Site >= 0 || p.Kind == WildPieceKind.Swell || !Under(places, p, p.Kind == WildPieceKind.GroundPatch)) continue;
                p.Kind = Nothing;
                p.Solid = false;
                made.Pieces[i] = p;
                carved++;
            }
            return made;
        }

        /// <summary>True when a piece of the open land reaches into the ground of a place. A flat patch of ground only counts over an opening.</summary>
        private static bool Under(PlacePlan places, WildPiece p, bool patch)
        {
            float half = Mathf.Max(p.Size.x, p.Size.z) * 0.5f + 1.5f;
            for (int i = 0; i < Count; i++)
                if (i != (int)PlaceId.Choir && (!patch || Sinks((PlaceId)i)) && places.Sites[i] != null && Outside(places.Sites[i], p.Position) < half) return true;
            return false;
        }

        // ------------------------------------------------------------------ for the console

        /// <summary>The six spots in words: where, how rough the land is, and the nearest reserved things.</summary>
        public static string Describe(PlacePlan plan, WildsPlan wilds, IList<WildsLayout.Reserved> reserved)
        {
            StringBuilder o = new StringBuilder();
            for (int i = 0; i < Count; i++)
            {
                PlaceSite s = plan.Sites[i];
                if (s == null) { o.Append(Names[i]).Append(": NOT PLACED, ").AppendLine(plan.Notes[i]); continue; }
                o.Append(s.Name).Append(": gate ").Append(s.Origin.ToString("0.0")).Append(" yaw ").Append(s.Yaw.ToString("0")).Append(", land ").Append(plan.Rough[i].ToString("0.0")).Append(" m rough, ").Append(plan.Notes[i]).Append(". ");
                float wild = float.MaxValue, keep = float.MaxValue, other = float.MaxValue, held = float.MaxValue;
                string who = "";
                if (wilds != null)
                    foreach (WildSite w in wilds.Sites)
                    {
                        float d = Nearest(s, w.Center);
                        if (d < wild) { wild = d; who = w.Name; }
                    }
                foreach (Vector3 k in Keeps) keep = Mathf.Min(keep, Nearest(s, k));
                if (reserved != null) foreach (WildsLayout.Reserved r in reserved) if (r.Radius >= 20f) held = Mathf.Min(held, Outside(s, r.Point) - r.Radius);
                for (int j = 0; j < Count; j++) if (j != i && plan.Sites[j] != null) other = Mathf.Min(other, MathUtil.FlatDistance(plan.Sites[j].Origin, s.Origin));
                o.Append("Nearest: ").Append(who).Append(' ').Append(wild.ToString("0")).Append(" m, keep ").Append(keep.ToString("0")).Append(" m, edge of a fort, court or territory ").Append(held.ToString("0")).Append(" m, next place ").Append(other.ToString("0")).AppendLine(" m");
            }
            return o.ToString();
        }

        /// <summary>From the gate or the middle of a place to a point, whichever is nearer.</summary>
        public static float Nearest(PlaceSite s, Vector3 p)
        {
            return Mathf.Min(MathUtil.FlatDistance(s.Origin, p), MathUtil.FlatDistance(ToWorld(s.Origin, s.Yaw, Rooms[(int)s.Id].Middle), p));
        }
    }
}
