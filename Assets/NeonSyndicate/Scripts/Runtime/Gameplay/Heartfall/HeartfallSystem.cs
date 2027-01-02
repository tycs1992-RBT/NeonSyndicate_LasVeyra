using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The Heartfall: one great battle of about twenty minutes in four acts, for one to four fighters. The book
    /// (HeartfallBook) decides what happens, this system lets it happen in the world: it calls the fighters to the field, moves
    /// the acts, hears every blow, and gives back everything it took from the world when it is over. It never asks for "the
    /// player", only for the fighters of the battle (BattleParty), and the field is a setting (BattleSite).
    /// </summary>
    public sealed partial class HeartfallSystem : MonoBehaviour, IWorldSystem
    {
        /// <summary>Where the battle is: on the way there, in its acts, in its last picture, at the chest.</summary>
        public enum Scene { None, Calling, Fighting, Ending, Chest }

        public const string LogPrefix = "[HEARTFALL] ";
        private const string QuietKey = "heartfall", HudKey = "heartfall";
        private const float QuietMetres = 170f;

        public static HeartfallSystem Instance { get; private set; }
        /// <summary>True from the call until the field is empty again. A plain flag, so that pure rules may read it.</summary>
        public static bool Running { get; private set; }
        /// <summary>The battle that runs, or null.</summary>
        public static HeartRun Current { get { return Instance != null ? Instance._run : null; } }
        /// <summary>The act on the field now.</summary>
        public static HeartAct Act { get { return Running && Instance != null && Instance._run != null && Instance._run.Book != null ? Instance._run.Book.Act : HeartAct.None; } }

        /// <summary>True while its acts are fought: the whole battle is one fight for the buttons, also in a quiet moment.</summary>
        public static bool Fights { get { return Running && Instance != null && Instance._scene == Scene.Fighting; } }
        /// <summary>True in the parts that are fought from the pet's back: the way in, and the Titan's crown and shoulders.</summary>
        public static bool WantsHimUp
        {
            get { return Fights && Instance._run != null && (Act == HeartAct.Fall || (Act == HeartAct.Titan && Instance._run.Book.Phase <= 1)); }
        }

        private HeartRun _run;
        private HeartField _field;
        private Transform _root;
        private Scene _scene;
        private float _sceneT;
        private bool _ownSuppressed, _heldWardens, _gameOver;
        private int _troubles;
        private System.Random _dice = new System.Random(5);
        private readonly HeartTally _tally = new HeartTally();

        /// <summary>Scene, act and numbers in one line, for the test bot.</summary>
        public static string State
        {
            get
            {
                HeartfallSystem s = Instance;
                if (s == null || s._run == null) return "no heartfall";
                HeartRun r = s._run;
                string line = s._scene + " " + (r.Book != null ? r.Book.State() : "no book");
                if (s._pair != null) line += " | " + s._pair.DebugState;
                if (s._titan != null) line += " | " + s._titan.DebugState;
                for (int i = 1; i < r.Party.Count; i++)
                {
                    EchoFighter e = r.Party[i] as EchoFighter;
                    if (e != null) line += " | " + e.DebugState;
                }
                return line;
            }
        }

        public static void ResetStatics()
        {
            Instance = null;
            Running = false;
            BondSystem.BarRate = 1f;
            HeartParts.ResetStatics();
            HeartGlass.ResetStatics();
            _save = new HeartfallSave();
        }

        internal void Init()
        {
            Instance = this;
            _root = transform;
            WorldSystems.Register(this);
            HudOverlays.Register(HudKey, DrawHud);
            DebugPages.Register(new MenuPage { Title = "Heartfall", Order = 64, Draw = DrawDebug });
            BuildBeacon();
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            End(true);
            Running = false;
            Instance = null;
        }

        // ------------------------------------------------------------------ the call

        /// <summary>True for a place on the field of the battle that runs: camps and markers there are out of the picture until it ends.</summary>
        public static bool Covers(Vector3 place)
        {
            HeartRun r = Running ? Current : null;
            return r != null && r.Site != null && MathUtil.FlatSqrDistance(place, r.Site.Centre) < 130f * 130f;
        }

        /// <summary>Why no Heartfall can be called now, or null.</summary>
        public string WhyNot()
        {
            if (Running) return "One is falling already.";
            if (Game.Player == null || Game.Player.IsDead || !Game.IsPlaying) return "Not now.";
            if (Game.Missions != null && Game.Missions.Active != null) return "Finish what you are doing first.";
            if (RingSystem.BoutRunning || HordeSystem.InBreach) return "End the other fight first.";
            if (Game.Wanted != null && Game.Wanted.Stars > 0) return "Lose the wardens first.";
            if (Game.Inner != null && Game.Inner.IsInner) return "Not inside the Veil.";
            return null;
        }

        /// <summary>
        /// The body of the fighter this PC steers. Here the one hero of the game becomes a fighter of a battle; everything else in the
        /// battle asks the party (a test holds that).
        /// </summary>
        private PlayerController MyBody()
        {
            BattleFighter me = _run != null ? _run.Party.Mine : null;
            return me != null ? me.Body as PlayerController : Game.Player;
        }

        /// <summary>A Heartfall is called to a field: the tier, and how many Echoes come along. False when it cannot be now.</summary>
        public bool Call(int tier, int echoes, BattleSite site = null)
        {
            string why = WhyNot();
            if (why != null)
            {
                if (Game.Hud != null) Game.Hud.NotifyBattle(why, 3f);
                return false;
            }
            // The one before may have been lost by walking away.
            _away = 0f;
            StartCoroutine(Calling(Mathf.Clamp(tier, 1, HeartfallRules.Tiers), Mathf.Clamp(echoes, 0, HeartfallRules.MostFighters - 1), site ?? BattleSite.NearHome()));
            return true;
        }

        private IEnumerator Calling(int tier, int echoes, BattleSite site)
        {
            Running = true;
            _scene = Scene.Calling;
            _sceneT = 0f;
            _gameOver = false;
            _troubles = 0;
            RememberPlace();
            if (Game.Hud != null) Game.Hud.FadeTo(1f, 0.45f);
            BattleSounds.Play(BattleSounds.Clip.Zone, WarFamily.Glass, Game.Player.ChestPosition, 0.8f, 0.7f);
            yield return new WaitForSecondsRealtime(0.5f);
            bool good = false;
            try { good = Prepare(tier, echoes, site); }
            catch (Exception e) { Log.Exception(LogPrefix + "The call", e); }
            if (!good)
            {
                End(true);
                if (Game.Hud != null) Game.Hud.FadeTo(0f, 0.5f);
                yield break;
            }
            // The far land streams in behind the dark picture, and his pet is there before it gets light.
            HeartRun mine = _run;
            yield return new WaitForSecondsRealtime(0.9f);
            for (float t = 0f; t < 4f && Game.Bonds != null && Game.Bonds.WhyNoRide().Length > 0; t += 0.1f) yield return new WaitForSecondsRealtime(0.1f);
            // Another game was loaded behind the dark picture: then there is nothing to begin.
            if (_run == null || _run != mine) yield break;
            try { MountUp(); }
            catch (Exception e) { Log.Exception(LogPrefix + "Mounting", e); }
            yield return new WaitForSecondsRealtime(0.5f);
            if (_run == null || _run != mine) yield break;
            if (Game.Hud != null) Game.Hud.FadeTo(0f, 0.8f);
            _scene = Scene.Fighting;
            _sceneT = 0f;
            _run.Book.Begin();
        }

        // Where he was before the battle. A save that is made in the middle of it puts him back there.
        private Vector3 _cameFrom;
        private float _cameYaw;
        private bool _stays;

        private void RememberPlace()
        {
            bool again = _stays;
            _stays = false;
            PlayerController p = MyBody();
            if (again || p == null) return;
            _cameFrom = p.transform.position;
            _cameYaw = p.transform.eulerAngles.y;
        }

        private bool Prepare(int tier, int echoes, BattleSite site)
        {
            HeroFighter hero = new HeroFighter(Game.Player);
            HeartRun r = new HeartRun { Site = site, Tier = tier, Difficulty = (int)Settings.Difficulty };
            r.Might = Mathf.Max(0.5f, GearScoreRules.EnemyHealthScale(GearScore.Tier));
            GameObject home = new GameObject("Heartfall");
            home.transform.SetParent(_root, false);
            r.Home = home.transform;
            r.Party.Join(hero);
            r.Book = new HeartfallBook(unchecked(Environment.TickCount * 31 + tier), tier, 1 + echoes, r.Difficulty, r.Might);
            for (int i = 1; i <= echoes && i < r.Book.Who.Length; i++) r.Book.Who[i].Echo = true;
            r.Book.HeartWhole = _save.Whole;
            _run = r;
            _echoes = echoes;
            _tally.Begin(1 + echoes);
            r.Team = new HeartTeam(r, _tally);
            r.Aim = AimNow;
            LocalQuiet.AcquireAdmission(QuietKey, site.Centre, QuietMetres);
            HoldWardens(true);
            LendPet();
            site.Sweep(HeartfallRules.Radius);
            Log.Info(LogPrefix + "Tier " + tier + ", " + (1 + echoes) + " fighters, might " + r.Might.ToString("0.00") + ", at " + site.Centre.ToString("0") + ", swept " + site.Swept);
            Vector3 start = site.At(180f, HeartfallRules.RideIn);
            hero.Place(start, MathUtil.YawOf(MathUtil.Flat(site.Centre - start)));
            _field = HeartField.Make(r);
            HeartFx.Warm();
            HeartSky.SetCentre(site.Centre);
            HeartSky.Begin();
            if (Game.Creatures != null) Game.Creatures.Killed += OnCreatureKilled;
            return true;
        }

        private void HoldWardens(bool on)
        {
            if (on == _heldWardens) return;
            _heldWardens = on;
            if (Game.Wanted == null) return;
            if (on)
            {
                _ownSuppressed = Game.Wanted.Suppressed;
                Game.Wanted.Suppressed = true;
            }
            else Game.Wanted.Suppressed = _ownSuppressed;
        }

        // ------------------------------------------------------------------ the pet of this battle

        private bool _lent;

        /// <summary>
        /// Every fighter needs a grown pet for this. Whoever has a younger one, or none, gets it lent for the battle as the
        /// battle will make it: grown. In Free Roam as a Master, so that everything can be tried at once; in the story as a
        /// Senior, and the open heart makes it a Master for the last phase.
        /// </summary>
        private void LendPet()
        {
            _lent = false;
            BondSystem b = Game.Bonds;
            if (b == null) return;
            CompanionRecord r = b.Active;
            int stage = r != null ? BondSystem.StageOf(r) : -1, want = FreeRoam ? 3 : 2;
            if (stage >= want) return;
            int kind = r != null ? KindOf(r) : 0;
            b.Loan(kind, r != null ? BondSystem.HeartOf(r) : WarFamily.Glass, want);
            _lent = true;
        }

        private static int KindOf(CompanionRecord r)
        {
            switch (r.Archetype)
            {
                case BondIds.AshWarden: return 1;
                case BondIds.StormSkimmer: return 2;
                case BondIds.NeonJackal: return 3;
                case BondIds.VioletWyvern: return 4;
                default: return 0;
            }
        }

        /// <summary>The open heart's light: until the end every pet of the battle is a Master.</summary>
        private void AllMasters()
        {
            BondSystem b = Game.Bonds;
            CompanionRecord r = b != null ? b.Active : null;
            if (r == null || BondSystem.StageOf(r) >= 3) return;
            b.Loan(KindOf(r), BondSystem.HeartOf(r), 3);
            _lent = true;
            if (Game.Hud != null) Game.Hud.NotifyBattle("The open heart wakes your pet: for this fight it is a Master.", 5f);
        }

        private static bool FreeRoam { get { return Game.Root != null && Game.Root.FreeRoam; } }

        /// <summary>He starts on the back of his pet.</summary>
        private void MountUp()
        {
            if (Game.Bonds == null) return;
            string why = Game.Bonds.WhyNoRide();
            if (string.IsNullOrEmpty(why)) Game.Bonds.RideNow();
            else Log.Info(LogPrefix + "No ride at the start: " + why);
        }

        // ------------------------------------------------------------------ every frame

        private void Update()
        {
            TickBeacon();
            TickKeep();
            TickLostPage();
            if (_run == null || _scene == Scene.None || _scene == Scene.Calling) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            _sceneT += dt;
            try
            {
                switch (_scene)
                {
                    case Scene.Fighting: TickFight(dt); break;
                    case Scene.Ending: TickEnding(dt); break;
                    case Scene.Chest: TickChest(dt); break;
                }
            }
            catch (Exception e)
            {
                Log.Exception(LogPrefix + "A frame of " + _scene, e);
                if (++_troubles > 20) End(true);
            }
        }

        private void TickFight(float dt)
        {
            HeartRun r = _run;
            BattleFighter me = r.Party.Mine;
            if (me == null || me.Body == null || Game.State == GameState.Wasted)
            {
                End(true);
                return;
            }
            r.Book.Tick(dt);
            Hear();
            if (_run == null || _scene != Scene.Fighting) return;
            for (int i = 0; i < r.Party.Count; i++)
            {
                EchoFighter e = r.Party[i] as EchoFighter;
                if (e != null) e.Tick(dt);
            }
            r.Team.Tick(dt);
            TickTasks();
            TickGoal();
            TickLeash(dt);
            TickDown(dt);
            TickFoes();
            switch (r.Book.Act)
            {
                case HeartAct.Fall: TickFall(dt); break;
                case HeartAct.Storm: TickStorm(dt); break;
                case HeartAct.Wardens: TickWardens(dt); break;
                case HeartAct.Titan: TickTitan(dt); break;
            }
            r.Press = HeartfallRules.Press(r.Book.Mood);
        }

        private float _away, _goalUntil;

        /// <summary>What to do now, as a line at the foot of the screen. In a fight it leaves again: the plate at the top goes on saying it.</summary>
        private void Goal(string text, float seconds)
        {
            if (Game.Hud == null) return;
            Game.Hud.SetObjective(text);
            _goalUntil = Time.time + seconds;
        }

        private void TickGoal()
        {
            if (_goalUntil <= 0f || Time.time < _goalUntil) return;
            _goalUntil = 0f;
            if (Game.Hud != null) Game.Hud.ClearObjective();
        }

        /// <summary>Who leaves the field for too long loses it.</summary>
        private void TickLeash(float dt)
        {
            // In the first act he still comes in from far away.
            float leash = _run.Book.Act == HeartAct.Fall ? HeartfallRules.RideIn + HeartfallRules.Leash : HeartfallRules.Leash;
            bool any = false;
            for (int i = 0; i < _run.Party.Count; i++) if (MathUtil.FlatDistance(_run.Party[i].Feet, _run.Site.Centre) < leash) any = true;
            float was = _away;
            _away = any ? 0f : _away + dt;
            if (_away > 1f && was <= 1f && Game.Hud != null) Game.Hud.NotifyBattle("Back to the shard, or it is lost.", 4f);
            if (_away > HeartfallRules.LeashSeconds) _run.Book.GiveUp();
        }

        // ------------------------------------------------------------------ what the book says

        private void Hear()
        {
            HeartWord w;
            int guard = 0;
            while (_run != null && guard++ < 40 && _run.Book.Hear(out w))
            {
                try { Heard(w); }
                catch (Exception e) { Log.Exception(LogPrefix + "Hearing " + w.What, e); }
            }
        }

        private void Heard(HeartWord w)
        {
            Log.Info(LogPrefix + w.What + " " + w.A + " " + w.B + " at " + _run.Book.Clock.ToString("0"));
            _tally.Hear(w, _run);
            switch (w.What)
            {
                case HeartNews.ActBegins: ActBegins((HeartAct)w.A); break;
                case HeartNews.SealBroke: SealBroke(w.A, w.B); break;
                case HeartNews.WardFell: WardFell(); break;
                case HeartNews.WaveCalled: WaveCalled(w.A, w.B); break;
                case HeartNews.WaveComes: WaveComes(w.A, w.B); break;
                case HeartNews.WaveTurns: WaveTurns(w.A, w.B); break;
                case HeartNews.WaveHeld: WaveHeld(w.A); break;
                case HeartNews.AnchorLost: AnchorLost(w.A, w.B); break;
                case HeartNews.AnchorFull: AnchorFull(w.A); break;
                case HeartNews.AnchorSings: AnchorSings(w.A, w.B); break;
                case HeartNews.PairComes: PairComes(w.A); break;
                case HeartNews.PairOpens:
                case HeartNews.PairShuts:
                case HeartNews.PairOne:
                case HeartNews.PairFell: PairHears(w); break;
                case HeartNews.PartBroke:
                case HeartNews.PhaseEnds:
                case HeartNews.PhaseBegins:
                case HeartNews.StringCut:
                case HeartNews.HeartOpens:
                case HeartNews.HeartShuts:
                case HeartNews.RaceBegins:
                case HeartNews.RaceLost: TitanHears(w); break;
                case HeartNews.Down: WentDown(w.A, w.B); break;
                case HeartNews.Rose: Rose(w.A); break;
                case HeartNews.Out: WentOut(w.A); break;
                case HeartNews.Back: Rose(w.A, true); break;
                case HeartNews.Breath: OneBreath(); break;
                case HeartNews.WardensLeave: Say("The Wardens walk into the shard. What wakes will be stronger.", 5f); break;
                case HeartNews.Won: Won(); break;
                case HeartNews.Lost: Lost(); break;
            }
        }

        private void ActBegins(HeartAct act)
        {
            switch (act)
            {
                case HeartAct.Fall: BeginFall(); break;
                case HeartAct.Storm: BeginStorm(); break;
                case HeartAct.Wardens: BeginWardens(); break;
                case HeartAct.Titan: BeginTitan(); break;
            }
        }

        private static void Card(string title, string line, Color ink) { PetTitle.Show(title, line, ink, 2.8f, false); }

        private static void Say(string line, float seconds) { if (Game.Hud != null) Game.Hud.NotifyBattle(line, seconds); }

        /// <summary>The director gives one breath: nobody starts a new attack and no mouth pours.</summary>
        private void OneBreath()
        {
            _run.QuietUntil = Time.time + HeartfallRules.BreathSeconds;
            Say("One breath.", 2.5f);
            BattleSounds.Play(BattleSounds.Clip.Hush, WarFamily.Glass, _run.Party.Mine.Middle, 0.8f, 1f);
        }

        // ------------------------------------------------------------------ the end

        private void Won()
        {
            _scene = Scene.Ending;
            _sceneT = 0f;
            BeginWon();
        }

        private void Lost()
        {
            _scene = Scene.Ending;
            _sceneT = 0f;
            _gameOver = true;
            BeginLost();
        }

        /// <summary>Everything of the battle goes, and the world gets back what it had. Hard: in this frame.</summary>
        private void End(bool hard)
        {
            HeartRun r = _run;
            _scene = Scene.None;
            Safe("camera", EndWatch);
            Safe("kills", () => { if (Game.Creatures != null) Game.Creatures.Killed -= OnCreatureKilled; });
            if (r != null)
            {
                Safe("down", EndDown);
                Safe("team", () => { if (r.Team != null) r.Team.Leave(); });
                Safe("storm", EndStorm);
                Safe("foes", () => SendFoesAway(hard));
                Safe("pair", EndWardens);
                Safe("titan", EndTitan);
                Safe("fall", EndFall);
                Safe("echoes", () => { for (int i = 1; i < r.Party.Count; i++) { EchoFighter e = r.Party[i] as EchoFighter; if (e != null) e.Leave(); } });
                Safe("site", r.Site.Restore);
                Safe("home", () => { if (r.Home != null) Destroy(r.Home.gameObject, hard ? 0f : 0.1f); });
            }
            Safe("pet", () => { if (_lent && Game.Bonds != null) Game.Bonds.Loan(-1, WarFamily.Glass); _lent = false; });
            Safe("sky", () =>
            {
                if (hard) HeartSky.Drop();
                else if (HeartSky.Running) HeartSky.End(4f);
            });
            Safe("quiet", () => LocalQuiet.Release(QuietKey));
            Safe("wardens", () => HoldWardens(false));
            BondSystem.BarRate = 1f;
            if (Running) Safe("words", () => { if (Game.Hud != null) Game.Hud.ClearObjective(); });
            _pageAt = -1f;
            _run = null;
            _field = null;
            Running = false;
        }

        private static void Safe(string what, Action step)
        {
            try { step(); }
            catch (Exception e) { Log.Exception(LogPrefix + "Ending " + what, e); }
        }

        // ------------------------------------------------------------------ kills

        private void OnCreatureKilled(CreatureKill k)
        {
            if (_run == null || k.Body == null || k.Body.Health == null) return;
            BattleFighter f = _run.Party.Of(k.Body.Health.LastAttacker);
            if (f != null) Killed(f);
        }

        private void Killed(BattleFighter f)
        {
            _run.Book.Kill(f.Index);
            _tally.Kills[f.Index]++;
        }

        private float Roll() { return (float)_dice.NextDouble(); }
        private float Roll(float a, float b) { return a + (b - a) * (float)_dice.NextDouble(); }
    }
}
