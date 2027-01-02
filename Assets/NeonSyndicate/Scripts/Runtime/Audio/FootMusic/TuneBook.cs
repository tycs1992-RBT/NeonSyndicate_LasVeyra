using System;
using System.Collections.Generic;
using System.Globalization;

namespace NeonSyndicate
{
    /// <summary>The words of the table that say what a piece is for. A piece may have several, a role may have several pieces.</summary>
    public static class TuneRole
    {
        /// <summary>Calm pieces of a place.</summary>
        public const string Day = "day", Night = "night", Strip = "strip", Wilds = "wilds", Frost = "frost", Veil = "veil", Home = "home", Underheart = "underheart";
        /// <summary>Pieces of a fight.</summary>
        public const string Fight = "fight", FightBig = "fight_big", Boss = "boss", Breach = "breach";
        /// <summary>The third and the fourth act of a Heartfall: the Wardens and the Titan.</summary>
        public const string Pair = "pair", Titan = "titan";
        /// <summary>The title screen, the short closings and the two endings.</summary>
        public const string Title = "title", Victory = "victory", Defeat = "defeat", EndMercy = "end_mercy", EndPower = "end_power";
        /// <summary>The radio stations and the street musicians are numbered: radio_0, radio_1, street_0 ...</summary>
        public const string RadioHead = "radio_", StreetHead = "street_";

        /// <summary>Every role without a number.</summary>
        public static readonly string[] Plain =
        {
            Day, Night, Strip, Wilds, Frost, Veil, Home, Underheart, Fight, FightBig, Boss, Breach, Pair, Titan, Title, Victory, Defeat, EndMercy, EndPower
        };

        private static readonly string[] Radios = Numbered(RadioHead, 12), Streets = Numbered(StreetHead, 12);

        private static string[] Numbered(string head, int count)
        {
            string[] list = new string[count];
            for (int i = 0; i < count; i++) list[i] = head + i.ToString(CultureInfo.InvariantCulture);
            return list;
        }

        /// <summary>The role of a radio station, "" for a number that no station has.</summary>
        public static string Radio(int station) { return station >= 0 && station < Radios.Length ? Radios[station] : ""; }

        /// <summary>The role of a street tune, "" for a number that does not exist.</summary>
        public static string Street(int tune) { return tune >= 0 && tune < Streets.Length ? Streets[tune] : ""; }

        /// <summary>Every role, the numbered ones too.</summary>
        public static IEnumerable<string> All()
        {
            foreach (string role in Plain) yield return role;
            foreach (string role in Radios) yield return role;
            foreach (string role in Streets) yield return role;
        }

        /// <summary>True for a word the game knows as a role.</summary>
        public static bool Valid(string word)
        {
            return Array.IndexOf(Plain, word) >= 0 || Array.IndexOf(Radios, word) >= 0 || Array.IndexOf(Streets, word) >= 0;
        }
    }

    /// <summary>One recorded piece: its file, what it is for, how loud, and what to skip at both ends.</summary>
    public sealed class TuneTrack
    {
        /// <summary>The file in Resources/Sound/Music without its ending.</summary>
        public string File = "";
        public string[] Roles = new string[0];
        /// <summary>Multiplies the loudness of the game's own level (1 = as the file is).</summary>
        public float Gain = 1f;
        /// <summary>Seconds that are skipped at the beginning and at the end of the file.</summary>
        public float Start, End;

        /// <summary>True when the piece is meant for this role.</summary>
        public bool Is(string role) { return Array.IndexOf(Roles, role) >= 0; }
    }

    /// <summary>
    /// The table of the recorded pieces, Resources/Sound/Music/tracks.txt, one line for each piece:
    /// file | roles with commas | gain | seconds to skip at the start | seconds to skip at the end. The last three may be left
    /// out, a line that starts with # is a remark. A wrong line is left out and remembered as a problem, so a slip of the
    /// hand never stops the music. Free of the engine; tested by TuneBookTests.
    /// </summary>
    public sealed class TuneBook
    {
        /// <summary>Where the pieces and the table lie, as Resources names them.</summary>
        public const string Folder = "Sound/Music/", Table = "Sound/Music/tracks";
        /// <summary>The loudest gain a line may ask for.</summary>
        public const float MostGain = 2f;

