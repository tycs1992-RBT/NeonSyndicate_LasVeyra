using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Chains, the soft lock and the counter hit: light hits build a chain, a heavy hit ends it in a way that depends on
    /// how many came before (MeleeComboRules), every swing goes for the enemy the stick or the camera points at and
    /// closes the gap, and a parried enemy, beast or person, is open to a counter hit.
    /// </summary>
    public sealed partial class PlayerCombat
    {
        private int _lights, _heavies;
        private float _comboUntil;
        private bool _ender;
        private float _reach;
        private Vector3 _wish;
        private CharacterBase _soft;
        private float _softAt;
        private int _streak;
        private float _streakAt = -99f;
        private Creature _counterBeast;
        private float _counterUntil;
        private float _guardPress = -9f;

        /// <summary>Hits landed in a row (the counter on the HUD), 0 when the chain of hits broke.</summary>
        public int Streak { get { return Time.time - _streakAt <= MeleeComboRules.ComboKeep ? _streak : 0; } }

        /// <summary>0..1 of the time left to keep the streak alive.</summary>
        public float StreakLeft { get { return Streak <= 0 ? 0f : Mathf.Clamp01(1f - (Time.time - _streakAt) / MeleeComboRules.ComboKeep); } }

        /// <summary>The enemy the next swing goes for when nothing is locked (null outside a fight or with a gun in hand).</summary>
        public CharacterBase SoftTarget { get { return _soft != null && !_soft.IsDead && LockTarget == null ? _soft : null; } }

        /// <summary>True while the current swing cuts through its target (used by the weapon trail).</summary>
        public bool SwingLive { get { return CurrentMove != null && _t >= _move.Windup * 0.82f && _t <= _move.Windup + _move.Active + Mathf.Min(0.1f, _move.Recovery * 0.3f); } }

        /// <summary>The parried enemy that is open to a counter hit right now, or null.</summary>
        public CharacterBase CounterTarget
        {
            get
            {
                if (RiposteReady()) return _riposteTarget;
                return CounterBeastReady() ? _counterBeast : null;
            }
        }

        private void ResetCombo()
        {
            _lights = _heavies = 0;
            _comboUntil = 0f;
            _ender = false;
            _reach = 0f;
            _soft = null;
            _streak = 0;
            _counterBeast = null;
            _guardPress = -9f;
            ResetLinks();
            ResetFinisher();
        }

        /// <summary>Called at the start of every Tick.</summary>
        private void TickCombo(WeaponDef d, bool melee, Vector3 wish)
        {
            _wish = wish;
            LinkCutsDodge(d, melee);
            if (State == Phase.Attacking) _comboUntil = Time.time + MeleeComboRules.LinkSeconds;
            if (_softAt > Time.time) return;
            _softAt = Time.time + 0.09f;
            _soft = melee && LockTarget == null && CombatDirector.InCombat && !P.InVehicle ? SoftFoe(MeleeComboRules.SoftRange) : null;
        }

        /// <summary>The move a heavy press starts: the end of the running chain, or the plain heavy.</summary>
        private MeleeMove HeavyMove(MeleeClass c)
        {
            if (Time.time > _comboUntil) _lights = _heavies = 0;
            MeleeMove end = MeleeComboRules.EnderFor(c, _lights, _heavies);
            _ender = end != null;
            return end != null ? end : MeleeMoves.Heavy(c);
        }

        /// <summary>A swing began: remember it for the chain.</summary>
        private void OnSwingAdmitted(MoveKind kind, MeleeMove move)
        {
            if (kind == MoveKind.Light)
            {
                if (Time.time > _comboUntil) _lights = _heavies = 0;
                _lights++;
                _heavies = 0;
            }
            else if (_ender)
            {
                _lights = _heavies = 0;
                _chain = 0;
            }
            else
            {
                _heavies++;
                _lights = 0;
            }
            _comboUntil = Time.time + move.Total + MeleeComboRules.LinkSeconds;
        }

        /// <summary>Share of the recovery before the queued attack may start: a heavy may always end a light chain early.</summary>
        private float CancelShare(MeleeMove m)
        {
            return _hasQueue && _queued == MoveKind.Heavy && m.Kind == MoveKind.Light ? Mathf.Min(m.CancelAt, MeleeComboRules.EnderCancel) : m.CancelAt;
        }

        // ------------------------------------------------------------------ who the swing goes for

        private CharacterBase PickTarget(MeleeMove move)
        {
            CharacterBase t = _linkDash ? _linkPrey : null;
            if (move.Kind == MoveKind.Riposte)
            {
                if (_riposteTarget != null) t = _riposteTarget;
                else if (CounterBeastReady()) t = _counterBeast;
                _counterBeast = null;
            }
            if (t == null) t = LockTarget != null ? LockTarget : SoftPick(Mathf.Max(3.2f, move.Range + move.Lunge + 0.8f));
            float gap = 0f;
            if (t != null)
                gap = MathUtil.FlatDistance(t.transform.position, P.transform.position) - t.BodyRadius - (GauntletsOn ? GauntletMoves.NearOf(Gauntlets.Main, move.Range) : move.Range * 0.72f);
            _reach = _linkDash ? Mathf.Max(move.Lunge, gap) : t != null ? MeleeComboRules.Reach(move, gap) : move.Lunge;
            return t;
        }

        private CharacterBase SoftPick(float range)
        {
            CharacterBase foe = SoftFoe(Mathf.Max(range, MeleeComboRules.SoftRange));
            if (foe != null)
            {
                _soft = foe;
                return foe;
            }
            // In a fight a swing never swerves to a bystander.
            return CombatDirector.InCombat ? null : FindMeleeTarget(range);
        }

        /// <summary>The best enemy in reach by the stick (or the keys) first, the camera second.</summary>
        private CharacterBase SoftFoe(float range)
        {
            Vector3 p = P.transform.position;
            Vector3 cam = Game.Cam != null ? Game.Cam.FlatForward : P.transform.forward;
            Vector3 stickDir = MathUtil.Flat(_wish);
            bool stick = stickDir.sqrMagnitude > 0.09f;
            CharacterBase best = null;
            float bestScore = float.MaxValue;
            for (int i = 0; i < NpcController.All.Count; i++)
            {
                NpcController n = NpcController.All[i];
                if (n == null || n.IsDead || n.InVehicle || CharacterNeverHarmed(n) || !n.FoeOfPlayerH8S || WeaponController.CrystalProtected(n)) continue;
                Score(n, p, cam, stickDir, stick, range, ref best, ref bestScore);
            }
            for (int i = 0; i < Creature.All.Count; i++)
            {
                Creature c = Creature.All[i];
                if (c == null || !c.Ready || c.IsDead || !c.Targetable || !c.FoeOfPlayerH8S) continue;
                Score(c, p, cam, stickDir, stick, range, ref best, ref bestScore);
            }
            return best;
        }

        private static bool CharacterNeverHarmed(CharacterBase c) { return c.NeverHarmed; }

        private void Score(CharacterBase c, Vector3 p, Vector3 cam, Vector3 stickDir, bool stick, float range, ref CharacterBase best, ref float bestScore)
        {
            Vector3 to = MathUtil.Flat(c.transform.position - p);
            float dist = Mathf.Max(0f, to.magnitude - c.BodyRadius);
            float dy = c.transform.position.y - p.y;
            if (dist > range || dy > 1.8f || dy < -(1.8f + c.BodyHeight)) return;
            float camAngle = to.sqrMagnitude > 0.01f ? Vector3.Angle(cam, to) : 0f;
            float stickAngle = stick && to.sqrMagnitude > 0.01f ? Vector3.Angle(stickDir, to) : camAngle;
            if ((stick ? stickAngle : camAngle) > MeleeComboRules.SoftAngle && dist > 1.2f) return;
            float score = MeleeComboRules.SoftScore(dist, camAngle, stickAngle, stick, c == _soft);
            if (score >= bestScore) return;
            if (Physics.Linecast(P.HeadPosition, c.ChestPosition, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return;
            bestScore = score;
            best = c;
        }

        // ------------------------------------------------------------------ parry and counter

        /// <summary>The guard went up: the time a parry counts from, or long ago when the button is being hammered.</summary>
        private float GuardRaised()
        {
            bool armed = MeleeComboRules.ParryArmed(Time.time, _guardPress);
            _guardPress = Time.time;
            return armed ? Time.time : -9f;
        }

        private bool CounterBeastReady()
        {
            if (_counterBeast == null || _counterBeast.IsDead || Time.time > _counterUntil) return false;
            return MathUtil.FlatDistance(_counterBeast.transform.position, P.transform.position) - _counterBeast.BodyRadius < MeleeComboRules.CounterReach;
        }

        private void OpenCounter(Creature beast)
        {
            _counterBeast = beast;
            _counterUntil = Time.time + MeleeComboRules.CounterSeconds;
            MoveBook.Teach("fight.counter");
        }

        // ------------------------------------------------------------------ the count of hits in a row

        /// <summary>One enemy was hit by a swing (MeleeImpact reports each of them).</summary>
        public void CountHit()
        {
            _streak = Streak + 1;
            _streakAt = Time.time;
            if (_streak == 3) MoveBook.Teach("fight.combo");
        }

        /// <summary>The player was knocked out of the rhythm.</summary>
        private void BreakStreak()
        {
            _streak = 0;
            _lights = _heavies = 0;
        }
    }
}
