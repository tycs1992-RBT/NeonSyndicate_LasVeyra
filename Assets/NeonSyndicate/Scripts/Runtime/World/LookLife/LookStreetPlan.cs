using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Finds the places of the street life from the finished city: a club door, a queue, performers, a food stand and two
    /// cruising lanes on the Strip, and free corners of the home court for a stall, a bench, a ball game and a sweeper.
    /// Pure maths: nothing here may stand on a path, at a door or on raised ground.
    /// </summary>
    public static class LookStreetPlan
    {
        /// <summary>The places of the Strip in world space.</summary>
        public sealed class StripPlaces
        {
            /// <summary>The middle of the club door on the street side of the wall, and the way out of it.</summary>
            public Vector3 Door, Out;
            /// <summary>The waiting line, the first in front, and the way it faces (degrees).</summary>
            public Vector3[] Queue;
            public float QueueYaw;
            public Vector3 Guard;
            /// <summary>Two performers and the arc of people who watch them.</summary>
            public Vector3 Player, Dancer;
            public Vector3[] Watchers;
            public Vector3 Stand;
            public float StandYaw;
            /// <summary>Two lanes for slow cars: x of each, and where they turn.</summary>
            public float LaneOut, LaneBack, LaneFrom, LaneTo;
            /// <summary>Where a person who went into the club joins the street again, far down the pavement.</summary>
            public Vector3 Return;
            public Vector3 Heart;
        }

        /// <summary>The club stands in the resort whose main door lies nearest to this point.</summary>
        private const float WantZ = -40f;

        /// <summary>The places on the Strip, or null when the city has no resort there.</summary>
        public static StripPlaces Strip(CityLayout L)
        {
            if (L == null) return null;
            Lot best = null;
            float near = float.MaxValue;
            foreach (Block block in L.Blocks)
                foreach (Lot lot in block.Lots)
                {
                    if (lot.Use != LotUse.Casino || lot.Buildings.Count == 0 || lot.Facing.x < 0.5f || block.District != District.MirageStrip) continue;
                    float d = Mathf.Abs(lot.Entrance.z - WantZ) + Mathf.Abs(lot.Entrance.x - (CityLayout.StripX - 15f)) * 2f;
                    if (d >= near || lot.Buildings[0].Footprint.Depth < 44f) continue;
                    near = d;
                    best = lot;
                }
            if (best == null || near > 260f) return null;
            RectF house = best.Buildings[0].Footprint;
            float wall = house.X1, y = CityLayout.CurbHeight, door = Mathf.Min(best.Entrance.z + 15f, house.Z1 - 13f);
            StripPlaces p = new StripPlaces
            {
                Door = new Vector3(wall + 0.55f, y, door),
                Out = Vector3.right,
                Guard = new Vector3(wall + 2.15f, y, door - 1.75f),
                QueueYaw = 180f,
                Queue = new Vector3[4],
                Player = new Vector3(CityLayout.StripX - 8.4f, 0f, best.Entrance.z + 3f),
                StandYaw = -90f,
                Stand = new Vector3(CityLayout.StripX - 9f, 0f, door + 20f),
                LaneOut = CityLayout.StripX + 7.2f, LaneBack = CityLayout.StripX + 11f,
                LaneFrom = best.Entrance.z - 95f, LaneTo = best.Entrance.z + 120f,
                Return = new Vector3(wall + 2.2f, y, house.Z0 - 6f)
            };
            for (int i = 0; i < p.Queue.Length; i++) p.Queue[i] = new Vector3(wall + 1.9f + (i % 2) * 0.12f, y, door + 1.9f + i * 1.15f);
            p.Dancer = p.Player + new Vector3(0.5f, 0f, -2.1f);
            p.Watchers = new Vector3[4];
            Vector3 stage = Vector3.Lerp(p.Player, p.Dancer, 0.5f);
            for (int i = 0; i < p.Watchers.Length; i++)
            {
                float a = (-52f + i * 35f) * Mathf.Deg2Rad;
                p.Watchers[i] = stage + new Vector3(-Mathf.Cos(a), 0f, Mathf.Sin(a)) * (4.0f + 0.35f * (i % 2));
            }
            p.Heart = new Vector3(CityLayout.StripX - 11f, 0f, door);
            return p;
        }

        /// <summary>The places of the home court in world space.</summary>
        public sealed class CourtPlaces
        {
            public Vector3 Stall, Bench, Play;
            /// <summary>The way each of them faces (degrees): toward the middle of the court.</summary>
            public float StallYaw, BenchYaw, PlayYaw;
            public bool HasStall, HasBench, HasPlay;
            /// <summary>The places the sweeper goes round.</summary>
            public List<Vector3> Sweep = new List<Vector3>();
        }

        /// <summary>Free places round the middle of the home court; what does not fit is simply left out.</summary>
        public static CourtPlaces Court(CityLayout L)
        {
            CourtPlaces p = new CourtPlaces();
            if (L == null) return p;
            Vector3 c = L.RealmCourt04OB;
            List<Vector3> used = new List<Vector3>();
            p.HasStall = Take(L, c + new Vector3(15f, 0f, 9f), 2.3f, used, 6f, out p.Stall);
            p.HasBench = Take(L, c + new Vector3(-14f, 0f, -6f), 1.4f, used, 6f, out p.Bench);
            p.HasPlay = Take(L, c + new Vector3(-13f, 0f, 14f), 3.4f, used, 7f, out p.Play);
            p.StallYaw = Way(p.Stall, c);
            p.BenchYaw = Way(p.Bench, c);
            p.PlayYaw = Way(p.Play, c) + 90f;
            foreach (Vector3 want in new[] { c + new Vector3(9f, 0f, -9f), c + new Vector3(-9f, 0f, -15f), c + new Vector3(-10f, 0f, 4f), c + new Vector3(9f, 0f, 20f) })
            {
                Vector3 at;
                if (Take(L, want, 0.7f, used, 3.5f, out at)) p.Sweep.Add(at);
            }
            return p;
        }

        private static bool Take(CityLayout L, Vector3 want, float room, List<Vector3> used, float apart, out Vector3 at)
        {
            List<Vector3> free = Free(L, want, room, used, apart, 1);
            at = free.Count > 0 ? free[0] : want;
            if (free.Count == 0) return false;
            used.Add(at);
            return true;
        }

        private static float Way(Vector3 from, Vector3 to) { return Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg; }

        /// <summary>
        /// Free places in the court near a wanted point, the best first: off every path, away from walls, doors, benches,
        /// trees, raised ground and places already used.
        /// </summary>
        public static List<Vector3> Free(CityLayout L, Vector3 want, float room, IList<Vector3> used, float apart, int count)
        {
            List<Vector3> found = new List<Vector3>();
            if (L == null) return found;
            for (float ring = 0f; ring <= 30f && found.Count < count; ring += 1.4f)
            {
                int around = ring < 0.1f ? 1 : Mathf.CeilToInt(ring * 2.2f) + 4;
                for (int i = 0; i < around && found.Count < count; i++)
                {
                    float a = i * Mathf.PI * 2f / around;
                    Vector3 p = new Vector3(want.x + Mathf.Cos(a) * ring, CityLayout.CurbHeight, want.z + Mathf.Sin(a) * ring);
                    if (!Clear(L, p, room)) continue;
                    bool near = false;
                    if (used != null) foreach (Vector3 u in used) if (MathUtil.FlatSqrDistance(u, p) < apart * apart) near = true;
                    foreach (Vector3 u in found) if (MathUtil.FlatSqrDistance(u, p) < 4f) near = true;
                    if (!near) found.Add(p);
                }
            }
            return found;
        }

        /// <summary>True when a thing of this radius can stand here without being in anyone's way.</summary>
        public static bool Clear(CityLayout L, Vector3 p, float room)
        {
            if (MathUtil.FlatDistance(p, L.RealmCourt04OB) < 6.5f + room) return false;
            foreach (RealmRoute04OB r in L.RealmRoutes04OB)
                for (int i = 1; i < r.Points.Count; i++)
                    if (CityLayout.SegmentDistance04OC(p, r.Points[i - 1], r.Points[i]) < r.Width * 0.5f + room) return false;
            if (L.IsInsideBuilding(p, room + 1.2f) || L.IsOnRoadOrIntersection(p)) return false;
            foreach (Poi poi in L.Pois) if (MathUtil.FlatDistance(poi.Position, p) < 4.5f + room) return false;
            foreach (PropSpot prop in L.Props) if (MathUtil.FlatDistance(prop.Pos, p) < 1.2f + room) return false;
            foreach (Vector3 t in L.TreeSpots) if (MathUtil.FlatDistance(t, p) < 1.5f + room) return false;
            foreach (WildScenery04OC s in L.WildScenery04OC) if (MathUtil.FlatDistance(s.Position, p) < Mathf.Max(s.Size.x, s.Size.z) * 0.5f + room) return false;
            foreach (WildPatch04OC w in L.WildPatches04OC) if (w.Height > 0.3f && w.Area.Inset(-room).Contains(p)) return false;
            return true;
        }

        // ------------------------------------------------------------------ small rules

        /// <summary>The Strip wakes up at dusk: 0 by day, 1 in the night.</summary>
        public static bool StripNight(float night, bool was) { return night > (was ? 0.25f : 0.42f); }

        /// <summary>Children play from morning to early evening.</summary>
        public static bool ChildrenOut(float hour) { return hour >= 7.5f && hour < 20.5f; }

        /// <summary>
        /// Position and direction of a cruising car on its loop (out along one lane, a slow half turn, back along the other).
        /// s is the way driven in metres; the loop repeats.
        /// </summary>
        public static Vector3 Lane(StripPlaces p, float s, out float yaw)
        {
            float length = p.LaneTo - p.LaneFrom, r = Mathf.Abs(p.LaneBack - p.LaneOut) * 0.5f, turn = Mathf.PI * r, loop = 2f * (length + turn);
            s = Mathf.Repeat(s, loop);
            float middle = (p.LaneOut + p.LaneBack) * 0.5f, side = Mathf.Sign(p.LaneOut - p.LaneBack);
            if (s < length) { yaw = 0f; return new Vector3(p.LaneOut, 0f, p.LaneFrom + s); }
            s -= length;
            if (s < turn)
            {
                float a = s / turn * Mathf.PI;
                yaw = -side * a * Mathf.Rad2Deg;
                return new Vector3(middle + side * Mathf.Cos(a) * r, 0f, p.LaneTo + Mathf.Sin(a) * r);
            }
            s -= turn;
            if (s < length) { yaw = 180f; return new Vector3(p.LaneBack, 0f, p.LaneTo - s); }
            s -= length;
            float b = s / turn * Mathf.PI;
            yaw = 180f - side * b * Mathf.Rad2Deg;
            return new Vector3(middle - side * Mathf.Cos(b) * r, 0f, p.LaneFrom - Mathf.Sin(b) * r);
        }

        /// <summary>The length of the whole loop.</summary>
        public static float LoopLength(StripPlaces p)
        {
            return 2f * (p.LaneTo - p.LaneFrom + Mathf.PI * Mathf.Abs(p.LaneBack - p.LaneOut) * 0.5f);
        }

        /// <summary>Height of a thrown ball above the straight line between two hands (k from 0 to 1).</summary>
        public static float Arc(float k, float distance) { return 4f * k * (1f - k) * (0.35f + distance * 0.16f); }
    }
}
