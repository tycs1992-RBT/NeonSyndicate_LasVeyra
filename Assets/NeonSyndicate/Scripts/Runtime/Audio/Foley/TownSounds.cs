using System;
using System.Threading;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The town in the distance: the bell of the tallest house of Old Silver counts the hours, cars pass and honk far away by the
    /// time of day, gusts blow round the roofs the higher he stands, and insects sing in the wilds at night. It adds to the
    /// weather and city loops of AudioManager and is silent underground, in the Veil and before the game starts.
    /// LookTownRules has the rules and the recipes.
    /// </summary>
    public sealed class TownSounds : MonoBehaviour
    {
        private static readonly int Count = Enum.GetValues(typeof(TownSound)).Length;
        private static TownSounds _live;

        private AudioClip[] _clips;
        private float[][] _made;
        private volatile bool _madeAll;
        private volatile string _error;
        private int _handed, _strokes, _day;
        private bool _ready, _high, _placed;
        private AudioSource _wind, _insects;
        private Vector3 _tower;
        private float _hour = -1f, _strokeAt, _passAt, _lookAt, _windTo, _insectsTo, _open = 1f;
        private string _lastLine = "";

        /// <summary>Clears everything (called from GameExtras.ResetStatics).</summary>
        public static void ResetStatics() { _live = null; }

        /// <summary>Starts making the clips on a worker thread.</summary>
        public void Init()
        {
            _live = this;
            _clips = new AudioClip[Count];
            ThreadPool.QueueUserWorkItem(MakeAll);
        }

        private void MakeAll(object unused)
        {
            try
            {
                float[][] all = new float[Count][];
                for (int i = 0; i < Count; i++) if (!RecordedSounds.Has("Town " + (TownSound)i)) all[i] = LookTownRules.Make((TownSound)i);
                _made = all;
            }
            catch (Exception e) { _error = e.GetType().Name + ": " + e.Message; }
            _madeAll = true;
        }

        private void OnDestroy()
        {
            if (_clips != null) foreach (AudioClip c in _clips) RecordedSounds.Free(c);
            if (_live == this) _live = null;
        }

        private void Hand()
        {
            if (!_madeAll) return;
            if (_error != null)
            {
                Log.Error("Town sounds could not be made: " + _error);
                enabled = false;
                return;
            }
            // One clip a frame: the longest is seven seconds.
            TownSound id = (TownSound)_handed;
            float[] made = _made[_handed];
            _clips[_handed] = RecordedSounds.ClipOrMade("Town " + id, () => made ?? LookTownRules.Make(id));
            _made[_handed] = null;
            if (++_handed < Count) return;
            _made = null;
            _wind = Loop(TownSound.RoofWind);
            _insects = Loop(TownSound.Insects);
            _ready = true;
        }

        private AudioSource Loop(TownSound s)
        {
            AudioSource a = gameObject.AddComponent<AudioSource>();
            a.clip = _clips[(int)s];
            a.loop = true;
            a.spatialBlend = 0f;
            a.volume = 0f;
            a.playOnAwake = false;
            return a;
        }

        private void Update()
        {
            if (!_ready) { Hand(); return; }
            if (GameTime.Paused) return;
            float dt = Time.deltaTime;
            if (Time.time >= _lookAt)
            {
                _lookAt = Time.time + 0.4f;
                Look();
            }
            Fade(_wind, _windTo, dt);
            Fade(_insects, _insectsTo, dt);
            if (_strokes > 0 && Time.time >= _strokeAt) Stroke();
            if (Time.time >= _passAt) Far();
        }

        private static void Fade(AudioSource a, float to, float dt)
        {
            float v = Mathf.MoveTowards(a.volume, to * Settings.SfxVolume * RecordedSounds.LevelOf(a.clip), dt * 0.12f);
            a.volume = v;
            if (v > 0.001f && !a.isPlaying) a.Play();
            else if (v <= 0.001f && a.isPlaying) a.Stop();
        }

        private void Look()
        {
            PlayerController p = Game.Player;
            Atmosphere sky = Game.Atmo;
            bool outside = Game.IsPlaying && p != null && sky != null && (Game.Inner == null || !Game.Inner.IsInner);
            if (!outside)
            {
                _windTo = _insectsTo = 0f;
                _open = 0f;
                _strokes = 0;
                _hour = -1f;
                return;
            }
            Vector3 at = p.transform.position;
            bool room = Game.Interiors != null && Game.Interiors.Inside;
            bool roofed = room || (Game.Inhabited != null && Game.Inhabited.Roofed);
            // Walls let a little of the town through, the deep nothing.
            _open = Underheart04ESounds.SurfaceGain * (roofed ? 0.3f : (p.InVehicle ? 0.5f : 1f));
            bool wild = CityLayout.IsWilderness(CityLayout.DistrictAt(at));
            _windTo = LookTownRules.RoofWind(at.y, roofed || p.InVehicle) * _open;
            _insectsTo = LookTownRules.Insects(wild, CityLayout.IsSnowGround(at.x, at.z), sky.NightFactor, sky.RainAmount) * _open;
            int strokes = _hour < 0f || sky.Day - _day > 1 ? 0 : LookTownRules.Strokes(_hour, sky.Hours);
            // Without a recorded bell only the four great hours ring, not every one.
            if (strokes == 1 && !RecordedSounds.IsRecorded(_clips[(int)TownSound.BellLow])) strokes = 0;
            _hour = sky.Hours;
            _day = sky.Day;
            if (strokes > 0 && _open > 0.05f)
            {
                _strokes = strokes;
                _high = false;
                _strokeAt = Time.time;
            }
        }

        // One stroke; at the great hours the high bell answers the low one.
        private void Stroke()
        {
            _strokes--;
            _strokeAt = Time.time + LookTownRules.StrokeGap;
            Vector3 ear = Ear(), to = Tower() - ear;
            float distance = to.magnitude;
            Play(_high ? TownSound.BellHigh : TownSound.BellLow, ear + to.normalized * 25f, LookTownRules.Bell(distance) * _open, 1f);
            _high = !_high;
            _lastLine = "bell, " + distance.ToString("0") + " m away";
        }

        private void Far()
        {
            Atmosphere sky = Game.Atmo;
            float hour = sky != null ? sky.Hours : 12f;
            _passAt = Time.time + LookTownRules.NextPass(hour, UnityEngine.Random.value);
            Vector3 ear = Ear();
            if (_open < 0.2f || CombatDirector.InCombat || CityLayout.IsWilderness(CityLayout.DistrictAt(ear))) return;
            bool horn = LookTownRules.IsHorn(hour, UnityEngine.Random.value);
            TownSound s = horn ? (UnityEngine.Random.value < 0.5f ? TownSound.Horn1 : TownSound.Horn2) : (TownSound)((int)TownSound.Pass1 + UnityEngine.Random.Range(0, 3));
            float turn = UnityEngine.Random.value * Mathf.PI * 2f;
            // From a roof more of the town is heard.
            float volume = (horn ? 0.1f : 0.17f) * _open * Mathf.Lerp(1f, 1.35f, Mathf.InverseLerp(8f, 60f, ear.y));
            Play(s, ear + new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)) * 25f, volume, 0.9f + 0.2f * UnityEngine.Random.value);
            _lastLine = horn ? "a horn far away" : "a car far away";
        }

        private static Vector3 Ear() { return Game.Cam != null ? Game.Cam.transform.position : Game.PlayerPosition; }

        private void Play(TownSound s, Vector3 at, float volume, float pitch)
        {
            // The full-volume radius is wider than the distance: only the direction is taken from the place.
            if (Game.Audio != null) Game.Audio.PlayClipAt(_clips[(int)s], at, volume, pitch, 60f, 90f);
        }

        // The bell hangs in the tallest house of Old Silver, the quarter of the forge cathedrals.
        private Vector3 Tower()
        {
            if (_placed || Game.Layout == null) return _tower;
            _placed = true;
            float best = 0f;
            foreach (Block b in Game.Layout.Blocks)
            {
                if (b.District != District.OldSilver) continue;
                foreach (Lot lot in b.Lots)
                    foreach (Building house in lot.Buildings)
                    {
                        if (house.Height <= best) continue;
                        best = house.Height;
                        _tower = house.Footprint.Center(house.Height);
                    }
            }
            return _tower;
        }

        /// <summary>Rings the bell now (4 strokes for "great", else one), or plays "pass", "horn".</summary>
        public static string DebugPlay(string what)
        {
            TownSounds t = _live;
            if (t == null || !t._ready) return "The town sounds are not ready.";
            t._open = 1f;
            if (what == "pass" || what == "horn") t.Play(what == "horn" ? TownSound.Horn1 : TownSound.Pass1, Ear() + Vector3.forward * 25f, 0.3f, 1f);
            else
            {
                t._strokes = what == "great" ? 4 : 1;
                t._high = false;
                t._strokeAt = 0f;
            }
            return DebugLine();
        }

        /// <summary>What the town does right now.</summary>
        public static string DebugLine()
        {
            TownSounds t = _live;
            if (t == null || !t._ready) return "Town: not ready";
            return "Town: roof wind " + t._windTo.ToString("0.00") + ", insects " + t._insectsTo.ToString("0.00") + ", open " + t._open.ToString("0.00") + ", last " + t._lastLine + ", bell at " + t.Tower().ToString("0");
        }
    }
}
