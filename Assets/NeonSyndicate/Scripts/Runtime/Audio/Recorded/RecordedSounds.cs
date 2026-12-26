using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Where the recorded effects come from: the game's Resources folder, or a table in a test.</summary>
    public abstract class RecordedSource
    {
        /// <summary>The text of a list, null when there is none.</summary>
        public abstract string Text(string path);
        /// <summary>One file, null when it is not there.</summary>
        public abstract AudioClip Clip(string path);
        /// <summary>One file a little later, so that no frame waits for it.</summary>
        public abstract void Later(string path, Action<AudioClip> done);
        /// <summary>One line for the log.</summary>
        public abstract void Say(string line);
        /// <summary>The names of the sounds the player switched off, as they were kept.</summary>
        public virtual string Kept() { return ""; }
        /// <summary>Keeps these names on this computer.</summary>
        public virtual void Keep(string names) { }
        /// <summary>The clock of the game in seconds. It stands still in a pause.</summary>
        public virtual float Now { get { return 0f; } }
        /// <summary>A clock that also runs in slow motion and in a pause, below zero when there is none.</summary>
        public virtual float Real { get { return -1f; } }
        /// <summary>True while a menu is open.</summary>
        public virtual bool InMenu { get { return false; } }
        /// <summary>True while the whole game stands still, so that no music plays.</summary>
        public virtual bool Still { get { return false; } }
    }

    /// <summary>The recorded effects as the game finds them: Resources/Sound/Effects.</summary>
    internal sealed class RecordedResources : RecordedSource
    {
        private const string OffKey = "NSLV_sounds_off";

        public override string Text(string path)
        {
            TextAsset t = Resources.Load<TextAsset>(path);
            return t == null ? null : t.text;
        }

        public override AudioClip Clip(string path) { return Resources.Load<AudioClip>(path); }

        public override void Later(string path, Action<AudioClip> done)
        {
            ResourceRequest r = Resources.LoadAsync<AudioClip>(path);
            r.completed += delegate { done(r.asset as AudioClip); };
        }

        public override void Say(string line) { Log.Info(line); }

        public override string Kept() { return PlayerPrefs.GetString(OffKey, ""); }

        public override void Keep(string names)
        {
            PlayerPrefs.SetString(OffKey, names);
            PlayerPrefs.Save();
        }

        public override float Now { get { return Time.time; } }

        public override float Real { get { return Time.unscaledTime; } }

        public override bool InMenu { get { return GameTime.Paused || Game.State == GameState.Title; } }

        public override bool Still { get { return GameTime.Paused; } }
    }

    /// <summary>
    /// The recorded effects. Every bank asks here first, with the name its made sound has: when Effects/index.txt lists the
    /// file, the recording takes its place and nothing is calculated; else the made sound plays, as calm as SoundCalmRules wants it.
    /// Without the list nothing is searched for at all. A recording is played in another take each time, with a small change of
    /// pitch, and as loud as Effects/levels.txt says. All of it belongs to the main thread, only Has may be asked from a worker.
    /// What was heard, and what the player switched off, is in RecordedSounds.Heard.cs.
    /// </summary>
    public static partial class RecordedSounds
    {
        /// <summary>One sound and the takes of it that are loaded.</summary>
        private sealed class Takes
        {
            public RecordedRow Row;
            public readonly List<AudioClip> Clips = new List<AudioClip>(3);
            public int Last;
            public bool Asked;
            public float Level = 1f;
            /// <summary>The name it shares with its other versions, and whether the player switched it off.</summary>
            public string Family;
            public bool Off;
            /// <summary>Not a recording: the game made it itself.</summary>
            public bool Made;
        }

        private static readonly Dictionary<string, RecordedRow> Nothing = new Dictionary<string, RecordedRow>();
        private static RecordedSource _files;
        private static volatile Dictionary<string, RecordedRow> _rows = Nothing;
        private static Dictionary<string, float> _levels;
        private static Dictionary<string, Takes> _takes;
        private static Dictionary<AudioClip, Takes> _byClip;
        private static bool _ready, _toldMissing;
        private static int _missing, _made;
        private static uint _seed = 2463534242u;

        /// <summary>Forgets the lists and the clips (they are assets and stay on the disk). Called from GameExtras.ResetStatics.</summary>
        public static void ResetStatics()
        {
            _files = null;
            _rows = Nothing;
            _levels = null;
            _takes = null;
            _byClip = null;
            _ready = false;
            _toldMissing = false;
            _missing = 0;
            _made = 0;
            ForgetHeard();
            ForgetRoom();
        }

        /// <summary>For tests: takes the files from somewhere else and reads the lists again.</summary>
        public static void Use(RecordedSource files)
        {
            ResetStatics();
            _files = files;
            Prepare();
        }

        /// <summary>
        /// Reads index.txt and levels.txt once and says in one line what is there. The first boot step of the sound calls it. When
        /// the list is there but its files are not (they stay on the PC that made them), it counts as empty.
        /// </summary>
        public static void Prepare()
        {
            if (_ready) return;
            _ready = true;
            if (_files == null) _files = new RecordedResources();
            _memory = new SoundMemory();
            _memory.Read(_files.Kept());
            _takes = new Dictionary<string, Takes>(StringComparer.Ordinal);
            _byClip = new Dictionary<AudioClip, Takes>();
            Dictionary<string, RecordedRow> rows = RecordedRules.ReadIndex(_files.Text(RecordedRules.Folder + "index"));
            if (rows.Count == 0)
            {
                _files.Say("Recorded effects: none on this PC, the game plays its own sounds, kept quiet.");
                return;
            }
            int tried = 0;
            bool found = false;
            foreach (KeyValuePair<string, RecordedRow> pair in rows)
            {
                if (found || tried >= RecordedRules.MostMisses) break;
                tried++;
                found = !ReferenceEquals(_files.Clip(RecordedRules.File(pair.Key, 0)), null);
            }
            if (!found)
            {
                _files.Say("Recorded effects: the list names " + rows.Count + " sounds, but their files are not on this PC. The game plays its own sounds, kept quiet.");
                return;
            }
            _levels = RecordedRules.ReadLevels(_files.Text(RecordedRules.Folder + "levels"));
            _rows = rows;
            _files.Say("Recorded effects: " + rows.Count + " sounds.");
        }

        /// <summary>True when a recording takes the place of the made sound with this name. May be asked from a worker thread.</summary>
        public static bool Has(string name)
        {
            Dictionary<string, RecordedRow> rows = _rows;
            return rows.Count > 0 && rows.ContainsKey(RecordedRules.Slug(name));
        }

        /// <summary>The recorded clip that takes the place of the made sound with this name, or null.</summary>
        public static AudioClip Clip(string name)
        {
            if (!_ready) Prepare();
            if (_rows.Count == 0) return null;
            string slug = RecordedRules.Slug(name);
            RecordedRow row;
            if (!_rows.TryGetValue(slug, out row)) return null;
            Takes t;
            if (!_takes.TryGetValue(slug, out t))
            {
                t = new Takes { Row = row, Level = Level(name), Family = SoundMemory.Family(slug) };
                t.Off = _memory.IsOff(t.Family);
                _takes[slug] = t;
                AudioClip first = _files.Clip(RecordedRules.File(slug, 0));
                if (ReferenceEquals(first, null) || first == null) Missed(slug);
                else Add(t, first);
            }
            return t.Clips.Count > 0 ? t.Clips[0] : null;
        }

        private static void Add(Takes t, AudioClip clip)
        {
            t.Clips.Add(clip);
            _byClip[clip] = t;
        }

        private static void Missed(string slug)
        {
            _missing++;
            if (_toldMissing) return;
            _toldMissing = true;
            _files.Say("Recorded effects: a listed file is not there (" + slug + "), its made sound plays. Further ones are not named.");
        }

        /// <summary>How loud the recording with this name is played (levels.txt), 1 when the list does not name it.</summary>
        public static float Level(string name)
        {
            float level;
            return _levels != null && _levels.TryGetValue(RecordedRules.Slug(name), out level) ? level : 1f;
        }

        /// <summary>
        /// The same for a clip: the level of its recording, 1 for a made sound, 0 when the player switched it off. For loops whose
        /// volume the caller sets every frame.
        /// </summary>
        public static float LevelOf(AudioClip clip)
        {
            Takes t = Known(clip);
            return t == null ? 1f : t.Off ? 0f : t.Level;
        }

        /// <summary>True for a clip that comes from a file.</summary>
        public static bool IsRecorded(AudioClip clip) { return Of(clip) != null; }

        /// <summary>True for a made loop that is heard for a moment and then rests: it should start at its beginning.</summary>
        public static bool Rests(AudioClip clip) { return clip != null && !IsRecorded(clip) && SoundCalmRules.Breathes(clip.name); }

        private static Takes Of(AudioClip clip)
        {
            Takes t = null;
            if (_byClip != null && _byClip.Count > 0 && clip != null) _byClip.TryGetValue(clip, out t);
            return t;
        }

        /// <summary>Another take of the same sound, never the last one again. A made sound comes back as it is.</summary>
        public static AudioClip Vary(AudioClip clip)
        {
            Takes t = Of(clip);
            if (t == null || t.Row.Takes < 2) return clip;
            if (!t.Asked)
            {
                // The other takes come after the first play, so the start of the game does not wait for them.
                t.Asked = true;
                for (int k = 1; k < t.Row.Takes; k++) _files.Later(RecordedRules.File(t.Row.Slug, k), more => Late(t, more));
            }
            t.Last = RecordedRules.NextTake(t.Last, t.Clips.Count, Roll());
            return t.Clips[t.Last];
        }

        private static void Late(Takes t, AudioClip clip)
        {
            if (_byClip != null && clip != null && !_byClip.ContainsKey(clip)) Add(t, clip);
        }

        /// <summary>
        /// The last touch before a single sound starts, for every bank with sources of its own: it gets as loud as its place, the
        /// crowd of sounds around it and a voice allow, and a recording gets another take and a small change of pitch. False when
        /// nobody would hear it: then it need not start. Not for loops.
        /// </summary>
        public static bool Dress(AudioSource s)
        {
            Takes t = Weighed(s);
            if (s == null || s.volume <= 0f) return false;
            if (t == null || t.Made) return true;
            s.clip = Vary(s.clip);
            s.pitch *= RecordedRules.Pitch(Roll());
            return true;
        }

        /// <summary>The same for a sound that must keep its take and its pitch (a note of a tune, a held beam): only its level.</summary>
        public static void Weigh(AudioSource s) { Weighed(s); }

        // ------------------------------------------------------------------ the made sounds

        /// <summary>The recording with this name, else the made sound, calculated only now and as calm as SoundCalmRules wants it.</summary>
        public static AudioClip ClipOrMade(string name, Func<float[]> make) { return ClipOrMade(name, make, AudioSynth.Rate); }

        /// <summary>The same for a bank with another rate.</summary>
        public static AudioClip ClipOrMade(string name, Func<float[]> make, int rate)
        {
            AudioClip recorded = Clip(name);
            if (recorded != null) return recorded;
            return Made(name, SoundCalmRules.Gone(name) ? null : make(), rate);
        }

        /// <summary>A made clip from finished samples. A sound that SoundCalmRules took away, or no samples, gives a tenth of a second of silence.</summary>
        public static AudioClip Made(string name, float[] samples, int rate)
        {
            float[] data = samples == null || samples.Length == 0 || SoundCalmRules.Gone(name) ? new float[rate / 10] : SoundCalmRules.Shape(name, samples, rate);
            AudioClip clip = AudioClip.Create(name, data.Length, 1, rate, false);
            clip.SetData(data, 0);
            _made++;
            Learn(clip, name);
            return clip;
        }

        /// <summary>Destroys a clip the game made. A recording is an asset that others use too and stays.</summary>
        public static void Free(AudioClip clip)
        {
            if (clip == null || IsRecorded(clip) || RecordedRules.IsFileName(clip.name)) return;
            Unlearn(clip);
            UnityEngine.Object.Destroy(clip);
        }

        /// <summary>A chance number from 0 to 1, without the engine.</summary>
        private static float Roll()
        {
            _seed ^= _seed << 13;
            _seed ^= _seed >> 17;
            _seed ^= _seed << 5;
            return (_seed & 0xFFFFFF) / 16777216f;
        }

        /// <summary>One line for the debug menu and the log: what is listed, loaded, missing, and how many sounds were made instead.</summary>
        public static string DebugLine()
        {
            int loaded = _takes == null ? 0 : _takes.Count - _missing, takes = _byClip == null ? 0 : _byClip.Count;
            return "Recorded effects: " + _rows.Count + " listed, " + loaded + " in use with " + takes + " takes, " + _missing + " missing. Made by the game: " + _made + ".";
        }

        /// <summary>For the debug menu: plays the sound with this name from everywhere. False when there is no recording of it.</summary>
        public static bool DebugPlay(string name)
        {
            AudioClip clip = Clip(name);
            if (clip == null || Game.Audio == null) return false;
            Game.Audio.PlayClip2D(clip, 0.8f, 1f);
            return true;
        }
    }
}
