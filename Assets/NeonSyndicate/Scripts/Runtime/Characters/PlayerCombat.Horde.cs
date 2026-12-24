using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What only happens in a horde: a Grasp that holds his leg, and blows that meet nothing but the small ones.</summary>
    public sealed partial class PlayerCombat
    {
        /// <summary>His pace while something holds his leg. A dodge tears him loose.</summary>
        private const float HeldSpeed = 0.22f;
        /// <summary>A blow has to break this many of the small ones before it earns the slow moment of a big hit.</summary>
        private const int BigSweep = 8;
        private float _heldUntil;

        public bool IsHeld { get { return Time.time < _heldUntil && State != Phase.Dodging; } }

        /// <summary>Something holds him for this long. Not while he rolls or finishes an enemy.</summary>
        public void Held(float seconds)
        {
            if (Invulnerable || P.InVehicle) return;
            _heldUntil = Mathf.Max(_heldUntil, Time.time + Mathf.Clamp(seconds, 0f, 1.2f));
        }

        /// <summary>True when this swing only met small ones of a horde, and too few of them to be a moment of its own.</summary>
        private bool OnlySmallFry()
        {
            int small = 0;
            for (int i = 0; i < _hits.Count; i++)
            {
                if (!Creature.InSwarm(_hits[i])) return false;
                small++;
            }
            return small > 0 && small < BigSweep;
        }
    }
}
