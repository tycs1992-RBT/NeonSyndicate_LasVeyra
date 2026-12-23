using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The kick of the crystal guns on the view: a shaped push per maker that comes back smoothly, a part that stays until
    /// the player pulls it down, the steady push of the beam, and a short camera punch per shot. The numbers come from
    /// GunFeelRules and GunRecoil. AddRecoil stays as it was for everything else.
    /// </summary>
    public sealed partial class PlayerCamera
    {
        private readonly GunRecoil _gun = new GunRecoil();
        private float _gunShownUp, _gunShownSide;
        private float _gunPunch, _gunRoll;
        private float _gunShake;

        /// <summary>One shot of a crystal gun: shot is its number in the burst, steady how well its parts handle.</summary>
        public void GunKick(CrystalBehavior b, int maker, int shot, bool charged, float steady, float parts = 1f)
        {
            GunMakerFeel m = GunFeelRules.Maker(maker);
            PlayerController p = Game.Player;
            float up, side;
            GunFeelRules.Kick(b, maker, shot, charged, p != null && p.Crouched, steady, _fov / 60f, out up, out side);
            up *= parts;
            side *= parts;
            float calm = GunCalm;
            _gun.Kick(up * Mathf.Lerp(0.6f, 1f, calm), side * Mathf.Lerp(0.6f, 1f, calm), m);
            _viewKick = Mathf.Min(1f, _viewKick + up * 0.3f);
            if (!Settings.CameraShake) return;
            _gunPunch = Mathf.Min(1f, _gunPunch + GunFeelRules.Kind(b).Punch * m.Punch * 5f * (charged ? 1.3f : 1f) * calm);
            _gunRoll = GunFeelRules.PatternSide(maker, shot) >= 0f ? -1f : 1f;
        }

        /// <summary>The beam burns this frame: a steady push that grows (grow 0 to 1) and shakes a little more with it.</summary>
        public void GunHold(CrystalBehavior b, int maker, float grow, float dt)
        {
            GunMakerFeel m = GunFeelRules.Maker(maker);
            float zoom = Mathf.Clamp(_fov / 60f, 0.35f, 1f);
            float up = GunFeelRules.Kind(b).Kick * m.Up * grow * zoom * Mathf.Lerp(0.6f, 1f, GunCalm);
            float way = maker == (int)LootMaker.Dunehold ? 1f : Mathf.Sin(Time.time * (maker == (int)LootMaker.Cinderline ? 7f : 1.8f));
            _gun.Hold(up, up * m.Side * way, dt, m);
            _gunShake = Settings.CameraShake ? grow * m.Punch * GunCalm * zoom : 0f;
        }

        /// <summary>1 normally, lower while the player asked for reduced effects.</summary>
        private static float GunCalm { get { return Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects ? 0.35f : 1f; } }

        /// <summary>
        /// Pulling against the kick first uses up the part that would have come back by itself: the view moves exactly as
        /// far as the player asked and nothing springs back below it later. Returns the look input that is left.
        /// </summary>
        private Vector2 PullAgainstRecoil(Vector2 look, float sens)
        {
            if (sens <= 0.0001f || look == Vector2.zero) return look;
            float down = _gun.PullDown(-look.y * sens);
            if (down > 0f)
            {
                _recoilPitch -= down;
                _gunShownUp -= down;
                look.y += down / sens;
            }
            float side = _gun.PullSide(look.x * sens);
            if (side != 0f)
            {
                _recoilYaw += side;
                _gunShownSide += side;
                look.x -= side / sens;
            }
            return look;
        }

        /// <summary>One frame of coming back: the old recoil fades as before, the guns use their maker's own speed.</summary>
        private void RecoverRecoil(float dt)
        {
            float fade = MathUtil.Damp(9f, dt);
            float otherUp = Mathf.Lerp(_recoilPitch - _gunShownUp, 0f, fade);
            float otherSide = Mathf.Lerp(_recoilYaw - _gunShownSide, 0f, fade);
            float up, side;
            _gun.Step(dt, out up, out side);
            if (up != 0f) Pitch = Mathf.Clamp(Pitch - up, -70f, 78f);
            Yaw += side;
            float shiver = _gun.Shiver * GunCalm;
            float shakeUp = 0f, shakeSide = 0f;
            if (_gunShake > 0.001f)
            {
                float t = Time.time * 17f;
                shakeUp = (Mathf.PerlinNoise(t, 5.3f) - 0.5f) * 0.32f * _gunShake;
                shakeSide = (Mathf.PerlinNoise(2.9f, t) - 0.5f) * 0.32f * _gunShake;
                _gunShake = Mathf.MoveTowards(_gunShake, 0f, dt * 5f);
            }
            _gunShownUp = _gun.Up + shiver + shakeUp;
            _gunShownSide = _gun.Side + shiver * 0.7f + shakeSide;
            _recoilPitch = otherUp + _gunShownUp;
            _recoilYaw = otherSide + _gunShownSide;
            if (_gunPunch <= 0.001f) return;
            // The punch only moves the camera back and tilts it: the middle of the picture stays on the target.
            transform.position -= transform.forward * (_gunPunch * 0.075f);
            transform.rotation = transform.rotation * Quaternion.Euler(0f, 0f, _gunRoll * _gunPunch * 1.1f);
            _gunPunch *= Mathf.Exp(-11f * dt);
        }
    }
}
