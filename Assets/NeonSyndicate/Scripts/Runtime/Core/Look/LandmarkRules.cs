using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>One giant crystal landmark: where it wants to stand, how tall it is and how wide its rock foot is.</summary>
    public struct LandmarkSpec
    {
        public string Name, Part, Land;
        public WarFamily Family;
        /// <summary>The wished place (x, z). The snap rule moves it to free ground.</summary>
        public Vector3 Target;
        /// <summary>Height in metres. The model is one unit tall and is scaled by this.</summary>
        public float Height;
        /// <summary>Half size of the rock foot along the model's x and z, in metres.</summary>
        public float FootX, FootZ;
        /// <summary>True for the flat shapes: their wide side is turned towards the middle of the map.</summary>
        public bool Flat;

        /// <summary>The room the foot needs on the ground, as a radius.</summary>
        public float Room { get { return Mathf.Max(FootX, FootZ) + 4f; } }
    }

    /// <summary>
    /// The rules of the seven landmarks, without the engine: the table, the land of a point, the snap rule that finds free
    /// ground near the wished place, the level of detail, and how far a distant landmark is pulled in so the haze and the
    /// far plane do not swallow it. The numbers mirror tools/look/blender/kit_landmarks.py: change both together.
    /// </summary>
    public static class LandmarkRules
    {
        public const int Count = 7;
        /// <summary>A landmark that finds no round of its full room may stand in one this much tighter, never less.</summary>
        public const float TightRoom = 0.6f;
        /// <summary>How far a landmark may move from its wished place.</summary>
        public const float Reach = 80f;
        /// <summary>Room to any road and to any building, measured from the edge of the foot's own room.</summary>
        public const float RoadRoom = 14f, BuildingRoom = 20f;
        /// <summary>The search grid of the snap rule.</summary>
        public const float Step = 8f;
        /// <summary>Room kept round a reserved place (a hidden place, a quest place).</summary>
        public const float ReservedRoom = 60f;
        /// <summary>The heart of a foot that must be free of everything, small scatter too; wild rocks this wide count as places.</summary>
        public const float HeartRoom = 10f, BigPiece = 14f;
        /// <summary>The near model is shown inside this distance; it is given up again a little further out.</summary>
        public const float NearIn = 420f, NearOut = 470f;
        /// <summary>A landmark further than this share of the view distance is drawn smaller and nearer, at this share.</summary>
        public const float PullShare = 0.5f;

        private static readonly LandmarkSpec[] Table =
        {
            Spec("Dawnneedle", "landmark_dawnneedle", "Core", WarFamily.Glass, -42f, 754f, 140f, 16f, 16f, false),
            Spec("Emberbloom", "landmark_emberbloom", "Mirage Strip", WarFamily.Ember, 506f, 180f, 90f, 17f, 17f, false),
            Spec("Hollow Tusk", "landmark_hollow_tusk", "Redspire Badlands", WarFamily.Void, -1380f, 80f, 120f, 36f, 14f, true),
            Spec("Stormcomb", "landmark_stormcomb", "Whispering Dune Sea", WarFamily.Storm, 120f, -1320f, 110f, 22f, 13f, true),
            Spec("Prism Gate", "landmark_prism_gate", "Glasslight Barrens", WarFamily.Glass, 1380f, 120f, 100f, 24f, 12f, true),
            Spec("Skyroot", "landmark_skyroot", "Saltbrush Steppe", WarFamily.Ember, 820f, 1350f, 100f, 13f, 13f, false),
            Spec("Rime Crown", "landmark_rime_crown", "Rimewood", WarFamily.Glass, -814f, 1446f, 130f, 36f, 36f, false)
        };

        private static LandmarkSpec Spec(string name, string part, string land, WarFamily family, float x, float z, float height, float footX, float footZ, bool flat)
        {
            return new LandmarkSpec { Name = name, Part = part, Land = land, Family = family, Target = new Vector3(x, 0f, z), Height = height, FootX = footX, FootZ = footZ, Flat = flat };
        }

        /// <summary>The landmark of a land (0 Core, 1 Mirage Strip, 2 Badlands, 3 Dune Sea, 4 Barrens, 5 Steppe, 6 Rimewood).</summary>
        public static LandmarkSpec Get(int land) { return Table[Mathf.Clamp(land, 0, Count - 1)]; }

        /// <summary>The land a point lies in, as the index of its landmark.</summary>
        public static int LandAt(float x, float z)
        {
            if (CityLayout.IsFrostline(x, z)) return 6;
            if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) < CityLayout.RingHalf) return CityLayout.DistrictAt(x, z) == District.MirageStrip ? 1 : 0;
            switch (WildsLayout.BiomeAt(x, z))
            {
                case WildBiome.HoodooBadlands: return 2;
                case WildBiome.DuneSea: return 3;
                case WildBiome.CrystalBarrens: return 4;
                case WildBiome.FrostTaiga: return 6;
                default: return 5;
            }
        }

        /// <summary>The crystal family of the land a point lies in.</summary>
        public static WarFamily FamilyAt(float x, float z) { return Table[LandAt(x, z)].Family; }

        /// <summary>
        /// The snap rule: the point nearest to the wished place, within reach, that the test calls free. The wished place
        /// itself is tried first, then a grid of the given step, nearest first. False when there is none.
        /// </summary>
        public static bool Snap(Vector3 target, Predicate<Vector3> free, out Vector3 at, float reach = Reach, float step = Step)
        {
            at = target;
            if (free == null) return false;
            target.y = 0f;
            if (free(target)) { at = target; return true; }
            int n = Mathf.Max(1, Mathf.FloorToInt(reach / Mathf.Max(0.5f, step)));
            List<long> order = new List<long>((2 * n + 1) * (2 * n + 1));
            for (int i = -n; i <= n; i++)
                for (int j = -n; j <= n; j++)
                {
                    int d2 = i * i + j * j;
                    if (d2 == 0 || d2 * step * step > reach * reach) continue;
                    // Distance first, then the cell, so the same world always gives the same place.
                    order.Add(((long)d2 << 24) | ((long)(i + n) << 12) | (long)(j + n));
                }
            order.Sort();
            for (int k = 0; k < order.Count; k++)
            {
                int i = (int)((order[k] >> 12) & 0xfff) - n, j = (int)(order[k] & 0xfff) - n;
                Vector3 p = new Vector3(target.x + i * step, 0f, target.z + j * step);
                if (!free(p)) continue;
                at = p;
                return true;
            }
            return false;
        }

        /// <summary>
        /// The places a whole foot must keep off, stamped into a grid: sites, lots and buildings, landforms, jumps, things
        /// to find or use, creature homes, the lake, the canal, the wild places, the big wild rocks and the reserved places.
        /// Small scatter (stones, trees, cactus) is left out: the road plan grid keeps only the heart of the foot off those.
        /// </summary>
        public static WildsLayout.Grid Places(CityLayout L, WildsPlan wilds, IList<WildsLayout.Reserved> reserved)
        {
            WildsLayout.Grid g = new WildsLayout.Grid();
            if (L == null) return g;
            foreach (SpecialSite s in L.Sites) g.Stamp(s.Position.x, s.Position.z, s.Radius + 12f);
            foreach (Lot lot in L.DesertLots) g.StampRect(lot.Area, 4f);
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
            g.Stamp(CityLayout.FrostLakeCenter.x, CityLayout.FrostLakeCenter.z, CityLayout.FrostLakeRadius + 10f);
            g.StampRect(new RectF(-CityLayout.MapHalf, CityLayout.CanalZ - 34f, CityLayout.MapHalf, CityLayout.CanalZ + 34f), 0f);
            if (wilds != null)
            {
                foreach (WildSite s in wilds.Sites) g.Stamp(s.Center.x, s.Center.z, s.Radius + 8f);
                foreach (WildPiece p in wilds.Pieces)
                    if (p.Kind != WildPieceKind.Swell && p.Solid && Mathf.Max(p.Size.x, p.Size.z) >= BigPiece) g.Stamp(p.Position.x, p.Position.z, Mathf.Max(p.Size.x, p.Size.z) * 0.5f);
            }
            if (reserved != null) foreach (WildsLayout.Reserved r in reserved) g.Stamp(r.Point.x, r.Point.z, r.Radius);
            return g;
        }

        private static void All(WildsLayout.Grid g, List<Vector3> points, float radius)
        {
            if (points != null) foreach (Vector3 p in points) g.Stamp(p.x, p.z, radius);
        }

        /// <summary>
        /// True when a foot of the given room may stand at a point: inside the map, the whole foot off every road, building,
        /// garden path, place and reserved place, and its heart free in the road plan grid.
        /// </summary>
        public static bool Free(CityLayout layout, WildsLayout.Grid taken, WildsLayout.Grid places, IList<Vector3> reserved, Vector3 p, float room)
        {
            if (layout == null) return false;
            if (Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z)) > WildsLayout.Outer - room) return false;
            if (layout.NearAnyRoad(p, RoadRoom + room)) return false;
            if (layout.IsInsideBuilding(p, BuildingRoom + room)) return false;
            if (OpenGroundR2.OnPath(layout, p, room + 4f)) return false;
            if (taken != null && taken.Blocked(p.x, p.z, Mathf.Min(room, HeartRoom))) return false;
            if (places != null && places.Blocked(p.x, p.z, room)) return false;
            if (reserved != null)
                for (int i = 0; i < reserved.Count; i++)
                    if (MathUtil.FlatDistance(reserved[i], p) < ReservedRoom + room) return false;
            return true;
        }

        /// <summary>The level of detail for a distance (0 near, 1 far), with a band in which the present level stays.</summary>
        public static int Level(float distance, int now)
        {
            if (distance < NearIn) return 0;
            if (distance > NearOut) return 1;
            return now == 0 ? 0 : 1;
        }

        /// <summary>
        /// How much smaller (and nearer by the same share) a landmark is drawn so that it never reaches the haze floor or
        /// the far plane: 1 inside half the view distance, then half the view distance divided by the true distance.
        /// </summary>
        public static float Pull(float distance, float viewDistance)
        {
            float limit = Mathf.Max(100f, viewDistance) * PullShare;
            return distance <= limit ? 1f : limit / distance;
        }

        /// <summary>The share of a thing's own colour that squared haze of a density leaves at a distance.</summary>
        public static float HazeKeeps(float distance, float density)
        {
            float k = distance * density;
            return Mathf.Exp(-k * k);
        }

        /// <summary>The turn (degrees round the up axis) that points a flat landmark's wide side at the middle of the map.</summary>
        public static float Yaw(LandmarkSpec spec, Vector3 at)
        {
            if (!spec.Flat) return Mathf.Repeat(at.x * 0.37f + at.z * 0.11f, 360f);
            return Mathf.Atan2(-at.x, -at.z) * Mathf.Rad2Deg;
        }

        /// <summary>Where to stand to look at a landmark: on the side of the map's middle, far enough to see all of it.</summary>
        public static Vector3 ViewSpot(LandmarkSpec spec, Vector3 at, float turn)
        {
            float a = Mathf.Atan2(-at.x, -at.z) + turn;
            if (at.x * at.x + at.z * at.z < 1f) a = turn;
            float d = spec.Height * 1.5f + spec.Room;
            return new Vector3(at.x + Mathf.Sin(a) * d, 0f, at.z + Mathf.Cos(a) * d);
        }
    }
}
