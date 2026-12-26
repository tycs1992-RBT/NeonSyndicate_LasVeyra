using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Plays one long recorded piece. Take opens it in the background and lays it ready at its place, paused, so that Go costs
    /// nothing in the frame it is needed. A piece that loops crosses over into its own beginning with a second voice, both
    /// together at the same power. Leave lets it fade, and then holds it where it stopped or closes it. Whoever owns a deck
    /// calls Step every frame.
    /// </summary>
    public sealed class TuneDeck : ITuneSeat, ITuneDeck
    {
        // A voice of exactly zero may be put aside by the engine, and a streamed file would then have to be found again.
        private const float Whisper = 0.002f;

        private readonly AudioSource[] _voice = new AudioSource[2];
        private readonly string _name;
        private TuneTrack _track;
        private AudioClip _clip;
        private int _on, _still;
        private float _from, _goal, _seconds = 1f, _fade, _cross, _crossFor, _length;
        private bool _tail, _laid, _runs, _loop, _hold, _crossing, _alone;

        /// <summary>The role it plays now (its owner decides the level by it).</summary>
        public string Role { get; set; } = "";
        /// <summary>When room is needed, silent decks that are worth less are closed first.</summary>
        public int Worth { get; set; }

        /// <summary>Makes the two voices on their own objects under a parent.</summary>
        public TuneDeck(Transform parent, string name, bool inPause = false)
        {
            _name = name;
            for (int i = 0; i < 2; i++)
            {
                GameObject go = new GameObject(name + (i == 0 ? "" : " (second voice)"));
                go.transform.SetParent(parent, false);
                AudioSource s = go.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.loop = false;
                s.spatialBlend = 0f;
                s.volume = 0f;
                s.priority = 8;
                s.dopplerLevel = 0f;
                s.bypassReverbZones = true;
                s.ignoreListenerPause = inPause;
                _voice[i] = s;
            }
            TuneClips.Enter(this);
        }

        /// <summary>The piece it holds, or null.</summary>
        public TuneTrack Track { get { return _track; } }
        /// <summary>Its file, "" when the deck is empty.</summary>
        public string File { get { return _track != null ? _track.File : ""; } }
        public string Piece { get { return File; } }
        public bool Empty { get { return _track == null; } }
        /// <summary>True when it can start in this frame: opened, or already playing.</summary>
        public bool Ready { get { return _laid; } }
        /// <summary>True while it can be heard.</summary>
        public bool Sounds { get { return _runs; } }
        /// <summary>True while it wants to be heard (not fading away and not held).</summary>
        public bool Going { get { return _runs && _goal > 0f; } }
        /// <summary>The second it stands at.</summary>
        public float At { get { return _laid && _voice[_on] != null ? _voice[_on].time : _from; } }
        /// <summary>Seconds left until its end.</summary>
        public float Left { get { return _laid ? Mathf.Max(0f, TuneRules.StopAt(_track, _length) - At) : 0f; } }
        /// <summary>How loud it is now, after everything.</summary>
        public float Volume { get { return _voice[_on] != null ? _voice[_on].volume : 0f; } }

        /// <summary>
        /// Opens a piece in the background and lays it ready: from a second, or (tail) from its last bars. False when there is no
        /// room for it now; ask again.
        /// </summary>
        public bool Take(TuneTrack track, float from, bool tail)
        {
            if (track == null || !TuneClips.Room(this)) return false;
            Close();
            _track = track;
            _from = Mathf.Max(from, track.Start);
            _tail = tail;
            TuneClips.Hold(track.File);
            return true;
        }

        /// <summary>Plays from where it stands and comes in within so many seconds. Also turns a fade around.</summary>
        public void Go(float fadeIn, bool loop)
        {
            _loop = loop;
            _goal = 1f;
            _seconds = Mathf.Max(0.02f, fadeIn);
            _hold = false;
            if (!_laid || _runs) return;
            _runs = true;
            _still = 0;
            _voice[_on].volume = Whisper;
            _voice[_on].UnPause();
            TuneClips.Heard(_track.File);
        }

        /// <summary>Fades away; then it stays held at its place (hold) or is closed.</summary>
        public void Leave(float fadeOut, bool hold)
        {
            if (!_runs) { if (!hold) Close(); return; }
            _goal = 0f;
            _seconds = Mathf.Max(0.02f, fadeOut);
            _hold = hold;
        }

        /// <summary>Ends at once and lets the file go.</summary>
        public void Close()
        {
            for (int i = 0; i < 2; i++)
            {
                if (_voice[i] == null) continue;
                _voice[i].Stop();
                _voice[i].clip = null;
                _voice[i].volume = 0f;
            }
            if (_track != null) TuneClips.Drop(_track.File);
            _track = null;
            _clip = null;
            _laid = _runs = _crossing = _hold = _tail = false;
            _fade = _goal = 0f;
            _on = 0;
        }

        /// <summary>The owner goes away.</summary>
        public void Destroy() { Close(); TuneClips.Forget(this); }

        /// <summary>Every frame: opens, fades, crosses over, ends. level is the loudness it should have when it is fully in.</summary>
        public void Step(float dt, float level, float pitch = 1f)
        {
            if (_track == null) return;
            if (!_laid) { Lay(); return; }
            if (!_runs) return;
            AudioSource v = _voice[_on];
            if (v == null) { Close(); return; }
            _fade = Mathf.MoveTowards(_fade, _goal, dt / _seconds);
            if (_goal <= 0f && _fade <= 0f)
            {
                if (!_hold) { Close(); return; }
                EndCross();
                _voice[_on].Pause();
                _runs = false;
                return;
            }
            float stop = TuneRules.StopAt(_track, _length), at = v.time;
            _still = v.isPlaying ? 0 : _still + 1;
            if (!_crossing && _still > 4) { if (!_loop) { Close(); return; } Again(v); }
            if (_loop && !_crossing && !_alone && at >= stop - TuneRules.CrossOf(_track, _length)) BeginCross();
            else if (!_crossing && at >= stop) { if (!_loop) { Close(); return; } Again(v); }
            float gain = level * _track.Gain * TuneRules.Curve(_fade);
            // A piece that is cut before its own end leaves softly.
            if (!_loop && _track.End > 0f) gain *= TuneRules.Curve((stop - at) / 2f);
            v.pitch = pitch;
            if (!_crossing) { v.volume = Mathf.Max(Whisper, gain); return; }
            _cross += dt / _crossFor;
            AudioSource w = _voice[1 - _on];
            w.pitch = pitch;
            v.volume = Mathf.Max(Whisper, gain * TuneRules.Curve(1f - _cross));
            w.volume = Mathf.Max(Whisper, gain * TuneRules.Curve(_cross));
            // Some engines let a streamed file be heard only once at a time: then the piece simply starts again by itself.
            if (_cross > 0.35f && !w.isPlaying) { _alone = true; _crossing = false; w.Stop(); return; }
            // Or the second voice takes the file away from the first: then it is fully there in a moment, not after a slow fade.
            if (_cross < 0.85f && !v.isPlaying) _crossFor = Mathf.Min(_crossFor, 0.3f);
            if (_cross >= 1f) { _on = 1 - _on; _crossing = false; v.Stop(); v.volume = 0f; }
        }

        // The clip has come: open it quietly and stop it again, so that the file is read before anybody needs it.
        private void Lay()
        {
            if (_clip == null)
            {
                bool gone;
                _clip = TuneClips.Get(_track.File, out gone);
                if (gone) { Close(); return; }
                if (_clip == null) return;
                if (_clip.loadState == AudioDataLoadState.Unloaded) _clip.LoadAudioData();
                return;
            }
            if (_clip.loadState == AudioDataLoadState.Loading) return;
            if (_clip.loadState == AudioDataLoadState.Failed)
            {
                Log.Warn(TuneClips.LogPrefix + _track.File + " could not be opened.");
                TuneClips.Missing.Add(_track.File);
                Close();
                return;
            }
            _length = _clip.length;
            if (_tail) _from = TuneRules.CloseFrom(_track, _length);
            else if (_from > TuneRules.StopAt(_track, _length) - 4f) _from = _track.Start;
            AudioSource v = _voice[_on];
            Start(v, _from);
            v.Pause();
            _laid = true;
            _fade = 0f;
            if (_goal <= 0f) return;
            _runs = true;
            _still = 0;
            v.UnPause();
            TuneClips.Heard(_track.File);
        }

        private void Start(AudioSource v, float from)
        {
            v.clip = _clip;
            v.volume = Whisper;
            if (from > 0.05f) v.time = from;
            v.Play();
            if (from > 0.05f && Mathf.Abs(v.time - from) > 1f) v.time = from;
        }

        private void BeginCross()
        {
            _crossing = true;
            _cross = 0f;
            _crossFor = Mathf.Max(0.05f, TuneRules.CrossOf(_track, _length));
            Start(_voice[1 - _on], _track.Start);
        }

        private void EndCross()
        {
            if (!_crossing) return;
            _crossing = false;
            _voice[_on].Stop();
            _voice[_on].volume = 0f;
            _on = 1 - _on;
        }

        // Without a second voice: from the beginning again, with a short breath in.
        private void Again(AudioSource v)
        {
            v.Stop();
            Start(v, _track.Start);
            _still = 0;
            _fade = Mathf.Min(_fade, 0.1f);
            _seconds = Mathf.Max(_seconds, 0.8f);
        }

        /// <summary>A few words for the debug line.</summary>
        public string DebugWords()
        {
            if (_track == null) return _name + ": empty";
            string what = !_laid ? "on its way" : !_runs ? "ready at " + At.ToString("0") + " s" : (_crossing ? "crosses over" : _goal > 0f ? "plays" : "leaves") + ", " + Left.ToString("0") + " s left, volume " + Volume.ToString("0.00");
            return _name + ": " + _track.File + " (" + Role + ") " + what;
        }
    }
}
