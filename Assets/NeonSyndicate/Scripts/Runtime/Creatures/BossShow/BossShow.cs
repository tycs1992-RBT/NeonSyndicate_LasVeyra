using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Makes every boss fight an event the player understands: an entrance, a bar with phases and weak family, a safe pause
    /// and a new attack at every phase, a last blow in slow motion with crystals and a reward card, and a hint after two lost
    /// fights. It watches the fights that exist already (creature bosses, the Underheart, the night boss at home, keep
    /// captains) and never owns their rewards or their story. Whatever way a fight ends, Close() gives everything back:
    /// marks, camera, controls, health flags. Rules: BossShowRules, list: BossCatalog, attacks: BossPatterns.
    /// </summary>
    [DefaultExecutionOrder(-60)]
    public sealed partial class BossShow : MonoBehaviour, IWorldSystem
    {
        private const string LogPrefix = "BOSS SHOW ";
        /// <summary>Metres at which a keep captain notices the player inside the walls.</summary>
        private const float CaptainSight = 26f;
        /// <summary>Metres from a captain or night boss beyond which the fight counts as left.</summary>
        private const float LeaveDistance = 80f;

        /// <summary>The running system, or null.</summary>
        public static BossShow Instance { get; private set; }

        /// <summary>One boss fight while it lasts.</summary>
        private sealed class Fight
        {
            public BossEntry Entry;
            public string Name;
            public string Line;
            public string Weak;
            public CharacterBase Body;
            public CharacterHealth Health;
            public CreatureBoss Brain;
            public UnderBossFight Under;
            public NpcController Person;
            public Creature Beast;
            public float Age, Waited, Away;
            public bool Introduced, SceneBefore, Scaled, Over;
            public int Phase, Turn;
            public float PauseUntil, OpenUntil, NextMove, Hit, StaggeredAt = -99f;
            public bool Shield, OwnShield, Bonus, Open, Stagger, Posed;
            // The crystal attack of the six bosses that had no new one (BossShow.Crystal.cs).
            public BossCrystalMove Crystal;
            public float CrystalAt, CrystalBy;
            public bool Swing;
        }

        private Fight _fight;
        private float _clock;
        private float _safeUntil = -1f;
        private float _sightAt;
        private float _quietUntil;
        private bool _owedControls;
        private bool _forceBegin;
        private BossShards _shards;
        private readonly BossExtraMoves _moves = new BossExtraMoves();
        private readonly HashSet<int> _scaled = new HashSet<int>();
        private readonly HashSet<int> _introduced = new HashSet<int>();

        /// <summary>Forgets the running system (Enter Play Mode without a domain reload).</summary>
        public static void ResetStatics()
        {
            Instance = null;
            BossShowSounds.ResetStatics();
        }

        /// <summary>Called once by GameExtras.Boot.</summary>
        public void Init()
        {
            Instance = this;
            WorldSystems.Register(this);
            PlayerDamageHooks.Register("boss_show", 5, KeepSafe);
            BossShowSounds.Init(transform);
            GameObject go = new GameObject("Boss shards");
            go.transform.SetParent(transform, false);
            _shards = go.AddComponent<BossShards>();
            DebugPages.Register(new MenuPage { Title = "Boss show", Order = 66, Draw = DrawPage });
            MoveBook.Add("boss.open", "Fighting", "When a boss is open", "Hit with all you have", "Hit with all you have",
                "The bar turns gold when a boss is staggered or open. It takes more damage then. When the bar is pale, nothing hurts it: dodge and wait.");
        }

        private void OnDestroy()
        {
            Close("the show ends");
            PlayerDamageHooks.Unregister("boss_show");
            if (Instance == this) Instance = null;
        }

        // ================================================================== what others ask

        /// <summary>True when the show introduces and ends the fight with this boss itself (the old banners then stay quiet).</summary>
        public static bool Takes(string bossId)
        {
            return Instance != null && Instance.isActiveAndEnabled && !QaTools.Busy && !LookShots.Busy && BossCatalog.Find(bossId) != null;
        }

        /// <summary>True for the boss being fought, tonight's boss and a keep's captain: never frozen, thrown or held, damage only.</summary>
        public static bool IsBoss(CharacterBase c)
        {
            BossShow b = Instance;
            if (b == null || c == null) return false;
            if (b._fight != null && b._fight.Body == c) return true;
            HearthSystem home = HearthSystem.Instance;
            if (home != null && home.ShowNightBoss == c) return true;
            KeepGarrison g = CrystalWarSystem.Instance != null ? CrystalWarSystem.Instance.Garrison : null;
            return g != null && g.Captain == c;
        }

        /// <summary>The share of a hit that wears down the balance of a character: all of it, nothing for a boss that has just reeled.</summary>
        public static float PoiseShare(CharacterBase c)
        {
            Fight f = Instance != null ? Instance._fight : null;
            return f == null || f.Body != c ? 1f : BossShowRules.PoiseShare(Time.time, f.StaggeredAt);
        }

        /// <summary>One line on what the show does now, for the debug page.</summary>
        public string Summary
        {
            get
            {
                Fight f = _fight;
                if (f == null) return "No boss fight. Met " + _met.Count + " of " + BossCatalog.All.Length + ".";
                return f.Name + ": phase " + (f.Phase + 1) + " of 3, health " + Mathf.RoundToInt(f.Health.Health) + " of " + Mathf.RoundToInt(f.Health.MaxHealth)
                    + (f.Shield ? ", safe pause" : f.Open ? ", open" : "") + (_moves.Busy ? ", attack with " + _moves.Left + " strikes left" : "") + (_crystal.Busy ? ", " + _crystal.Move.Name : "")
                    + ", lost " + BossShowRules.Losses(_lossIds, _lossCounts, f.Entry.Id) + " times.";
            }
        }

        // ================================================================== frame

        private void Update()
        {
            bool paused = GameTime.Paused;
            float real = paused ? 0f : Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            _clock += real;
            if (Game.State == GameState.Title || Game.State == GameState.Loading)
            {
                if (_fight != null || Running || _blow != null || _card != null || _owedControls) DropAll("title");
                return;
            }
            if (paused) return;
            try
            {
                GiveBackControls();
                TickWanted();
                TickSafe();
                TickCards(real);
                TickEntrance(real);
                TickBlow(real);
                if (_fight == null && _clock >= _quietUntil) Look();
                if (_fight != null) TickFight();
            }
            catch (Exception e)
            {
                // One broken fight must not stop the game: the show steps aside for a while.
                Log.Exception("Boss show", e);
                DropAll("error");
                _quietUntil = _clock + 8f;
            }
        }

        private void LateUpdate()
        {
            MoveDrops();
            // The pose of a cast: written after the fights have thought and before the bodies are posed.
            Fight f = _fight;
            if (f == null || f.Person == null || f.Person.Anim == null) return;
            if (_crystal.Busy && !f.Person.IsDead)
            {
                f.Posed = true;
                f.Swing = true;
                _crystal.Pose(f.Person.Anim);
                return;
            }
            DropSwing(f);
            bool roaring = Running && _age > RoarAt && _age < RoarAt + 1.4f;
            bool cast = (_moves.Busy || f.Shield || roaring) && !f.Stagger && !f.Person.IsDead;
            if (!cast && !f.Posed) return;
            f.Posed = cast;
            f.Person.Anim.Telegraph = cast ? 0.85f : 0f;
            f.Person.Anim.CrystalCast04G = cast ? 0.8f : 0f;
            if (cast) f.Person.Anim.CrystalStyle04G = f.Entry.Look == WarFamily.Storm ? CrystalBehavior.PrismThread : CrystalBehavior.Sunderheart;
        }

        /// <summary>Looks for a boss fight that has begun.</summary>
        private void Look()
        {
            PlayerController p = Game.Player;
            if (p == null || p.IsDead || Game.State == GameState.Wasted || Game.State == GameState.Busted) return;
            CreatureBoss brain = Game.Creatures != null ? Game.Creatures.ActiveBossBrain : null;
            if (brain != null && brain.Npc != null && brain.Species != null && !brain.Npc.IsDead)
            {
                Begin(BossCatalog.Find(brain.Species.Id), brain.Npc, brain, null);
                return;
            }
            UnderBossFight under = Game.UnderBosses != null ? Game.UnderBosses.ActiveFight : null;
            if (under != null && (under.State == UnderBossFight.FightState.Intro || under.State == UnderBossFight.FightState.Fighting))
            {
                Begin(BossCatalog.Find(under.Profile.Id), under.LockProxy, null, under);
                return;
            }
            // Attacks of the world wait while a story mission runs.
            if (CrystalWarSystem.StoryMission) return;
            HearthSystem home = HearthSystem.Instance;
            CharacterBase night = home != null ? home.ShowNightBoss : null;
            if (night != null)
            {
                Begin(BossCatalog.Find(home.ShowNightId), night, null, null);
                return;
            }
            LookForCaptain(p);
        }

        private void LookForCaptain(PlayerController p)
        {
            KeepGarrison g = CrystalWarSystem.Instance != null ? CrystalWarSystem.Instance.Garrison : null;
            NpcController c = g != null ? g.Captain : null;
            if (c == null || c.IsDead || c.Health == null || !c.gameObject.activeInHierarchy) return;
            bool hurt = c.Health.Health < c.Health.MaxHealth - 0.5f;
            if (!hurt && !_forceBegin)
            {
                if (_clock < _sightAt) return;
                _sightAt = _clock + 0.25f;
                if (!g.View.InsideWalls(p.transform.position) || (c.transform.position - p.transform.position).sqrMagnitude > CaptainSight * CaptainSight) return;
                if (Physics.Linecast(p.ChestPosition, c.ChestPosition, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return;
            }
            if (MathUtil.FlatDistance(c.transform.position, p.transform.position) > LeaveDistance * 0.8f) return;
            _forceBegin = false;
            KeepDefinition d = g.View.Definition;
            Begin(BossCatalog.Find(d.id), c, null, null);
        }

        private void Begin(BossEntry e, CharacterBase body, CreatureBoss brain, UnderBossFight under)
        {
            if (e == null || body == null || body.Health == null || !body.Health.IsAlive) return;
            Fight f = new Fight
            {
                Entry = e,
                // A quest may give a creature boss a name of its own.
                Name = brain == null || string.IsNullOrEmpty(body.DisplayName) ? e.Title : body.DisplayName,
                Line = e.Line,
                Weak = BossCatalog.WeakText(e),
                Body = body,
                Health = body.Health,
                Brain = brain,
                Under = under,
                Person = body as NpcController,
                Beast = body as Creature,
                Hit = e.Hit * BossShowRules.DamageFactor(GearScore.PlayerLevel, 1f),
                Crystal = brain != null || under != null ? BossCrystalRules.Of(e.Id) : null
            };
            int key = body.GetInstanceID();
            f.Scaled = _scaled.Contains(key);
            f.Introduced = _introduced.Contains(key);
            f.Phase = PhaseNow(f);
            f.NextMove = Time.time + 4f;
            f.CrystalAt = Time.time + BossCrystalRules.First;
            f.Health.Damaged += OnHurt;
            f.Health.Died += OnDied;
            _fight = f;
            _shards.Warm(e.Look);
            TakeSnapshot();
            // It does not strike before the player has seen it.
            if (!f.Introduced) Hold(f, 0.8f);
            Log.Info(LogPrefix + "fight with " + e.Id + " begins, met before: " + _met.Contains(e.Id) + ", lost " + BossShowRules.Losses(_lossIds, _lossCounts, e.Id) + " times.");
        }

        private void TickFight()
        {
            Fight f = _fight;
            PlayerController p = Game.Player;
            if (p == null || p.IsDead || Game.State == GameState.Wasted)
            {
                if (p != null)
                {
                    int lost = BossShowRules.AddLoss(_lossIds, _lossCounts, f.Entry.Id);
                    Log.Info(LogPrefix + f.Entry.Id + " has won " + lost + " times.");
                    // The same body may wait for the next try: it is named again then, with the hint.
                    if (f.Body != null) _introduced.Remove(f.Body.GetInstanceID());
                }
                Close("the player fell");
                return;
            }
            if (f.Body == null || f.Health == null || Game.State == GameState.Busted)
            {
                Close("it is gone");
                return;
            }
            if (!f.Health.IsAlive)
            {
                Close("it is dead");
                return;
            }
            if (Ended(f))
            {
                Close("the fight was broken off");
                return;
            }
            float dt = Time.deltaTime;
            f.Age += dt;
            if (f.Entry.Kind == BossKind.Keep || f.Entry.Kind == BossKind.Night)
            {
                f.Away = MathUtil.FlatDistance(f.Body.transform.position, p.transform.position) > LeaveDistance ? f.Away + dt : 0f;
                if (f.Away > 4f)
                {
                    Close("the player left");
                    _quietUntil = _clock + 1f;
                    return;
                }
            }
            if (!f.Introduced) Introduce(f, dt);
            if (!f.Scaled && f.Age > 0.75f) Scale(f);
            if (f.Health.Health < f.Health.MaxHealth * 0.15f) RefreshSnapshot();
            TickPhases(f, dt);
        }

        private static bool Ended(Fight f)
        {
            if (f.Brain != null) return Game.Creatures == null || Game.Creatures.ActiveBossBrain != f.Brain;
            if (f.Under != null) return !f.Under.Running;
            if (f.Entry.Kind == BossKind.Night) return HearthSystem.Instance == null || HearthSystem.Instance.ShowNightBoss != f.Body;
            return false;
        }

        /// <summary>Ends the watch over a fight and gives everything back. Safe to call at any time.</summary>
        private void Close(string why)
        {
            Fight f = _fight;
            _fight = null;
            EndEntrance(false);
            _moves.Clear();
            _crystal.Stop();
            if (f == null) return;
            DropSwing(f);
            if (f.Health != null)
            {
                f.Health.Damaged -= OnHurt;
                f.Health.Died -= OnDied;
                if (f.Shield && f.OwnShield) f.Health.Invulnerable = false;
                SetBonus(f, false);
            }
            f.Shield = false;
            if (f.Posed && f.Person != null && f.Person.Anim != null)
            {
                f.Person.Anim.Telegraph = 0f;
                f.Person.Anim.CrystalCast04G = 0f;
            }
            Log.Info(LogPrefix + "fight with " + f.Entry.Id + " ends after " + Mathf.RoundToInt(f.Age) + " s: " + why + ".");
        }

        /// <summary>Everything stops at once: fight, entrance, last blow, falling rewards, cards.</summary>
        private void DropAll(string why)
        {
            Close(why);
            DropBlow();
            _card = null;
            _safeUntil = -1f;
            // A cutscene that began during an entrance gives the controls back itself, but as it found them: taken.
            if (_owedControls && Game.State != GameState.Cutscene)
            {
                _owedControls = false;
                if (Game.Player != null) Game.Player.ControlsEnabled = true;
            }
            if (_shards != null) _shards.HideAll();
        }

        // ================================================================== the player's safety

        private void Safe(float seconds)
        {
            _safeUntil = Mathf.Max(_safeUntil, _clock + seconds);
        }

        private bool KeepSafe(ref DamageInfo info)
        {
            return _clock >= _safeUntil;
        }

        private void TickSafe()
        {
            if (_clock < _safeUntil && Game.Player != null && Game.Player.Health != null) Game.Player.Health.Burning = 0f;
        }

        // A scene that began during an entrance has saved "no controls" and gives exactly that back when it ends.
        private void GiveBackControls()
        {
            if (!_owedControls || Game.State != GameState.Playing || SceneNow()) return;
            _owedControls = false;
            if (Game.Player != null) Game.Player.ControlsEnabled = true;
        }

        private static bool SceneNow()
        {
            return Game.State == GameState.Cutscene || (Game.Missions != null && Game.Missions.CinematicHint) || (Game.Cam != null && Game.Cam.InCinematic);
        }

        // ================================================================== where a boss stands and how large it is

        private static Vector3 FeetOf(Fight f)
        {
            if (f.Under != null) return f.Under.BodyTransform != null ? f.Under.BodyTransform.position : f.Under.ArenaCenter;
            return f.Body.transform.position;
        }

        private static float TallOf(Fight f)
        {
            float tall = f.Under != null ? f.Under.HeadPoint.y - FeetOf(f).y + 0.6f : f.Body.BodyHeight;
            return Mathf.Clamp(tall, 1.7f, 9f);
        }

        private static float WideOf(Fight f)
        {
            return Mathf.Clamp(f.Under != null ? TallOf(f) * 0.35f : f.Body.BodyRadius, 0.4f, 3.5f);
        }

        /// <summary>The ground under a boss (a flier's shadow, a burrower's trail).</summary>
        private static Vector3 GroundOf(Fight f)
        {
            Vector3 at = FeetOf(f);
            float g;
            if (CreatureDirector.GroundAt(at, 3f, out g)) at.y = g;
            return at;
        }

        private static void Hold(Fight f, float seconds)
        {
            if (f.Brain != null) f.Brain.ShowHold(seconds);
            else if (f.Beast != null) f.Beast.ShowHold(seconds);
            else if (f.Person != null && f.Person.IsCreature)
            {
                f.Person.CreatureBusyUntil = Mathf.Max(f.Person.CreatureBusyUntil, Time.time + seconds);
                f.Person.CreatureCancelAttack();
            }
        }

        private static void Roar(Fight f, float volume)
        {
            Vector3 head = f.Under != null ? f.Under.HeadPoint : f.Body.HeadPosition;
            CreatureSpecies sp = CreatureDirector.SpeciesOf(f.Body);
            if (sp != null) CreatureAudio.Play(sp, CreatureCry.Roar, head, Mathf.Max(3f, TallOf(f)));
            float pitch = f.Person != null && !f.Person.IsCreature ? 1.35f : Mathf.Lerp(1.12f, 0.8f, TallOf(f) / 9f);
            BossShowSounds.Play(BossShowSounds.Clip.Roar, head, f.Person != null && !f.Person.IsCreature ? volume * 0.6f : volume, pitch);
        }

        // ================================================================== save

        private readonly List<string> _met = new List<string>();
        private readonly List<string> _lossIds = new List<string>();
        private readonly List<int> _lossCounts = new List<int>();

        /// <summary>A new game: no boss has been met.</summary>
        public void ResetAll()
        {
            DropAll("new game");
            _met.Clear();
            _lossIds.Clear();
            _lossCounts.Clear();
            _scaled.Clear();
            _introduced.Clear();
        }

        /// <summary>Writes the bosses met and the lost fights into the creature block of the save.</summary>
        public void Capture(SaveData d)
        {
            if (d == null) return;
            if (d.Creatures == null) d.Creatures = new CreatureSave();
            d.Creatures.BossesMet = new List<string>(_met);
            d.Creatures.BossLossIds = new List<string>(_lossIds);
            d.Creatures.BossLossCounts = new List<int>(_lossCounts);
        }

        /// <summary>Reads them back; an old save has met nobody, but a boss it has beaten counts as met.</summary>
        public void Restore(SaveData d)
        {
            ResetAll();
            CreatureSave s = d != null ? d.Creatures : null;
            if (s == null) return;
            if (s.BossesMet != null) for (int i = 0; i < s.BossesMet.Count; i++) Meet(s.BossesMet[i]);
            if (s.BossesDefeated != null) for (int i = 0; i < s.BossesDefeated.Count; i++) Meet(s.BossesDefeated[i]);
            for (int i = 0; s.BossLossIds != null && s.BossLossCounts != null && i < s.BossLossIds.Count && i < s.BossLossCounts.Count; i++)
            {
                if (string.IsNullOrEmpty(s.BossLossIds[i]) || _lossIds.Contains(s.BossLossIds[i])) continue;
                _lossIds.Add(s.BossLossIds[i]);
                _lossCounts.Add(Mathf.Clamp(s.BossLossCounts[i], 0, 99));
            }
        }

        private void Meet(string id)
        {
            if (BossCatalog.Find(id) != null && !_met.Contains(id)) _met.Add(id);
        }
    }
}
