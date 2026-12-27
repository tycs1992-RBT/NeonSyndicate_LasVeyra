using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The sky fights back: wyverns and griffins that see a flying pair hunt it, and now and then the land calls one from further
    /// away. This class says who comes, how many at once, who may strike next and when they give up; SkyHunter flies them. The three
    /// guardians of the aeries are in SkyHunters.Guards. Never in a mission, a breach, a storm, a rite or where it has to be quiet.
    /// </summary>
    [DefaultExecutionOrder(112)]
    public sealed partial class SkyHunters : MonoBehaviour
    {
        /// <summary>The tag of a flyer the land called.</summary>
        public const string GuestTag = "sky_hunter";
        private const string HudKey = "sky hunters";

        public static SkyHunters Instance { get; private set; }

        private readonly List<SkyHunter> _all = new List<SkyHunter>(4);
        private readonly List<Creature> _coming = new List<Creature>(4);
        private float _aloft, _down, _race, _lastCome = -300f, _scan, _seesFor, _strikeAt, _secondAt, _calmUntil;
        private int _called;
        private Creature _sees;

        /// <summary>Forgets the live system. Call it from GameExtras.ResetStatics.</summary>
        public static void ResetStatics() { Instance = null; }

        /// <summary>Boot step (GameExtras.Boot, after the breaches).</summary>
        public void Init()
        {
            Instance = this;
            HudOverlays.Register(HudKey, DrawHud);
        }

        /// <summary>True while somebody in the air fights him.</summary>
        public static bool Fights
        {
            get
            {
                if (Instance == null) return false;
                for (int i = 0; i < Instance._all.Count; i++) if (Instance._all[i].Phase != SkyPhase.Perch && Instance._all[i].Phase != SkyPhase.Go) return true;
                return false;
            }
        }

        /// <summary>He flies on his pet, or as one with a winged one.</summary>
        private static bool Aloft(PlayerController p) { return p.MountAir || (p.Morphed && p.TravelState == TravelMode.Flight); }

        private static int StageOf(PlayerController p)
        {
            if (p.Morphed) return PetStageRules.Master;
            return p.Mounted ? p.MountStage : Game.Bonds != null && Game.Bonds.Active != null ? BondSystem.StageOf(Game.Bonds.Active) : PetStageRules.Senior;
        }

        private void Update()
        {
            PlayerController p = Game.Player;
            float dt = Time.deltaTime;
            if (p == null || dt <= 0f || Game.State != GameState.Playing) return;
            bool aloft = Aloft(p);
            _aloft = aloft ? _aloft + dt : 0f;
            _down = aloft ? 0f : _down + dt;
            bool races = p.MountAir && p.MountSpeed > PetRideRules.Fly(p.MountKind, p.MountStage, true) * 0.72f;
            _race = races ? _race + dt : Mathf.Max(0f, _race - dt * 2f);
            Arrivals(p);
            for (int i = _all.Count - 1; i >= 0; i--) Follow(_all[i], i, p, dt);
            TickGuards(p, dt);
            if (!aloft || _guardOn) return;
            _scan -= dt;
            if (_scan > 0f) return;
            _scan = 0.4f;
            Look(p);
        }

        private void Follow(SkyHunter h, int i, PlayerController p, float dt)
        {
            if (h.Body == null)
            {
                _all.RemoveAt(i);
                return;
            }
            if (h.Guardian) return;
            if (h.Body.IsDead)
            {
                _all.RemoveAt(i);
                Over();
                if (Game.Bonds != null) Game.Bonds.SkyWon(0.3f, h.Body);
                return;
            }
            if (h.Phase == SkyPhase.Go)
            {
                if ((h.Body.transform.position - p.transform.position).sqrMagnitude < 130f * 130f && h.Since < SkyFightRules.GoSeconds) return;
                _all.RemoveAt(i);
                Over();
                h.Body.Persistent = false;
                if (h.Guest) h.Body.Despawn(false);
                else h.Body.SkyLeave(true);
                return;
            }
            CombatDirector.MarkCombat();
            if (_down > SkyFightRules.LandedWait && !p.IsDead)
            {
                // He stays on the ground: it comes down and fights him there with its own head.
                _all.RemoveAt(i);
                Over();
                h.Body.Persistent = false;
                h.Body.SkyLeave(false);
                h.Body.Provoke(p);
                return;
            }
            if (p.IsDead || _race > SkyFightRules.RaceAway || h.QuietFor > SkyFightRules.LeaveAfter || MathUtil.FlatDistance(h.Home, p.transform.position) > SkyFightRules.LeaveAt)
                h.Leave();
        }

        /// <summary>One is out of the fight. After the last one the sky is calm for a while.</summary>
        private void Over()
        {
            _lastCome = Time.time;
            for (int i = 0; i < _all.Count; i++) if (!_all[i].Guardian) return;
            _called = 0;
            _calmUntil = Time.time + SkyFightRules.HuntRest;
        }

        // ------------------------------------------------------------------ who comes

        /// <summary>True where nobody may come now.</summary>
        private static bool Quiet(PlayerController p)
        {
            BondSystem b = Game.Bonds;
            return CrystalWarSystem.StoryMission || (Game.Missions != null && Game.Missions.Active != null) || HordeSystem.InBreach || p.IsDead || b == null || b.RiteOn || b.GiftOn || b.UnleashOn ||
                   LocalQuiet.Blocks(p.transform.position) || PlaceStorm.At(p.transform.position) != null;
        }

        private void Look(PlayerController p)
        {
            int now = _coming.Count;
            for (int i = 0; i < _all.Count; i++) if (!_all[i].Guardian) now++;
            if (_called >= SkyFightRules.AtOnce((int)Settings.Difficulty) || Quiet(p) || GuardedSky(p))
            {
                _sees = null;
                return;
            }
            if (now > 0 ? Time.time < _secondAt : _aloft < SkyFightRules.FirstSeconds || Time.time < _calmUntil) return;
            Creature near = null;
            float best = SkyFightRules.Notice * SkyFightRules.Notice;
            for (int i = 0; i < Creature.All.Count; i++)
            {
                Creature c = Creature.All[i];
                if (c == null || c.SkyBrain != null || !c.SkyWinged || KindOf(c) < 0 || !string.IsNullOrEmpty(c.Tag) || c.Options == null || c.Options.NoRewards || c.Options.PracticeTarget || c.Options.CalmUntilProvoked) continue;
                float d = (c.transform.position - p.transform.position).sqrMagnitude;
                if (d >= best) continue;
                best = d;
                near = c;
            }
            if (near != null)
            {
                _seesFor = near == _sees ? _seesFor + 0.4f : 0f;
                _sees = near;
                if (_seesFor < SkyFightRules.NoticeSeconds) return;
                _sees = null;
                Take(near, p, false);
                return;
            }
            _sees = null;
            if (now > 0 || (_aloft > SkyFightRules.ChallengeAfter && Time.time - _lastCome > SkyFightRules.ChallengeRest)) Call(p);
        }

        private static int KindOf(Creature c)
        {
            string id = c.Species != null ? c.Species.Id : "";
            return id == "violet_wyvern" ? 0 : id == "sun_griffin" || id == "rime_griffin" ? 1 : -1;
        }

        private static WarFamily FamilyOf(string id) { return id == "violet_wyvern" ? WarFamily.Void : id == "sun_griffin" ? WarFamily.Ember : WarFamily.Glass; }

        /// <summary>Which flyer the land under him has. The city sends one only in Free Roam and late.</summary>
        private string FlyerOf(Vector3 at)
        {
            if (Game.Creatures == null) return "";
            HabitatContext c = Game.Creatures.Habitat(at);
            if (c.Inner) return "violet_wyvern";
            if (c.City) return Game.Root != null && Game.Root.FreeRoam && _aloft > 50f ? "violet_wyvern" : "";
            if (c.Frost) return "rime_griffin";
            return c.IsNight || Random.value < 0.3f ? "violet_wyvern" : "sun_griffin";
        }

        /// <summary>The land calls a flyer: it comes in from ahead of him. False when there is no place for it.</summary>
        internal bool Call(PlayerController p, string id = "")
        {
            if (id.Length == 0) id = FlyerOf(p.transform.position);
            if (id.Length == 0 || Game.Creatures == null) return false;
            Vector3 v = MathUtil.Flat(p.Velocity), ahead = v.magnitude > 4f ? v.normalized : Game.Cam != null ? Game.Cam.FlatForward : p.transform.forward;
            for (int k = 0; k < 7; k++)
            {
                Vector3 at = p.transform.position + Quaternion.Euler(0f, Random.Range(-50f, 50f), 0f) * ahead * 82f + Vector3.up * (8f + 6f * k);
                if (Physics.CheckSphere(at, 6f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                Creature c = Game.Creatures.Spawn(id, at, MathUtil.YawOf(-ahead), new CreatureSpawnOptions { Tag = GuestTag, Hostile = true, Persistent = true }) as Creature;
                if (c == null) return false;
                _coming.Add(c);
                _called++;
                _lastCome = Time.time;
                _secondAt = Time.time + SkyFightRules.SecondAfter;
                return true;
            }
            return false;
        }

        private void Arrivals(PlayerController p)
        {
            for (int i = _coming.Count - 1; i >= 0; i--)
            {
                Creature c = _coming[i];
                if (c != null && !c.IsDead && !c.Ready) continue;
                _coming.RemoveAt(i);
                if (c == null || c.IsDead) continue;
                _called--;
                Take(c, p, true);
            }
        }

        private void Take(Creature c, PlayerController p, bool guest)
        {
            SkyHunter h = new SkyHunter(c, KindOf(c), FamilyOf(c.Species.Id)) { Guest = guest, Home = p.transform.position };
            if (!c.SkyTake(h))
            {
                if (guest) c.Despawn(false);
                return;
            }
            c.SkyAnger(p);
            c.Persistent = true;
            float share = Mathf.Clamp01(c.Health.Health / Mathf.Max(1f, c.Health.MaxHealth));
            c.Health.MaxHealth = SkyFightRules.Health(c.Species.Health, StageOf(p));
            c.Health.Health = c.Health.MaxHealth * share;
            _all.Add(h);
            _called++;
            _secondAt = Time.time + SkyFightRules.SecondAfter;
            _strikeAt = Mathf.Max(_strikeAt, Time.time + 1.2f);
            c.SkyAct(CreatureAction.Roar, 1f, 0.25f, 0.6f);
            CreatureAudio.Play(c.Species, CreatureCry.Roar, p.transform.position + (c.transform.position - p.transform.position).normalized * 14f, c.Size);
            MoveBook.Teach("sky.fight");
            if (Game.Bonds != null && _all.Count == 1) Game.Bonds.Say("A " + c.Species.Name + " hunts you in the air.", 4f, true);
            Log.Info("Sky: " + c.Species.Id + " hunts the pair" + (guest ? " (called by the land)" : "") + ", health " + Mathf.RoundToInt(c.Health.MaxHealth) + ".");
        }

        // ------------------------------------------------------------------ the fight

        /// <summary>One at a time: may this one strike now?</summary>
        internal static bool MayStrike(SkyHunter h, PlayerController p)
        {
            SkyHunters s = Instance;
            if (s == null || Time.time < s._strikeAt || p.IsDead || Game.State != GameState.Playing) return false;
            BondSystem b = Game.Bonds;
            if (b != null && (b.UnleashOn || b.RiteOn)) return false;
            return h.Guardian ? s._guardOn : Aloft(p) || s._down < 1.5f;
        }

        /// <summary>A sign lights up: nobody else strikes until it is over, and he locks on if he has nobody.</summary>
        internal static void Warned(SkyHunter h)
        {
            SkyHunters s = Instance;
            PlayerController p = Game.Player;
            if (s == null || p == null) return;
            s._strikeAt = Time.time + SkyFightRules.Sign(h.Move, h.Late) + 0.9f;
            if (p.MountAir && p.Combat != null && p.Combat.LockTarget == null) p.Combat.SkyLock(h.Body);
        }

        /// <summary>For tests and pictures: calls a flyer now, whatever the land.</summary>
        public bool CallNow(string id) { return Game.Player != null && Call(Game.Player, id); }

        /// <summary>For tests: nobody is left in the air.</summary>
        public void Clear()
        {
            for (int i = _all.Count - 1; i >= 0; i--) if (_all[i].Body != null && !_all[i].Guardian) _all[i].Body.Despawn(false);
            _all.RemoveAll(h => !h.Guardian);
            for (int i = 0; i < _coming.Count; i++) if (_coming[i] != null) _coming[i].Despawn(false);
            _coming.Clear();
            _called = 0;
        }

        /// <summary>Who hunts him and what they do, for tests.</summary>
        public string State
        {
            get
            {
                string s = "aloft " + _aloft.ToString("0") + " coming " + _coming.Count;
                for (int i = 0; i < _all.Count; i++) s += _all[i].Phase == SkyPhase.Perch ? " (" + _all[i].Body.DisplayName + " keeps the nest)" : " | " + _all[i].State;
                return s;
            }
        }
    }
}
