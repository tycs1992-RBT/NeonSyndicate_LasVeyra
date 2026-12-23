using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Street places of a land taken from the city plan: sidewalk corners in the city, and places beside the roads of the
    /// badlands, which have no sidewalks. Engine-free, tested offline against the real default city.
    /// </summary>
    public static class TurfRoads
    {
        private const float Along = 35f, FromEdge = 4.5f, FromEnds = 25f;

        /// <summary>Adds the places beside badlands roads that are at most this far from a point, on both sides in turn.</summary>
        public static void Beside(CityLayout city, Vector3 from, float max, List<Vector3> into)
        {
            for (int i = 0; i < city.Edges.Count; i++)
            {
                RoadEdge e = city.Edges[i];
                Vector3 a = city.Nodes[e.A].Pos, way = city.Nodes[e.B].Pos - a;
                way.y = 0f;
                float length = way.magnitude;
                if (length < FromEnds * 2f + 10f) continue;
                way /= length;
                Vector3 side = new Vector3(way.z, 0f, -way.x) * (e.Width * 0.5f + FromEdge);
                for (float s = FromEnds; s < length - FromEnds; s += Along)
                {
                    Vector3 p = a + way * s + side;
                    side = -side;
                    if (MathUtil.FlatSqrDistance(p, from) > max * max || TurfMap.LandAt(p) < TurfMap.FirstBadlands) continue;
                    if (city.RoadAt(p, 0.5f) == null && !city.IsInsideBuilding(p, 3f)) into.Add(p);
                }
            }
        }

        /// <summary>The street place nearest to the middle of a land (inside the drivable map), or its middle when it has none.</summary>
        public static Vector3 Heart(CityLayout city, int land)
        {
            TurfLand l = TurfMap.All[land];
            Vector3 middle = new Vector3((Mathf.Clamp(l.X0, -1200f, 1200f) + Mathf.Clamp(l.X1, -1200f, 1200f)) * 0.5f, 0f, (Mathf.Clamp(l.Z0, -1200f, 1200f) + Mathf.Clamp(l.Z1, -1200f, 1200f)) * 0.5f);
            if (city == null) return middle;
            List<Vector3> all = new List<Vector3>();
            if (land >= TurfMap.FirstBadlands) Beside(city, middle, 1400f, all);
            else for (int i = 0; i < city.WalkNodes.Count; i++) all.Add(city.WalkNodes[i].Pos);
            Vector3 best = middle;
            float near = float.MaxValue;
            for (int i = 0; i < all.Count; i++)
            {
                float d = MathUtil.FlatSqrDistance(all[i], middle);
                if (d >= near || TurfMap.LandAt(all[i]) != land || city.IsInsideBuilding(all[i], 1f)) continue;
                near = d;
                best = all[i];
            }
            return best;
        }
    }
}
