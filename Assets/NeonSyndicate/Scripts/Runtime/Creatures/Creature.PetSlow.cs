using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Frost on a creature: for a few seconds it moves slower. Set by a pet with the Glass heart, never on a boss.</summary>
    public sealed partial class Creature
    {
        private float _frostUntil;
        private float _frostSpeed = 1f;

        /// <summary>Slows the creature to a part of its speed for some seconds. Bosses and great beasts do not feel it.</summary>
        public void Frost(float speed, float seconds)
        {
            if (IsDead || IsBossLike || ResonanceSystem.IsBossLike(this)) return;
            _frostSpeed = Mathf.Clamp(speed, 0.3f, 1f);
            _frostUntil = Mathf.Max(_frostUntil, Time.time + Mathf.Clamp(seconds, 0f, 8f));
        }

        /// <summary>1 when it is not frosted, else the part of its speed that is left.</summary>
        private float FrostSpeed { get { return Time.time < _frostUntil ? _frostSpeed : 1f; } }
    }
}
