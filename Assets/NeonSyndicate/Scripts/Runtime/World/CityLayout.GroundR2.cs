using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Where street furniture stands. The old city had a raised pavement everywhere; in the crystal city only the pads around
    /// buildings, the paved ways and the bridges are raised, so benches, bins and lamps elsewhere belong on the open ground.
    /// </summary>
    public sealed partial class CityLayout
    {
        private List<RectF> _padsR2;

        /// <summary>A point at pavement height, put down on the open ground when no raised paving lies under it.</summary>
        public Vector3 Stand(Vector3 p)
        {
            if (!Gothic04OB || Mathf.Abs(p.y - CurbHeight) > 0.02f || RaisedAt(p)) return p;
            return new Vector3(p.x, 0f, p.z);
        }

        /// <summary>True on a building's pad, a paved way, the garden square or near the canal bridges.</summary>
        public bool RaisedAt(Vector3 p)
        {
            if (Mathf.Abs(p.z - CanalZ) < 26f || Mathf.Abs(p.x) > CoreHalf || Mathf.Abs(p.z) > CoreHalf) return true;
            if (MathUtil.FlatDistance(p, GardenHeartR2) < GardenHeartRadiusR2) return true;
            if (_padsR2 == null)
            {
                _padsR2 = new List<RectF>();
                foreach (Block b in Blocks) foreach (Lot lot in b.Lots) foreach (Building house in lot.Buildings) _padsR2.Add(house.Footprint);
            }
            for (int i = 0; i < _padsR2.Count; i++)
            {
                RectF f = _padsR2[i];
                if (p.x > f.X0 - 0.5f && p.x < f.X1 + 0.5f && p.z > f.Z0 - 0.5f && p.z < f.Z1 + 0.5f) return true;
            }
            for (int r = 0; r < RealmRoutes04OB.Count; r++)
            {
                RealmRoute04OB route = RealmRoutes04OB[r];
                if (route.Id.StartsWith("04oe/", System.StringComparison.Ordinal) || route.Id.StartsWith("04oh/h3/", System.StringComparison.Ordinal)) continue;
                for (int i = 1; i < route.Points.Count; i++)
                    if (SegmentDistance04OC(p, route.Points[i - 1], route.Points[i]) < route.Width * 0.5f + 0.1f) return true;
            }
            return false;
        }
    }
}
