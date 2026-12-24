using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Where a breach may open, as far as the plans of the city and the wilds can tell (free of the engine). It knows the
    /// roads, the water, the houses, the named places and every solid piece of the wilds; HordeSystem asks the real ground
    /// afterwards. Also the walk around him that gives the places to look at.
    /// </summary>
    public sealed class HordeSites
    {
        /// <summary>How many places are looked at for one new mark, and how many of them are kept for each region.</summary>
        public const int Tries = 240, Kept = 6;
        /// <summary>This much around the tear is free of every solid thing; the full circle is free of roads, houses, water and named places.</summary>
        public const float InnerClear = 10f;
        /// <summary>The full circle in the streets of the city, where the open grounds are smaller than out in the land.</summary>
        public const float CityRadius = 17f;
        /// <summary>No breach stands nearer to the edge of the map than this.</summary>
        public const float EdgeClear = 70f;
        /// <summary>Beside the canal the banks need this much.</summary>
        private const float CanalClear = CityLayout.CanalBandHalf + 14f;

        public const string OutsideMap = "edge of the map", NearHome = "too near home", OnRoad = "a road", OnWater = "water", AtHouse = "a house", InTheWay = "something solid", Taken = "a named place";

        private readonly CityLayout _layout;
        private readonly WildsLayout.Grid _wild, _solid;

        /// <summary>Reads the plans once (a few milliseconds). The wilds may be missing.</summary>
        public HordeSites(CityLayout layout, WildsPlan wilds)
        {
            _layout = layout;
            if (layout == null) return;
            _wild = WildsLayout.Obstacles(layout, null);
            _solid = new WildsLayout.Grid();
            if (wilds == null) return;
            for (int i = 0; i < wilds.Sites.Count; i++) _wild.Stamp(wilds.Sites[i].Center.x, wilds.Sites[i].Center.z, wilds.Sites[i].Radius);
            for (int i = 0; i < wilds.Pieces.Count; i++)
            {
                WildPiece p = wilds.Pieces[i];
                if (p.Solid && p.Kind != WildPieceKind.Swell && p.Kind != WildPieceKind.Dune) _solid.Stamp(p.Position.x, p.Position.z, Mathf.Max(p.Size.x, p.Size.z) * 0.4f);
            }
        }

        /// <summary>
        /// The n-th place to look at: an even spread over the ring between the two distances, in an order that the seed
        /// shuffles, so the same spot is not found again and again.
        /// </summary>
        public static void Candidate(float x, float z, float near, float far, int seed, int n, out float cx, out float cz)
        {
            int k = ((n * 89 + (seed & 0x7fffffff) % Tries) % Tries + Tries) % Tries;
            float share = (k + 0.5f) / Tries;
            float r = Mathf.Sqrt(Mathf.Lerp(near * near, far * far, share));
            float a = k * 2.3999632f + (seed & 1023) * 0.0061359f;
            cx = x + Mathf.Cos(a) * r;
            cz = z + Mathf.Sin(a) * r;
        }

        /// <summary>True for the open land outside the streets.</summary>
        public static bool OpenLand(float x, float z) { return WildsLayout.InWilds(x, z) || CityLayout.IsFrostline(x, z); }

        /// <summary>The circle a breach needs at this point.</summary>
        public static float RadiusAt(float x, float z) { return OpenLand(x, z) ? HordeRules.SiteRadius : CityRadius; }

        /// <summary>Why the plans forbid a place, or null when they allow it.</summary>
        public string Problem(float x, float z)
        {
            float edge = CityLayout.MapHalf - EdgeClear;
            if (Mathf.Abs(x) > edge || Mathf.Abs(z) > edge) return OutsideMap;
            if (x * x + z * z < HordeRules.HomeClear * HordeRules.HomeClear) return NearHome;
            if (_layout == null) return null;
            float radius = RadiusAt(x, z);
            if (OpenLand(x, z))
            {
                if (_wild.Blocked(x, z, radius)) return Taken;
                return _solid.Blocked(x, z, InnerClear) ? InTheWay : null;
            }
            if (Mathf.Abs(x) < CityLayout.CoreHalf + 60f && Mathf.Abs(z - CityLayout.CanalZ) < CanalClear) return OnWater;
            if (OnTheRoad(x, z)) return OnRoad;
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI * 0.25f;
                if (OnTheRoad(x + Mathf.Cos(a) * radius, z + Mathf.Sin(a) * radius)) return OnRoad;
            }
            return _layout.IsInsideBuilding(new Vector3(x, 0f, z), radius) ? AtHouse : null;
        }

        private bool OnTheRoad(float x, float z)
        {
            return _layout.RoadAt(new Vector3(x, 0f, z), 0.5f) != null;
        }
    }
}
