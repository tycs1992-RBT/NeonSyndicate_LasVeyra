using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The five newer crystal powers (Cinderfall, Volt Dash, Null Dart, Glass Needles, Shardfall Garden) and what the
    /// Crystal skill tree does to all of them. This part holds what they share: which foes can be hurt, costs and recharge,
    /// the two fast powers and the hits of their shards. The dash is in Abilities.VoltDash.cs, the two heavy ones in
    /// Abilities.CrystalZones.cs, sound, light and unlocking in Abilities.CrystalFeel.cs. Numbers: CrystalPowerRules.
    /// </summary>
    public sealed partial class Abilities
    {
        private const int NeedleMemory = 12;

        private static int _castIndex = -1;

        private readonly List<CharacterBase> _foes = new List<CharacterBase>(32);
        private readonly HashSet<IDamageable> _struck = new HashSet<IDamageable>();
        private readonly Collider[] _around = new Collider[256];
        private readonly CharacterBase[] _needleFoe = new CharacterBase[NeedleMemory];
        private readonly int[] _needleCast = new int[NeedleMemory], _needleHits = new int[NeedleMemory];
        private CrystalRanks _ranks;
        private float _ranksAt, _wardHeatAt, _crushIn, _crushDamage;
        private PowerFx _powerFx;
        private PowerShots _powerShots;
        private int _shotCast, _needleNext;
        private int _dartsLeft, _dartsAll;
        private float _dartIn, _dartDamage;
        private CharacterBase _dartAim;

        /// <summary>Clears the running cast (called from ResetStatics).</summary>
        private static void ResetCrystalStatics()
        {
            _castIndex = -1;
            PowerFacets.ResetStatics();
        }

        /// <summary>The bonus of the Crystal tree for the family that is being cast (or for the running beam). 1 outside a cast.</summary>
        public static float CrystalBoost
        {
            get
            {
                Abilities a = Game.Abilities;
                if (a == null) return 1f;
                int i = _castIndex;
                if (i < 0)
                {
                    if (Game.Player == null || !Game.Player.BeamActive) return 1f;
                    i = ShardGazeIndex;
                }
                return CrystalPowerRules.FamilyDamage(CrystalPowerRules.FamilyOf(i), a._ranks);
            }
        }

        /// <summary>Energy a power costs now, with every skill, brew and the Crystal tree.</summary>
        public float CostOf(int index)
        {
            return index >= 0 && index < Spells.Length ? CrystalCost(index) * SkillMods.PowerCost : 0f;
        }

        /// <summary>Seconds a power recharges after a cast, with the Crystal tree.</summary>
        public float RechargeOf(int index)
        {
            return index >= 0 && index < Spells.Length ? CrystalPowerRules.Cooldown(index, Spells[index].Cooldown, _ranks) : 0f;
        }

        private float CrystalCost(int index)
        {
            return CrystalPowerRules.Cost(index, Spells[index].Cost, _ranks);
        }

        private void ReadRanks()
        {
            _ranks = Game.Skills != null ? CrystalTree.Read(Game.Skills.Book) : new CrystalRanks();
            _ranksAt = Time.unscaledTime + 0.5f;
        }

        /// <summary>The pools of shapes and shards, made when they are first needed.</summary>
        private PowerFx Visuals
        {
            get
            {
                if (_powerFx == null) _powerFx = PowerFx.Create(transform);
                if (_powerShots == null) _powerShots = PowerShots.Create(this, _powerFx);
                return _powerFx;
            }
        }

        private bool CastCrystal(int index, PlayerController p)
        {
            switch (index)
            {
                case CrystalPowerRules.Cinderfall: return Cinderfall(p);
                case CrystalPowerRules.VoltDash: return VoltDash(p);
                case CrystalPowerRules.NullDart: return NullDart(p);
                case CrystalPowerRules.GlassNeedles: return GlassNeedles(p);
                case CrystalPowerRules.ShardfallGarden: return ShardfallGarden(p);
                default: return false;
            }
        }

        /// <summary>Everything that runs on after a cast, once per frame.</summary>
        private void TickCrystalPowers(float dt)
        {
            PlayerController p = Game.Player;
            if (p == null) return;
            TickFeel(p);
            TickDash(p, dt);
            TickDarts(p, dt);
            TickZones(p, dt);
            TickOldPowers(p, dt);
            TickFacets(p, dt);
        }

        // ================================================================== who can be hurt

        /// <summary>
        /// True for anyone the crystal powers may touch: hostile people, creatures and bosses. Never Malik, the pet, friends,
        /// peaceful people or anyone who is protected.
        /// </summary>
        public static bool CanHurt(CharacterBase c)
        {
            if (c == null || c.IsDead || c.IsPlayer || c.NeverHarmed) return false;
            UBossLockProxy04E boss = c as UBossLockProxy04E;
            if (boss != null) return boss.Lockable;
            NpcController n = c as NpcController;
            if (n != null) return n.IsHostileToPlayer && !n.Pacifist && n.Role != NpcRole.Companion;
            Creature cr = c as Creature;
            return cr != null && cr.Targetable;
        }

        private static float WidthOf(CharacterBase c)
        {
            Creature cr = c as Creature;
            return cr != null ? cr.Radius : Mathf.Clamp(c.BodyRadius, 0.35f, 4f);
        }

        /// <summary>Every foe whose body reaches into a ball, in a list that is used again by the next call.</summary>
        private List<CharacterBase> FoesIn(Vector3 centre, float radius)
        {
            _foes.Clear();
            for (int i = 0; i < NpcController.All.Count; i++) AddFoe(NpcController.All[i], centre, radius);
            for (int i = 0; i < Creature.All.Count; i++) AddFoe(Creature.All[i], centre, radius);
            AddFoe(UBossLockProxy04E.Active, centre, radius);
            return _foes;
        }

        private void AddFoe(CharacterBase c, Vector3 centre, float radius)
        {
            if (!CanHurt(c) || c.Health == null) return;
            float r = radius + WidthOf(c);
            if ((c.ChestPosition - centre).sqrMagnitude <= r * r || (c.transform.position - centre).sqrMagnitude <= r * r) _foes.Add(c);
        }

        /// <summary>True when no wall stands between a point and a foe.</summary>
        private static bool Reaches(Vector3 from, CharacterBase c)
        {
            return !Physics.Linecast(from, c.ChestPosition, Layers.WorldMask, QueryTriggerInteraction.Ignore);
        }

        /// <summary>
        /// Bosses and great beasts, and also champions and the named heavies of a mission (the older code calls those elites):
        /// they take damage and marks, but are never thrown, pulled or stopped.
        /// </summary>
        private static bool Heavyweight(CharacterBase c)
        {
            if (ResonanceSystem.IsBossLike(c)) return true;
            NpcController n = c as NpcController;
            return n != null && (n.IsChampion || n.Elite && !string.IsNullOrEmpty(n.MissionTag));
        }

        /// <summary>One hit of a power. The mark is only left on foes that are still standing.</summary>
        private static void Hurt(CharacterBase c, float amount, Vector3 point, Vector3 dir, DamageType type, float force, int mark)
        {
            if (Game.Player == null || c == null || c.Health == null || c.IsDead) return;
            if (mark >= 0 && Game.Abilities != null) Game.Abilities.Landed(mark);
            DamageInfo info = DamageInfo.Make(amount, point, dir, Game.Player.gameObject, type);
            info.Force = force;
            c.Health.TakeDamage(info);
            if (mark >= 0 && !c.IsDead) ResonanceSystem.PrimeSpell(c, Spells[mark].Id);
            CombatDirector.MarkCombat();
        }

        /// <summary>Stops a normal foe for a moment, an elite only for a blink. Bosses and great beasts shrug it off.</summary>
        private static void Jolt(CharacterBase c, float seconds)
        {
            if (c == null || c.IsDead || c.InVehicle || c.IsRagdolled || Heavyweight(c)) return;
            Creature cr = c as Creature;
            if (cr != null)
            {
                cr.Stagger(seconds);
                return;
            }
            // Works for people too. A blow without damage would count as a hit with the fist (combo counter, splash).
            NpcController n = c as NpcController;
            if (n != null) n.CreatureStagger(n.Elite ? Mathf.Min(seconds, 0.35f) : seconds);
        }

        /// <summary>
        /// Hits the things around a point that are not people: pylons, turrets, targets, props and hostile cars. Whatever is
        /// already in the set is left alone, so a line of blades does not cut the same turret three times. The pet he rides uses
        /// it too and brings its family along (a brazier of Ember takes fire from its breath). Returns how many it struck.
        /// </summary>
        internal int HurtThings(Vector3 centre, float radius, float amount, HashSet<IDamageable> once, int family = -1)
        {
            PlayerController p = Game.Player;
            if (p == null) return 0;
            int struck = 0;
            int n = Physics.OverlapSphereNonAlloc(centre, radius, _around, Layers.ShootMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                Collider c = _around[i];
                _around[i] = null;
                if (c == null || c.GetComponentInParent<CharacterBase>() != null) continue;
                IDamageable d = c.GetComponentInParent<IDamageable>();
                if (d == null || d is CompanionHitReceiver || d is GadgetShieldFace || !once.Add(d)) continue;
                Vehicle v = d as Vehicle;
                if (v != null)
                {
                    if (v != p.CurrentVehicle && CanHurt(v.Driver))
                    {
                        v.ApplyDamage(amount, p.gameObject);
                        struck++;
                    }
                    continue;
                }
                Vector3 at = c.bounds.center;
                DamageInfo info = DamageInfo.Make(amount, at, at - centre, p.gameObject, DamageType.Power);
                if (family >= 0)
                {
                    info.HasFamily = true;
                    info.Family = (WarFamily)family;
                }
                d.TakeDamage(info);
                struck++;
            }
            return struck;
        }

        // ================================================================== the two fast ones

        private Vector3 ShotStart(PlayerController p)
        {
            return p.InVehicle && p.CurrentVehicle != null ? p.CurrentVehicle.transform.position + Vector3.up * (p.CurrentVehicle.Def.Height + 0.4f) : HandStart(p);
        }

        private static Vector3 ShotWay(PlayerController p, Vector3 from)
        {
            Vector3 d = p.AimPoint - from;
            if (d.sqrMagnitude < 0.25f) d = Game.Cam != null ? Game.Cam.AimRay.direction : p.transform.forward;
            return d.normalized;
        }

        /// <summary>The foe a dart turns toward: the one under the crosshair, else the one nearest to the line of fire.</summary>
        private CharacterBase PickAim(PlayerController p, Vector3 from, Vector3 dir)
        {
            if (CanHurt(p.AimTarget)) return p.AimTarget;
            CharacterBase best = null;
            float most = Mathf.Cos(CrystalPowerRules.DartFindAngle * Mathf.Deg2Rad);
            List<CharacterBase> foes = FoesIn(from, CrystalPowerRules.DartRange);
            for (int i = 0; i < foes.Count; i++)
            {
                float dot = Vector3.Dot((foes[i].ChestPosition - from).normalized, dir);
                if (dot <= most || !Reaches(from, foes[i])) continue;
                most = dot;
                best = foes[i];
            }
            return best;
        }

        private bool NullDart(PlayerController p)
        {
            PowerFx fx = Visuals;
            Vector3 from = ShotStart(p);
            _dartAim = PickAim(p, from, ShotWay(p, from));
            _dartDamage = CrystalPowerRules.DartDamage * (Power ? 1.35f : 1f) * PowerScale;
            _dartsAll = _dartsLeft = CrystalPowerRules.DartCount(_ranks);
            _dartIn = 0f;
            _shotCast++;
            fx.Orb(HandPoint(p), 0.22f, 0.3f);
            return true;
        }

        private void TickDarts(PlayerController p, float dt)
        {
            if (_dartsLeft <= 0) return;
            if (p.IsDead || p.IsRagdolled)
            {
                _dartsLeft = 0;
                _dartAim = null;
                return;
            }
            _dartIn -= dt;
            while (_dartsLeft > 0 && _dartIn <= 0f)
            {
                _dartIn += CrystalPowerRules.DartGap;
                _dartsLeft--;
                Vector3 from = ShotStart(p), way = ShotWay(p, from);
                // The shards leave a little apart and draw together on their way.
                Vector3 side = Vector3.Cross(Vector3.up, way).normalized;
                float off = _dartsAll < 2 ? 0f : ((_dartsAll - 1 - _dartsLeft) / (_dartsAll - 1f) - 0.5f) * 0.16f;
                _powerShots.Fire(CrystalPowerRules.NullDart, _shotCast, _dartsLeft == 0, from, way + side * off + Vector3.up * (0.03f * (1 - _dartsLeft % 3)), _dartDamage, CanHurt(_dartAim) ? _dartAim : null, false);
            }
            if (_dartsLeft == 0) _dartAim = null;
        }

        private bool GlassNeedles(PlayerController p)
        {
            PowerFx fx = Visuals;
            Vector3 from = ShotStart(p), way = ShotWay(p, from);
            int count = CrystalPowerRules.NeedleCount(_ranks);
            float scale = (Power ? 1.35f : 1f) * PowerScale;
            _shotCast++;
            for (int i = 0; i < count; i++)
                _powerShots.Fire(CrystalPowerRules.GlassNeedles, _shotCast, i == count - 1, from, CrystalPowerRules.Fan(way, i, count, CrystalPowerRules.NeedleFan), scale, null, _ranks.Through > 0);
            fx.Glow(WarFamily.Glass, HandPoint(p) + way * 0.3f, 0.3f, 1.1f, 0.16f);
            return true;
        }

        /// <summary>A shard reached a foe (called by PowerShots).</summary>
        public void ShotHit(PowerShot s, CharacterBase foe, Vector3 point)
        {
            bool wasAlive = !foe.IsDead;
            if (s.Cast >= 0) Landed(s.Power);
            if (s.Power == CrystalPowerRules.GlassNeedles)
            {
                // A needle carries only its scale; what it is worth depends on how far it flew.
                bool second = CountNeedle(s.Cast, foe) == CrystalPowerRules.NeedleMark;
                Hurt(foe, CrystalPowerRules.NeedleHit(s.Travelled) * s.Damage, point, s.Direction, DamageType.Power, 2f, second ? s.Power : -1);
                if (Game.Fx != null) Game.Fx.GlassBurst(point, PowerFx.LightOf(WarFamily.Glass), PowerFx.Calm ? 3 : 8);
                PowerSounds.At(PowerSounds.Clip.NeedleHit, point, 0.55f, Random.Range(0.92f, 1.12f));
                if (second) LookPower.Burst(foe.transform.position, foe.ChestPosition, ResonanceState.Glassbound, 0.55f);
                SkipOn(s, foe);
            }
            else
            {
                Hurt(foe, s.Damage, point, s.Direction, DamageType.Power, 3f, s.Last ? s.Power : -1);
                if (_ranks.EventEdge > 0) AddEnergy(CrystalPowerRules.DartRefund);
                PowerSounds.At(PowerSounds.Clip.DartHit, point, 0.65f, s.Last ? 0.82f : Random.Range(0.98f, 1.1f));
                Visuals.Orb(point, s.Last ? 0.55f : 0.26f, s.Last ? 0.32f : 0.16f);
                if (s.Last) Tug(foe);
                if (s.Cast < 0) StickSeed(foe, point, s.Damage);
            }
            if (Game.Hud != null) Game.Hud.HitMarker(wasAlive && foe.IsDead);
        }

        /// <summary>A shard ended at a wall or on a thing (called by PowerShots).</summary>
        public void ShotStruck(PowerShot s, Collider c, IDamageable thing, Vector3 point, Vector3 normal)
        {
            bool needle = s.Power == CrystalPowerRules.GlassNeedles;
            if (thing != null && Game.Player != null)
            {
                float amount = needle ? CrystalPowerRules.NeedleHit(s.Travelled) * s.Damage : s.Damage;
                Vehicle v = thing as Vehicle;
                if (v == null) thing.TakeDamage(DamageInfo.Make(amount, point, s.Direction, Game.Player.gameObject, DamageType.Power));
                else if (CanHurt(v.Driver)) v.ApplyDamage(amount, Game.Player.gameObject);
            }
            if (needle)
            {
                if (Game.Fx != null) Game.Fx.GlassBurst(point + normal * 0.05f, PowerFx.LightOf(WarFamily.Glass), PowerFx.Calm ? 2 : 5);
                if (s.Last) PowerSounds.At(PowerSounds.Clip.NeedleHit, point, 0.35f, Random.Range(1.05f, 1.25f));
                SkipOff(s, point, normal);
            }
            else
            {
                Visuals.Orb(point + normal * 0.1f, 0.24f, 0.16f);
                if (s.Last) PowerSounds.At(PowerSounds.Clip.DartHit, point, 0.35f, 1.15f);
                if (s.Cast < 0) StickSeed(null, point + normal * 0.3f, s.Damage);
            }
        }

        /// <summary>How many needles of one cast are in a foe, this one included.</summary>
        private int CountNeedle(int cast, CharacterBase foe)
        {
            for (int i = 0; i < NeedleMemory; i++)
                if (_needleFoe[i] == foe && _needleCast[i] == cast) return ++_needleHits[i];
            _needleFoe[_needleNext] = foe;
            _needleCast[_needleNext] = cast;
            _needleHits[_needleNext] = 1;
            _needleNext = (_needleNext + 1) % NeedleMemory;
            return 1;
        }

        // ================================================================== what the tree adds to older powers

        /// <summary>Static Lance with Forked Lance: the lightning jumps on to foes near the one it struck.</summary>
        private void ForkLance(CharacterBase first)
        {
            if (_ranks.ForkedLance <= 0 || first == null) return;
            float damage = (Power ? 90f : 65f) * CrystalPowerRules.ForkShare * PowerScale;
            Vector3 from = first.ChestPosition;
            CharacterBase last = first, before = null;
            for (int jump = 0; jump < _ranks.ForkedLance; jump++)
            {
                CharacterBase next = null;
                float near = float.MaxValue;
                List<CharacterBase> foes = FoesIn(from, CrystalPowerRules.ForkRadius);
                for (int i = 0; i < foes.Count; i++)
                {
                    if (foes[i] == first || foes[i] == last || foes[i] == before) continue;
                    float d = (foes[i].ChestPosition - from).sqrMagnitude;
                    if (d >= near || !Reaches(from, foes[i])) continue;
                    near = d;
                    next = foes[i];
                }
                if (next == null) return;
                Vector3 to = next.ChestPosition;
                Visuals.Bolt(from, to, 0.07f, 0.28f);
                Hurt(next, damage, to, to - from, DamageType.Power, 4f, StaticLanceIndex);
                Jolt(next, 0.8f);
                before = last;
                last = next;
                from = to;
            }
        }

        private const int StaticLanceIndex = CrystalPowerRules.StaticLance;

        private void TickOldPowers(PlayerController p, float dt)
        {
            if (_wardTimer > 0f && _ranks.HotQuartz > 0 && !p.InVehicle)
            {
                _wardHeatAt -= dt;
                if (_wardHeatAt <= 0f)
                {
                    _wardHeatAt = CrystalPowerRules.WardHeatTick;
                    float heat = CrystalPowerRules.WardHeatDamage * CrystalPowerRules.FamilyDamage(WarFamily.Ember, _ranks) * PowerScale;
                    List<CharacterBase> foes = FoesIn(p.ChestPosition, CrystalPowerRules.WardHeatRadius);
                    for (int i = foes.Count - 1; i >= 0; i--)
                    {
                        CharacterBase c = foes[i];
                        Hurt(c, heat, c.ChestPosition, c.ChestPosition - p.ChestPosition, DamageType.Fire, 0f, -1);
                        if (Game.Fx != null) Game.Fx.FirePuff(c.ChestPosition, 0.6f);
                    }
                }
            }
            if (_crushIn > 0f)
            {
                _crushIn -= dt;
                if (_crushIn > 0f) return;
                Visuals.Orb(_gravityPoint + Vector3.up, 2.2f, 0.45f);
                if (Game.Cam != null) Game.Cam.Shake(0.12f);
                PowerSounds.At(PowerSounds.Clip.DartHit, _gravityPoint, 0.9f, 0.6f);
                List<CharacterBase> foes = FoesIn(_gravityPoint, CrystalPowerRules.CrushRadius);
                for (int i = foes.Count - 1; i >= 0; i--) Hurt(foes[i], _crushDamage, foes[i].ChestPosition, _gravityPoint - foes[i].ChestPosition, DamageType.Power, 0f, -1);
            }
        }
    }
}
