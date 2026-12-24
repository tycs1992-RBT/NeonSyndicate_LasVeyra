namespace NeonSyndicate
{
    /// <summary>
    /// Fable F4: the glyph of a trade on a name board, so a house says what it is before its letters are read. A glyph is
    /// three to eight straight strokes on a grid of 16 by 16 (x to the right, y up), inlaid in the crystal of the board's
    /// family. Engine-free and tested offline.
    /// </summary>
    public static class SignGlyphs
    {
        public const int Crystal = 0, Inn = 1, Flarewell = 2, Focus = 3, Healers = 4, Wardens = 5, Tavern = 6, Cookhouse = 7, Pledge = 8,
            Gamehouse = 9, Pantry = 10, Cloth = 11, Glaze = 12, Workshop = 13, Home = 14, Skyfield = 15, Vows = 16;

        /// <summary>How many trades have a glyph.</summary>
        public const int Count = 17;

        private static readonly byte[][] All =
        {
            // 0 a standing crystal (any house without a trade)
            new byte[] { 8, 1, 4, 7, 4, 7, 8, 15, 8, 15, 12, 7, 12, 7, 8, 1, 8, 1, 8, 15 },
            // 1 a roof over a bed
            new byte[] { 2, 9, 8, 14, 8, 14, 14, 9, 3, 3, 13, 3, 3, 3, 3, 7, 13, 3, 13, 5 },
            // 2 a flame over a well
            new byte[] { 8, 15, 5, 9, 5, 9, 8, 6, 8, 6, 11, 9, 11, 9, 8, 15, 3, 2, 13, 2, 4, 2, 4, 5, 12, 2, 12, 5 },
            // 3 a shard between two rails
            new byte[] { 8, 13, 4, 8, 4, 8, 8, 3, 8, 3, 12, 8, 12, 8, 8, 13, 1, 8, 4, 8, 12, 8, 15, 8 },
            // 4 a sprig of five leaves
            new byte[] { 8, 1, 8, 14, 8, 6, 4, 10, 8, 6, 12, 10, 8, 10, 5, 13, 8, 10, 11, 13 },
            // 5 a lantern
            new byte[] { 8, 15, 8, 13, 5, 13, 11, 13, 5, 13, 4, 5, 11, 13, 12, 5, 4, 5, 12, 5, 8, 7, 8, 11 },
            // 6 a tankard
            new byte[] { 4, 3, 4, 12, 4, 12, 10, 12, 10, 12, 10, 3, 10, 3, 4, 3, 10, 10, 13, 10, 13, 10, 13, 5, 13, 5, 10, 5 },
            // 7 a bowl that steams
            new byte[] { 2, 8, 5, 3, 5, 3, 11, 3, 11, 3, 14, 8, 2, 8, 14, 8, 6, 10, 7, 14, 10, 10, 9, 14 },
            // 8 a pair of scales
            new byte[] { 8, 2, 8, 14, 3, 12, 13, 12, 3, 12, 1, 7, 3, 12, 5, 7, 1, 7, 5, 7, 13, 12, 11, 7, 13, 12, 15, 7, 11, 7, 15, 7 },
            // 9 a star of fortune
            new byte[] { 8, 1, 8, 15, 1, 8, 15, 8, 3, 3, 13, 13, 3, 13, 13, 3 },
            // 10 a store jar with its lid
            new byte[] { 5, 2, 11, 2, 5, 2, 4, 9, 11, 2, 12, 9, 4, 9, 6, 12, 12, 9, 10, 12, 6, 12, 10, 12, 5, 14, 11, 14 },
            // 11 a spool of thread
            new byte[] { 4, 13, 12, 13, 4, 3, 12, 3, 6, 13, 6, 3, 10, 13, 10, 3, 6, 10, 10, 7, 10, 5, 14, 2 },
            // 12 a glazing brush
            new byte[] { 12, 14, 7, 7, 7, 7, 3, 5, 3, 5, 4, 1, 4, 1, 8, 4, 8, 4, 7, 7 },
            // 13 a hammer
            new byte[] { 4, 2, 10, 10, 7, 12, 12, 7, 9, 14, 14, 9, 7, 12, 9, 14, 12, 7, 14, 9 },
            // 14 an arched door
            new byte[] { 4, 2, 4, 10, 4, 10, 8, 14, 8, 14, 12, 10, 12, 10, 12, 2, 4, 2, 12, 2 },
            // 15 a wing
            new byte[] { 1, 8, 8, 12, 8, 12, 15, 8, 8, 12, 8, 3, 4, 5, 8, 7, 8, 7, 12, 5 },
            // 16 two linked rings
            new byte[] { 5, 12, 2, 8, 2, 8, 5, 4, 5, 4, 8, 8, 8, 8, 5, 12, 11, 12, 8, 8, 8, 8, 11, 4, 11, 4, 14, 8, 14, 8, 11, 12 },
        };

        private static readonly string[] Keys =
        {
            "WAYHOUSE", "1", "FLAREWELL", "2", "FOCUS", "3", "HEALER", "4", "HEALING", "4", "CLINIC", "4", "WARD", "5",
            "TAVERN", "6", "LOUNGE", "6", "CELLAR", "6", "COOKHOUSE", "7", "FEAST", "7", "NOODLE", "7", "PLEDGE", "8", "LOAN", "8", "EXCHANGE", "8",
            "GAMEHOUSE", "9", "FORTUNE", "9", "PLAYERS", "9", "PANTRY", "10", "MARKET", "10", "THREAD", "11", "GLAZE", "12",
            "CUSTOMS", "13", "WORKSHOP", "13", "BREAKERS", "13", "LOFTS", "14", "TERMINAL", "15", "SKYFIELD", "15", "VOWS", "16", " INN", "1",
        };

        /// <summary>The strokes of a trade: x0, y0, x1, y1 for each, all from 0 to 15. An unknown trade gives the crystal.</summary>
        public static byte[] Strokes(int trade)
        {
            return All[trade >= 0 && trade < All.Length ? trade : 0];
        }

        /// <summary>The trade a board speaks of, from its words in capitals (as LookWords.Sign gives them). other is used when no word tells.</summary>
        public static int Trade(string board, int other = Crystal)
        {
            if (string.IsNullOrEmpty(board)) return other;
            if (board == "INN") return Inn;
            for (int i = 0; i < Keys.Length; i += 2)
                if (board.IndexOf(Keys[i], System.StringComparison.Ordinal) >= 0) return int.Parse(Keys[i + 1], System.Globalization.CultureInfo.InvariantCulture);
            return other;
        }
    }
}
