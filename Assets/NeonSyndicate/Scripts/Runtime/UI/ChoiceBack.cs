using System;

namespace NeonSyndicate
{
    /// <summary>
    /// Which answer of a question card means no. Esc and B press that one, so every offer can be left with the same key as
    /// every other page. A question that has no such answer (Mercy or Power) can only be answered.
    /// </summary>
    public static class ChoiceBack
    {
        private static readonly string[] Words = { "NOT NOW", "LEAVE", "LEAVE IT", "DISMISS", "CLOSE", "BACK", "NO", "CANCEL", "NEVER MIND", "MAYBE LATER" };

        /// <summary>The place of the refusing answer, or -1 when every answer decides something.</summary>
        public static int Answer(string[] options)
        {
            if (options == null) return -1;
            for (int i = options.Length - 1; i >= 0; i--)
            {
                string text = options[i] == null ? "" : options[i].Trim();
                foreach (string w in Words) if (string.Equals(text, w, StringComparison.OrdinalIgnoreCase)) return i;
            }
            return -1;
        }
    }
}
