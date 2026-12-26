using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What the brain of the music needs from a deck. TuneDeck is the real one, the tests bring a silent one.</summary>
    public interface ITuneDeck
    {
        string File { get; }
        bool Empty { get; }
        /// <summary>It can start in this frame.</summary>
        bool Ready { get; }
        /// <summary>It can be heard (also while it fades away).</summary>
        bool Sounds { get; }
        /// <summary>It is heard and not on its way out.</summary>
        bool Going { get; }
        /// <summary>The second of the piece it stands at.</summary>
        float At { get; }
        string Role { get; set; }
        int Worth { get; set; }
        bool Take(TuneTrack track, float from, bool tail);
        void Go(float fadeIn, bool loop);
        void Leave(float fadeOut, bool hold);
        void Close();
    }

    /// <summary>
    /// The brain of the recorded music, free of the engine: which of the two decks plays what, when a calm piece begins and
    /// ends, how a fight comes and goes, what stands ready, and the short closings. It is told the scene every frame and
    /// moves the decks. Tested by TuneMindTests with silent decks.
    /// </summary>
    public sealed class TuneMind
    {
        /// <summary>What the main deck is used for.</summary>
        public enum Use { Nothing, Calm, Loud, Closing }

        private readonly ITuneDeck _a, _b;
        private readonly ICollection<string> _missing;
        private readonly TuneCalm _calm = new TuneCalm();
        private readonly TuneMemory _memory = new TuneMemory();
        private readonly Dictionary<string, string> _heard = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly int _seed;

        private TuneScene _scene;
        private ITuneDeck _main;
        private TuneTrack _ready;
        private string _readyRole = "", _readyLand = "", _land = "", _closing = "";
        private bool _readyFresh, _leaving, _met, _hushed;
        private int _choices;
        private float _clock, _away, _placeFor, _closeUntil;

        /// <summary>The table; it may be exchanged while the game runs.</summary>
        public TuneBook Book;
        /// <summary>A loud role that is held whatever happens (debug), "" for none.</summary>
        public string Forced = "";

        public TuneMind(ITuneDeck a, ITuneDeck b, TuneBook book, ICollection<string> missing, int seed)
        {
            _a = a;
            _b = b;
            Book = book;
            _missing = missing;
            _seed = seed;
            _choices = seed;
        }

        public Use Now { get; private set; }
        /// <summary>The role of what plays now.</summary>
        public string Role { get; private set; } = "";
        public ITuneDeck Main { get { return _main; } }
        public float Clock { get { return _clock; } }
        /// <summary>Seconds of only the world that are left.</summary>
        public float Wait { get { return _calm.Wait(_clock); } }
        /// <summary>The file of the last calm piece.</summary>
        public string LastCalm { get { return _calm.Last; } }

        /// <summary>One frame.</summary>
        public void Step(float dt, TuneScene scene)
        {
            _clock += dt;
            _placeFor = scene.Place == _scene.Place ? _placeFor + dt : 0f;
            _scene = scene;
            Decide(dt);
            Prepare();
        }

        /// <summary>Another game: the first piece of the new one comes soon, nothing else is remembered.</summary>
        public void Begin() { _met = false; _closing = ""; _memory.Clear(); }

        /// <summary>The next calm piece may begin at once (debug).</summary>
        public void CalmNow() { _met = true; _placeFor = 99f; _calm.Now(_clock); }

        /// <summary>Forgets the decks and what stood ready (the table was read again).</summary>
        public void Reset()
        {
            _a.Close();
            _b.Close();
            _main = null;
            _ready = null;
            _readyRole = _closing = Forced = "";
            Now = Use.Nothing;
        }

        /// <summary>The last bars of a victory (or defeat) piece, now. If it cannot be opened in time, there is none.</summary>
        public void CloseWith(string role)
        {
            _closing = role;
            _closeUntil = _clock + TuneRules.ClosePatience;
        }

        private void Decide(float dt)
        {
            if (_main != null && _main.Empty) _main = null;
            if (_closing.Length > 0) StartClosing();
            if (Now == Use.Closing)
            {
                if (_main != null) return;
                Now = Use.Nothing;
                _calm.Over(TuneEnd.Fight, _clock);
            }
            string loud = Forced.Length > 0 ? Forced : TuneRules.LoudRole(_scene);
            if (loud.Length > 0) { Loud(loud); return; }
            if (Now == Use.Loud) EndLoud();
            Calm(dt);
        }

        // ------------------------------------------------------------------ fights and the title

        private void Loud(string role)
        {
            if (Now == Use.Loud && Role == role && _main != null && _main.Going) return;
            TuneTrack t = PieceFor(role);
            if (t == null)
            {
                // No piece for it on this PC: silence, also for the calm piece that was on.
                if (_main != null) _main.Leave(1f, false);
                if (Now == Use.Calm) _calm.Over(TuneEnd.Fight, _clock);
                _main = null;
                Now = Use.Loud;
                Role = role;
                return;
            }
            ITuneDeck d = With(t.File);
            if (d == null)
            {
                d = Silent();
                if (d == null) return;
                d.Worth = 4;
                d.Take(t, _memory.From(t.File, t.Start, _clock), false);
                return;
            }
            // Until the new piece is open the old one goes on.
            if (!d.Ready) return;
            if (_main != null && _main != d)
            {
                if (Now == Use.Loud) _memory.Leave(_main.File, _main.At, _clock);
                _main.Leave(Now == Use.Loud ? TuneRules.FightToFight : TuneRules.CalmToFight, false);
            }
            if (Now == Use.Calm) _calm.Over(TuneEnd.Fight, _clock);
            Start(d, role, 4, role == TuneRole.Title ? TuneRules.TitleIn : TuneRules.FightIn, true, Use.Loud);
            _heard[role] = t.File;
        }

        private void EndLoud()
        {
            bool title = Role == TuneRole.Title;
            if (_main != null)
            {
                if (!title) _memory.Leave(_main.File, _main.At, _clock);
                _main.Worth = 2;
                _main.Leave(title ? TuneRules.TitleOut : TuneRules.FightOut, !title);
            }
            _main = null;
            Now = Use.Nothing;
            _calm.Over(title ? TuneEnd.First : TuneEnd.Fight, _clock);
        }

        // ------------------------------------------------------------------ calm pieces

        private void Calm(float dt)
        {
            bool quiet = _scene.Quiet != FootQuiet.None;
            float settles = (Now == Use.Calm && Role == TuneRole.Veil) || _scene.Place == TuneRole.Veil ? TuneRules.VeilSettles : TuneRules.PlaceSettles;
            if (Now == Use.Calm)
            {
                if (_main == null)
                {
                    Now = Use.Nothing;
                    _calm.Over(_leaving ? TuneEnd.Place : _away > 0f ? TuneEnd.Away : TuneEnd.Played, _clock);
                    return;
                }
                if (_leaving) return;
                if (quiet)
                {
                    // A short interruption lets the piece go on; after a longer one a new piece starts later.
                    if (_away <= 0f) { _main.Worth = 0; _main.Leave(TuneRules.YieldOut, true); }
                    _away += dt;
                    if (_away > TuneRules.Patience) _main.Close();
                    return;
                }
                if (_away > 0f) { _away = 0f; _main.Worth = 3; _main.Go(TuneRules.CalmIn, false); }
                if (_placeFor < settles || !TuneRules.MustLeave(Role, _scene.Place)) return;
                _leaving = true;
                _main.Leave(settles < 2f ? TuneRules.VeilLeave : TuneRules.LeaveSeconds, false);
                return;
            }
            if (quiet) { _hushed = true; return; }
            if (_hushed && _met) _calm.Back(_clock);
            _hushed = false;
            if (!_met) { _met = true; _land = _scene.Place; _calm.Over(TuneEnd.First, _clock); }
            else if (_placeFor < settles) return;
            if (TuneRules.MustLeave(_land, _scene.Place)) { _land = _scene.Place; _calm.NewLand(_clock, _land == TuneRole.Veil); }
            if (_calm.Wait(_clock) > 0f) return;
            TuneTrack t = TuneRules.Pick(Book, _scene.Place, _calm.Last, _missing, _calm.Count + _seed, false);
            if (t == null) { _calm.Skip(_clock); return; }
            ITuneDeck d = With(t.File);
            if (d == null)
            {
                d = Silent();
                if (d == null) return;
                d.Worth = 3;
                d.Take(t, t.Start, false);
                return;
            }
            if (!d.Ready || d.Sounds) return;
            Start(d, _scene.Place, 3, TuneRules.CalmIn, false, Use.Calm);
            _land = _scene.Place;
            _leaving = false;
            _away = 0f;
            _calm.Begin(t.File, _clock);
        }

        // ------------------------------------------------------------------ closings

        private void StartClosing()
        {
            TuneTrack t = PieceFor(_closing);
            // Never over the radio of a ride or the music of a story scene.
            bool other = _scene.Quiet == FootQuiet.Vehicle || _scene.Quiet == FootQuiet.OtherMusic;
            if (t == null || other || _clock > _closeUntil) { _closing = ""; return; }
            ITuneDeck d = With(t.File);
            if (d == null)
            {
                d = Silent();
                if (d == null) return;
                d.Worth = 5;
                d.Take(t, 0f, true);
                return;
            }
            if (!d.Ready || d == _main) return;
            if (_main != null)
            {
                if (Now == Use.Loud) _memory.Leave(_main.File, _main.At, _clock);
                _main.Leave(TuneRules.CloseFightOut, false);
            }
            Start(d, _closing, 5, TuneRules.CloseIn, false, Use.Closing);
            _heard[_closing] = t.File;
            _closing = "";
        }

        private void Start(ITuneDeck d, string role, int worth, float fadeIn, bool loop, Use use)
        {
            d.Role = role;
            d.Worth = worth;
            d.Go(fadeIn, loop);
            _main = d;
            Role = role;
            Now = use;
        }

        // ------------------------------------------------------------------ what stands ready

        private TuneTrack PieceFor(string role) { return role == _readyRole && _ready != null ? _ready : Choose(role); }

        /// <summary>Picks a piece for a loud role: the one that stopped a short time ago goes on, else another than last time.</summary>
        private TuneTrack Choose(string role)
        {
            string last;
            if (!_heard.TryGetValue(role, out last)) last = "";
            TuneTrack t = _memory.Fresh(last, _clock) && !_missing.Contains(last) ? Book.Find(last) : null;
            return t ?? TuneRules.Pick(Book, role, last, _missing, _choices, true);
        }

        /// <summary>Keeps the piece that may be needed next open and at its place on the deck that nobody hears.</summary>
        private void Prepare()
        {
            string role = Forced.Length > 0 || _closing.Length > 0 || Now == Use.Closing ? "" : TuneRules.ReadyRole(_scene), last;
            bool fresh = role.Length > 0 && _heard.TryGetValue(role, out last) && _memory.Fresh(last, _clock);
            bool gone = _ready != null && _missing.Contains(_ready.File);
            // Every land gets its own fight piece, made ready when he has come to stay.
            bool land = !_scene.Fight && _placeFor >= TuneRules.PlaceSettles && TuneRules.MustLeave(_readyLand, _scene.Place);
            if (land || _readyRole.Length == 0) _readyLand = _scene.Place;
            if (role != _readyRole || fresh != _readyFresh || gone || (land && !fresh))
            {
                // After a while a fight piece does not go on any more: it is laid ready anew, from its beginning, or another one.
                ITuneDeck old = _ready != null && role == _readyRole && !fresh ? With(_ready.File) : null;
                if (old != null && old != _main && !old.Sounds) old.Close();
                _readyRole = role;
                _readyFresh = fresh;
                _choices++;
                _ready = role.Length > 0 ? Choose(role) : null;
            }
            // On a ride and under other music nothing stands ready: what nobody hears is let go (the memory knows where it stopped).
            if (role.Length == 0 && _closing.Length == 0 && Now != Use.Loud && Now != Use.Closing) { LetGo(_a); LetGo(_b); }
            if (_ready == null || With(_ready.File) != null) return;
            ITuneDeck d = Silent();
            // What is on its way to be heard goes first.
            if (d == null || (!d.Empty && !d.Ready)) return;
            d.Role = role;
            d.Worth = 1;
            d.Take(_ready, _memory.From(_ready.File, _ready.Start, _clock), role == TuneRole.Victory || role == TuneRole.Defeat);
        }

        private void LetGo(ITuneDeck d) { if (d != _main && d.Ready && !d.Sounds) d.Close(); }

        private ITuneDeck With(string file) { return _a.File == file ? _a : _b.File == file ? _b : null; }

        /// <summary>A deck nobody hears: the empty one first, then the one whose piece only stands ready.</summary>
        private ITuneDeck Silent()
        {
            bool freeA = _a != _main && !_a.Sounds, freeB = _b != _main && !_b.Sounds;
            if (freeA && (_a.Empty || !freeB || !_b.Empty && _a.Worth <= _b.Worth)) return _a;
            return freeB ? _b : null;
        }
    }
}
