using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The shard storm round a hidden place that takes Flight and the Super Leap. Stand in.</summary>
    public static class PlaceStorm
    {
        /// <summary>True where he may not fly or leap far.</summary>
        public static bool NoFlight(Vector3 p) { return false; }
        public static void ResetStatics() { }
    }
}
