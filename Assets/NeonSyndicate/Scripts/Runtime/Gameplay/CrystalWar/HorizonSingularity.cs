using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The Event Horizon Strain's singularity: where a Resonance Burst hit an Unmoored enemy, a black core with a violet
    /// accretion ring opens for three seconds. Every enemy inside its reach is thrown down and dragged toward the core
    /// (StrainRules.HorizonPull: strongest at the edge, nothing inside the core), with a low pulling hum; then it
    /// collapses with a violet boom that throws everything it caught outward and upward and hurts each one by a share
    /// of a burst hit. Bosses and great beasts are not moved (they only take the closing hit).
    /// </summary>
    public sealed class HorizonSingularity : MonoBehaviour
    {
        public const float TickSeconds = 0.1f;

        private Vector3 _core;
        private GameObject _shooter;
        private float _hit;
        private float _t;
        private float _tick;
        private bool _done;
        private Transform _ball, _ring, _halo, _haze, _rim;
        private Light _light;
        private AudioSource _hum;
        private readonly List<CharacterBase> _caught = new List<CharacterBase>();
        private readonly List<CharacterBase> _work = new List<CharacterBase>();

        /// <summary>Opens a singularity at a point. burstHit is the size of a burst hit for the closing damage.</summary>
        public static HorizonSingularity Open(Vector3 at, GameObject shooter, float burstHit, Transform parent)
        {
            GameObject go = new GameObject("Crystal War CW1 / Event Horizon");
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = at;
            HorizonSingularity h = go.AddComponent<HorizonSingularity>();
            h._core = at;
            h._shooter = shooter;
            h._hit = Mathf.Max(0f, burstHit);
            h.Build();
            return h;
        }

        private void Build()
        {
            Color violet = KeepLook.Glow(WarFamily.Void);
            _ball = Shapes.MeshObject("Core", Shapes.SphereMesh, new[] { Mats.Solid(new Color(0.01f, 0f, 0.025f), 0.9f) }, transform, false).transform;
            _ball.localScale = Vector3.one * 0.2f;
            _halo = Shapes.MeshObject("Halo", Shapes.SphereMesh, new[] { Mats.Marker(new Color(violet.r, violet.g, violet.b, 0.22f)) }, transform, false).transform;
            _halo.localScale = Vector3.one * 0.3f;
            _ring = Shapes.MeshObject("Accretion ring", Shapes.CylinderMesh, new[] { Mats.Glow(new Color(violet.r, violet.g, violet.b, 0.85f)) }, transform, false).transform;
            _ring.localScale = new Vector3(0.4f, 0.015f, 0.4f);
            _ring.localRotation = QMath.AX(14f);
            if (LookMats.On)
            {
                // The look: winding streaks of light around the core and a thin bright rim, in place of the plain disc.
                _ring.GetComponent<MeshFilter>().sharedMesh = HorizonLook.Flat;
                _ring.GetComponent<MeshRenderer>().sharedMaterial = HorizonLook.Disc;
                _haze = Shapes.MeshObject("Haze", HorizonLook.Flat, new[] { HorizonLook.Haze }, transform, false).transform;
                _haze.localScale = Vector3.one * 0.4f;
                _rim = Shapes.MeshObject("Rim", MarkFusionLook.Ring, new[] { MarkFusionLook.Lit(new Color(0.80f, 0.55f, 1f), 1.8f) }, transform, false).transform;
                _rim.localScale = Vector3.one * 0.1f;
            }
            GameObject lg = new GameObject("Light");
            lg.transform.SetParent(transform, false);
            _light = lg.AddComponent<Light>();
            _light.type = LightType.Point;
            _light.color = violet;
            _light.range = StrainRules.HorizonRadius * 1.2f;
            _light.intensity = 0f;
            _light.shadows = LightShadows.None;
            _hum = gameObject.AddComponent<AudioSource>();
            _hum.clip = CrystalWarSounds.Get(CrystalWarSounds.Clip.HorizonPull);
            _hum.loop = true;
            _hum.spatialBlend = 1f;
            _hum.minDistance = 4f;
            _hum.maxDistance = 60f;
            RecordedSounds.Fit(_hum);
            _hum.dopplerLevel = 0f;
            _hum.volume = 0.8f * Settings.SfxVolume * RecordedSounds.Settle(_hum);
            if (_hum.clip != null) _hum.Play();
            if (Game.Fx != null)
            {
                Game.Fx.ShadowBurst(_core, violet, 30, 1.2f);
                Game.Fx.Flash(_core, violet, 6f, 12f, 0.3f);
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || _done) return;
            _t += dt;
            float open = Mathf.Clamp01(_t / 0.35f);
            float r = StrainRules.HorizonCoreRadius * (1f + 0.05f * Mathf.Sin(_t * 9f)) * open;
            _ball.localScale = Vector3.one * Mathf.Max(0.2f, r * 1.4f);
            _halo.localScale = Vector3.one * Mathf.Max(0.3f, r * 3.2f);
            _ring.localScale = new Vector3(r * 4.2f, 0.015f, r * 4.2f);
            _ring.localRotation = QMath.AX(14f) * QMath.AY(_t * 220f);
            if (_haze != null)
            {
                _ring.localScale = new Vector3(r * 5.6f, 1f, r * 5.6f);
                _haze.localScale = new Vector3(r * 7.4f, 1f, r * 7.4f);
                _haze.localRotation = QMath.AX(11f) * QMath.AY(_t * 120f);
                _rim.localScale = Vector3.one * Mathf.Max(0.1f, r * 0.76f);
                if (Game.Cam != null) _rim.rotation = Quaternion.FromToRotation(Vector3.up, Game.Cam.transform.position - _core);
            }
            _light.intensity = 3.5f * open;
            if (_hum != null) _hum.pitch = 0.8f + 0.35f * (_t / StrainRules.HorizonSeconds);
            _tick -= dt;
            if (_tick <= 0f)
            {
                _tick = TickSeconds;
                Pull();
            }
            if (_t >= StrainRules.HorizonSeconds) Collapse();
        }

        /// <summary>Throws down and drags every enemy inside the reach toward the core (bosses are not moved).</summary>
        private void Pull()
        {
            _work.Clear();
            _work.AddRange(LootCombat.FoesAround(_core, StrainRules.HorizonRadius, _shooter));
            float left = Mathf.Max(0.4f, StrainRules.HorizonSeconds - _t + 0.4f);
            for (int i = 0; i < _work.Count; i++)
            {
                CharacterBase c = _work[i];
                if (c == null || c.IsDead) continue;
                if (!_caught.Contains(c)) _caught.Add(c);
                if (ResonanceSystem.IsBossLike(c)) continue;
                Vector3 to = _core - c.ChestPosition;
                float pull = StrainRules.HorizonPull(MathUtil.Flat(to).magnitude);
                if (pull <= 0f) continue;
                // The first call throws the body down with the pull; later ones add a little more each tick.
                Vector3 v = to.normalized * pull * (c.IsRagdolled ? 0.6f : 1f) + Vector3.up * (c.IsRagdolled ? 0f : 1.2f);
                c.Knockdown(v, c.ChestPosition, left);
            }
            _work.Clear();
        }

        /// <summary>The boom: everything caught is thrown outward and upward and hurt by a share of a burst hit.</summary>
        private void Collapse()
        {
            _done = true;
            Color violet = KeepLook.Glow(WarFamily.Void);
            float damage = _hit * StrainRules.HorizonThrowShare;
            for (int i = 0; i < _caught.Count; i++)
            {
                CharacterBase c = _caught[i];
                if (c == null || c.IsDead || c.Health == null) continue;
                Vector3 dir = MathUtil.Flat(c.ChestPosition - _core);
                dir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.forward;
                if (damage > 0f)
                {
                    DamageInfo d = DamageInfo.Make(damage, c.ChestPosition, dir, _shooter, DamageType.Explosion);
                    d.Force = 8f;
                    c.Health.TakeDamage(d);
                }
                if (!c.IsDead && !ResonanceSystem.IsBossLike(c))
                {
                    // A body already down takes half of an added push, so the throw is doubled for it.
                    float k = c.IsRagdolled ? 2f : 1f;
                    c.Knockdown((dir * StrainRules.HorizonThrowOut + Vector3.up * StrainRules.HorizonThrowUp) * k, c.ChestPosition, 1.4f);
                }
            }
            if (Game.Fx != null)
            {
                Game.Fx.Flash(_core, violet, 12f, 18f, 0.45f);
                Game.Fx.ShadowBurst(_core, violet, 60, 2.2f);
                Game.Fx.CrystalBurst(_core, violet, 40, 2f);
            }
            CrystalWarSounds.Play(CrystalWarSounds.Clip.HorizonBoom, _core, 1f, 1f, 160f);
            if (Game.Cam != null && Game.Player != null && (Game.PlayerPosition - _core).sqrMagnitude < 30f * 30f) Game.Cam.Shake(0.35f);
            Log.Info(CrystalWarSystem.LogPrefix + "Event Horizon closed: " + _caught.Count + " caught.");
            Destroy(gameObject);
        }
    }
}
