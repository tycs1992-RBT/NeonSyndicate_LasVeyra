using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The music of the game outside of vehicles, all of it recorded pieces: a calm one for the place, then a long while of only
    /// the world; a fight one for a real fight, in at once and out slowly; pieces of their own for bosses, breaches and big
    /// battles; a short closing after them; the title screen. It keeps quiet for the radio, the endings and street musicians
    /// and steps back while somebody speaks. This class looks at the game (FootMusic.World) and sets the loudness; TuneMind
    /// decides by the numbers of TuneRules, two TuneDecks play. Without recorded pieces it is silent.
    /// </summary>
    public sealed partial class FootMusic : MonoBehaviour
    {
        private static FootMusic _instance;
        private static float _speechUntil;
        private static float _yieldUntil;
        private static string _yieldWho = "";

        private readonly TuneDeck[] _decks = new TuneDeck[2];
        private readonly TuneFight _fight = new TuneFight();
        private TuneMind _mind;
        private TuneScene _scene = new TuneScene { Place = TuneRole.Day, Quiet = FootQuiet.NotPlaying };
        private bool _broken, _away;
        private float _lookTimer, _duck = 1f, _place = 1f;

        /// <summary>Clears everything (called from GameExtras.ResetStatics).</summary>
        public static void ResetStatics()
        {
            _instance = null;
            _speechUntil = 0f;
            _yieldUntil = 0f;
            _yieldWho = "";
            _underLevel = _underDrive = 0f;
            _underAt = -99f;
            TuneClips.ResetStatics();
        }

        /// <summary>Makes the two decks. Nothing is read before the game runs.</summary>
        public void Init()
        {
            _instance = this;
            _decks[0] = new TuneDeck(transform, "Music deck A");
            _decks[1] = new TuneDeck(transform, "Music deck B");
        }

        private void OnDestroy()
        {
            Unwatch();
            for (int i = 0; i < 2; i++) if (_decks[i] != null) _decks[i].Destroy();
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
            // The listener is paused with the game, so every piece keeps its place by itself.
            if (_broken || _decks[1] == null || GameTime.Paused || AudioListener.pause) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            try
            {
                if (_mind == null) _mind = new TuneMind(_decks[0], _decks[1], TuneClips.Book, TuneClips.Missing, UnityEngine.Random.Range(0, 9973));
                // The one frame in which another game is loaded must not pass between two looks.
                bool away = Game.State == GameState.Title || Game.State == GameState.Loading;
                _lookTimer = away != _away ? 0f : _lookTimer - dt;
                _away = away;
                if (_lookTimer <= 0f)
                {
                    _lookTimer = 0.2f;
                    LookAround(0.2f);
                }
                _mind.Step(dt, _scene);
                Mix(dt);
            }
            catch (Exception e)
            {
                _broken = true;
                Log.Exception("Recorded music", e);
                for (int i = 0; i < 2; i++) _decks[i].Close();
            }
        }

        private void Mix(float dt)
        {
            bool speech = Time.unscaledTime < _speechUntil;
            bool film = Game.State == GameState.Cutscene || (Game.Cam != null && Game.Cam.InCinematic);
            _duck = TuneRules.Duck(_duck, speech ? TuneRules.SpeechShare : film && !_scene.Title ? TuneRules.SceneShare : 1f, dt);
            bool inside = (Game.Inhabited != null && Game.Inhabited.Inside) || (Game.Interiors != null && Game.Interiors.Inside);
            _place = Mathf.MoveTowards(_place, inside && _scene.Place != TuneRole.Home ? TuneRules.InsideShare : 1f, dt * 0.4f);
            float all = Settings.MusicVolume * _duck * _place;
            for (int i = 0; i < 2; i++) _decks[i].Step(dt, all * TuneRules.Level(_decks[i].Role));
        }
    }
}
