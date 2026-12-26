using System;
using System.Collections.Generic;

namespace NeonSyndicate
{
    /// <summary>
    /// Which spoken lines have a recording, and how long each one is. A recording is found by its key: the voice id, a bar
    /// and the words of the line, turned into one number. tools/sound/speech_lines.py makes the same keys, and both sides
    /// are tested with the same examples. The voice player hands the text of Voices/index.txt in; there are no engine calls.
    /// </summary>
    public static class SpokenLines
    {
        /// <summary>The folder of the recordings below Resources; a file has the name of its key.</summary>
        public const string Folder = "Sound/Voices/";
        /// <summary>The list of all recordings below Resources: a key and tenths of a second on each row.</summary>
        public const string Index = "Sound/Voices/index";
        /// <summary>A line stays on the screen this much longer than its recording.</summary>
        public const float Breath = 0.35f;

        private static readonly Dictionary<ulong, int> Tenths = new Dictionary<ulong, int>();

        /// <summary>How many recordings the list names.</summary>
        public static int Count { get { return Tenths.Count; } }

        /// <summary>Forgets the list (called by VoicePlayer.ResetStatics).</summary>
        public static void ResetStatics() { Tenths.Clear(); }

        /// <summary>Takes one recording off the list (its file is not there), so nobody asks for it again.</summary>
        public static void Drop(string key)
        {
            ulong number;
            if (ulong.TryParse(key, System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out number)) Tenths.Remove(number);
        }

        // ------------------------------------------------------------------ the key

        /// <summary>The words of a line as the key sees them: lower case, only a to z and 0 to 9, one space between two words.</summary>
        public static string Plain(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            char[] made = new char[text.Length];
            int n = 0;
            bool gap = false;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c >= 'A' && c <= 'Z') c = (char)(c + 32);
                if ((c < 'a' || c > 'z') && (c < '0' || c > '9')) { gap = n > 0; continue; }
                // A gap is only written when another word follows, so it never needs more room than the text had.
                if (gap) made[n++] = ' ';
                gap = false;
                made[n++] = c;
            }
            return new string(made, 0, n);
        }

        /// <summary>The number of a line in a voice (FNV-1a with 64 bits over "voice|words").</summary>
        public static ulong Number(string voice, string text)
        {
            ulong h = 14695981039346656037UL;
            string id = voice ?? "", words = Plain(text);
            unchecked
            {
                for (int i = 0; i < id.Length; i++) h = (h ^ (byte)id[i]) * 1099511628211UL;
                h = (h ^ (byte)'|') * 1099511628211UL;
                for (int i = 0; i < words.Length; i++) h = (h ^ (byte)words[i]) * 1099511628211UL;
            }
            return h;
        }

        /// <summary>The key of a line in a voice: the number as 16 signs from 0 to f. The recording has this name.</summary>
        public static string Key(string voice, string text) { return Name(Number(voice, text)); }

        /// <summary>A number as the name of a recording.</summary>
        public static string Name(ulong number) { return number.ToString("x16"); }

        // ------------------------------------------------------------------ the list

        /// <summary>Reads the list. Rows that are no key and number are passed over. Returns how many recordings it names now.</summary>
        public static int Read(string index)
        {
            Tenths.Clear();
            if (string.IsNullOrEmpty(index)) return 0;
            int at = 0;
            while (at < index.Length)
            {
                int end = index.IndexOf('\n', at);
                if (end < 0) end = index.Length;
                Row(index, at, end);
                at = end + 1;
            }
            return Tenths.Count;
        }

        // "0123456789abcdef 37": the key, one space or tab, tenths of a second.
        private static void Row(string s, int from, int to)
        {
            if (to - from < 18) return;
            ulong key = 0;
            for (int i = from; i < from + 16; i++)
            {
                int v = Digit(s[i]);
                if (v < 0) return;
                key = key << 4 | (uint)v;
            }
            char gap = s[from + 16];
            if (gap != ' ' && gap != '\t') return;
            int n = 0, digits = 0;
            for (int i = from + 17; i < to && s[i] >= '0' && s[i] <= '9' && digits < 5; i++, digits++) n = n * 10 + (s[i] - '0');
            if (digits > 0 && n > 0) Tenths[key] = n;
        }

        private static int Digit(char c)
        {
            if (c >= '0' && c <= '9') return c - '0';
            if (c >= 'a' && c <= 'f') return c - 'a' + 10;
            return c >= 'A' && c <= 'F' ? c - 'A' + 10 : -1;
        }

        // ------------------------------------------------------------------ asking

        /// <summary>Seconds of the recording of a line in one voice, 0 when there is none.</summary>
        public static float Length(string voice, string line)
        {
            int t;
            return Tenths.Count > 0 && Tenths.TryGetValue(Number(voice, line), out t) ? t * 0.1f : 0f;
        }

        /// <summary>
        /// The recording for a line: first in the speaker's own voice, then in the nearest other voice that has it. Returns the
        /// voice id, or an empty text when nobody recorded the line.
        /// </summary>
        public static string Find(string speaker, VoiceBody body, string line, out float seconds)
        {
            seconds = 0f;
            if (Tenths.Count == 0 || string.IsNullOrEmpty(line)) return "";
            string own = SpeechCast.Of(speaker, body).Id;
            seconds = Length(own, line);
            if (seconds > 0f) return own;
            string[] others = SpeechCast.Instead(own);
            for (int i = 0; i < others.Length; i++)
            {
                seconds = Length(others[i], line);
                if (seconds > 0f) return others[i];
            }
            return "";
        }

        /// <summary>Seconds of the recording that belongs to a line under this name, 0 when there is none.</summary>
        public static float Seconds(string speaker, string line)
        {
            float seconds;
            Find(speaker, new VoiceBody(), line, out seconds);
            return seconds;
        }

        /// <summary>How long a line stands on the screen: as long as was asked, but at least its recording and a breath.</summary>
        public static float Stay(float asked, float recording)
        {
            return recording > 0f && recording + Breath > asked ? recording + Breath : asked;
        }
    }
}
