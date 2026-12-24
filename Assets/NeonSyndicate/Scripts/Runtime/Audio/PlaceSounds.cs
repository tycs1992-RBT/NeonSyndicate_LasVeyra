using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The sound beds of the six hidden places and the beats of a visit. Stand in.</summary>
    public static class PlaceSounds
    {
        public static void Bed(PlaceId id, Transform at, bool done) { }
        /// <summary>Beats: 0 the storm takes his wings, 1 a door opens, 2 the wheel is solved, 3 the guardian wakes, 4 he falls, 5 the Artifact rises.</summary>
        public static void Beat(PlaceId id, int beat, Vector3 at) { }
        public static void ResetStatics() { }
    }
}
