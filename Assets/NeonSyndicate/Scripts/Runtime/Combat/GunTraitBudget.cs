using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Keeps the traits of a gun honest (engine-free, tested offline). On the enemies being shot, everything the traits add
    /// (stronger shots, lightning, seekers, bursts) stays below a share of the plain damage; on everybody else it stays below
    /// a share of the gun's damage per second. So three or four traits on one gun never stack into nonsense.
    /// </summary>
    public sealed class GunTraitBudget
    {
        private const int Slots = 4;
        /// <summary>Seconds after which an enemy that was no longer shot starts afresh.</summary>
        public const float Forget = 6f;

        private readonly int[] _id = new int[Slots];
        private readonly float[] _plain = new float[Slots], _extra = new float[Slots], _at = new float[Slots];
        private float _area = 60f, _areaAt = -99f, _rate = 60f;

        /// <summary>Forgets every enemy and fills the share for the others.</summary>
        public void Clear()
        {
            for (int i = 0; i < Slots; i++)
            {
                _id[i] = 0;
                _plain[i] = _extra[i] = _at[i] = 0f;
            }
            _area = _rate * GunTraitRules.AreaShare;
            _areaAt = -99f;
        }

        /// <summary>The gun in hand does this much damage per second (it sets the share for the other enemies).</summary>
        public void Rate(float damagePerSecond) { _rate = Mathf.Clamp(damagePerSecond, 10f, 100000f); }

        /// <summary>A shot of the gun itself struck an enemy: its plain damage and what trait boosts added to it.</summary>
        public void Direct(int target, float plain, float boost, float now)
        {
            if (target == 0 || !(plain > 0f)) return;
            int i = Find(target, now);
            if (i < 0)
            {
                i = 0;
                for (int k = 1; k < Slots; k++) if (_at[k] < _at[i] || _id[k] == 0) i = k;
                _id[i] = target;
                _plain[i] = _extra[i] = 0f;
            }
            _plain[i] += plain;
            _extra[i] += Mathf.Max(0f, boost);
            _at[i] = now;
        }

        /// <summary>
        /// How much of the wanted trait damage this enemy may take now (0 when the share is used up). The answer is already
        /// booked. A leftover too small to notice counts as nothing.
        /// </summary>
        public float Allow(int target, float want, float now)
        {
            if (!(want > 0f)) return 0f;
            int i = target != 0 ? Find(target, now) : -1;
            float left;
            if (i >= 0) left = _plain[i] * (GunTraitRules.MaxTogether - 1f) - _extra[i];
            else
            {
                float most = _rate * GunTraitRules.AreaShare;
                _area = Mathf.Min(most, _area + Mathf.Clamp(now - _areaAt, 0f, 2f) * most);
                _areaAt = now;
                left = _area;
            }
            float give = Mathf.Min(want, left);
            if (give < want * 0.15f) return 0f;
            if (i >= 0) _extra[i] += give;
            else _area -= give;
            return give;
        }

        private int Find(int target, float now)
        {
            for (int i = 0; i < Slots; i++) if (_id[i] == target && now - _at[i] <= Forget) return i;
            return -1;
        }
    }
}
