using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The giant in the way (owner order 2026-12-23): the hotel block at the first main road was 185 m long and 134 m high
    /// and hid more view and more ground than anything else in the city. It is gone from the normal game, and a garden with
    /// paths lies in its place. This one switch brings the old giant back exactly as it was.
    /// </summary>
    public static class OpenGroundR2
    {
        /// <summary>THE ONE SWITCH: true builds the giant again, false keeps the garden.</summary>
        private const bool GiantStands = false;
        /// <summary>Lets a test or a before and after picture ask for the other world; nothing in the game sets it.</summary>
        public static bool? Compare;
        public static bool KeepGiant { get { return Compare ?? GiantStands; } }
        public static void ResetStatics() { Compare = null; }
        /// <summary>The name of the giant. Its slot machines moved into a small hall at the same street door.</summary>
        public const string GiantName = "CINDER ROYALE";
        public const string PathId = "r2/garden/";
        /// <summary>The small hall keeps the giant's street side, so the door, the slots and their map marks stay real.</summary>
        public const float HallWidth = 15f, HallDepth = 20f, HallHeight = 9f;

        /// <summary>True when a point lies on a garden path or in the round square (with some room around it).</summary>
        public static bool OnPath(CityLayout layout, Vector3 p, float room)
        {
            if (MathUtil.FlatDistance(p, layout.GardenHeartR2) < layout.GardenHeartRadiusR2 + room) return true;
            foreach (RealmRoute04OB route in layout.RealmRoutes04OB)
            {
                if (!route.Id.StartsWith(PathId, System.StringComparison.Ordinal)) continue;
                for (int i = 1; i < route.Points.Count; i++)
                    if (CityLayout.SegmentDistance04OC(p, route.Points[i - 1], route.Points[i]) < route.Width * 0.5f + room) return true;
            }
            return false;
        }
    }

    public sealed partial class CityLayout
    {
        /// <summary>The open garden where the giant stood; not valid when the giant is switched back on.</summary>
        public RectF OpenGardenR2 { get; private set; }
        /// <summary>The middle of the garden's round square.</summary>
        public Vector3 GardenHeartR2 { get; private set; }
        public float GardenHeartRadiusR2 { get { return 9f; } }

        /// <summary>
        /// Takes the giant out of the finished layout: no building, so no model, no collision and no shape on the map.
        /// The lot keeps its kind and its name, so satchels, chests, quests and saves count exactly as before.
        /// </summary>
        private void OpenGiantGroundR2()
        {
            if (OpenGroundR2.KeepGiant) return;
            foreach (Block block in Blocks)
                foreach (Lot lot in block.Lots)
                {
                    if (lot.Use != LotUse.Casino || lot.PoiName != OpenGroundR2.GiantName || lot.Buildings.Count == 0) continue;
                    Building giant = lot.Buildings[0];
                    RectF old = giant.Footprint;
                    foreach (Building part in lot.Buildings) RealmBuildings04OB.Remove(part);
                    lot.Buildings.Clear();
                    bool east = lot.Facing.x >= 0f;
                    float street = east ? old.X1 : old.X0;
                    float z = lot.Entrance.z;
                    Building hall = new Building
                    {
                        Footprint = new RectF(east ? street - OpenGroundR2.HallWidth : street, z - OpenGroundR2.HallDepth * 0.5f, east ? street : street + OpenGroundR2.HallWidth, z + OpenGroundR2.HallDepth * 0.5f),
                        Height = OpenGroundR2.HallHeight,
                        Style = giant.Style,
                        Roof = RoofType.Flat,
                        GroundShops = true,
                        Seed = giant.Seed,
                        Sign = giant.Sign,
                        NeonColor = giant.NeonColor,
                        GothicFamily04OB = 2
                    };
                    lot.Buildings.Add(hall);
                    RealmBuildings04OB.Add(hall);
                    OpenGardenR2 = old;
                    PlanGardenPathsR2(old, hall.Footprint, east);
                    BuildSpatialHashes();
                    return;
                }
        }

        private void PlanGardenPathsR2(RectF g, RectF hall, bool east)
        {
            float y = CurbHeight;
            Vector3 heart = new Vector3(g.CenterX - (east ? 6f : -6f), y, hall.CenterZ);
            GardenHeartR2 = heart;
            float west = g.X0 - 6f, right = g.X1 + 5f, south = g.Z0 - 6f, north = g.Z1 + 6f;
            // Straight through from the first main road to the Strip, passing the hall on both sides.
            GardenPath("west", 6f, new Vector3(west, y, heart.z), heart);
            GardenPath("strip-north", 4.5f, heart, new Vector3(hall.X0 - 6f, y, hall.Z1 + 7f), new Vector3(right, y, hall.Z1 + 7f));
            GardenPath("strip-south", 4.5f, heart, new Vector3(hall.X0 - 6f, y, hall.Z0 - 7f), new Vector3(right, y, hall.Z0 - 7f));
            // The long walk from end to end, with a gentle bend.
            GardenPath("north", 5f, heart, new Vector3(heart.x - 9f, y, Mathf.Lerp(heart.z, north, 0.5f)), new Vector3(heart.x + 4f, y, north));
            GardenPath("south", 5f, heart, new Vector3(heart.x + 8f, y, Mathf.Lerp(heart.z, south, 0.45f)), new Vector3(heart.x - 5f, y, south));
        }

        private void GardenPath(string id, float width, params Vector3[] points)
        {
            RealmRoute04OB route = new RealmRoute04OB { Id = OpenGroundR2.PathId + id, Width = width };
            route.Points.AddRange(points);
            RealmRoutes04OB.Add(route);
        }
    }
}
