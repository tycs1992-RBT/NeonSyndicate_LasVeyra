using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What the settings page "Sounds" works with: every sound that starts near enough to be heard is remembered by its name, can
    /// be played again, and stays quiet for good when the player switches it off. All versions of a sound share one switch.
    /// </summary>
    public static partial class RecordedSounds
    {
        /// <summary>What reaches his ears with less than this is not on the list.</summary>
        private const float Audible = 0.01f;

        private static SoundMemory _memory;
        private static Dictionary<AudioClip, Takes> _madeOnes;
        private static List<AudioSource> _settled;
        private static int _settledRoom;
        private static Dictionary<string, string> _words;
        private static HashSet<string> _running;

        private static void ForgetHeard()
        {
            _memory = null;
            _madeOnes = null;
            _settled = null;
            _settledRoom = 0;
            _words = null;
            _running = null;
        }

        /// <summary>What was heard and what is switched off.</summary>
        public static SoundMemory Memory
        {
            get
            {
                if (!_ready) Prepare();
                return _memory;
            }
        }

        // ------------------------------------------------------------------ the made sounds have names too

        private static void Learn(AudioClip clip, string name)
        {
            string slug = RecordedRules.Slug(name), family = SoundMemory.Family(slug);
            if (_madeOnes == null) _madeOnes = new Dictionary<AudioClip, Takes>();
            _madeOnes[clip] = new Takes { Row = new RecordedRow { Slug = slug }, Family = family, Made = true, Off = Memory.IsOff(family) };
        }

        private static void Unlearn(AudioClip clip) { if (_madeOnes != null) _madeOnes.Remove(clip); }

        /// <summary>A recording or a made sound, null for any other clip (voices, music).</summary>
        private static Takes Known(AudioClip clip)
        {
            Takes t = Of(clip);
            if (t == null && _madeOnes != null && clip != null) _madeOnes.TryGetValue(clip, out t);
            return t;
        }

        // ------------------------------------------------------------------ what plays

        /// <summary>
        /// Gives a single sound its loudness: its level, its place and what else is heard; nothing at all when it is switched off.
        /// Remembers that it was heard.
        /// </summary>
        private static Takes Weighed(AudioSource s)
        {
            if (s == null) return null;
            Takes t = Known(s.clip);
            s.volume *= t == null ? Ending(s) : t.Off ? 0f : t.Level * Ending(s);
            float loud = Reaches(s);
            if (loud <= 0f || _files == null) return t;
            if (t != null && loud >= Audible) _memory.Heard(t.Family, t.Row.Slug, _files.Now, _files.InMenu);
            s.volume *= Beside(s, t == null ? null : t.Family, loud);
            return t;
        }

        /// <summary>
        /// For a loop that gets its loudness once, when it starts: gives back its level. A switched off one is only muted, so
        /// that it is heard again as soon as it is switched on.
        /// </summary>
        public static float Settle(AudioSource s)
        {
            Takes t = s == null ? null : Known(s.clip);
            if (t == null) return 1f;
            s.mute = t.Off;
            if (_settled == null) _settled = new List<AudioSource>();
            if (_settled.Count >= _settledRoom)
            {
                _settled.RemoveAll(o => o == null);
                _settledRoom = Mathf.Max(64, _settled.Count * 2);
            }
            _settled.Add(s);
            return t.Level;
        }

        // ------------------------------------------------------------------ for the page

        /// <summary>
        /// Switches a sound (or a piece of music) off for good, or on again. It counts at once, also for what runs already, and is
        /// kept on this computer.
        /// </summary>
        public static void Switch(string name, bool on)
        {
            if (!Memory.Set(name, on)) return;
            _files.Keep(_memory.Write());
            if (IsMusic(name))
            {
                TuneClips.Switch(File(name), on);
                return;
            }
            Turn(_takes == null ? null : _takes.Values, name, on);
            Turn(_madeOnes == null ? null : _madeOnes.Values, name, on);
            if (_settled == null) return;
            for (int i = 0; i < _settled.Count; i++)
            {
                AudioSource s = _settled[i];
                Takes t = s == null ? null : Known(s.clip);
                if (t != null && t.Family == name) s.mute = !on;
            }
        }

        private static void Turn(IEnumerable<Takes> all, string family, bool on)
        {
            if (all == null) return;
            foreach (Takes t in all) if (t.Family == family) t.Off = !on;
        }

        /// <summary>Everything can be heard again.</summary>
        public static void AllOn()
        {
            foreach (string name in Memory.OffNames()) Switch(name, true);
        }

        /// <summary>The rows of the page: what is switched off, or what was heard a short while ago.</summary>
        public static List<SoundRow> Page(bool switchedOff)
        {
            List<SoundRow> rows = new List<SoundRow>();
            if (switchedOff)
            {
                foreach (string name in Memory.OffNames()) rows.Add(Row(name, name, ""));
                return rows;
            }
            HashSet<string> still = _files.Still && _running != null ? _running : Listen();
            foreach (HeardSound h in Memory.Rows()) rows.Add(Row(h.Name, h.Last, SoundsPageRules.When(_files.Now, h.At, still.Contains(h.Name) ? 1 : h.Times, still.Contains(h.Name))));
            return rows;
        }

        private static SoundRow Row(string name, string last, string when)
        {
            // Music is only played again in a pause: on the title screen another piece would play under it.
            return new SoundRow { Name = name, Last = last, Words = WordsOf(name), When = when, On = !_memory.IsOff(name), Again = !IsMusic(name) || _files.Still };
        }

        /// <summary>True for the name of a piece of music.</summary>
        public static bool IsMusic(string name) { return name != null && name.StartsWith(SoundMemory.MusicHead, StringComparison.Ordinal); }

        private static string File(string name) { return name.Substring(SoundMemory.MusicHead.Length); }

        /// <summary>What a sound is for, in plain words (words.txt), else its name.</summary>
        public static string WordsOf(string name)
        {
            if (_words == null) _words = SoundMemory.ReadWords((_files ?? new RecordedResources()).Text(RecordedRules.Folder + "words"));
            string words;
            return _words.TryGetValue(name, out words) ? words : SoundMemory.Words(name);
        }

        /// <summary>
        /// A menu is about to stop the game: what runs now is noted, because in the pause the engine says that nothing plays.
        /// </summary>
        public static void Pausing() { _running = Listen(); }

        /// <summary>The loops and the pieces of music that can be heard at this moment.</summary>
        private static HashSet<string> Listen()
        {
            HashSet<string> on = new HashSet<string>(StringComparer.Ordinal);
            foreach (AudioSource s in UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            {
                if (!s.loop || s.mute || !s.isPlaying) continue;
                Takes t = Known(s.clip);
                if (t == null || t.Off || Reaches(s) < Audible) continue;
                if (on.Add(t.Family)) Memory.Heard(t.Family, t.Row.Slug, _files.Now, false);
            }
            foreach (string file in TuneClips.Sounding())
                if (on.Add(SoundMemory.MusicHead + file)) Memory.Heard(SoundMemory.MusicHead + file, file, _files.Now, false);
            return on;
        }

        /// <summary>
        /// The clip of a row, to be heard again: the version that was heard last, else any of its versions, or the piece of music.
        /// Null when there is none. It comes with its loudness and the second it starts at. Enough has to be called afterwards.
        /// </summary>
        public static AudioClip Again(string name, string last, out float volume, out float from)
        {
            from = 0f;
            if (IsMusic(name)) return TuneClips.Again(File(name), out volume, out from);
            volume = 0.9f * Settings.SfxVolume;
            string slug = _rows.ContainsKey(last ?? "") ? last : null;
            if (slug == null) foreach (string s in _rows.Keys) if (SoundMemory.Family(s) == name) { slug = s; break; }
            AudioClip clip = slug == null ? null : Clip(slug);
            if (clip != null) { volume *= Level(slug); return Vary(clip); }
            if (_madeOnes != null) foreach (KeyValuePair<AudioClip, Takes> made in _madeOnes) if (made.Value.Family == name && made.Key != null) return made.Key;
            return null;
        }

        /// <summary>What Again gave has been heard: a piece of music is let go.</summary>
        public static void Enough(string name, AudioClip clip) { if (IsMusic(name)) TuneClips.LetGo(File(name), clip); }
    }
}
