using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The Void fist: a lunge punch that throws ordinary enemies back (a wall behind them hurts once more), and on a second tap
    /// a slam that drags everybody close to its middle.
    /// </summary>
    public sealed partial class ArmWeapons
    {
        private struct Thrown
        {
            public CharacterBase Who;
            public Vector3 Last;
            public float Until;
        }

        private readonly List<Thrown> _thrown = new List<Thrown>(8);
        private float _lunge, _slamUntil;
        private Vector3 _lungeWay;

        private void PressVoid(PlayerController p)
        {
            if (_move == Move.Punch) { _queued = true; return; }
            if (_move != Move.None) return;
            if (Time.time < _slamUntil)
            {
                if (Pay(ArmRules.Cost(ArmKind.Void, 0f, true))) StartSlam(p);
                return;
            }
            if (!Ready(p, ArmKind.Void) || !Pay(ArmRules.Cost(ArmKind.Void, 0f, false))) return;
            CharacterBase target = Best(p, ArmRules.LungeLook, 55f);
            Begin(Move.Punch, p, YawTo(p, target));
            _lungeWay = Quaternion.Euler(0f, _wantYaw, 0f) * Vector3.forward;
            _lunge = ArmRules.Lunge(target != null ? Flat(target.transform.position - p.transform.position).magnitude - Girth(target) * 0.7f : 0f, target != null);
            Cool(ArmKind.Void, ArmRules.Cooldown(ArmKind.Void, 0f));
            ArmSounds.Play(ArmSounds.Clip.Lunge, p.ChestPosition, 0.8f);
            Alarm(p);
        }

        private void TickPunch(PlayerController p, float dt)
        {
            const float whole = 0.62f, from = 0.13f, to = 0.34f;
            Swing(p, MeleeAnim.Cross, false, _t / whole, 0.30f, 0.24f);
            Brake(p, 0.8f, dt);
            if (_t >= from && _lunge > 0f)
            {
                float step = Mathf.Min(_lunge, ArmRules.LungeLength / (to - from) * dt);
                Vector3 next = p.transform.position + _lungeWay * (step + 0.5f) + Vector3.up;
                // Never over an edge: the lunge ends where the ground does.
                if (p.IsGroundedPublic && !Physics.Raycast(next, Vector3.down, 3.2f, Layers.GroundMask, QueryTriggerInteraction.Ignore)) _lunge = 0f;
                else
                {
                    _lunge -= step;
                    Step(p, _lungeWay * step);
                    if (Game.Fx != null && !Calm) Game.Fx.GroundDust(p.transform.position - _lungeWay * 0.3f, 0.5f, 2);
                }
            }
            if (_t >= from && _t <= to + 0.10f) Knock(p);
            if (_t < whole && !(_queued && _t > 0.46f)) return;
            bool more = _queued;
            StopMove(p);
            _slamUntil = Time.time + ArmRules.SlamWindow;
            if (more && Pay(ArmRules.Cost(ArmKind.Void, 0f, true))) StartSlam(p);
        }

        private void Knock(PlayerController p)
        {
            List<CharacterBase> foes = Foes(p, p.ChestPosition + _lungeWay * 0.7f, 1.35f);
            for (int i = 0; i < foes.Count; i++)
            {
                CharacterBase c = foes[i];
                if (_hit.Contains(c) || !Seen(p.ChestPosition, c)) continue;
                if (Vector3.Angle(_lungeWay, Flat(c.ChestPosition - p.ChestPosition)) > 85f) continue;
                _hit.Add(c);
                bool boss = ResonanceSystem.IsBossLike(c);
                Vector3 at = c.ChestPosition;
                if (!boss)
                {
                    c.Knockdown(_lungeWay * 13f + Vector3.up * 3.6f, at, 1.9f);
                    if (_thrown.Count < 8) _thrown.Add(new Thrown { Who = c, Last = at, Until = Time.time + ArmRules.WallSeconds });
                }
                Hit(p, c, ArmKind.Void, ArmRules.PunchDamage, _lungeWay, DamageType.Melee, 120f);
                if (_struck) continue;
                _struck = true;
                _lunge = 0f;
                CombatDirector.HitStop(0.09f);
                Jolt(0.5f, 1f, 0.6f, 0.22f);
                ArmSounds.Play(ArmSounds.Clip.Punch, at, 1f, 1f, 90f);
                if (Game.Fx == null) continue;
                Game.Fx.ShadowBurst(at, LookPower.Light("void"), Calm ? 6 : 16, 1f);
                Game.Fx.RockBurst(at, new Color(0.05f, 0.04f, 0.08f), Calm ? 5 : 12, 4f);
                if (!Calm) Game.Fx.Flash(at, LookPower.Light("void"), 7f, 9f, 0.16f);
            }
        }

        /// <summary>Watches everybody who was thrown: whoever is stopped by a wall in flight is hurt once more.</summary>
        private void TickThrown(PlayerController p, float dt)
        {
            for (int i = _thrown.Count - 1; i >= 0; i--)
            {
                Thrown t = _thrown[i];
                if (t.Who == null || t.Who.IsDead || Time.time > t.Until || dt <= 0f)
                {
                    if (dt > 0f) _thrown.RemoveAt(i);
                    continue;
                }
                Vector3 at = t.Who.ChestPosition, fly = Flat(at - t.Last) / dt;
                t.Last = at;
                _thrown[i] = t;
                RaycastHit wall;
                if (fly.magnitude < 3.5f || !Physics.Raycast(at - Vector3.up * 0.1f, fly.normalized, out wall, 0.75f + fly.magnitude * dt, Layers.WorldMask, QueryTriggerInteraction.Ignore) || Mathf.Abs(wall.normal.y) > 0.5f) continue;
                _thrown.RemoveAt(i);
                Hit(p, t.Who, ArmKind.Void, ArmRules.WallDamage, -wall.normal, DamageType.Melee, 0f);
                ArmSounds.Play(ArmSounds.Clip.Wall, wall.point, 0.95f, 1f, 80f);
                Jolt(0.22f, 0.6f, 0.2f, 0.12f);
                if (Game.Hud != null) Game.Hud.CombatText("Wall hit", LookPower.Light("void"));
                if (Game.Fx == null) continue;
                Game.Fx.GroundDust(wall.point, 0.8f, 5);
                Game.Fx.RockBurst(wall.point, new Color(0.35f, 0.32f, 0.30f), Calm ? 5 : 12, 3f);
                Game.Fx.Decal(wall.point, wall.normal, Mats.Scorch, 1.3f);
            }
        }

        // ------------------------------------------------------------------ the slam

        private void StartSlam(PlayerController p)
        {
            _slamUntil = 0f;
            Begin(Move.Slam, p, _wantYaw);
            ArmSounds.Play(ArmSounds.Clip.Lunge, p.ChestPosition, 0.6f, 0.8f);
        }

        private void TickSlam(PlayerController p, float dt)
        {
            const float whole = 0.80f, hit = 0.38f;
            Swing(p, MeleeAnim.Slam, false, _t / whole, 0.42f, 0.14f);
            Brake(p, 1f, dt);
            if (!_struck && _t >= hit)
            {
                _struck = true;
                Slam(p);
            }
            if (_t >= whole) StopMove(p);
        }

        private void Slam(PlayerController p)
        {
            Vector3 ahead = Quaternion.Euler(0f, _wantYaw, 0f) * Vector3.forward;
            Vector3 centre = PedManager.Ground(p.transform.position + ahead * 1.3f + Vector3.up * 0.5f);
            if (Mathf.Abs(centre.y - p.transform.position.y) > 1.2f) centre = p.transform.position + ahead * 0.8f;
            Vector3 middle = centre + Vector3.up * 0.9f;
            List<CharacterBase> foes = Foes(p, middle, ArmRules.SlamRadius);
            for (int i = 0; i < foes.Count; i++)
            {
                CharacterBase c = foes[i];
                if (!Seen(middle, c)) continue;
                Vector3 pull = ArmRules.Pull(centre, c.transform.position);
                if (!ResonanceSystem.IsBossLike(c)) c.Knockdown(pull, c.ChestPosition, 1.4f);
                Hit(p, c, ArmKind.Void, ArmRules.SlamDamage, Flat(pull).sqrMagnitude > 0.1f ? Flat(pull) : Vector3.down, DamageType.Power, 0f);
            }
            LookPower.Burst(centre, middle, ResonanceState.Unmoored, 1.35f);
            for (int i = 0; i < (Calm ? 5 : 9); i++)
            {
                float a = i * (Calm ? 72f : 40f) + Random.Range(-10f, 10f);
                Vector3 out3 = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                LookArmFx.Rise(centre + out3 * Random.Range(1.5f, 2.3f), -out3 * 0.55f, "void", Random.Range(0.6f, 1.05f), 0.75f);
            }
            Jolt(0.7f, 1f, 0.5f, 0.32f);
            CombatDirector.HitStop(0.05f);
            ArmSounds.Play(ArmSounds.Clip.Slam, centre, 1f, 1f, 120f);
            Alarm(p);
            if (Game.Fx == null) return;
            Game.Fx.GroundDust(centre, 1.5f, Calm ? 6 : 14);
            Game.Fx.ShadowBurst(middle, LookPower.Light("void"), Calm ? 8 : 22, 1.4f);
            Game.Fx.Decal(centre + Vector3.up * 0.02f, Vector3.up, Mats.Scorch, 4.2f);
        }
    }
}
