using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// A musician of the street, or a club behind its door: plays the recorded pieces of its role at its place in the world, one
    /// after the other with a pause between them, but only while he can hear it. Only one of them has the word at a time, the
    /// one that is clearly the loudest at his ears. The place that owns the source sets its volume; this component gives it
    /// something to play and lets it come and go softly by the reach of the sound.
    /// </summary>
    public sealed class StreetTune : MonoBehaviour, ITuneSeat
    {
        private const float FadeSeconds = 0.8f, Audible = 0.015f, AskAgain = 30f;

        private static readonly List<StreetTune> Live = new List<StreetTune>();
        private static StreetTune _word;

        private AudioSource _source;
        private AudioLowPassFilter _door;
        private string _role = "", _last = "";
        private TuneTrack _track;
        private float _near, _far, _in, _look, _pause, _pauseMin, _pauseMax;
        private int _turn, _still;
        private bool _plays, _leaves, _mute, _heard;

        /// <summary>Clears everything (called through LookStreetMusic.ResetStatics).</summary>
        public static void ResetStatics() { Live.Clear(); _word = null; }

        /// <summary>Gives a source its role. behindDoor takes everything bright away while the door is shut.</summary>
        public static StreetTune Add(AudioSource source, string role, float pauseMin, float pauseMax, bool behindDoor)
        {
            StreetTune t = source.gameObject.AddComponent<StreetTune>();
            t._source = source;
            t._role = role;
            t._near = source.minDistance;
            t._far = source.maxDistance;
            t._pauseMin = pauseMin;
            t._pauseMax = pauseMax;
            t._turn = Random.Range(0, 9973);
            if (behindDoor) t._door = source.gameObject.AddComponent<AudioLowPassFilter>();
            if (t._door != null) t._door.cutoffFrequency = 420f;
            return t;
        }

        private void OnEnable() { Live.Add(this); TuneClips.Enter(this); }

        private void OnDisable()
        {
            Close();
            Live.Remove(this);
            TuneClips.Forget(this);
            if (_word == this) _word = null;
        }

        // ------------------------------------------------------------------ the seat among the open pieces

        public bool Empty { get { return _track == null; } }
        public string Piece { get { return _track != null ? _track.File : ""; } }
        public bool Sounds { get { return _plays && _source != null && _source.volume > Audible; } }
        /// <summary>Above a calm piece and a fight that only stands ready, below the story.</summary>
        public int Worth { get { return 7; } }

        /// <summary>Ends the piece and lets the file go.</summary>
        public void Close()
        {
            if (_source != null)
            {
                _source.Stop();
                _source.clip = null;
            }
            if (_track != null) TuneClips.Drop(_track.File);
            _track = null;
            _plays = _leaves = false;
            _in = 0f;
        }

        /// <summary>A few words for the debug line.</summary>
        public string DebugWords()
        {
            return _role + ": " + (_track == null ? "silent" : _track.File + (_plays ? (_leaves ? " leaves at " : " plays at ") + _source.volume.ToString("0.00") : " on its way"));
        }

        /// <summary>The clip that plays for a role, or null.</summary>
        public static AudioClip ClipOf(string role)
        {
            for (int i = 0; i < Live.Count; i++) if (Live[i]._plays && Live[i]._role == role && Live[i]._source != null) return Live[i]._source.clip;
            return null;
        }

        /// <summary>True when a street piece, or the pause between two, belongs to the place where he stands. Without a piece it never does.</summary>
        public static bool Near(Vector3 at)
        {
            StreetTune t = _word;
            if (t == null || !t._heard || t._source == null || t._source.volume < Audible) return false;
            float reach = t._far * 0.85f;
            return (t.transform.position - at).sqrMagnitude < reach * reach;
        }

        // ------------------------------------------------------------------ playing

        private void Update()
        {
            if (_source == null || GameTime.Paused || AudioListener.pause) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (_plays) Fade(dt);
            _pause -= dt;
            _look -= dt;
            if (_look > 0f) return;
            _look = 0.2f;
            // There is nothing to play for it: it looks again now and then, and until then takes the word from nobody.
            if (_mute && _pause > 0f) return;
            _mute = false;
            float loud = Loud(Ear());
            if (loud <= 0f || _source.volume < Audible)
            {
                Close();
                if (_word == this) _word = null;
                return;
            }
            if (_word == null) _word = this;
            if (_word != this)
            {
                if (TuneRules.TakesWord(loud, _word.Loud(Ear()))) _word._leaves = true;
                return;
            }
            // Asked to make way while it does not play (between two pieces, or still on its way): at once.
            if (_leaves && !_plays) { Close(); _word = null; return; }
            if (_door != null) _door.cutoffFrequency = Mathf.Lerp(420f, 2600f, Mathf.InverseLerp(0.6f, 0.9f, _source.volume / Mathf.Max(0.01f, Settings.MusicVolume)));
            if (_plays) { Follow(); return; }
            if (_track != null) { Begin(); return; }
            if (_pause > 0f) return;
            TuneTrack t = TuneRules.Pick(TuneClips.Book, _role, _last, TuneClips.Missing, _turn++, true);
            if (t == null) { _mute = true; _heard = false; _pause = AskAgain; _word = null; return; }
            if (!TuneClips.Room(this)) { _pause = 0.5f; return; }
            _track = t;
            TuneClips.Hold(t.File);
        }

        private static Vector3 Ear() { return Game.Cam != null ? Game.Cam.transform.position : Game.PlayerPosition; }

        /// <summary>How loud it is, or would be, at his ears.</summary>
        private float Loud(Vector3 at)
        {
            return _source == null || Settings.MusicVolume <= 0.001f ? 0f : TuneRules.AtEar(_source.volume, (transform.position - at).magnitude, _near, _far, _door != null);
        }

        // The place sets the volume every frame, so the piece comes and goes by its reach instead.
        private void Fade(float dt)
        {
            _in = Mathf.MoveTowards(_in, _leaves ? 0f : 1f, dt / FadeSeconds);
            Reach();
            if (!_leaves || _in > 0f) return;
            Close();
            if (_word == this) _word = null;
        }

        private void Reach()
        {
            float share = Mathf.Max(0.02f, _in);
            _source.minDistance = _near * share;
            _source.maxDistance = _far * share;
        }

        private void Begin()
        {
            bool gone;
            AudioClip clip = TuneClips.Get(_track.File, out gone);
            if (gone) { Close(); return; }
            if (clip == null || clip.loadState == AudioDataLoadState.Loading) return;
            if (clip.loadState == AudioDataLoadState.Failed) { TuneClips.Missing.Add(_track.File); Close(); return; }
            _source.clip = clip;
            _source.loop = false;
            _in = 0f;
            Reach();
            if (_track.Start > 0.05f) _source.time = _track.Start;
            _source.Play();
            _last = _track.File;
            TuneClips.Heard(_last);
            _plays = _heard = true;
            _still = 0;
        }

        private void Follow()
        {
            _still = _source.isPlaying ? 0 : _still + 1;
            if (_still < 2 && _source.clip != null && _source.time < TuneRules.StopAt(_track, _source.clip.length)) return;
            Close();
            _pause = Random.Range(_pauseMin, _pauseMax);
        }
    }
}
