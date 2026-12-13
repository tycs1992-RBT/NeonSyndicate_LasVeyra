using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Something a keep plot must stay clear of (a fort, a named wild place, a rolling rise, a ruin).</summary>
    public struct KeepDisc
    {
        public Vector3 Center;
        public float Radius;
        public string Label;

        public KeepDisc(Vector3 center, float radius, string label)
        {
            Center = center;
            Radius = radius;
            Label = label;
        }
    }

    /// <summary>
    /// The pure half of keep placement: the outskirts band, the candidate plots around each keep's anchors (nearest the
    /// syndicate's Turf first), and the clearance test against known obstacles. The physical probe (flat ground, no
    /// solid object in the plot) is StrongholdPlacement.Probe, run by KeepPlacement in the game. Engine-free.
    /// </summary>
    public static class KeepPlacementRules
    {
        /// <summary>The city's Beltway half size and the map's half size (CityLayout.RingHalf and MapHalf).</summary>
        public const float RingHalf = 1000f;
        public const float MapHalf = 1600f;
        /// <summary>A keep stands at least this far outside the Beltway and this far inside the map edge.</summary>
        public const float InnerMargin = 70f;
        public const float EdgeMargin = 90f;
        /// <summary>Half the side of a keep's square plot (the same as a stronghold plot).</summary>
        public const float KeepHalf = 24f;
        /// <summary>Candidate plots step this far apart around an anchor, this many rings out.</summary>
        public const float Step = 32f;
        public const int Rings = 6;
        /// <summary>Wild scatter (rocks, shrubs, dead trees) within this radius of the plot centre is cleared.</summary>
        public const float ClearRadius = 36f;

        /// <summary>True in the outskirts band: outside the Beltway, inside the map edge.</summary>
        public static bool InOutskirts(float x, float z)
        {
            if (float.IsNaN(x) || float.IsNaN(z) || float.IsInfinity(x) || float.IsInfinity(z)) return false;
            float ax = Math.Abs(x), az = Math.Abs(z);
            if (ax >= MapHalf - EdgeMargin || az >= MapHalf - EdgeMargin) return false;
            return ax > RingHalf + InnerMargin || az > RingHalf + InnerMargin;
        }

        /// <summary>
        /// Every candidate plot: a square spiral around each anchor (the anchor first), duplicates removed, ordered by
        /// distance to the Turf centre (then anchor order, then position, so the order never depends on the machine).
        /// Points outside the outskirts band are dropped.
        /// </summary>
        public static List<Vector3> Candidates(IList<KeepAnchor> anchors, Vector3 turf)
        {
            List<Candidate> found = new List<Candidate>();
            HashSet<long> seen = new HashSet<long>();
            if (anchors == null) return new List<Vector3>();
            for (int a = 0; a < anchors.Count; a++)
            {
                KeepAnchor anchor = anchors[a];
                if (anchor == null) continue;
                int order = 0;
                for (int ring = 0; ring <= Rings; ring++)
                {
                    if (ring == 0) { Add(found, seen, anchor.x, anchor.z, turf, a, order++); continue; }
                    for (int side = 0; side < 4; side++)
                        for (int k = -ring; k < ring; k++)
                        {
                            float ox, oz;
                            if (side == 0) { ox = k; oz = -ring; }
                            else if (side == 1) { ox = ring; oz = k; }
                            else if (side == 2) { ox = -k; oz = ring; }
                            else { ox = -ring; oz = -k; }
                            Add(found, seen, anchor.x + ox * Step, anchor.z + oz * Step, turf, a, order++);
                        }
                }
            }
            found.Sort((p, q) =>
            {
                int c = p.Distance.CompareTo(q.Distance);
                if (c != 0) return c;
                c = p.Anchor.CompareTo(q.Anchor);
                if (c != 0) return c;
                return p.Order.CompareTo(q.Order);
            });
            List<Vector3> result = new List<Vector3>(found.Count);
            foreach (Candidate c in found) result.Add(new Vector3(c.X, 0f, c.Z));
            return result;
        }

        /// <summary>The first obstacle that reaches into a square plot of this half size around p, or -1 when clear.</summary>
        public static int Blocked(Vector3 p, IList<KeepDisc> discs, float half)
        {
            if (discs == null) return -1;
            for (int i = 0; i < discs.Count; i++)
            {
                KeepDisc d = discs[i];
                float dx = Math.Max(Math.Abs(d.Center.x - p.x) - half, 0f);
                float dz = Math.Max(Math.Abs(d.Center.z - p.z) - half, 0f);
                if (dx * dx + dz * dz < d.Radius * d.Radius) return i;
            }
            return -1;
        }

        /// <summary>The centre of the points of a grid that lie inside an area (a district), or zero when none do.</summary>
        public static Vector3 Centroid(Func<float, float, bool> inside, float half, float step)
        {
            if (inside == null || !(step > 0f) || !(half > 0f)) return Vector3.zero;
            double sx = 0, sz = 0;
            int n = 0;
            for (float x = -half; x <= half; x += step)
                for (float z = -half; z <= half; z += step)
                    if (inside(x, z)) { sx += x; sz += z; n++; }
            return n == 0 ? Vector3.zero : new Vector3((float)(sx / n), 0f, (float)(sz / n));
        }

        private struct Candidate
        {
            public float X, Z, Distance;
            public int Anchor, Order;
        }

        private static void Add(List<Candidate> found, HashSet<long> seen, float x, float z, Vector3 turf, int anchor, int order)
        {
            if (!InOutskirts(x, z)) return;
            long key = ((long)Math.Round(x) << 32) ^ (uint)(int)Math.Round(z);
            if (!seen.Add(key)) return;
            float dx = x - turf.x, dz = z - turf.z;
            found.Add(new Candidate { X = x, Z = z, Distance = (float)Math.Sqrt(dx * dx + dz * dz), Anchor = anchor, Order = order });
        }
    }
}
