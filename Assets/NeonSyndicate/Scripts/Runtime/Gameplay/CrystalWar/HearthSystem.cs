using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The home base comes alive: Hearthspire's four modules, the Shatter Nights, the dawn report, street fights between
    /// syndicates and Veil surges. The books (HearthBook, NightFight) and the rules decide; this system shows them in the
    /// world and asks. It is split into parts: Yard (what stands at home), Night (the fight), Roles (the attackers), Sky,
    /// Hud, World (dawn report, waygate, guard) and Debug. Everything waits while a story mission or quest runs.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed partial class HearthSystem : MonoBehaviour, IWorldSystem
    {
        /// <summary>Starts every Console line of the home base.</summary>
        public const string LogPrefix = "[HOME] ";
        private const string HudKey = "hearthspire home", LeadKey = "home.night", QuietKey = "hearth night";
        private const int DebugOrder = 61;
        private const float PollEvery = 0.5f, ShowRange = 130f, HallRange = 190f;

        /// <summary>The live home base, or null before the boot step.</summary>
        public static HearthSystem Instance { get; private set; }

        /// <summary>True while a Shatter Night runs: the War Clock holds its attacks back, so there are never two at once.</summary>
        public static bool HoldsWarClock { get { return Instance != null && Instance._book.Stage == NightStage.Running; } }

        private readonly HearthBook _book = new HearthBook();
        private readonly List<KeyValuePair<string, int>> _price = new List<KeyValuePair<string, int>>();
        private MenuPage _debugPage;
        private HearthPanel _panel;
        private bool _mine;
        private Vector3 _ground;
        private float _poll, _logged = -999f;
        private int _troubles;

        /// <summary>The home base's numbers: levels, nights, chest.</summary>
        public HearthBook Book { get { return _book; } }
        /// <summary>True when Hearthspire stands in this world and is the player's.</summary>
        public bool Mine { get { return _mine; } }

        /// <summary>Clears the statics of the home base's classes (called from GameExtras.ResetStatics).</summary>
        public static void ResetStatics()
        {
            Instance = null;
            HearthSounds.ResetStatics();
            HearthStreets.ResetStatics();
        }

        /// <summary>Boot step (GameExtras.Boot). Uses only the registries; everything else waits for the first Update.</summary>
        public void Init()
        {
            Instance = this;
            WorldSystems.Register(this);
            HudOverlays.Register(HudKey, DrawHud);
            _debugPage = new MenuPage { Title = "Home base", Order = DebugOrder, Draw = DrawDebug };
            DebugPages.Register(_debugPage);
            _panel = gameObject.AddComponent<HearthPanel>();
            _panel.Home = this;
            MoveBook.Add("home.core", "Home base", "Hearthspire", "E", "Y", "Use the crystal desk beside the core to build turrets, a gate, a roost and a waygate.");
            MoveBook.Add("home.night", "Home base", "Shatter Night", "E at the desk", "Y at the desk", "Every third night the ward is tested. Keep attackers from the gate and the core. Calling it early pays a quarter more.");
            MoveBook.Add("home.mark", "Home base", "Turret marks", "Left mouse", "RT", "Your turrets leave a storm mark. Strike a marked attacker with another crystal, or shoot it, and the mark goes off.");
            MoveBook.Add("home.waygate", "Home base", "Waygate", "E", "Y", "Step up to the two leaning crystals at home or at your keeps to travel between them.");
        }

        private void OnDestroy()
        {
            ClearNight();
            HudOverlays.Unregister(HudKey);
            if (_debugPage != null) DebugPages.Pages.Remove(_debugPage);
            WorldSystems.All.Remove(this);
            if (Instance == this) Instance = null;
        }

        // ================================================================== saves (inside the Crystal War's block)

        /// <summary>A new game or the title screen: everything is forgotten.</summary>
        public void ResetAll()
        {
            Stop();
            _book.Reset();
        }

        /// <summary>The war wrote its block just before (it registered first); the home base adds its lines to it.</summary>
        public void Capture(SaveData d)
        {
            if (d != null) _book.Capture(d.CrystalWar);
        }

        /// <summary>Reads the home base from the war's block. Old saves start with an empty yard.</summary>
        public void Restore(SaveData d)
        {
            Stop();
            _book.Restore(d != null ? d.CrystalWar : null);
        }

        private void Stop()
        {
            if (_panel != null) _panel.CloseSilently();
            ClearNight();
            ClearYard();
            ClearWorld();
            _poll = 0f;
            _troubles = 0;
        }

        // ================================================================== the frame

        private void Update()
        {
            if (!Game.IsPlaying) return;
            try
            {
                float dt = Mathf.Min(Time.deltaTime, 0.1f);
                _poll -= Time.deltaTime;
                if (_poll <= 0f)
                {
                    _poll = PollEvery;
                    Poll();
                }
                if (_mine)
                {
                    TickYard(dt);
                    if (_book.Stage == NightStage.Running) TickNight(dt);
                }
                TickWorld(dt);
            }
            catch (Exception e)
            {
                // A bug at home must never stop the game or leave a night running for ever.
                if (Time.unscaledTime - _logged > 10f)
                {
                    _logged = Time.unscaledTime;
                    Log.Exception(LogPrefix + "Home frame", e);
                }
                if (++_troubles > 60 && _book.Stage == NightStage.Running)
                {
                    _troubles = 0;
                    StopNight("The night breaks off. It costs you nothing.");
                }
            }
        }

        /// <summary>Twice a second: is home his, what stands there, and what does the night clock say.</summary>
        private void Poll()
        {
            HearthSounds.Init(transform);
            HearthSounds.Warm();
            Vector3 core = Vector3.zero;
            bool known = Game.Strongholds != null && Game.Strongholds.CrystalWarHomeCore(out core);
            _mine = known && Game.Strongholds.Book != null && Game.Strongholds.Book.Tier > 0;
            if (known) FitHall(core - new Vector3(0f, 0.07f, 2.65f));
            if (_mine)
            {
                _ground = core - new Vector3(0f, 0.07f, 2.65f);
                FitYard();
                Answer(_book.Tick(Day, Hour, FirstEcho, Busy(), AtHome));
                if (_book.Stage != NightStage.Calling && Game.Gps != null && Game.Gps.LeadKey == LeadKey) Game.Gps.ClearLead();
            }
            else
            {
                if (_book.Stage == NightStage.Running) StopNight("");
                ClearYard();
            }
            PollWorld();
        }

        /// <summary>The hall of Artifacts beside the home stands for everybody, claimed or not, while he is near enough to see it.</summary>
        private void FitHall(Vector3 ground)
        {
            bool near = MathUtil.FlatDistance(Game.PlayerPosition, ground) < HallRange;
            if (near && !Reliquary.Built) Reliquary.Build(transform, ground);
            Reliquary.Stand(near);
        }

        private void Answer(NightCue cue)
        {
            switch (cue)
            {
                case NightCue.Announce:
                    HearthSounds.Play(HearthSounds.Clip.Bell, Game.PlayerPosition + Vector3.up * 8f, 0.8f, 1f, 200f);
                    Banner("TONIGHT THE WARD WILL BE TESTED", "Shatter Night at Hearthspire, from nine in the evening. Or call it early at the desk by the core: a quarter more reward.", Violet, 8f);
                    MoveBook.Teach("home.night");
                    break;
                case NightCue.CallHome:
                    if (AtHome)
                    {
                        Note("The ward will be tested at nine. Get ready.", 6f);
                        break;
                    }
                    HearthSounds.Play(HearthSounds.Clip.Bell, Game.PlayerPosition + Vector3.up * 8f, 0.9f, 0.84f, 200f);
                    Banner("COME HOME", "The ward waits for you until half past eleven. Stay away and the night passes, but a tenth of your stored tribute is lost.", UIKit.Gold, 8f);
                    if (Game.Gps != null) Game.Gps.SetLead(_ground + new Vector3(0f, 0f, -22f), "Hearthspire", LeadKey);
                    break;
                case NightCue.Begin:
                    string why;
                    if (!BeginNight(false, out why)) Log.Info(LogPrefix + "The night waits: " + why);
                    break;
                case NightCue.Skipped:
                    float days = TakeTribute(ShatterNightRules.Loss(true));
                    Banner("THE NIGHT PASSED WITHOUT YOU", days > 0.01f ? "The ward gave a little: " + Hours(days) + " of stored tribute is lost." : "The ward held by itself. Nothing was lost.", UIKit.Gold, 6f);
                    break;
                case NightCue.Passed:
                    Note("The ward was quiet tonight. The test comes another night.", 5f);
                    break;
            }
        }

        // ================================================================== what others are doing

        private static SiegeBook War { get { return CrystalWarSystem.Instance != null ? CrystalWarSystem.Instance.Book : null; } }
        private static int Day { get { return Game.Atmo != null ? Game.Atmo.Day : 1; } }
        private static float Hour { get { return Game.Atmo != null ? Game.Atmo.Hours : 12f; } }

        /// <summary>The nights begin only after the first echo was infused at the core.</summary>
        private static bool FirstEcho { get { return War != null && War.StrainsOwned.Count > 0; } }

        private float Distance { get { return MathUtil.FlatDistance(Game.PlayerPosition, _ground); } }

        private bool AtHome
        {
            get { return Game.Player != null && !Game.Player.IsDead && Distance < ShatterNightRules.HomeRadius && (Game.Inner == null || !Game.Inner.IsInner); }
        }

        /// <summary>True while something more important runs: a mission or quest, a siege, a boss, the police, the Veil.</summary>
        private bool Busy()
        {
            if (CrystalWarSystem.StoryMission || !CrystalWarSystem.WarOpen || QaTools.Busy) return true;
            SiegeBook war = War;
            if (war != null && (war.ActiveSiege != null || war.ActiveAttack != null)) return true;
            if (Game.Creatures != null && Game.Creatures.ActiveBoss != null) return true;
            if (Game.Wanted != null && Game.Wanted.Stars > 0) return true;
            if (Game.Inner != null && Game.Inner.IsInner) return true;
            // Another encounter holds the ground around home.
            IList<QuietLease> held = LocalQuiet.Leases;
            for (int i = 0; i < held.Count; i++)
                if (held[i] != null && held[i].Owner != QuietKey && held[i].Kind == QuietKind.Admission && MathUtil.FlatDistance(held[i].Center, _ground) < held[i].Radius + 60f) return true;
            return false;
        }

        /// <summary>A share of the tribute stored at every claimed keep is lost. Returns the in-game days it was worth.</summary>
        private static float TakeTribute(float share)
        {
            SiegeBook war = War;
            float days = 0f;
            for (int i = 0; war != null && i < war.Count; i++) days += war.TakeTribute(war.IdAt(i), Mathf.Min(share, WarClockRules.LossCap));
            return days;
        }

        // ================================================================== small helpers

        private static readonly Color Violet = new Color(0.78f, 0.5f, 1f);

        private Vector3 At(float x, float y, float z) { return _ground + new Vector3(x, y, z); }

        /// <summary>The ground under a spot around home, or the yard's own height when nothing is found.</summary>
        private Vector3 Ground(float x, float z)
        {
            Vector3 p = At(x, 0.07f, z);
            float y;
            if (CreatureDirector.GroundAt(p + Vector3.up, 6f, out y) && Mathf.Abs(y - p.y) < 6f) p.y = y;
            return p;
        }

        private static bool Calm { get { return Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects; } }

        private static void Note(string text, float seconds)
        {
            if (Game.Hud != null && !string.IsNullOrEmpty(text)) Game.Hud.Notify(text, seconds);
        }

        private static void Banner(string title, string line, Color c, float seconds)
        {
            if (Game.Hud != null) Game.Hud.Banner(title, line, c, seconds);
        }

        private static string Hours(float days)
        {
            int h = Mathf.Max(1, Mathf.RoundToInt(days * 24f));
            return h + (h == 1 ? " in-game hour" : " in-game hours");
        }
    }
}
