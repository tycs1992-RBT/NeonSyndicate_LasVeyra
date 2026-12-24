using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The breaches: tears that open across the map, pour out waves of swarmers and end in a horde boss and a chest. Stand in
    /// until the whole system comes: only the debug call for a boss alone exists.
    /// </summary>
    public sealed partial class HordeSystem : MonoBehaviour
    {
        /// <summary>A horde boss of a tier 12 m in front of him.</summary>
        public static HordeBoss DebugBoss(int tier) { return HordeBoss.DebugStart(tier); }
    }
}
