using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The toll of a test fight: which hand move took how much from the enemies, and when and by what each of them fell.</summary>
    public sealed partial class FightWalk
    {
        private readonly float[] _toll = new float[(int)HandMove.Count + 2];
        private readonly int[] _tollSeen = new int[(int)HandMove.Count];
        private readonly StringBuilder _tollFalls = new StringBuilder();
        private int _tollMove = -1;
        private float _tollAt = -9f;

        private void TollStart()
        {
            for (int i = 0; i < _toll.Length; i++) _toll[i] = 0f;
            for (int i = 0; i < _tollSeen.Length; i++) _tollSeen[i] = ArmWeapons.DoneCount((HandMove)i);
            _tollFalls.Length = 0;
            _tollMove = -1;
            _tollAt = -9f;
        }

        /// <summary>Once a frame: the hand move he did last.</summary>
        private void TollTick()
        {
            for (int i = 0; i < _tollSeen.Length; i++)
            {
                int now = ArmWeapons.DoneCount((HandMove)i);
                if (now == _tollSeen[i]) continue;
                _tollSeen[i] = now;
                _tollMove = i;
                _tollAt = Time.time;
            }
        }

        /// <summary>Where a hit came from: a hand move, the pet, or anything else (the last place of the list).</summary>
        private int TollFrom(DamageInfo info)
        {
            if (info.Origin == DamageOrigin.Companion) return (int)HandMove.Count;
            return _tollMove >= 0 && Time.time - _tollAt < 2.2f ? _tollMove : (int)HandMove.Count + 1;
        }

        private static string TollName(int i) { return i < (int)HandMove.Count ? ((HandMove)i).ToString() : i == (int)HandMove.Count ? "pet" : "other"; }

        private void TollHurt(CharacterBase who, DamageInfo info)
        {
            if (who == null || who.Health == null) return;
            float lost = who.Health.LastApplied + who.Health.LastArmorApplied;
            int from = TollFrom(info);
            _toll[from] += lost;
            if (who.Health.Health > 0f) return;
            NpcController n = who as NpcController;
            if (_tollFalls.Length > 0) _tollFalls.Append(", ");
            _tollFalls.Append((Time.time - _firstHit).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)).Append(" s ")
                .Append(n != null ? n.CrewKind.ToString() : who.name).Append(" (").Append(Mathf.RoundToInt(who.Health.MaxHealth)).Append(") by ").Append(TollName(from)).Append(' ').Append(Mathf.RoundToInt(lost));
        }

        private string TollLine()
        {
            StringBuilder b = new StringBuilder("   toll:");
            for (int i = 0; i < _toll.Length; i++) if (_toll[i] > 0.5f) b.Append(' ').Append(TollName(i)).Append(' ').Append(Mathf.RoundToInt(_toll[i]));
            return b.Append("; fell: ").Append(_tollFalls).ToString();
        }
    }
}
