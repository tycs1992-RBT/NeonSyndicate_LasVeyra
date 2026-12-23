using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What comes after a syllable: nothing, or the breath of a comma, dots, a full stop and so on (weak to strong).</summary>
    public enum VoicePause { None, Comma, Trail, Stop, Exclaim, Question }

    /// <summary>The vowels a voice can hold. Schwa is the lazy one in "the".</summary>
    public enum VoiceVowel { A, E, I, O, U, Schwa }

    /// <summary>The soft consonants of a murmuring mouth.</summary>
    public enum VoiceTouch { None, M, N, B, D, G, P, T, K, S, Sh, F, H, V, Z, L, R, W, Y }

    /// <summary>One syllable of a murmured line.</summary>
    public struct VoiceSyllable
    {
        /// <summary>One or two consonants before the vowel, and one after it.</summary>
        public VoiceTouch First, Second, Last;
        /// <summary>The vowel at the start and at the end: "day" slides from E to I.</summary>
        public VoiceVowel From, To;
        /// <summary>0 swallowed, 1 clearly stressed.</summary>
        public float Stress;
        /// <summary>The pause behind it.</summary>
        public VoicePause After;
    }

    /// <summary>
    /// Turns a written line into the rhythm of speech: syllables with stress, pauses and a length that always fits the time
    /// the line stands on screen. No real words come out of it. Pure text and numbers, no engine calls.
    /// </summary>
    public static class VoiceRules
    {
        /// <summary>A voice ends at least this long before its line leaves the screen.</summary>
        public const float Spare = 0.2f;
        /// <summary>After this many seconds a long speech begins to fade.</summary>
        public const float LongSpeech = 6f;
        /// <summary>How long that fade takes.</summary>
        public const float FadeSeconds = 0.9f;
        /// <summary>A line on screen for a short time is spoken faster, but never more than this.</summary>
        public const float MostHurry = 1.2f;
        /// <summary>Shorter than this a voice is only a blip, so nothing is said.</summary>
        public const float Shortest = 0.3f;

        private static readonly HashSet<string> Small = new HashSet<string>
        {
            "the", "a", "an", "of", "to", "and", "or", "in", "on", "at", "it", "its", "is", "are", "was", "were", "be", "been", "i", "im", "you",
            "your", "youre", "we", "he", "she", "they", "them", "his", "her", "my", "me", "us", "our", "as", "if", "but", "for", "from", "by", "with",
            "that", "this", "than", "then", "so", "do", "does", "did", "has", "have", "had", "will", "would", "can", "could", "there", "their", "not"
        };

        private static readonly HashSet<string> Short = new HashSet<string> { "mr", "mrs", "ms", "dr", "st" };

        // ------------------------------------------------------------------ length

        /// <summary>The longest a voice may be for a line that is shown this long.</summary>
        public static float Limit(float shownSeconds)
        {
            float most = Mathf.Min(shownSeconds - Spare, LongSpeech + FadeSeconds);
            return most < Shortest ? 0f : most;
        }

        /// <summary>Seconds of one syllable at speed 1.</summary>
        public static float Seconds(VoiceSyllable s)
        {
            float t = Vowel(s) + Touch(s.First) + Touch(s.Second) * 0.8f + Touch(s.Last) * 0.8f;
            return t;
        }

        /// <summary>Seconds of the vowel: stressed ones and the last one before a pause are longer.</summary>
        public static float Vowel(VoiceSyllable s)
        {
            float t = Mathf.Lerp(0.072f, 0.142f, s.Stress);
            if (s.From != s.To) t += 0.022f;
            if (s.After == VoicePause.Comma) t *= 1.25f;
            else if (s.After == VoicePause.Trail) t *= 1.6f;
            else if (s.After != VoicePause.None) t = t * 1.3f + 0.03f;
            return t;
        }

        /// <summary>Seconds of a consonant.</summary>
        public static float Touch(VoiceTouch t)
        {
            switch (t)
            {
                case VoiceTouch.None: return 0f;
                case VoiceTouch.P: case VoiceTouch.T: case VoiceTouch.K: return 0.068f;
                case VoiceTouch.S: case VoiceTouch.Sh: return 0.078f;
                case VoiceTouch.F: return 0.066f;
                case VoiceTouch.M: return 0.06f;
                default: return 0.052f;
            }
        }

        /// <summary>Seconds of silence behind a syllable.</summary>
        public static float Silence(VoicePause p)
        {
            switch (p)
            {
                case VoicePause.None: return 0f;
                case VoicePause.Comma: return 0.15f;
                case VoicePause.Trail: return 0.42f;
                case VoicePause.Stop: return 0.33f;
                default: return 0.3f;
            }
        }

        /// <summary>How long a line takes at speed 1, without the silence after the last word.</summary>
        public static float Natural(List<VoiceSyllable> line)
        {
            float t = 0f;
            for (int i = 0; i < line.Count; i++) t += Seconds(line[i]) + (i + 1 < line.Count ? Silence(line[i].After) : 0f);
            return t;
        }

        /// <summary>How much faster a line must be spoken to fit (1: not at all).</summary>
        public static float Hurry(float natural, float limit)
        {
            return limit <= 0f ? 1f : Mathf.Clamp(natural / limit, 1f, MostHurry);
        }

        /// <summary>True for a line written in capitals: a machine or a spirit speaks, slow and level.</summary>
        public static bool Level(string line)
        {
            int big = 0, small = 0;
            for (int i = 0; line != null && i < line.Length; i++)
            {
                if (char.IsUpper(line[i])) big++;
                else if (char.IsLower(line[i])) small++;
            }
            return big >= 8 && small * 8 < big;
        }

        // ------------------------------------------------------------------ syllables

        /// <summary>How many syllables a text has.</summary>
        public static int Count(string text)
        {
            List<VoiceSyllable> s = new List<VoiceSyllable>();
            Read(text, s);
            return s.Count;
        }

        /// <summary>Reads a line into syllables. The list is cleared first.</summary>
        public static void Read(string line, List<VoiceSyllable> into)
        {
            into.Clear();
            if (string.IsNullOrEmpty(line)) return;
            int i = 0, n = line.Length, phrase = 0;
            string word = "";
            while (i < n)
            {
                char c = line[i];
                if (c == '<')
                {
                    // Colour tags are not spoken.
                    int end = line.IndexOf('>', i);
                    if (end > i && end - i < 24) { i = end + 1; continue; }
                }
                if (char.IsLetterOrDigit(c))
                {
                    int start = i;
                    while (i < n && InWord(line, i)) i++;
                    word = Plain(line, start, i);
                    AddWord(word, into);
                    continue;
                }
                VoicePause p = PauseAt(line, i, word);
                if (p != VoicePause.None && into.Count > 0)
                {
                    VoiceSyllable s = into[into.Count - 1];
                    if (p > s.After) s.After = p;
                    into[into.Count - 1] = s;
                    if (into.Count > phrase) { Focus(into, phrase); phrase = into.Count; }
                }
                i++;
            }
            if (into.Count == 0) return;
            if (into.Count > phrase) Focus(into, phrase);
            VoiceSyllable last = into[into.Count - 1];
            if (last.After < VoicePause.Trail) last.After = VoicePause.Stop;
            into[into.Count - 1] = last;
        }

        private static bool InWord(string s, int i)
        {
            char c = s[i];
            if (char.IsLetterOrDigit(c)) return true;
            bool between = i > 0 && i + 1 < s.Length;
            if ((c == '\'' || c == '\u2019') && between) return char.IsLetter(s[i - 1]) && char.IsLetter(s[i + 1]);
            return (c == '.' || c == ',') && between && char.IsDigit(s[i - 1]) && char.IsDigit(s[i + 1]);
        }

        private static string Plain(string s, int from, int to)
        {
            char[] b = new char[to - from];
            int k = 0;
            for (int i = from; i < to; i++) if (char.IsLetterOrDigit(s[i])) b[k++] = char.ToLowerInvariant(s[i]);
            return new string(b, 0, k);
        }

        private static VoicePause PauseAt(string s, int i, string word)
        {
            switch (s[i])
            {
                case '?': return VoicePause.Question;
                case '!': return VoicePause.Exclaim;
                case '\u2026': return VoicePause.Trail;
                case ',': case ';': case ':': case '(': case ')': return VoicePause.Comma;
                case '-': return i > 0 && i + 1 < s.Length && s[i - 1] != ' ' && s[i + 1] != ' ' ? VoicePause.None : VoicePause.Comma;
                case '.':
                    if (i + 1 < s.Length && s[i + 1] == '.' || i > 0 && s[i - 1] == '.') return VoicePause.Trail;
                    // "Dr." and the C in "C. Reed" are no full stops.
                    return Short.Contains(word) || (word.Length == 1 && word != "i") ? VoicePause.None : VoicePause.Stop;
                default: return VoicePause.None;
            }
        }

        // The last weighty syllable of a phrase carries it.
        private static void Focus(List<VoiceSyllable> all, int from)
        {
            for (int i = all.Count - 1; i >= from; i--)
            {
                VoiceSyllable s = all[i];
                if (s.Stress < 0.55f) continue;
                s.Stress = Mathf.Min(1f, s.Stress + 0.12f);
                all[i] = s;
                return;
            }
        }

        private static void AddWord(string w, List<VoiceSyllable> into)
        {
            if (w.Length == 0) return;
            if (char.IsDigit(w[0])) { AddNumber(w, into); return; }
            int[] a = new int[16], b = new int[16];
            bool cut;
            int count = VoiceLetters.Groups(w, a, b, out cut);
            if (count == 0)
            {
                // "hmm", "mr": one swallowed syllable.
                into.Add(new VoiceSyllable { First = VoiceTouch.H, Last = VoiceTouch.M, From = VoiceVowel.Schwa, To = VoiceVowel.Schwa, Stress = 0.4f });
                return;
            }
            bool small = Small.Contains(w);
            int main = Stressed(w, count);
            float top = count == 1 ? 0.62f : Mathf.Min(1f, 0.74f + 0.09f * (count - 1));
            for (int g = 0; g < count; g++)
            {
                VoiceSyllable s = new VoiceSyllable();
                int before = g == 0 ? 0 : b[g - 1], next = g + 1 < count ? a[g + 1] : w.Length;
                VoiceLetters.Onset(w, before, a[g], g == 0, ref s);
                s.Last = g + 1 < count ? VoiceLetters.Coda(w, b[g], next, false) : VoiceLetters.Coda(w, b[g], w.Length, true);
                VoiceLetters.Sound(w, a[g], b[g], cut && g == count - 1, count, ref s);
                s.Stress = small ? 0.2f : g == main ? top : (main - g) % 2 == 0 ? 0.42f : 0.26f;
                into.Add(s);
            }
            // "didn't", "wasn't": one more, swallowed.
            if (w.EndsWith("dnt", System.StringComparison.Ordinal) || w.EndsWith("snt", System.StringComparison.Ordinal))
                into.Add(new VoiceSyllable { First = VoiceTouch.N, From = VoiceVowel.Schwa, To = VoiceVowel.Schwa, Stress = 0.15f });
        }

        // Where the stress sits: early in short words, two before an ending like "-tion", behind a light first syllable.
        private static int Stressed(string w, int count)
        {
            if (count == 1) return 0;
            if (w.EndsWith("tion", System.StringComparison.Ordinal) || w.EndsWith("sion", System.StringComparison.Ordinal)
                || w.EndsWith("ic", System.StringComparison.Ordinal)) return Mathf.Max(0, count - 2);
            bool light = w.StartsWith("be", System.StringComparison.Ordinal) || w.StartsWith("re", System.StringComparison.Ordinal)
                || w.StartsWith("de", System.StringComparison.Ordinal) || w.StartsWith("a", System.StringComparison.Ordinal) && count == 2 && w.Length > 4;
            if (count == 2) return light ? 1 : 0;
            return Mathf.Max(light ? 1 : 0, count - 3);
        }

        private static readonly VoiceVowel[] Digits =
        {
            VoiceVowel.I, VoiceVowel.A, VoiceVowel.U, VoiceVowel.I, VoiceVowel.O, VoiceVowel.A, VoiceVowel.I, VoiceVowel.E, VoiceVowel.E, VoiceVowel.A
        };

        private static void AddNumber(string w, List<VoiceSyllable> into)
        {
            int n = 0;
            for (int i = 0; i < w.Length && n < 4; i++)
            {
                if (!char.IsDigit(w[i])) continue;
                VoiceVowel v = Digits[w[i] - '0'];
                into.Add(new VoiceSyllable { First = i % 2 == 0 ? VoiceTouch.T : VoiceTouch.F, Last = VoiceTouch.N, From = v, To = v, Stress = n == 0 ? 0.75f : 0.45f });
                n++;
            }
        }
    }
}
