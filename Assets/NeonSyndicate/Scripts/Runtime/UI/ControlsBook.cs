using System;
using System.Collections.Generic;
using System.Text;

namespace NeonSyndicate
{
    /// <summary>One line of the controls help: what it does, the keys, the controller buttons.</summary>
    public struct ControlsRow
    {
        public readonly string Action;
        public readonly string Keys;
        /// <summary>Button names in braces ({LB}, {A}, {Up}) are replaced by the names of the pad that is plugged in.</summary>
        public readonly string Buttons;

        public ControlsRow(string action, string keys, string buttons)
        {
            Action = action;
            Keys = keys;
            Buttons = buttons;
        }
    }

    /// <summary>A headed group of lines.</summary>
    public sealed class ControlsSection
    {
        public readonly string Title;
        public readonly ControlsRow[] Rows;

        public ControlsSection(string title, params ControlsRow[] rows)
        {
            Title = title;
            Rows = rows;
        }
    }

    /// <summary>
    /// Every control of the game in one table (engine-free, tested offline), short enough to read in play. The CONTROLS
    /// page and the F1 help are drawn from it, for the keyboard or for the controller. Keep it in step with
    /// Docs/CONTROLS.md, which has the long version.
    /// </summary>
    public static class ControlsBook
    {
        public const int OnFoot = 0;
        public const int Driving = 8;

        private static ControlsRow R(string action, string keys, string buttons) { return new ControlsRow(action, keys, buttons); }

