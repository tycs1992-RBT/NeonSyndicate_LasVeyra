using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The giant hand: with the gauntlets on, the use button at an enemy whose balance broke does not play a finisher but calls a
    /// hand of crystal as big as he needs. It closes around him, lifts him and flings him where the camera looks; whoever he hits
    /// on the way falls too. What is too big to lift is crushed where it stands. A heavy hit still plays the older finishers.
    /// Malik cannot be hurt while it plays.
    /// </summary>
    public sealed partial class PlayerCombat
    {
        /// <summary>When his arm begins to swing for the throw, and how long that swing lasts as a whole (seconds).</summary>
        private const float SwingFrom = 0.44f, SwingWhole = 0.56f;

        private bool _giantOn;
        private CharacterBase _giant;
        private NpcController _lifted;
        private GiantHand _giantHand;
        private float _giantT, _giantRoom, _giantYaw;
        private int _giantStep;
        private Vector3 _giantFrom, _giantWay;
        private ArmKind _giantForm;

        /// <summary>True while the giant hand grabs and throws.</summary>
        public bool GiantOn { get { return _giantOn; } }

        /// <summary>The giant hand comes. False when he has no gauntlets on.</summary>
        private bool BeginGiant(CharacterBase t)
        {
            if (!GauntletsOn || t == null || t.IsDead) return false;
            if (State == Phase.Attacking) EndAttack04G();
            _bladePending04N = false;
            _giantOn = true;
            _giant = t;
            _giantT = 0f;
            _giantStep = 0;
            _giantForm = Gauntlets.Main;
            _open = null;
            _move = null;
            _hasQueue = false;
            _charging = false;
            _styleBlow = false;
            _moveWeapon = P.Weapons.Current.Id;
            State = Phase.Attacking;
            Guarding = false;
            P.Weapons.CancelActions();
            NpcController n = t as NpcController;
            bool boss = ResonanceSystem.IsBossLike(t);
            _lifted = n != null && !boss && !n.IsCreature && !n.InVehicle && !n.CarriedH8S ? n : null;
            if (n != null && !boss)
            {
                if (n.Anim != null && n.Anim.ReelPower < 1.4f) n.Anim.ReelFrom(MathUtil.Flat(t.transform.position - P.transform.position), 1.5f);
                n.BeginHeldH8S(HandMoveRules.GrabSeconds + 0.4f);
            }
            else
            {
                Creature c = t as Creature;
                if (c != null && !boss) c.Stagger(HandMoveRules.GrabSeconds + 0.3f);
            }
            Vector3 to = MathUtil.Flat(t.transform.position - P.transform.position);
            if (to.sqrMagnitude > 0.01f) Facing = MathUtil.YawOf(to);
            _giantWay = to.sqrMagnitude > 0.01f ? to.normalized : P.transform.forward;
            _giantHand = HandFx.Grab(ArmWeapons.Tone(_giantForm));
            _giantHand.Reach(ArmWeapons.HandPoint(P, false), GiantAim(t), TallOf(t), HandMoveRules.GrabCloses / GiantRate);
            CombatDirector.MarkCombat();
            MoveBook.Used("fight.finish");
            ArmWeapons.Did(HandMove.GiantHand, _giantForm);
            if (Game.Cam != null) Game.Cam.LeanIn(0.9f, 1.0f);
            Pad.Rumble(0.2f, 0.5f, 0.12f);
            P.Anim.AttackT = -1f;
            return true;
        }

        private void UpdateGiant(float dt)
        {
            Motion = Vector3.zero;
            _giantT += dt * GiantRate;
            bool gone = _giant == null || (_giantStep < 2 && _giant.IsDead);
            if (gone || P.Weapons.Current.Id != _moveWeapon || _giantT >= HandMoveRules.GrabSeconds)
            {
                EndGiant();
                return;
            }
            PoseGiant();
            Vector3 to = MathUtil.Flat(_giant.ChestPosition - P.transform.position);
            if (_giantStep == 0)
            {
                FollowGrip(_giant);
                if (to.sqrMagnitude > 0.04f) Facing = Mathf.MoveTowardsAngle(Facing, MathUtil.YawOf(to), 900f * dt);
                if (_giantT >= HandMoveRules.GrabCloses) CloseGiant();
                return;
            }
            if (_giantStep != 1) return;
            float up = QMath.Smooth01((_giantT - HandMoveRules.GrabCloses) / 0.2f), back = QMath.Smooth01((_giantT - SwingFrom) / Mathf.Max(0.05f, HandMoveRules.GrabThrows - SwingFrom));
            if (_giantT >= SwingFrom)
            {
                _giantWay = ThrowWay();
                Facing = Mathf.MoveTowardsAngle(Facing, MathUtil.YawOf(_giantWay), 900f * dt);
            }
            if (_lifted != null)
            {
                // Up, and with the swing of his arm a little back and higher: then it flings.
                Vector3 at = _giantFrom + Vector3.up * (_giantRoom * (up + 0.25f * back)) - _giantWay * (0.7f * back);
                _lifted.CarryToH8S(at, _giantYaw);
                _giantHand.Hold(at + Vector3.up * (TallOf(_giant) * 0.55f), Quaternion.LookRotation(_giantWay));
            }
            else _giantHand.Hold(_giant.ChestPosition, Quaternion.LookRotation(to.sqrMagnitude > 0.01f ? to.normalized : P.transform.forward));
            if (_giantT >= HandMoveRules.GrabThrows) LetGiantGo();
        }

        /// <summary>His own arm: it reaches, holds, and swings over from behind.</summary>
        private void PoseGiant()
        {
            HumanoidAnimator a = P.Anim;
            if (_giantT < SwingFrom) ArmWeapons.HandSwing(P, FormSlot.Grab, _giantT < HandMoveRules.GrabCloses ? _giantT / HandMoveRules.GrabCloses * 0.5f : 0.5f, 0.42f, 0.1f, 0.6f);
            else ArmWeapons.HandSwing(P, FormSlot.Throw, (_giantT - SwingFrom) / SwingWhole, (HandMoveRules.GrabThrows - SwingFrom) / SwingWhole, 0.14f, SwingWhole);
            a.Guard = 0f;
        }

        /// <summary>The fingers are around him: up he goes.</summary>
        private void CloseGiant()
        {
            _giantStep = 1;
            if (_lifted != null)
            {
                if (_lifted.IsRagdolled) _giantFrom = TakeFromAir(_lifted);
                else _giantFrom = _lifted.transform.position;
                _giantYaw = _lifted.transform.eulerAngles.y;
                RaycastHit hit;
                float room = Physics.Raycast(_giantFrom + Vector3.up, Vector3.up, out hit, 3.6f, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? hit.distance + 1f : 4.6f;
                _giantRoom = Mathf.Clamp(room - TallOf(_giant) - 0.5f, 0f, _linkGiant ? LinkRules.GiantLift : HandMoveRules.GrabLift);
                _lifted.BeginCarryH8S();
                _lifted.CarryToH8S(_giantFrom, _giantYaw);
            }
            CombatDirector.HitStop(0.05f);
            if (Game.Cam != null) Game.Cam.Shake(0.22f);
            Pad.Rumble(0.7f, 0.5f, 0.15f);
        }

        /// <summary>The hand flings him, or crushes what it could not lift.</summary>
        private void LetGiantGo()
        {
            _giantStep = 2;
            CharacterBase t = _giant;
            NpcController thrown = _lifted;
            Vector3 velocity = _giantWay * (HandMoveRules.ThrowSpeed * (_linkGiant ? LinkRules.GiantPower : 1f)) + Vector3.up * HandMoveRules.ThrowUp;
            if (thrown != null)
            {
                _lifted = null;
                // Let go first, then the blow: a dead body cannot be let go.
                thrown.EndCarryH8S(velocity, 1.4f);
                _giantHand.Throw(velocity);
            }
            else _giantHand.Drop();
            GiantBlow(t, _giantWay);
            if (ArmWeapons.Instance != null) ArmWeapons.Instance.GiantLetGo(P, t, thrown, _giantForm, velocity);
            bool calm = Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects;
            CombatDirector.HitStop(calm ? 0.03f : 0.09f);
            if (!calm && t.IsDead) CombatDirector.Slow(0.45f, 0.34f);
            if (Game.Cam != null)
            {
                Game.Cam.Kick(MeleeComboRules.CameraKick(MeleeAnim.Hook, false, true), 0.18f);
                Game.Cam.Shake(calm ? 0.15f : 0.4f);
            }
            Pad.Rumble(1f, 0.8f, 0.28f);
            if (Game.Abilities != null) Game.Abilities.AddEnergy(12f);
            MeleeHud.Say(thrown != null ? "Giant hand" : "Crushed", UIKit.Gold);
        }

        /// <summary>The blow of the hand: what a finisher is worth. It kills an ordinary enemy, floors an elite and hurts a boss.</summary>
        private void GiantBlow(CharacterBase t, Vector3 way)
        {
            if (t == null || t.Health == null || t.IsDead) return;
            NpcController n = t as NpcController;
            Creature c = t as Creature;
            bool boss = ResonanceSystem.IsBossLike(t), elite = (n != null && (n.Elite || n.IsChampion)) || (c != null && c.Elite);
            // Linked out of the uppercut it takes an enemy who does not sway yet: a great part of an ordinary one, not all of him.
            float share = _linkGiant && !boss && !elite ? CrewStandRules.LinkedHand : MeleeComboRules.FinishShare(boss, elite);
            DamageInfo info = DamageInfo.Make(t.Health.MaxHealth * share + (boss || elite ? 0f : t.Health.Armor), t.ChestPosition, way, P.gameObject, DamageType.Melee);
            info.WeaponId = (int)WeaponId.Fists;
            info.Poise = 200f;
            info.Flags = DamageFlags.Unblockable | DamageFlags.Riposte | DamageFlags.Heavy;
            info.HasFamily = true;
            info.Family = GauntletRules.Family(_giantForm);
            t.Health.TakeDamage(info);
            LastHitTime = Time.time;
        }

        /// <summary>Where the camera looks, helped to the nearest other enemy there: he is meant to hit somebody.</summary>
        private Vector3 ThrowWay()
        {
            Vector3 look = Game.Cam != null ? Game.Cam.FlatForward : P.transform.forward, from = _giant.ChestPosition;
            CharacterBase other = ArmWeapons.Instance != null ? ArmWeapons.Instance.ThrownAt(P, _giant, from, look) : null;
            Vector3 to = other != null ? MathUtil.Flat(other.ChestPosition - from) : look;
            return to.sqrMagnitude > 0.01f ? to.normalized : look;
        }

        private void EndGiant()
        {
            DropGiant();
            State = Phase.Free;
            Motion = Vector3.zero;
            if (P.Anim != null) P.Anim.AttackT = -1f;
            Stamina = Mathf.Min(MaxStamina, Stamina + 30f);
            _chainUntil = 0f;
        }

        /// <summary>Lets everything go at once (he died, was thrown, or the game was reset).</summary>
        private void DropGiant()
        {
            if (!_giantOn) return;
            _giantOn = _linkGiant = false;
            if (_lifted != null) _lifted.EndCarryH8S(Vector3.zero, 0.8f);
            NpcController held = _giant as NpcController;
            if (held != null && !held.IsDead && held.Anim != null) held.Anim.StaggerT = -1f;
            if (_giantStep < 2 && _giantHand != null) _giantHand.Drop();
            _lifted = null;
            _giant = null;
            _giantHand = null;
        }
    }
}
