using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Two buttons of a controller together: the first is held while the second is pressed.</summary>
    public struct PadChord
    {
        public readonly PadButton Hold;
        public readonly PadButton Press;
        /// <summary>Works in a vehicle too, because driving has no use for these two buttons together.</summary>
        public readonly bool Driving;

        public PadChord(PadButton hold, PadButton press, bool driving)
        {
            Hold = hold;
            Press = press;
            Driving = driving;
        }

        /// <summary>The chord as the controls table writes it, for example "{LB} + {Select}".</summary>
        public string Text { get { return "{" + Hold + "} + {" + Press + "}"; } }

        /// <summary>True when both chords are the same two buttons.</summary>
        public bool Same(PadChord other) { return Hold == other.Hold && Press == other.Press; }
    }

    /// <summary>
    /// The controller buttons of the actions that only had a key (engine-free, tested offline). The buttons themselves are
    /// read in Act.Menus.cs. Taken lists the chords the game used before, so a test finds a clash at once.
    /// </summary>
    public static class PadChords
    {
        /// <summary>Hold: the weapon wheel. The right stick points, letting go takes the gun.</summary>
        public static readonly PadChord Wheel = new PadChord(PadButton.LB, PadButton.Select, true);
        /// <summary>The help over the running game; again: the next page.</summary>
        public static readonly PadChord Help = new PadChord(PadButton.LT, PadButton.Select, false);
        /// <summary>The GEAR page of the pause menu.</summary>
        public static readonly PadChord Gear = new PadChord(PadButton.LB, PadButton.Start, false);
        /// <summary>The BUILD page of the pause menu.</summary>
        public static readonly PadChord Build = new PadChord(PadButton.LT, PadButton.Start, false);
        /// <summary>Tap: the power before the chosen one. Holding it opens the power wheel, as before.</summary>
        public static readonly PadChord Before = new PadChord(PadButton.LB, PadButton.DLeft, false);

        /// <summary>The new chords.</summary>
        public static readonly PadChord[] New = { Wheel, Help, Gear, Build };

        /// <summary>Chords on foot that other parts of the game read.</summary>
        public static readonly PadChord[] Taken =
        {
            new PadChord(PadButton.LB, PadButton.RB, true), // Third Eye, held: the Veil
            new PadChord(PadButton.LB, PadButton.RT, false), // off hand special (with a gun out: cast the power)
            new PadChord(PadButton.LB, PadButton.DDown, true), // pet: follow, wait, call
            new PadChord(PadButton.LB, PadButton.DUp, true), // pet: assist, heart wheel
            new PadChord(PadButton.LB, PadButton.DLeft, false), // power wheel; a tap casts the chosen power with bare hands
            new PadChord(PadButton.LB, PadButton.DRight, false), // form wheel; a tap draws or puts away the gun
            new PadChord(PadButton.LT, PadButton.RB, false), // far move of the main gauntlet
            new PadChord(PadButton.LT, PadButton.RT, false), // the same with the heavy button
            new PadChord(PadButton.LT, PadButton.R3, false) // other shoulder
        };

        /// <summary>A wheel let go before this many seconds was only tapped: too short to read it, wherever the stick points.</summary>
        public const float TapSeconds = 0.2f;

        /// <summary>True when the button of a wheel was only tapped.</summary>
        public static bool IsTap(float seconds) { return seconds < TapSeconds; }

        /// <summary>The unlocked power before the chosen one, going round; the same one when there is no other.</summary>
        public static int PowerBefore(bool[] unlocked, int chosen)
        {
            if (unlocked == null || unlocked.Length == 0) return chosen;
            int n = unlocked.Length;
            for (int step = 1; step <= n; step++)
            {
                int i = (((chosen - step) % n) + n) % n;
                if (unlocked[i]) return i;
            }
            return chosen;
        }

        /// <summary>Where a wheel pointer goes for a stick: full length in its direction, or unchanged in the middle.</summary>
        public static Vector2 Point(Vector2 now, Vector2 stick, float length)
        {
            return stick.magnitude > 0.5f ? stick.normalized * length : now;
        }
    }
}
