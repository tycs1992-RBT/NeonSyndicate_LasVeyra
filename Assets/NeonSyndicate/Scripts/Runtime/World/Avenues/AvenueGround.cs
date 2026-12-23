using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Why a piece of ground is not free.</summary>
    public enum AvenueWhy { None, Edge, Road, Path, Walk, House, Door, Place, Parking, Prop, Loot, Garden, Fort, Rock, Hill, Life, Water, Scene }

    /// <summary>
    /// Everything in the city that small scenery must keep away from, sorted into squares so a question costs almost nothing.
    /// Each entry has its shape and the distance it wants. Pure maths.
    /// </summary>
    public sealed class AvenueGround
    {
        /// <summary>The largest room a question may ask for, and how far the system reaches from the middle of the city.</summary>
        public const float MostRoom = 5f, Reach = 1000f;
        /// <summary>Distances: doors, shops, quest places, loot, parking places and existing props; roads.</summary>
        public const float DoorRoom = 7f, RoadRoom = 2.5f, PathRoom = 0.5f;
        private const float Cell = 20f;
        private const int Size = 104;

        private struct Keep
        {
            public byte Shape;
            public float X0, Z0, X1, Z1, R, Need;
            public AvenueWhy Why;
        }

        private readonly List<Keep> _keeps = new List<Keep>(12000);
        private readonly List<int>[] _cells = new List<int>[Size * Size];

        /// <summary>How many things are noted.</summary>
        public int Count { get { return _keeps.Count; } }

        private static int Index(float v) { return Mathf.Clamp(Mathf.FloorToInt((v + Size * Cell * 0.5f) / Cell), 0, Size - 1); }

        private void Add(Keep k)
        {
            float g = k.R + k.Need + MostRoom;
            float x0 = Mathf.Min(k.X0, k.X1) - g, x1 = Mathf.Max(k.X0, k.X1) + g, z0 = Mathf.Min(k.Z0, k.Z1) - g, z1 = Mathf.Max(k.Z0, k.Z1) + g;
            float edge = Size * Cell * 0.5f;
            if (x1 < -edge || z1 < -edge || x0 > edge || z0 > edge) return;
            int id = _keeps.Count;
            _keeps.Add(k);
            int i0 = Index(x0), i1 = Index(x1), j0 = Index(z0), j1 = Index(z1);
            for (int i = i0; i <= i1; i++)
                for (int j = j0; j <= j1; j++)
                {
                    float cx = (i + 0.5f) * Cell - edge, cz = (j + 0.5f) * Cell - edge;
                    if (Distance(ref k, cx, cz) > k.Need + MostRoom + Cell * 0.72f) continue;
                    List<int> list = _cells[i * Size + j];
                    if (list == null) _cells[i * Size + j] = list = new List<int>(8);
                    list.Add(id);
                }
        }

        /// <summary>A round thing.</summary>
        public void Circle(Vector3 p, float radius, float need, AvenueWhy why) { Add(new Keep { Shape = 0, X0 = p.x, Z0 = p.z, X1 = p.x, Z1 = p.z, R = radius, Need = need, Why = why }); }

        /// <summary>A straight strip: a road, a paved way, a line people walk along.</summary>
        public void Line(Vector3 a, Vector3 b, float half, float need, AvenueWhy why) { Add(new Keep { Shape = 1, X0 = a.x, Z0 = a.z, X1 = b.x, Z1 = b.z, R = half, Need = need, Why = why }); }

        /// <summary>A house, a lot or a garden.</summary>
        public void Rect(RectF r, float need, AvenueWhy why) { Add(new Keep { Shape = 2, X0 = r.X0, Z0 = r.Z0, X1 = r.X1, Z1 = r.Z1, R = 0f, Need = need, Why = why }); }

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

        /// <summary>What stands against a piece of this radius at a point, or None when the ground is free.</summary>
        public AvenueWhy Blocked(float x, float z, float room)
        {
            if (Mathf.Abs(x) > Reach - room || Mathf.Abs(z) > Reach - room) return AvenueWhy.Edge;
            List<int> list = _cells[Index(x) * Size + Index(z)];
            if (list == null) return AvenueWhy.None;
            for (int i = 0; i < list.Count; i++)
            {
                Keep k = _keeps[list[i]];
                if (Distance(ref k, x, z) < k.Need + room) return k.Why;
            }
            return AvenueWhy.None;
        }

        /// <summary>True when nothing noted is too near for a piece of this size.</summary>
        public bool Free(float x, float z, float room) { return Blocked(x, z, room) == AvenueWhy.None; }

        /// <summary>The distance from a point to the nearest edge of one kind of thing, up to about ten metres (else a large number).</summary>
        public float To(float x, float z, AvenueWhy why)
        {
            float best = 1000f;
            List<int> list = _cells[Index(x) * Size + Index(z)];
            if (list == null) return best;
            for (int i = 0; i < list.Count; i++)
            {
                Keep k = _keeps[list[i]];
                if (k.Why == why) best = Mathf.Min(best, Distance(ref k, x, z));
            }
            return best;
        }

        // ------------------------------------------------------------------ the city

        /// <summary>Notes everything a finished city already uses. The wilds and the extra places may be null.</summary>
        public static AvenueGround Of(CityLayout L, WildsPlan wilds, IList<WildsLayout.Reserved> extra)
        {
            AvenueGround g = new AvenueGround();
            foreach (RoadEdge e in L.Edges) g.Line(L.Nodes[e.A].Pos, L.Nodes[e.B].Pos, e.Width * 0.5f, RoadRoom, AvenueWhy.Road);
            HashSet<int> crossings = new HashSet<int>();
            foreach (RoadEdge e in L.Edges) { crossings.Add(e.A); crossings.Add(e.B); }
            foreach (RoadNode n in L.Nodes)
                if (crossings.Contains(n.Id)) g.Rect(new RectF(n.Pos.x - n.HalfX, n.Pos.z - n.HalfZ, n.Pos.x + n.HalfX, n.Pos.z + n.HalfZ), RoadRoom, AvenueWhy.Road);
            foreach (RealmRoute04OB r in L.RealmRoutes04OB)
                for (int i = 1; i < r.Points.Count; i++) g.Line(r.Points[i - 1], r.Points[i], r.Width * 0.5f, PathRoom, AvenueWhy.Path);
            foreach (WalkLink w in L.WalkLinks) g.Line(L.WalkNodes[w.A].Pos, L.WalkNodes[w.B].Pos, 0.9f, 0.6f, AvenueWhy.Walk);
            foreach (Block b in L.Blocks) foreach (Lot lot in b.Lots) g.AddLot(lot, 0.9f);
            foreach (Lot lot in L.DesertLots) { g.AddLot(lot, 4f); g.Rect(lot.Area, 2f, AvenueWhy.House); }
            foreach (Poi p in L.Pois)
            {
                g.Circle(p.Position, 0f, DoorRoom, AvenueWhy.Door);
                Vector3 f = MathUtil.Flat(p.Facing);
                if (f.sqrMagnitude > 0.01f) g.Line(p.Position, p.Position + f.normalized * 12f, 1.2f, 1f, AvenueWhy.Door);
                // A blue ring of the garage may need a place for a whole car near these doors.
                if (p.Type == PoiType.Safehouse || p.Type == PoiType.Garage || p.Type == PoiType.Motel) g.Circle(p.Position + f.normalized * 10f, 11f, 2f, AvenueWhy.Door);
            }
            foreach (SpecialSite s in L.Sites) g.Circle(s.Position, s.Radius, DoorRoom, AvenueWhy.Place);
            foreach (PropSpot p in L.Props) g.Circle(p.Pos, 0f, DoorRoom, AvenueWhy.Prop);
            g.Spots(L.ParkingSpots, DoorRoom, AvenueWhy.Parking);
            g.Spots(L.PickupSpots, DoorRoom, AvenueWhy.Loot);
            g.Spots(L.DataChipSpots, DoorRoom, AvenueWhy.Loot);
            g.Spots(L.CrystalShardSpots, DoorRoom, AvenueWhy.Loot);
            g.Spots(L.SpellStoneSpots, DoorRoom, AvenueWhy.Place);
            g.Spots(L.CreatureSpots, DoorRoom + 5f, AvenueWhy.Place);
            g.Spots(L.RadioMastSpots, DoorRoom, AvenueWhy.Place);
            g.Spots(L.StreetLampSpots, DoorRoom, AvenueWhy.Prop);
            g.Spots(L.TreeSpots, 3f, AvenueWhy.Prop);
            foreach (StuntJumpDef j in L.StuntJumps)
            {
                Vector3 way = MathUtil.DirFromYaw(j.Yaw);
                g.Line(j.Position - way * 40f, j.Position + way * 60f, 4f, 3f, AvenueWhy.Place);
            }
            foreach (LootChestSite c in LootWorldLayout.Chests(L, L.Seed)) g.Circle(c.Pos, 0f, DoorRoom, AvenueWhy.Loot);
            foreach (LootCacheSite c in LootWorldLayout.Caches(L, L.Seed)) g.Circle(c.Pos, 0f, DoorRoom, AvenueWhy.Loot);
            foreach (InteriorSite s in InteriorRules.Select(L, null)) { g.Circle(s.Door, 0f, DoorRoom, AvenueWhy.Door); g.Circle(s.Outside, 0f, DoorRoom, AvenueWhy.Door); }
            if (L.OpenGardenR2.Width > 1f) g.Rect(L.OpenGardenR2, 3f, AvenueWhy.Garden);
            if (L.GothicHeartH3)
            {
                foreach (ArtPlacementH2 a in GothicHeartH3.CourtPlan(L)) g.Circle(a.Position, 5f, 1.5f, AvenueWhy.Place);
                foreach (ArtPlacementH2 a in GothicHeartH3.RegionalPlan(L)) g.Circle(a.Position, 7f, 1.5f, AvenueWhy.Place);
            }
            g.Circle(L.RealmCourt04OB, 12f, 2f, AvenueWhy.Place);
            foreach (RealmRock04OB r in L.Landscape04OB) g.Circle(r.Position, Mathf.Max(r.Size.x, r.Size.z) * 0.5f, 1.5f, AvenueWhy.Rock);
            foreach (WildScenery04OC w in L.WildScenery04OC) g.Circle(w.Position, Mathf.Max(w.Size.x, w.Size.z) * 0.5f, 1.2f, AvenueWhy.Rock);
            foreach (WildPatch04OC p in L.WildPatches04OC) g.Rect(p.Area.Inset(Mathf.Min(3f, Mathf.Min(p.Area.Width, p.Area.Depth) * 0.2f)), 0f, AvenueWhy.Hill);
            g.AddCanal(L);
            g.AddLife(L, wilds);
            // The six forts that can stand near the ring, and the home base.
            foreach (Vector3 fort in Forts) g.Circle(fort, 70f, 12f, AvenueWhy.Fort);
            foreach (Vector3 fight in Fights) g.Circle(fight, 6f, 3f, AvenueWhy.Place);
            if (wilds != null)
            {
                foreach (WildSite s in wilds.Sites) g.Circle(s.Center, s.Radius, 8f, AvenueWhy.Place);
                foreach (WildPiece p in wilds.Pieces)
                    if (Mathf.Abs(p.Position.x) < Reach + 20f && Mathf.Abs(p.Position.z) < Reach + 20f) g.Circle(p.Position, Mathf.Max(p.Size.x, p.Size.z) * 0.5f, 0.8f, AvenueWhy.Rock);
            }
            if (extra != null) foreach (WildsLayout.Reserved r in extra) g.Circle(r.Point, Mathf.Max(0f, r.Radius - DoorRoom), DoorRoom, AvenueWhy.Place);
            return g;
        }

        private static readonly Vector3[] Forts =
        {
            new Vector3(1120f, 0f, -740f), new Vector3(-1148f, 0f, -774f), new Vector3(1190f, 0f, 450f), new Vector3(-908f, 0f, -1108f), new Vector3(-1072f, 0f, 480f), new Vector3(1116f, 0f, -452f)
        };

        /// <summary>The places of the three rampages in the gang streets.</summary>
        private static readonly Vector3[] Fights = { new Vector3(-662f, 0f, -485f), new Vector3(645f, 0f, -102f), new Vector3(-646f, 0f, 570f) };

        private void Spots(List<Vector3> list, float need, AvenueWhy why) { for (int i = 0; i < list.Count; i++) Circle(list[i], 0f, need, why); }

        private void AddLot(Lot lot, float wall)
        {
            foreach (Building b in lot.Buildings) Rect(b.Footprint, wall, AvenueWhy.House);
            if (lot.Buildings.Count == 0 && lot.Poi == PoiType.None) return;
            Circle(lot.Entrance, 0f, DoorRoom, AvenueWhy.Door);
            Vector3 f = MathUtil.Flat(lot.Facing);
            if (f.sqrMagnitude > 0.01f) Line(lot.Entrance, lot.Entrance + f.normalized * 13f, 1.5f, 1f, AvenueWhy.Door);
        }

        private void AddCanal(CityLayout L)
        {
            foreach (RoadEdge e in L.Edges)
                if (e.HasBridge) { Rect(new RectF(-1040f, -560f - 11f, 1040f, -560f + 11f), 2.5f, AvenueWhy.Water); return; }
        }

        /// <summary>The road stops, the Strip and the court of the street life.</summary>
        private void AddLife(CityLayout L, WildsPlan wilds)
        {
            foreach (LookRoadStop s in LookRoadPlan.Plan(L, wilds, null)) Circle(s.Position, LookRoadPlan.Room, 3f, AvenueWhy.Life);
            LookStreetPlan.StripPlaces p = LookStreetPlan.Strip(L);
            if (p != null)
            {
                Circle(p.Door, 0f, DoorRoom, AvenueWhy.Life);
                Circle(p.Guard, 0f, DoorRoom, AvenueWhy.Life);
                Circle(p.Player, 0f, DoorRoom + 2f, AvenueWhy.Life);
                Circle(p.Dancer, 0f, DoorRoom + 2f, AvenueWhy.Life);
                Circle(p.Stand, 0f, DoorRoom, AvenueWhy.Life);
                Circle(p.Return, 0f, DoorRoom, AvenueWhy.Life);
                foreach (Vector3 q in p.Queue) Circle(q, 0f, DoorRoom, AvenueWhy.Life);
                Line(new Vector3(p.LaneOut, 0f, p.LaneFrom - 12f), new Vector3(p.LaneOut, 0f, p.LaneTo + 12f), 1.6f, RoadRoom, AvenueWhy.Road);
                Line(new Vector3(p.LaneBack, 0f, p.LaneFrom - 12f), new Vector3(p.LaneBack, 0f, p.LaneTo + 12f), 1.6f, RoadRoom, AvenueWhy.Road);
            }
            LookStreetPlan.CourtPlaces c = LookStreetPlan.Court(L);
            if (c.HasStall) Circle(c.Stall, 1.5f, DoorRoom, AvenueWhy.Life);
            if (c.HasBench) Circle(c.Bench, 0.5f, DoorRoom, AvenueWhy.Life);
            if (c.HasPlay) Circle(c.Play, 2.5f, DoorRoom, AvenueWhy.Life);
            foreach (Vector3 q in c.Sweep) Circle(q, 0.5f, 2f, AvenueWhy.Life);
        }
    }
}
