using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Where a rampage stands: in the home streets of its gang, on a sidewalk with a free way to the street, well clear of
    /// walls, trees and lamp posts, with open ground around it for a fight, and away from shops, homes, other rampages and
    /// the player's starting streets. Found by rule from the city plan, so it still fits when the city changes.
    /// Engine-free, tested offline against the real default city.
    /// </summary>
    public static class RampageSpots
    {
        /// <summary>Clear of walls; the longest walk to the street; how far from shops, homes and services.</summary>
        public const float FromWalls = 2.5f, ToStreet = 16f, FromPlaces = 28f;
        /// <summary>How far from another rampage and from the middle of the starting streets.</summary>
        public const float FromEachOther = 250f, FromHome = 300f;
        private const float FromPosts = 1.3f;

        /// <summary>
        /// The best spot for this gang (a Gangs id). Taken: the other rampages. Claimed: says true where something else of the
        /// running game already stands; may be null. False when the plan has no such place; at is then unchanged ground.
        /// </summary>
        public static bool Find(CityLayout city, int gang, IList<Vector3> taken, Func<Vector3, bool> claimed, out Vector3 at)
        {
            at = Vector3.zero;
            if (city == null) return false;
            for (int pass = 0; pass < 2; pass++)
            {
                float places = pass == 0 ? FromPlaces : FromPlaces * 0.4f, best = float.MinValue;
                for (int i = 0; i < city.WalkNodes.Count; i++)
                {
                    Vector3 p = city.WalkNodes[i].Pos;
                    int land = TurfMap.LandAt(p);
                    if (land < 0 || TurfMap.All[land].Home != gang || !Fits(city, p, places, taken)) continue;
                    if (claimed != null && claimed(p)) continue;
                    float score = Open(city, p) * 100f - MathUtil.FlatDistance(p, TurfMap.All[land].Middle) * 0.06f;
                    if (score <= best) continue;
                    best = score;
                    at = p;
                }
                if (best > float.MinValue) return true;
            }
            return false;
        }

        /// <summary>True when this point keeps every distance and has a free way to a street.</summary>
        public static bool Fits(CityLayout city, Vector3 p, float fromPlaces, IList<Vector3> taken)
        {
            if (p.x * p.x + p.z * p.z < FromHome * FromHome) return false;
            for (int i = 0; taken != null && i < taken.Count; i++) if (MathUtil.FlatSqrDistance(taken[i], p) < FromEachOther * FromEachOther) return false;
            for (int i = 0; i < city.Pois.Count; i++) if (MathUtil.FlatSqrDistance(city.Pois[i].Position, p) < fromPlaces * fromPlaces) return false;
            if (city.RoadAt(p, 0.4f) != null || SkyGround.Classify(city, p.x, p.z) == GroundKind.Water || city.IsInsideBuilding(p, FromWalls)) return false;
            for (int i = 0; i < city.Props.Count; i++) if (MathUtil.FlatSqrDistance(city.Props[i].Pos, p) < FromPosts * FromPosts) return false;
            return !Close(city.TreeSpots, p) && !Close(city.PalmSpots, p) && WayToStreet(city, p) >= 0f;
        }

        private static bool Close(List<Vector3> spots, Vector3 p)
        {
            for (int i = 0; i < spots.Count; i++) if (MathUtil.FlatSqrDistance(spots[i], p) < FromPosts * FromPosts) return true;
            return false;
        }

        /// <summary>The length of the shortest straight walk to a street that no wall blocks, or -1.</summary>
        public static float WayToStreet(CityLayout city, Vector3 p)
        {
            float best = -1f;
            for (int k = 0; k < 8; k++)
            {
                Vector3 dir = Dir(k, 8);
                for (float d = 0.5f; d <= ToStreet && (best < 0f || d < best); d += 0.75f)
                {
                    Vector3 q = p + dir * d;
                    if (city.IsInsideBuilding(q, 0.5f)) break;
                    if (city.RoadAt(q, 0f) == null) continue;
                    best = d;
                    break;
                }
            }
            return best;
        }

        /// <summary>How open the ground around is: 1 when twelve straight walks of nine metres meet no wall and no water, 0 when all do.</summary>
        public static float Open(CityLayout city, Vector3 p)
        {
            int free = 0;
            for (int k = 0; k < 12; k++)
            {
                Vector3 dir = Dir(k, 12);
                bool clear = true;
                for (float d = 3f; d <= 9f && clear; d += 3f)
                {
                    Vector3 q = p + dir * d;
                    clear = !city.IsInsideBuilding(q, 0.4f) && SkyGround.Classify(city, q.x, q.z) != GroundKind.Water;
                }
                if (clear) free++;
            }
            return free / 12f;
        }

        private static Vector3 Dir(int k, int of)
        {
            float a = k * 2f * Mathf.PI / of;
            return new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
        }
    }
}
