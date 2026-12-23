namespace NeonSyndicate
{
    /// <summary>
    /// Letters to mouth shapes: finds the vowel groups of a word and picks the soft sounds for its letters. It follows the
    /// spelling only roughly, so the same word always sounds the same but never becomes a real word. No engine calls.
    /// </summary>
    public static class VoiceLetters
    {
        private static bool Aeiou(char c) { return c == 'a' || c == 'e' || c == 'i' || c == 'o' || c == 'u'; }

        private static bool Vowel(string w, int i)
        {
            char c = w[i];
            if (c == 'u') return i == 0 || w[i - 1] != 'q';
            if (c == 'y') return i > 0 && (i + 1 >= w.Length || !Aeiou(w[i + 1]) || w[i + 1] == 'i' && !Aeiou(w[i - 1]));
            return Aeiou(c);
        }

        private static bool Ends(string w, string tail) { return w.EndsWith(tail, System.StringComparison.Ordinal); }

        /// <summary>
        /// The spoken vowel groups of a word in lower case: from[i] to to[i] (not included). silentE tells that a silent e at the
        /// end was dropped, which makes the vowel before it long.
        /// </summary>
        public static int Groups(string w, int[] from, int[] to, out bool silentE)
        {
            silentE = false;
            int n = 0;
            for (int i = 0; i < w.Length && n < from.Length - 2; i++)
            {
                if (!Vowel(w, i)) continue;
                int a = i;
                while (i + 1 < w.Length && Vowel(w, i + 1)) i++;
                int b = i + 1, split = Split(w, a, b, n);
                if (split > a) { from[n] = a; to[n] = split; n++; a = split; }
                from[n] = a;
                to[n] = b;
                n++;
            }
            if (n < 2) return n;
            n = Inside(w, from, to, n);
            // "stone", "lives", "moved": the e is only written. "people", "houses" and "hunted" keep it.
            int last = n - 1, e = from[last];
            if (w[e] != 'e' || to[last] - e != 1) return Some(w, from, to, n);
            char before = e > 0 ? w[e - 1] : ' ';
            bool drop = false;
            bool table = before == 'l' && e > 1 && !Vowel(w, e - 2);
            if (e == w.Length - 1) drop = !table;
            else if (Ends(w, "es") && e == w.Length - 2) drop = !table && "sxzcgh".IndexOf(before) < 0;
            else if (Ends(w, "ed") && e == w.Length - 2) drop = before != 't' && before != 'd';
            if (!drop) return Some(w, from, to, n);
            silentE = true;
            return Some(w, from, to, n - 1);
        }

        private static readonly string[] Tails = { "ment", "ments", "ly", "ful", "less", "ness", "thing", "where", "body", "time", "times", "home", "yard" };

        // "movement", "lonely", "every": an e in the middle that nobody says.
        private static int Inside(string w, int[] from, int[] to, int n)
        {
            if (n > 2 && w.StartsWith("every", System.StringComparison.Ordinal)) return Drop(from, to, n, 1);
            for (int g = 1; g + 1 < n; g++)
            {
                int e = from[g];
                if (w[e] != 'e' || to[g] - e != 1 || w[e - 1] == 'l' || w[e - 1] == 't' && Ends(w, "ter") || to[g - 1] != e - 1) continue;
                for (int i = 0; i < Tails.Length; i++)
                {
                    if (w.Length - e - 1 == Tails[i].Length && Ends(w, Tails[i])) return Drop(from, to, n, g);
                }
            }
            return n;
        }

        private static int Drop(int[] from, int[] to, int n, int g)
        {
            for (int i = g; i + 1 < n; i++) { from[i] = from[i + 1]; to[i] = to[i + 1]; }
            return n - 1;
        }

        // "something", "someone": the e in the middle is silent too.
        private static int Some(string w, int[] from, int[] to, int n)
        {
            if (n < 3 || !w.StartsWith("some", System.StringComparison.Ordinal) || w.Length < 6 || from[1] != 3) return n;
            if (to[1] > 4) { from[1] = 4; return n; }
            return Drop(from, to, n, 1);
        }

        // Where one written group is two syllables ("go-ing", "li-on", "ra-di-o"), or -1.
        private static int Split(string w, int a, int b, int index)
        {
            if (b - a < 2) return -1;
            if (b == w.Length - 2 && Ends(w, "ing") && b - 1 > a) return b - 1;
            char c = w[a], d = w[a + 1];
            if (c == 'i' && (d == 'o' || d == 'a' || d == 'u'))
            {
                if (index == 0) return a + 1;
                char before = a > 0 ? w[a - 1] : ' ';
                if ((b == w.Length || d == 'a') && "tscg".IndexOf(before) < 0) return a + 1;
            }
            if (c == 'i' && d == 'e' && index == 0 && (w.IndexOf("quiet", System.StringComparison.Ordinal) >= 0
                || w.IndexOf("scien", System.StringComparison.Ordinal) >= 0 || w.IndexOf("client", System.StringComparison.Ordinal) >= 0)) return a + 1;
            if (c == 'e' && d == 'a' && (index > 0 && b == w.Length || w.StartsWith("creat", System.StringComparison.Ordinal) && w.IndexOf('u') < 0)) return a + 1;
            return -1;
        }

        /// <summary>The consonants before a vowel: all of them at the start of a word, else what belongs to the next syllable.</summary>
        public static void Onset(string w, int a, int b, bool first, ref VoiceSyllable s)
        {
            int i = a;
            if (!first && b - a > 1) i = a + Unit(w, a, b);
            while (i < b)
            {
                int len = Unit(w, i, b);
                VoiceTouch t = Touch(w, i, len, i == 0, false);
                i += len;
                if (t == VoiceTouch.None || t == s.First) continue;
                if (s.First == VoiceTouch.None) s.First = t;
                else { s.Second = t; return; }
            }
        }

        /// <summary>The consonant that closes a syllable.</summary>
        public static VoiceTouch Coda(string w, int a, int b, bool end)
        {
            // A single consonant between two vowels opens the next syllable instead.
            if (a >= b || (!end && b - a <= Unit(w, a, b))) return VoiceTouch.None;
            return Touch(w, a, Unit(w, a, b), false, true);
        }

        // How many letters make one sound here.
        private static int Unit(string w, int i, int b)
        {
            if (i + 1 >= b) return 1;
            char c = w[i], d = w[i + 1];
            if (c == d || d == 'h' && (c == 's' || c == 'c' || c == 't' || c == 'p' || c == 'g' || c == 'w')) return 2;
            if (c == 'c' && d == 'k' || c == 'n' && d == 'g' || i == 0 && (c == 'k' && d == 'n' || c == 'w' && d == 'r')) return 2;
            return 1;
        }

        private static VoiceTouch Touch(string w, int i, int len, bool start, bool coda)
        {
            char c = w[i], d = len > 1 ? w[i + 1] : ' ', next = i + len < w.Length ? w[i + len] : ' ';
            if (d == 'h')
            {
                if (c == 's' || c == 'c') return VoiceTouch.Sh;
                if (c == 't') return start ? VoiceTouch.V : VoiceTouch.F;
                if (c == 'p') return VoiceTouch.F;
                if (c == 'w') return VoiceTouch.W;
                return start ? VoiceTouch.G : VoiceTouch.None;
            }
            if (d == 'g' && c == 'n' || d == 'n' && c == 'k') return VoiceTouch.N;
            if (d == 'r' && c == 'w') return VoiceTouch.R;
            switch (c)
            {
                case 'm': return VoiceTouch.M;
                case 'n': return VoiceTouch.N;
                case 'b': return VoiceTouch.B;
                case 'd': return VoiceTouch.D;
                case 'g': return next == 'e' || next == 'i' ? VoiceTouch.Sh : VoiceTouch.G;
                case 'j': return VoiceTouch.Sh;
                case 'p': return VoiceTouch.P;
                case 't': return VoiceTouch.T;
                case 'c': return next == 'e' || next == 'i' || next == 'y' ? VoiceTouch.S : VoiceTouch.K;
                case 'k': case 'q': case 'x': return VoiceTouch.K;
                case 's': return coda && i == w.Length - 1 || i > 0 && !coda && Vowel(w, i - 1) && next != ' ' && Aeiou(next) ? VoiceTouch.Z : VoiceTouch.S;
                case 'z': return VoiceTouch.Z;
                case 'f': return VoiceTouch.F;
                case 'v': return VoiceTouch.V;
                case 'h': return coda ? VoiceTouch.None : VoiceTouch.H;
                case 'l': return VoiceTouch.L;
                case 'r': return VoiceTouch.R;
                case 'w': return coda ? VoiceTouch.None : VoiceTouch.W;
                case 'y': return VoiceTouch.Y;
                default: return VoiceTouch.None;
            }
        }

        /// <summary>The vowel of a group, with its slide. stretched: a silent e follows ("time" slides from A to I).</summary>
        public static void Sound(string w, int a, int b, bool stretched, int count, ref VoiceSyllable s)
        {
            char c = w[a], d = b - a > 1 ? w[a + 1] : ' ';
            bool w2 = b < w.Length && w[b] == 'w' && d == ' ';
            VoiceVowel from, to;
            switch (c)
            {
                case 'a':
                    if (d == 'i' || d == 'y' || stretched) { from = VoiceVowel.E; to = VoiceVowel.I; }
                    else if (d == 'u' || w2) { from = VoiceVowel.O; to = VoiceVowel.O; }
                    else { from = VoiceVowel.A; to = VoiceVowel.A; }
                    break;
                case 'e':
                    if (d == 'e' || d == 'a' || stretched) { from = VoiceVowel.I; to = VoiceVowel.I; }
                    else if (d == 'i' || d == 'y') { from = VoiceVowel.E; to = VoiceVowel.I; }
                    else if (d == 'u' || w2) { from = VoiceVowel.I; to = VoiceVowel.U; }
                    else { from = VoiceVowel.E; to = VoiceVowel.E; }
                    break;
                case 'i':
                    from = stretched || b + 1 < w.Length && w[b] == 'g' && w[b + 1] == 'h' ? VoiceVowel.A : VoiceVowel.I;
                    to = VoiceVowel.I;
                    break;
                case 'y':
                    from = count == 1 ? VoiceVowel.A : VoiceVowel.I;
                    to = VoiceVowel.I;
                    break;
                case 'o':
                    if (d == 'o') { from = VoiceVowel.U; to = VoiceVowel.U; }
                    else if (d == 'u' || w2) { from = VoiceVowel.A; to = VoiceVowel.U; }
                    else if (d == 'i' || d == 'y') { from = VoiceVowel.O; to = VoiceVowel.I; }
                    else if (d == 'a' || stretched) { from = VoiceVowel.O; to = VoiceVowel.U; }
                    else { from = VoiceVowel.O; to = VoiceVowel.O; }
                    break;
                default:
                    if (stretched || d == 'e') { from = VoiceVowel.U; to = VoiceVowel.U; }
                    else { from = VoiceVowel.A; to = VoiceVowel.Schwa; }
                    break;
            }
            s.From = from;
            s.To = to;
        }
    }
}
