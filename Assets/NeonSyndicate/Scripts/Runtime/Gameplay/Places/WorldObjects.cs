using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>All objects of the world a gauntlet can work on. Stand in until the builder delivers it.</summary>
    public sealed partial class WorldObjects
    {
        /// <summary>An object was opened, woken, broken or grown.</summary>
        public static event Action<ObjSpot> Opened;

        public bool IsOpen(int id) { return false; }
        public int Add(ObjSpot s) { return s.Id; }
        public void Strike(WarFamily f, Vector3 at, float reach) { }

        internal static void RaiseOpened(ObjSpot s) { if (Opened != null) Opened(s); }
        public static void ResetStatics() { Opened = null; }
    }
}
