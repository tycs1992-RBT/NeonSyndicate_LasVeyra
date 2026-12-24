using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    public static partial class WorldObjectPlanner
    {
        /// <summary>The whole ground of the six hidden places, each as a row of circles along its axis.</summary>
        public static void PlaceGround(PlacePlan places, float margin, List<WildsLayout.Reserved> into)
        {
            for (int i = 0; places != null && i < PlacePlanner.Count; i++)
            {
                PlaceSite s = places.Sites[i];
                if (s == null) continue;
                PlaceRoom r = PlacePlanner.Rooms[i];
                float half = (r.X1 - r.X0) * 0.5f + margin, x = (r.X0 + r.X1) * 0.5f;
                for (float z = r.Z0; z <= r.Z1; z += 14f) into.Add(new WildsLayout.Reserved(MathUtil.Flat(PlacePlanner.ToWorld(s.Origin, s.Yaw, new Vector3(x, 0f, z))), half));
            }
        }

        /// <summary>
        /// The places the giant crystals keep off, from the list of the wilds. The wilds keep 120 m from a fort, 90 from its
        /// court, 85 from a territory and 7 from a chest; the giants ask for 110 from a fort, 75 from a territory and 8 from a
        /// chest, and do not know the courts (LookLandmarks.Place).
        /// </summary>
        public static List<WildsLayout.Reserved> GiantsKeep(IList<WildsLayout.Reserved> reserved)
        {
            List<WildsLayout.Reserved> kept = new List<WildsLayout.Reserved>();
            for (int i = 0; reserved != null && i < reserved.Count; i++)
            {
                float r = reserved[i].Radius;
                if (r <= 88f || r > 100f) kept.Add(new WildsLayout.Reserved(reserved[i].Point, r > 100f ? 110f : r > 20f ? 75f : 8f));
            }
            return kept;
        }

        /// <summary>
        /// Where the seven giant crystals will stand (x, 0, z), or their wished place when they find no ground. They choose
        /// their ground after the wilds, by a rule of their own, so this asks the same rule with the same kept places.
        /// </summary>
        public static Vector3[] Giants(CityLayout city, WildsPlan wilds, IList<WildsLayout.Reserved> kept)
        {
            WildsLayout.Grid taken = LookRoadPlan.Taken(city, wilds, kept), places = LandmarkRules.Places(city, wilds, kept);
            Vector3[] at = new Vector3[LandmarkRules.Count];
            for (int i = 0; i < at.Length; i++)
            {
                LandmarkSpec l = LandmarkRules.Get(i);
                float room = l.Room;
                if (!LandmarkRules.Snap(l.Target, p => LandmarkRules.Free(city, taken, places, null, p, room), out at[i])) at[i] = l.Target;
            }
            return at;
        }

        /// <summary>
        /// What is taken. In the city the same ground book the avenues use (roads, paths, doors, houses, props, hills, water),
        /// in the wilds the grid of the wilds with every landform, and over both a book of circles: chests, quest points,
        /// places, keeps, named wild places, home, and the things placed so far.
        /// </summary>
        private sealed class Ground
        {
            /// <summary>The city ends here for the things (the band to the wilds holds the ring road), and the wilds begin there.</summary>
            private const float CityEnd = 832f, Cell = 32f, MostAsked = 8f;
            private const int Side = 100;
            /// <summary>Quests use points up to fifty metres round a named wild place, so things stay this far from its middle.</summary>
            private const float SiteClear = 82f;
            /// <summary>Between the rock foot of a giant crystal and a thing: he walks round it, and a crystal of 100 m does not hang over a lock.</summary>
            private const float GiantClear = 22f;

            private struct Circle { public float X, Z, R; }

            private readonly CityLayout _city;
            private readonly WildsPlan _wilds;
            private readonly AvenueGround _streets;
            private readonly WildsLayout.Grid _land;
            private readonly List<Circle> _kept = new List<Circle>(1600);
            private readonly List<int>[] _cells = new List<int>[Side * Side];
            private readonly List<float> _bridges = new List<float>();

            public Ground(WorldObjectAsk ask)
            {
                CityLayout city = _city = ask.City;
                _wilds = ask.Wilds;
                _streets = AvenueGround.Of(city, null, ask.Reserved);
                WildsLayout.Grid g = _land = LookRoadPlan.Taken(city, null, ask.Reserved);
                foreach (RoadEdge e in city.Edges)
                {
                    g.StampSegment(city.Nodes[e.A].Pos, city.Nodes[e.B].Pos, e.Width * 0.5f + 5f);
                    if (e.HasBridge) _bridges.Add(city.Nodes[e.A].Pos.x);
                }
                if (_wilds != null)
                {
                    for (int i = 0; i < _wilds.Pieces.Count; i++)
                    {
                        WildPiece p = _wilds.Pieces[i];
                        if (p.Site < 0 && p.Kind != WildPieceKind.Swell && p.Kind != WildPieceKind.GroundPatch && Big(p)) g.Stamp(p.Position.x, p.Position.z, Mathf.Max(p.Size.x, p.Size.z) * 0.5f);
                    }
                    foreach (WildSite s in _wilds.Sites) Keep(s.Center, Mathf.Max(SiteClear, s.Radius + 12f));
                }
                // Chests (the small circles of the wilds' own list) and hidden satchels, quest points, shops and services.
                for (int i = 0; ask.Reserved != null && i < ask.Reserved.Count; i++) Keep(ask.Reserved[i].Point, Mathf.Max(NamedGap, ask.Reserved[i].Radius + 4f));
                foreach (LootCacheSite s in LootWorldLayout.Caches(city, city.Seed)) Keep(s.Pos, NamedGap);
                foreach (Poi p in city.Pois) Keep(p.Position, NamedGap);
                foreach (SpecialSite s in city.Sites) Keep(s.Position, s.Radius + NamedGap);
                foreach (ArenaZone a in QuestPlaces.BossArenas(city)) Keep(a.Center, a.Radius + 12f);
                if (ask.Named != null) foreach (WildsLayout.Reserved r in ask.Named) Keep(r.Point, r.Radius);
                // Home with its plots and the Proving Ring, the keeps, the giant crystals, the fights in the gang streets.
                Keep(city.RealmCourt04OB, HomeClear);
                for (int i = 0; i < PlacePlanner.Keeps.Length; i++) Keep(PlacePlanner.Keeps[i], PlacePlanner.KeepEdge);
                Vector3[] giants = Giants(city, _wilds, GiantsKeep(ask.Reserved));
                for (int i = 0; i < giants.Length; i++)
                {
                    LandmarkSpec l = LandmarkRules.Get(i);
                    Keep(giants[i], l.Room + GiantClear);
                    Keep(l.Target, l.Room + 10f);
                }
                List<WildsLayout.Reserved> places = new List<WildsLayout.Reserved>(80);
                PlaceGround(ask.Places, 10f, places);
                foreach (WildsLayout.Reserved r in places) Keep(r.Point, r.Radius);
                // What lies in the canal, and where the fourth mission finds its wounded there.
                foreach (Vector3 p in city.DataChipSpots) if (p.y < -1f) Keep(p, 8f);
                foreach (Vector3 p in city.SpellStoneSpots) if (p.y < -1f) Keep(p, 8f);
                Poi clinic = city.FindPoi("Mara Solane Street Clinic");
                if (clinic != null) Keep(new Vector3(Mathf.Clamp(clinic.Position.x + 220f, -780f, 780f), 0f, CityLayout.CanalZ + 3f), NamedGap);
                if (ask.Stair.Width > 0.5f) Keep(ask.Stair.Center(0f), Mathf.Max(ask.Stair.Width, ask.Stair.Depth) * 0.5f + 6f);
            }

            public void Keep(Vector3 p, float r)
            {
                int id = _kept.Count;
                _kept.Add(new Circle { X = p.x, Z = p.z, R = r });
                float g = r + MostAsked;
                int x0 = Index(p.x - g), x1 = Index(p.x + g), z0 = Index(p.z - g), z1 = Index(p.z + g);
                for (int x = x0; x <= x1; x++)
                    for (int z = z0; z <= z1; z++) (_cells[x + z * Side] ?? (_cells[x + z * Side] = new List<int>(8))).Add(id);
            }

            private static int Index(float v) { return WorldObjectPlanner.Side(v, Cell, Side); }

            private bool Kept(float x, float z, float r)
            {
                List<int> list = _cells[Index(x) + Index(z) * Side];
                for (int i = 0; list != null && i < list.Count; i++)
                {
                    Circle c = _kept[list[i]];
                    float dx = x - c.X, dz = z - c.Z, d = c.R + r;
                    if (dx * dx + dz * dz < d * d) return true;
                }
                return false;
            }

            /// <summary>True when nothing stands on a circle of ground (or of the bed of the canal).</summary>
            public bool Free(Vector3 p, float r, bool bed)
            {
                float far = Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z));
                if (Kept(p.x, p.z, r)) return false;
                if (bed) return FreeBed(p.x, p.z, r);
                if (far >= CityEnd) return WildsLayout.InWilds(p.x, p.z) && far + r < WildsLayout.Outer && !_land.Blocked(p.x, p.z, r);
                if (!_streets.Free(p.x, p.z, Mathf.Min(r, AvenueGround.MostRoom))) return false;
                if (r <= AvenueGround.MostRoom) return true;
                // A wide circle: its rim in smaller ones.
                int n = Mathf.CeilToInt(2f * Mathf.PI * (r - 4f) / 4.5f);
                for (int i = 0; i < n; i++)
                {
                    float a = i * 2f * Mathf.PI / n;
                    if (!_streets.Free(p.x + Mathf.Cos(a) * (r - 4f), p.z + Mathf.Sin(a) * (r - 4f), 4f)) return false;
                }
                return true;
            }

            /// <summary>The bed between its two walls, away from the bridges and from what hangs under the Hanging Choir.</summary>
            private bool FreeBed(float x, float z, float r)
            {
                if (Mathf.Abs(x) > CityLayout.CoreHalf || Mathf.Abs(z - CityLayout.CanalZ) + r > CityLayout.CanalHalfWidth - 0.05f) return false;
                for (int i = 0; i < _bridges.Count; i++) if (Mathf.Abs(x - _bridges[i]) < 22f + r) return false;
                return true;
            }

            /// <summary>The height of the ground as the plans know it. Open ground of the city is flat; its paving lies a hand higher.</summary>
            public float High(Vector3 p, bool bed = false)
            {
                if (bed) return -CityLayout.CanalDepth;
                if (Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z)) >= CityEnd) return LookRoadPlan.GroundAt(_city, _wilds, p);
                for (int i = 0; !_city.Gothic04OB && i < _city.Blocks.Count; i++) if (_city.Blocks[i].Curb.Contains(p)) return CityLayout.CurbHeight;
                return 0f;
            }

            /// <summary>True when the land rises and falls less than this under a circle.</summary>
            public bool Flat(Vector3 p, float r, float most)
            {
                if (most > 9f || Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z)) < CityEnd) return true;
                float lo = High(p), hi = lo;
                for (int i = 0; i < 6; i++)
                {
                    float a = i * Mathf.PI / 3f, y = High(new Vector3(p.x + Mathf.Cos(a) * r, 0f, p.z + Mathf.Sin(a) * r));
                    lo = Mathf.Min(lo, y);
                    hi = Mathf.Max(hi, y);
                }
                return hi - lo <= most;
            }

            /// <summary>The lowest ground under a circle.</summary>
            public float Lowest(Vector3 p, float r)
            {
                float lo = High(p);
                for (int i = 0; i < 6; i++)
                {
                    float a = i * Mathf.PI / 3f;
                    lo = Mathf.Min(lo, High(new Vector3(p.x + Mathf.Cos(a) * r, 0f, p.z + Mathf.Sin(a) * r)));
                }
                return lo;
            }
        }
    }
}
