using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Stone roads (LookRoadStone): the same flat pieces at the same places as the old road, with the stone material and
    /// the coordinates its pattern needs. Painted lines, zebra bars and stop lines are not built on a stone road: the
    /// middle line and the crossings are inlaid in the stone itself.
    /// </summary>
    public sealed partial class CityBuilder
    {
        /// <summary>True when the road at this place is built as stone.</summary>
        private bool RoadStoneAt(Vector3 at)
        {
            if (!LookRoadStone.On) return false;
            // Inside the Heart the stone goes into the Heart's own retained sources like the old road did (shown while its art is off).
            return LookRoadStone.InHeart || _frostGroundL3 || !HeartPlanFR01.SurfaceRegionWR02(L, at);
        }

        /// <summary>True when this whole edge is a stone road (its markings are then inlaid, not built).</summary>
        private bool RoadStoneEdge(RoadEdge e, Vector3 start, Vector3 end)
        {
            if (L.Revision04O == CityRevision04O.Crystalline04O && e.Kind == RoadKind.Street) return false;
            return RoadStoneAt(start) && RoadStoneAt(end) && RoadStoneAt((start + end) * 0.5f);
        }

        private void RoadStoneStrip(RoadEdge e, Vector3 p0, Vector3 p1, Vector3 right, float hw)
        {
            Vector3 centre = (p0 + p1) * 0.5f;
            Material stone = LookRoadStone.Surface(e, centre);
            _noShadow.Add(stone);
            LookRoadStone.Strip(Get(centre, stone, 1f, "BuildRoadEdge"), p0, p1, right, -hw, hw, 0f);
        }

        private bool RoadStoneJunction(RoadNode n)
        {
            if (!RoadStoneAt(n.Pos)) return false;
            Material stone = LookRoadStone.Junction(n.Pos);
            _noShadow.Add(stone);
            LookRoadStone.Square(Get(n.Pos, stone, 1f, "BuildIntersection"), n.Pos, n.HalfX, n.HalfZ, 0f);
            return true;
        }

        /// <summary>A crossing where the zebra bars were: a band of long slabs between brass strips with a row of lozenges.</summary>
        private void RoadStoneCrossing(RoadEdge e, RoadNode n, Vector3 dirAway)
        {
            bool inCore = Mathf.Abs(n.Pos.x) <= CityLayout.CoreHalf + 1f && Mathf.Abs(n.Pos.z) <= CityLayout.CoreHalf + 1f;
            if (!inCore || n.Edges.Count < 2) return;
            float half = e.AlongX ? n.HalfX : n.HalfZ;
            Vector3 c0 = n.Pos + dirAway * (half + 0.4f);
            Vector3 c1 = c0 + dirAway * LookRoadStoneRules.CrossingDepth;
            Material stone = LookRoadStone.Crossing(c0);
            _noShadow.Add(stone);
            LookRoadStone.Band(Get((c0 + c1) * 0.5f, stone, 1f, "StopAndCrosswalk"), c0, c1, MathUtil.RightOf(dirAway), e.Width * 0.5f - LookRoadStoneRules.Gutter, 0.02f);
        }
    }
}
