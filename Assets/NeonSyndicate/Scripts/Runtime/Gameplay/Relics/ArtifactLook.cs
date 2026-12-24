using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The models of the twelve Artifacts. Stand in.</summary>
    public static class ArtifactLook
    {
        /// <summary>One Artifact, its largest side as long as size, its middle at the origin.</summary>
        public static GameObject Model(int id, float size) { return new GameObject("Artifact " + id); }
    }
}
