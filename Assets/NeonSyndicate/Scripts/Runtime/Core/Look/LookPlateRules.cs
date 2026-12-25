using System.Text;

namespace NeonSyndicate
{
    /// <summary>The three carriers of a name in the world: a carved stone plate, a slab on two chains, a scroll of dark wood.</summary>
    public enum PlateKind { Stone, Chain, Scroll }

    /// <summary>
    /// Pure rules of the name plates: which carrier a name gets, how its letters become small capitals, where a long name
    /// breaks and how far it shrinks or grows to fill the field of its plate. No engine calls, tested offline.
    /// </summary>
    public static class LookPlateRules
    {
        /// <summary>The start of the style of a plate ("plate_ember"); LookPlate.Surface turns it into materials.</summary>
        public const string Style = "plate_";
        /// <summary>The field of letters the three parts were modelled for, in metres.</summary>
        public const float FieldWide = 3f, FieldHigh = 1f;
        /// <summary>Font sizes of the first letter of a word and of the letters after it.</summary>
        public const int Large = 64, Small = 50;
        /// <summary>The part files, in the order of PlateKind.</summary>
        public static readonly string[] Parts = { "plate_stone", "plate_chain", "plate_scroll" };

        /// <summary>The part file of a carrier.</summary>
        public static string Part(PlateKind kind) { return Parts[(int)kind]; }

        /// <summary>A forge hangs its name on chains, an archive carves it in stone; every other name gets a steady choice of the three.</summary>
        public static PlateKind Pick(string words)
        {
            string w = (words ?? "").ToUpperInvariant();
            if (w.IndexOf("FORGE", System.StringComparison.Ordinal) >= 0 || w.IndexOf("SMITH", System.StringComparison.Ordinal) >= 0) return PlateKind.Chain;
            if (w.IndexOf("ARCHIVE", System.StringComparison.Ordinal) >= 0 || w.IndexOf("OFFICE", System.StringComparison.Ordinal) >= 0) return PlateKind.Stone;
            return (PlateKind)(Hash(w) % 3u);
        }

        /// <summary>A number that is the same for the same words on every run and machine.</summary>
        public static uint Hash(string s)
        {
            uint h = 2166136261u;
            for (int i = 0; s != null && i < s.Length; i++) h = (h ^ s[i]) * 16777619u;
            return h;
        }

        /// <summary>True for every letter that is drawn small: all letters of a word but its first.</summary>
        public static bool[] Smalls(string text)
        {
            bool[] small = new bool[text == null ? 0 : text.Length];
            bool inside = false;
            for (int i = 0; i < small.Length; i++)
            {
                char c = text[i];
                bool letter = char.IsLetter(c);
                small[i] = inside && (letter || c == '\'');
                if (letter) inside = true;
                else if (c != '\'') inside = false;
            }
            return small;
        }

        /// <summary>The words in small capitals as rich text: "Resonance Archive" becomes R, then ESONANCE in the small size, and so on.</summary>
        public static string SmallCaps(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            string upper = text.ToUpperInvariant();
            bool[] small = Smalls(upper);
            StringBuilder b = new StringBuilder(upper.Length + 32);
            bool open = false;
            for (int i = 0; i < upper.Length; i++)
            {
                if (small[i] && !open) { b.Append("<size=").Append(Small).Append('>'); open = true; }
                if (!small[i] && open) { b.Append("</size>"); open = false; }
                b.Append(upper[i]);
            }
            if (open) b.Append("</size>");
            return b.ToString();
        }

        /// <summary>The space nearest the middle of a one line name, where it may break in two; -1 when there is none.</summary>
        public static int BreakAt(string text)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf('\n') >= 0) return -1;
            int best = -1;
            float mid = (text.Length - 1) * 0.5f, least = float.MaxValue;
            for (int i = 1; i < text.Length - 1; i++)
            {
                if (text[i] != ' ') continue;
                float d = i > mid ? i - mid : mid - i;
                if (d >= least) continue;
                least = d;
                best = i;
            }
            return best;
        }

        /// <summary>By how much letters that measure wide by high must be scaled to fill a field, never under a fifth and never over one and a half.</summary>
        public static float Fit(float wide, float high, float fieldWide, float fieldHigh)
        {
            if (wide <= 0.0001f || high <= 0.0001f) return 1f;
            float k = fieldWide / wide, v = fieldHigh / high;
            if (v < k) k = v;
            return k < 0.2f ? 0.2f : k > 1.5f ? 1.5f : k;
        }

        /// <summary>The part of a plate's width that letters may use (the scroll loses its rolled ends).</summary>
        public static float UsableWide(PlateKind kind, float width) { return width * (kind == PlateKind.Scroll ? 0.84f : 0.90f); }

        /// <summary>The part of a plate's height that letters may use.</summary>
        public static float UsableHigh(float height) { return height * 0.74f; }

        /// <summary>Where the crystal of a carrier sits in its model (x to the right, y up, from the middle of the field).</summary>
        public static void Crystal(PlateKind kind, out float x, out float y)
        {
            switch (kind)
            {
                case PlateKind.Chain: x = 0f; y = -0.95f; break;
                case PlateKind.Scroll: x = 1.6f; y = 0.95f; break;
                default: x = 2f; y = -0.05f; break;
            }
        }
    }
}
