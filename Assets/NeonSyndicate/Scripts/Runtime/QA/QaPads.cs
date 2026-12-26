#if ENABLE_INPUT_SYSTEM && NS_INPUT_SYSTEM
using System.Collections.Generic;
using UnityEngine.InputSystem;

namespace NeonSyndicate
{
    /// <summary>
    /// While a test player holds its pretend controller, the real ones are switched off: one that lies on its stick would
    /// steer the test. Nothing is kept here, the caller keeps the list and hands it back.
    /// </summary>
    internal static class QaPads
    {
        internal static void Hold(List<InputDevice> held)
        {
            foreach (Gamepad g in Gamepad.all)
                if (g.native && g.enabled) held.Add(g);
            for (int i = 0; i < held.Count; i++) InputSystem.DisableDevice(held[i]);
        }

        internal static void Free(List<InputDevice> held)
        {
            for (int i = 0; i < held.Count; i++)
                if (held[i].added) InputSystem.EnableDevice(held[i]);
            held.Clear();
        }
    }
}
#endif
