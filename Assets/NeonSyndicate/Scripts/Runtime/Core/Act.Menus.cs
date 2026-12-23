using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The controller buttons of the weapon wheel, the help, the GEAR page and the BUILD page (the chords stand in
    /// PadChords). On foot only, except the weapon wheel. The second button is used up, so it opens neither map nor phone.
    /// </summary>
    public static partial class Act
    {
        private static bool Chord(PadChord c, bool anywhere)
        {
            if (!PadFree || !Pad.Held(c.Hold) || !Pad.Down(c.Press)) return false;
            if (!anywhere && !c.Driving && (Game.Player == null || Game.Player.InVehicle)) return false;
            Pad.Consume(c.Press);
            return true;
        }

        /// <summary>The weapon wheel is wanted: Tab, or LB with View (Create). An open wheel stays until View is let go.</summary>
        public static bool WeaponWheelHeld(bool open)
        {
            if (GInput.Held(Keys.WeaponWheel) || MenuDebug.HoldWheel) return true;
            return open ? Pad.Connected && Pad.Held(PadChords.Wheel.Press) : Chord(PadChords.Wheel, false);
        }

        /// <summary>The right stick for an open wheel, also while the wheel owns the input.</summary>
        public static Vector2 WheelStick { get { return Pad.Connected ? Pad.RightStick : Vector2.zero; } }

        /// <summary>The next gun of the slot while the weapon wheel is open: RB (R1).</summary>
        public static bool WheelNext { get { return Pad.Connected && Pad.Down(PadButton.RB); } }

        /// <summary>LT with View (Create): the help. While it is open also in a vehicle, so it can always be closed.</summary>
        public static bool HelpChord(bool open) { return Chord(PadChords.Help, open); }

        /// <summary>LB with Menu (Options): the GEAR page. Ask before Act.Pause, which reads the same button.</summary>
        public static bool GearChord { get { return Chord(PadChords.Gear, false); } }

        /// <summary>LT with Menu (Options): the BUILD page. Ask before Act.Pause, which reads the same button.</summary>
        public static bool BuildChord { get { return Chord(PadChords.Build, false); } }

        /// <summary>The power wheel was only tapped on a controller: take the power before the chosen one.</summary>
        public static bool PowerTap(float seconds) { return Pad.Connected && Pad.LastUsed && PadChords.IsTap(seconds); }
    }
}
