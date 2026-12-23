using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Flarequartz (Ember, Quartz Ward): every hit the ward swallows is answered by a burning quartz shard that flies back
    /// at whoever dealt it, hurts it and leaves it Kindled. At most two shards a second leave the ward.
    /// </summary>
    public sealed partial class StrainWorks
    {
        /// <summary>One burning shard on its way back to an attacker (pooled).</summary>
        private sealed class FlareShard
        {
            /// <summary>The shard in the world.</summary>
            public GameObject Go;
            /// <summary>Whoever hit the ward.</summary>
            public CharacterBase Target;
            /// <summary>Where the shard is now.</summary>
            public Vector3 At;
            /// <summary>Seconds before it burns out.</summary>
            public float Life;
            /// <summary>Seconds until the next spark of its trail.</summary>
            public float Trail;
            /// <summary>True while it flies.</summary>
            public bool Live;
        }

        private readonly FlareShard[] _shards = new FlareShard[5];
        private CharacterHealth _wardHealth;
        private float _wardUntil = -1f, _flareLast = -99f;
        private bool _flareWanted;
        private GameObject _flareSource;

        /// <summary>The ward went up: listen to what it swallows until it falls.</summary>
        public void WardRaised(PlayerController p, float seconds)
        {
            _wardUntil = Time.time + seconds;
            if (_wardHealth == p.Health) return;
            StopFlare();
            _wardHealth = p.Health;
            _wardHealth.Damaged += OnWardHit;
        }

        private void StopFlare()
        {
            if (_wardHealth != null) _wardHealth.Damaged -= OnWardHit;
            _wardHealth = null;
            _flareWanted = false;
        }

        /// <summary>Only notes the hit; the shard leaves in the next frame, outside the hit itself.</summary>
        private void OnWardHit(DamageInfo info)
        {
            if (Time.time > _wardUntil || _wardHealth == null || !_wardHealth.Invulnerable || info.Amount <= 0f || info.Source == null) return;
            if (!StrainMoreRules.FlareReady(Time.time, _flareLast)) return;
            _flareSource = info.Source;
            _flareWanted = true;
        }

        private void TickFlare(float dt)
        {
            if (_flareWanted)
            {
                _flareWanted = false;
                PlayerController p = Game.Player;
                CharacterBase foe = _flareSource != null ? _flareSource.GetComponentInParent<CharacterBase>() : null;
                _flareSource = null;
                if (p != null && Socketed(StrainRules.Flarequartz) && foe != null && !foe.NeverHarmed && LootCombat.IsFoe(foe, p.gameObject) &&
                    (foe.ChestPosition - p.ChestPosition).sqrMagnitude < StrainMoreRules.FlareReach * StrainMoreRules.FlareReach)
                {
                    _flareLast = Time.time;
                    ThrowFlare(p.ChestPosition, foe);
                }
            }
            for (int i = 0; i < _shards.Length; i++) if (_shards[i] != null && _shards[i].Live) FlyFlare(_shards[i], dt);
        }

        /// <summary>One burning shard leaves for an enemy (also the debug button).</summary>
        public void ThrowFlare(Vector3 from, CharacterBase foe)
        {
            if (foe == null) return;
            FlareShard s = null;
            for (int i = 0; i < _shards.Length && s == null; i++)
            {
                if (_shards[i] == null) _shards[i] = new FlareShard { Go = BuildFlare(i) };
                if (!_shards[i].Live) s = _shards[i];
            }
            if (s == null || s.Go == null) return;
            Vector3 dir = (foe.ChestPosition - from).normalized;
            s.At = from + dir * 1.2f;
            s.Target = foe;
            s.Life = 2.2f;
            s.Trail = 0f;
            s.Live = true;
            s.Go.transform.position = s.At;
            s.Go.transform.rotation = QMath.FromTo(Vector3.up, dir);
            s.Go.SetActive(true);
            Color ember = KeepLook.Glow(WarFamily.Ember);
            if (Game.Fx != null)
            {
                Game.Fx.Flash(s.At, ember, 5f, 6f, 0.18f);
                Game.Fx.CrystalBurst(s.At, ember, Calm ? 6 : 14, 0.7f);
            }
            StrainSounds.Play(StrainSounds.Clip.FlareThrow, s.At, 0.8f, UnityEngine.Random.Range(0.95f, 1.08f), 60f);
            _war.StrainFired(StrainRules.Flarequartz);
        }

        /// <summary>A long quartz splinter with a hot heart, made once per pool entry.</summary>
        private GameObject BuildFlare(int i)
        {
            Color ember = KeepLook.Glow(WarFamily.Ember);
            MeshBuilder m = new MeshBuilder(1);
            KeepGeometry.Splinter(m, 0.13f, 0.62f, 0.3f, 6);
            GameObject go = Shapes.MeshObject("Flarequartz shard " + i, m.ToMesh("Flarequartz shard"), new[] { Mats.Emissive(ember, 3.4f) }, transform, false);
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = ember;
            l.range = 5f;
            l.intensity = 1.8f;
            l.shadows = LightShadows.None;
            go.SetActive(false);
            return go;
        }

        private void FlyFlare(FlareShard s, float dt)
        {
            s.Life -= dt;
            if (s.Life <= 0f || s.Target == null || s.Target.IsDead || s.Go == null)
            {
                s.Live = false;
                s.Target = null;
                if (s.Go != null) s.Go.SetActive(false);
                return;
            }
            Vector3 to = s.Target.ChestPosition - s.At;
            float step = StrainMoreRules.FlareSpeed * dt;
            if (to.magnitude <= step + 0.4f) { LandFlare(s); return; }
            Vector3 dir = to.normalized;
            s.At += dir * step;
            s.Go.transform.position = s.At;
            s.Go.transform.rotation = QMath.FromTo(Vector3.up, dir) * QMath.AY(Time.time * 720f % 360f);
            s.Trail -= dt;
            if (s.Trail <= 0f && Game.Fx != null)
            {
                s.Trail = Calm ? 0.06f : 0.025f;
                Game.Fx.FirePuff(s.At - dir * 0.4f, 0.35f);
            }
        }

        private void LandFlare(FlareShard s)
        {
            CharacterBase foe = s.Target;
            Vector3 at = foe.ChestPosition;
            Color ember = KeepLook.Glow(WarFamily.Ember);
            s.Live = false;
            s.Target = null;
            s.Go.SetActive(false);
            if (Game.Fx != null)
            {
                for (int i = 0; i < (Calm ? 3 : 7); i++) Game.Fx.FirePuff(at + UnityEngine.Random.insideUnitSphere * 0.7f, 0.7f);
                Game.Fx.CrystalBurst(at, ember, Calm ? 8 : 18, 1f);
                Game.Fx.Flash(at, ember, 5f, 7f, 0.22f);
            }
            StrainSounds.Play(StrainSounds.Clip.FlareHit, at, 0.8f, UnityEngine.Random.Range(0.94f, 1.06f), 60f);
            if (Game.Player != null) foe.Health.TakeDamage(DamageInfo.Make(Hit(StrainMoreRules.FlareDamage), at, at - s.At, Game.Player.gameObject, DamageType.Power));
            if (!foe.IsDead) ResonanceSystem.Prime(foe, ResonanceState.Kindled);
        }
    }
}
