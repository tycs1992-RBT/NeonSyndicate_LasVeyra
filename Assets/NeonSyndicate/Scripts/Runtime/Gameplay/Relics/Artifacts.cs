using System;

namespace NeonSyndicate
{
    /// <summary>The twelve Artifacts: which he owns and the one he wears. Stand in until the builder delivers it.</summary>
    public static partial class Artifacts
    {
        public static event Action Changed;
        public static int Worn { get { return -1; } }
        public static bool Owns(int id) { return false; }
        public static bool Grant(int id) { return false; }
        public static bool Wear(int id) { return false; }
        internal static void RaiseChanged() { if (Changed != null) Changed(); }
        public static void ResetStatics() { Changed = null; }
    }
}
