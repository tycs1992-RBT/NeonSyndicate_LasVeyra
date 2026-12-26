using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Where a rite stone of the Veyari stands: its crystal, its foot, and which way its hollow for the hand looks.</summary>
    public struct RiteStoneSpot
    {
        public WarFamily Family;
        public Vector3 At;
        public float Yaw;
    }

    // The four rite stones, one in the land of each crystal. They look for their ground last, when everything else stands, and
    // the later planners are not told of them: so nothing in the world moves because of them.
    public static partial class WorldObjectPlanner
    {
        /// <summary>The land of each stone in the order of the families: Ember in the Steppe, Storm in the Dune Sea, Void in Redspire, Glass in Glasslight.</summary>
        private static readonly int[] StoneLands = { 3, 1, 0, 2 };

        /// <summary>The ring of small stones round a rite stone, and the open ground a great beast and the camera want round it.</summary>
        public const float StoneFoot = 6.5f, StoneRoom = 13f;

        private const int StoneTries = 9000;

        /// <summary>
        /// Of all free and level places in its land each stone takes the one that is nearest to home, but not two stones near to
        /// each other: so a rite is never a long journey, and the first stone lies almost at his door.
        /// </summary>
        private static void Stones(Work w)
        {
            Vector3 home = MathUtil.Flat(w.Ask.City.RealmCourt04OB);
            for (int f = 0; f < StoneLands.Length; f++)
            {
                GRand r = new GRand(w.Ask.City.Seed * 131 + 9001 + f);
                float half = WildsLayout.Outer - StoneRoom - 4f, best = float.MaxValue;
                Vector3 at = Vector3.zero;
                for (int i = 0; i < StoneTries; i++)
                {
                    Vector3 p = new Vector3(r.Range(-half, half), 0f, r.Range(-half, half));
                    float far = MathUtil.FlatDistance(p, home);
                    if (far >= best || !WildsLayout.InWilds(p.x, p.z) || LandOf(p) != StoneLands[f] || !StoneFits(w, p)) continue;
                    best = far;
                    at = p;
                }
                if (best == float.MaxValue)
                {
                    w.Plan.Notes.Add("Rite stone " + (WarFamily)f + ": no ground");
                    continue;
                }
                at.y = w.Ground.High(at);
                w.Ground.Keep(at, StoneRoom);
                // The hollow for the hand looks to where he comes from.
                w.Plan.Stones.Add(new RiteStoneSpot { Family = (WarFamily)f, At = at, Yaw = PlacePlanner.Turn(MathUtil.YawOf(home - MathUtil.Flat(at))) });
            }
        }

        private static bool StoneFits(Work w, Vector3 p)
        {
            for (int i = 0; i < w.Plan.Stones.Count; i++) if (MathUtil.FlatSqrDistance(w.Plan.Stones[i].At, p) < 260f * 260f) return false;
            if (!w.Ground.Free(p, StoneFoot, false) || !w.Ground.Flat(p, StoneFoot, 0.5f)) return false;
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                if (!w.Ground.Free(p + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (StoneRoom - 5f), 5f, false)) return false;
            }
            return true;
        }
    }
}