        private static readonly ControlsSection[] All =
        {
            new ControlsSection("ON FOOT",
                R("Move", "W A S D", "Left stick"),
                R("Look around", "Mouse", "Right stick"),
                R("Sprint", "Hold Shift", "Hold {B}"),
                R("Dodge roll", "Tap Shift", "Tap {B}"),
                R("Walk", "Alt", "Left stick part way"),
                R("Jump, climb, vault", "Space", "{A}"),
                R("Crouch, sneak", "Ctrl", "{L3}"),
                R("Talk, use, open", "E", "{Y}"),
                R("Get in a vehicle", "F", "{Y}"),
                R("Drink a tonic (heals)", "Q", "{X}"),
                R("Lock on", "Z or middle mouse", "{R3}"),
                R("Next target", "Swipe the mouse", "Flick the right stick"),
                R("Camera view", "V", "Hold {Up}"),
                R("Other shoulder", "C", "{R3} while aiming")),
            new ControlsSection("CRYSTAL HANDS",
                R("Crystal fists", "Left mouse, again and again", "{RB}, again and again"),
                R("Charged fist", "Hold left mouse, let go", "Hold {RT}, let go"),
                R("Uppercut, then slam", "2 hits, then hold it twice", "{RB} twice, {RT} twice"),
                R("Dash punch", "Left mouse in a sprint", "{RB} in a sprint"),
                R("Ground pound", "In the air, hold left mouse", "In the air, {RT}"),
                R("Palm blast", "Hold right mouse, left mouse", "Hold {LT}, tap {RB}"),
                R("Twin beam", "Hold right mouse, hold left", "Hold {LT}, hold {RB}"),
                R("Shard volley", "Hold right mouse, tap R", "Hold {LT}, tap {X}"),
                R("Clap, change your pair", "R", "{X}"),
                R("Giant hand", "E when an enemy sways", "{Y} when an enemy sways"),
                R("Far move of your style", "Hold right mouse, tap X", "Hold {LT}, tap {RT}"),
                R("Special of the second pair", "X", "{LB} + {RT}"),
                R("Quick powers", "1 to 4", "Tap {Sides}, {Up}, {Down}"),
                R("Style wheel", "Hold Y, point, let go", "Hold {LB} + {Right}, right stick")),
            new ControlsSection("BLADES AND FISTS",
                R("Light attack", "Left mouse", "{RB}"),
                R("Heavy attack", "Hold left mouse", "{RT}, hold to charge"),
                R("Combo endings", "1 to 3 light, then a heavy", "{RB} 1 to 3 times, then {RT}"),
                R("Guard", "Hold right mouse", "Hold {LB}"),
                R("Parry and counter", "Right mouse in time, then left", "{LB} in time, then {RB}"),
                R("Finisher (FINISH shows)", "E or a heavy attack", "{Y} or {RT}"),
                R("Strike another enemy", "Movement keys and attack", "Left stick and {RB}"),
                R("Every special move", "Pause > MALIK > MOVES", "Pause > MALIK > MOVES")),
            new ControlsSection("GUNS",
                R("Aim", "Hold right mouse", "Hold {LT}"),
                R("Fire", "Left mouse", "{RT}"),
                R("Reload", "R", "Tap {Down}"),
                R("Perfect reload", "R again in the gold part", "Again in the gold part"),
                R("Next weapon", "Mouse wheel", "Tap {Sides}"),
                R("Weapon wheel", "Hold Tab, point, let go", "@wheel"),
                R("Throw a grenade", "G", "Hold {Down}"),
                R("Gadget 1 or 2", "Hold 1 or 2, let go", "Hold {Sides}, let go"),
                R("Pick up a gun", "E (hold: use it at once)", "{Y} (hold: use it at once)")),
            new ControlsSection("COVER",
                R("Take cover (ring shows)", "X", "{A}"),
                R("Look out and aim", "Hold right mouse", "Hold {LT}"),
                R("Blind fire", "Left mouse", "{RT}"),
                R("Round the corner", "At the end, tap X", "At the end, tap {A}"),
                R("Dash to the next cover", "Look at it, hold X", "Look at it, hold {A}"),
                R("Shoot on the run", "Left mouse in the dash", "{RT} in the dash"),
                R("Lean out at the end", "Right mouse and A or D", "{LT} and left stick"),
                R("Over the cover", "Space", "Tap {A}"),
                R("Leave the cover", "Tap X, or pull away", "{B}, or pull away")),
            new ControlsSection("CRYSTAL POWERS",
                R("Cast the power", "B", "{LB} + {RT}"),
                R("Next power", "]", "Tap {Up}"),
                R("Power before", "[", "@before"),
                R("Power wheel", "Hold O, point, let go", "Hold {LB} + {Left}, right stick"),
                R("Resonance burst", "Mark it, then R or X", "Mark it, then {X} or {LB} + {RT}"),
                R("Fusion of two elements", "Set it off with another element", "Set it off with another element"),
                R("Third Eye (slow time)", "T or Caps Lock", "{LB} + {RB}"),
                R("Through the Veil", "Hold T", "Hold {LB} + {RB}")),
            new ControlsSection("PETS",
                R("Follow or wait", "N", "{LB} + {Down}"),
                R("Call it, or fuse on your bike", "Hold N", "Hold {LB} + {Down}"),
                R("Attack, or show the way", "U", "{LB} + {Up}"),
                R("Strike together (bar full)", "U near an enemy", "{LB} + {Up} near an enemy"),
                R("Heart wheel", "Hold U, point, let go", "Hold {LB} + {Up}, right stick"),
                R("Link Strike", "Cast an element the pet lacks", "Cast an element the pet lacks")),
            new ControlsSection("TRAVEL",
                R("Surge (super speed)", "Ctrl while sprinting", "{L3} while sprinting"),
                R("Super leap", "Ctrl, hold Space, let go", "{L3}, hold {A}, let go"),
                R("Glide", "Hold Space in the air", "Hold {A} in the air"),
                R("Fly, stop flying", "Space twice in the air", "{A} twice in the air"),
                R("Rise, sink, fast", "Space, Ctrl, Shift", "{A}, {L3}, {B}"),
                R("Dive, then slam", "Ctrl in the air, Ctrl again", "{L3} in the air, twice"),
                R("Climb a wall", "Space at the wall", "{A} at the wall"),
                R("Takedown, lift a person", "E", "{Y}"),
                R("Throw the person", "Left mouse", "{RB}")),
            new ControlsSection("DRIVING",
                R("Gas, brake", "W, S", "{RT}, {LT}"),
                R("Steer", "A D", "Left stick"),
                R("Handbrake", "Space", "{RB} or {B}"),
                R("Boost", "Shift", "{A}"),
                R("Horn, warden call", "E", "{L3}"),
                R("Lights", "H", "Tap {Down}"),
                R("Look behind", "C", "{R3}"),
                R("Shoot", "Right and left mouse", "{LB} + {RB}"),
                R("Cast the power", "B", "{X}"),
                R("Song crystal", "Comma, period", "Tap {Sides}"),
                R("Song crystal quiet", "Slash", "Hold {Down}"),
                R("Side jobs", "J", "Hold {Up}"),
                R("Into your ride hall", "E on the blue ring", "{L3} on the blue ring"),
                R("Bike trick in the air", "Space + W A S D", "{RB} + left stick"),
                R("Get out", "F", "{Y}")),
            new ControlsSection("HOME AND WAR",
                R("Raise the Resonator core", "E at the core", "{Y} at the core"),
                R("Build, repair, call the night", "E at the desk", "{Y} at the desk"),
                R("Waygate, chest of the night", "E", "{Y}"),
                R("Styles, Strains and sockets", "Pause > MALIK > GAUNTLETS", "Pause > MALIK > GAUNTLETS")),
            new ControlsSection("MAP AND MENUS",
                R("Pause", "Esc", "{Start}"),
                R("Map", "M", "{Select}"),
                R("Speaking slate", "P", "Hold {Select}"),
                R("Gear page", "I", "@gear"),
                R("Build page", "K", "@build"),
                R("This help", "F1", "@help"),
                R("Menu: page, group", "Q E, 1 to 6", "{LB} {RB}, {LT} {RT}"),
                R("Map: waypoint", "Click or Enter", "{A}"),
                R("Map: Malik, next mark", "Home, N", "{X}, {Y}")),
            new ControlsSection("STORY",
                R("Next line", "Enter", "{A}"),
                R("Skip the talk", "Backspace", "{B}"),
                R("Skip the ending", "Hold Backspace", "Hold {B}"),
                R("Credits: faster, leave", "Hold Space, Backspace", "Hold {RT}, {B}"),
                R("Go on after a failed mission", "Enter", "Hold {A}"),
                R("Start again, leave a mission", "Pause > NOW > BRIEF", "Pause > NOW > BRIEF"))
        };

