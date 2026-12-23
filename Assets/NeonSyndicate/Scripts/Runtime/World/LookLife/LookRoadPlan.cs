using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What waits at a stop beside the road.</summary>
    public enum LookRoadKind { FoodStand, Breakdown, Travellers, Pilgrims, Signs, Salvage }

    /// <summary>One small stop beside a road: where it lies and what it is.</summary>
    public sealed class LookRoadStop
    {
        /// <summary>Place in the list (0 is the first one a player meets).</summary>
        public int Index;
        public LookRoadKind Kind;
        /// <summary>The middle of the stop on the ground.</summary>
        public Vector3 Position;
        /// <summary>Degrees; the front (forward) looks at the road.</summary>
        public float Yaw;
        /// <summary>The nearest point in the middle of the road, and the direction along it.</summary>
        public Vector3 Road, Along;
        public float RoadWidth;
        public int Seed;
        /// <summary>The road the stop lies on.</summary>
        public string RoadName;
        /// <summary>True on a footpath of the realm, where no car can come.</summary>
        public bool Path;
    }

    /// <summary>
    /// Chooses the stops along the open roads from the finished city: even distances, on nearly flat and free ground, away from
    /// buildings, sites, quest places, creatures, gates and the garden. Pure maths, the same city always gives the same stops.
    /// </summary>
    public static class LookRoadPlan
    {
        /// <summary>Smallest distance between two stops, and the free ground every stop needs around it.</summary>
        public const float Apart = 90f, Room = 9f;
        /// <summary>A stop is built inside Near and taken away beyond Far; never more than MaxAlive at once.</summary>
        public const float Near = 180f, Far = 230f;
        public const int MaxAlive = 3, Least = 14, Most = 20;
        /// <summary>The greatest height difference of the ground under a stop.</summary>
        public const float Flat = 0.35f;
        /// <summary>Stops keep this far from the middle of the home court, where the city has its own life.</summary>
        public const float CourtRoom = 175f;

        private sealed class Track
        {
            public string Name;
            public readonly List<Vector3> Points = new List<Vector3>();
            public float Width;
            public int Want;
            public bool Path;
            public float Length;
        }

        private struct Candidate
        {
            public Vector3 At, Road, Along;
            public float T;
        }

        /// <summary>All stops of a city. The wilds plan and the extra reserved places may be null.</summary>
        public static List<LookRoadStop> Plan(CityLayout L, WildsPlan wilds, IList<WildsLayout.Reserved> reserved)
        {
            List<LookRoadStop> stops = new List<LookRoadStop>();
            if (L == null) return stops;
            WildsLayout.Grid taken = Taken(L, wilds, reserved);
            foreach (Track track in Tracks(L))
            {
                List<Candidate> free = Free(L, wilds, taken, track);
                for (int n = 0; n < track.Want && stops.Count < Most; n++)
                {
                    float ideal = (n + 0.5f) / track.Want;
                    int best = -1;
                    float bestCost = float.MaxValue;
                    for (int i = 0; i < free.Count; i++)
                    {
                        float cost = Mathf.Abs(free[i].T - ideal);
                        if (cost >= bestCost || !FarFromAll(stops, free[i].At, Apart)) continue;
                        bestCost = cost;
                        best = i;
                    }
                    if (best < 0) break;
                    Candidate c = free[best];
                    Vector3 to = MathUtil.Flat(c.Road - c.At);
                    stops.Add(new LookRoadStop
                    {
                        Index = stops.Count,
                        Position = new Vector3(c.At.x, GroundAt(L, wilds, c.At), c.At.z),
                        Yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg,
                        Road = c.Road, Along = c.Along, RoadWidth = track.Width, RoadName = track.Name, Path = track.Path,
                        Seed = L.Seed * 31 + stops.Count * 977 + 5
                    });
                }
            }
            Kinds(stops);
            return stops;
        }

        private static bool FarFromAll(List<LookRoadStop> stops, Vector3 at, float distance)
        {
            foreach (LookRoadStop s in stops)
                if (MathUtil.FlatSqrDistance(s.Position, at) < distance * distance) return false;
            return true;
        }

        // ------------------------------------------------------------------ the roads

        /// <summary>The roads that get stops: the four ways out of the court first, then the outer ring, the spurs and one far path.</summary>
        private static List<Track> Tracks(CityLayout L)
        {
            List<Track> ways = new List<Track>(), ring = new List<Track>(), spurs = new List<Track>(), paths = new List<Track>();
            foreach (RoadEdge e in L.Edges)
            {
                Vector3 a = L.Nodes[e.A].Pos, b = L.Nodes[e.B].Pos;
                float length = MathUtil.FlatDistance(a, b);
                if (length < 130f) continue;
                bool outer = Mathf.Max(Mathf.Abs(b.x), Mathf.Abs(b.z)) > CityLayout.CoreHalf + 1f || Mathf.Max(Mathf.Abs(a.x), Mathf.Abs(a.z)) > CityLayout.CoreHalf + 1f;
                Track t = new Track { Name = e.Name, Width = e.Width, Length = length };
                t.Points.Add(a);
                t.Points.Add(b);
                if (e.Kind == RoadKind.Highway) { t.Want = length > 600f ? 1 : 0; ring.Add(t); }
                else if (e.Kind == RoadKind.Rural && length > 400f) { t.Want = 2; ways.Add(t); }
                else if (outer && (e.Kind == RoadKind.Rural || length > 190f)) { t.Want = 1; spurs.Add(t); }
            }
            foreach (RealmRoute04OB r in L.RealmRoutes04OB)
            {
                if (r.Width < 6f || r.Points.Count < 2 || r.Id.StartsWith(OpenGroundR2.PathId, StringComparison.Ordinal)) continue;
                Track t = new Track { Name = "Old realm path", Width = r.Width, Path = true, Want = 1 };
                bool level = true;
                foreach (Vector3 p in r.Points) { t.Points.Add(p); if (p.y > 0.4f) level = false; }
                for (int i = 1; i < r.Points.Count; i++) t.Length += MathUtil.FlatDistance(r.Points[i - 1], r.Points[i]);
                if (level && t.Length > 90f) paths.Add(t);
            }
            List<Track> all = new List<Track>();
            all.AddRange(ways);
            all.AddRange(paths);
            // Not every ring road and spur: the ones with the most free space come first and the list stops at Most.
            all.AddRange(spurs);
            all.AddRange(ring);
            return all;
        }

        private static List<Candidate> Free(CityLayout L, WildsPlan wilds, WildsLayout.Grid taken, Track track)
        {
            List<Candidate> list = new List<Candidate>();
            float offset = track.Width * 0.5f + Room + (track.Path ? 0.5f : 2f), done = 0f;
            for (int i = 1; i < track.Points.Count; i++)
            {
                Vector3 a = MathUtil.Flat(track.Points[i - 1]), b = MathUtil.Flat(track.Points[i]);
                float length = (b - a).magnitude;
                if (length < 1f) continue;
                Vector3 along = (b - a) / length, side = new Vector3(along.z, 0f, -along.x);
                float ends = track.Path ? 12f : 42f;
                for (float d = ends; d <= length - ends; d += 8f)
                    for (int k = -1; k <= 1; k += 2)
                    {
                        Vector3 road = a + along * d, at = road + side * (offset * k);
                        if (!Open(L, wilds, taken, at)) continue;
                        if (!track.Path && L.IsOnRoadOrIntersection(at)) continue;
                        list.Add(new Candidate { At = at, Road = road, Along = along, T = (done + d) / track.Length });
                    }
                done += length;
            }
            return list;
        }

        /// <summary>True when a stop can stand at a point: free, flat, no road through it, not in the court or the garden.</summary>
        public static bool Open(CityLayout L, WildsPlan wilds, WildsLayout.Grid taken, Vector3 at)
        {
            if (MathUtil.FlatDistance(at, L.RealmCourt04OB) < CourtRoom) return false;
            if (Mathf.Max(Mathf.Abs(at.x), Mathf.Abs(at.z)) > WildsLayout.Outer - 20f) return false;
            if (taken.Blocked(at.x, at.z, Room)) return false;
            if (L.IsInsideBuilding(at, Room + 5f)) return false;
            if (OpenGroundR2.OnPath(L, at, Room + 4f)) return false;
            if (NearestRoad(L, at) < Room) return false;
            float low = GroundAt(L, wilds, at), high = low;
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI * 0.25f;
                float h = GroundAt(L, wilds, at + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (Room - 1f));
                low = Mathf.Min(low, h);
                high = Mathf.Max(high, h);
            }
            return high - low <= Flat;
        }

        /// <summary>Distance from a point to the edge of the nearest road (negative on a road).</summary>
        public static float NearestRoad(CityLayout L, Vector3 p)
        {
            float best = float.MaxValue;
            foreach (RoadEdge e in L.Edges)
                best = Mathf.Min(best, CityLayout.SegmentDistance04OC(p, L.Nodes[e.A].Pos, L.Nodes[e.B].Pos) - e.Width * 0.5f);
            return best;
        }

        /// <summary>The planned height of the open ground (wild patches near the city and the gentle rises of the wilds).</summary>
        public static float GroundAt(CityLayout L, WildsPlan wilds, Vector3 p)
        {
            float h = 0f;
            foreach (WildPatch04OC patch in L.WildPatches04OC)
                if (patch.Area.Contains(p)) h = Mathf.Max(h, L.WildHeight04OC(patch, p));
            return wilds != null ? Mathf.Max(h, WildsLayout.SurfaceAt(wilds, p.x, p.z)) : h;
        }

        // ------------------------------------------------------------------ what is taken

        /// <summary>Every place a stop must keep off, stamped into a grid.</summary>
        public static WildsLayout.Grid Taken(CityLayout L, WildsPlan wilds, IList<WildsLayout.Reserved> reserved)
        {
            WildsLayout.Grid g = new WildsLayout.Grid();
            foreach (SpecialSite s in L.Sites) g.Stamp(s.Position.x, s.Position.z, s.Radius + 12f);
            foreach (Lot lot in L.DesertLots)
            {
                g.StampRect(lot.Area, 4f);
                foreach (Building b in lot.Buildings) g.StampRect(b.Footprint, 6f);
            }
            foreach (Block block in L.Blocks)
                foreach (Lot lot in block.Lots)
                    foreach (Building b in lot.Buildings) g.StampRect(b.Footprint, 6f);
            foreach (MesaSpec m in L.Mesas) g.Stamp(m.Position.x, m.Position.z, m.Radius + 4f);
            foreach (MountainSpec m in L.Mountains) g.Stamp(m.Position.x, m.Position.z, Mathf.Max(m.Radii.x, m.Radii.z) + 4f);
            foreach (StuntJumpDef j in L.StuntJumps) g.Stamp(j.Position.x, j.Position.z, j.Length + 14f);
            foreach (Poi p in L.Pois) g.Stamp(p.Position.x, p.Position.z, 12f);
            foreach (IcePillarSpec p in L.IcePillars) g.Stamp(p.Position.x, p.Position.z, 7f);
            foreach (WildScenery04OC s in L.WildScenery04OC) g.Stamp(s.Position.x, s.Position.z, Mathf.Max(s.Size.x, s.Size.z) * 0.5f);
            All(g, L.CreatureSpots, 22f);
            All(g, L.DataChipSpots, 3f);
            All(g, L.CrystalShardSpots, 3f);
            All(g, L.SpellStoneSpots, 3f);
            All(g, L.PickupSpots, 3f);
            All(g, L.ParkingSpots, 4f);
            All(g, L.RadioMastSpots, 7f);
            All(g, L.BrazierSpots, 3f);
            All(g, L.RockSpots, 2f);
            All(g, L.SnowRockSpots, 2f);
            All(g, L.PineSpots, 1f);
            All(g, L.IceCrystalSpots, 2f);
            All(g, L.CactusSpots, 0.5f);
            g.Stamp(CityLayout.FrostLakeCenter.x, CityLayout.FrostLakeCenter.z, CityLayout.FrostLakeRadius + 10f);
            // The canal and its banks.
            g.StampRect(new RectF(-CityLayout.MapHalf, CityLayout.CanalZ - 34f, CityLayout.MapHalf, CityLayout.CanalZ + 34f), 0f);
            if (wilds != null)
            {
                foreach (WildSite s in wilds.Sites) g.Stamp(s.Center.x, s.Center.z, s.Radius + 8f);
                foreach (WildPiece p in wilds.Pieces)
                    if (p.Kind != WildPieceKind.Swell && p.Solid) g.Stamp(p.Position.x, p.Position.z, Mathf.Max(p.Size.x, p.Size.z) * 0.5f);
            }
            if (reserved != null) foreach (WildsLayout.Reserved r in reserved) g.Stamp(r.Point.x, r.Point.z, r.Radius);
            return g;
        }

        private static void All(WildsLayout.Grid g, List<Vector3> points, float radius)
        {
            if (points != null) foreach (Vector3 p in points) g.Stamp(p.x, p.z, radius);
        }

        // ------------------------------------------------------------------ what stands where

        /// <summary>Gives every stop a kind: all kinds appear, and the same kind never lies next to itself.</summary>
        private static void Kinds(List<LookRoadStop> stops)
        {
            int kinds = 6;
            int[] used = new int[kinds];
            for (int i = 0; i < stops.Count; i++)
            {
                LookRoadStop s = stops[i];
                int best = 0;
                float bestScore = float.MinValue;
                for (int k = 0; k < kinds; k++)
                {
                    LookRoadKind kind = (LookRoadKind)k;
                    if (s.Path && kind != LookRoadKind.Pilgrims && kind != LookRoadKind.Travellers && kind != LookRoadKind.Signs) continue;
                    float near = 700f;
                    for (int j = 0; j < i; j++)
                        if (stops[j].Kind == kind) near = Mathf.Min(near, MathUtil.FlatDistance(stops[j].Position, s.Position));
                    float score = near - used[k] * 260f - k * 3f;
                    if (score <= bestScore) continue;
                    bestScore = score;
                    best = k;
                }
                s.Kind = (LookRoadKind)best;
                used[best]++;
            }
        }

        // ------------------------------------------------------------------ small rules of the road life

        /// <summary>True when a stop should be built now.</summary>
        public static bool Build(float distance, int alive, bool blocked) { return !blocked && alive < MaxAlive && distance < Near; }

        /// <summary>True when a built stop should go.</summary>
        public static bool Remove(float distance, bool inVeil) { return inVeil || distance > Far; }

        /// <summary>The cash for helping to push a truck: 60 to 140, the same all day at one stop.</summary>
        public static int PushCash(int day, int stop)
        {
            return 60 + 10 * (int)(WildsLayout.Hash01(day * 7 + 3, stop * 13 + 1, 9177) * 8.99f);
        }

        /// <summary>How long the use key has to be held to push the truck free.</summary>
        public const float PushSeconds = 3.2f;

        /// <summary>One new step of the push bar: it fills while held and runs back slowly when let go.</summary>
        public static float Push(float k, bool held, float dt)
        {
            return Mathf.Clamp01(k + (held ? dt / PushSeconds : -dt * 0.35f));
        }

        /// <summary>A plain word for a direction on the map (north is +z).</summary>
        public static string Compass(Vector3 from, Vector3 to)
        {
            Vector3 d = to - from;
            float a = Mathf.Repeat(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg + 22.5f, 360f);
            string[] names = { "north", "north-east", "east", "south-east", "south", "south-west", "west", "north-west" };
            return names[Mathf.Clamp((int)(a / 45f), 0, 7)];
        }
    }
}
