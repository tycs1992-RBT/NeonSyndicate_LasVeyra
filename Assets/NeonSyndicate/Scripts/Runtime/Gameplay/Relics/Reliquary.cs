using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The Reliquary at Hearthspire: a small hall in which every found Artifact stands on show. Stand in.</summary>
    public static class Reliquary
    {
        public static void Build(Transform home, Vector3 ground) { }
        /// <summary>Shows the owned ones (a bit for each), the worn one and lights the newest.</summary>
        public static void Refresh(int owned, int worn, int newest) { }
        public static Vector3 Plinth(int i) { return Vector3.zero; }
        public static void ResetStatics() { }
    }
}