        private readonly List<TuneTrack> _tracks = new List<TuneTrack>();
        private readonly List<string> _problems = new List<string>();
        private readonly Dictionary<string, List<TuneTrack>> _of = new Dictionary<string, List<TuneTrack>>(StringComparer.Ordinal);
        private static readonly List<TuneTrack> Nothing = new List<TuneTrack>();

        /// <summary>Every piece in the order of the table (the first of a role is the best one).</summary>
        public IList<TuneTrack> Tracks { get { return _tracks; } }
        /// <summary>What was wrong in the table, one short sentence for each wrong line.</summary>
        public IList<string> Problems { get { return _problems; } }

        /// <summary>The pieces of a role in the order of the table. Never null; do not change the list.</summary>
        public IList<TuneTrack> Of(string role)
        {
            List<TuneTrack> list;
            return role != null && _of.TryGetValue(role, out list) ? list : Nothing;
        }

        /// <summary>The piece with this file name, or null.</summary>
        public TuneTrack Find(string file)
        {
            for (int i = 0; i < _tracks.Count; i++) if (string.Equals(_tracks[i].File, file, StringComparison.Ordinal)) return _tracks[i];
            return null;
        }

        /// <summary>Reads the table. No text (null or empty) is an empty book: the game is then silent.</summary>
        public static TuneBook Read(string text)
        {
            TuneBook b = new TuneBook();
            if (string.IsNullOrEmpty(text)) return b;
            string[] lines = text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim().TrimStart('\uFEFF');
                if (line.Length == 0 || line[0] == '#') continue;
                b.ReadLine(line, i + 1);
            }
            return b;
        }

        private void ReadLine(string line, int number)
        {
            string[] cells = line.Split(line.IndexOf('|') >= 0 ? '|' : '\t');
            for (int i = 0; i < cells.Length; i++) cells[i] = cells[i].Trim();
            string file = cells[0];
            if (file.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase)) file = file.Substring(0, file.Length - 4);
            if (!GoodFile(file)) { Wrong(number, "the file name may only have small letters, digits and underscores"); return; }
            if (Find(file) != null) { Wrong(number, file + " is there twice, the first line counts"); return; }
            List<string> roles = new List<string>();
            foreach (string part in (cells.Length > 1 ? cells[1] : "").Split(',', ' '))
            {
                string role = part.Trim().ToLowerInvariant();
                if (role.Length == 0 || roles.Contains(role)) continue;
                if (TuneRole.Valid(role)) roles.Add(role);
                else Wrong(number, "\"" + role + "\" is not a role");
            }
            if (roles.Count == 0) { Wrong(number, file + " has no role and is never played"); return; }
            TuneTrack t = new TuneTrack { File = file, Roles = roles.ToArray() };
            t.Gain = Number(cells, 2, 1f, 0f, MostGain, number);
            t.Start = Number(cells, 3, 0f, 0f, 3600f, number);
            t.End = Number(cells, 4, 0f, 0f, 3600f, number);
            _tracks.Add(t);
            foreach (string role in t.Roles)
            {
                List<TuneTrack> list;
                if (!_of.TryGetValue(role, out list)) _of[role] = list = new List<TuneTrack>();
                list.Add(t);
            }
        }

        private float Number(string[] cells, int at, float plain, float low, float high, int number)
        {
            if (at >= cells.Length || cells[at].Length == 0) return plain;
            float v;
            if (!float.TryParse(cells[at], NumberStyles.Float, CultureInfo.InvariantCulture, out v) || float.IsNaN(v) || float.IsInfinity(v))
            {
                Wrong(number, "\"" + cells[at] + "\" is not a number");
                return plain;
            }
            if (v >= low && v <= high) return v;
            Wrong(number, cells[at] + " is outside " + low.ToString(CultureInfo.InvariantCulture) + " to " + high.ToString(CultureInfo.InvariantCulture));
            return v < low ? low : high;
        }

        private void Wrong(int number, string what) { _problems.Add("line " + number.ToString(CultureInfo.InvariantCulture) + ": " + what); }

        private static bool GoodFile(string file)
        {
            if (file.Length == 0) return false;
            foreach (char c in file) if (!((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_')) return false;
            return true;
        }
    }
}
