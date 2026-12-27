using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What a bout of the Proving Ring is. Endless is the breach without an end: HordeSystem runs its waves, the ring holds him. Hands is the practice of the ten hand moves, Rival a fight against Ilven Sarrow and his beast.</summary>
    public enum RingMode { Free, First, Trial, Endless, Hands, Rival }

    /// <summary>How a bout ended.</summary>
    public enum RingEnd { Won, Lost, Left, Skipped, Broken }

    /// <summary>
    /// Everything that happens at the Proving Ring in the home court (in front of Veyra Lofts): the keeper and his prompt, the guided first bout, free
    /// bouts against chosen echoes, the twelve trials, and the loan of every form, power and pet for the time of a bout. The
    /// opponents are echoes of crystal: they fight like the real crews and break into shards when they fall, so nothing in
    /// the world counts them as killed. Parts: Bout (the fight), First (the lessons), Loan, Hud, Debug. RingRules and
    /// RingTrials hold the rules; RingPanel is the screen; RingPlace is the place itself.
    /// </summary>
    [DefaultExecutionOrder(110)]
    public sealed partial class RingSystem : MonoBehaviour, IWorldSystem
    {
        /// <summary>Starts every Console line of the ring.</summary>
        public const string LogPrefix = "[RING] ";
        private const string HudKey = "proving ring", QuietKey = "proving ring", LeadKey = "ring.try";
        /// <summary>The mark every echo of the ring carries.</summary>
        internal const string FoeTag = "proving ring";
        private const int DebugOrder = 62, FirstBit = 1, CalledBit = 2;
        private const float PollEvery = 0.5f, KeeperNear = 130f, KeeperFar = 210f;

        /// <summary>The live ring system, or null before the boot step.</summary>
        public static RingSystem Instance { get; private set; }

        // ---- readouts of the last bout, for the test bot
        /// <summary>True when the last bout was won.</summary>
        public static bool LastWon { get; private set; }
        /// <summary>Fight seconds, answers given, damage taken and opponents beaten in the last bout.</summary>
        public static float LastSeconds { get; private set; }
        public static int LastAnswers { get; private set; }
        public static float LastDamage { get; private set; }
        public static int LastFallen { get; private set; }
        /// <summary>How the last bout ended ("Won", "Lost", "Left", "Skipped", "Broken", or "" when there was none).</summary>
        public static string LastEnd { get; private set; }
        /// <summary>Bouts finished since the game started.</summary>
        public static int Bouts { get; private set; }
        /// <summary>True while a bout runs.</summary>
        public static bool BoutRunning { get { return Instance != null && Instance._fighting; } }
        /// <summary>Opponents on the floor right now.</summary>
        public static int FoesAlive { get { return Instance != null ? Instance.Alive() : 0; } }

        private readonly RingSetup _setup = new RingSetup();
        private readonly Dictionary<string, float> _bestFree = new Dictionary<string, float>();
        private readonly System.Random _rand = new System.Random(4711);
        private RingPlace _place;
        private RingPanel _panel;
        private NpcController _keeper;
        private Interactable _prompt;
        private Transform _root;
        private MenuPage _debugPage;
        private float _poll, _logged = -999f, _readyFor;
        private int _troubles;

        /// <summary>What he chose at the panel (kept while the game runs).</summary>
        public RingSetup Setup { get { return _setup; } }
        /// <summary>The place, or null while it does not stand.</summary>
        public RingPlace Place { get { return _place; } }
        /// <summary>The screen of the ring.</summary>
        public RingPanel Panel { get { return _panel; } }

        /// <summary>Clears the statics of the ring's classes. Call it from GameExtras.ResetStatics.</summary>
        public static void ResetStatics()
        {
            Instance = null;
            LastWon = false;
            LastSeconds = LastDamage = 0f;
            LastAnswers = LastFallen = Bouts = 0;
            LastEnd = "";
            RingPlace.ResetStatics();
        }

        /// <summary>Boot step (GameExtras.Boot, after the home base). Uses only the registries; everything else waits for the first Update.</summary>
        public void Init()
        {
            Instance = this;
            LastEnd = LastEnd ?? "";
            WorldSystems.Register(this);
            HudOverlays.Register(HudKey, DrawHud);
            _debugPage = new MenuPage { Title = "Proving Ring", Order = DebugOrder, Draw = DrawDebug };
            DebugPages.Register(_debugPage);
            _panel = gameObject.AddComponent<RingPanel>();
            _panel.Ring = this;
            _root = new GameObject("Proving Ring / people").transform;
            _root.SetParent(transform, false);
            BattleHooks.Answered += OnAnswered;
            BattleHooks.SetOff += OnSetOff;
            BattleHooks.PetTagged += OnPetTagged;
            BattleHooks.BondForm += OnBondForm;
            BattleHooks.Swapped += OnSwapped;
            MoveBook.Add("ring.place", "Home base", "Proving Ring", "E", "Y", "In front of Veyra Lofts. Practice the ten hand moves, choose who steps out, try any style, power and pet, and run the trials. Nothing there can harm you.");
        }

        private void OnDestroy()
        {
            try { Drop(); } catch (Exception e) { Log.Exception(LogPrefix + "Closing", e); }
            BattleHooks.Answered -= OnAnswered;
            BattleHooks.SetOff -= OnSetOff;
            BattleHooks.PetTagged -= OnPetTagged;
            BattleHooks.BondForm -= OnBondForm;
            BattleHooks.Swapped -= OnSwapped;
            HudOverlays.Unregister(HudKey);
            if (_debugPage != null) DebugPages.Pages.Remove(_debugPage);
            WorldSystems.All.Remove(this);
            if (Instance == this) Instance = null;
        }

        // ================================================================== saves (the ring keeps its marks in the battle block)

        private static BattleSave Save { get { return Gauntlets.Save; } }

        /// <summary>True once the guided first bout was finished.</summary>
        public static bool FirstDone { get { return (Save.Ring & FirstBit) != 0; } }

        /// <summary>A new game or the title screen: the bout and the loan are dropped, the session code has reset the rest.</summary>
        public void ResetAll()
        {
            Drop();
            ClearPeople();
            _setup.Seeded = false;
            _bestFree.Clear();
            _readyFor = 0f;
        }

        /// <summary>A save written during a bout gets his own powers, quick buttons, facets and mastery, never the lent ones.</summary>
        public void Capture(SaveData d)
        {
            WriteOwn(d);
        }

        /// <summary>A load in the middle of a bout: everything of the bout goes, and the loaded save is the truth.</summary>
        public void Restore(SaveData d)
        {
            Drop();
            ClearPeople();
            _setup.Seeded = false;
            _readyFor = 0f;
        }

        // ================================================================== the frame

        private void Update()
        {
            if (Game.State == GameState.Title || Game.State == GameState.Loading)
            {
                if (_fighting || _loan) Drop(true);
                return;
            }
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
                if (_fighting) TickBout(dt);
                TickRivalLeaving(dt);
                TickAfter();
            }
            catch (Exception e)
            {
                // A bug in the ring must never trap him in a bout or leave lent things behind.
                if (Time.unscaledTime - _logged > 10f)
                {
                    _logged = Time.unscaledTime;
                    Log.Exception(LogPrefix + "Ring frame", e);
                }
                if (_fighting && ++_troubles > 20)
                {
                    _troubles = 0;
                    Finish(RingEnd.Broken, "The ring breaks the bout off. Nothing is lost.");
                }
            }
        }

        /// <summary>Twice a second: does home stand, is the place built, is the keeper at his post, is it time for his call.</summary>
        private void Poll()
        {
            Vector3 core;
            bool home = HomeStands(out core);
            if (home && _place == null)
            {
                _place = RingPlace.Instance ?? RingPlace.Build();
                if (_place != null)
                {
                    _place.SetMood(RingMood.Ready, WarFamily.Glass);
                    Log.Info(LogPrefix + "The Proving Ring stands at " + _place.Centre.ToString("0.0") + ".");
                }
            }
            if (_place == null) return;
            if (!home && !_fighting)
            {
                // Home is not his (any more, or not yet): the keeper waits elsewhere.
                ClearPeople();
                return;
            }
            float far = MathUtil.FlatDistance(Game.PlayerPosition, _place.KeeperSpot);
            if (_keeper == null && far < KeeperNear) MakeKeeper();
            else if (_keeper != null && far > KeeperFar && !_fighting) ClearPeople();
            if (_keeper != null) HoldKeeper();
            if (_prompt == null) MakePrompt();
            _readyFor += PollEvery;
            if (_readyFor > 8f && !FirstDone && (Save.Ring & CalledBit) == 0 && !Busy(false) && PastPrologue) Call();
            // The way marker goes when he stands before the keeper.
            if (FirstDone && Game.Gps != null && Game.Gps.LeadKey == LeadKey && far < 6f) Game.Gps.ClearLead();
            PollRival();
        }

        /// <summary>True when Hearthspire stands in this world and is his (in Free Roam it is his from the start).</summary>
        private static bool HomeStands(out Vector3 core)
        {
            core = Vector3.zero;
            if (Game.Strongholds == null || !Game.Strongholds.CrystalWarHomeCore(out core)) return false;
            if (Game.Root != null && Game.Root.FreeRoam) return true;
            return HearthSystem.Instance != null && HearthSystem.Instance.Mine;
        }

        private static bool PastPrologue
        {
            get { return (Game.Root != null && Game.Root.FreeRoam) || (Game.Missions != null && Game.Missions.StoryProgress >= 1); }
        }

        /// <summary>The keeper's short call, once: a line and the way marker to the ring.</summary>
        private void Call()
        {
            Save.Ring |= CalledBit;
            if (Game.Hud != null) Game.Hud.SubtitleAfter(RingRules.KeeperName, RingRules.KeeperCall, 8f);
            if (Game.Audio != null) Game.Audio.Play2D(SfxId.CrystalChime, 0.5f, 0.9f);
            ShowTheWay(false);
            MoveBook.Teach("ring.place");
        }

        /// <summary>Sets the way marker of the map to the ring. False when the ring does not stand or the map is not ready.</summary>
        public bool ShowTheWay(bool tell)
        {
            if (_place == null || Game.Gps == null) return false;
            Game.Gps.SetLead(_place.KeeperSpot, "Proving Ring", LeadKey);
            if (tell && Game.Hud != null) Game.Hud.Notify("Marked: the Proving Ring, in front of Veyra Lofts.", 5f);
            return true;
        }

        /// <summary>Where the ring is, for the NEXT page. False while it does not stand.</summary>
        public bool Where(out Vector3 at)
        {
            at = _place != null ? _place.KeeperSpot : Vector3.zero;
            return _place != null;
        }

        // ================================================================== the keeper and his prompt

        private void MakeKeeper()
        {
            System.Random r = new System.Random(77031);
            Appearance look = Appearance.Elder(r);
            look.Female = false;
            look.Beard = true;
            look.Hair = 4;
            look.HairStyle = HairStyle.Short;
            look.Headwear = Headwear.None;
            look.Glasses = false;
            look.Height = 1f;
            look.Bulk = 1.12f;
            look.SuitStyle = 2;
            look.Glow = 6;
            Vector3 at = PedManager.Ground(_place.KeeperSpot + Vector3.up * 0.5f);
            NpcController n = NpcController.Spawn(at + Vector3.up * 0.05f, _place.KeeperYaw, NpcRole.Clerk, look, -1);
            if (n == null) return;
            // Owned at once, so a failure below can never leave a stray person behind.
            _keeper = n;
            n.transform.SetParent(_root, true);
            n.Persistent = true;
            n.Pacifist = true;
            n.IgnoreThreats = true;
            n.DropsLoot = false;
            n.CashDrop = 0;
            n.NeverHarmed = true;
            n.MissionTag = "ring keeper";
            n.DisplayName = RingRules.KeeperName;
            if (n.Health != null) n.Health.Invulnerable = true;
            n.GuardAt(at);
            try { GlassArm(n); }
            catch (Exception e) { Log.Exception(LogPrefix + "The keeper's arm", e); }
        }

        /// <summary>His left arm is grown glass: pale shards along the forearm and over the hand.</summary>
        private static void GlassArm(NpcController n)
        {
            if (n.Rig == null || n.Rig.ForearmL == null) return;
            Color c = CrystalUi.Family(WarFamily.Glass);
            Material glass = Mats.Unlit("Ring keeper glass", new Color(c.r * 1.5f, c.g * 1.5f, c.b * 1.6f, 1f));
            Transform arm = n.Rig.ForearmL;
            for (int i = 0; i < 6; i++)
            {
                GameObject shard = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Collider col = shard.GetComponent<Collider>();
                if (col != null) Destroy(col);
                shard.name = "Glass shard";
                shard.transform.SetParent(i < 4 ? arm : (n.Rig.HandL != null ? n.Rig.HandL : arm), false);
                float along = i < 4 ? 0.04f + 0.07f * i : 0.02f + 0.05f * (i - 4);
                shard.transform.localPosition = new Vector3((i % 2 == 0 ? 0.03f : -0.03f), -along, (i % 3 - 1) * 0.025f);
                shard.transform.localRotation = Quaternion.Euler(18f + 31f * i, 47f * i, 12f + 23f * i);
                shard.transform.localScale = new Vector3(0.035f, 0.16f - 0.012f * i, 0.035f);
                MeshRenderer mr = shard.GetComponent<MeshRenderer>();
                if (mr != null)
                {
                    mr.sharedMaterial = glass;
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
        }

        /// <summary>He stays at his post, whatever pushed him.</summary>
        private void HoldKeeper()
        {
            if (_keeper.IsDead)
            {
                ClearPeople();
                return;
            }
            if (MathUtil.FlatDistance(_keeper.transform.position, _place.KeeperSpot) > 4f) _keeper.MoveTo(_place.KeeperSpot, false, null);
        }

        private void MakePrompt()
        {
            _prompt = Interactable.Create("Proving Ring / keeper", _place.KeeperSpot + Vector3.up * 0.4f, 2.8f, "Proving Ring", Use, _root);
            _prompt.HeightTolerance = 2.5f;
            _prompt.Priority = 1;
            _prompt.Condition = delegate { return !_fighting && _panel != null && !_panel.IsOpen && _place != null; };
            _prompt.DynamicPrompt = delegate { return FirstDone ? "Proving Ring" : "Proving Ring: your first bout"; };
        }

        /// <summary>The use prompt at the keeper: the first time the first bout begins at once, afterwards the panel opens.</summary>
        private void Use()
        {
            if (_fighting) return;
            if (!FirstDone)
            {
                string why;
                if (Begin(RingMode.First, null, out why))
                {
                    if (Game.Hud != null) Game.Hud.Subtitle(RingRules.KeeperName, RingRules.KeeperFirst, 7f);
                    return;
                }
                Note(why, 4f);
                return;
            }
            OpenPanel();
        }

        /// <summary>Opens the panel of the ring. False when a menu or something else owns the screen.</summary>
        public bool OpenPanel()
        {
            if (_fighting || _panel == null) return false;
            SeedSetup();
            if (_panel.Open(RingPanel.Page.Choose)) return true;
            Note("Not now.", 2f);
            return false;
        }

        private void ClearPeople()
        {
            if (_keeper != null) Destroy(_keeper.gameObject);
            _keeper = null;
            if (_prompt != null) Destroy(_prompt.gameObject);
            _prompt = null;
        }

        /// <summary>The first time the panel opens it shows what he wears and has on his quick buttons.</summary>
        private void SeedSetup()
        {
            if (_setup.Seeded) return;
            _setup.Seeded = true;
            _setup.Main = (int)Gauntlets.Main;
            _setup.Off = (int)Gauntlets.Off;
            int[] quick = Save.Quick;
            for (int i = 0; i < 4 && quick != null && i < quick.Length; i++) if (quick[i] >= 0) _setup.Quick[i] = quick[i];
            _setup.Fix(BondSystem.LoanNames.Length);
        }

        // ================================================================== small helpers

        /// <summary>Why no bout can begin now, or null. With strict the place and the player are checked too.</summary>
        private string Problem()
        {
            if (_place == null) return "The Proving Ring does not stand yet.";
            PlayerController p = Game.Player;
            if (p == null || p.IsDead) return "Not now.";
            if (p.InVehicle) return "Step down first.";
            if (Busy(true)) return "The ring rests while something greater is going on.";
            return null;
        }

        /// <summary>True while something more important runs: a mission, a siege, a Shatter Night, a boss, the wardens, the Veil.</summary>
        private static bool Busy(bool strict)
        {
            if (CrystalWarSystem.StoryMission || QaTools.Busy) return true;
            if (Game.Missions != null && Game.Missions.Active != null) return true;
            if (HearthSystem.HoldsWarClock) return true;
            if (Game.Creatures != null && Game.Creatures.ActiveBoss != null) return true;
            if (Game.Inner != null && Game.Inner.IsInner) return true;
            if (strict && Game.Wanted != null && Game.Wanted.Stars > 0) return true;
            return false;
        }

        private static bool PadInUse { get { return Pad.Connected && Pad.LastUsed; } }

        private static void Note(string text, float seconds)
        {
            if (Game.Hud != null && !string.IsNullOrEmpty(text)) Game.Hud.Notify(text, seconds);
        }
    }
}
