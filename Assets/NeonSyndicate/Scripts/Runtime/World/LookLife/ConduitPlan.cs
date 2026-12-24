using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>One straight piece of a crystal channel on the ground. The light flows from A to B.</summary>
    public struct ConduitRun
    {
        /// <summary>The middle line on the surface it lies on (y is the height of that surface).</summary>
        public Vector3 A, B;
        /// <summary>The direction across the channel at each end: one metre long, longer where two pieces meet in a bend.</summary>
        public Vector3 SideA, SideB;
        /// <summary>True where the channel ends in a closing stone, false where the next piece carries on.</summary>
        public bool CapA, CapB;
        public WarFamily Family;
        /// <summary>True on a carriageway, false on a paved way.</summary>
        public bool Road;
        /// <summary>Metres the light has flowed before A on its street, so pulses pass bends and gaps without a jump.</summary>
        public float Along;
        /// <summary>The street it belongs to (index into the tracks of the plan).</summary>
        public int Track;
    }

    /// <summary>One floor rose: a round inlay of stone and crystal where big ways meet.</summary>
    public struct ConduitRose
    {
        public Vector3 Centre;
        public float Radius;
        public WarFamily Family;
        /// <summary>Radians; turns the star so no two roses lie the same way.</summary>
        public float Turn;
        public bool Road;
    }

    /// <summary>One riser: a slim stone pier against a house front with a crystal head.</summary>
    public struct ConduitRiser
    {
        /// <summary>The foot on the ground, on the face of the wall.</summary>
        public Vector3 Foot;
        /// <summary>The way out of the wall (flat, one long).</summary>
        public Vector3 Out;
        public float Height;
        public WarFamily Family;
    }

    /// <summary>A place worth a look, for the builder's camera.</summary>
    public struct ConduitSight
    {
        public string Name;
        /// <summary>Where to stand (on the ground) and the point to look at.</summary>
        public Vector3 Stand, Look;
    }

    /// <summary>Everything the conduits of one city are made of.</summary>
    public sealed class ConduitLayout
    {
        public readonly List<ConduitRun> Runs = new List<ConduitRun>();
        public readonly List<ConduitRose> Roses = new List<ConduitRose>();
        public readonly List<ConduitRiser> Risers = new List<ConduitRiser>();
        public readonly List<ConduitSight> Sights = new List<ConduitSight>();
        /// <summary>Metres of channel in all.</summary>
        public float Length;
    }

    /// <summary>
    /// Decides where the crystal conduits of a finished city lie: a channel along one side of the paved ways of the home
    /// court and of the big roads, floor roses where they meet and risers on house fronts beside them. Pure maths: the same
    /// city always gives the same plan. Nothing is planned inside a road crossing, on a bridge, across a door or its way in,
    /// under a parking place, a prop, a stair or a stall.
    /// </summary>
    public static class ConduitPlan
    {
        /// <summary>The whole width of a channel (two stone lips and the bed) and of the lit seam in it.</summary>
        public const float Width = 0.35f, Seam = 0.12f;
        /// <summary>The highest point of any piece on the ground above the surface it lies on (the wheel rolls over it).</summary>
        public const float Rise = 0.032f, MostRise = 0.04f;
        /// <summary>How far the middle of a channel lies inside the edge of a carriageway and of a paved way.</summary>
        public const float RoadInset = 0.6f, WayInset = 0.5f;
        /// <summary>A channel stops this far before the box of a road crossing.</summary>
        public const float NodeRoom = 6f;
        /// <summary>Only paved ways this wide carry a channel; streets and approach roads only this near home.</summary>
        public const float WideWay = 7f, HomeReach = 300f;
        /// <summary>Roads are followed to this distance from the middle of the map (the edge of the city).</summary>
        public const float CityReach = 812f;
        /// <summary>The shortest piece worth building, the longest one piece may be, and the step of the check.</summary>
        public const float Shortest = 4f, Longest = 80f, Step = 0.5f;
        /// <summary>Two floor roses are never nearer to each other than this (middle to middle).</summary>
        public const float RoseApart = 28f;
        /// <summary>Caps: floor roses, risers, and triangles of everything together.</summary>
        public const int MostRoses = 40, MostRisers = 48, MostTriangles = 40000;
        /// <summary>The surface of a paved way of the realm above zero (CityBuilder.Gothic04OB lays it there).</summary>
        public const float WayHeight = CityLayout.CurbHeight + 0.014f;
        /// <summary>A riser stands this far out of the planned wall, and is this wide.</summary>
        public const float RiserDepth = 0.24f, RiserWidth = 0.34f;

        private static readonly Vector3 Home = new Vector3(0f, 0f, 20f);

        // ------------------------------------------------------------------ families and landmarks

        /// <summary>Where the giant crystal of each land is meant to stand (design page F4): the light flows toward it.</summary>
        private static readonly Vector3[] Landmarks =
        {
            new Vector3(0f, 0f, 640f), new Vector3(470f, 0f, 60f), new Vector3(-1380f, 0f, 80f), new Vector3(120f, 0f, -1320f),
            new Vector3(1380f, 0f, 120f), new Vector3(820f, 0f, 1350f), new Vector3(-700f, 0f, 1480f)
        };

        private static readonly WarFamily[] LandmarkFamily =
        {
            WarFamily.Glass, WarFamily.Ember, WarFamily.Void, WarFamily.Storm, WarFamily.Glass, WarFamily.Ember, WarFamily.Glass
        };

        /// <summary>The crystal family whose colour the conduits of a place carry.</summary>
        public static WarFamily FamilyAt(Vector3 p)
        {
            if (Mathf.Abs(p.x) <= CityLayout.CoreHalf + 25f && Mathf.Abs(p.z) <= CityLayout.CoreHalf + 25f)
            {
                switch (CityLayout.DistrictAt(p.x, p.z))
                {
                    case District.LasVeyraCore: return WarFamily.Glass;
                    case District.GlassHeights: return WarFamily.Glass;
                    case District.MirageStrip: return WarFamily.Ember;
                    case District.BrassProjects: return WarFamily.Ember;
                    case District.OldSilver: return WarFamily.Storm;
                    case District.SunkenRow: return WarFamily.Storm;
                    case District.SkyrailOrbit: return WarFamily.Storm;
                    default: return WarFamily.Void;
                }
            }
            return LandmarkFamily[NearestLandmark(p)];
        }

        /// <summary>The point the light of a place flows to: the Dawnneedle for the middle of the city, else the nearest giant.</summary>
        public static Vector3 FlowsTo(Vector3 p)
        {
            if (Mathf.Abs(p.x) < 250f && Mathf.Abs(p.z) <= CityLayout.CoreHalf) return Landmarks[0];
            return Landmarks[NearestLandmark(p)];
        }

        private static int NearestLandmark(Vector3 p)
        {
            int best = 0;
            float near = float.MaxValue;
            for (int i = 0; i < Landmarks.Length; i++)
            {
                float d = MathUtil.FlatSqrDistance(p, Landmarks[i]);
                if (d < near) { near = d; best = i; }
            }
            return best;
        }

        // ------------------------------------------------------------------ what a channel keeps away from

        /// <summary>Why a point is not free. Way and Road are told apart because a channel lies on one of them itself.</summary>
        public enum ConduitWhy { None, Node, Bridge, Road, Way, House, Door, Parking, Prop, Stair, Life, Water, Raised, Reserved }

        internal struct Keep
        {
            public int Shape;        // 0 circle, 1 strip, 2 rectangle
            public float X0, Z0, X1, Z1, R, Need;
            public ConduitWhy Why;
            public int Track;
        }

        /// <summary>Everything in the way, sorted into squares.</summary>
        public sealed class Ground
        {
            private const float Cell = 16f;
            private const int Size = 128;
            private readonly List<Keep> _keeps = new List<Keep>();
            private readonly List<int>[] _cells = new List<int>[Size * Size];

            private static int Index(float v) { return Mathf.Clamp(Mathf.FloorToInt(v / Cell) + Size / 2, 0, Size - 1); }

            internal void Add(Keep k)
            {
                float g = k.R + k.Need + 0.5f;
                int i0 = Index(Mathf.Min(k.X0, k.X1) - g), i1 = Index(Mathf.Max(k.X0, k.X1) + g), j0 = Index(Mathf.Min(k.Z0, k.Z1) - g), j1 = Index(Mathf.Max(k.Z0, k.Z1) + g);
                int id = _keeps.Count;
                _keeps.Add(k);
                for (int i = i0; i <= i1; i++)
                    for (int j = j0; j <= j1; j++)
                    {
                        if (k.Shape == 1 && Distance(ref k, (i - Size / 2 + 0.5f) * Cell, (j - Size / 2 + 0.5f) * Cell) > k.Need + Cell * 0.75f) continue;
                        List<int> list = _cells[i * Size + j];
                        if (list == null) _cells[i * Size + j] = list = new List<int>(8);
                        list.Add(id);
                    }
            }

            internal void Circle(Vector3 p, float radius, float need, ConduitWhy why) { Add(new Keep { Shape = 0, X0 = p.x, Z0 = p.z, X1 = p.x, Z1 = p.z, R = radius, Need = need, Why = why, Track = -1 }); }
            internal void Strip(Vector3 a, Vector3 b, float half, float need, ConduitWhy why, int track) { Add(new Keep { Shape = 1, X0 = a.x, Z0 = a.z, X1 = b.x, Z1 = b.z, R = half, Need = need, Why = why, Track = track }); }
            internal void Rect(RectF r, float need, ConduitWhy why) { Add(new Keep { Shape = 2, X0 = r.X0, Z0 = r.Z0, X1 = r.X1, Z1 = r.Z1, R = 0f, Need = need, Why = why, Track = -1 }); }

            private static float Distance(ref Keep k, float x, float z)
            {
                if (k.Shape == 0) { float dx = x - k.X0, dz = z - k.Z0; return Mathf.Sqrt(dx * dx + dz * dz) - k.R; }
                if (k.Shape == 1)
                {
                    float ax = k.X1 - k.X0, az = k.Z1 - k.Z0, len = ax * ax + az * az;
                    float t = len > 0.0001f ? Mathf.Clamp01(((x - k.X0) * ax + (z - k.Z0) * az) / len) : 0f;
                    float px = x - k.X0 - ax * t, pz = z - k.Z0 - az * t;
                    return Mathf.Sqrt(px * px + pz * pz) - k.R;
                }
                float ox = Mathf.Max(0f, Mathf.Max(k.X0 - x, x - k.X1)), oz = Mathf.Max(0f, Mathf.Max(k.Z0 - z, z - k.Z1));
                return Mathf.Sqrt(ox * ox + oz * oz);
            }

            /// <summary>
            /// What stands against a flat piece of this half width at a point, or None. A channel of a street does not mind
            /// its own street (own), and a channel on a road does not mind roads, nor one on a way other pieces of its way.
            /// </summary>
            public ConduitWhy Blocked(float x, float z, float room, int own, bool road) { return Blocked(x, z, room, own, road, ConduitWhy.None); }

            /// <summary>The same question, not counting one kind of thing (a riser does not mind the wall it stands on).</summary>
            public ConduitWhy Blocked(float x, float z, float room, int own, bool road, ConduitWhy ignore)
            {
                List<int> list = _cells[Index(x) * Size + Index(z)];
                if (list == null) return ConduitWhy.None;
                for (int i = 0; i < list.Count; i++)
                {
                    Keep k = _keeps[list[i]];
                    if (k.Track >= 0 && k.Track == own) continue;
                    if ((road && k.Why == ConduitWhy.Road) || (ignore != ConduitWhy.None && k.Why == ignore)) continue;
                    if (Distance(ref k, x, z) < k.Need + room) return k.Why;
                }
                return ConduitWhy.None;
            }

            /// <summary>The same question for a thing that lies on no street at all.</summary>
            public ConduitWhy Blocked(float x, float z, float room) { return Blocked(x, z, room, -1, false); }
        }

        private sealed class Track
        {
            public readonly List<Vector3> Points = new List<Vector3>();
            public float Width, Inset, Y;
            public bool Road;
            /// <summary>Metres at each end of a road that belong to the crossing and its room.</summary>
            public float EndA, EndB;
            public RoadEdge Edge;
        }

        /// <summary>Notes everything the conduits of a city must keep off. The reserved places may be null.</summary>
        private static Ground Survey(CityLayout L, List<Track> tracks, IList<WildsLayout.Reserved> reserved)
        {
            Ground g = new Ground();
            foreach (RoadNode n in L.Nodes)
                if (n.Edges.Count > 0) g.Rect(new RectF(n.Pos.x - n.HalfX, n.Pos.z - n.HalfZ, n.Pos.x + n.HalfX, n.Pos.z + n.HalfZ), 0.3f, ConduitWhy.Node);
            foreach (RoadEdge e in L.Edges)
            {
                if (e == null) continue;
                Vector3 a = L.Nodes[e.A].Pos, b = L.Nodes[e.B].Pos;
                g.Strip(a, b, e.Width * 0.5f, 0.4f, ConduitWhy.Road, -1);
                if (!e.HasBridge) continue;
                // The deck and its ramps: the whole width, a little beyond both banks.
                if (e.AlongX || e.BridgeZ1 <= e.BridgeZ0) g.Strip(a, b, e.Width * 0.5f + 1f, 0f, ConduitWhy.Bridge, -1);
                else g.Rect(new RectF(a.x - e.Width * 0.5f - 1f, e.BridgeZ0 - 4f, a.x + e.Width * 0.5f + 1f, e.BridgeZ1 + 4f), 0f, ConduitWhy.Bridge);
            }
            // Paved ways: the wide ones carry channels and do not mind themselves, all others are mouths a channel stops at.
            for (int t = 0; t < tracks.Count; t++)
                if (!tracks[t].Road)
                    for (int i = 1; i < tracks[t].Points.Count; i++) g.Strip(tracks[t].Points[i - 1], tracks[t].Points[i], tracks[t].Width * 0.5f, 0.2f, ConduitWhy.Way, t);
            foreach (RealmRoute04OB r in L.RealmRoutes04OB)
            {
                if (Carries(r)) continue;
                for (int i = 1; i < r.Points.Count; i++)
                    if (!Doubled(tracks, r.Points[i - 1], r.Points[i], -1)) g.Strip(r.Points[i - 1], r.Points[i], r.Width * 0.5f, 0.2f, ConduitWhy.Way, -1);
            }
            foreach (Block b in L.Blocks) foreach (Lot lot in b.Lots) AddLot(g, lot);
            foreach (Lot lot in L.DesertLots) AddLot(g, lot);
            foreach (Building b in L.RealmBuildings04OB) g.Rect(b.Footprint, 0.6f, ConduitWhy.House);
            foreach (Poi p in L.Pois)
            {
                g.Circle(p.Position, 0f, 2.2f, ConduitWhy.Door);
                Vector3 f = MathUtil.Flat(p.Facing);
                if (f.sqrMagnitude > 0.01f) g.Strip(p.Position, p.Position + f.normalized * 12f, 1.3f, 0.3f, ConduitWhy.Door, -1);
                // Cars are brought to and taken from these doors: the whole apron stays clear.
                if (p.Type == PoiType.Safehouse || p.Type == PoiType.Garage || p.Type == PoiType.Motel || p.Type == PoiType.Respray || p.Type == PoiType.GasStation)
                    g.Circle(p.Position + f.normalized * 8f, 8f, 0.5f, ConduitWhy.Door);
            }
            foreach (InteriorSite s in InteriorRules.Select(L, null))
            {
                g.Circle(s.Door, 0f, 2.2f, ConduitWhy.Door);
                g.Strip(s.Door, s.Outside, 1.2f, 0.3f, ConduitWhy.Door, -1);
            }
            foreach (PropSpot p in L.Props) g.Circle(p.Pos, 0f, Room(p.Kind), ConduitWhy.Prop);
            Spots(g, L.ParkingSpots, 2.9f, ConduitWhy.Parking);
            Spots(g, L.StreetLampSpots, 0.7f, ConduitWhy.Prop);
            Spots(g, L.TreeSpots, 1.1f, ConduitWhy.Prop);
            Spots(g, L.PalmSpots, 1.1f, ConduitWhy.Prop);
            Spots(g, L.RadioMastSpots, 3f, ConduitWhy.Prop);
            Spots(g, L.PickupSpots, 0.9f, ConduitWhy.Prop);
            Spots(g, L.SpellStoneSpots, 1.5f, ConduitWhy.Prop);
            foreach (StuntJumpDef j in L.StuntJumps)
            {
                Vector3 way = MathUtil.DirFromYaw(j.Yaw);
                g.Strip(j.Position - way * (j.Length + 4f), j.Position + way * (j.Length + 4f), 4f, 0.5f, ConduitWhy.Stair, -1);
            }
            if (L.GothicHeartH3)
            {
                // Stairs, ramps and the standing pieces of the Gothic heart: nothing is inlaid under them.
                foreach (ArtPlacementH2 a in GothicHeartH3.CourtPlan(L)) g.Circle(a.Position, Stair(a.Model) ? 6f : 1.6f, 0.4f, ConduitWhy.Stair);
                foreach (ArtPlacementH2 a in GothicHeartH3.RegionalPlan(L)) g.Circle(a.Position, Stair(a.Model) ? 6f : 2.2f, 0.4f, ConduitWhy.Stair);
            }
            foreach (RealmRoute04OB r in L.RealmRoutes04OB)
                for (int i = 1; i < r.Points.Count; i++)
                    if (Mathf.Abs(r.Points[i].y - r.Points[i - 1].y) > 0.05f || Mathf.Abs(r.Points[i].y - CityLayout.CurbHeight) > 0.05f)
                        g.Strip(r.Points[i - 1], r.Points[i], r.Width * 0.5f + 1f, 0.5f, ConduitWhy.Stair, -1);
            foreach (RealmRock04OB r in L.Landscape04OB) g.Circle(r.Position, Mathf.Max(r.Size.x, r.Size.z) * 0.5f, 0.5f, ConduitWhy.Raised);
            foreach (WildScenery04OC w in L.WildScenery04OC) g.Circle(w.Position, Mathf.Max(w.Size.x, w.Size.z) * 0.5f, 0.4f, ConduitWhy.Raised);
            foreach (WildPatch04OC p in L.WildPatches04OC) g.Rect(p.Area, 0.3f, ConduitWhy.Raised);
            if (L.OpenGardenR2.Width > 1f) g.Rect(L.OpenGardenR2, 0.3f, ConduitWhy.Raised);
            g.Rect(new RectF(-CityLayout.MapHalf, CityLayout.CanalZ - CityLayout.CanalBandHalf, CityLayout.MapHalf, CityLayout.CanalZ + CityLayout.CanalBandHalf), 3f, ConduitWhy.Water);
            LookStreetPlan.StripPlaces strip = LookStreetPlan.Strip(L);
            if (strip != null)
            {
                g.Circle(strip.Door, 0f, 2.5f, ConduitWhy.Life);
                g.Circle(strip.Stand, 0f, 3f, ConduitWhy.Life);
                g.Circle(strip.Player, 0f, 2.5f, ConduitWhy.Life);
                g.Circle(strip.Dancer, 0f, 2.5f, ConduitWhy.Life);
                foreach (Vector3 q in strip.Queue) g.Circle(q, 0f, 1f, ConduitWhy.Life);
            }
            LookStreetPlan.CourtPlaces court = LookStreetPlan.Court(L);
            if (court != null)
            {
                if (court.HasStall) g.Circle(court.Stall, 1.5f, 1f, ConduitWhy.Life);
                if (court.HasBench) g.Circle(court.Bench, 0.5f, 1f, ConduitWhy.Life);
                if (court.HasPlay) g.Circle(court.Play, 2.5f, 0.5f, ConduitWhy.Life);
            }
            if (reserved != null) foreach (WildsLayout.Reserved r in reserved) g.Circle(r.Point, r.Radius, 0.5f, ConduitWhy.Reserved);
            return g;
        }

        private static bool Stair(string model) { return model != null && (model.Contains("stair") || model.Contains("ramp") || model.Contains("door") || model.Contains("portal")); }

        private static float Room(PropKind kind)
        {
            switch (kind)
            {
                case PropKind.Fountain: return 4f;
                case PropKind.Billboard:
                case PropKind.MonorailPillar: return 2.5f;
                case PropKind.Dumpster:
                case PropKind.PicnicTable:
                case PropKind.FoodCart:
                case PropKind.Hoop: return 1.8f;
                default: return 0.9f;
            }
        }

        private static void Spots(Ground g, List<Vector3> points, float need, ConduitWhy why)
        {
            if (points != null) foreach (Vector3 p in points) g.Circle(p, 0f, need, why);
        }

        private static void AddLot(Ground g, Lot lot)
        {
            foreach (Building b in lot.Buildings) g.Rect(b.Footprint, 0.6f, ConduitWhy.House);
            if (lot.Buildings.Count == 0 && lot.Poi == PoiType.None && lot.Use != LotUse.Parking) return;
            g.Circle(lot.Entrance, 0f, 2.2f, ConduitWhy.Door);
            Vector3 f = MathUtil.Flat(lot.Facing);
            // The way in: a walk to a door, or the drive of a car park.
            if (f.sqrMagnitude > 0.01f) g.Strip(lot.Entrance - f.normalized * 2f, lot.Entrance + f.normalized * 13f, lot.Use == LotUse.Parking ? 3.2f : 1.4f, 0.3f, ConduitWhy.Door, -1);
        }

        // ------------------------------------------------------------------ the streets that carry a channel

        /// <summary>True for a paved way of the realm that is wide, level and laid by the city builder as plain paving.</summary>
        private static bool Carries(RealmRoute04OB r)
        {
            if (r == null || r.Width < WideWay || r.Points.Count < 2 || string.IsNullOrEmpty(r.Id)) return false;
            if (r.Id.StartsWith("04o", StringComparison.Ordinal) || r.Id.StartsWith("neighbor-path", StringComparison.Ordinal) || r.Id.StartsWith("r2/", StringComparison.Ordinal)) return false;
            foreach (Vector3 p in r.Points) if (Mathf.Abs(p.y - CityLayout.CurbHeight) > 0.02f) return false;
            return true;
        }

        /// <summary>True when a piece of a way lies along a piece that is already noted (two ways often share a stretch).</summary>
        private static bool Doubled(List<Track> tracks, Vector3 a, Vector3 b, int upTo)
        {
            int n = upTo < 0 ? tracks.Count : upTo;
            for (int t = 0; t < n; t++)
            {
                Track k = tracks[t];
                if (k.Road) continue;
                for (int i = 1; i < k.Points.Count; i++)
                    if (CityLayout.SegmentDistance04OC(a, k.Points[i - 1], k.Points[i]) < 1f && CityLayout.SegmentDistance04OC(b, k.Points[i - 1], k.Points[i]) < 1f) return true;
            }
            return false;
        }

        private static List<Track> Tracks(CityLayout L)
        {
            List<Track> tracks = new List<Track>();
            foreach (RealmRoute04OB r in L.RealmRoutes04OB)
            {
                if (!Carries(r)) continue;
                Track open = null;
                for (int i = 1; i < r.Points.Count; i++)
                {
                    Vector3 a = r.Points[i - 1], b = r.Points[i];
                    if (MathUtil.FlatDistance(a, b) < 0.5f || Doubled(tracks, a, b, -1)) { open = null; continue; }
                    if (open == null)
                    {
                        open = new Track { Width = r.Width, Inset = r.Width * 0.5f - WayInset, Y = WayHeight };
                        open.Points.Add(a);
                        tracks.Add(open);
                    }
                    open.Points.Add(b);
                }
            }
            foreach (RoadEdge e in L.Edges)
            {
                if (e == null || e.Kind == RoadKind.Highway) continue;
                RoadNode na = L.Nodes[e.A], nb = L.Nodes[e.B];
                Vector3 a = MathUtil.Flat(na.Pos), b = MathUtil.Flat(nb.Pos);
                float near = CityLayout.SegmentDistance04OC(Home, a, b);
                bool big = e.Kind == RoadKind.Avenue || e.Kind == RoadKind.Boulevard;
                if (!big && near > HomeReach) continue;
                float length = MathUtil.FlatDistance(a, b);
                if (length < 2f * NodeRoom + 20f) continue;
                Vector3 dir = (b - a) / length;
                Track t = new Track { Width = e.Width, Inset = e.Width * 0.5f - RoadInset, Y = 0f, Road = true, Edge = e };
                t.EndA = (e.AlongX ? na.HalfX : na.HalfZ) + NodeRoom;
                t.EndB = (e.AlongX ? nb.HalfX : nb.HalfZ) + NodeRoom;
                // Roads leave the city: the channel stays inside it.
                float from = 0f, to = length;
                Clip(a, dir, ref from, ref to);
                if (to - from < 20f) continue;
                t.EndA = Mathf.Max(0f, t.EndA - from);
                t.EndB = Mathf.Max(0f, t.EndB - (length - to));
                t.Points.Add(a + dir * from);
                t.Points.Add(a + dir * to);
                tracks.Add(t);
            }
            return tracks;
        }

        /// <summary>Cuts a straight road to the square of the city.</summary>
        private static void Clip(Vector3 a, Vector3 dir, ref float from, ref float to)
        {
            for (int axis = 0; axis < 2; axis++)
            {
                float p = axis == 0 ? a.x : a.z, d = axis == 0 ? dir.x : dir.z;
                if (Mathf.Abs(d) < 1e-4f)
                {
                    if (Mathf.Abs(p) > CityReach) to = from;
                    continue;
                }
                float t0 = (-CityReach - p) / d, t1 = (CityReach - p) / d;
                from = Mathf.Max(from, Mathf.Min(t0, t1));
                to = Mathf.Min(to, Mathf.Max(t0, t1));
            }
        }

        // ------------------------------------------------------------------ the plan

        /// <summary>The conduits of a city. The reserved places (other makers' hidden places) may be null.</summary>
        public static ConduitLayout Plan(CityLayout L, IList<WildsLayout.Reserved> reserved)
        {
            ConduitLayout plan = new ConduitLayout();
            if (L == null) return plan;
            List<Track> tracks = Tracks(L);
            Ground ground = Survey(L, tracks, reserved);
            Roses(L, tracks, ground, plan);
            // A channel ends at the rim of a rose.
            foreach (ConduitRose rose in plan.Roses) ground.Circle(rose.Centre, rose.Radius, 0.2f, ConduitWhy.Reserved);
            List<ConduitRun> left = new List<ConduitRun>(), right = new List<ConduitRun>();
            for (int t = 0; t < tracks.Count; t++)
            {
                Track track = tracks[t];
                // The light runs toward the giant crystal of the land.
                Vector3 first = track.Points[0], last = track.Points[track.Points.Count - 1], middle = (first + last) * 0.5f;
                if (Vector3.Dot(MathUtil.Flat(last - first), MathUtil.Flat(FlowsTo(middle) - middle)) < 0f)
                {
                    track.Points.Reverse();
                    float swap = track.EndA; track.EndA = track.EndB; track.EndB = swap;
                }
                left.Clear();
                right.Clear();
                float l = Lay(L, ground, track, t, -1f, left), r = Lay(L, ground, track, t, 1f, right);
                // One side only. A tie goes to the side that faces home.
                bool takeRight = r > l + 1f || (Mathf.Abs(r - l) <= 1f && FacesHome(track, 1f));
                plan.Runs.AddRange(takeRight ? right : left);
                plan.Length += takeRight ? r : l;
            }
            Risers(L, ground, plan);
            Sights(L, plan);
            return plan;
        }

        private static bool FacesHome(Track track, float side)
        {
            Vector3 a = track.Points[0], b = track.Points[1], dir = MathUtil.Flat(b - a).normalized;
            Vector3 across = MathUtil.RightOf(dir) * side;
            return Vector3.Dot(across, MathUtil.Flat(Home - (a + b) * 0.5f)) > 0f;
        }

        /// <summary>Lays the channel of one street on one side and returns how many metres of it are free.</summary>
        private static float Lay(CityLayout L, Ground ground, Track track, int id, float side, List<ConduitRun> runs)
        {
            int n = track.Points.Count;
            Vector3[] across = new Vector3[n], at = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                Vector3 before = i > 0 ? MathUtil.RightOf(MathUtil.Flat(track.Points[i] - track.Points[i - 1]).normalized) * side : Vector3.zero;
                Vector3 after = i < n - 1 ? MathUtil.RightOf(MathUtil.Flat(track.Points[i + 1] - track.Points[i]).normalized) * side : Vector3.zero;
                if (i == 0) before = after;
                if (i == n - 1) after = before;
                Vector3 mid = before + after;
                // A hairpin has no mitre: the channel simply ends there.
                mid = mid.sqrMagnitude > 0.05f ? mid.normalized : before;
                float scale = 1f / Mathf.Max(0.5f, Vector3.Dot(mid, before));
                across[i] = mid * scale;
                at[i] = MathUtil.Flat(track.Points[i]) + across[i] * track.Inset + Vector3.up * track.Y;
            }
            float total = 0f, done = 0f, whole = 0f;
            for (int i = 1; i < n; i++) whole += MathUtil.FlatDistance(at[i - 1], at[i]);
            List<ConduitRun> piece = new List<ConduitRun>();
            bool carry = false;
            for (int i = 1; i < n; i++)
            {
                Vector3 a = at[i - 1], b = at[i];
                float length = MathUtil.FlatDistance(a, b);
                if (length < 0.2f) { carry = false; continue; }
                Vector3 dir = (b - a) / length, flat = MathUtil.RightOf(dir) * side;
                int steps = Mathf.Max(1, Mathf.CeilToInt(length / Step));
                float open = -1f;
                piece.Clear();
                for (int k = 0; k <= steps + 1; k++)
                {
                    float d = Mathf.Min(length, k * (length / steps));
                    bool free = k <= steps;
                    if (free && track.Road && (done + d < track.EndA || done + d > whole - track.EndB)) free = false;
                    if (free)
                    {
                        Vector3 p = a + dir * d;
                        free = ground.Blocked(p.x, p.z, Width * 0.5f + 0.05f, id, track.Road) == ConduitWhy.None;
                    }
                    if (free) { if (open < 0f) open = d; continue; }
                    if (open < 0f) continue;
                    float end = Mathf.Min(length, (k - 1) * (length / steps));
                    bool joinsBefore = open <= 0.001f && carry, reachesEnd = end >= length - 0.001f && i < n - 1;
                    if (end - open >= Shortest || ((joinsBefore || reachesEnd) && end - open >= 2.5f))
                        piece.Add(new ConduitRun
                        {
                            A = a + dir * open, B = a + dir * end, SideA = flat, SideB = flat, CapA = true, CapB = true,
                            Family = FamilyAt(a + dir * ((open + end) * 0.5f)), Road = track.Road, Along = done + open, Track = id
                        });
                    open = -1f;
                }
                // Join across the bend when the piece before reached it and this one starts at it.
                if (piece.Count > 0 && carry && runs.Count > 0 && MathUtil.FlatDistance(piece[0].A, a) < 0.001f)
                {
                    ConduitRun prev = runs[runs.Count - 1], next = piece[0];
                    prev.CapB = false; prev.SideB = across[i - 1];
                    next.CapA = false; next.SideA = across[i - 1];
                    next.Family = prev.Family;
                    runs[runs.Count - 1] = prev;
                    piece[0] = next;
                }
                carry = piece.Count > 0 && MathUtil.FlatDistance(piece[piece.Count - 1].B, b) < 0.001f;
                foreach (ConduitRun run in piece) total += Split(run, runs);
                done += length;
            }
            return total;
        }

        /// <summary>Adds a piece, cut into lengths the eye and the culling can handle, and returns its length.</summary>
        private static float Split(ConduitRun run, List<ConduitRun> runs)
        {
            float length = MathUtil.FlatDistance(run.A, run.B);
            int parts = Mathf.Max(1, Mathf.CeilToInt(length / Longest));
            Vector3 flat = MathUtil.RightOf((run.B - run.A).normalized) * Mathf.Sign(Vector3.Dot(MathUtil.RightOf((run.B - run.A).normalized), run.SideA));
            for (int i = 0; i < parts; i++)
            {
                ConduitRun part = run;
                part.A = Vector3.Lerp(run.A, run.B, i / (float)parts);
                part.B = Vector3.Lerp(run.A, run.B, (i + 1) / (float)parts);
                part.Along = run.Along + length * i / parts;
                if (i > 0) { part.CapA = false; part.SideA = flat; }
                if (i < parts - 1) { part.CapB = false; part.SideB = flat; }
                runs.Add(part);
            }
            return length;
        }

        // ------------------------------------------------------------------ floor roses

        private struct Meet
        {
            public Vector3 At;
            public int Arms;
            public float Narrow;
            public bool Road;
        }

        /// <summary>Roses lie where three or more wide ways or big roads meet, the ones nearest home first.</summary>
        private static void Roses(CityLayout L, List<Track> tracks, Ground ground, ConduitLayout plan)
        {
            List<Meet> meets = new List<Meet>();
            foreach (Track t in tracks)
            {
                if (t.Road) continue;
                for (int i = 0; i < t.Points.Count; i++)
                {
                    int arms = i == 0 || i == t.Points.Count - 1 ? 1 : 2, found = -1;
                    for (int m = 0; m < meets.Count; m++)
                        if (!meets[m].Road && MathUtil.FlatDistance(meets[m].At, t.Points[i]) < 1.5f) { found = m; break; }
                    if (found < 0) { meets.Add(new Meet { At = MathUtil.Flat(t.Points[i]) + Vector3.up * WayHeight, Arms = arms, Narrow = t.Width }); continue; }
                    Meet meet = meets[found];
                    meet.Arms += arms;
                    meet.Narrow = Mathf.Min(meet.Narrow, t.Width);
                    meets[found] = meet;
                }
            }
            // A way that ends on the middle of another one makes a meeting too.
            for (int m = 0; m < meets.Count; m++)
            {
                if (meets[m].Arms != 1) continue;
                foreach (Track t in tracks)
                {
                    if (t.Road) continue;
                    for (int i = 1; i < t.Points.Count; i++)
                    {
                        Vector3 a = t.Points[i - 1], b = t.Points[i];
                        if (MathUtil.FlatDistance(a, meets[m].At) < 1.5f || MathUtil.FlatDistance(b, meets[m].At) < 1.5f) continue;
                        if (CityLayout.SegmentDistance04OC(meets[m].At, a, b) > 0.8f) continue;
                        Meet meet = meets[m];
                        meet.Arms += 2;
                        meet.Narrow = Mathf.Min(meet.Narrow, t.Width);
                        meets[m] = meet;
                    }
                }
            }
            foreach (RoadNode n in L.Nodes)
            {
                int big = 0, near = 0;
                foreach (int id in n.Edges)
                {
                    RoadEdge e = id >= 0 && id < L.Edges.Count ? L.Edges[id] : null;
                    if (e == null) continue;
                    if (e.Kind == RoadKind.Avenue || e.Kind == RoadKind.Boulevard) big++;
                    else if (e.Kind != RoadKind.Highway && MathUtil.FlatDistance(n.Pos, Home) < HomeReach + 20f) near++;
                }
                if (big + near < 3 || Mathf.Max(Mathf.Abs(n.Pos.x), Mathf.Abs(n.Pos.z)) > CityReach) continue;
                meets.Add(new Meet { At = MathUtil.Flat(n.Pos), Arms = big + near, Narrow = 2f * Mathf.Min(n.HalfX, n.HalfZ) + 3f, Road = true });
            }
            meets.Sort((x, y) => MathUtil.FlatSqrDistance(x.At, Home).CompareTo(MathUtil.FlatSqrDistance(y.At, Home)));
            foreach (Meet meet in meets)
            {
                if (plan.Roses.Count >= MostRoses) break;
                if (meet.Arms < 3) continue;
                // 4 to 7 metres across, always a metre inside the narrowest way that reaches it.
                float radius = Mathf.Clamp(meet.Narrow * 0.5f - 1f, 2f, 3.5f);
                if (meet.Narrow * 0.5f - 0.4f < radius) continue;
                bool taken = false;
                foreach (ConduitRose other in plan.Roses) if (MathUtil.FlatDistance(other.Centre, meet.At) < RoseApart) taken = true;
                if (taken || !RoseFree(ground, meet, radius)) continue;
                plan.Roses.Add(new ConduitRose
                {
                    Centre = meet.At, Radius = radius, Family = FamilyAt(meet.At), Road = meet.Road,
                    Turn = MathUtil.Hash01(Mathf.RoundToInt(meet.At.x * 3f), Mathf.RoundToInt(meet.At.z * 3f)) * Mathf.PI * 0.25f
                });
            }
        }

        private static bool RoseFree(Ground ground, Meet meet, float radius)
        {
            for (int ring = 0; ring < 3; ring++)
                for (int i = 0; i < (ring == 0 ? 1 : 12); i++)
                {
                    float a = i * Mathf.PI / 6f, r = radius * ring * 0.5f;
                    ConduitWhy why = ground.Blocked(meet.At.x + Mathf.Cos(a) * r, meet.At.z + Mathf.Sin(a) * r, 0.1f);
                    // A rose lies in the middle of its ways or of its crossing: those are the ground it is made for.
                    if (why == ConduitWhy.None || why == ConduitWhy.Way || (meet.Road && (why == ConduitWhy.Node || why == ConduitWhy.Road))) continue;
                    return false;
                }
            return true;
        }

        // ------------------------------------------------------------------ risers

        /// <summary>Risers stand on house fronts that look at a channel, well apart, never at a door.</summary>
        private static void Risers(CityLayout L, Ground ground, ConduitLayout plan)
        {
            List<Building> houses = new List<Building>();
            foreach (Block b in L.Blocks) foreach (Lot lot in b.Lots) if (!lot.CustomBuilt) houses.AddRange(lot.Buildings);
            houses.AddRange(L.RealmBuildings04OB);
            List<ConduitRiser> found = new List<ConduitRiser>();
            foreach (ConduitRun run in plan.Runs)
            {
                float length = MathUtil.FlatDistance(run.A, run.B);
                if (length < 8f) continue;
                Vector3 mid = (run.A + run.B) * 0.5f;
                Building best = null;
                float near = 16f;
                foreach (Building h in houses)
                {
                    if (h.Height < 6f || h.Footprint.Width < 7f || h.Footprint.Depth < 7f) continue;
                    float d = Outside(h.Footprint, mid);
                    if (d < 1.5f || d >= near) continue;
                    near = d;
                    best = h;
                }
                if (best == null) continue;
                RectF f = best.Footprint;
                // The face of the wall that looks at the channel, and a spot on it a quarter along, away from the corners.
                Vector3 outward;
                Vector3 foot;
                float dx = Mathf.Max(f.X0 - mid.x, mid.x - f.X1), dz = Mathf.Max(f.Z0 - mid.z, mid.z - f.Z1);
                int pick = (MathUtil.Hash(Mathf.RoundToInt(f.CenterX), Mathf.RoundToInt(f.CenterZ)) & 1) == 0 ? 1 : 3;
                if (dx > dz)
                {
                    outward = mid.x > f.X1 ? Vector3.right : Vector3.left;
                    foot = new Vector3(mid.x > f.X1 ? f.X1 : f.X0, 0f, Mathf.Lerp(f.Z0, f.Z1, pick * 0.25f));
                }
                else
                {
                    outward = mid.z > f.Z1 ? Vector3.forward : Vector3.back;
                    foot = new Vector3(Mathf.Lerp(f.X0, f.X1, pick * 0.25f), 0f, mid.z > f.Z1 ? f.Z1 : f.Z0);
                }
                Vector3 stand = foot + outward * 0.6f;
                if (ground.Blocked(stand.x, stand.z, 1.2f, -1, false, ConduitWhy.House) != ConduitWhy.None) continue;
                bool taken = false;
                foreach (Building h in houses) if (h != best && h.Footprint.Inset(-0.8f).Contains(stand)) taken = true;
                foreach (ConduitRiser other in found) if (MathUtil.FlatDistance(other.Foot, foot) < 26f) taken = true;
                if (taken) continue;
                found.Add(new ConduitRiser { Foot = foot, Out = outward, Height = Mathf.Clamp(best.Height * 0.45f, 3.2f, 5.2f), Family = FamilyAt(foot) });
            }
            found.Sort((x, y) => MathUtil.FlatSqrDistance(x.Foot, Home).CompareTo(MathUtil.FlatSqrDistance(y.Foot, Home)));
            for (int i = 0; i < found.Count && i < MostRisers; i++) plan.Risers.Add(found[i]);
        }

        /// <summary>The distance from a point to a footprint (zero inside).</summary>
        private static float Outside(RectF r, Vector3 p)
        {
            float ox = Mathf.Max(0f, Mathf.Max(r.X0 - p.x, p.x - r.X1)), oz = Mathf.Max(0f, Mathf.Max(r.Z0 - p.z, p.z - r.Z1));
            return Mathf.Sqrt(ox * ox + oz * oz);
        }

        // ------------------------------------------------------------------ the three best places to look

        private static void Sights(CityLayout L, ConduitLayout plan)
        {
            // 1. The rose nearest home, seen along the ways that reach it.
            if (plan.Roses.Count > 0)
            {
                ConduitRose rose = plan.Roses[0];
                Vector3 to = MathUtil.Flat(FlowsTo(rose.Centre) - rose.Centre).normalized;
                plan.Sights.Add(new ConduitSight { Name = "Floor rose near home", Stand = rose.Centre - to * (rose.Radius + 5f), Look = rose.Centre });
            }
            // 2. The longest channel within 200 m of home, from its start along the flow.
            int longest = -1;
            float most = 0f;
            for (int i = 0; i < plan.Runs.Count; i++)
            {
                float d = MathUtil.FlatDistance(plan.Runs[i].A, plan.Runs[i].B);
                if (d <= most || MathUtil.FlatDistance(plan.Runs[i].A, Home) > 200f) continue;
                most = d;
                longest = i;
            }
            if (longest >= 0)
            {
                ConduitRun run = plan.Runs[longest];
                Vector3 dir = (run.B - run.A).normalized;
                plan.Sights.Add(new ConduitSight { Name = "Long channel near home", Stand = run.A - dir * 3f - run.SideA.normalized * 1.6f, Look = Vector3.Lerp(run.A, run.B, 0.6f) });
            }
            // 3. The riser nearest home, from the street side.
            if (plan.Risers.Count > 0)
            {
                ConduitRiser riser = plan.Risers[0];
                plan.Sights.Add(new ConduitSight { Name = "Riser on a house front", Stand = riser.Foot + riser.Out * 7f + MathUtil.RightOf(riser.Out) * 2.5f, Look = riser.Foot + Vector3.up * (riser.Height * 0.6f) });
            }
        }
    }
}
