using System;
using System.Collections.Generic;

namespace NeonSyndicate
{
    /// <summary>The places that have their own music on foot.</summary>
    public enum FootMood { CityDay, CityNight, StripNight, Wilds, Frostline, Veil, Home }

    /// <summary>The three layers of one piece. They run on one clock and share the same chords.</summary>
    public enum FootLayer { Calm, Alert, Fight }

    /// <summary>One note of a written melody: start and length in beats, pitch in half steps above the key note.</summary>
    public struct ScoreNote
    {
        public float Beat;
        public int Pitch;
        public float Length;
    }

    /// <summary>The harmony of one bar: root and bass in half steps above the key note, tones above the root.</summary>
    public struct ScoreChord
    {
        public int Root;
        public int Bass;
        public int[] Tones;
        public string Text;

        /// <summary>True when this half step (counted from the key note) belongs to the chord.</summary>
        public bool Has(int pitch)
        {
            for (int i = 0; i < Tones.Length; i++) if (LookMusicRules.Mod12(Root + Tones[i] - pitch) == 0) return true;
            return LookMusicRules.Mod12(Bass - pitch) == 0;
        }
    }

    /// <summary>
    /// One written piece: key, tempo, sixteen bars of chords (two halves of eight), a melody for each half and how much of
    /// every instrument it uses. The player hears the sixteen bars three times with a changing arrangement, then a pause.
    /// </summary>
    public sealed class FootScore
    {
        /// <summary>Bars of the harmony before it starts again.</summary>
        public const int Bars = 16;
        /// <summary>How often the harmony runs through in one piece.</summary>
        public const int Cycles = 3;

        public FootMood Mood;
        public string Name;
        public string Word;
        /// <summary>The key note as a note number (60 is middle C).</summary>
        public int Key;
        public float Bpm;
        public int Beats = 4;
        public ScoreChord[] Chords;
        public ScoreNote[] MelodyA;
        public ScoreNote[] MelodyB;
        /// <summary>How loud each instrument is, 0 to 1.</summary>
        public float Pad, Choir, Harp, Lead, Strings, Pulse, Bell;
        /// <summary>Share of the eighth notes the harp plays when it is in full flow.</summary>
        public float HarpFlow = 0.5f;
        /// <summary>Half steps the melody is moved from the octave two above the key note.</summary>
        public int MelodyShift;
        /// <summary>How long the hall rings, in seconds.</summary>
        public float Hall = 3f;
        /// <summary>Levels that bring every piece to the same loudness (measured, see LookMusicTests).</summary>
        public float CalmGain = 1f, AlertGain = 1f, FightGain = 1f, EndGain = 1f;

        /// <summary>Beats in the sixteen bars.</summary>
        public int LoopBeats { get { return Bars * Beats; } }
        /// <summary>Seconds of the sixteen bars.</summary>
        public float LoopSeconds { get { return LoopBeats * 60f / Bpm; } }
        /// <summary>Seconds a piece lasts before it comes again.</summary>
        public float Seconds { get { return LoopSeconds * Cycles; } }
        /// <summary>The chord of a bar (0 to 15, wraps).</summary>
        public ScoreChord ChordAt(int bar) { return Chords[((bar % Bars) + Bars) % Bars]; }

        /// <summary>Reads chords such as "0m9 8maj7 3/7": root, kind, and a bass note after the slash.</summary>
        public static ScoreChord[] ReadChords(string text)
        {
            string[] parts = text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            ScoreChord[] list = new ScoreChord[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                string p = parts[i];
                int slash = p.IndexOf('/');
                string head = slash >= 0 ? p.Substring(0, slash) : p;
                int d = 0;
                while (d < head.Length && char.IsDigit(head[d])) d++;
                ScoreChord c = new ScoreChord { Text = p, Root = int.Parse(head.Substring(0, d)) };
                c.Tones = Kind(head.Substring(d));
                c.Bass = slash >= 0 ? int.Parse(p.Substring(slash + 1)) : c.Root;
                list[i] = c;
            }
            return list;
        }

