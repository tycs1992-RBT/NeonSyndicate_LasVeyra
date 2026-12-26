using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The camera's short push when a blow lands: it moves the way the weapon moved and springs back, so a hit is felt
    /// without a shake. A separate slow lean draws the view in during a finisher.
    /// </summary>
    public sealed partial class PlayerCamera
    {
        private Vector3 _kickAngle, _kickSpeed;
        private float _kickPush, _kickPushSpeed;
        private float _lean, _leanWant, _leanUntil;
        private float _duel;

        /// <summary>A fight at arm's length is seen past Malik's shoulder, so the enemy is never hidden behind his back.</summary>
        private void DuelFraming(PlayerController p, bool aim, float dt, ref float dist, ref float shoulder)
        {
            // Only for a fight with blades and fists: with a gun in hand the view belongs to the player.
            bool gun = p.Weapons != null && p.Weapons.Current != null && p.Weapons.Current.IsGun && (p.Combat == null || !p.Combat.OverridesMovement);
            CharacterBase t = p.Combat == null || gun || aim || p.Aiming ? null : (p.Combat.LockTarget != null ? p.Combat.LockTarget : p.Combat.SoftTarget);
            bool near = t != null && t.BodyRadius < 1.2f && MathUtil.FlatDistance(t.transform.position, p.transform.position) - t.BodyRadius < (_duel > 0.5f ? 5.4f : 4.2f);
            _duel = Mathf.MoveTowards(_duel, near ? 1f : 0f, dt * (near ? 2.6f : 1.2f));
            float k = _duel * _duel * (3f - 2f * _duel);
            if (k <= 0f) return;
            shoulder = Mathf.Lerp(shoulder, Mathf.Max(shoulder, 0.7f), k);
            dist = Mathf.Lerp(dist, Mathf.Min(dist, 4.4f), k);
            // Straight behind his back the enemy cannot be seen: turn slowly to the side, unless the player looks around.
            if (!near || _noLookTime < 0.3f || SireHolds) return;
            Vector3 to = MathUtil.Flat(t.transform.position - p.transform.position);
            if (to.sqrMagnitude < 0.09f) return;
            float line = MathUtil.YawOf(to), off = Mathf.DeltaAngle(line, Yaw), side = ShoulderLeft ? 1f : -1f, want = side * 27f;
            if (off * side < 26f && off * side > -48f) Yaw = Mathf.MoveTowardsAngle(Yaw, line + want, FightCamRules.SideTurn(HordeSystem.InBreach) * dt * k);
        }

        /// <summary>Pushes the view by about this many degrees (x down, y right, z roll) and metres (forward).</summary>
        public void Kick(Vector3 degrees, float forward)
        {
            if (!Settings.CameraShake) return;
            float k = Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects ? 0.35f : 1f;
            // A spring of 17 rad/s reaches about 0.37 / 17 of its starting speed: this factor makes the peak match the wish.
            _kickSpeed += degrees * (17f * 2.4f * k);
            _kickPushSpeed += forward * (17f * 2.4f * k);
        }

        /// <summary>Draws the view in by up to this many metres for some seconds (real time).</summary>
        public void LeanIn(float metres, float seconds)
        {
            _leanWant = metres;
            _leanUntil = Time.unscaledTime + seconds;
        }

        private void ApplyKick()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            const float w = 17f, damp = 0.62f;
            for (int i = 0; i < 2; i++)
            {
                float h = dt * 0.5f;
                _kickSpeed += (-w * w * _kickAngle - 2f * damp * w * _kickSpeed) * h;
                _kickAngle += _kickSpeed * h;
                _kickPushSpeed += (-w * w * _kickPush - 2f * damp * w * _kickPushSpeed) * h;
                _kickPush += _kickPushSpeed * h;
            }
            _lean = Mathf.Lerp(_lean, Time.unscaledTime < _leanUntil ? _leanWant : 0f, MathUtil.Damp(9f, dt));
            float forward = Mathf.Clamp(_kickPush + _lean, -0.6f, Mathf.Max(0f, DistanceToPivot - 1.1f));
            if (_kickAngle.sqrMagnitude < 0.0004f && Mathf.Abs(forward) < 0.002f) return;
            transform.position += transform.forward * forward;
            transform.rotation = transform.rotation * Quaternion.Euler(Vector3.ClampMagnitude(_kickAngle, 7f));
        }
    }
}
