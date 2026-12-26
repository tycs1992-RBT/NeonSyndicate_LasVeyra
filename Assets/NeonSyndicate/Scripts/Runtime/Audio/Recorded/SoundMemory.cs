using System;
using System.Collections.Generic;

namespace NeonSyndicate
{
    /// <summary>One sound that was heard, as the settings page "Sounds" lists it.</summary>
    public struct HeardSound
    {
        /// <summary>Its name without the number of a version: all steps are "step".</summary>
        public string Name;
        /// <summary>The version that was heard last, so that exactly this one can be heard again.</summary>
        public string Last;
        /// <summary>The game second it was heard at last.</summary>
        public float At;
        public int Times;
        /// <summary>Only a menu played it (a click), so it stands at the end of the list.</summary>
        public bool InMenu;
    }

    /// <summary>
    /// What the player heard a short while ago, by name, and which sounds he switched off for good. Free of the engine:
    /// RecordedSounds tells it what plays and keeps the switched off names on this computer.
    /// </summary>
    public sealed class SoundMemory
    {
        /// <summary>So many different sounds are remembered; the one heard longest ago makes room.</summary>
        public const int Most = 60;
        /// <summary>Pieces of music stand in the same lists, with this before the name of their file.</summary>
        public const string MusicHead = "music:";

        private static readonly char[] Comma = { ',' };

        private readonly Dictionary<string, HeardSound> _heard = new Dictionary<string, HeardSound>(StringComparer.Ordinal);
        private readonly HashSet<string> _off = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>
        /// The name all versions of a sound share: step_12 is "step", place_shrine_0 is "place_shrine", town_pass3 is "town_pass".
        /// A name without a _ keeps its digit (enginev8). tools/sound/sound_words.py has the same rule.
        /// </summary>
        public static string Family(string slug)
        {
            if (string.IsNullOrEmpty(slug)) return "";
            int end = slug.Length;
            while (true)
            {
                int i = end;
                while (i > 0 && slug[i - 1] >= '0' && slug[i - 1] <= '9') i--;
                if (i == end || i < 2 || slug[i - 1] != '_') break;
                while (i > 0 && slug[i - 1] == '_') i--;
                if (i == 0) break;
                end = i;
            }
            if (slug.IndexOf('_', 0, end) < 0) return slug.Substring(0, end);
            int word = end;
            while (word > 0 && slug[word - 1] >= '0' && slug[word - 1] <= '9') word--;
            return slug.Substring(0, word > 0 && slug[word - 1] != '_' ? word : end);
        }

        /// <summary>One more play of a sound. What a menu does with a sound of the game does not count.</summary>
        public void Heard(string name, string last, float now, bool inMenu)
        {
            if (string.IsNullOrEmpty(name)) return;
            HeardSound h;
            if (_heard.TryGetValue(name, out h))
            {
                if (inMenu && !h.InMenu) return;
            }
            else
            {
                if (_heard.Count >= Most) ForgetOldest();
                h.Name = name;
            }
            h.Last = last;
            h.At = now;
            h.InMenu = inMenu;
            h.Times++;
            _heard[name] = h;
        }

        private void ForgetOldest()
        {
            string oldest = null;
            float at = float.MaxValue;
            foreach (HeardSound h in _heard.Values)
            {
                if (h.At >= at) continue;
                at = h.At;
                oldest = h.Name;
            }
            if (oldest != null) _heard.Remove(oldest);
        }

        /// <summary>What was heard: the sounds of the game first, the last one on top, then those of the menus.</summary>
        public List<HeardSound> Rows()
        {
            List<HeardSound> rows = new List<HeardSound>(_heard.Values);
            rows.Sort((a, b) =>
            {
                if (a.InMenu != b.InMenu) return a.InMenu ? 1 : -1;
                int c = b.At.CompareTo(a.At);
                return c != 0 ? c : string.CompareOrdinal(a.Name, b.Name);
            });
            return rows;
        }

        // ------------------------------------------------------------------ switched off

        /// <summary>True when the player switched this sound off.</summary>
        public bool IsOff(string name) { return _off.Count > 0 && _off.Contains(name); }

        /// <summary>How many sounds are switched off.</summary>
        public int OffCount { get { return _off.Count; } }

        /// <summary>The switched off names in the order of the alphabet.</summary>
        public List<string> OffNames()
        {
            List<string> names = new List<string>(_off);
            names.Sort(StringComparer.Ordinal);
            return names;
        }

        /// <summary>Switches a sound off or on again. False when it was like that already.</summary>
        public bool Set(string name, bool on)
        {
            if (string.IsNullOrEmpty(name) || name.IndexOf(',') >= 0) return false;
            return on ? _off.Remove(name) : _off.Add(name);
        }

        /// <summary>The switched off names as one text, to be kept.</summary>
        public string Write() { return string.Join(",", OffNames().ToArray()); }

        /// <summary>Takes the names from such a text.</summary>
        public void Read(string text)
        {
            _off.Clear();
            if (string.IsNullOrEmpty(text)) return;
            foreach (string part in text.Split(Comma, StringSplitOptions.RemoveEmptyEntries))
            {
                string name = part.Trim();
                if (name.Length > 0) _off.Add(name);
            }
        }

        // ------------------------------------------------------------------ words

        /// <summary>Reads words.txt: a row is a name, a tab and what the sound is for. A row that starts with # is a remark.</summary>
        public static Dictionary<string, string> ReadWords(string text)
        {
            Dictionary<string, string> all = new Dictionary<string, string>(StringComparer.Ordinal);
            if (string.IsNullOrEmpty(text)) return all;
            foreach (string line in text.Split('\n'))
            {
                int tab = line.IndexOf('\t');
                if (tab <= 0 || line[0] == '#') continue;
                string words = line.Substring(tab + 1).Trim();
                if (words.Length > 0) all[line.Substring(0, tab).Trim()] = words;
            }
            return all;
        }

        /// <summary>A name as words, when words.txt does not say more: battle_hit_ember is "Battle hit ember".</summary>
        public static string Words(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            bool music = name.StartsWith(MusicHead, StringComparison.Ordinal);
            string s = (music ? name.Substring(MusicHead.Length) : name).Replace('_', ' ').Trim();
            if (s.Length == 0) return "";
            return music ? "Music: " + s : char.ToUpperInvariant(s[0]) + s.Substring(1);
        }
    }
}
