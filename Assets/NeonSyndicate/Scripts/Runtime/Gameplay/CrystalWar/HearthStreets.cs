using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Finds a free street corner for the war's small street events: on the walk graph, in reach, and away from everything
    /// that belongs to somebody else (quest and contact markers, other encounters, the starting streets, keeps, home).
    /// </summary>
    public static class HearthStreets
    {
        private const float FromMarkers = 65f, FromKeeps = 130f;
        private static readonly List<int> Nodes = new List<int>();

        /// <summary>Forgets the scratch list (Enter Play Mode without a domain reload).</summary>
        public static void ResetStatics()
        {
            Nodes.Clear();
        }

        /// <summary>
        /// Picks a corner between two distances from a point, at least apart metres from the corners already taken. False
        /// when there is none, for example out in the wilds.
        /// </summary>
        public static bool Find(WarRandom dice, Vector3 from, float min, float max, IList<Vector3> taken, float apart, out Vector3 at)
        {
            at = Vector3.zero;
            CityLayout city = Game.Layout;
            if (city == null || dice == null) return false;
            city.WalkNodesNear(from, max, Nodes);
            for (int n = 0; n < 60 && Nodes.Count > 0; n++)
            {
                int k = dice.Range(0, Nodes.Count);
                Vector3 p = city.WalkNodes[Nodes[k]].Pos;
                Nodes.RemoveAt(k);
                if (MathUtil.FlatDistance(p, from) < min || !Free(p)) continue;
                bool close = false;
                for (int i = 0; taken != null && i < taken.Count; i++) if (MathUtil.FlatDistance(taken[i], p) < apart) close = true;
                if (close) continue;
                Vector3 g = PedManager.Ground(p + Vector3.up * 0.5f);
                if (Mathf.Abs(g.y - p.y) > 2.5f || Physics.CheckCapsule(g + Vector3.up * 0.9f, g + Vector3.up * 2f, 0.6f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                at = g;
                return true;
            }
            return false;
        }

        /// <summary>True when nothing else claims this spot.</summary>
        public static bool Free(Vector3 p)
        {
            if (LocalQuiet.Blocks(p) || StarterSafety.BlockAmbientAggression(p)) return false;
            for (int i = 0; i < Blip.All.Count; i++)
            {
                Blip b = Blip.All[i];
                if (b == null || b.Dead) continue;
                bool owned = b.Kind == BlipKind.Objective || b.Kind == BlipKind.Contact || b.Kind == BlipKind.Activity || b.Kind == BlipKind.VehicleTarget;
                if (owned && MathUtil.FlatDistance(b.WorldPosition, p) < FromMarkers) return false;
            }
            CrystalWarSystem war = CrystalWarSystem.Instance;
            for (int i = 0; war != null && war.Book != null && i < war.Book.Count; i++)
            {
                KeepView v = war.View(war.Book.IdAt(i));
                if (v != null && MathUtil.FlatDistance(v.Origin, p) < FromKeeps) return false;
            }
            Vector3 home;
            return Game.Strongholds == null || !Game.Strongholds.CrystalWarHomeCore(out home) || MathUtil.FlatDistance(home, p) > FromKeeps;
        }

        /// <summary>A standing spot beside a street event: on the ground and not inside a wall (pulled to the middle if needed).</summary>
        public static Vector3 Stand(Vector3 middle, Vector3 want)
        {
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = PedManager.Ground(Vector3.Lerp(want, middle, i * 0.25f) + Vector3.up * 0.5f);
                if (Mathf.Abs(p.y - middle.y) < 2f && !Physics.CheckCapsule(p + Vector3.up * 0.6f, p + Vector3.up * 1.6f, 0.35f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return p;
            }
            return middle;
        }
    }
}