        /// <summary>Buttons that are chords of the menu stage; one place, so the table and the game cannot differ.</summary>
        private static string Chord(string id)
        {
            switch (id)
            {
                case "@wheel": return "Hold " + PadChords.Wheel.Text;
                case "@before": return "Tap {LB} + {Left}";
                case "@gear": return PadChords.Gear.Text;
                case "@build": return PadChords.Build.Text;
                case "@help": return PadChords.Help.Text;
                default: return id;
            }
        }

        public static int Count { get { return All.Length; } }

        public static ControlsSection Section(int i)
        {
            return All[i];
        }

        /// <summary>The text of the second column: keys, or controller buttons with their names from the function (it gets
        /// the word in the braces, for example LB or Up).</summary>
        public static string Text(ControlsRow row, bool pad, Func<string, string> name)
        {
            if (!pad) return row.Keys;
            string t = row.Buttons.StartsWith("@", StringComparison.Ordinal) ? Chord(row.Buttons) : row.Buttons;
            StringBuilder sb = new StringBuilder(t.Length + 16);
            for (int i = 0; i < t.Length; i++)
            {
                int end = t[i] == '{' ? t.IndexOf('}', i) : -1;
                if (end < 0) { sb.Append(t[i]); continue; }
                string token = t.Substring(i + 1, end - i - 1);
                sb.Append(name != null ? name(token) : token);
                i = end;
            }
            if (sb.Length > 0) sb[0] = char.ToUpperInvariant(sb[0]);
            return sb.ToString();
        }

        /// <summary>The order of the sections: driving first in a vehicle, else as in the table.</summary>
        public static int[] Order(bool inVehicle)
        {
            int[] order = new int[All.Length];
            int k = 0;
            if (inVehicle) order[k++] = Driving;
            for (int i = 0; i < All.Length; i++) if (!inVehicle || i != Driving) order[k++] = i;
            return order;
        }

        /// <summary>Puts blocks of these heights into columns, in order and never split, so that the tallest column is as low
        /// as possible. Returns the column of every block.</summary>
        public static int[] Balance(IList<float> heights, int columns)
        {
            int n = heights != null ? heights.Count : 0;
            int cols = Math.Max(1, columns);
            List<float> tries = new List<float>();
            for (int i = 0; i < n; i++)
            {
                float sum = 0f;
                for (int j = i; j < n; j++) { sum += heights[j]; tries.Add(sum); }
            }
            tries.Sort();
            int[] col = new int[n];
            for (int t = 0; t < tries.Count; t++)
                if (Fill(heights, tries[t] + 0.01f, col) <= cols) return col;
            return col;
        }

        /// <summary>Puts blocks into columns no higher than room, in order. Returns how many columns that takes. Column
        /// numbers run on over the pages: column c of page p is p * columns + c.</summary>
        public static int Fill(IList<float> heights, float room, int[] columnOf)
        {
            int c = 0;
            float used = 0f;
            for (int i = 0; i < heights.Count; i++)
            {
                if (used > 0f && used + heights[i] > room) { c++; used = 0f; }
                columnOf[i] = c;
                used += heights[i];
            }
            return heights.Count == 0 ? 0 : c + 1;
        }
    }
}
