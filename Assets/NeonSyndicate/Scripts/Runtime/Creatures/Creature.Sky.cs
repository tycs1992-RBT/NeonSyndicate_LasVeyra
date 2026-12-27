using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// A flyer that hunts a flying pair is steered from outside (SkyHunter): its own brain sleeps, it keeps its body, its health and its
    /// voice. A hard blow does not land it: it tumbles, falls a little and catches itself.
    /// </summary>
    public sealed partial class Creature
    {
        private SkyHunter _sky;
        private CreatureAction _skyAct;
        private float _skyActT = -1f, _skyActFor = 1f, _skyWind = 0.3f, _skyStrike = 0.5f;

        /// <summary>The hunter that steers it, or null.</summary>
        internal SkyHunter SkyBrain { get { return _sky; } }
        internal bool SkyWinged { get { return _flies && !_dead && Ready && !PartBroken(PartEffect.Grounded); } }
        internal float SkyGround { get { return _airGround; } }
        internal float SkyYaw { get { return _yaw; } }
        internal Vector3 SkyMouth { get { return CRig != null && CRig.MouthPoint != null ? CRig.MouthPoint.position : ChestPosition; } }

        /// <summary>Hands the body to a hunter of the sky. False when it cannot fly.</summary>
        internal bool SkyTake(SkyHunter by)
        {
            if (!SkyWinged || by == null) return false;
            CancelAttack();
            ReleaseTokens();
            _sky = by;
            if (!_flying) TakeOff();
            _flying = true;
            _landing = _crashing = false;
            return true;
        }

        /// <summary>It means him from now on.</summary>
        internal void SkyAnger(CharacterBase t)
        {
            Provoked = true;
            Target = t;
            if (Mode != CreatureMode.Hunt) SetMode(CreatureMode.Hunt);
        }

        /// <summary>It is up in the air now.</summary>
        internal bool InSky { get { return _flying && _altitude > 2.5f; } }

        /// <summary>Its own brain wakes again.</summary>
        internal void SkyLeave(bool home)
        {
            _sky = null;
            _skyActT = -1f;
            if (_dead) return;
            _airAttacks = 0;
            Provoked = false;
            if (home) SetMode(CreatureMode.Return);
        }

        /// <summary>Plays one action over its flight.</summary>
        internal void SkyAct(CreatureAction a, float seconds, float windup, float strike)
        {
            _skyAct = a;
            _skyActT = 0f;
            _skyActFor = Mathf.Max(0.1f, seconds);
            _skyWind = windup;
            _skyStrike = strike;
        }

        internal bool SkyActs { get { return _skyActT >= 0f; } }
        /// <summary>1 seen, 0 gone (a dive out of the night).</summary>
        internal void SkyFade(float k) { if (CRig != null) CRig.SetVisibility(Mathf.Clamp01(k), Health != null ? Health.SurfaceTint : Color.white); }
        internal void SkyGlow(float g) { _glow = g; }

        /// <summary>One frame of its flight: towards a speed, turned to a heading, never into the ground.</summary>
        internal void SkyMove(Vector3 want, float yaw, float gain, float turn, float low, float dt)
        {
            Vector3 pos = transform.position;
            _airTimer -= dt;
            if (_airTimer <= 0f)
            {
                _airTimer = 0.15f;
                RaycastHit hit;
                if (Physics.Raycast(pos + Vector3.up * 2f, Vector3.down, out hit, 500f, GroundMask, QueryTriggerInteraction.Ignore)) _airGround = hit.point.y;
                Vector3 fwd = _vel.sqrMagnitude > 1f ? _vel.normalized : MathUtil.DirFromYaw(_yaw);
                _climb = Physics.Raycast(pos, fwd, 10f + Radius, GroundMask, QueryTriggerInteraction.Ignore) ? 1f : Mathf.MoveTowards(_climb, 0f, 0.5f);
            }
            if (_climb > 0f) want.y = Mathf.Max(want.y, 12f * _climb);
            _vel = Vector3.MoveTowards(_vel, want, gain * dt);
            pos += _vel * dt + PushStep(pos, dt);
            float floor = _airGround + low;
            if (pos.y < floor)
            {
                pos.y = Mathf.Lerp(pos.y, floor, MathUtil.Damp(9f, dt));
                if (_vel.y < 0f) _vel.y = 0f;
            }
            _altitude = Mathf.Max(0f, pos.y - _airGround);
            float was = _yaw;
            _yaw = Mathf.MoveTowardsAngle(_yaw, yaw, turn * dt);
            _yawRate = Mathf.DeltaAngle(was, _yaw) / Mathf.Max(0.0001f, dt);
            transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, _yaw, 0f));
        }

        /// <summary>One frame under a hunter. True when it took the frame.</summary>
        private bool SkyFrame(float dt, float playerDist)
        {
            if (_sky == null) return false;
            if (_skyActT >= 0f)
            {
                _skyActT += dt;
                if (_skyActT >= _skyActFor) _skyActT = -1f;
            }
            _sky.Step(dt);
            if (_sky != null || !_dead) Animate(dt, playerDist);
            return true;
        }

        /// <summary>A blow that would land it makes it tumble while a hunter steers it. True when that was done.</summary>
        private bool SkyTumble(float seconds)
        {
            if (_sky == null) return false;
            _sky.Tumble(seconds);
            return true;
        }

        /// <summary>A hit of the hunter on him, through the same door as every creature blow (guard, parry, armour).</summary>
        internal bool SkyDeal(CharacterBase t, float damage, DamageType type, DamageFlags flags, float force, Vector3 from)
        {
            if (t == null || t.IsDead) return false;
            Vector3 dir = MathUtil.Flat(t.transform.position - from);
            if (dir.sqrMagnitude < 1e-4f) dir = MathUtil.DirFromYaw(_yaw);
            float raw = t.IsPlayer ? CreatureBrainLogic.CapHit(damage, t.Health.MaxHealth, (int)Settings.Difficulty, CombatDirector.PlayerDamageTaken) : damage;
            DamageInfo info = DamageInfo.Make(raw, t.ChestPosition, dir.normalized, gameObject, type);
            info.Force = force;
            info.Flags = flags;
            info.Poise = raw * 0.5f;
            t.Health.TakeDamage(info);
            if (t.Health.LastBlocked) return false;
            if (Game.Fx != null) Game.Fx.CreatureHit(t.ChestPosition, -dir, ImpactSurface.Crystal, Health.SurfaceTint, 5);
            return t.Health.LastApplied > 0f;
        }
    }
}
