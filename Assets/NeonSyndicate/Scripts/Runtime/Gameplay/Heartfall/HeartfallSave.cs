using System;

namespace NeonSyndicate
{
    /// <summary>What a playthrough keeps of its Heartfalls (CrystalWarSave.Heartfall). Append fields only.</summary>
    [Serializable]
    public sealed class HeartfallSave
    {
        /// <summary>Wins at each tier. A win opens the next one.</summary>
        public int[] Wins = new int[HeartfallRules.Tiers];
        /// <summary>The best time at each tier in seconds, 0 for none.</summary>
        public int[] Best = new int[HeartfallRules.Tiers];
        /// <summary>One bit for each of the five facets of Heartglass.</summary>
        public int Glass;
        /// <summary>Heartfalls begun and lost, and how many Echoes came along the last time.</summary>
        public int Begun;
        public int Lost;
        public int Echoes;
        /// <summary>He was told that the splinter at home is awake.</summary>
        public bool Told;

        /// <summary>A copy with every list at its right length; a missing block gives a fresh one.</summary>
        public static HeartfallSave Fixed(HeartfallSave from)
        {
            HeartfallSave s = new HeartfallSave();
            if (from == null) return s;
            for (int i = 0; from.Wins != null && i < Math.Min(s.Wins.Length, from.Wins.Length); i++) s.Wins[i] = Math.Max(0, from.Wins[i]);
            for (int i = 0; from.Best != null && i < Math.Min(s.Best.Length, from.Best.Length); i++) s.Best[i] = Math.Max(0, from.Best[i]);
            s.Glass = from.Glass & 0x1f;
            s.Begun = Math.Max(0, from.Begun);
            s.Lost = Math.Max(0, from.Lost);
            s.Told = from.Told;
            s.Echoes = Math.Min(HeartfallRules.MostFighters - 1, Math.Max(0, from.Echoes));
            return s;
        }

        /// <summary>The highest tier that was won, 0 for none.</summary>
        public int Highest { get { int h = 0; for (int i = 0; i < Wins.Length; i++) if (Wins[i] > 0) h = i + 1; return h; } }

        /// <summary>True when a facet (0 to 4) is his.</summary>
        public bool Has(int facet) { return (Glass & (1 << facet)) != 0; }
        /// <summary>All five: HEART WHOLE.</summary>
        public bool Whole { get { return (Glass & 0x1f) == 0x1f; } }
        public int Facets { get { int n = 0; for (int i = 0; i < 5; i++) if (Has(i)) n++; return n; } }
    }
}
