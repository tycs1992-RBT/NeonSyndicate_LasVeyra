using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Who of a keep's garrison has fallen during its current siege, so a siege that pauses and resumes brings back only
    /// the survivors (and no second captain). The war system keeps one per keep and forgets it when the ward returns, the
    /// choice is made or the war is replaced; a fresh siege starts a fresh record.
    /// </summary>
    public sealed class GarrisonRecord
    {
        /// <summary>Crew posts (indexes into the garrison table, in order) whose fighter fell.</summary>
        public readonly HashSet<int> Fallen = new HashSet<int>();
        public bool CaptainFallen;
    }

    /// <summary>
    /// The fighters at one keep while the player fights there: the syndicate's own crew (the game's NpcController with
    /// its squad roles, cover tactics and armour plates, in the syndicate's colours), one champion captain with the
    /// keep's catalog name, the wall turrets (TacticalTurret, rebuilt on their towers after they fold away), and the
    /// siege waves. The gear score and city tier scale every one of them the way they scale every fighter in the game
    /// (GearScore.ScaleNewEnemies); the keep's level adds its own share. Every body, living or fallen, is removed when
    /// the garrison is cleared (the player left, the siege ended, the war was reset).
    /// </summary>
    public sealed class KeepGarrison
    {
        public const string TagPrefix = "crystal war cw1 / ";
        /// <summary>A fallen body lies this long, then goes.</summary>
        public const float CorpseSeconds = 30f;
        /// <summary>A mount builds its next turret this long after the last one folded away, or after one was broken.</summary>
        public const float TurretFoldPause = 4f;
        public const float TurretBrokenPause = 25f;
        /// <summary>One wave body in this many drops its loot (the others drop nothing), so the siphon cannot be farmed.</summary>
        public const int WaveDropEvery = 4;
        public const int WaveCash = 15;

        public readonly KeepView View;
        public readonly string Tag;
        private readonly KeepDefinition _def;
        private readonly GameObject _root;
        private readonly List<NpcController> _people = new List<NpcController>();
        private readonly List<CharacterBase> _beasts = new List<CharacterBase>();
        private readonly HashSet<int> _beastsCounted = new HashSet<int>();
        private readonly List<EnemyRole> _roles = new List<EnemyRole>();
        private readonly Dictionary<NpcController, int> _slots = new Dictionary<NpcController, int>();
        private readonly GarrisonRecord _record;
        private readonly System.Random _rand;
        private NpcController _captain;
        private Blip _captainBlip;
        private TacticalTurret[] _turrets = new TacticalTurret[0];
        private float[] _turretWait = new float[0];
        private bool[] _turretBroken = new bool[0];
        private int _waveSerial;
        private bool _turretsOn = true;

        /// <summary>Fighters that fell since the last ReadKills (the pacing director's "nearby kills").</summary>
        private int _freshKills;

        public int Kills { get; private set; }
        public int Spawned { get; private set; }
        public int WaveSpawned { get; private set; }
        public NpcController Captain { get { return _captain; } }

        /// <summary>A garrison for a keep. record (may be null: a counterattack has no crew) remembers who fell this siege.</summary>
        public KeepGarrison(KeepView view, Transform parent, int seed, GarrisonRecord record)
        {
            View = view;
            _record = record;
            _def = view.Definition;
            Tag = TagPrefix + _def.id;
            _rand = new System.Random(seed);
            _root = new GameObject("Crystal War CW1 / garrison of " + _def.title);
            _root.transform.SetParent(parent, false);
            if (_def.garrison != null)
                foreach (GarrisonEntry g in _def.garrison)
                {
                    EnemyRole r;
                    if (g == null || !TryRole(g.role, out r)) continue;
                    for (int i = 0; i < g.count; i++) _roles.Add(r);
                }
            if (_roles.Count == 0) _roles.Add(EnemyRole.Rifleman);
        }

        public static bool TryRole(string name, out EnemyRole role)
        {
            switch (name)
            {
                case "Rifleman": role = EnemyRole.Rifleman; return true;
                case "Rusher": role = EnemyRole.Rusher; return true;
                case "Heavy": role = EnemyRole.Heavy; return true;
                case "Marksman": role = EnemyRole.Marksman; return true;
                case "Engineer": role = EnemyRole.Engineer; return true;
                default: role = EnemyRole.None; return false;
            }
        }

        // ================================================================== counts

        /// <summary>Living fighters of this keep (the crew, the captain and the waves), counted like the creature body budget.</summary>
        public float AliveBodies
        {
            get
            {
                float n = 0f;
                foreach (NpcController p in _people) if (p != null && !p.IsDead) n += 1f;
                foreach (CharacterBase b in _beasts)
                {
                    if (b == null || b.IsDead) continue;
                    Creature c = b as Creature;
                    n += c != null ? CreatureEcology.BodyCost(c.Species) : 1f;
                }
                return n;
            }
        }

        public int AlivePeople
        {
            get { int n = 0; foreach (NpcController p in _people) if (p != null && !p.IsDead) n++; return n; }
        }

        /// <summary>Kills since the last call (for the pacing director).</summary>
        public int ReadKills()
        {
            int k = _freshKills;
            _freshKills = 0;
            return k;
        }

        /// <summary>The body cap of the current quality level (the creature director's ambient limit).</summary>
        public static float BodyCap()
        {
            int groups;
            float bodies;
            CreatureEcology.Caps(Settings.Graphics, out groups, out bodies);
            return bodies;
        }

        // ================================================================== the garrison

        /// <summary>The crew at their posts in the court, the captain before the dome and the turrets on the towers; all fight at once.</summary>
        public void Raise()
        {
            float cap = BodyCap();
            int posts = View.Plan.Posts.Count;
            int fallen = 0;
            for (int i = 0; i < _roles.Count && i < posts; i++)
            {
                // A fighter who fell earlier in this siege stays fallen when it resumes.
                if (_record != null && _record.Fallen.Contains(i)) { fallen++; continue; }
                if (AliveBodies + 1f > cap - 1f) break;
                Vector3 at = View.World(View.Plan.Posts[i]);
                NpcController n = Fighter(_roles[i], at, false, true);
                if (n == null) continue;
                _slots[n] = i;
                n.GuardAt(n.transform.position);
            }
            if (_record == null || !_record.CaptainFallen) RaiseCaptain();
            _turrets = new TacticalTurret[View.Plan.TurretMounts.Count];
            _turretWait = new float[_turrets.Length];
            _turretBroken = new bool[_turrets.Length];
            for (int i = 0; i < _turrets.Length; i++) _turretWait[i] = 0.4f * i;
            if (Game.Player != null) foreach (NpcController p in _people) if (p != null && !p.IsDead) p.Attack(Game.Player);
            Log.Info(CrystalWarSystem.LogPrefix + _def.title + ": garrison raised, " + AlivePeople + " fighters (captain " + _def.captain +
                     (_record != null && _record.CaptainFallen ? " already fell" : "") + ", " + fallen + " fell earlier this siege), " + _turrets.Length + " wall turrets.");
        }

        private void RaiseCaptain()
        {
            Vector3 at = View.World(View.Plan.Captain);
            NpcController c = Fighter(EnemyRole.Heavy, at, false, true);
            if (c == null) return;
            GRand r = new GRand(_rand.Next(1, int.MaxValue));
            int affixes = ChampionRules.RollAffixes(r, Settings.Difficulty == DifficultyLevel.Veteran);
            c.MakeChampion(_def.captain, affixes);
            // The loot armory drives every champion's affixes and name plate each frame; it forgets this one when it falls or goes.
            if (Game.Loot != null && !Game.Loot.Champions.Contains(c)) Game.Loot.Champions.Add(c);
            _captainBlip = Blip.Add(BlipKind.Enemy, c.transform, Vector3.zero, GearSystem.RarityColor(Rarity.Epic), "C", _def.captain, false);
            _captain = c;
        }

        /// <summary>One of the syndicate's fighters, in its colours, with a squad role, plates and the keep's level.</summary>
        private NpcController Fighter(EnemyRole role, Vector3 at, bool wave, bool drops)
        {
            FactionDef f = FactionDb.Get(_def.faction);
            GangDef g = f != null ? Gangs.Get(f.GangId) : null;
            Appearance look = g != null ? Gangs.Look(g, _rand) : Appearance.Random(_rand);
            Vector3 p = PedManager.Ground(at + Vector3.up * 0.5f);
            float yaw = MathUtil.YawOf(MathUtil.Flat(View.GateWorld - p));
            NpcController n = NpcController.Spawn(p + Vector3.up * 0.05f, yaw, NpcRole.Enemy, look, -1);
            if (n == null) return null;
            // Owned at once, so a failure in the setup below can never leave a stray hostile behind.
            _people.Add(n);
            Spawned++;
            n.transform.SetParent(_root.transform, true);
            n.Persistent = true;
            n.MissionTag = Tag;
            n.DisplayName = (g != null ? g.Name : "Syndicate") + (wave ? " reinforcement" : " guard");
            n.DropsLoot = drops || !wave;
            n.CashDrop = wave ? WaveCash : 40;
            float level = OnslaughtRules.LevelFactor(_def.level);
            n.EquipArmor(new ArmorLoadout { Pool = 20f + 15f * _def.level, Chest = true, Helmet = _def.level >= 2 || role == EnemyRole.Heavy, Shoulders = role == EnemyRole.Heavy, Crystal = LookPower.CrewFamily(_def.faction) });
            n.ForceRole(role, true);
            n.Health.MaxHealth *= level;
            n.Health.Health = n.Health.MaxHealth;
            n.OnKilled = OnPersonKilled;
            return n;
        }

        private void OnPersonKilled(NpcController n)
        {
            Kills++;
            _freshKills++;
            int slot;
            if (_record != null && n != null && _slots.TryGetValue(n, out slot)) _record.Fallen.Add(slot);
            if (n != null && n == _captain)
            {
                if (_record != null) _record.CaptainFallen = true;
                if (_captainBlip != null)
                {
                    Blip.Remove(_captainBlip);
                    _captainBlip = null;
                }
            }
        }

        // ================================================================== waves

        /// <summary>
        /// Spawns one wave body at a door of the court (or, outside the walls, for a counterattack): a syndicate
        /// reinforcement with a role from the garrison table, or the keep's wave creature. Only one body in
        /// WaveDropEvery drops loot. Returns false when nothing could be spawned.
        /// </summary>
        public bool SpawnWaveBody(bool outside)
        {
            if (AliveBodies + 1f > BodyCap()) return false;
            _waveSerial++;
            bool drops = _waveSerial % WaveDropEvery == 0;
            Vector3 at = WavePoint(outside);
            bool beast = !string.IsNullOrEmpty(_def.waveCreature) && Game.Creatures != null && _rand.NextDouble() < 0.4;
            if (beast)
            {
                CreatureSpawnOptions o = new CreatureSpawnOptions
                {
                    Tag = Tag, Hostile = true, Persistent = true, NoRewards = !drops,
                    HealthScale = OnslaughtRules.LevelFactor(_def.level), Seed = _rand.Next(1, int.MaxValue)
                };
                CharacterBase c = Game.Creatures.Spawn(_def.waveCreature, PedManager.Ground(at + Vector3.up * 0.5f), MathUtil.YawOf(MathUtil.Flat(View.Center - at)), o);
                if (c != null)
                {
                    _beasts.Add(c);
                    Spawned++;
                    WaveSpawned++;
                    return true;
                }
            }
            NpcController n = Fighter(_roles[_rand.Next(_roles.Count)], at, true, drops);
            if (n == null) return false;
            if (Game.Player != null) n.Attack(Game.Player);
            WaveSpawned++;
            return true;
        }

        /// <summary>A door of the court for siege waves; for a counterattack a point outside the walls on a random side.</summary>
        private Vector3 WavePoint(bool outside)
        {
            Vector2 jitter = new Vector2((float)_rand.NextDouble() - 0.5f, (float)_rand.NextDouble() - 0.5f) * 2.2f;
            if (!outside)
            {
                Vector3 door = View.Plan.Doors[_rand.Next(View.Plan.Doors.Count)];
                return View.World(door + new Vector3(jitter.x, 0f, jitter.y));
            }
            float a = (float)_rand.NextDouble() * Mathf.PI * 2f;
            float r = KeepGeometry.Half + 12f;
            return OutsideGround(View.World(new Vector3(Mathf.Sin(a) * r + jitter.x, KeepGeometry.FloorTop, Mathf.Cos(a) * r + jitter.y)));
        }

        /// <summary>The ground outside the walls, where the land may rise or fall a few metres from the court.</summary>
        private static Vector3 OutsideGround(Vector3 p)
        {
            RaycastHit hit;
            if (Physics.Raycast(p + Vector3.up * 8f, Vector3.down, out hit, 24f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return hit.point;
            return p;
        }

        // ================================================================== every frame

        /// <summary>Turrets on their towers, fallen bodies cleared after a while, creature kills counted once.</summary>
        public void Tick(float dt, bool turretsOn)
        {
            _turretsOn = turretsOn;
            for (int i = _people.Count - 1; i >= 0; i--)
            {
                NpcController n = _people[i];
                if (n == null) { _people.RemoveAt(i); continue; }
                if (n.IsDead && n.DeathTime > 0f && Time.time - n.DeathTime > CorpseSeconds)
                {
                    n.OnKilled = null;
                    UnityEngine.Object.Destroy(n.gameObject);
                    _people.RemoveAt(i);
                }
            }
            for (int i = _beasts.Count - 1; i >= 0; i--)
            {
                CharacterBase b = _beasts[i];
                if (b == null) { _beasts.RemoveAt(i); continue; }
                if (b.IsDead && _beastsCounted.Add(b.GetInstanceID()))
                {
                    Kills++;
                    _freshKills++;
                }
            }
            for (int i = 0; i < _turrets.Length; i++)
            {
                TacticalTurret t = _turrets[i];
                if (t != null)
                {
                    if (!t.IsAlive && !_turretBroken[i])
                    {
                        // Broken by the player: its mount waits the longer pause once the wreck is gone.
                        _turretBroken[i] = true;
                        _turretWait[i] = TurretBrokenPause;
                    }
                    if (!_turretsOn) { UnityEngine.Object.Destroy(t.gameObject); _turrets[i] = null; }
                    continue;
                }
                if (!_turretsOn) continue;
                _turretWait[i] -= dt;
                if (_turretWait[i] > 0f) continue;
                Vector3 mount = View.World(View.Plan.TurretMounts[i]);
                Vector3 outward = MathUtil.Flat(mount - View.Center);
                _turrets[i] = TacticalTurret.Deploy(mount, MathUtil.YawOf(outward.sqrMagnitude > 0.01f ? outward : Vector3.forward), null);
                if (_turrets[i] != null) _turrets[i].transform.SetParent(_root.transform, true);
                // The next turret folds away after its battery; the fold pause applies unless it gets broken first.
                _turretWait[i] = TurretFoldPause;
                _turretBroken[i] = false;
            }
        }

        /// <summary>Removes every body, living or fallen, the turrets and the captain's marker.</summary>
        public void Clear()
        {
            foreach (NpcController n in _people)
            {
                if (n == null) continue;
                n.OnKilled = null;
                UnityEngine.Object.Destroy(n.gameObject);
            }
            _people.Clear();
            if (Game.Creatures != null)
            {
                try { Game.Creatures.DespawnTag(Tag); }
                catch (Exception e) { Log.Exception(CrystalWarSystem.LogPrefix + "Despawn wave creatures", e); }
            }
            foreach (CharacterBase b in _beasts) if (b != null) UnityEngine.Object.Destroy(b.gameObject);
            _beasts.Clear();
            _beastsCounted.Clear();
            for (int i = 0; i < _turrets.Length; i++) if (_turrets[i] != null) UnityEngine.Object.Destroy(_turrets[i].gameObject);
            _turrets = new TacticalTurret[0];
            // Turrets the crew's Engineers dropped belong to the cover system; they go with the crew (only enemy turrets exist).
            try
            {
                Collider[] near = Physics.OverlapSphere(View.Center, KeepGeometry.Half + 30f, 1 << Layers.Debris, QueryTriggerInteraction.Collide);
                foreach (Collider c in near)
                {
                    TacticalTurret t = c != null ? c.GetComponentInParent<TacticalTurret>() : null;
                    if (t != null) UnityEngine.Object.Destroy(t.gameObject);
                }
            }
            catch (Exception e) { Log.Exception(CrystalWarSystem.LogPrefix + "Clear engineer turrets", e); }
            _slots.Clear();
            if (_captainBlip != null) { Blip.Remove(_captainBlip); _captainBlip = null; }
            _captain = null;
            if (_root != null) UnityEngine.Object.Destroy(_root);
        }
    }
}
