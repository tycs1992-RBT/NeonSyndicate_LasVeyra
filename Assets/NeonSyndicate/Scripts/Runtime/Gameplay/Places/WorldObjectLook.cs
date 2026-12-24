using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The looks of the things a gauntlet opens (ObjKind). Stand in: plain blocks until the maker delivers them.</summary>
    public static class WorldObjectLook
    {
        /// <summary>One object, shut or open, at the origin with its front towards +z.</summary>
        public static GameObject Make(ObjKind k, WarFamily f, bool open)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Object " + k;
            return go;
        }

        /// <summary>The 0.6 seconds in which an object answers in its family; it stays open afterwards.</summary>
        public static void Open(GameObject g, ObjKind k, WarFamily f) { }

        /// <summary>A cheap shape for far away.</summary>
        public static Mesh Far(ObjKind k, out Material m) { m = null; return null; }
    }
}
