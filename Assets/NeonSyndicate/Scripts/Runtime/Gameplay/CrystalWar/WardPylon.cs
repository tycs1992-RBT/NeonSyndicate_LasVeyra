using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// One ward pylon of a Heartshard keep: a crystal obelisk with its own health and a glowing weak point on its outer
    /// face. Hits near the weak point count two and a half times, hits on the stone and crystal elsewhere six tenths.
    /// It only breaks while its keep's siege lets it (the war asks the book); otherwise shots just spark off. When its
    /// health runs out it reports to the keep, which asks the book to record the pylon as destroyed.
    /// </summary>
    public sealed class WardPylon : MonoBehaviour, IDamageable
    {
        public const float WeakMultiplier = 2.5f;
        public const float BodyMultiplier = 0.6f;

        public int Index;
        /// <summary>The keep this pylon feeds.</summary>
        public KeepView Keep;
        public float MaxHealth = 600f;
        public float Health = 600f;
        public Transform WeakPoint;
        /// <summary>Asked before every hit: may this pylon take damage now? (begins the siege when allowed).</summary>
        public Func<WardPylon, bool> MayBreak;
        /// <summary>Told once when the health runs out.</summary>
        public Action<WardPylon> Broken;

        private bool _down;
        private float _flash;
        private Light _light;

        public bool IsAlive { get { return !_down && Health > 0f; } }
        public float HealthShare { get { return MaxHealth > 0f ? Mathf.Clamp01(Health / MaxHealth) : 0f; } }

        public void Init(int index, float maxHealth, Transform weakPoint, Light light)
        {
            Index = index;
            MaxHealth = Health = Mathf.Max(1f, maxHealth);
            WeakPoint = weakPoint;
            _light = light;
            _down = false;
        }

        /// <summary>Shows the pylon whole (the ward stands again) or broken (the book recorded it).</summary>
        public void SetDown(bool down)
        {
            // Only a pylon that stands again is healed; a refresh mid-fight keeps the damage it has taken.
            if (_down && !down) Health = MaxHealth;
            _down = down;
        }

        public void TakeDamage(DamageInfo info)
        {
            if (_down || info.Type == DamageType.Fall || float.IsNaN(info.Amount) || info.Amount <= 0f) return;
            // Only the player's own hits (a companion's carry the player as their source) wear the ward down; the keep's
            // defenders, the police or a passing explosion never break it, and never start a siege.
            if (!info.FromPlayer || (MayBreak != null && !MayBreak(this)))
            {
                if (Game.Fx != null) Game.Fx.Sparks(info.Point, -info.Direction * 2f, 5);
                return;
            }
            bool weak = WeakPoint != null && (info.Point - WeakPoint.position).sqrMagnitude < KeepGeometry.WeakPointRadius * KeepGeometry.WeakPointRadius * 4f;
            Health -= info.Amount * (weak ? WeakMultiplier : BodyMultiplier);
            _flash = weak ? 1f : 0.5f;
            if (Game.Fx != null)
            {
                if (weak) Game.Fx.CrystalBurst(info.Point, Color.white, 8, 0.5f);
                else Game.Fx.Sparks(info.Point, -info.Direction * 3f, 6);
            }
            if (info.FromPlayer && Game.Hud != null) Game.Hud.HitMarker(Health <= 0f);
            CrystalWarSounds.Play(CrystalWarSounds.Clip.PylonHit, info.Point, weak ? 0.7f : 0.45f, weak ? 1.2f : 0.9f, 60f);
            if (Health > 0f) return;
            Health = 0f;
            _down = true;
            if (Broken != null) Broken(this);
        }

        private void Update()
        {
            if (_light == null) return;
            _flash = Mathf.MoveTowards(_flash, 0f, Time.deltaTime * 3f);
            float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * 3.1f + Index);
            _light.intensity = _down ? 0f : (1.1f + 2.2f * _flash) * pulse * (0.4f + 0.6f * HealthShare);
        }
    }
}