        private static int[] Kind(string s)
        {
            switch (s)
            {
                case "": return new[] { 0, 4, 7, 12 };
                case "m": return new[] { 0, 3, 7, 12 };
                case "add9": return new[] { 0, 4, 7, 14 };
                case "madd9": return new[] { 0, 3, 7, 14 };
                case "m7": return new[] { 0, 3, 7, 10 };
                case "m9": return new[] { 0, 3, 10, 14 };
                case "maj7": return new[] { 0, 4, 7, 11 };
                case "maj9": return new[] { 0, 4, 11, 14 };
                case "lyd": return new[] { 0, 4, 6, 11 };
                case "d7": return new[] { 0, 4, 7, 10 };
                case "sus7": return new[] { 0, 5, 7, 10 };
                case "sus4": return new[] { 0, 5, 7, 12 };
                case "sus2": return new[] { 0, 2, 7, 12 };
                default: throw new FormatException("Unknown chord kind " + s);
            }
        }

        /// <summary>Reads a melody such as "0:7:2 2:5:1": beat, pitch and length of every note.</summary>
        public static ScoreNote[] ReadMelody(string text)
        {
            string[] parts = text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            List<ScoreNote> list = new List<ScoreNote>(parts.Length);
            foreach (string p in parts)
            {
                string[] f = p.Split(':');
                list.Add(new ScoreNote
                {
                    Beat = float.Parse(f[0], System.Globalization.CultureInfo.InvariantCulture),
                    Pitch = int.Parse(f[1]),
                    Length = float.Parse(f[2], System.Globalization.CultureInfo.InvariantCulture)
                });
            }
            return list.ToArray();
        }
    }

