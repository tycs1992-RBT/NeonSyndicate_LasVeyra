using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The buttons of the arm weapons and the crystal power wheel. Keyboard Y and O (or the two side buttons of a mouse),
    /// on a controller LB with D-pad right or left. The "raw" ones also work while a wheel owns the input.
    /// </summary>
    public static partial class Act
    {
        public const KeyCode ArmKey = KeyCode.Y;
        public const KeyCode PowerWheelKey = KeyCode.O;

        /// <summary>The arm weapon button went down (Y, the front side button of a mouse, or LB with D-pad right). Tap: attack. Hold: the arm wheel.</summary>
        public static bool ArmDown { get { return Free && (GInput.Down(ArmKey) || Side(true, true) || PadChordDown(PadButton.DRight)); } }

        /// <summary>The arm weapon button is held, also while a wheel owns the input.</summary>
        public static bool ArmHeldRaw { get { return GInput.Held(ArmKey) || Side(true, false) || (Pad.Connected && Pad.Held(PadButton.LB) && Pad.Held(PadButton.DRight)); } }

        /// <summary>The power wheel button went down (O, the back side button of a mouse, or LB with D-pad left).</summary>
        public static bool PowerWheelDown { get { return Free && (GInput.Down(PowerWheelKey) || Side(false, true) || ((Game.Player == null || !Game.Player.InVehicle) && PadChordDown(PadButton.DLeft))); } }

        /// <summary>The power wheel button is held, also while the wheel owns the input.</summary>
        public static bool PowerWheelHeldRaw { get { return GInput.Held(PowerWheelKey) || Side(false, false) || (Pad.Connected && Pad.Held(PadButton.LB) && Pad.Held(PadButton.DLeft)); } }

        /// <summary>The two thumb buttons of a mouse, in whichever input system is active.</summary>
        private static bool Side(bool front, bool down)
        {
            if (GInput.Broken) return false;
#if ENABLE_LEGACY_INPUT_MANAGER
            return down ? GInput.MouseDown(front ? 4 : 3) : GInput.Mouse(front ? 4 : 3);
#elif ENABLE_INPUT_SYSTEM && NS_INPUT_SYSTEM
            UnityEngine.InputSystem.Mouse m = UnityEngine.InputSystem.Mouse.current;
            if (m == null) return false;
            UnityEngine.InputSystem.Controls.ButtonControl b = front ? m.forwardButton : m.backButton;
            return down ? b.wasPressedThisFrame : b.isPressed;
#else
            return false;
#endif
        }
    }
}
