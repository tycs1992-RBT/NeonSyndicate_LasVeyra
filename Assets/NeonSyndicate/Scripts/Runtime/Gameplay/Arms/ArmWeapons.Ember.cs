using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The Ember blade from afar: one cut that throws a wave of fire crystals along the ground. The same wave runs in the
    /// other families when a well known form ends a charged hit with it.</summary>
    public sealed partial class ArmWeapons
    {
        private readonly List<CharacterBase> _burned = new List<CharacterBase>(16);
        private float _waveLeft, _waveNext, _waveDamage, _waveWeak = 1f;
        private Vector3 _waveAt, _waveWay;
        private ArmKind _waveKind;

        private void PressEmber(PlayerController p)
        {
            PayFar(ArmRules.Cost(ArmKind.Ember, 0f, false));
            Cool(_kind, ArmRules.Cooldown(ArmKind.Ember, 0f));
            Begin(Move.Wave, p, YawTo(p, Best(p, ArmRules.WaveRange, 60f)));
            ArmSounds.Play(ArmSounds.Clip.SlashHeavy, p.ChestPosition, 0.8f);
            Alarm(p);
        }

        private void TickCut(PlayerController p, LookArms look, float dt)
        {
            const float whole = 0.46f, windup = 0.30f, active = 0.24f;
            float f = _t / whole;
            Swing(p, MeleeAnim.Overhead, false, f, windup, active);
            Brake(p, 0.5f, dt);
            if (look != null) look.Cutting = f > windup - 0.05f && f < windup + active + 0.10f;
            if (!_struck && f >= windup + active * 0.4f)
            {
                _struck = true;
                Vector3 way = Quaternion.Euler(0f, _wantYaw, 0f) * Vector3.forward;
                ThrowFire(p, _kind, p.transform.position + way * 1.2f, way, ArmRules.WaveDamage, ArmRules.WaveRange);
            }
            if (f >= 1f) StopMove(p);
        }

        // ------------------------------------------------------------------ the wave

        private void ThrowFire(PlayerController p, ArmKind kind, Vector3 from, Vector3 way, float damage, float range)
        {
            _waveKind = kind;
            _waveDamage = damage;
            // The wave keeps the strength it was thrown with, whatever he does while it runs.
            _waveWeak = _move == Move.Wave ? _weak : 1f;
            _waveWay = way;
            _waveAt = from + Vector3.up * 0.4f;
            _waveLeft = range;
            _waveNext = 0f;
            _burned.Clear();
            Jolt(0.25f, 0.5f, 0.3f, 0.15f);
            ArmSounds.Play(ArmSounds.Clip.Burn, _waveAt, 0.8f, 0.85f);
        }

        private void TickWave(PlayerController p, float dt)
        {
            if (_waveLeft <= 0f) return;
            float step = Mathf.Min(_waveLeft, ArmRules.WaveSpeed * dt);
            RaycastHit wall;
            if (Physics.Raycast(_waveAt, _waveWay, out wall, step + 0.3f, Layers.WorldMask, QueryTriggerInteraction.Ignore) && wall.normal.y < 0.6f)
            {
                _waveLeft = 0f;
                if (Game.Fx != null) Game.Fx.CrystalBurst(wall.point, LookPower.Light(ArmRules.Family(_waveKind)), 14, 3f);
                return;
            }
            _waveAt += _waveWay * step;
            _waveLeft -= step;
            _waveNext -= step;
            if (_waveNext <= 0f)
            {
                _waveNext = 1.0f;
                Vector3 ground = PedManager.Ground(_waveAt + Vector3.up * 0.5f);
                if (Mathf.Abs(ground.y + 0.4f - _waveAt.y) > 1.6f) { _waveLeft = 0f; return; }
                _waveAt.y = ground.y + 0.4f;
                float size = Mathf.Lerp(0.75f, 1.25f, _waveLeft / ArmRules.WaveRange);
                Vector3 side = Vector3.Cross(Vector3.up, _waveWay);
                LookArmFx.Rise(ground + side * Random.Range(-0.35f, 0.35f), _waveWay * 0.45f, ArmRules.Family(_waveKind), size, 0.55f);
                if (!Calm) LookArmFx.Rise(ground + side * Random.Range(-0.8f, 0.8f), _waveWay * 0.5f + side * Random.Range(-0.4f, 0.4f), ArmRules.Family(_waveKind), size * 0.6f, 0.5f);
                if (Game.Fx != null && GauntletRules.Family(_waveKind) == WarFamily.Ember) Game.Fx.FirePuff(ground + Vector3.up * 0.3f, 0.6f);
            }
            List<CharacterBase> foes = Foes(p, _waveAt + Vector3.up * 0.6f, ArmRules.WaveWidth);
            for (int i = 0; i < foes.Count; i++)
            {
                if (_burned.Contains(foes[i])) continue;
                _burned.Add(foes[i]);
                Late(p, foes[i], _waveKind, _waveDamage, _waveWay, GauntletRules.Family(_waveKind) == WarFamily.Ember ? DamageType.Fire : DamageType.Power, 20f, false, _waveWeak);
            }
        }
    }
}
