using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace NeonSyndicate
{
    /// <summary>One recorded sound as Effects/index.txt names it.</summary>
    public sealed class RecordedRow
    {
        /// <summary>The name of its files without the number of the take.</summary>
        public string Slug;
        /// <summary>How many takes there are (1 to RecordedRules.MostTakes).</summary>
        public int Takes = 1;
        /// <summary>The length of the first take in seconds, 0 when the list does not say.</summary>
        public float Seconds;
    }

    /// <summary>
    /// The rules of the recorded effects, without the engine: how the name of a made sound becomes the name of a file, how the
    /// two lists (index.txt and levels.txt) are read, which take comes next (never the same twice in a row) and how much the
    /// pitch may turn. RecordedSounds does the loading.
    /// </summary>
    public static class RecordedRules
    {
        /// <summary>The folder of the files, as Resources sees it.</summary>
        public const string Folder = "Sound/Effects/";
        /// <summary>What stands between the name and the number of a further take: step_1__2.ogg.</summary>
        public const string TakeMark = "__";
        /// <summary>More takes than this are not used.</summary>
        public const int MostTakes = 12;
        /// <summary>A recorded take is played up to this much higher or lower (3 percent).</summary>
        public const float PitchSpread = 0.03f;
        /// <summary>The loudest factor levels.txt may give.</summary>
        public const float MostLevel = 2f;
        /// <summary>So many listed files in a row may be missing before the whole folder counts as not there.</summary>
        public const int MostMisses = 3;

        /// <summary>The file name of a sound: lower case, and every run of other characters than a to z and 0 to 9 is one underscore.</summary>
        public static string Slug(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            StringBuilder s = new StringBuilder(name.Length);
            bool gap = false;
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                if (c >= 'A' && c <= 'Z') c = (char)(c + 32);
                if ((c < 'a' || c > 'z') && (c < '0' || c > '9'))
                {
                    gap = true;
                    continue;
                }
                if (gap && s.Length > 0) s.Append('_');
                gap = false;
                s.Append(c);
            }
            return s.ToString();
        }

        /// <summary>
        /// True for the name of a file (a slug, with or without the number of a take). Every made sound has a capital letter in
        /// its name, so this tells a loaded file, which must never be destroyed, from a clip the game made itself.
        /// </summary>
        public static bool IsFileName(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                if ((c < 'a' || c > 'z') && (c < '0' || c > '9') && c != '_') return false;
            }
            return true;
        }

        /// <summary>Where a take lies, as Resources wants it (no ending). Take 0 is the plain name, take 1 is name__2.</summary>
        public static string File(string slug, int take)
        {
            return take <= 0 ? Folder + slug : Folder + slug + TakeMark + (take + 1).ToString(CultureInfo.InvariantCulture);
        }

        private static readonly char[] Lines = { '\n', '\r' };
        private static readonly char[] Blanks = { ' ', '\t', ',', ';' };

        /// <summary>
        /// Reads index.txt: a row is slug, takes, seconds (blanks, tabs or commas between them), a row that starts with # is a
        /// remark. A missing or empty text gives an empty list, a broken row is left out.
        /// </summary>
        public static Dictionary<string, RecordedRow> ReadIndex(string text)
        {
            Dictionary<string, RecordedRow> all = new Dictionary<string, RecordedRow>(StringComparer.Ordinal);
            if (string.IsNullOrEmpty(text)) return all;
            foreach (string line in text.Split(Lines, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] part = Parts(line);
                if (part == null) continue;
                string slug = Slug(part[0]);
                if (slug.Length == 0) continue;
                RecordedRow row = new RecordedRow { Slug = slug };
                int takes;
                float seconds;
                if (part.Length > 1 && int.TryParse(part[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out takes)) row.Takes = takes < 1 ? 1 : takes > MostTakes ? MostTakes : takes;
                if (part.Length > 2 && float.TryParse(part[2], NumberStyles.Float, CultureInfo.InvariantCulture, out seconds) && seconds > 0f) row.Seconds = seconds;
                all[slug] = row;
            }
            return all;
        }

        /// <summary>Reads levels.txt: a row is slug and factor (1 as it is, 0.5 half as loud). Factors are kept between 0 and MostLevel.</summary>
        public static Dictionary<string, float> ReadLevels(string text)
        {
            Dictionary<string, float> all = new Dictionary<string, float>(StringComparer.Ordinal);
            if (string.IsNullOrEmpty(text)) return all;
            foreach (string line in text.Split(Lines, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] part = Parts(line);
                float level;
                if (part == null || part.Length < 2 || !float.TryParse(part[1], NumberStyles.Float, CultureInfo.InvariantCulture, out level) || float.IsNaN(level)) continue;
                all[Slug(part[0])] = level < 0f ? 0f : level > MostLevel ? MostLevel : level;
            }
            return all;
        }

        private static string[] Parts(string line)
        {
            string s = line.Trim().TrimStart('\uFEFF');
            if (s.Length == 0 || s[0] == '#') return null;
            string[] part = s.Split(Blanks, StringSplitOptions.RemoveEmptyEntries);
            return part.Length == 0 ? null : part;
        }

        /// <summary>The next take: any of them, but never the one that was played last. Roll is a chance number from 0 to 1.</summary>
        public static int NextTake(int last, int takes, float roll)
        {
            if (takes <= 1) return 0;
            float r = roll < 0f || float.IsNaN(roll) ? 0f : roll > 0.9999f ? 0.9999f : roll;
            if (last < 0 || last >= takes) return (int)(r * takes);
            int k = (int)(r * (takes - 1));
            return k >= last ? k + 1 : k;
        }

        /// <summary>The small change of pitch of a recorded take: 0.97 to 1.03.</summary>
        public static float Pitch(float roll)
        {
            float r = roll < 0f || float.IsNaN(roll) ? 0f : roll > 1f ? 1f : roll;
            return 1f - PitchSpread + 2f * PitchSpread * r;
        }
    }
}
