using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Music while Malik is on foot: quiet pieces made by code, one for every kind of place, with long breaths of only the
    /// world between them. Three layers run on one clock (calm, alert, fight); the fight comes in within a second and
    /// leaves slowly, with a short chord when the last enemy falls. It keeps quiet for the radio, the Underheart, the title,
    /// story music and street musicians, and steps back while somebody speaks. LookMusicRules decides, FootRender makes the
    /// sound on a worker thread, one slice at a time.
    /// </summary>
    public sealed partial class FootMusic : MonoBehaviour
    {
        private static FootMusic _instance;
        private static float _speechUntil;
        private static float _yieldUntil;
        private static string _yieldWho = "";

        private readonly AudioSource[] _src = new AudioSource[4];
        private AudioClip _calmClip;
        private readonly AudioClip[] _clips = new AudioClip[4];

        private readonly Queue<FootPart> _todo = new Queue<FootPart>();
        private readonly float[] _slice = new float[FootRender.Slice];
        private Making _job;
        private int _uploaded;
        private bool _working;
        private volatile bool _sliceReady;
        private volatile string _workerError;

        private FootMood _mood, _want;
        private float _wantFor;
        private bool _hasMood, _loopsRun, _calmReady, _calmOn, _leaving, _broken;
        private int _seed, _pieces;
        private double _loopStart, _calmEnd;
        private float _clock, _startAt, _lookTimer, _scanTimer, _loadSeconds;

        private float _alert, _fight, _allow, _duck = 1f, _leave = 1f, _hush = 1f, _place = 1f;
        private bool _alertGoal, _fightGoal;
        private FootQuiet _quiet = FootQuiet.NotPlaying;
        private float _quietFor;

        /// <summary>Clears everything (called from GameExtras.ResetStatics).</summary>
        public static void ResetStatics()
        {
            _instance = null;
            _speechUntil = 0f;
            _yieldUntil = 0f;
            _yieldWho = "";
            _forced = "";
            _forcedLayer = -1;
        }

        /// <summary>Makes the four sources. Nothing is rendered before the game runs.</summary>
        public void Init()
        {
            _instance = this;
            for (int i = 0; i < _src.Length; i++)
            {
                GameObject go = new GameObject("Foot music " + (FootPart)i);
                go.transform.SetParent(transform, false);
                AudioSource s = go.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 0f;
                s.volume = 0f;
                s.priority = 12;
                s.dopplerLevel = 0f;
                s.bypassReverbZones = true;
                s.loop = i == (int)FootPart.Alert || i == (int)FootPart.Fight;
                _src[i] = s;
            }
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _clips.Length; i++) if (_clips[i] != null) Destroy(_clips[i]);
            if (_calmClip != null) Destroy(_calmClip);
            if (_instance == this) _instance = null;
        }

        // ------------------------------------------------------------------ what others can say

        /// <summary>Somebody speaks for this many seconds: the music steps back (called by the HUD for every spoken line).</summary>
        public static void Speech(float seconds)
        {
            _speechUntil = Mathf.Max(_speechUntil, Time.unscaledTime + Mathf.Clamp(seconds, 0f, 30f));
        }

        /// <summary>The conversation is over or was skipped.</summary>
        public static void SpeechEnd() { _speechUntil = 0f; }

        /// <summary>Another music wants to be alone for this many seconds. Call it again to stay alone longer.</summary>
        public static void Yield(string who, float seconds)
        {
            _yieldWho = who ?? "";
            _yieldUntil = Time.unscaledTime + Mathf.Clamp(seconds, 0f, 600f);
        }

        // ------------------------------------------------------------------ every frame

        private void Update()
        {
            // The listener is paused with the game, so every source keeps its place by itself.
            if (_broken || GameTime.Paused || AudioListener.pause) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            _clock += dt;
            _lookTimer -= dt;
            if (_lookTimer <= 0f)
            {
                _lookTimer = 0.2f;
                try { LookAround(0.2f); }
                catch (Exception e)
                {
                    _broken = true;
                    Log.Exception("Music on foot", e);
                    foreach (AudioSource s in _src) if (s != null) s.Stop();
                    return;
                }
            }
            Load();
            Decide(dt);
            Mix(dt);
        }

        private void Decide(float dt)
        {
            if (_quiet != FootQuiet.None)
            {
                _quietFor += dt;
                // A short interruption lets the piece go on; after a longer one a new piece starts later.
                if (_calmOn && (_quietFor > 25f || AudioSettings.dspTime > _calmEnd)) EndCalm(8f + 10f * MathUtil.Hash01(_pieces, 71));
                return;
            }
            _quietFor = 0f;

            bool forced = _forced.Length > 0;
            FootMood want = _want;
            if (forced) LookMusicBook.TryFind(_forced, out want);
            bool fighting = _fightGoal || _fight > 0.02f;
            if (!_hasMood) { Change(want, 3f); return; }
            if (_leaving)
            {
                _leave = Mathf.MoveTowards(_leave, 0f, dt / (forced || want == FootMood.Veil || _mood == FootMood.Veil ? 1.8f : LookMusicRules.LeaveSeconds));
                if (_leave <= 0f) Change(want, forced ? 0f : 3f + 6f * MathUtil.Hash01(_pieces, 73));
                return;
            }
            // Coming back from a ride there is nothing to fade out: the piece of the new place is made at once.
            bool unheard = _allow <= 0.02f;
            if (want != _mood && !fighting && (forced || unheard || _wantFor > (want == FootMood.Veil || _mood == FootMood.Veil ? 1.2f : LookMusicRules.PlaceSettles)))
            {
                _leaving = true;
                if (unheard) _leave = 0f;
                return;
            }
            double now = AudioSettings.dspTime;
            if (!_loopsRun && Has(FootPart.Alert) && Has(FootPart.Fight)) StartLoops(now + 0.1);
            if (_calmOn && now > _calmEnd) EndCalm(LookMusicRules.Breath(_pieces));
            if (!_calmOn && _calmReady && _loopsRun && _clock >= _startAt && !fighting) StartCalm(now);
        }

        private bool Has(FootPart p) { return _clips[(int)p] != null; }

        private void Change(FootMood mood, float wait)
        {
            foreach (AudioSource s in _src) s.Stop();
            for (int i = 0; i < _clips.Length; i++)
            {
                if (_clips[i] == null) continue;
                _src[i].clip = null;
                Destroy(_clips[i]);
                _clips[i] = null;
            }
            _mood = mood;
            _hasMood = true;
            _leaving = false;
            _leave = 1f;
            _loopsRun = false;
            _calmOn = false;
            _calmReady = false;
            _pieces++;
            _seed = NewSeed();
            _startAt = _clock + wait;
            _todo.Clear();
            // A slice that is being made right now belongs to the old place and is thrown away (see Load).
            _job = null;
            if (_filling != null && _filling != _calmClip) Destroy(_filling);
            _filling = null;
            _todo.Enqueue(FootPart.Fight);
            _todo.Enqueue(FootPart.Alert);
            _todo.Enqueue(FootPart.Calm);
            _todo.Enqueue(FootPart.End);
            _loadSeconds = 0f;
        }

        private int NewSeed() { return (int)(MathUtil.Hash01(_pieces * 7 + (int)(Time.realtimeSinceStartup * 10f), 9001) * 9973f); }

        private void StartLoops(double at)
        {
            _loopStart = at;
            _loopsRun = true;
            _src[(int)FootPart.Alert].PlayScheduled(at);
            _src[(int)FootPart.Fight].PlayScheduled(at);
        }

        private void StartCalm(double now)
        {
            FootScore s = LookMusicBook.Of(_mood);
            double loop = LookMusicPiece.LoopSamples(s) / (double)AudioSynth.Rate, start;
            if (_alert <= 0.01f && !_alertGoal)
            {
                // Nobody hears the loops now: all three start together.
                _src[(int)FootPart.Alert].Stop();
                _src[(int)FootPart.Fight].Stop();
                start = now + 0.12;
                StartLoops(start);
            }
            else start = _loopStart + Math.Ceiling((now + 0.12 - _loopStart) / loop) * loop;
            _calmEnd = start + LookMusicPiece.CalmSamples(s) / (double)AudioSynth.Rate;
            AudioSource c = _src[(int)FootPart.Calm];
            c.clip = _calmClip;
            c.timeSamples = 0;
            c.PlayScheduled(start);
            c.SetScheduledEndTime(_calmEnd);
            _calmOn = true;
            _hush = 1f;
        }

        private void EndCalm(float breath)
        {
            _src[(int)FootPart.Calm].Stop();
            _calmOn = false;
            _calmReady = false;
            _pieces++;
            _seed = NewSeed();
            _startAt = _clock + breath;
            if (!_todo.Contains(FootPart.Calm)) _todo.Enqueue(FootPart.Calm);
        }

        private void Mix(float dt)
        {
            float fightGoal = _forcedLayer >= 0 ? (_forcedLayer == 2 ? 1f : 0f) : (_fightGoal ? 1f : 0f);
            float alertGoal = _forcedLayer >= 0 ? (_forcedLayer >= 1 ? 1f : 0f) : (_alertGoal || _fightGoal ? 1f : 0f);
            // After the closing chord the drums go quicker, so the chord can ring.
            float haste = _hush < 0.95f && fightGoal <= 0f ? 2.6f : 1f;
            _fight = LookMusicRules.Step(FootLayer.Fight, _fight, fightGoal, dt * haste);
            _alert = LookMusicRules.Step(FootLayer.Alert, _alert, alertGoal, dt * haste);
            _hush = Mathf.MoveTowards(_hush, 1f, dt / 7f);
            _allow = Mathf.MoveTowards(_allow, _quiet == FootQuiet.None ? 1f : 0f, dt / (_quiet == FootQuiet.None ? 3f : 1.3f));
            bool speech = Time.unscaledTime < _speechUntil;
            bool scene = Game.State == GameState.Cutscene || (Game.Cam != null && Game.Cam.InCinematic);
            _duck = LookMusicRules.Duck(_duck, speech ? LookMusicRules.SpeechShare : (scene ? LookMusicRules.SceneShare : 1f), dt);
            bool inside = (Game.Inhabited != null && Game.Inhabited.Inside) || (Game.Interiors != null && Game.Interiors.Inside);
            _place = Mathf.MoveTowards(_place, inside && _mood != FootMood.Home ? LookMusicRules.InsideShare : 1f, dt * 0.4f);
            float all = Settings.MusicVolume * _allow * _duck * _place;
            _src[(int)FootPart.Calm].volume = all * LookMusicRules.Level(FootLayer.Calm, _alert, _fight) * _leave * _hush;
            _src[(int)FootPart.Alert].volume = all * LookMusicRules.Level(FootLayer.Alert, _alert, _fight) * _leave;
            _src[(int)FootPart.Fight].volume = all * LookMusicRules.Level(FootLayer.Fight, _alert, _fight) * _leave;
            _src[(int)FootPart.End].volume = all * 0.5f;
        }

        /// <summary>The short chord when the last enemy is down.</summary>
        private void Close()
        {
            if (!Has(FootPart.End) || _quiet != FootQuiet.None) return;
            AudioSource e = _src[(int)FootPart.End];
            e.Stop();
            e.timeSamples = 0;
            e.PlayScheduled(AudioSettings.dspTime + 0.06);
            _hush = 0.2f;
        }

        // ------------------------------------------------------------------ making the sound

        private AudioClip NewClip(FootPart part)
        {
            int samples;
            FootScore s = LookMusicBook.Of(_mood);
            if (part == FootPart.Alert || part == FootPart.Fight) samples = LookMusicPiece.LoopSamples(s);
            else samples = Mathf.CeilToInt(LookMusicPiece.EndSamples / (float)FootRender.Slice) * FootRender.Slice;
            return AudioClip.Create("Foot music " + _mood + " " + part, samples, 1, AudioSynth.Rate, false);
        }

        // One clip for the long part, as long as the longest piece, is kept and written over: nothing piles up.
        private AudioClip CalmClip()
        {
            if (_calmClip != null) return _calmClip;
            int most = 0;
            for (int i = 0; i < LookMusicBook.Count; i++) most = Mathf.Max(most, LookMusicPiece.CalmSamples(LookMusicBook.Of((FootMood)i)));
            _calmClip = AudioClip.Create("Foot music calm", Mathf.CeilToInt(most / (float)FootRender.Slice) * FootRender.Slice, 1, AudioSynth.Rate, false);
            return _calmClip;
        }

        // At most one slice is made at a time (on a worker thread) and at most one is handed to a clip per frame.
        private void Load()
        {
            if (_workerError != null)
            {
                _broken = true;
                Log.Error("Music on foot could not be made: " + _workerError);
                return;
            }
            if (_working)
            {
                if (!_sliceReady) return;
                _working = false;
                _sliceReady = false;
                if (_job != null && _worked == _job) Upload();
                return;
            }
            if (_job == null)
            {
                // The clip of the long part is not written to while it plays.
                if (_todo.Count == 0 || (_calmOn && _todo.Peek() == FootPart.Calm)) return;
                FootPart part = _todo.Dequeue();
                _job = new Making { Mood = _mood, Part = part, Seed = part == FootPart.Calm ? _seed : 3 };
                _uploaded = 0;
            }
            _working = true;
            _worked = _job;
            ThreadPool.QueueUserWorkItem(Work, _job);
        }

        /// <summary>One part on its way. The notes are written on the worker thread too.</summary>
        private sealed class Making
        {
            public FootMood Mood;
            public FootPart Part;
            public int Seed;
            public FootRender Render;
        }

        private Making _worked;
        private AudioClip _filling;

        private void Work(object job)
        {
            try
            {
                Making m = (Making)job;
                if (m.Render == null) m.Render = new FootRender(m.Mood, m.Part, m.Seed);
                m.Render.Next(_slice);
            }
            catch (Exception e) { _workerError = e.GetType().Name + ": " + e.Message; }
            _sliceReady = true;
        }

        private void Upload()
        {
            _loadSeconds += Time.unscaledDeltaTime;
            FootPart part = _job.Part;
            if (_uploaded == 0) _filling = part == FootPart.Calm ? CalmClip() : NewClip(part);
            int room = _filling.samples - _uploaded;
            if (room >= FootRender.Slice) _filling.SetData(_slice, _uploaded);
            else if (room > 0)
            {
                float[] rest = new float[room];
                Array.Copy(_slice, rest, room);
                _filling.SetData(rest, _uploaded);
            }
            _uploaded += FootRender.Slice;
            if (!_job.Render.Finished) return;
            _job = null;
            if (part == FootPart.Calm) _calmReady = true;
            else
            {
                _clips[(int)part] = _filling;
                _src[(int)part].clip = _filling;
            }
            _filling = null;
        }
    }
}
