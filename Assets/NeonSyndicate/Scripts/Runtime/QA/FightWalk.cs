using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// A test player for the crystal battle (off unless somebody starts it). At a pretend controller, with the pace of a
    /// person, it fights every kind of enemy in every family, an elite and a captain of each, one enemy without the pet and a
    /// crowd of ten: only gauntlets, answers, swap, special, quick powers and the pet, never a gun. It writes down how long
    /// each fight took, what was answered, what it cost and how smoothly the game ran, and holds it against the targets.
    /// In the editor call FightWalk.StartRun("", 0.6f) in Play mode. The built game starts it with "-fightWalk folder" and
    /// quits at the end. Nothing is saved while it runs, and in the editor nothing for the rest of the session either.
    /// </summary>
    public sealed partial class FightWalk : MonoBehaviour
    {
        private enum Step { Boot, Place, Settle, Fight, After }

        private sealed class Foe
        {
            public NpcController Who;
            public bool Fallen;
            public System.Action<DamageInfo> Toll;
            /// <summary>The attack he announces now: whether there is one, how far it has run, its best answer, the game seconds until it lands and when the test player could first see it.</summary>
            public bool Open;
            public float Run, Left, SeenAt;
            public BattleAnswer Best;
            /// <summary>What the test player makes of it, and how much too early or too late he will press.</summary>
            public FightChoice Choice;
            public float Off;
        }

        private const string Quiet = "fight walk";
        private const string LessonsKey = "NSLV_moves_taught", HintsKey = "NSLV_reshint";
        private const int Hints = 3;

        /// <summary>True while the test player fights.</summary>
        public static bool Running { get; private set; }

        /// <summary>What it has seen so far: a line for every fight, at the end the table against the targets.</summary>
        public static string Report { get { return _report.ToString(); } }

        /// <summary>Where the fights are, and which way he looks at the start: an open flat place at home. Somebody may move it before a run (the Proving Ring).</summary>
        public static Vector3 Arena = new Vector3(2f, 0f, 24f);
        public static float Facing = 350.5f;

        private static readonly StringBuilder _report = new StringBuilder();
        private static FightWalk _live;

        private readonly List<FightResult> _done = new List<FightResult>(32);
        private readonly List<Foe> _foes = new List<Foe>(FightWalkRules.CrowdSize);
        private readonly Dictionary<string, int> _errors = new Dictionary<string, int>();
        private List<FightRound> _rounds;
        private System.Random _rnd = new System.Random(7);
        private string _folder;
        private float _skill;
        private bool _quit, _over, _healNow;
        private Step _step;
        private int _index, _faults;
        private float _limit, _nextTry, _until, _began, _firstHit, _lastFall, _away, _petAsk, _petBy;
        private Vector3 _place;
        private float _yaw;
        private FightResult _now;
        private ExchangeCount _exchange;
        /// <summary>The counters of the game when this fight began.</summary>
        private int[] _tally;
        private FightPace _pace;

        // ================================================================== starting and stopping

        /// <summary>
        /// Starts the round in the game that is running (from the title screen it starts Free Roam first). only: names of
        /// fights or parts of them, "" for all. skill: how often the test player finds the best answer, 0 to 1. False when it
        /// cannot start; Report says why.
        /// </summary>
        public static bool StartRun(string only = "", float skill = FightWalkRules.DefaultSkill) { return Begin(only, skill, null, false); }

        /// <summary>Ends the run now; the fights so far are written down.</summary>
        public static void Stop()
        {
            if (_live != null) _live.End("stopped by the tester");
        }

        /// <summary>Clean start for Enter Play Mode without a domain reload.</summary>
        public static void ResetStatics()
        {
            Running = false;
            _live = null;
            _report.Length = 0;
            Arena = new Vector3(2f, 0f, 24f);
            Facing = 350.5f;
            ResetFilm();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void FromCommandLine()
        {
            if (Application.isEditor) return;
            string folder, only;
            float skill;
            if (!FightWalkRules.ReadArgs(Environment.GetCommandLineArgs(), out folder, out only, out skill)) return;
            ReadFilm(Environment.GetCommandLineArgs());
            Begin(only, skill, folder, true);
        }

        private static bool Begin(string only, float skill, string folder, bool quit)
        {
            if (Running) return false;
            _report.Length = 0;
            if (LookAutopilot.Running || LookShots.Busy || QaTools.Busy || StoryWalk.Busy)
            {
                Say("Another test is running. Wait for its end first.");
                return false;
            }
            List<FightRound> rounds = FightWalkRules.Choose(only);
            GameObject go = new GameObject("Fight walk");
            DontDestroyOnLoad(go);
            FightWalk w = go.AddComponent<FightWalk>();
            Running = true;
            _live = w;
            w._rounds = rounds;
            w._skill = Mathf.Clamp01(skill);
            w._quit = quit;
            w._place = Arena;
            w._yaw = Facing;
            w._folder = string.IsNullOrEmpty(folder) ? Path.Combine(Application.temporaryCachePath, "FightWalk") : folder;
            // Real seconds: the built game needs a while from the start of the program to the first step.
            w._limit = Time.unscaledTime + 300f;
            if (rounds.Count > 0) return true;
            StringBuilder names = new StringBuilder();
            foreach (FightRound r in FightWalkRules.Rounds()) names.Append(names.Length > 0 ? ", " : "").Append(r.Name);
            w.End("no fight is called \"" + only + "\". There are: " + names);
            return false;
        }

        private static void Say(string line)
        {
            _report.Append(line).Append('\n');
            Log.Info("[FightWalk] " + line);
        }

        private void OnEnable() { Application.logMessageReceived += Heard; }

        private void OnDisable() { Application.logMessageReceived -= Heard; }

        private void OnDestroy()
        {
            // Play mode was left, or somebody destroyed it: the player still gets everything back.
            if (_over) return;
            _over = true;
            Safely("controller", DropPad);
            Safely("give back", GiveBack);
            Running = false;
            if (_live == this) _live = null;
        }

        private void Heard(string text, string stack, LogType type)
        {
            if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert) return;
            if (_now != null) _now.Errors++;
            string key = type + ": " + (text.Length > 240 ? text.Substring(0, 240) : text).Replace('\n', ' ');
            if (type == LogType.Exception && !string.IsNullOrEmpty(stack)) key += " | " + stack.Split('\n')[0];
            int n;
            _errors.TryGetValue(key, out n);
            _errors[key] = n + 1;
        }

        // ================================================================== frame

        private void Update()
        {
            if (_over) return;
            // A new game from the title screen may load the world again and clear every static field: the run goes on.
            Running = true;
            _live = this;
            // Nothing that happens in these fights may reach the player's saves.
            LookShots.HoldAutosave(true);
            float now = Time.unscaledTime;
            try { Tick(now); }
            catch (Exception e)
            {
                Log.Exception("Fight walk", e);
                if (++_faults >= 12) End("stopped, the tester itself failed: " + e.GetType().Name);
                else if (_now != null) Finish("the tester failed");
                else if (_step != Step.Boot) { _step = Step.After; _until = now + 1f; }
            }
        }

        private void Tick(float now)
        {
            if (_step == Step.Boot)
            {
                Boot(now);
                return;
            }
            PlayerController p = Game.Player;
            if (p == null || p.Combat == null || Game.Cam == null || Game.State == GameState.Title || Game.State == GameState.Loading)
            {
                End("the game was left");
                return;
            }
            CloseScreens();
            switch (_step)
            {
                case Step.Place: Place(p, now); break;
                case Step.Settle: Settle(p, now); break;
                case Step.Fight: Fight(p, now); break;
                default: if (now >= _until) Next(); break;
            }
        }

        /// <summary>The game's own cards and shops wait for a key that nobody presses here.</summary>
        private static void CloseScreens()
        {
            if (Game.State == GameState.Title) return;
            if (Game.Phone != null && Game.Phone.IsOpen) Game.Phone.Close();
            if (Game.Menus != null && Game.Menus.IsOpen) Game.Menus.Close();
        }

        private void Boot(float now)
        {
            if (now > _limit)
            {
                End("the game did not reach free play (" + Game.State + ")");
                return;
            }
            if (Game.Root == null) return;
            if (Game.State == GameState.Title)
            {
                if (now < _nextTry) return;
                _nextTry = now + 6f;
                Game.Root.NewGame(true);
                return;
            }
            if (Game.State != GameState.Playing) return;
            CloseScreens();
            if (Game.Player == null || Game.Player.Combat == null || Game.Player.IsDead || Game.Cam == null || Game.Atmo == null || QaSession.Interruption() != null) return;
            if (Game.Missions != null && Game.Missions.Active != null)
            {
                End("a mission is running, finish or leave it first");
                return;
            }
            // In a new game the pet joins him a few seconds after the start.
            if (_petBy <= 0f) _petBy = now + 8f;
            if (Game.Bonds != null && Game.Bonds.Active == null && now < _petBy) return;
            TakeOver(Game.Player);
            if (!OnKeys && !OpenPad())
            {
                End("this build cannot read a controller, so there is nobody who could play");
                return;
            }
            _step = Step.Place;
        }

        // ================================================================== one fight after another

        private void Place(PlayerController p, float now)
        {
            SweepUp();
            LetGo();
            if (Game.Wanted != null) Game.Wanted.ClearAll();
            if (Game.Police != null) Game.Police.ClearAll();
            p.Teleport(GameRoot.FindGround(_place + Vector3.up) + Vector3.up * 0.1f, _yaw);
            Game.Cam.Yaw = _yaw;
            Game.Cam.Pitch = 8f;
            p.PutGunAway();
            p.Combat.ResetState();
            Dress();
            Gauntlets.SetMain(_main);
            Gauntlets.SetOff(_off);
            Fresh(p);
            if (Game.Atmo != null)
            {
                Game.Atmo.SetWeather(Weather.Clear, true);
                Game.Atmo.SetTime(Hour);
                Game.Atmo.Frozen = true;
            }
            _step = Step.Settle;
            // The first time the place has to load around him.
            _until = now + (_done.Count == 0 ? 5f : 1.2f);
            _petBy = _until + 6f;
            _petAsk = 0f;
        }

        /// <summary>Full health, the armour he came with and full energy: every fight starts the same.</summary>
        private void Fresh(PlayerController p)
        {
            p.Health.Revive(p.Health.MaxHealth);
            p.Health.Armor = _wasArmor;
            p.Health.Invulnerable = false;
            if (Game.Abilities != null) Game.Abilities.Energy = Game.Abilities.MaxEnergy;
        }

        private void Settle(PlayerController p, float now)
        {
            FightRound r = _rounds[_index];
            bool pet = PetAsWanted(r.Pet, now);
            if (now < _until || !pet && now < _petBy) return;
            if (!pet) Say("(the pet did not " + (r.Pet ? "come" : "go") + " before " + r.Name + ")");
            _now = new FightResult { Round = r };
            _tally = FightSenses.Tally();
            _exchange = new ExchangeCount();
            _pace = new FightPace();
            _rnd = new System.Random(100 + _index + Take * 37);
            _began = now;
            _firstHit = _lastFall = _away = 0f;
            _healNow = false;
            TollStart();
            Spawn(r, p);
            if (_foes.Count == 0)
            {
                Finish("no enemy could be placed");
                return;
            }
            Ready(now);
            FilmOn(r);
            _step = Step.Fight;
        }

        private static readonly int[] GangOf = { 0, 4, 2, 5 };

        private void Spawn(FightRound r, PlayerController p)
        {
            Quaternion face = Quaternion.Euler(0f, _yaw, 0f);
            bool many = r.Enemies > 1;
            int rank = r.Class == FightClass.Elite ? 1 : r.Class == FightClass.Captain ? 2 : 0;
            // For a film they come from further away.
            float away = _film != null || !string.IsNullOrEmpty(FilmTo) ? 15f : 9f;
            for (int i = 0; i < r.Enemies; i++)
            {
                WarFamily f = many ? FightWalkRules.CrowdFamily(i) : r.Family;
                CrewKind k = many ? FightWalkRules.CrowdKind(i) : r.Kind;
                int gang = GangOf[(int)f];
                Vector3 at = GameRoot.FindGround(p.transform.position + face * new Vector3((i - (r.Enemies - 1) * 0.5f) * 2.4f, 0f, away + i % 2 * 2f) + Vector3.up);
                NpcController n = NpcController.Spawn(at + Vector3.up * 0.05f, _yaw + 180f, NpcRole.Enemy, Gangs.Look(Gangs.Get(gang), _rnd), gang);
                if (n == null) continue;
                Foe foe = new Foe { Who = n };
                _foes.Add(foe);
                n.DropsLoot = false;
                n.Arm(WeaponId.VectorSidearm);
                // The crew called "band" is led by a captain; the others in it are ordinary.
                int his = r.Led && i == 0 ? 2 : rank;
                if (his == 1) n.MakeElite("Test elite");
                else if (his == 2) n.MakeChampion("Test captain", 0);
                n.FightAs(k, f, his);
                n.Health.Damaged += FoeHurt;
                foe.Toll = info => TollHurt(n, info);
                n.Health.Damaged += foe.Toll;
                n.Attack(p);
            }
        }

        private void Fight(PlayerController p, float now)
        {
            float real = now - _began;
            // The first moment belongs to the building of the enemies, not to the fight.
            if (real > 1f) _now.Frames.Add(Time.unscaledDeltaTime * 1000f);
            if (_healNow)
            {
                _healNow = false;
                p.Health.Revive(p.Health.MaxHealth);
            }
            int up = 0;
            for (int i = 0; i < _foes.Count; i++)
            {
                Foe f = _foes[i];
                if (f.Fallen) continue;
                if (f.Who == null || f.Who.IsDead)
                {
                    f.Fallen = true;
                    f.Open = false;
                    _lastFall = Time.time;
                }
                else up++;
            }
            if (up == 0)
            {
                Finish("won");
                return;
            }
            if (real > FightWalkRules.LongestFight)
            {
                Finish("not finished");
                return;
            }
            string stopped = p.IsDead ? "he fell" : p.InVehicle ? "he sits in a car" : QaSession.Interruption();
            _away = stopped == null ? 0f : _away + Time.unscaledDeltaTime;
            if (_away > 12f)
            {
                Finish("not finished, " + stopped);
                return;
            }
            TollTick();
            FilmTick();
            Watch(p, now);
            Play(p, now);
        }

        /// <summary>Looks who announces an attack. What he makes of it is decided once for each attack.</summary>
        private void Watch(PlayerController p, float now)
        {
            for (int i = 0; i < _foes.Count; i++)
            {
                Foe f = _foes[i];
                if (f.Fallen) continue;
                BattleAnswer best = BattleAnswer.None;
                float run = 0f, left = 0f;
                bool has = f.Who.Target == p && ((ICrystalSign)f.Who).CrystalSign(out best, out run, out left) && best != BattleAnswer.None;
                if (has && (!f.Open || run < f.Run - 0.05f))
                {
                    f.SeenAt = now;
                    f.Choice = FightWalkRules.Choice(_skill, Roll());
                    f.Off = FightWalkRules.Shaky(_skill, Roll());
                    _exchange.Sign(i, Time.time, left);
                }
                f.Open = has;
                f.Run = run;
                f.Best = best;
                f.Left = left;
            }
        }

        private float Roll() { return (float)_rnd.NextDouble(); }

        /// <summary>The fight is over, one way or the other: its line is written and the place is cleared a moment later.</summary>
        private void Finish(string how)
        {
            FightResult r = _now;
            _now = null;
            LetGo();
            _step = Step.After;
            _until = Time.unscaledTime + (_film != null ? FilmOut : 1.6f);
            if (r == null) return;
            Close(r, how);
            Say(FightWalkRules.Line(r));
            Say(TollLine());
            WriteFiles("running, " + _done.Count + " of " + _rounds.Count);
        }

        private void Close(FightResult r, string how)
        {
            PlayerController p = Game.Player;
            r.How = how;
            r.Won = how == "won";
            int[] tally = FightSenses.Tally();
            for (int i = 0; _tally != null && i < tally.Length && i < _tally.Length; i++) r.Tally[i] = Mathf.Max(0, tally[i] - _tally[i]);
            r.Seconds = _firstHit > 0f ? Mathf.Max(0f, (r.Won ? _lastFall : Time.time) - _firstHit) : 0f;
            r.Real = _began > 0f ? Time.unscaledTime - _began : 0f;
            r.Signs = _exchange != null ? _exchange.Signs : 0;
            r.Exchanges = _exchange != null ? _exchange.Exchanges : 0;
            r.Presses = _pace != null ? _pace.Presses : 0;
            r.Health = p != null && p.Health != null ? Mathf.Clamp01(p.Health.Health / Mathf.Max(1f, p.Health.MaxHealth)) : 0f;
            _done.Add(r);
        }

        private void Next()
        {
            FilmOff();
            SweepUp();
            if (++_index >= _rounds.Count) End("done");
            else _step = Step.Place;
        }

        /// <summary>Takes away every enemy, their beasts and what is still in the air.</summary>
        private void SweepUp()
        {
            for (int i = 0; i < _foes.Count; i++)
            {
                NpcController n = _foes[i].Who;
                if (n == null) continue;
                if (n.Health != null) { n.Health.Damaged -= FoeHurt; n.Health.Damaged -= _foes[i].Toll; }
                if (n.CrewBeast != null) Destroy(n.CrewBeast.gameObject);
                Destroy(n.gameObject);
            }
            _foes.Clear();
            if (CrewBattle.Instance != null) CrewBattle.Instance.Clear();
        }

        // ================================================================== what is counted

        private int Find(CharacterBase who)
        {
            if (who == null) return -1;
            for (int i = 0; i < _foes.Count; i++) if (_foes[i].Who == who) return i;
            return -1;
        }

        private void FirstHit() { if (_now != null && _firstHit <= 0f) _firstHit = Mathf.Max(0.001f, Time.time); }

        /// <summary>A power counts as his first hit too, and so does a strike of the pet: the game gives him the credit for it.</summary>
        private void FoeHurt(DamageInfo info) { if (info.FromPlayer) FirstHit(); }

        private void OnHit(CharacterBase who, ArmKind form, GauntletHit kind, bool killed)
        {
            if (_now == null || Find(who) < 0) return;
            _now.Hits++;
            FirstHit();
        }

        private void OnSwapped(ArmKind main, ArmKind off) { if (_now != null) _now.Swaps++; }

        private void OnPet(CharacterBase who) { if (_now != null) _now.Tags++; }

        private void OnAnswered(BattleAnswer a, CharacterBase from, WarFamily family)
        {
            if (_now == null) return;
            int i = (int)a;
            if (i > 0 && i < _now.Answers.Length) _now.Answers[i]++;
            _exchange.Close(Find(from), Time.time);
        }

        private void PlayerHurt(DamageInfo info)
        {
            PlayerController p = Game.Player;
            if (_now == null || p == null) return;
            float lost = p.Health.LastApplied + p.Health.LastArmorApplied;
            if (lost <= 0f) return;
            _now.Taken += lost;
            int who = Find(info.Source != null ? info.Source.GetComponentInParent<CharacterBase>() : null);
            if (who >= 0) _exchange.Close(who, Time.time);
        }

        /// <summary>A blow that would have ended him. He never falls here: it is counted, and he goes on with full health.</summary>
        private bool WouldFall(DamageInfo info)
        {
            if (_wasLethal != null && _wasLethal(info)) return true;
            if (_now != null) _now.Falls++;
            _healNow = true;
            return true;
        }

        // ================================================================== taking over and giving back

        private bool _taken, _lent, _wasFrozen, _wasInvulnerable, _wasBackground, _hadLessons;
        private Vector3 _wasAt;
        private float _wasYaw, _wasHealth, _wasArmor, _wasEnergy, _wasHours;
        private Weather _wasWeather;
        private WeaponId _wasWeapon;
        private int _wasVSync, _wasRate;
        private string _wasLessons;
        private List<string> _wasKnown;
        private readonly int[] _wasHints = new int[Hints];
        private int[] _wasUse, _wasAnswers;
        private Func<DamageInfo, bool> _wasLethal;
        private ArmKind _main, _off;
        private int _pet = -1, _petState;
        private float _petHealth, _petRest;

        /// <summary>Remembers everything a run changes. It all comes back in GiveBack.</summary>
        private void TakeOver(PlayerController p)
        {
            _taken = true;
            if (Game.Inner != null && Game.Inner.IsInner) Game.Inner.Shift(false, true);
            if (p.InVehicle) p.ExitVehicleImmediate(false);
            _wasAt = p.transform.position;
            _wasYaw = p.transform.eulerAngles.y;
            _wasHealth = p.Health.Health;
            _wasArmor = p.Health.Armor;
            _wasInvulnerable = p.Health.Invulnerable;
            _wasWeapon = p.Weapons != null ? p.Weapons.Inventory.Current : WeaponId.Fists;
            _wasEnergy = Game.Abilities != null ? Game.Abilities.Energy : 0f;
            _wasHours = Game.Atmo.Hours;
            _wasFrozen = Game.Atmo.Frozen;
            _wasWeather = Game.Atmo.Target;
            _wasBackground = Application.runInBackground;
            _wasVSync = QualitySettings.vSyncCount;
            _wasRate = Application.targetFrameRate;
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            LevelOn();
            RememberLessons();
            BattleSave s = Gauntlets.Save;
            _wasUse = s.FormUse != null ? (int[])s.FormUse.Clone() : null;
            _wasAnswers = s.Answers != null ? (int[])s.Answers.Clone() : null;
            if (!Gauntlets.Two && !Gauntlets.Lending)
            {
                // Somebody at the start of the story wears one form on both arms: the second one is lent, so there is something to swap.
                Gauntlets.Lend(true);
                _lent = true;
                Gauntlets.SetOff(Gauntlets.Main == ArmKind.Ember ? ArmKind.Storm : ArmKind.Ember);
            }
            _main = Gauntlets.Main;
            _off = Gauntlets.Off;
            CompanionRecord r = Game.Bonds != null ? Game.Bonds.Active : null;
            if (r != null)
            {
                _pet = r.Uid;
                _petState = r.State;
                _petHealth = r.Health01;
                _petRest = r.RecoverIn;
            }
            _wasLethal = p.Health.OnLethal;
            p.Health.OnLethal = WouldFall;
            p.Health.Damaged += PlayerHurt;
            BattleHooks.Hit += OnHit;
            BattleHooks.Swapped += OnSwapped;
            BattleHooks.Answered += OnAnswered;
            BattleHooks.PetTagged += OnPet;
            // Events and hunts of the open world stay away from the place while he fights there.
            LocalQuiet.AcquireAdmission(Quiet, _place, 90f);
            Say("Fight walk: " + _rounds.Count + " fights, skill " + _skill.ToString("0.00", CultureInfo.InvariantCulture) + ", difficulty " + Settings.Difficulty + (OnKeys ? ", on mouse and keyboard" : ", on a controller") + ", forms " + _main + " and " + _off + (_lent ? " (lent)" : "")
                + ", health " + p.Health.MaxHealth.ToString("0", CultureInfo.InvariantCulture) + (r != null ? ", pet " + BondSystem.NameOf(r) : ", he has no pet, so every fight is without one"));
            Say("graphics " + Settings.Graphics + ", " + Screen.width + "x" + Screen.height + ", " + SystemInfo.graphicsDeviceName + (Application.isEditor ? ", in the editor (slower than the built game)" : ""));
        }

        private void GiveBack()
        {
            if (!_taken) return;
            _taken = false;
            LevelBack();
            BattleHooks.Hit -= OnHit;
            BattleHooks.Swapped -= OnSwapped;
            BattleHooks.Answered -= OnAnswered;
            BattleHooks.PetTagged -= OnPet;
            Safely("lessons", ForgetNewLessons);
            Safely("quiet place", () => LocalQuiet.Release(Quiet));
            Safely("frames", () =>
            {
                Application.runInBackground = _wasBackground;
                QualitySettings.vSyncCount = _wasVSync;
                Application.targetFrameRate = _wasRate;
            });
            Safely("gauntlets", () =>
            {
                if (_lent) Gauntlets.Lend(false);
                else
                {
                    Gauntlets.SetMain(_main);
                    Gauntlets.SetOff(_off);
                }
                BattleSave s = Gauntlets.Save;
                if (_wasUse != null) s.FormUse = _wasUse;
                if (_wasAnswers != null) s.Answers = _wasAnswers;
            });
            Safely("pet", PetBack);
            Safely("sky", () =>
            {
                if (Game.Atmo == null) return;
                Game.Atmo.Frozen = _wasFrozen;
                Game.Atmo.SetWeather(_wasWeather, true);
                Game.Atmo.SetTime(_wasHours);
            });
            Safely("player", () =>
            {
                PlayerController p = Game.Player;
                if (p == null || p.Health == null) return;
                p.Health.Damaged -= PlayerHurt;
                p.Health.OnLethal = _wasLethal;
                p.Health.Revive(_wasHealth);
                p.Health.Armor = _wasArmor;
                p.Health.Invulnerable = _wasInvulnerable;
                if (Game.Abilities != null) Game.Abilities.Energy = _wasEnergy;
                if (p.Combat != null) p.Combat.ResetState();
                if (p.Weapons != null && p.Weapons.Inventory.Current != _wasWeapon) p.Weapons.Inventory.Select(_wasWeapon);
                p.Teleport(_wasAt, _wasYaw);
            });
        }

        // The lessons the player has seen are kept outside his saves, so they are remembered and put back by hand.

        private static HashSet<string> KnownMoves()
        {
            FieldInfo f = typeof(MoveBook).GetField("_known", BindingFlags.Static | BindingFlags.NonPublic);
            return f != null ? f.GetValue(null) as HashSet<string> : null;
        }

        private void RememberLessons()
        {
            _hadLessons = PlayerPrefs.HasKey(LessonsKey);
            _wasLessons = PlayerPrefs.GetString(LessonsKey, "");
            HashSet<string> known = KnownMoves();
            _wasKnown = known != null ? new List<string>(known) : null;
            for (int i = 0; i < Hints; i++) _wasHints[i] = PlayerPrefs.HasKey(HintsKey + i) ? PlayerPrefs.GetInt(HintsKey + i, 0) : -1;
        }

        private void ForgetNewLessons()
        {
            HashSet<string> known = KnownMoves();
            if (known != null && _wasKnown != null)
            {
                known.Clear();
                foreach (string id in _wasKnown) known.Add(id);
            }
            if (_hadLessons) PlayerPrefs.SetString(LessonsKey, _wasLessons);
            else PlayerPrefs.DeleteKey(LessonsKey);
            for (int i = 0; i < Hints; i++)
            {
                if (_wasHints[i] >= 0) PlayerPrefs.SetInt(HintsKey + i, _wasHints[i]);
                else PlayerPrefs.DeleteKey(HintsKey + i);
            }
        }

        // ------------------------------------------------------------------ the pet

        /// <summary>Calls the pet or sends it home. True once it is as this fight wants it.</summary>
        private bool PetAsWanted(bool want, float now)
        {
            BondSystem b = Game.Bonds;
            CompanionRecord r = b != null ? b.Active : null;
            if (r == null) return true;
            if (b.ActiveBody != null == want)
            {
                if (want) r.Health01 = 1f;
                return true;
            }
            if (now < _petAsk) return false;
            _petAsk = now + 1f;
            string said;
            if (!want) b.SendHome(r.Uid, out said);
            else if (r.State == (int)CompanionState.Downed) WakePet(r);
            else b.Summon(r.Uid, out said);
            return false;
        }

        private static void WakePet(CompanionRecord r)
        {
            r.State = (int)CompanionState.Following;
            r.RecoverIn = 0f;
            r.Health01 = 1f;
        }

        private void PetBack()
        {
            CompanionRecord r = Game.Bonds != null && _pet >= 0 ? Game.Bonds.Find(_pet) : null;
            if (r == null) return;
            string said;
            if (r.State == (int)CompanionState.Downed) WakePet(r);
            bool rested = _petState == (int)CompanionState.Resting, rests = r.State == (int)CompanionState.Resting;
            if (rested && !rests) Game.Bonds.SendHome(_pet, out said);
            else if (!rested && rests) Game.Bonds.Summon(_pet, out said);
            if (_petState == (int)CompanionState.Downed) r.State = _petState;
            r.Health01 = _petHealth;
            r.RecoverIn = _petRest;
        }

        // ================================================================== the end

        private static void Safely(string what, Action a)
        {
            try { a(); }
            catch (Exception e) { Log.Exception("Fight walk, " + what, e); }
        }

        private void End(string how)
        {
            if (_over) return;
            _over = true;
            if (_now != null)
            {
                FightResult r = _now;
                _now = null;
                Close(r, how);
                Say(FightWalkRules.Line(r));
            }
            Safely("film", FilmOff);
            Safely("controller", DropPad);
            Safely("enemies", SweepUp);
            Safely("give back", GiveBack);
            Say("== " + how + ", " + _done.Count + " of " + (_rounds != null ? _rounds.Count : 0) + " fights");
            if (_done.Count > 0) _report.Append(FightWalkRules.Table(_done));
            _report.Append("different errors in the log: ").Append(_errors.Count).Append('\n');
            foreach (KeyValuePair<string, int> e in _errors) _report.Append("  ").Append(e.Value).Append(" x ").Append(e.Key).Append('\n');
            Safely("files", () => WriteFiles(how));
            Running = false;
            if (_live == this) _live = null;
            // The autosave stays quiet for the rest of the session: experience of these fights is still in the running game.
            LookShots.HoldAutosave(true);
            if (_quit && !Application.isEditor) Application.Quit(0);
            Destroy(gameObject);
        }

        /// <summary>Writes both files after every fight, so a run that is cut short leaves what it has seen.</summary>
        private void WriteFiles(string how)
        {
            StringBuilder b = new StringBuilder(FightWalkRules.CsvHead).Append('\n');
            for (int i = 0; i < _done.Count; i++) b.Append(FightWalkRules.CsvRow(_done[i])).Append('\n');
            try
            {
                Directory.CreateDirectory(_folder);
                File.WriteAllText(Path.Combine(_folder, "fightwalk.csv"), b.ToString());
                File.WriteAllText(Path.Combine(_folder, "fightwalk.txt"), _report + "(" + how + ", " + DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + ")\n");
            }
            catch (Exception e) { Log.Warn("Fight walk could not write its files to " + _folder + ": " + e.Message); }
        }
    }
}
