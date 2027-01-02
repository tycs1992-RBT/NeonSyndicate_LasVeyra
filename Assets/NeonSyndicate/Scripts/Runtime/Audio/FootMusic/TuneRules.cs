using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Why the music on foot keeps quiet right now.</summary>
    public enum FootQuiet { None, NotPlaying, MusicOff, Vehicle, OtherMusic, StreetMusic }

    /// <summary>Why the last calm piece is over; it decides how long only the world is heard.</summary>
    public enum TuneEnd { First, Played, Fight, Place, Away }

    /// <summary>What is going on around him, as far as the choice of the pieces needs it.</summary>
    public struct TuneScene
    {
        /// <summary>The title screen is up.</summary>
        public bool Title;
        public FootQuiet Quiet;
        /// <summary>The role of the calm piece that belongs to the place.</summary>
        public string Place;
        /// <summary>A real fight is on (TuneFight decides).</summary>
        public bool Fight;
        /// <summary>He fights a boss, stands in a breach, or in a big battle.</summary>
        public bool Boss, Breach, Big;
        /// <summary>One of these is close enough that its piece should stand ready.</summary>
        public bool BossNear, BreachNear, BigNear;
        /// <summary>The role a great battle asks for in its running act, and the one that comes after it ("" or null: none).</summary>
        public string Asked, AskedNext;
    }

    /// <summary>
    /// The rules of the recorded music, free of the engine: which piece belongs to a place and to a fight, when music has to
    /// keep quiet, how loud and how fast everything comes and goes, and how long only the world has the word. Tested by
    /// TuneRulesTests.
    /// </summary>
    public static class TuneRules
    {
        // ------------------------------------------------------------------ loudness, as a share of the music volume

        /// <summary>A calm piece stays under everything else. The files themselves are made at -20 (calm) and -16 (fight).</summary>
        public const float CalmLevel = 0.45f, FightLevel = 0.7f, BigLevel = 0.8f, CloseLevel = 0.7f, TitleLevel = 0.6f;
        /// <summary>Share that stays while somebody speaks (half, 6 dB), while a scene has the camera, and inside a building that is not a home.</summary>
        public const float SpeechShare = 0.5f, SceneShare = 0.6f, InsideShare = 0.7f;

        // ------------------------------------------------------------------ seconds

        /// <summary>Only the world between two calm pieces.</summary>
        public const float BreathMin = 90f, BreathMax = 200f;
        /// <summary>A calm piece never starts sooner than this after the start of the one before.</summary>
        public const float BetweenStarts = 90f;
        /// <summary>A fight comes in this fast, stays this long after the last enemy and leaves this slowly.</summary>
        public const float FightIn = 0.6f, FightLinger = 5f, FightOut = 4f;
        /// <summary>One plain enemy is a real fight only when it lasts longer than this; a gap up to FightGrace does not start the count again.</summary>
        public const float FightLasts = 4f, FightGrace = 2f;
        /// <summary>A fight piece goes on where it stopped when the next fight comes within this time.</summary>
        public const float ResumeSeconds = 90f;
        /// <summary>At its end a piece crosses over into its own beginning for this long.</summary>
        public const float Cross = 2.5f;
        /// <summary>The longest closing, and how fast it comes in.</summary>
        public const float CloseLongest = 6f, CloseIn = 0.3f, CloseFightOut = 1.8f;
        /// <summary>A closing that cannot begin within this time after the victory is left out.</summary>
        public const float ClosePatience = 2.5f;
        /// <summary>How fast a calm piece makes way for a fight, and one fight piece for another (a boss comes).</summary>
        public const float CalmToFight = 1f, FightToFight = 1.6f;
        /// <summary>A new place has to last this long before the music follows, and the old piece takes this long to leave.</summary>
        public const float PlaceSettles = 7f, VeilSettles = 1.2f, LeaveSeconds = 6f, VeilLeave = 1.8f;
        /// <summary>A calm piece waits this long, held, while something else has the word; after that it is over.</summary>
        public const float Patience = 25f;
        /// <summary>Calm and title pieces come in this slowly; how fast the music makes way for others.</summary>
        public const float CalmIn = 2.5f, TitleIn = 2f, TitleOut = 1.5f, YieldOut = 1.3f;
        /// <summary>At most this many long pieces are open at the same time.</summary>
        public const int MostOpen = 2;

        // ------------------------------------------------------------------ which piece

        /// <summary>Which role belongs to where he is. The Veil comes first, then the Underheart, home, the land, then the hour.</summary>
        public static string PlaceRole(bool veil, bool under, bool home, bool frost, bool wild, bool strip, float night)
        {
            if (veil) return TuneRole.Veil;
            if (under) return TuneRole.Underheart;
            if (home) return TuneRole.Home;
            if (frost) return TuneRole.Frost;
            if (wild) return TuneRole.Wilds;
            if (night > 0.5f) return strip ? TuneRole.Strip : TuneRole.Night;
            return TuneRole.Day;
        }

        /// <summary>The role of a fight: a boss comes first, then a breach, then a big battle.</summary>
        public static string FightRole(bool boss, bool breach, bool big)
        {
            return boss ? TuneRole.Boss : breach ? TuneRole.Breach : big ? TuneRole.FightBig : TuneRole.Fight;
        }

        private static readonly Dictionary<string, string[]> Chains = MakeChains();
        private static readonly string[] Nowhere = new string[0];

        private static Dictionary<string, string[]> MakeChains()
        {
            Dictionary<string, string[]> all = new Dictionary<string, string[]>(StringComparer.Ordinal);
            string[][] help =
            {
                new[] { TuneRole.Day, TuneRole.Wilds }, new[] { TuneRole.Night, TuneRole.Day }, new[] { TuneRole.Strip, TuneRole.Night, TuneRole.Day },
                new[] { TuneRole.Wilds, TuneRole.Day }, new[] { TuneRole.Frost, TuneRole.Wilds, TuneRole.Day }, new[] { TuneRole.Home, TuneRole.Day },
                new[] { TuneRole.Veil, TuneRole.Underheart }, new[] { TuneRole.Underheart, TuneRole.Veil },
                new[] { TuneRole.Fight, TuneRole.FightBig }, new[] { TuneRole.FightBig, TuneRole.Fight },
                new[] { TuneRole.Boss, TuneRole.FightBig, TuneRole.Fight }, new[] { TuneRole.Breach, TuneRole.FightBig, TuneRole.Fight },
                new[] { TuneRole.Pair, TuneRole.Boss, TuneRole.FightBig, TuneRole.Fight }, new[] { TuneRole.Titan, TuneRole.Boss, TuneRole.FightBig, TuneRole.Fight }
            };
            foreach (string[] chain in help) all[chain[0]] = chain;
            foreach (string role in TuneRole.All()) if (!all.ContainsKey(role)) all[role] = new[] { role };
            return all;
        }

        /// <summary>The roles to look through for a piece, the wanted one first. Endings, radio and street have only themselves.</summary>
        public static string[] Chain(string role)
        {
            string[] chain;
            return role != null && Chains.TryGetValue(role, out chain) ? chain : Nowhere;
        }

        /// <summary>
        /// Picks a piece for a role, or null for silence. The piece that was heard last (last) is never taken again as long as
        /// again is false: then a related role helps out, and when there is nothing else, this time stays silent. With again
        /// (fights, title, radio) the only piece of a role may come back. missing holds the files that are not on this PC.
        /// </summary>
        public static TuneTrack Pick(TuneBook book, string role, string last, ICollection<string> missing, int seed, bool again)
        {
            if (book == null || string.IsNullOrEmpty(role)) return null;
            string[] chain = Chain(role);
            for (int c = 0; c < chain.Length; c++)
            {
                IList<TuneTrack> list = book.Of(chain[c]);
                TuneTrack same = null;
                int count = 0;
                for (int i = 0; i < list.Count; i++)
                {
                    if (missing != null && missing.Contains(list[i].File)) continue;
                    if (list[i].File == last) same = list[i];
                    else count++;
                }
                if (count > 0)
                {
                    int at = Mathf.Min(count - 1, (int)(MathUtil.Hash01(seed, 4409) * count));
                    for (int i = 0; i < list.Count; i++)
                    {
                        if (list[i].File == last || (missing != null && missing.Contains(list[i].File))) continue;
                        if (at-- == 0) return list[i];
                    }
                }
                if (again && same != null) return same;
            }
            return null;
        }

        /// <summary>True when the calm piece of one place has to leave in another. Inside the town the hour alone cuts nothing short.</summary>
        public static bool MustLeave(string from, string to) { return Land(from) != Land(to); }

        private static string Land(string role)
        {
            return role == TuneRole.Night || role == TuneRole.Strip ? TuneRole.Day : role ?? "";
        }

        /// <summary>The role that should be loud now: the title or a fight. "" means: calm pieces come and go by their own clock.</summary>
        public static string LoudRole(TuneScene s)
        {
            if (s.Title) return TuneRole.Title;
            if (s.Quiet != FootQuiet.None || !s.Fight) return "";
            return string.IsNullOrEmpty(s.Asked) ? FightRole(s.Boss, s.Breach, s.Big) : s.Asked;
        }

        /// <summary>
        /// The role whose piece should stand ready, opened and at its place, so that nothing has to be read in the moment it is
        /// needed: the fight of the place, the boss that is close, the closing of a fight that has one. "" means nothing.
        /// </summary>
        public static string ReadyRole(TuneScene s)
        {
            if (s.Title || (s.Quiet != FootQuiet.None && s.Quiet != FootQuiet.StreetMusic)) return "";
            if (!string.IsNullOrEmpty(s.Asked)) return s.AskedNext ?? "";
            if (!s.Fight) return FightRole(s.BossNear, s.BreachNear, s.BigNear);
            if (s.Boss || s.Breach) return TuneRole.Victory;
            return s.BossNear || s.BreachNear || s.BigNear ? FightRole(s.BossNear, s.BreachNear, s.BigNear) : "";
        }

        // ------------------------------------------------------------------ when

        /// <summary>One plain enemy who has just started is not a fight yet; two are, a strong one is, and one that lasts is.</summary>
        public static bool RealFight(int foes, bool strong, float seconds)
        {
            return foes >= 2 || (foes == 1 && (strong || seconds > FightLasts));
        }

        /// <summary>Whether the music on foot has to leave the word to something else, and to what. A fight is louder than a street musician.</summary>
        public static FootQuiet Quiet(bool playing, float musicVolume, bool vehicle, bool otherMusic, bool streetMusic, bool fight)
        {
            if (!playing) return FootQuiet.NotPlaying;
            if (musicVolume <= 0.001f) return FootQuiet.MusicOff;
            if (otherMusic) return FootQuiet.OtherMusic;
            if (vehicle) return FootQuiet.Vehicle;
            return streetMusic && !fight ? FootQuiet.StreetMusic : FootQuiet.None;
        }

        /// <summary>Plain words for the debug line.</summary>
        public static string Words(FootQuiet q)
        {
            switch (q)
            {
                case FootQuiet.NotPlaying: return "the game is not running (loading, down or arrested)";
                case FootQuiet.MusicOff: return "the music volume is zero";
                case FootQuiet.Vehicle: return "in a vehicle, the radio has the word";
                case FootQuiet.OtherMusic: return "another music plays (story, ending)";
                case FootQuiet.StreetMusic: return "a street musician or club is close";
                default: return "free to play";
            }
        }

        /// <summary>How long only the world is heard before the next calm piece.</summary>
        public static float Breath(TuneEnd why, int count)
        {
            float h = MathUtil.Hash01(count, 7177);
            switch (why)
            {
                case TuneEnd.First: return Mathf.Lerp(4f, 9f, h);
                case TuneEnd.Fight: return Mathf.Lerp(60f, 120f, h);
                case TuneEnd.Place: return Mathf.Lerp(18f, 35f, h);
                case TuneEnd.Away: return Mathf.Lerp(20f, 40f, h);
                default: return Mathf.Lerp(BreathMin, BreathMax, h);
            }
        }

        // ------------------------------------------------------------------ how loud

        /// <summary>The level of a role as a share of the music volume.</summary>
        public static float Level(string role)
        {
            switch (role)
            {
                case TuneRole.Fight: return FightLevel;
                case TuneRole.FightBig: case TuneRole.Boss: case TuneRole.Breach: case TuneRole.Pair: case TuneRole.Titan: return BigLevel;
                case TuneRole.Victory: case TuneRole.Defeat: return CloseLevel;
                case TuneRole.Title: return TitleLevel;
                default: return CalmLevel;
            }
        }

        /// <summary>The loudness that belongs to a fade (0 to 1). Two pieces that fade against each other keep the same power together.</summary>
        public static float Curve(float fade) { return Mathf.Sin(Mathf.Clamp01(fade) * Mathf.PI * 0.5f); }

        /// <summary>One step of the fade under speech: down in a quarter of a second, back in a second and a half.</summary>
        public static float Duck(float now, float goal, float dt)
        {
            return Mathf.MoveTowards(now, goal, Mathf.Max(0f, dt) * (goal < now ? 2.8f : 0.45f));
        }

        // ------------------------------------------------------------------ inside a piece

        /// <summary>The second at which a piece is over (what the table skips at the end is taken off). Never before its start.</summary>
        public static float StopAt(TuneTrack t, float length)
        {
            return Mathf.Max(Mathf.Min(t.Start, length), length - t.End);
        }

        /// <summary>Where the closing begins: the last bars, at most CloseLongest seconds.</summary>
        public static float CloseFrom(TuneTrack t, float length)
        {
            return Mathf.Max(Mathf.Min(t.Start, length), StopAt(t, length) - CloseLongest);
        }

        /// <summary>How long the crossing at the end of a piece lasts: Cross, and less for a very short one.</summary>
        public static float CrossOf(TuneTrack t, float length)
        {
            return Mathf.Min(Cross, (StopAt(t, length) - t.Start) * 0.25f);
        }

        // ------------------------------------------------------------------ musicians of the street

        /// <summary>How loud a street piece is at his ears: what its place gives it, less with the distance, and dull behind a door.</summary>
        public static float AtEar(float volume, float distance, float near, float far, bool behindDoor)
        {
            return volume * Mathf.Clamp01((far - distance) / Mathf.Max(0.1f, far - near)) * (behindDoor ? 0.6f : 1f);
        }

        /// <summary>True when one musician takes the word from another: only when he is clearly louder, so two never take turns on one spot.</summary>
        public static bool TakesWord(float mine, float other) { return mine > 0.02f && mine > other * 1.5f; }

        /// <summary>True when a closing may sound: only after a boss, a breach or a mission, and never into a fight that goes on.</summary>
        public static bool Closes(bool bossFell, bool breachShut, bool missionDone, bool stillFight)
        {
            return bossFell || breachShut || (missionDone && !stillFight);
        }
    }

    /// <summary>Tells a real fight from a scuffle: it starts on RealFight and ends a while after the last enemy.</summary>
    public sealed class TuneFight
    {
        private float _for, _since = 999f;

        /// <summary>True while the music of a fight is wanted.</summary>
        public bool On { get; private set; }
        /// <summary>Seconds since the last enemy attacked him.</summary>
        public float Since { get { return _since; } }

        /// <summary>One look at the enemies who attack him: how many, and whether one of them is a strong one.</summary>
        public void Step(int foes, bool strong, float dt)
        {
            if (foes > 0) { _since = 0f; _for += dt; }
            else
            {
                _since += dt;
                if (_since > TuneRules.FightGrace) _for = 0f;
            }
            On = On ? _since < TuneRules.FightLinger : TuneRules.RealFight(foes, strong, _for);
        }

        /// <summary>Forgets the fight (a boss fell, he went down, another game was loaded).</summary>
        public void Reset() { On = false; _for = 0f; _since = 999f; }
    }

    /// <summary>
    /// Notices what has just been won. A boss counts only when he was seen dead: one that is gone because the player ran away
    /// or went down is no victory. Another save with more story in it is none either.
    /// </summary>
    public sealed class TuneWins
    {
        private bool _boss, _encounter;
        private int _breaches = -1, _story = -1;

        /// <summary>
        /// One look: a living boss fights him, the boss of the last look lies there dead, how many breaches have closed, whether
        /// the arena is won, how many missions are done, whether a fight goes on. True when a closing belongs here.
        /// </summary>
        public bool Step(bool bossFight, bool bossDead, int breachesClosed, bool arenaWon, int missionsDone, bool stillFight)
        {
            bool fell = _boss && bossDead;
            bool shut = _breaches >= 0 && (breachesClosed > _breaches || (arenaWon && !_encounter));
            bool done = _story >= 0 && missionsDone > _story;
            _boss = bossFight;
            _encounter = arenaWon;
            _breaches = breachesClosed;
            _story = missionsDone;
            return TuneRules.Closes(fell, shut, done, stillFight);
        }

        /// <summary>He went down, or another game begins: whatever changes until the next look is no victory.</summary>
        public void Forget()
        {
            _boss = _encounter = false;
            _breaches = _story = -1;
        }
    }

    /// <summary>The clock of the calm pieces: which came last, and when the next one may begin.</summary>
    public sealed class TuneCalm
    {
        private float _next, _started = -9999f;
        private int _count;

        /// <summary>The file that was heard last ("" when a turn was left out, so the only piece of a land may come again).</summary>
        public string Last { get; private set; } = "";
        /// <summary>Counts pieces and silences; also the seed of the choice.</summary>
        public int Count { get { return _count; } }

        /// <summary>Seconds until the next piece may begin.</summary>
        public float Wait(float clock) { return Mathf.Max(0f, _next - clock); }

        /// <summary>A piece begins.</summary>
        public void Begin(string file, float clock) { Last = file ?? ""; _started = clock; _count++; }

        /// <summary>A piece is over, or something changed: the world has the word for a while.</summary>
        public void Over(TuneEnd why, float clock)
        {
            _count++;
            _next = Mathf.Max(clock + TuneRules.Breath(why, _count), _started + TuneRules.BetweenStarts);
        }

        /// <summary>A new land while nothing plays: its piece may come a little sooner, never later. The Veil (quick) answers at once.</summary>
        public void NewLand(float clock, bool quick)
        {
            float next = quick ? clock + 2.5f : Mathf.Max(clock + TuneRules.Breath(TuneEnd.Place, _count + 1), _started + TuneRules.BetweenStarts);
            _next = Mathf.Min(_next, next);
        }

        /// <summary>Something else had the word (a ride, a street musician) and is over: the next piece waits at least a few breaths.</summary>
        public void Back(float clock) { _next = Mathf.Max(_next, clock + Mathf.Lerp(7f, 16f, MathUtil.Hash01(_count, 7331))); }

        /// <summary>There was only the piece that had just been heard: this turn stays silent, after that it may come again.</summary>
        public void Skip(float clock)
        {
            Last = "";
            Over(TuneEnd.Played, clock);
        }

        /// <summary>The next piece may begin at once (debug, first minute).</summary>
        public void Now(float clock) { _next = clock; }
    }

    /// <summary>Remembers where a fight piece stopped, for a while.</summary>
    public sealed class TuneMemory
    {
        private readonly Dictionary<string, float> _at = new Dictionary<string, float>(StringComparer.Ordinal);
        private readonly Dictionary<string, float> _when = new Dictionary<string, float>(StringComparer.Ordinal);

        /// <summary>The piece stops at this second.</summary>
        public void Leave(string file, float at, float clock)
        {
            if (string.IsNullOrEmpty(file)) return;
            _at[file] = at;
            _when[file] = clock;
        }

        /// <summary>True when the piece was left so short a time ago that it should go on.</summary>
        public bool Fresh(string file, float clock)
        {
            float when;
            return !string.IsNullOrEmpty(file) && _when.TryGetValue(file, out when) && clock - when <= TuneRules.ResumeSeconds;
        }

        /// <summary>The second at which the piece should begin now: where it stopped, or its start.</summary>
        public float From(string file, float start, float clock)
        {
            return Fresh(file, clock) ? Mathf.Max(start, _at[file]) : start;
        }

        /// <summary>Forgets everything.</summary>
        public void Clear() { _at.Clear(); _when.Clear(); }
    }
}
