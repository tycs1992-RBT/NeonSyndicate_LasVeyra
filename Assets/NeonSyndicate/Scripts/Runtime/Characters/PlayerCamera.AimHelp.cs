using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The aim help for the controller (rules in AimHelpRules): finds the hostile target nearest to the crosshair that can
    /// really be seen, slows the stick over it, follows it a little while it or Malik moves, and snaps to it when aim is
    /// pressed. Never through walls, never on civilians, children, allies or calm animals, never for mouse and keyboard.
    /// </summary>
    public sealed partial class PlayerCamera
    {
        private CharacterBase _helpTarget, _helpBest;
        private Vector3 _helpPoint, _helpBestPoint;
        private float _helpAngle, _helpSize, _helpDistance;
        private float _helpBestScore, _helpBestAngle, _helpBestDistance;
        private float _helpYaw, _helpPitch;
        private bool _helpFollows;
        private int _helpFrame = -9;

        /// <summary>What the aim help does right now, for the F2 page.</summary>
        internal string AimHelpState
        {
            get { return Time.frameCount - _helpFrame > 2 || _helpTarget == null ? "no target" : _helpTarget.name + " at " + _helpAngle.ToString("0.0") + " degrees, " + _helpDistance.ToString("0") + " m"; }
        }

        /// <summary>The point the aim help holds on to and how wide the target is (false when there is none this frame).</summary>
        internal bool AimHelpTarget(out Vector3 point, out float radius)
        {
            bool ok = _helpTarget != null && !_helpTarget.IsDead && Time.frameCount - _helpFrame <= 2;
            point = _helpPoint;
            radius = ok ? Mathf.Clamp(_helpTarget.BodyRadius, 0.15f, 2f) : 0f;
            return ok;
        }

        private void UpdateAimHelp(PlayerController p, float dt)
        {
            GInput.PadLookScale = 1f;
            WeaponDef d = p.Weapons != null ? p.Weapons.Current : null;
            bool gun = d != null && d.IsGun && !p.InVehicle && !p.IsDead;
            bool aiming = gun && p.AimingDownSights;
            AimHelpLevel level = Settings.AimHelp;
            bool on = level != AimHelpLevel.Off && Pad.Connected && Pad.LastUsed && Cam != null && Game.IsPlaying && !GInput.GameplayBlocked;
            if (!on || !gun)
            {
                _wasAds = aiming;
                _snapTime = 0f;
                _helpTarget = null;
                _helpFollows = false;
                return;
            }
            CrystalBehavior b = WeaponController.BehaviorOf(d);
            FindHelpTarget(p);
            if (_helpTarget == null)
            {
                _wasAds = aiming;
                _snapTime = 0f;
                _helpFollows = false;
                return;
            }
            Vector3 to = (_helpPoint - transform.position).normalized;
            float yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Asin(Mathf.Clamp(to.y, -1f, 1f)) * Mathf.Rad2Deg;
            float stick = Pad.RightStick.magnitude;
            bool pressed = aiming && !_wasAds;
            _wasAds = aiming;
            if (pressed && _helpAngle < AimHelpRules.SnapCone(level, b)) _snapTime = 0.14f;
            if (_snapTime > 0f && aiming && stick < 0.65f)
            {
                _snapTime -= dt;
                float k = MathUtil.Damp(level == AimHelpLevel.Strong ? 22f : 13f, dt);
                Yaw = Mathf.LerpAngle(Yaw, yaw, k);
                Pitch = Mathf.Clamp(Mathf.Lerp(Pitch, pitch, k), -70f, 78f);
            }
            else
            {
                _snapTime = 0f;
                if (_helpFollows)
                {
                    float follow = AimHelpRules.Follow(level, b, aiming, _helpAngle, _helpSize);
                    float most = 110f * dt;
                    Yaw += Mathf.Clamp(Mathf.DeltaAngle(_helpYaw, yaw), -most, most) * follow;
                    Pitch = Mathf.Clamp(Pitch + Mathf.Clamp(pitch - _helpPitch, -most, most) * follow, -70f, 78f);
                }
                bool moves = p.FlatVelocity.sqrMagnitude > 0.2f || _helpTarget.Velocity.sqrMagnitude > 0.2f;
                float pull = moves ? AimHelpRules.Pull(level, b, aiming, _helpAngle, _helpSize) : 0f;
                if (pull > 0f && stick < 0.8f)
                {
                    Yaw = Mathf.LerpAngle(Yaw, yaw, MathUtil.Damp(pull, dt));
                    Pitch = Mathf.Clamp(Mathf.Lerp(Pitch, pitch, MathUtil.Damp(pull, dt)), -70f, 78f);
                }
            }
            GInput.PadLookScale = AimHelpRules.Slow(level, b, aiming, _helpAngle, _helpSize);
            _helpYaw = yaw;
            _helpPitch = pitch;
            _helpFollows = true;
        }

        // ------------------------------------------------------------------ choosing the target

        private void FindHelpTarget(PlayerController p)
        {
            Vector3 eye = transform.position;
            Vector3 fwd = transform.forward;
            CharacterBase locked = p.Combat != null ? p.Combat.LockTarget : null;
            CharacterBase before = _helpTarget;
            _helpBest = null;
            _helpBestScore = 26f;
            foreach (NpcController n in NpcController.All)
            {
                if (n == null || n.IsDead || n.NeverHarmed || (!n.IsHostileToPlayer && n != locked) || WeaponController.CrystalProtected(n)) continue;
                ConsiderHelp(n, n.ChestPosition, eye, fwd, n == locked, n == before);
            }
            List<Creature> creatures = Creature.All;
            for (int i = 0; i < creatures.Count; i++)
            {
                Creature c = creatures[i];
                if (c == null || !c.Targetable || c.NeverHarmed || (!c.IsHostileToPlayer && c != locked) || WeaponController.CrystalProtected(c)) continue;
                ConsiderHelp(c, c.ChestPosition, eye, fwd, c == locked, c == before);
            }
            // 04E: an Underheart boss (not a Creature) through its lock point: its open weak point, else its centre.
            CharacterBase boss = null;
            float bossAngle = 26f;
            UBossLockProxy04E.ConsiderForAimAssist(eye, fwd, locked, ref boss, ref bossAngle);
            if (boss != null) ConsiderHelp(boss, boss.ChestPosition, eye, fwd, boss == locked, boss == before);
            if (_helpBest != before) _helpFollows = false;
            _helpTarget = _helpBest;
            if (_helpTarget == null) return;
            _helpFrame = Time.frameCount;
            _helpPoint = _helpBestPoint;
            _helpAngle = _helpBestAngle;
            _helpDistance = _helpBestDistance;
            _helpSize = AimHelpRules.LookSize(Mathf.Clamp(_helpTarget.BodyRadius, 0.15f, 2f), _helpDistance);
            PreferWeakPoint(eye, fwd);
        }

        private void ConsiderHelp(CharacterBase c, Vector3 chest, Vector3 eye, Vector3 fwd, bool locked, bool before)
        {
            Vector3 to = chest - eye;
            float distance = to.magnitude;
            if (distance > AimHelpRules.Reach || distance < 1f || Vector3.Dot(to, fwd) <= 0f) return;
            float angle = Vector3.Angle(fwd, to);
            float score = AimHelpRules.Score(angle, distance, locked) * (before ? 0.75f : 1f);
            if (score >= _helpBestScore) return;
            if (Physics.Linecast(eye, chest, Layers.SightMask, QueryTriggerInteraction.Ignore)) return;
            _helpBest = c;
            _helpBestPoint = chest;
            _helpBestScore = score;
            _helpBestAngle = angle;
            _helpBestDistance = distance;
        }

        /// <summary>The head or a crystal core instead of the chest, when the player already points close to it.</summary>
        private void PreferWeakPoint(Vector3 eye, Vector3 fwd)
        {
            float best = AimHelpRules.WeakPointCone;
            Creature c = _helpTarget as Creature;
            if (c != null)
            {
                if (c.CRig == null || c.CRig.Body == null) return;
                int[] weak = c.CRig.WeakVolumes;
                for (int i = 0; i < weak.Length; i++)
                {
                    CreatureHitVolume h = c.CRig.Body.HitVolumes[weak[i]];
                    if (h.Bone < 0 || h.Bone >= c.CRig.Bones.Length || c.CRig.Bones[h.Bone] == null) continue;
                    TryWeak(c.CRig.Bones[h.Bone].TransformPoint(h.Center), eye, fwd, ref best);
                }
                return;
            }
            NpcController n = _helpTarget as NpcController;
            if (n != null) TryWeak(n.HeadPosition, eye, fwd, ref best);
        }

        private void TryWeak(Vector3 point, Vector3 eye, Vector3 fwd, ref float best)
        {
            float angle = Vector3.Angle(fwd, point - eye);
            if (angle >= best || Physics.Linecast(eye, point, Layers.SightMask, QueryTriggerInteraction.Ignore)) return;
            best = angle;
            _helpPoint = point;
            _helpAngle = angle;
        }
    }
}
