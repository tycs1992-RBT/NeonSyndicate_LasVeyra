namespace NeonSyndicate
{
    /// <summary>
    /// A short text made from a number (money, a distance, a clock). It is built again only when the number changes, so
    /// drawing it several times per frame makes no garbage. Pure and tested.
    /// </summary>
    public struct CalmWord
    {
        private long _key;

        /// <summary>The text of the last number.</summary>
        public string Text;

        /// <summary>True when the text must be built again for this number. Set Text then.</summary>
        public bool New(long key)
        {
            if (Text != null && key == _key) return false;
            _key = key;
            return true;
        }

        /// <summary>One number from two, for texts like "3 / 8".</summary>
        public static long Pair(int a, int b) { return ((long)a << 32) ^ (uint)b; }
    }
}