    /// <summary>The seven written pieces. All of it is original music of this game; nothing is quoted.</summary>
    public static class LookMusicBook
    {
        private static readonly FootScore[] All =
        {
            // The city by day: E minor that keeps opening into the light.
            new FootScore
            {
                Mood = FootMood.CityDay, Name = "Glass Morning", Word = "day", Key = 52, Bpm = 72f,
                Chords = FootScore.ReadChords("0madd9 0madd9 8maj7 8maj7 3add9 3/7 10sus4 10 5m9 5m9 0m7/3 0m7/3 8maj7 10add9 0sus4 0m"),
                MelodyA = FootScore.ReadMelody("0:-5:1 1:0:1 2:2:1 3:3:1 4:7:3 7:5:1 8:3:2 10:2:1 11:3:1 12:0:3 16:-2:1 17:3:1 18:5:1 19:7:1 20:10:3 23:7:1 24:5:2 26:3:2 28:2:3"),
                MelodyB = FootScore.ReadMelody("0:7:2 2:8:1 3:7:1 4:12:2 6:10:1 7:8:1 8:7:3 11:3:1 12:5:1 13:3:2 16:3:1 17:7:1 18:12:2 20:14:2 22:10:2 24:12:2 26:7:2 28:3:1 29:2:1 30:0:2"),
                Pad = 0.62f, Choir = 0.34f, Harp = 0.6f, Lead = 0.5f, Strings = 0.6f, Pulse = 0f, Bell = 0.4f, HarpFlow = 0.52f, Hall = 2.8f
            },
            // The city by night: D minor with a slow heartbeat and one strange bright chord in the second half.
            new FootScore
            {
                Mood = FootMood.CityNight, Name = "Neon Nocturne", Word = "night", Key = 50, Bpm = 64f,
                Chords = FootScore.ReadChords("0m9 0m9 8maj7 8maj7 5m9 5m9 7sus4 7 3maj7 3maj7 10add9 10add9 1maj7 1maj7 7sus4 7"),
                MelodyA = FootScore.ReadMelody("0:0:2 2:3:1 3:2:1 4:-5:3 8:3:2 10:0:1 11:2:1 12:7:3 16:8:2 18:7:1 19:5:1 20:0:3 24:2:2 26:0:1 27:2:1 28:-1:3"),
                MelodyB = FootScore.ReadMelody("0:7:2 2:10:2 4:14:3 7:12:1 8:10:2 10:5:2 12:2:2 14:5:1 16:5:2 18:8:2 20:12:3 23:8:1 24:7:2 26:2:2 28:7:1 29:11:2"),
                Pad = 0.6f, Choir = 0.42f, Harp = 0.5f, Lead = 0.55f, Strings = 0.62f, Pulse = 0.55f, Bell = 0.45f, HarpFlow = 0.36f, Hall = 3.4f
            },
            // The Strip at night: B minor with long chords, a walking pulse and a voice that arrives late.
            new FootScore
            {
                Mood = FootMood.StripNight, Name = "Velvet Voltage", Word = "strip", Key = 47, Bpm = 84f,
                Chords = FootScore.ReadChords("0m9 0m9 5m9 5m9 8maj9 8maj9 7sus7 7d7 3maj9 3maj9 10add9 0m9 5m9 8maj7 7sus7 7d7"),
                MelodyA = FootScore.ReadMelody("0.5:7:1 1.5:10:1.5 3:7:1 4:3:2.5 7:2:1 8:0:2 10:5:1 11:3:1 12:7:3 16.5:10:1.5 18:7:1 19:3:1 20:0:2.5 24:2:2 26:5:1 27:2:1 28:-1:3"),
                MelodyB = FootScore.ReadMelody("0:14:2 2:10:2 4:7:3 8:5:1 9:10:2 11:12:1 12:14:1.5 13.5:12:2 16:7:2 18:5:1 19:3:1 20:0:3 24:2:2 26:5:2 28:11:1 29:7:2"),
                Pad = 0.55f, Choir = 0.2f, Harp = 0.42f, Lead = 0.62f, Strings = 0.4f, Pulse = 0.8f, Bell = 0f, HarpFlow = 0.42f, MelodyShift = 0, Hall = 2.4f
            },
            // The wilds and the Badlands: open fifths over a drone, wide and dry.
            new FootScore
            {
                Mood = FootMood.Wilds, Name = "Red Distance", Word = "wilds", Key = 45, Bpm = 63f,
                Chords = FootScore.ReadChords("0sus2 0m7 5add9 5 3add9 10 0sus4 0m 8maj7 8maj7 3add9 3 10add9 10add9 7m7 0sus2"),
                MelodyA = FootScore.ReadMelody("0:7:3 4:10:1 5:7:2 8:9:2 10:7:1 11:5:1 12:0:3 16:3:1 17:5:1 18:7:2 20:2:3 24:5:2 26:2:1 27:-2:1 28:0:4"),
                MelodyB = FootScore.ReadMelody("0:12:2 2:10:1 3:7:1 4:3:3 8:10:2 10:7:2 12:5:1 13:3:2 16:2:1 17:5:1 18:10:2 20:12:3 24:10:2 26:7:2 28:0:4"),
                Pad = 0.5f, Choir = 0.16f, Harp = 0.62f, Lead = 0.42f, Strings = 0.72f, Pulse = 0.16f, Bell = 0f, HarpFlow = 0.3f, MelodyShift = 0, Hall = 2.2f
            },
            // The Frostline: three slow beats, glass and bells, almost nothing underneath.
            new FootScore
            {
                Mood = FootMood.Frostline, Name = "White Silence", Word = "frost", Key = 53, Bpm = 54f, Beats = 3,
                Chords = FootScore.ReadChords("0m9 0m9 8maj7 8maj7 3maj7 3maj7 10sus4 10 5m9 5m9 0m7 0m7 1maj7 1maj7 7sus4 0m9"),
                MelodyA = FootScore.ReadMelody("0:7:2 2:3:1 3:2:3 6:3:2 8:0:1 9:7:3 12:10:2 14:7:1 15:2:3 18:5:2 20:3:1 21:2:3"),
                MelodyB = FootScore.ReadMelody("0:7:2 2:8:1 3:12:3 6:10:2 8:7:1 9:3:3 12:5:2 14:8:1 15:12:3 18:7:2 20:5:1 21:0:3"),
                Pad = 0.5f, Choir = 0.5f, Harp = 0.55f, Lead = 0.6f, Strings = 0.34f, Pulse = 0f, Bell = 0.3f, HarpFlow = 0.34f, MelodyShift = 0, Hall = 4.2f
            },
            // The Veil: chords that move by thirds, so home is never quite where it was.
            new FootScore
            {
                Mood = FootMood.Veil, Name = "Behind the Glass", Word = "veil", Key = 49, Bpm = 63f,
                Chords = FootScore.ReadChords("0madd9 0madd9 8lyd 8lyd 4m9 4m9 11sus2 11 6m9 6m9 2maj7 2maj7 8lyd 8lyd 7sus4 7"),
                MelodyA = FootScore.ReadMelody("0:7:3 3:3:1 4:2:3 8:2:2 10:7:2 12:12:3 16:11:2 18:7:2 20:6:3 24:6:2 26:1:2 28:3:3"),
                MelodyB = FootScore.ReadMelody("0:9:3 3:8:1 4:1:3 8:6:2 10:9:2 12:13:3 16:12:2 18:7:2 20:2:3 24:2:2 26:0:2 28:-1:3"),
                Pad = 0.55f, Choir = 0.62f, Harp = 0.42f, Lead = 0.58f, Strings = 0.5f, Pulse = 0.2f, Bell = 0.3f, HarpFlow = 0.26f, MelodyShift = 0, Hall = 4.6f
            },
            // Home, for the lofts and Hearthspire: G major, close and warm.
            new FootScore
            {
                Mood = FootMood.Home, Name = "Lamp in the Window", Word = "home", Key = 43, Bpm = 66f,
                Chords = FootScore.ReadChords("0add9 0/4 5maj7 5maj7 9m7 9m7 7sus4 7 5maj7 7/11 4m7 9m9 5maj7 2m7 7sus4 0add9"),
                MelodyA = FootScore.ReadMelody("0:4:1 1:7:1 2:12:2 4:11:1 5:7:2 8:9:2 10:7:1 11:4:1 12:0:3 16:4:1 17:7:1 18:9:2 20:12:2 22:7:1 24:2:2 26:0:1 27:2:1 28:-1:3"),
                MelodyB = FootScore.ReadMelody("0:4:2 2:9:2 4:7:2 6:14:2 8:11:3 11:7:1 12:4:3 16:12:1 17:11:1 18:9:2 20:5:1 21:9:1 22:2:2 24:7:1 25:5:1 26:2:2 28:0:4"),
                Pad = 0.62f, Choir = 0.18f, Harp = 0.7f, Lead = 0.38f, Strings = 0.5f, Pulse = 0f, Bell = 0f, HarpFlow = 0.55f, MelodyShift = 0, Hall = 1.9f
            }
        };

        /// <summary>Number of pieces.</summary>
        public static int Count { get { return All.Length; } }

        /// <summary>The piece of a mood.</summary>
        public static FootScore Of(FootMood mood) { return All[(int)mood]; }

        /// <summary>The mood of a debug word ("night", "strip", "home" ...) or of the mood's own name.</summary>
        public static bool TryFind(string word, out FootMood mood)
        {
            mood = FootMood.CityDay;
            if (string.IsNullOrEmpty(word)) return false;
            for (int i = 0; i < All.Length; i++)
                if (string.Equals(All[i].Word, word, StringComparison.OrdinalIgnoreCase) || string.Equals(All[i].Mood.ToString(), word, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(All[i].Name, word, StringComparison.OrdinalIgnoreCase))
                {
                    mood = All[i].Mood;
                    return true;
                }
            return false;
        }
    }
}
