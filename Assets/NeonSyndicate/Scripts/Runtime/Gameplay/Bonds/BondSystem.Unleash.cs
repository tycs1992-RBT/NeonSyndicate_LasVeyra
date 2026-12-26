using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Unleash (first shell, filled in with the effects).</summary>
    public sealed partial class BondSystem
    {
        /// <summary>True while the ancient sire fights.</summary>
        public bool UnleashOn { get { return false; } }

        /// <summary>What is left of it, 1 to 0.</summary>
        internal float UnleashLeft01 { get { return 0f; } }

        private void TickUnleash(CompanionRecord r, PlayerController pl, float dt) { }

        private void EndUnleash(bool show) { }
    }
}
