using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The fighters of one battle, one to four.</summary>
    public sealed class BattleParty
    {
        public readonly List<BattleFighter> All = new List<BattleFighter>(HeartfallRules.MostFighters);

        public int Count { get { return All.Count; } }
        public BattleFighter this[int i] { get { return All[i]; } }

        public void Join(BattleFighter f)
        {
            if (f == null || All.Count >= HeartfallRules.MostFighters) return;
            f.Index = All.Count;
            All.Add(f);
        }

        /// <summary>Whose blow it was, or null for everybody else's.</summary>
        public BattleFighter Of(GameObject source)
        {
            if (source == null) return null;
            for (int i = 0; i < All.Count; i++) if (All[i].Owns(source)) return All[i];
            return null;
        }

        /// <summary>The nearest fighter on the feet, measured on the ground. Null when nobody stands.</summary>
        public BattleFighter Nearest(Vector3 at, HeartfallBook book, float reach = 9999f)
        {
            BattleFighter best = null;
            float least = reach * reach;
            for (int i = 0; i < All.Count; i++)
            {
                if (!All[i].Here || (book != null && !book.IsUp(i))) continue;
                float d = MathUtil.FlatSqrDistance(All[i].Feet, at);
                if (d >= least) continue;
                least = d;
                best = All[i];
            }
            return best;
        }

        /// <summary>The fighter this PC shows its picture to.</summary>
        public BattleFighter Mine { get { for (int i = 0; i < All.Count; i++) if (All[i].Mine) return All[i]; return null; } }
    }
}
