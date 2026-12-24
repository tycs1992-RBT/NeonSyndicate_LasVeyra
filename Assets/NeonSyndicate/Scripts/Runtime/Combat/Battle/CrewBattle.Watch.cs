using UnityEngine;

namespace NeonSyndicate
{
    public sealed partial class CrewBattle
    {
        /// <summary>
        /// The bolt that reaches this point first: who sent it, its best answer and the seconds until it is there. False when
        /// none flies this way (the fight tester answers bolts by it).
        /// </summary>
        internal bool NextBolt(Vector3 chest, out NpcController owner, out BattleAnswer best, out float left)
        {
            owner = null;
            best = BattleAnswer.None;
            left = float.MaxValue;
            for (int i = 0; i < _bolts.Count; i++)
            {
                Bolt b = _bolts[i];
                Vector3 to = chest - b.At;
                if (Vector3.Angle(to, b.Way) > 16f) continue;
                float t = Mathf.Max(0f, to.magnitude - 0.55f) / Mathf.Max(1f, b.Speed);
                if (t >= left) continue;
                left = t;
                owner = b.Owner;
                best = b.Best;
            }
            return best != BattleAnswer.None;
        }
    }
}
