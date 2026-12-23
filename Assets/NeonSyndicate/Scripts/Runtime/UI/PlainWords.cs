using System.Text.RegularExpressions;

namespace NeonSyndicate
{
    /// <summary>
    /// Keeps work names out of the player's sight. The parts of this game carry short codes from their making (two digits and a
    /// letter, or a letter and a digit). <see cref="Clean"/> takes them out of a text just before it is shown; ids, logs and the F2
    /// debug pages keep them. Engine-free, so the rules are tested offline.
    /// </summary>
    public static class PlainWords
    {
        private const string Code = @"(?:0[1-9](?!AM|PM)[A-Z]{1,2}[0-9]?(?:-[A-Z]{1,2})?|H[1-9][A-Z]?|FR[0-9]{2}[A-Z]?|FR-V[0-9]|WR[0-9]{2}(?:-?[A-Z][0-9]?)?|V0)";
        private static readonly Regex InBrackets = new Regex(@"\s*\(" + Code + @"\)", RegexOptions.CultureInvariant);
        private static readonly Regex Alone = new Regex(@"(?<![A-Za-z0-9_])" + Code + @"(?![A-Za-z0-9_])[ ]?", RegexOptions.CultureInvariant);

        /// <summary>The same text without work codes, with a capital letter in front. Never returns null.</summary>
        public static string Clean(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            string plain = Alone.Replace(InBrackets.Replace(text, ""), "").Trim();
            if (plain.Length == text.Trim().Length) return text;
            plain = plain.Replace(" .", ".").Replace(" ,", ",").Replace(" :", ":");
            if (plain.Length > 0 && char.IsLower(plain[0])) plain = char.ToUpperInvariant(plain[0]) + plain.Substring(1);
            return plain;
        }

        /// <summary>True when a text still holds a work code.</summary>
        public static bool HasCode(string text)
        {
            return !string.IsNullOrEmpty(text) && Alone.IsMatch(text);
        }

        /// <summary>The second line of the small card at the start of a session: what is being played and how far it is.</summary>
        public static string Session(bool freeRoam, int done, int total)
        {
            if (freeRoam) return "Free Roam: everything is open";
            if (total <= 0) return "Story";
            return done >= total ? "The story is told. The city is yours." : "Story: " + (done < 0 ? 0 : done) + " of " + total + " missions done";
        }

        /// <summary>What the title says while PLAY FANTASY WORLD loads or when it could not start.</summary>
        public static string Start(string message)
        {
            if (string.IsNullOrEmpty(message)) return "";
            if (message.IndexOf("COULD NOT LOAD", System.StringComparison.Ordinal) < 0) return "Loading the world.";
            if (message.IndexOf("return to Title first", System.StringComparison.Ordinal) >= 0) return "Go back to the title first. Your story is kept.";
            if (message.IndexOf("finish the current", System.StringComparison.Ordinal) >= 0) return "Finish the scene, quest, fight or chase first.";
            if (message.IndexOf("capture", System.StringComparison.Ordinal) >= 0) return "A picture tour is running. Wait until it is done.";
            if (message.IndexOf("booting", System.StringComparison.Ordinal) >= 0 || message.IndexOf("wait for", System.StringComparison.Ordinal) >= 0)
                return "The game is still loading. Try again in a moment.";
            return "This start is not ready in this copy of the game. Choose Free Roam below: it is the same world with the same powers.";
        }
    }
}
