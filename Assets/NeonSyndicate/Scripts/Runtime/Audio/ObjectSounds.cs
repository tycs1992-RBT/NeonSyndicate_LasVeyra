using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>One sound for each kind of object as it opens. Stand in.</summary>
    public static class ObjectSounds
    {
        public static void Open(ObjKind k, WarFamily f, Vector3 at) { }
        /// <summary>He struck it with the wrong family: a dull knock and a hint of the right one.</summary>
        public static void Refuse(ObjKind k, WarFamily needs, Vector3 at) { }
        public static void ResetStatics() { }
    }
}
