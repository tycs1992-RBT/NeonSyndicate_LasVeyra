using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Where a breach is in its run.</summary>
    public enum HordeStage { None, Opening, Wave, Breath, BossComes, Boss, Falling, Closing }

    /// <summary>One of the map, one that shuts a hidden place, or the endless one in the Proving Ring.</summary>
    public enum HordeKind { Breach, Room, Endless }

    /// <summary>
    /// The breaches: tears that open across the map, pour out waves of swarmers with crystal fighters among them, and end in
    /// a horde boss and a chest. This class keeps the marks, runs the one breach that may be open, pays, counts the streak
    /// from breach to breach, and always cleans up after itself. Parts: Run (a breach from its opening to its end), Foes (the
    /// full enemies and the boss), Pay (crystals, chest, streak), Marks (where they stand), Rooms (the endless one in the
    /// Proving Ring and the hidden places), Hud, Page (lessons and lists) and Debug. HordeRules and HordeSites hold the
    /// rules, HordeSwarm moves the bodies, BreachLook draws the tear.
    /// </summary>
    [DefaultExecutionOrder(110)]
    public sealed partial class HordeSystem : MonoBehaviour, IWorldSystem
    {
        /// <summary>Starts every Console line of the breaches.</summary>
        public const string LogPrefix = "[HORDE] ";
        /// <summary>The mission tag of every full enemy of a breach.</summary>
        public const string FoeTag = "horde_breach";
        private const string HudKey = "horde breach", QuietKey = "horde breach", LeadKey = "horde.mark";
        private const int DebugOrder = 63, MapOrder = 40;
        private const float PollEvery = 0.5f, QuietMetres = 90f;

        /// <summary>The live system, or null before the boot step.</summary>
        public static HordeSystem Instance { get; private set; }
        /// <summary>True while a breach runs, from its opening until the tear folds. A plain flag, so that pure rules may read it.</summary>
        public static bool InBreach { get { return _inBreach || HeartfallSystem.Running; } private set { _inBreach = value; } }
        private static bool _inBreach;
        /// <summary>The stage, the wave and the streak of the breach that runs, for other systems and the test bot.</summary>
        public static HordeStage Stage { get { return Instance != null && Instance._run != null ? Instance._run.Stage : HordeStage.None; } }
        public static int Wave { get { return Instance != null && Instance._run != null ? Instance._run.Wave : 0; } }
        /// <summary>The tier of the breach that runs (1 to 5), 1 without one.</summary>
        public static int TierNow { get { return Instance != null && Instance._run != null ? BossTier(Instance._run) : 1; } }
        public static int Streak { get { return Instance != null ? Instance._streak : 0; } }

        private Transform _root;
        private MenuPage _debugPage;
        private HordeSave _spare;
        private float _poll, _logged = -999f, _cost;
        private int _troubles;

        /// <summary>Clears the statics of the breaches. Call it from GameExtras.ResetStatics.</summary>
        public static void ResetStatics()
        {
            Instance = null;
            InBreach = false;
            LastEnd = "";
            LastSeconds = 0f;
            LastKills = 0;
            Opened = Closed = 0;
            EndlessWaves = EndlessKills = EndlessPaid = 0;
            EndlessNewBest = false;
            HordeBoss.ResetStatics();
        }

        /// <summary>Boot step (GameExtras.Boot, after the Proving Ring). Uses only the registries; everything else waits for the first Update.</summary>
        public void Init()
        {
            Instance = this;
            LastEnd = LastEnd ?? "";
            WorldSystems.Register(this);
            HudOverlays.Register(HudKey, DrawHud);
            MapOverlays.Register(HudKey, MapOrder, DrawMap);
            _debugPage = new MenuPage { Title = "Hordes", Order = DebugOrder, Draw = DrawDebug };
            DebugPages.Register(_debugPage);
            _root = new GameObject("Breaches").transform;
            _root.SetParent(transform, false);
            WriteLessons();
        }

        private void OnDestroy()
        {
            try { DropAll("closing"); } catch (Exception e) { Log.Exception(LogPrefix + "Closing", e); }
            HudOverlays.Unregister(HudKey);
            MapOverlays.Unregister(HudKey);
            if (_debugPage != null) DebugPages.Pages.Remove(_debugPage);
            WorldSystems.All.Remove(this);
            if (Instance == this)
            {
                Instance = null;
                InBreach = false;
            }
        }

        // ================================================================== saves

        /// <summary>
        /// What the breaches remember. It is a part of the war's block: the war saves, loads and resets it, always before this
        /// system hears of it.
        /// </summary>
        public static HordeSave Book
        {
            get
            {
                CrystalWarSystem war = CrystalWarSystem.Instance;
                if (war != null && war.Book != null && war.Book.Horde != null) return war.Book.Horde;
                if (Instance == null) return new HordeSave();
                return Instance._spare ?? (Instance._spare = new HordeSave());
            }
        }

        /// <summary>A new game or the title screen: a running breach goes at once, and the marks are made anew.</summary>
        public void ResetAll()
        {
            DropAll("a new game");
            _spare = null;
        }

        /// <summary>The marks and the counts are written with the war. A running breach is never saved.</summary>
        public void Capture(SaveData d) { }

        /// <summary>A load in the middle of a breach: everything of it goes, and the marks of the loaded save come.</summary>
        public void Restore(SaveData d)
        {
            DropAll("a load");
            _spare = null;
        }

        /// <summary>Everything of the breaches leaves the world at once, without a word and without pay.</summary>
        private void DropAll(string why)
        {
            if (_run != null) Lose(why, true);
            FinishFold();
            DropStrays();
            DropPrize();
            ClearFlying();
            ClearMarks();
            _streak = 0;
            _streakLeft = 0f;
            _lastSpot = Vector3.zero;
            _lastHour = -1f;
        }

        /// <summary>
        /// A boss that still falls apart when its breach is over, and what the debug calls put into the world: neither belongs to
        /// a breach that runs, so it is taken away here.
        /// </summary>
        private static bool DropStrays()
        {
            bool any = HordeBoss.Instance != null;
            if (any) HordeBoss.Instance.Fold();
            HordeSwarm swarm = HordeSwarm.Instance;
            if (swarm == null || swarm.Alive == 0) return any;
            swarm.Clear();
            return true;
        }

        // ================================================================== the frame

        private void Update()
        {
            GameState state = Game.State;
            if (state == GameState.Title || state == GameState.Loading)
            {
                if (_run != null || _prize != null || _marks.Count > 0 || HordeBoss.Instance != null) DropAll("the title");
                if (state == GameState.Title && _sites == null) ReadPlans();
                return;
            }
            float dt = Time.deltaTime;
            // The Forge stops the game while it is open, so this is asked before the clock is.
            if (_streak > 0 && _run == null && Game.Crafting != null && Game.Crafting.ScreenOpen) WentShopping();
            if (dt <= 0f) return;
            long from = System.Diagnostics.Stopwatch.GetTimestamp();
            try
            {
                // When he falls the world stands still for it, so this comes before the check for play.
                PlayerController p = Game.Player;
                if (p != null && p.IsDead)
                {
                    if (_run != null && _run.Kind != HordeKind.Endless) HeFell();
                    else if (_streak > 0) EndStreak(null);
                }
                TickFold();
                if (Game.IsPlaying)
                {
                    dt = Mathf.Min(dt, 0.1f);
                    _poll -= dt;
                    bool poll = _poll <= 0f;
                    if (poll) _poll = PollEvery;
                    if (_run != null) TickRun(dt, poll);
                    TickFlying(dt);
                    TickPrize(dt);
                    TickStreak(dt, poll);
                    TickMarks(dt, poll);
                }
            }
            catch (Exception e)
            {
                // A bug in the breach must never trap him in one or leave the swarm behind.
                if (Time.unscaledTime - _logged > 10f)
                {
                    _logged = Time.unscaledTime;
                    Log.Exception(LogPrefix + "Breach frame", e);
                }
                if (_run != null && ++_troubles > 20)
                {
                    _troubles = 0;
                    Lose("a fault", true);
                    Note("The breach shuts by itself. Nothing is lost.", 4f);
                }
            }
            float ms = (System.Diagnostics.Stopwatch.GetTimestamp() - from) * 1000f / System.Diagnostics.Stopwatch.Frequency;
            _cost = Mathf.Lerp(_cost, ms, 0.05f);
        }

        // ================================================================== small helpers

        /// <summary>The greater thing that goes on now, or null. No breach opens beside it, and a running one folds for it.</summary>
        private static string Greater()
        {
            if (CrystalWarSystem.StoryMission || (Game.Missions != null && Game.Missions.Active != null)) return "your task";
            if (QaTools.Busy) return "a test run";
            if (HearthSystem.HoldsWarClock) return "the Shatter Night";
            if (Game.Creatures != null && Game.Creatures.ActiveBoss != null) return "a great beast";
            return null;
        }

        /// <summary>Why no breach can open now, or null.</summary>
        private static string Problem()
        {
            PlayerController p = Game.Player;
            if (p == null || p.Health == null || p.IsDead || !Game.IsPlaying) return "Not now.";
            string greater = Greater();
            if (greater != null) return "The breach stays shut: first " + greater + ".";
            if (RingSystem.BoutRunning) return "Finish your bout first.";
            if (p.InVehicle) return "Step down first.";
            if (Game.Wanted != null && Game.Wanted.Stars > 0) return "Lose the wardens first.";
            return null;
        }

        private static bool InVeil { get { return Game.Inner != null && Game.Inner.IsInner; } }

        private static bool PastPrologue
        {
            get { return (Game.Root != null && Game.Root.FreeRoam) || (Game.Missions != null && Game.Missions.StoryProgress >= 1); }
        }

        private static bool PadInUse { get { return Pad.Connected && Pad.LastUsed; } }

        private static void Note(string text, float seconds)
        {
            if (Game.Hud != null && !string.IsNullOrEmpty(text)) Game.Hud.Notify(text, seconds);
        }

        /// <summary>The damage of one light hit of a beginner's ember blade: every number of a breach is measured by it.</summary>
        private static float Hit { get { return GauntletMoves.BaseDamage(default(ArmKind)); } }

        /// <summary>How much more health enemies have because of what he wears.</summary>
        private static float CityHealth { get { return GearScoreRules.EnemyHealthScale(GearScore.Tier); } }
    }
}
