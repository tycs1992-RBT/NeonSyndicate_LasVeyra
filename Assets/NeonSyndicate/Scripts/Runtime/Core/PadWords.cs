using System;
using System.Text;

namespace NeonSyndicate
{
    /// <summary>
    /// Messages name keyboard keys ("Tap N to call it"). With a controller in hand the same message names its buttons. Used
    /// for every note, banner and goal line; Rewrite itself is pure and tested.
    /// </summary>
    public static class PadWords
    {
        /// <summary>True while a controller is connected and was used last.</summary>
        public static bool Active { get { return Pad.Connected && Pad.LastUsed; } }

        /// <summary>One of two texts, for messages that need another sentence on a controller.</summary>
        public static string Pick(string keys, string pad) { return Active ? pad : keys; }

        /// <summary>The message for the device in hand.</summary>
        public static string Now(string text) { return Active ? Rewrite(text, Pad.Tag) : text; }

        /// <summary>Puts the buttons of a controller in the place of the keys that messages use. Other words stay as they are.</summary>
        public static string Rewrite(string text, Func<PadButton, string> tag)
        {
            if (string.IsNullOrEmpty(text) || tag == null) return text;
            string use = tag(PadButton.North), guard = tag(PadButton.LB) + " + ", call = guard + tag(PadButton.DDown), help = guard + tag(PadButton.DUp);
            string s = text;
            s = Swap(s, "Press Enter to retry", "Hold " + tag(PadButton.South) + " to retry");
            s = Swap(s, "ress E", "ress " + use);
            s = Swap(s, "ress F", "ress " + use);
            s = Swap(s, "Use E / interact", "Press " + use);
            s = Swap(s, "use E", "press " + use);
            s = Swap(s, "ress Enter", "ress " + tag(PadButton.South));
            s = Swap(s, "Press J", "Hold " + tag(PadButton.DUp));
            s = Swap(s, "press J", "hold " + tag(PadButton.DUp));
            s = Swap(s, "ap N", "ap " + call);
            s = Swap(s, "old N", "old " + call);
            s = Swap(s, "ap U", "ap " + help);
            s = Swap(s, "old U", "old " + help);
            s = Swap(s, "(U)", "(" + help + ")");
            s = Swap(s, "U for its assist", help + " for its assist");
            s = Swap(s, "[B]", guard + tag(PadButton.RT));
            s = Swap(s, "[Caps]", guard + tag(PadButton.RB));
            return s;
        }

        /// <summary>Replaces whole words only: "Tap N" is a key, "Tap Nico" is not.</summary>
        private static string Swap(string text, string from, string to)
        {
            int at = text.IndexOf(from, StringComparison.Ordinal);
            if (at < 0) return text;
            StringBuilder sb = new StringBuilder(text.Length + 24);
            int done = 0;
            while (at >= 0)
            {
                int end = at + from.Length;
                bool whole = end >= text.Length || !(char.IsLetterOrDigit(text[end]) || text[end] == '\'') || !char.IsLetterOrDigit(from[from.Length - 1]);
                bool begins = at == 0 || !char.IsLetterOrDigit(text[at - 1]) || char.IsLower(from[0]);
                if (whole && begins)
                {
                    sb.Append(text, done, at - done).Append(to);
                    done = end;
                }
                at = text.IndexOf(from, end, StringComparison.Ordinal);
            }
            return sb.Append(text, done, text.Length - done).ToString();
        }
    }
}
