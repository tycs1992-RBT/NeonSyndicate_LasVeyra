using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Finishers: an enemy whose balance broke stands dazed for a moment. The use button, or a heavy hit, ends it there:
    /// a dash, one to three beats that fit the weapon in hand, a push of the camera and a last blow that kills an
    /// ordinary enemy, floors an elite and hurts a boss. Malik cannot be hurt while it plays.
    /// </summary>
    public sealed partial class PlayerCombat
    {
        private CharacterBase _open;
        private float _openUntil;
        private CharacterBase _finish;
        private FinishBeat[] _beats;
        private int _beat, _finishVariant;
        private float _finishT, _finishDash;
        private bool _beatHit;
        private Vector3 _dashStep;
        private float _victimT;

        /// <summary>True while a finisher plays.</summary>
        public bool Finishing { get { return _giantOn || _finish != null || _beats != null; } }

        /// <summary>The enemy the use button takes right now: one that sways, or one that hangs in the air after his uppercut. Null when there is none.</summary>
        public CharacterBase FinishTarget
        {
            get
            {
                CharacterBase t = Swaying;
                return t != null ? t : LinkInAir;
            }
        }

        /// <summary>The enemy whose balance broke and who can be finished right now (in reach and in view), or null.</summary>
        private CharacterBase Swaying
        {
            get
            {
                if (_open == null || Finishing || _open.IsDead || P.IsDead || P.IsRagdolled || Time.time > _openUntil || !StillDazed(_open)) return null;
                Vector3 to = MathUtil.Flat(_open.transform.position - P.transform.position);
                if (to.magnitude - _open.BodyRadius > MeleeComboRules.FinishReach || Mathf.Abs(_open.transform.position.y - P.transform.position.y) > 1.8f) return null;
                return _open;
            }
        }

        private void ResetFinisher()
        {
            DropGiant();
            _open = null;
            _openUntil = 0f;
            _finish = null;
            _beats = null;
            _beatHit = false;
        }

        /// <summary>The balance of an enemy broke under the player's hits: it can be finished for a moment.</summary>
        public void OpenFinish(CharacterBase c)
        {
            if (c == null || c.IsDead || c.InVehicle || Finishing) return;
            _open = c;
            _openUntil = Time.time + MeleeComboRules.FinishSeconds;
            MoveBook.Teach(GauntletsOn ? HandMoveWords.Ids[(int)HandMove.GiantHand] : "fight.finish");
        }

        private static bool StillDazed(CharacterBase c)
        {
            NpcController n = c as NpcController;
            if (n != null) return (n.IsStaggered || n.CanBeRiposted) && !n.IsRagdolled && !n.InVehicle;
            Creature b = c as Creature;
            return b != null && b.Ready && b.IsStaggered && b.Targetable;
        }

        /// <summary>Reads the use button and starts the finisher (called from Tick, before other attacks).</summary>
        private void TickFinishInput(bool canControl)
        {
            if (!canControl || Finishing || P.InVehicle || (State != Phase.Free && State != Phase.Attacking)) return;
            if (StartsLinkGiant()) return;
            CharacterBase t = Swaying;
            if (t == null) return;
            bool use = Act.Hands || Act.PadFinish;
            bool heavy = P.Weapons.Current.Fire == FireKind.Melee && _hasQueue && _queued == MoveKind.Heavy && State == Phase.Attacking && _move != null && _t >= _move.Windup + _move.Active;
            // With the gauntlets on the use button calls the giant hand; a heavy hit plays the finisher.
            if (use && BeginGiant(t)) return;
            if (use || heavy) BeginFinisher(t);
        }

        /// <summary>A heavy press with a dazed enemy in front becomes the finisher.</summary>
        private bool HeavyFinishes(MoveKind kind)
        {
            if (kind != MoveKind.Heavy) return false;
            CharacterBase t = Swaying;
            if (t == null) return false;
            BeginFinisher(t);
            return true;
        }

        private void BeginFinisher(CharacterBase t)
        {
            WeaponDef d = P.Weapons.Current;
            NpcController n = t as NpcController;
            if (State == Phase.Attacking) EndAttack04G();
            _bladePending04N = false;
            _finish = t;
            _beats = MeleeComboRules.Finisher(StyleOf(d.Id), d.Fire != FireKind.Melee, n == null, _finishVariant++);
            _beat = 0;
            _beatHit = false;
            _finishT = 0f;
            _open = null;
            _moveWeapon = d.Id;
            State = Phase.Attacking;
            _move = null;
            _hasQueue = false;
            _charging = false;
            Guarding = false;
            P.Weapons.CancelActions();
            float length = MeleeComboRules.FinishDash + MeleeComboRules.Length(_beats);
            if (n != null && !ResonanceSystem.IsBossLike(n))
            {
                // Held bodies stop thinking, so their pose is driven from here: dazed, and thrown about by every beat.
                _victimT = Mathf.Clamp(n.StaggerProgress, 0.3f, 0.6f);
                if (n.Anim != null && n.Anim.ReelPower < 1.4f) n.Anim.ReelFrom(MathUtil.Flat(t.transform.position - P.transform.position), 1.5f);
                n.BeginHeldH8S(length + 0.4f);
            }
            else
            {
                Creature c = t as Creature;
                if (c != null && !c.IsBossLike) c.Stagger(length + 0.3f);
            }
            // The dash: end up an arm's length in front of the enemy, whatever the start.
            Vector3 to = MathUtil.Flat(t.transform.position - P.transform.position);
            float gap = to.magnitude - t.BodyRadius - (MeleeComboRules.FinishStand - 0.35f);
            _dashStep = to.sqrMagnitude > 0.001f ? to.normalized * gap / MeleeComboRules.FinishDash : Vector3.zero;
            _finishDash = MeleeComboRules.FinishDash;
            if (to.sqrMagnitude > 0.01f) Facing = MathUtil.YawOf(to);
            CombatDirector.MarkCombat();
            MoveBook.Used("fight.finish");
            MeleeImpact.FinisherStart(P, t);
            P.Anim.AttackT = -1f;
        }

        private void UpdateFinisher(float dt)
        {
            CharacterBase t = _finish;
            bool gone = t == null || (t.IsDead && _beat < _beats.Length - 1);
            if (gone || P.Weapons.Current.Id != _moveWeapon)
            {
                EndFinisher();
                return;
            }
            Motion = Vector3.zero;
            NpcController held = t as NpcController;
            if (held != null && held.StealthHeldH8S && held.Anim != null)
            {
                _victimT = Mathf.MoveTowards(_victimT, 0.62f, dt * 1.35f);
                held.Anim.StaggerT = _victimT;
            }
            Vector3 to = MathUtil.Flat(t.transform.position - P.transform.position);
            if (to.sqrMagnitude > 0.04f) Facing = Mathf.MoveTowardsAngle(Facing, MathUtil.YawOf(to), 900f * dt);
            // The victim turns to face him, so every beat lands from the front.
            NpcController n = t as NpcController;
            if (n != null && n.StealthHeldH8S && to.sqrMagnitude > 0.04f)
                n.transform.rotation = Quaternion.RotateTowards(n.transform.rotation, Quaternion.LookRotation(-to.normalized), 720f * dt);
            if (_finishDash > 0f)
            {
                float step = Mathf.Min(dt, _finishDash);
                Motion = _dashStep * (dt > 0f ? step / dt : 0f);
                _finishDash -= dt;
                if (_finishDash > 0f) return;
            }
            FinishBeat b = _beats[_beat];
            _finishT += dt;
            HumanoidAnimator a = P.Anim;
            a.AttackAnim = b.Anim;
            a.AttackMirror = b.Mirror || b.Anim == MeleeAnim.Cross;
            a.AttackT = Mathf.Clamp01(_finishT / b.Seconds);
            a.AttackWindup = Mathf.Clamp01(b.HitAt / b.Seconds);
            a.AttackActive = Mathf.Clamp(0.11f / b.Seconds, 0.05f, 0.4f);
            if (!_beatHit && _finishT >= b.HitAt + 0.03f)
            {
                _beatHit = true;
                bool last = _beat == _beats.Length - 1;
                MeleeImpact.FinisherHit(P, t, b, last, P.Weapons.Current);
                _victimT = 0f;
            }
            if (_finishT < b.Seconds) return;
            _beat++;
            _finishT = 0f;
            _beatHit = false;
            if (_beat >= _beats.Length) EndFinisher();
        }

        private void EndFinisher()
        {
            NpcController held = _finish as NpcController;
            if (held != null && !held.IsDead && held.Anim != null) held.Anim.StaggerT = -1f;
            ResetFinisher();
            State = Phase.Free;
            Motion = Vector3.zero;
            if (P.Anim != null) P.Anim.AttackT = -1f;
            Stamina = Mathf.Min(MaxStamina, Stamina + 30f);
            _chainUntil = 0f;
        }
    }
}
