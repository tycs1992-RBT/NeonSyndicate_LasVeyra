using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The ancient sire of a master while it is unleashed: its own kind three times as large, made of crystal light. It is looks
    /// only: no colliders, on the layer nothing aims at, no shadow, one light at its heart. BondSystem.Unleash says where it stands,
    /// whom it looks at and what it does, and gets a call at the moment a blow lands. The body is made once for a pet and sleeps
    /// between two Unleashes.
    /// </summary>
    public sealed class PetSire : MonoBehaviour
    {
        /// <summary>How fast it turns to an enemy, in degrees per second.</summary>
        private const float Turn = 95f;

        private CreatureRig _rig;
        private Light _heart;
        private Vector3 _feet, _look, _speed;
        private Func<float, float, float> _ground;
        private CreatureAction _action = CreatureAction.None;
        private Action _onStrike;
        private float _actionT = -1f, _actionLen = 1f, _windup = 0.4f, _strike = 0.6f;
        private float _yaw, _clock, _age, _hover, _lift, _liftTo, _liftSpeed, _flare, _lunge, _gone, _yawWas, _most = 1f, _quick = 1f;
        private bool _looks, _flies;

        /// <summary>The pet it belongs to.</summary>
        public string Archetype { get; private set; }

        /// <summary>The ground under it.</summary>
        public Vector3 Feet { get { return _feet; } }
        public float Yaw { get { return _yaw; } }
        public Vector3 Chest { get { return _rig != null && _rig.AimPoint != null ? _rig.AimPoint.position : transform.position + Vector3.up * 5f; } }
        public Vector3 Head { get { return _rig != null && _rig.HeadPoint != null ? _rig.HeadPoint.position : Chest; } }
        public Vector3 Mouth { get { return _rig != null && _rig.MouthPoint != null ? _rig.MouthPoint.position : Head; } }

        /// <summary>Makes the body. It sleeps until Rise.</summary>
        public static PetSire Make(CreatureBody body, string archetype, Transform parent)
        {
            GameObject go = new GameObject("Sire of " + archetype);
            go.layer = Layers.IgnoreRaycast;
            if (parent != null) go.transform.SetParent(parent, false);
            PetSire s = go.AddComponent<PetSire>();
            try
            {
                s.Setup(body, archetype);
            }
            catch
            {
                Destroy(go);
                throw;
            }
            go.SetActive(false);
            return s;
        }

        private void Setup(CreatureBody body, string archetype)
        {
            Archetype = archetype ?? "";
            _ground = Ground;
            _rig = CreatureRig.Build(gameObject, body, null, false);
            _rig.SetCollidersEnabled(false);
            // Its shadow on the ground is what tells the eye how large it is.
            if (_rig.Renderer != null) _rig.Renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            _rig.Pose.Reset(Vector3.zero, 0f);
            GameObject lamp = new GameObject("Heart light");
            lamp.layer = gameObject.layer;
            lamp.transform.SetParent(transform, false);
            _heart = lamp.AddComponent<Light>();
            _heart.type = LightType.Point;
            _heart.shadows = LightShadows.None;
            _heart.range = 30f;
            _heart.intensity = 0f;
        }

        private float Ground(float x, float z) { return _feet.y; }

        /// <summary>
        /// It bursts out of the ground light at this place, in the crystal of this heart. most is its size against that of an
        /// Unleash, quick how many times faster it grows.
        /// </summary>
        public void Rise(Vector3 feet, float yaw, WarFamily f, float hover, float most = 1f, float quick = 1f)
        {
            _most = Mathf.Clamp(most, 0.2f, 1.5f);
            _quick = Mathf.Clamp(quick, 0.5f, 4f);
            _feet = feet;
            _yaw = yaw;
            _hover = Mathf.Max(0f, hover);
            _flies = _hover > 0f;
            _age = _lift = _liftTo = _gone = 0f;
            _speed = Vector3.zero;
            _yawWas = yaw;
            _flare = 1f;
            _looks = false;
            Clear();
            Material skin = PetUnleashFx.SireSkin(f), light = PetUnleashFx.SireEdge(f);
            if (_rig.Renderer != null && skin != null) _rig.Renderer.sharedMaterials = light != null ? new[] { skin, light } : new[] { skin };
            _heart.color = BattleFx.Tint(f);
            gameObject.SetActive(true);
            _rig.Pose.Reset(_feet + Vector3.up * _hover, _yaw);
            Place(PetUnleashRules.Size(0f));
            Pose(1f / 60f);
        }

        /// <summary>Where its mouth will be when it is fully grown (asked right after Rise).</summary>
        public Vector3 MouthGrown { get { return _feet + (Mouth - _feet) / Mathf.Max(0.05f, PetUnleashRules.Size(_age)); } }

        /// <summary>Asleep until the next time.</summary>
        public void Sleep()
        {
            Clear();
            if (gameObject.activeSelf) gameObject.SetActive(false);
        }

        private void Clear()
        {
            _action = CreatureAction.None;
            _actionT = -1f;
            _onStrike = null;
            _lunge = 0f;
        }

        /// <summary>Turns to a point and looks at it.</summary>
        public void LookAt(Vector3 at)
        {
            _looks = true;
            _look = at;
        }

        /// <summary>Where it stands now and how fast it goes (BondSystem.Unleash leads it round the fight).</summary>
        public void Go(Vector3 feet, Vector3 speed)
        {
            _gone += MathUtil.FlatDistance(feet, _feet);
            _feet = feet;
            _speed = speed;
            if (_flies || _gone < 5.5f) return;
            // A step of this beast: the ground jumps.
            _gone = 0f;
            if (Game.Fx != null) Game.Fx.GroundDust(_feet + transform.forward * 3f, 2.2f, 9);
            if (Game.Cam != null) Game.Cam.Shake(0.09f);
            PetSounds.Play(PetSounds.Clip.Slam, _feet, 0.45f, 0.45f);
        }

        /// <summary>One big move; onStrike runs when the blow lands. With a lunge it throws itself this many metres forward for the blow and draws back.</summary>
        public void Do(CreatureAction action, float seconds, float windup, float strike, Action onStrike, float lunge = 0f)
        {
            _lunge = Mathf.Max(0f, lunge);
            _action = action;
            _actionLen = Mathf.Max(0.1f, seconds);
            _actionT = 0f;
            _windup = Mathf.Clamp(windup, 0.05f, 0.9f);
            _strike = Mathf.Clamp(strike, _windup + 0.02f, 0.98f);
            _onStrike = onStrike;
            _flare = 1f;
        }

        /// <summary>Rises or falls to this height above its place, this fast (the fall of the wyvern's sire).</summary>
        public void Lift(float metres, float speed)
        {
            _liftTo = metres;
            _liftSpeed = Mathf.Max(0.1f, speed);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_rig == null || dt <= 0f || !Game.IsPlaying || GameTime.Paused) return;
            _clock += dt;
            _age += dt * _quick;
            _flare = Mathf.MoveTowards(_flare, 0f, dt * 1.4f);
            if (_action != CreatureAction.None)
            {
                float was = _actionT;
                _actionT += dt / _actionLen;
                if (was < _strike && _actionT >= _strike && _onStrike != null)
                {
                    Action call = _onStrike;
                    _onStrike = null;
                    try { call(); }
                    catch (Exception e) { Log.Exception("Sire move", e); }
                }
                if (_actionT >= 1f) Clear();
            }
            _lift = Mathf.MoveTowards(_lift, _liftTo, _liftSpeed * dt);
            float size = PetUnleashRules.Size(_age);
            Place(size);
            Pose(Mathf.Min(dt, 0.1f));
            _heart.transform.position = Chest;
            _heart.intensity = (5f + 4f * _flare + 0.6f * Mathf.Sin(_clock * 5f)) * size;
        }

        private void Place(float size)
        {
            size *= _most;
            if (_looks)
            {
                Vector3 to = MathUtil.Flat(_look - _feet);
                float fast = MathUtil.Flat(_speed).magnitude;
                if (to.sqrMagnitude > 1f)
                {
                    // On its way round it turns half into its way, the head stays on the enemies.
                    float yaw = MathUtil.YawOf(to);
                    if (fast > 1f) yaw = Mathf.LerpAngle(yaw, MathUtil.YawOf(_speed), 0.55f * Mathf.Clamp01(fast / 10f));
                    _yaw = Mathf.MoveTowardsAngle(_yaw, yaw, (fast > 1f ? 1.6f : 1f) * Turn * Time.deltaTime);
                }
            }
            transform.localScale = new Vector3(size, size, size);
            Quaternion turn = Quaternion.Euler(0f, _yaw, 0f);
            transform.SetPositionAndRotation(_feet + turn * Vector3.forward * LungeNow() + Vector3.up * (_hover * size + _lift), turn);
        }

        /// <summary>Forward with the blow, back after it.</summary>
        private float LungeNow()
        {
            if (_lunge <= 0f || _action == CreatureAction.None || _actionT < 0f) return 0f;
            float k = _actionT < _strike ? Mathf.InverseLerp(_windup * 0.6f, _strike, _actionT) : 1f - Mathf.InverseLerp(_strike + 0.08f, 1f, _actionT);
            return _lunge * k * k * (3f - 2f * k);
        }

        private void Pose(float dt)
        {
            CreaturePoseInput p = CreaturePoseInput.Idle(transform.position, _yaw);
            p.Flying = _flies || _lift > 0.05f;
            p.Grounded = !p.Flying;
            p.Altitude = p.Flying ? transform.position.y - _feet.y : 0f;
            p.Velocity = _speed;
            p.YawRate = dt > 1e-4f ? Mathf.Clamp(Mathf.DeltaAngle(_yawWas, _yaw) / dt, -160f, 160f) : 0f;
            _yawWas = _yaw;
            p.Alert = 1f;
            if (_action != CreatureAction.None && _actionT >= 0f)
            {
                p.Action = _action;
                p.ActionT = Mathf.Clamp01(_actionT);
                p.Windup = _windup;
                p.Strike = _strike;
            }
            if (_looks)
            {
                p.HasLookTarget = true;
                p.LookTarget = _look;
            }
            p.GroundHeight = _ground;
            p.Time = _clock;
            _rig.Pose.Solve(ref p, dt);
            _rig.ApplyPose();
            _rig.SetGlow(1.6f + _flare);
        }
    }
}
