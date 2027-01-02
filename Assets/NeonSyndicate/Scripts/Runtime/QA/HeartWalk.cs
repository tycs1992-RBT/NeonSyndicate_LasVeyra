using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// A test player for the great battle (Heartfall). It plays a whole battle, or one act of it, on a pretend mouse and keyboard:
    /// it rides to the field, breaks the ward, holds the anchors, answers the Wardens, and brings the Titan down, with the reaction
    /// time and the mistakes of a person. The good plan uses everything the game gives him, the poor plan only swings his fists.
    /// In the editor call HeartWalk.StartRun("tier=1 echoes=0 plan=good") in Play mode; the built game starts it with
    /// "-heartWalk folder -heartOrders "tier=1 echoes=3"" and quits at the end. Nothing is saved while it runs.
    /// </summary>
    public sealed partial class HeartWalk : MonoBehaviour
    {
        private enum Step { Boot, Calling, Fight, Chest, Over }

        /// <summary>True while the test player fights.</summary>
        public static bool Running { get; private set; }

        /// <summary>What it has seen so far.</summary>
        public static string Report { get { return _report.ToString(); } }

        private static readonly StringBuilder _report = new StringBuilder();
        private static HeartWalk _live;
        private static readonly CultureInfo Ci = CultureInfo.InvariantCulture;

        // what is played
        private int _tier = 1, _echoes, _from = 1;
        private int _quality = -1;
        private bool _good = true, _quit, _hard, _film, _moments;
        private float _fast = 1f, _most = 1700f, _shotEvery, _skill = 0.85f;
        private string _folder = "";
        private System.Random _rnd = new System.Random(7);

        // where it is
        private Step _step;
        private float _now, _stepAt, _limit, _nextTry, _nextShot, _nextLine, _fightFrom;
        private bool _jumped, _won, _ended;
        private int _shot, _faults, _errors;
        private FightFilm _reel;
        private bool _wasHard;
        private readonly Dictionary<string, int> _said = new Dictionary<string, int>();

        // the frames of each act
        private readonly float[] _sum = new float[6], _worst = new float[6];
        private readonly int[] _frames = new int[6];
        private readonly int[,] _hist = new int[6, 101];
        private readonly float[] _lost = new float[6];
        private readonly Dictionary<string, float> _hurtBy = new Dictionary<string, float>();

        // ================================================================== starting and stopping

        /// <summary>
        /// Starts a battle in the game that is running. Orders are words like tier=1, echoes=3, from=4 (the act it jumps to),
        /// plan=good or poor, fast=2, most=180 (seconds of battle, then it stops), shots=5 (a picture every five seconds),
        /// seed=3, hard=1 (nothing hurts him), film=1 (film=2: only the great moments stay), folder=C:/somewhere.
        /// </summary>
        public static bool StartRun(string orders) { return Begin(orders, null, false); }

        public static void Stop() { if (_live != null) _live.End("stopped"); }

        /// <summary>Clean start for Enter Play Mode without a domain reload.</summary>
        public static void ResetStatics()
        {
            Running = false;
            _live = null;
            _report.Length = 0;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void FromCommandLine()
        {
            if (Application.isEditor) return;
            string[] args = Environment.GetCommandLineArgs();
            string folder = null, orders = "";
            for (int i = 0; i + 1 < args.Length; i++)
            {
                if (args[i] == "-heartWalk") folder = args[i + 1];
                else if (args[i] == "-heartOrders") orders = args[i + 1];
            }
            if (folder != null) Begin(orders, folder, true);
        }

        private static bool Begin(string orders, string folder, bool quit)
        {
            if (Running) return false;
            _report.Length = 0;
            if (FightWalk.Running || LookAutopilot.Running || LookShots.Busy || QaTools.Busy || StoryWalk.Busy)
            {
                Say("Another test is running.");
                return false;
            }
            GameObject go = new GameObject("Heart walk");
            DontDestroyOnLoad(go);
            HeartWalk w = go.AddComponent<HeartWalk>();
            Running = true;
            _live = w;
            w._quit = quit;
            w._folder = string.IsNullOrEmpty(folder) ? Path.Combine(Application.temporaryCachePath, "HeartWalk") : folder;
            foreach (string word in (orders ?? "").Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int eq = word.IndexOf('=');
                if (eq > 0) w.Order(word.Substring(0, eq).ToLowerInvariant(), word.Substring(eq + 1));
            }
            w._limit = Time.unscaledTime + 300f;
            Say("Heartfall, tier " + w._tier + ", " + w._echoes + " Echoes, " + (w._good ? "the good plan" : "the poor plan") + (w._from > 1 ? ", from act " + w._from : "") + (w._fast > 1f ? ", " + w._fast + " times as fast" : ""));
            return true;
        }

        private void Order(string key, string value)
        {
            float v;
            bool n = float.TryParse(value, NumberStyles.Float, Ci, out v);
            switch (key)
            {
                case "tier": if (n) _tier = Mathf.Clamp((int)v, 1, HeartfallRules.Tiers); break;
                case "echoes": if (n) _echoes = Mathf.Clamp((int)v, 0, HeartfallRules.MostFighters - 1); break;
                case "from": if (n) _from = Mathf.Clamp((int)v, 1, 4); break;
                case "fast": if (n) _fast = Mathf.Clamp(v, 1f, 4f); break;
                case "most": if (n) _most = Mathf.Max(5f, v); break;
                case "shots": if (n) _shotEvery = Mathf.Max(0f, v); break;
                case "skill": if (n) _skill = Mathf.Clamp01(v); break;
                case "seed": if (n) _rnd = new System.Random((int)v); break;
                case "hard": _hard = value == "1"; break;
                case "film":
                    _film = value == "1" || value == "2";
                    _moments = value == "2";
                    break;
                case "quality": if (n) _quality = Mathf.Clamp((int)v, 0, 3); break;
                case "folder": _folder = value; break;
                case "plan":
                    _good = value != "poor";
                    if (!_good) _skill = 0.3f;
                    break;
            }
        }

        private static void Say(string line)
        {
            _report.Append(line).Append('\n');
            Log.Info("[HeartWalk] " + line);
        }

        private void OnEnable() { Application.logMessageReceived += Heard; }
        private void OnDisable() { Application.logMessageReceived -= Heard; }

        private void OnDestroy()
        {
            if (!_ended) GiveBack();
            if (_live == this)
            {
                _live = null;
                Running = false;
            }
        }

        private void Heard(string text, string stack, LogType type)
        {
            if (type == LogType.Log && text.StartsWith("[NeonSyndicate] [HEARTFALL]", StringComparison.Ordinal))
            {
                string one = text.Substring(27).Split('\n')[0].Trim();
                if (one.Length > 130) one = one.Substring(0, 130);
                _report.Append("  ").Append(one).Append(" | ").Append(Health()).Append(_reel != null ? " | film " + _reel.Seconds.ToString("0.0", Ci) : "").Append('\n');
                if (_moments && _reel != null) Moment(one);
                return;
            }
            if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert) return;
            _errors++;
            string key = text.Split('\n')[0] + (type == LogType.Exception && !string.IsNullOrEmpty(stack) ? " @ " + stack.Split('\n')[0] : "");
            int c;
            _said.TryGetValue(key, out c);
            _said[key] = c + 1;
            if (c == 0 && _said.Count < 12) _report.Append("  ERROR ").Append(key.Length > 300 ? key.Substring(0, 300) : key).Append('\n');
        }

        /// <summary>
        /// With film=2 a whole battle is filmed, but only its great moments stay. Together with fast=2 or more the game runs at its
        /// own speed while such a moment is on the film, and fast in between.
        /// </summary>
        private void Moment(string news)
        {
            string[] w = news.Split(' ');
            switch (w[0])
            {
                case "ActBegins": Keep(1f, w.Length > 1 && w[1] == "1" ? 42f : 9f); break;
                case "SealBroke": Keep(5f, 5f); break;
                case "WardFell": Keep(7f, 6f); break;
                case "AnchorSings": Keep(5f, 8f); break;
                case "WaveTurns": Keep(1f, 4f); break;
                case "PairOpens": Keep(4f, 6f); break;
                case "PairOne": Keep(3f, 9f); break;
                case "PairFell": Keep(7f, 5f); break;
                case "Down": Keep(5f, 11f); break;
                case "PartBroke": Keep(5f, 2f); break;
                case "PhaseEnds": Keep(6f, 6f); break;
                case "StringCut": Keep(2f, 5f); break;
                case "HeartOpens": Keep(7f, 11f); break;
                case "RaceBegins":
                    Keep(1f, 16f);
                    // The race is filmed from its end, so all of it runs at its own speed.
                    _ownSpeed = Mathf.Max(_ownSpeed, Time.unscaledTime + 120f);
                    break;
                case "Won":
                    _ownSpeed = 0f;
                    Keep(13f, 45f);
                    break;
            }
        }

        private float _ownSpeed;

        private void Keep(float before, float after)
        {
            _reel.Keep(before, after);
            _ownSpeed = Mathf.Max(_ownSpeed, Time.unscaledTime + after);
        }

        private static string Health()
        {
            PlayerController p = Game.Player;
            return p == null || p.Health == null ? "-" : "hp " + Mathf.RoundToInt(100f * p.Health.Health / Mathf.Max(1f, p.Health.MaxHealth)) + " bar " + (Game.Bonds != null ? Mathf.RoundToInt(Game.Bonds.LinkMeter * 100f) : 0);
        }

        // ================================================================== frame

        private void Update()
        {
            if (_ended) return;
            Running = true;
            _live = this;
            LookShots.HoldAutosave(true);
            bool paused = Game.State == GameState.Paused;
            if (!paused) _now += Time.unscaledDeltaTime * _fast;
            try { Tick(); }
            catch (Exception e)
            {
                Log.Exception("Heart walk", e);
                TestKeys.Next();
                if (++_faults >= 12) End("stopped, the tester itself failed: " + e.GetType().Name);
            }
        }

        private void Tick()
        {
            if (_step == Step.Boot)
            {
                Boot();
                return;
            }
            PlayerController p = Game.Player;
            if (p == null || Game.Cam == null || Game.State == GameState.Title || Game.State == GameState.Loading)
            {
                End("the game was left");
                return;
            }
            if (Game.Phone != null && Game.Phone.IsOpen) Game.Phone.Close();
            if (Game.Menus != null && Game.Menus.IsOpen) Game.Menus.Close();
            if (_moments && _fast > 1f && _reel != null) GameTime.SetFast(Time.unscaledTime < _ownSpeed ? 1f : _fast);
            HeartfallSystem.Scene scene = HeartfallSystem.Now;
            switch (_step)
            {
                case Step.Calling:
                    TestKeys.Next();
                    if (scene == HeartfallSystem.Scene.Fighting)
                    {
                        _step = Step.Fight;
                        _stepAt = _fightFrom = _now;
                        if (_film) _reel = FightFilm.Begin(Path.Combine(_folder, "film"), 30);
                        if (_moments)
                        {
                            _reel.Rolling(13f);
                            if (_from <= 1) Keep(0f, 42f);
                        }
                        p.Health.Damaged += Hurt;
                    }
                    else if (_now - _stepAt > 30f) End("the battle did not begin: " + (HeartfallSystem.Instance != null ? HeartfallSystem.Instance.WhyNot() : "no system"));
                    break;
                case Step.Fight:
                    Fight(p, scene);
                    break;
                case Step.Chest:
                    ToChest(p, scene);
                    break;
            }
        }

        private void Boot()
        {
            if (Time.unscaledTime > _limit)
            {
                End("the game did not reach free play (" + Game.State + ")");
                return;
            }
            if (Game.Root == null) return;
            if (Game.State == GameState.Title)
            {
                if (Time.unscaledTime < _nextTry) return;
                _nextTry = Time.unscaledTime + 6f;
                Game.Root.NewGame(true);
                return;
            }
            if (Game.State != GameState.Playing) return;
            if (Game.Menus != null && Game.Menus.IsOpen) Game.Menus.Close();
            PlayerController p = Game.Player;
            if (p == null || p.Combat == null || p.IsDead || Game.Cam == null || Game.Atmo == null || Game.Bonds == null || HeartfallSystem.Instance == null) return;
            if (Game.Bonds.Active == null && Time.unscaledTime < _limit - 270f) return;
            if (p.Mounted || CombatDirector.InCombat && _now < 10f) return;
            if (Game.Wanted != null) Game.Wanted.ClearAll();
            Game.Atmo.SetWeather(Weather.Clear, true);
            p.Health.Revive(p.Health.MaxHealth);
            p.PutGunAway();
            _wasHard = p.Health.Invulnerable;
            p.Health.Invulnerable = _hard;
            GameTime.SetFast(_fast);
            if (_quality >= 0)
            {
                // For this run only: a graphics preset, and every picture the PC can draw.
                Settings.Graphics = (GraphicsPreset)_quality;
                Settings.ApplyGraphics();
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
            }
            string why = HeartfallSystem.Instance.WhyNot();
            if (why != null || !HeartfallSystem.Instance.Call(_tier, _echoes))
            {
                End("the battle cannot be called: " + why);
                return;
            }
            _step = Step.Calling;
            _stepAt = _now;
        }

        private void Fight(PlayerController p, HeartfallSystem.Scene scene)
        {
            HeartRun r = HeartfallSystem.Current;
            if (r == null || r.Book == null || scene != HeartfallSystem.Scene.Fighting)
            {
                // Won or lost: the fight is over, what follows is the fall and the chest, or the way home.
                TestKeys.Next();
                _won = r != null && r.Book != null && r.Book.Act == HeartAct.Won;
                Say((_won ? "WON" : "LOST") + " after " + HeartTally.Time(r != null ? r.Book.Clock : 0f) + ", winds left " + (r != null ? r.Book.Winds : 0));
                Table(r);
                _step = Step.Chest;
                _stepAt = _now;
                return;
            }
            if (!_jumped)
            {
                // A later act begins when he has come to the field.
                _jumped = _from <= 1 || MathUtil.FlatDistance(p.transform.position, r.Site.Centre) < 60f || _now - _fightFrom > 45f;
                if (_jumped && _from > 1) HeartfallSystem.DebugTo((HeartAct)_from);
            }
            int act = Mathf.Clamp((int)r.Book.Act, 0, 5);
            float ms = Time.unscaledDeltaTime * 1000f;
            if (r.Book.ActTime > 2f)
            {
                _sum[act] += ms;
                _frames[act]++;
                _worst[act] = Mathf.Max(_worst[act], ms);
                _hist[act, Mathf.Clamp(Mathf.RoundToInt(ms), 0, 100)]++;
            }
            Play(p, r);
            if (_now >= _nextLine)
            {
                _nextLine = _now + 10f;
                _report.Append("  . ").Append(r.Book.State()).Append(" | ").Append(Health()).Append(p.Mounted ? " rides" : "").Append(Game.Bonds.Whole ? " one" : "").Append(Game.Bonds.LineOn ? " line" : "").Append(" swarm ").Append(r.Swarm != null ? r.Swarm.Alive : 0).Append(" at ").Append((p.transform.position - r.Site.Centre).ToString("0")).Append(" does ").Append(_does).Append('\n');
                Write(null);
            }
            Picture();
            if (_now - _fightFrom > _most)
            {
                Say("TIME after " + HeartTally.Time(r.Book.Clock) + " in act " + r.Book.Act);
                Table(r);
                End("the time of this run is over");
            }
        }

        private void Picture()
        {
            if (_shotEvery <= 0f || _now < _nextShot || (_reel != null && _reel.TakesNow)) return;
            _nextShot = _now + _shotEvery;
            Directory.CreateDirectory(_folder);
            ScreenCapture.CaptureScreenshot(Path.Combine(_folder, _shot.ToString("000", Ci) + "_" + Mathf.RoundToInt(_now - _fightFrom).ToString("0000", Ci) + ".png"));
            _shot++;
        }

        /// <summary>After the fight: to the chest, open it, read the page, go home.</summary>
        private void ToChest(PlayerController p, HeartfallSystem.Scene scene)
        {
            TestKeys.Next();
            Picture();
            HeartfallPanel page = FindAnyObjectByType<HeartfallPanel>();
            if (page != null && page.IsOpen)
            {
                if (_pageAt <= 0f)
                {
                    _pageAt = Time.unscaledTime + 4f;
                    _pageShot = Time.unscaledTime + 2f;
                }
                if (_pageShot > 0f && Time.unscaledTime > _pageShot)
                {
                    _pageShot = 0f;
                    Directory.CreateDirectory(_folder);
                    ScreenCapture.CaptureScreenshot(Path.Combine(_folder, "page.png"));
                }
                if (Time.unscaledTime < _pageAt) return;
                Say("the page was read");
                page.Choose(HeartfallPanel.Then.Home);
                End(_won ? "won" : "lost");
                return;
            }
            HeartfallSystem s = HeartfallSystem.Instance;
            Vector3 at;
            if (_won && s != null && s.ChestAt(out at))
            {
                _look = at + Vector3.up;
                _does = "chest";
                if (p.Mounted) Dismount(p);
                else if (MathUtil.FlatDistance(at, p.transform.position) > 2.2f) _go = at - p.transform.position;
                else Press(KeyCode.E, 0.1f, 0.8f);
                Drive(p);
            }
            if (_now - _stepAt > 90f) End("the chest or the page did not come (" + scene + ")");
        }

        private float _pageAt, _pageShot;

        private void Hurt(DamageInfo info)
        {
            HeartRun r = HeartfallSystem.Current;
            PlayerController p = Game.Player;
            if (r == null || r.Book == null || p == null) return;
            float lost = (p.Health.LastApplied + p.Health.LastArmorApplied) / Mathf.Max(1f, p.Health.MaxHealth);
            _lost[Mathf.Clamp((int)r.Book.Act, 0, 5)] += lost;
            string by = info.Source != null ? info.Source.name : info.Type.ToString();
            if (_threat) by += " (" + _threatWhat + (_threatDoes ? "" : " missed") + ")";
            float was;
            _hurtBy.TryGetValue(by, out was);
            _hurtBy[by] = was + lost;
        }

        // ================================================================== the report

        private void Table(HeartRun r)
        {
            if (r == null || r.Book == null) return;
            for (int a = 1; a <= 4; a++)
            {
                if (_frames[a] == 0) continue;
                int seen = 0, p99 = 0, p95 = 0;
                for (int m = 0; m <= 100; m++)
                {
                    seen += _hist[a, m];
                    if (p95 == 0 && seen >= _frames[a] * 0.95f) p95 = m;
                    if (p99 == 0 && seen >= _frames[a] * 0.99f) p99 = m;
                }
                Say("act " + a + ": " + HeartTally.Time(r.Book.Took[a]) + ", health lost " + Mathf.RoundToInt(_lost[a] * 100f) + " percent, frames " + (_sum[a] / _frames[a]).ToString("0.0", Ci) + " ms average, 95 of 100 under " + p95 + ", 99 under " + p99 + ", worst " + _worst[a].ToString("0", Ci));
            }
            for (int i = 0; i < r.Party.Count; i++)
                Say("fighter " + i + " " + r.Party[i].Name + ": kills " + r.Book.Who[i].Kills + ", downs " + r.Book.Who[i].Downs + ", saves " + r.Book.Who[i].Saves + ", dealt " + Mathf.RoundToInt(r.Book.Who[i].Dealt));
            List<KeyValuePair<string, float>> by = new List<KeyValuePair<string, float>>(_hurtBy);
            by.Sort((x, y) => y.Value.CompareTo(x.Value));
            StringBuilder b = new StringBuilder("hurt by: ");
            for (int i = 0; i < by.Count && i < 9; i++) b.Append(by[i].Key).Append(' ').Append(Mathf.RoundToInt(by[i].Value * 100f)).Append("; ");
            Say(b.ToString());
            if (r.Team != null && r.Party.Count > 1) Say("team: shared fusions " + r.Team.Shared + ", two as one " + r.Team.Joined + ", hands taken " + r.Team.Hands + " (cuts " + r.Team.HandCuts + ")");
            Say("answers: seen " + _seen + ", tried " + _tried + "; links " + _links + ", great attacks " + _greats + ", songs " + _songs + ", tonics " + _tonics + ", one " + _ones + ", errors " + _errors);
        }

        private void Write(string how)
        {
            try
            {
                Directory.CreateDirectory(_folder);
                File.WriteAllText(Path.Combine(_folder, "heart.txt"), _report.ToString() + (how != null ? "END " + how + "\n" : ""));
            }
            catch (Exception e) { Log.Warn("Heart walk: " + e.Message); }
        }

        private void End(string how)
        {
            if (_ended) return;
            _ended = true;
            Say("END " + how);
            GiveBack();
            Write(how);
            Running = false;
            _live = null;
            Destroy(gameObject);
            if (_quit) Application.Quit();
        }

        private void GiveBack()
        {
            TestKeys.ResetStatics();
            GameTime.SetFast(1f);
            if (_reel != null) _reel.End();
            _reel = null;
            PlayerController p = Game.Player;
            if (p == null || p.Health == null) return;
            p.Health.Damaged -= Hurt;
            p.Health.Invulnerable = _wasHard;
            // A battle that was only tried in part is taken away, so that the next one can be called.
            HeartfallSystem.DebugLeave();
            if (Game.Bonds != null && Game.Bonds.Whole) Game.Bonds.OneNow(false);
            if (p.Mounted) p.DropMount();
        }
    }
}
