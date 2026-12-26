namespace NeonSyndicate
{
    /// <summary>
    /// What is left of the old music synthesizer: the even noise that the made step, blow and town sounds are built from
    /// (LookFoley, LookTownRules). Music itself is recorded now, see FootMusic.
    /// </summary>
    public static class LookMusicVoices
    {
        /// <summary>White noise, -1 to 1, that depends only on the seed and the place.</summary>
        public static float Noise(uint seed, int i)
        {
            uint h = unchecked(seed * 374761393u + (uint)i * 668265263u);
            h = unchecked((h ^ (h >> 13)) * 1274126177u);
            return ((h ^ (h >> 16)) & 0xFFFFFF) / 8388608f - 1f;
        }
    }
}
