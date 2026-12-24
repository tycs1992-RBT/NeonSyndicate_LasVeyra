using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The start of the game asks more than a million times how far the open ground is from the nearest house, road, path,
    /// lamp or hidden thing. WildClearance04OC looks at everything in the city for each question; this grid only looks at what
    /// stands close by and gives the same height (about 45 seconds less on the loading picture).
    /// </summary>
    public sealed partial class CityLayout
    {
        /// <summary>Something that keeps the ground around it flat: a box, a line or a point, and how wide the flat border is.</summary>
        private struct WildKeeper
        {
            public byte Kind;
            public RectF Box;
            public Vector3 A, B;
            public float Margin;
        }

        /// <summary>Hills never ask farther than this (a hill of 5.28 m needs 24 m of room).</summary>
        private const float WildReach = 24f;
        private const float WildCell = 32f;
        private Dictionary<long, List<WildKeeper>> _wildIndex;
        private int _wildStamp;
        private readonly object _wildLock = new object();

        /// <summary>The same as WildClearance04OC while something is nearer than WildReach, and at least WildReach otherwise.</summary>
        public float WildClearanceNear(Vector3 point)
        {
            if (Mathf.Abs(point.z - CanalZ) < CanalBandHalf + 10f) return 0f;
            List<WildKeeper> near;
            if (!WildGrid().TryGetValue(WildKey(Mathf.FloorToInt(point.x / WildCell), Mathf.FloorToInt(point.z / WildCell)), out near)) return 80f;
            float clearance = 80f;
            for (int i = 0; i < near.Count; i++)
            {
                WildKeeper k = near[i];
                float d = k.Kind == 0 ? RectDistance04OC(k.Box, point) : k.Kind == 1 ? SegmentDistance04OC(point, k.A, k.B) : MathUtil.FlatDistance(k.A, point);
                clearance = Mathf.Min(clearance, d - k.Margin);
            }
            return Mathf.Max(0f, clearance);
        }

        private static long WildKey(int x, int z) { return ((long)x << 32) ^ (uint)z; }

        private Dictionary<long, List<WildKeeper>> WildGrid()
        {
            int stamp = Blocks.Count + 31 * (DesertLots.Count + 31 * (Edges.Count + 31 * (RealmRoutes04OB.Count + 31 * (Sites.Count + 31 * (Props.Count + 31 * (DataChipSpots.Count
                + CrystalShardSpots.Count + SpellStoneSpots.Count + CreatureSpots.Count + PickupSpots.Count + ParkingSpots.Count + RadioMastSpots.Count))))));
            Dictionary<long, List<WildKeeper>> grid = _wildIndex;
            if (grid != null && stamp == _wildStamp) return grid;
            lock (_wildLock)
            {
                if (_wildIndex != null && stamp == _wildStamp) return _wildIndex;
                grid = new Dictionary<long, List<WildKeeper>>();
                foreach (Block block in Blocks) foreach (Lot lot in block.Lots) foreach (Building b in lot.Buildings) KeepBox(grid, b.Footprint, 4f);
                foreach (Lot lot in DesertLots) foreach (Building b in lot.Buildings) KeepBox(grid, b.Footprint, 5f);
                foreach (RoadEdge e in Edges) KeepBox(grid, EdgeRect(e), 5f);
                foreach (RealmRoute04OB route in RealmRoutes04OB)
                    for (int i = 1; i < route.Points.Count; i++) Keep(grid, new WildKeeper { Kind = 1, A = route.Points[i - 1], B = route.Points[i], Margin = route.Width * .5f + 3f });
                foreach (Vector3 center in new[] { RealmThreshold04OB, RealmChallenge04OC, AzureGlade04OC }) KeepPoint(grid, center, 23f);
                foreach (List<Vector3> list in new[] { DataChipSpots, CrystalShardSpots, SpellStoneSpots, CreatureSpots, PickupSpots, ParkingSpots, RadioMastSpots })
                    foreach (Vector3 p in list) KeepPoint(grid, p, 5f);
                foreach (SpecialSite site in Sites) KeepPoint(grid, site.Position, site.Radius + 8f);
                foreach (PropSpot prop in Props) KeepPoint(grid, prop.Pos, 3f);
                _wildStamp = stamp;
                _wildIndex = grid;
                return grid;
            }
        }

        private static void KeepBox(Dictionary<long, List<WildKeeper>> grid, RectF box, float margin) { Keep(grid, new WildKeeper { Box = box, Margin = margin }); }

        private static void KeepPoint(Dictionary<long, List<WildKeeper>> grid, Vector3 at, float margin) { Keep(grid, new WildKeeper { Kind = 2, A = at, B = at, Margin = margin }); }

        /// <summary>Notes the keeper in every cell from which it could be nearer than WildReach.</summary>
        private static void Keep(Dictionary<long, List<WildKeeper>> grid, WildKeeper k)
        {
            float reach = WildReach + k.Margin;
            float x0 = (k.Kind == 0 ? Mathf.Min(k.Box.X0, k.Box.X1) : Mathf.Min(k.A.x, k.B.x)) - reach, x1 = (k.Kind == 0 ? Mathf.Max(k.Box.X0, k.Box.X1) : Mathf.Max(k.A.x, k.B.x)) + reach;
            float z0 = (k.Kind == 0 ? Mathf.Min(k.Box.Z0, k.Box.Z1) : Mathf.Min(k.A.z, k.B.z)) - reach, z1 = (k.Kind == 0 ? Mathf.Max(k.Box.Z0, k.Box.Z1) : Mathf.Max(k.A.z, k.B.z)) + reach;
            for (int x = Mathf.FloorToInt(x0 / WildCell); x <= Mathf.FloorToInt(x1 / WildCell); x++)
                for (int z = Mathf.FloorToInt(z0 / WildCell); z <= Mathf.FloorToInt(z1 / WildCell); z++)
                {
                    long key = WildKey(x, z);
                    List<WildKeeper> list;
                    if (!grid.TryGetValue(key, out list)) grid[key] = list = new List<WildKeeper>();
                    list.Add(k);
                }
        }
    }
}
