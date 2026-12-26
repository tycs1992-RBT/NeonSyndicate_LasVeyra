using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>One place where a long piece can be open: a deck, or a musician of the street.</summary>
    public interface ITuneSeat
    {
        /// <summary>Nothing is open here.</summary>
        bool Empty { get; }
        /// <summary>The file of the open piece, "" when there is none.</summary>
        string Piece { get; }
        /// <summary>It can be heard, so it must not be closed for another.</summary>
        bool Sounds { get; }
        /// <summary>When room is needed, silent seats that are worth less are closed first.</summary>
        int Worth { get; }
        void Close();
        string DebugWords();
    }

    /// <summary>
    /// The recorded pieces on their way from the disk: reads the table once, asks for a file in the background, hands the same
    /// clip to everybody who wants it and lets it go when nobody does. It also counts the open pieces, so that never more than
    /// two long ones are open. A file that is not on this PC is asked for once and then left alone; that is one calm line in
    /// the log and silence in the game.
    /// </summary>
    public static class TuneClips
    {
        /// <summary>Head of the log lines of the recorded music.</summary>
        public const string LogPrefix = "[MUSIC] ";

        private sealed class Item { public ResourceRequest Ask; public AudioClip Clip; public int Users; }

        private static TuneBook _book;
        private static readonly Dictionary<string, Item> Items = new Dictionary<string, Item>(StringComparer.Ordinal);
        private static readonly HashSet<string> Gone = new HashSet<string>(StringComparer.Ordinal);
        private static readonly List<ITuneSeat> Seats = new List<ITuneSeat>();
        private static bool _toldFound, _toldGone;

        /// <summary>Clears everything (called from FootMusic.ResetStatics, which GameExtras calls).</summary>
        public static void ResetStatics()
        {
            _book = null;
            Items.Clear();
            Gone.Clear();
            Seats.Clear();
            _toldFound = _toldGone = false;
        }

        /// <summary>The table, read the first time somebody asks. Without the file it is empty and everything stays silent.</summary>
        public static TuneBook Book
        {
            get
            {
                if (_book != null) return _book;
                TextAsset text = Resources.Load<TextAsset>(TuneBook.Table);
                _book = TuneBook.Read(text != null ? text.text : null);
                if (_book.Tracks.Count == 0)
                {
                    _toldGone = true;
                    Log.Info(LogPrefix + "There are no recorded pieces here (Resources/" + TuneBook.Table + ".txt), so the game has no music.");
                }
                else if (_book.Problems.Count > 0) Log.Warn(LogPrefix + "tracks.txt: " + string.Join("; ", _book.Problems));
                foreach (TuneTrack t in _book.Tracks) if (RecordedSounds.Memory.IsOff(SoundMemory.MusicHead + t.File)) Gone.Add(t.File);
                return _book;
            }
        }

        /// <summary>The files of the table that are not on this PC, and those the player switched off.</summary>
        public static ICollection<string> Missing { get { return Gone; } }

        /// <summary>True when a piece for this role may be there (listed, and not known to be missing).</summary>
        public static bool May(string role)
        {
            IList<TuneTrack> list = Book.Of(role);
            for (int i = 0; i < list.Count; i++) if (!Gone.Contains(list[i].File)) return true;
            return false;
        }

        /// <summary>One more user of a file: it is asked for in the background if nobody had it.</summary>
        public static void Hold(string file)
        {
            Item it;
            if (!Items.TryGetValue(file, out it)) Items[file] = it = new Item { Ask = Resources.LoadAsync<AudioClip>(TuneBook.Folder + file) };
            it.Users++;
        }

        /// <summary>The clip, or null while it is on its way. gone is true when the file is not on this PC.</summary>
        public static AudioClip Get(string file, out bool gone)
        {
            gone = Gone.Contains(file);
            Item it;
            if (gone || !Items.TryGetValue(file, out it)) return null;
            if (it.Clip != null) return it.Clip;
            if (it.Ask == null || !it.Ask.isDone) return null;
            it.Clip = it.Ask.asset as AudioClip;
            it.Ask = null;
            if (it.Clip == null)
            {
                gone = true;
                Gone.Add(file);
                if (!_toldGone) Log.Info(LogPrefix + (_toldFound ? "Some recorded pieces are" : "The recorded music is") + " not on this PC (first: " + file + "). What is missing stays silent.");
                _toldGone = true;
                return null;
            }
            if (!_toldFound) Log.Info(LogPrefix + _book.Tracks.Count + " recorded pieces in the table, the first one is open.");
            _toldFound = true;
            return it.Clip;
        }

        /// <summary>One user less; the clip is let go with the last one.</summary>
        public static void Drop(string file)
        {
            Item it;
            if (!Items.TryGetValue(file, out it) || --it.Users > 0) return;
            Items.Remove(file);
            if (it.Clip != null) { Resources.UnloadAsset(it.Clip); return; }
            if (it.Ask == null) return;
            // Nobody waits for it any more: it is let go as soon as it has come, unless it was asked for again meanwhile.
            ResourceRequest late = it.Ask;
            late.completed += delegate
            {
                AudioClip clip = Items.ContainsKey(file) ? null : late.asset as AudioClip;
                if (clip != null) Resources.UnloadAsset(clip);
            };
        }

        // ------------------------------------------------------------------ the settings page "Sounds"

        /// <summary>A piece that is switched off counts as missing and ends where it plays, so another one takes its turn.</summary>
        internal static void Switch(string file, bool on)
        {
            if (on) { Gone.Remove(file); return; }
            Gone.Add(file);
            for (int i = 0; i < Seats.Count; i++) if (Seats[i].Piece == file) Seats[i].Close();
        }

        /// <summary>A piece begins to be heard.</summary>
        internal static void Heard(string file)
        {
            if (Settings.MusicVolume > 0.001f) RecordedSounds.Memory.Heard(SoundMemory.MusicHead + file, file, Time.time, false);
        }

        /// <summary>The pieces that can be heard now.</summary>
        internal static List<string> Sounding()
        {
            List<string> files = new List<string>();
            for (int i = 0; i < Seats.Count; i++) if (Settings.MusicVolume > 0.001f && !Seats[i].Empty && Seats[i].Sounds) files.Add(Seats[i].Piece);
            return files;
        }

        /// <summary>A piece for the page, which plays a moment of it while the game stands still. LetGo has to follow.</summary>
        internal static AudioClip Again(string file, out float volume, out float from)
        {
            volume = from = 0f;
            foreach (TuneTrack t in Book.Tracks)
            {
                if (t.File != file) continue;
                volume = Settings.MusicVolume * t.Gain * TuneRules.Level(t.Roles.Length > 0 ? t.Roles[0] : "");
                from = t.Start;
                Item it;
                return Items.TryGetValue(file, out it) && it.Clip != null ? it.Clip : Resources.Load<AudioClip>(TuneBook.Folder + file);
            }
            return null;
        }

        /// <summary>The page is done with it. When a deck has it as well, the deck lets it go.</summary>
        internal static void LetGo(string file, AudioClip clip) { if (clip != null && !Items.ContainsKey(file)) Resources.UnloadAsset(clip); }

        // ------------------------------------------------------------------ never more than two

        internal static void Enter(ITuneSeat seat) { if (!Seats.Contains(seat)) Seats.Add(seat); }

        internal static void Forget(ITuneSeat seat) { Seats.Remove(seat); }

        /// <summary>How many long pieces are open now.</summary>
        public static int Open
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Seats.Count; i++) if (!Seats[i].Empty) n++;
                return n;
            }
        }

        /// <summary>
        /// Makes room for one more piece: when two others are open, a silent one that is worth less is closed. False means: wait,
        /// what is open can be heard or is worth more.
        /// </summary>
        internal static bool Room(ITuneSeat forWhom)
        {
            int open = 0;
            ITuneSeat least = null;
            for (int i = 0; i < Seats.Count; i++)
            {
                ITuneSeat d = Seats[i];
                if (d == forWhom || d.Empty) continue;
                open++;
                if (!d.Sounds && d.Worth < forWhom.Worth && (least == null || d.Worth < least.Worth)) least = d;
            }
            if (open < TuneRules.MostOpen) return true;
            if (least == null) return false;
            least.Close();
            return open - 1 < TuneRules.MostOpen;
        }

        /// <summary>Forgets the table and what was missing, so that a changed tracks.txt or a new file counts at once (debug).</summary>
        public static string DebugReload()
        {
            for (int i = 0; i < Seats.Count; i++) Seats[i].Close();
            _book = null;
            Gone.Clear();
            _toldFound = _toldGone = false;
            TuneBook b = Book;
            return b.Tracks.Count + " pieces in the table" + (b.Problems.Count > 0 ? ", problems: " + string.Join("; ", b.Problems) : ".");
        }

        /// <summary>One line: the pieces that are open now.</summary>
        public static string DebugLine()
        {
            string s = "open " + Open + " of " + TuneRules.MostOpen + ", table " + Book.Tracks.Count + ", not here " + Gone.Count;
            for (int i = 0; i < Seats.Count; i++) if (!Seats[i].Empty) s += "; " + Seats[i].DebugWords();
            return s;
        }
    }
}
