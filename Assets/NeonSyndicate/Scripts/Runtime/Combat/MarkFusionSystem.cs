using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>One fusion that is running: who it is about, how old it is and what it did so far. Pooled.</summary>
    public sealed class MarkFusionCast
    {
        /// <summary>Which fusion.</summary>
        public MarkFusionKind Kind;
        /// <summary>The family of the mark and the family of the gun (or the pet) that set it off.</summary>
        public WarFamily Mark, Gun;
        /// <summary>The enemy that carried the mark. It may be dead or gone by now.</summary>
        public CharacterBase Target;
        /// <summary>A boss or great beast: damage only.</summary>
        public bool Boss;
        /// <summary>Set off by the pet, not by Malik's gun.</summary>
        public bool Pet;
        /// <summary>The chest of the marked enemy when it began, and the ground below it.</summary>
        public Vector3 At, Feet;
        /// <summary>The flat direction of the shot.</summary>
        public Vector3 Axis;
        /// <summary>The burst hit all shares count from.</summary>
        public float Hit;
        /// <summary>Seconds since it began, and how long it lives.</summary>
        public float Age, Life;
        /// <summary>The other enemies it is about, and the last place each was seen.</summary>
        public readonly List<CharacterBase> Others = new List<CharacterBase>(8);
        /// <summary>The last known chest position of each of the others.</summary>
        public readonly Vector3[] Spots = new Vector3[8];
        /// <summary>How many of the others it has reached so far.</summary>
        public int Reached;
        /// <summary>The step it is in; what it means depends on the fusion. PhaseAge counts from the last step.</summary>
        public int Phase;
        /// <summary>Seconds since the current step began.</summary>
        public float PhaseAge;
        /// <summary>Two free lengths: the rail's reach back and forward, or the prison's lift.</summary>
        public float Near, Far;
        /// <summary>Where the prison (or the vortex) is now.</summary>
        public Vector3 Centre;
        /// <summary>A person really held in the air by the prison.</summary>
        public NpcController Held;
        /// <summary>All damage it did (the small tag beside the enemy shows it).</summary>
        public float Total;
        /// <summary>Its picture (null when the new look is off).</summary>
        public MarkFusionShape Look;
        /// <summary>Counts pull steps.</summary>
        public float Tick;
        /// <summary>The next hit of the player or his pet arrived (prison).</summary>
        public bool Struck;
        /// <summary>The listener on the prisoner's health, made once per pooled object.</summary>
        public readonly Action<DamageInfo> OnStruck;

        /// <summary>A pooled cast; its listener is made once.</summary>
        public MarkFusionCast()
        {
            OnStruck = info =>
            {
                // Anything he does breaks it: a gauntlet, the off hand, a power, a gun, the pet. Not the fusions' own hits and not the small ticks of fire.
                if (Phase != 1 || Age <= MarkFusionSystem.PrisonDeaf || MarkFusionSystem.Striking) return;
                if (!info.FromPlayer && info.Origin != DamageOrigin.Companion) return;
                bool shot = info.Type == DamageType.Bullet && info.WeaponId >= 0;
                bool power = (info.Type == DamageType.Power || info.Type == DamageType.Explosion) && !LookGunRules.StatusTick(true, info.Amount, info.WeaponId, false);
                if (shot || power || info.Type == DamageType.Melee) Struck = true;
            };
        }

        /// <summary>Forgets everything before it is used again.</summary>
        public void Clear()
        {
            Kind = MarkFusionKind.None;
            Target = null;
            Held = null;
            Look = null;
            Boss = Pet = Struck = false;
            Hit = Age = Life = PhaseAge = Near = Far = Total = Tick = 0f;
            Reached = Phase = 0;
            Others.Clear();
        }
    }

    /// <summary>
    /// The six Fusions and Overtone at runtime. ResonanceSystem.OnBurst asks here first: when the gun's element is of
    /// another crystal family than the mark, the burst becomes a Fusion; the same family makes an Overtone. The pets use
    /// the same door (Fire). All damage goes through the ordinary damage path as fire, power or blast without a weapon id,
    /// so a fusion can never set off another burst. At most four are alive, one per enemy, and everything is pooled.
    /// Bosses only take damage. Children, protected people, allies and the pet are never touched.
    /// </summary>
    public sealed partial class MarkFusionSystem : MonoBehaviour
    {
        /// <summary>A prison ignores the rest of the same salvo for this long, so it can be seen before it breaks.</summary>
        public const float PrisonDeaf = 0.55f;

        private static MarkFusionSystem _instance;
        private static int _frozenCount;

        private readonly List<MarkFusionCast> _live = new List<MarkFusionCast>(MarkFusionRules.MaxLive);
        private readonly List<MarkFusionCast> _spare = new List<MarkFusionCast>(MarkFusionRules.MaxLive);
        private readonly List<CharacterBase> _work = new List<CharacterBase>(32);
        private readonly CharacterBase[] _frozen = new CharacterBase[16];
        private readonly float[] _frozenUntil = new float[16], _statueUntil = new float[16];
        private readonly bool[] _statue = new bool[16];
        private static Vector3 _sortFrom;
        private static readonly Comparison<CharacterBase> Nearest = (a, b) => (a.ChestPosition - _sortFrom).sqrMagnitude.CompareTo((b.ChestPosition - _sortFrom).sqrMagnitude);
        private readonly int[] _fired = new int[8];

        /// <summary>The running system, or null before the boot reached it.</summary>
        public static MarkFusionSystem Instance { get { return _instance; } }

        /// <summary>How many fusions are alive right now.</summary>
        public int LiveCount { get { return _live.Count; } }

        /// <summary>How often a fusion fired this session.</summary>
        public int FiredCount(MarkFusionKind kind) { return _fired[(int)kind]; }

        /// <summary>Starts clean when Play mode begins without a domain reload.</summary>
        public static void ResetStatics()
        {
            _instance = null;
            _frozenCount = 0;
            Striking = false;
            OffHand = null;
            _sortFrom = Vector3.zero;
            DebugSpeed = 1f;
            MarkFusionLook.ResetStatics();
            MarkFusionSounds.ResetStatics();
            MarkFusionPage.ResetStatics();
        }

        /// <summary>Boot step: the pool, the HUD, the pages and the move cards. Looks and sounds are made later, one per frame.</summary>
        public void Init()
        {
            _instance = this;
            // A new world builds its own looks and sounds; those of the last one went away with it.
            MarkFusionLook.ResetStatics();
            MarkFusionSounds.ResetStatics();
            for (int i = 0; i < MarkFusionRules.MaxLive; i++) _spare.Add(new MarkFusionCast());
            InitHud();
        }

        private void OnDestroy()
        {
            for (int i = _live.Count - 1; i >= 0; i--) Release(_live[i]);
            for (int i = 0; i < _frozen.Length; i++) Thaw(i);
            if (_instance == this) _instance = null;
        }

        // ------------------------------------------------------------------ the two doors in

        /// <summary>
        /// A gun burst on a marked enemy. Returns the fusion that took over (None: the plain burst goes on as before;
        /// Overtone: the plain burst goes on too, a quarter bigger).
        /// </summary>
        public static MarkFusionKind OnBurst(CharacterBase target, DamageInfo info, ResonanceState mark, float burstHit)
        {
            WarFamily m, g;
            if (_instance == null || !MarkFusionRules.FamilyOf(mark, out m) || !MarkFusionRules.FamilyOf(info.Element, out g)) return MarkFusionKind.None;
            try { return _instance.Begin(target, m, g, burstHit, info.Direction, false); }
            catch (Exception e)
            {
                Log.Exception("Fusion " + MarkFusionRules.Of(m, g), e);
                return MarkFusionKind.None;
            }
        }

        /// <summary>
        /// Fires a fusion without a gun (the pets' Link Strike): mark is the mark on the target, other the family that meets
        /// it, baseDamage what a burst hit would have done. The mark is used up. False when nothing could fire.
        /// </summary>
        public static bool Fire(CharacterBase target, ResonanceState mark, WarFamily other, float baseDamage, GameObject source)
        {
            WarFamily m;
            if (_instance == null || target == null || !MarkFusionRules.FamilyOf(mark, out m)) return false;
            try
            {
                Vector3 from = source != null ? source.transform.position : Game.PlayerPosition;
                bool pet = source != null && !Game.IsPlayer(source);
                MarkFusionKind kind = _instance.Begin(target, m, other, baseDamage, target.transform.position - from, pet);
                if (kind == MarkFusionKind.None) return false;
                ResonanceSystem.ClearMark(target);
                if (kind == MarkFusionKind.Overtone) ResonanceSystem.BurstAt(target, mark, Mathf.Clamp(baseDamage, MarkFusionRules.MinBase, MarkFusionRules.MaxBase), MarkFusionRules.OvertoneBonus, PlayerObject);
                return true;
            }
            catch (Exception e)
            {
                Log.Exception("Fusion from " + (source != null ? source.name : "nobody"), e);
                return false;
            }
        }

        /// <summary>CharacterHealth asks for every hit of the player: frozen enemies take more from critical hits.</summary>
        public static float HitFactor(CharacterBase target, DamageInfo info)
        {
            if (_frozenCount == 0 || _instance == null || info.Type != DamageType.Bullet && info.Type != DamageType.Melee) return 1f;
            return MarkFusionRules.FrozenFactor(IsFrozen(target), info.Crit, info.Headshot);
        }

        /// <summary>True while an enemy is brittle from a Flash Freeze.</summary>
        public static bool IsFrozen(CharacterBase c)
        {
            if (_frozenCount == 0 || _instance == null || c == null) return false;
            for (int i = 0; i < _instance._frozen.Length; i++) if (_instance._frozen[i] == c && Time.time < _instance._frozenUntil[i]) return true;
            return false;
        }

        // ------------------------------------------------------------------ begin and end

        private MarkFusionKind Begin(CharacterBase target, WarFamily mark, WarFamily gun, float hit, Vector3 shot, bool pet)
        {
            MarkFusionKind kind = MarkFusionRules.Of(mark, gun);
            if (kind == MarkFusionKind.None || target == null || Protected(target) || Game.Player == null) return MarkFusionKind.None;
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                MarkFusionCast o = _live[i];
                if (o.Target != target) continue;
                // One at a time per enemy. A frost that only lingers makes room for the next one.
                if (o.Kind != MarkFusionKind.FlashFreeze || o.Age < 1f) return MarkFusionKind.None;
                Release(o);
            }
            while (_live.Count >= MarkFusionRules.MaxLive)
            {
                // The one that is closest to its end makes room.
                int over = 0;
                for (int i = 1; i < _live.Count; i++) if (_live[i].Age * _live[over].Life > _live[over].Age * _live[i].Life) over = i;
                Release(_live[over]);
            }

            MarkFusionCast c = _spare.Count > 0 ? _spare[_spare.Count - 1] : new MarkFusionCast();
            if (_spare.Count > 0) _spare.RemoveAt(_spare.Count - 1);
            c.Clear();
            c.Kind = kind;
            c.Mark = mark;
            c.Gun = gun;
            c.Target = target;
            c.Pet = pet;
            c.Boss = ResonanceSystem.IsBossLike(target);
            c.Hit = hit;
            c.At = target.ChestPosition;
            c.Feet = Under(c.At);
            c.Centre = c.At;
            Vector3 axis = MathUtil.Flat(shot);
            if (axis.sqrMagnitude < 0.01f) axis = MathUtil.Flat(c.At - Game.PlayerPosition);
            c.Axis = axis.sqrMagnitude < 0.01f ? Vector3.forward : axis.normalized;
            _live.Add(c);
            _fired[(int)kind]++;
            Open(c);
            try { c.Look = MarkFusionLook.Rent(c, transform); }
            catch (Exception e) { Log.Exception("Fusion look " + kind, e); }
            if (c.Look == null) PlainFx(c);
            Announce(c);
            return kind;
        }

        /// <summary>Ends a fusion now: lets go of everyone it holds and puts its picture back.</summary>
        private void Release(MarkFusionCast c)
        {
            if (!_live.Remove(c)) return;
            Disown(c);
            try
            {
                LetGo(c, Vector3.zero);
                if (c.Target != null && c.Target.Health != null) c.Target.Health.Damaged -= c.OnStruck;
                if (c.Look != null) MarkFusionLook.Return(c.Look);
            }
            catch (Exception e) { Log.Exception("Fusion " + c.Kind + " end", e); }
            c.Clear();
            if (_spare.Count < MarkFusionRules.MaxLive) _spare.Add(c);
        }

        private void Update()
        {
            float now = Time.time, dt = Time.deltaTime * DebugSpeed;
            if (_frozenCount > 0) UpdateFrozen(now);
            for (int i = _live.Count - 1; i >= 0 && dt > 0f; i--)
            {
                // A kill can set off another one in the middle of this loop (a pet's Link Strike), which may end an old one.
                if (i >= _live.Count) continue;
                MarkFusionCast c = _live[i];
                c.Age += dt;
                c.PhaseAge += dt;
                try
                {
                    Step(c, dt);
                    Count(c);
                    if (c.Look != null) c.Look.Pose(c);
                }
                catch (Exception e)
                {
                    Log.Exception("Fusion " + c.Kind + " step", e);
                    c.Age = c.Life;
                }
                if (c.Age >= c.Life) Release(c);
            }
            UpdateTeaching();
            UpdateDebug();
            if (_live.Count == 0 && Game.IsPlaying) Warm();
        }

        /// <summary>Makes the looks and the sounds one per frame after the start, so the first fusion in a fight never stutters.</summary>
        private void Warm()
        {
            if (Time.timeSinceLevelLoad < 3f) return;
            if (!MarkFusionSounds.Warm(transform)) return;
            MarkFusionLook.Warm(transform);
        }

        // ------------------------------------------------------------------ who may be touched

        private static GameObject PlayerObject { get { return Game.Player != null ? Game.Player.gameObject : null; } }

        /// <summary>Children, civilians, allies, the pet, the player and everyone the story protects.</summary>
        private static bool Protected(CharacterBase c)
        {
            if (c == null || c.IsPlayer || c.NeverHarmed) return true;
            return !ResonanceSystem.IsUnderBoss(c) && WeaponController.CrystalProtected(c);
        }

        private static bool MayHurt(CharacterBase c)
        {
            return c != null && !c.IsDead && c.Health != null && c.Health.IsAlive && !Protected(c);
        }

        private static bool IsElite(CharacterBase c)
        {
            NpcController n = c as NpcController;
            if (n != null) return n.Elite || n.IsChampion;
            Creature cr = c as Creature;
            return cr != null && cr.Elite;
        }

        /// <summary>The nearest other enemies around a point that nothing solid hides, nearest first.</summary>
        private void Gather(MarkFusionCast c, Vector3 from, float reach, int most)
        {
            c.Others.Clear();
            _work.Clear();
            _work.AddRange(LootCombat.FoesAround(from, reach, PlayerObject));
            _sortFrom = from;
            _work.Sort(Nearest);
            Vector3 eye = from + Vector3.up * 0.4f;
            int cap = Mathf.Min(most, c.Spots.Length);
            for (int i = 0; i < _work.Count && c.Others.Count < cap; i++)
            {
                CharacterBase o = _work[i];
                if (o == c.Target || !MayHurt(o) || o.InVehicle) continue;
                if (Physics.Linecast(eye, o.ChestPosition, Layers.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                c.Spots[c.Others.Count] = o.ChestPosition;
                c.Others.Add(o);
            }
            _work.Clear();
        }

        private static Vector3 Under(Vector3 chest)
        {
            RaycastHit hit;
            return Physics.Raycast(chest + Vector3.up * 0.2f, Vector3.down, out hit, 7f, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? hit.point : chest - Vector3.up * 1.1f;
        }

        /// <summary>Damage to one enemy from a share of the burst hit, credited to Malik (or to his pet).</summary>
        private void Hurt(MarkFusionCast c, CharacterBase who, float share, DamageType type, Vector3 from, float force, float poise)
        {
            if (!MayHurt(who)) return;
            bool boss = ResonanceSystem.IsBossLike(who);
            // A power hit without a weapon would mark an Underheart boss again; a blast never does.
            if (type == DamageType.Power && ResonanceSystem.IsUnderBoss(who)) type = DamageType.Explosion;
            Strike(c, who, MarkFusionRules.Damage(c.Hit, share, boss) * ResonanceSystem.MarkPower, type, from, boss ? 0f : force, boss ? 0f : poise);
        }

        /// <summary>True while a fusion deals its own damage: these hits never break a prison.</summary>
        internal static bool Striking { get; private set; }

        private static void Strike(MarkFusionCast c, CharacterBase who, float amount, DamageType type, Vector3 from, float force, float poise)
        {
            Vector3 at = who.ChestPosition, way = at - from;
            DamageInfo d = DamageInfo.Make(amount, at, way.sqrMagnitude > 0.01f ? way.normalized : Vector3.up, PlayerObject, type);
            d.Force = force;
            d.Poise = poise;
            d.Element = MarkFusionRules.ElementOf(who == c.Target ? c.Mark : c.Gun);
            if (c.Pet) d.Origin = DamageOrigin.Companion;
            bool before = Striking;
            Striking = true;
            try { who.Health.TakeDamage(d); }
            finally { Striking = before; }
            c.Total += who.Health.LastApplied + who.Health.LastArmorApplied;
        }

        /// <summary>Makes an enemy reel. Never a boss.</summary>
        private static void Reel(CharacterBase who, float seconds)
        {
            if (!MayHurt(who) || ResonanceSystem.IsBossLike(who)) return;
            float s = IsElite(who) ? seconds * MarkFusionRules.EliteControl : seconds;
            NpcController n = who as NpcController;
            if (n != null)
            {
                if (!n.IsRagdolled && !n.InVehicle && !n.CarriedH8S) n.CreatureStagger(s);
                return;
            }
            Creature cr = who as Creature;
            if (cr != null) cr.Stagger(s);
        }

        /// <summary>Someone Malik holds in his hands (or a prison holds in the air) stays there.</summary>
        private static bool Carried(CharacterBase who)
        {
            NpcController n = who as NpcController;
            return n != null && n.CarriedH8S;
        }

        /// <summary>One pull step toward a point (ten a second). Never a boss, weaker on elites.</summary>
        private static void Pull(CharacterBase who, Vector3 to, float speed, float swirl, float stayDown)
        {
            if (!MayHurt(who) || who.InVehicle || ResonanceSystem.IsBossLike(who) || Carried(who)) return;
            Vector3 way = to - who.ChestPosition;
            float far = way.magnitude;
            if (far < 0.6f) return;
            float v = Mathf.Min(speed, 1.5f + far * 1.6f) * (IsElite(who) ? MarkFusionRules.EliteControl : 1f);
            Vector3 dir = way / far;
            bool down = who.IsRagdolled;
            Vector3 push = (dir + Vector3.Cross(Vector3.up, dir) * swirl) * (v * (down ? 0.6f : 1f)) + Vector3.up * (down ? 0f : 1.3f);
            who.Knockdown(push, who.ChestPosition, stayDown);
        }

        // ------------------------------------------------------------------ frozen enemies

        private void Freeze(CharacterBase who)
        {
            if (!MayHurt(who) || ResonanceSystem.IsBossLike(who)) return;
            bool elite = IsElite(who);
            int slot = -1;
            for (int i = 0; i < _frozen.Length; i++)
            {
                if (_frozen[i] == who) { slot = i; break; }
                if (_frozen[i] == null && slot < 0) slot = i;
            }
            if (slot < 0) return;
            if (_frozen[slot] != who) _frozenCount++;
            _frozen[slot] = who;
            _frozenUntil[slot] = Time.time + MarkFusionRules.ControlSeconds(MarkFusionKind.FlashFreeze, false, elite);
            float still = MarkFusionRules.StatueSeconds * (elite ? MarkFusionRules.EliteControl : 1f);
            NpcController n = who as NpcController;
            if (n != null && !n.IsCreature && !n.IsRagdolled && !n.InVehicle && !n.CarriedH8S && n.Anim != null)
            {
                // A statue: it stops thinking (that ends by itself) and its pose stands still.
                n.BeginHeldH8S(still);
                n.Anim.Frozen = true;
                _statue[slot] = true;
                _statueUntil[slot] = Time.time + still;
            }
            else Reel(who, MarkFusionRules.StatueSeconds);
        }

        private void UpdateFrozen(float now)
        {
            for (int i = 0; i < _frozen.Length; i++)
            {
                if (ReferenceEquals(_frozen[i], null)) continue;
                if (_frozen[i] == null || _frozen[i].IsDead || now >= _frozenUntil[i]) Thaw(i);
                else if (_statue[i] && now >= _statueUntil[i]) Loosen(i);
            }
        }

        private void Loosen(int i)
        {
            if (_statue[i] && _frozen[i] != null && _frozen[i].Anim != null && !_frozen[i].IsRagdolled && !_frozen[i].IsDead) _frozen[i].Anim.Frozen = false;
            _statue[i] = false;
        }

        private void Thaw(int i)
        {
            if (ReferenceEquals(_frozen[i], null)) return;
            Loosen(i);
            _frozen[i] = null;
            _frozenCount = Mathf.Max(0, _frozenCount - 1);
        }
    }
}
