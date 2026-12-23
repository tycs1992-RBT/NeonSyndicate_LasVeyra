using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The Ember blade: three burning cuts (left, right, overhead). The last one throws a wave of fire crystals.</summary>
    public sealed partial class ArmWeapons
    {
        private readonly List<CharacterBase> _burned = new List<CharacterBase>(16);
        private int _combo;
        private float _comboUntil, _waveLeft, _waveNext;
        private bool _waved;
        private Vector3 _waveAt, _waveWay;

        private void PressEmber(PlayerController p)
        {
            if (_move == Move.Slash) { _queued = true; return; }
            if (_move != Move.None) return;
            if (_combo == 0 || Time.time > _comboUntil)
            {
                if (!Ready(p, ArmKind.Ember) || !Pay(ArmRules.Cost(ArmKind.Ember, 0f, false))) return;
                _combo = 0;
                Alarm(p);
            }
            StartSlash(p);
        }

        private void StartSlash(PlayerController p)
        {
            Begin(Move.Slash, p, YawTo(p, Best(p, 4.5f, 80f)));
            _waved = false;
            ArmSounds.Play(_combo == 2 ? ArmSounds.Clip.SlashHeavy : ArmSounds.Clip.Slash, p.ChestPosition, 0.8f, _combo == 1 ? 1.08f : 1f);
        }

        private void TickSlash(PlayerController p, LookArms look, float dt)
        {
            ArmSlash s = ArmRules.Slashes[_combo];
            float f = _t / s.Seconds;
            Swing(p, s.Anim, false, f, s.Windup, s.Active);
            Brake(p, _combo == 2 ? 0.6f : 0.35f, dt);
            if (look != null) look.Cutting = f > s.Windup - 0.05f && f < s.Windup + s.Active + 0.10f;
            if (!_struck && f >= s.Windup + s.Active * 0.35f)
            {
                _struck = true;
                Cut(p, s);
            }
            if (_combo == 2 && !_waved && f >= s.Windup + s.Active * 0.8f)
            {
                _waved = true;
                ThrowFire(p);
            }
            if (f < 1f && !(_queued && f > 0.84f && _combo < 2)) return;
            bool more = _queued;
            StopMove(p);
            _combo++;
            _comboUntil = Time.time + ArmRules.ComboWindow;
            if (_combo > 2)
            {
                _combo = 0;
                Cool(ArmKind.Ember, ArmRules.Cooldown(ArmKind.Ember, 0f));
            }
            else if (more) StartSlash(p);
        }

        /// <summary>The arc of one cut: everybody in reach and in front, once.</summary>
        private void Cut(PlayerController p, ArmSlash s)
        {
            Vector3 ahead = Quaternion.Euler(0f, _wantYaw, 0f) * Vector3.forward, chest = p.ChestPosition;
            List<CharacterBase> foes = Foes(p, chest, s.Range);
            int hits = 0;
            for (int i = 0; i < foes.Count; i++)
            {
                CharacterBase c = foes[i];
                Vector3 to = Flat(c.ChestPosition - chest);
                float slack = Mathf.Atan2(Girth(c), Mathf.Max(0.3f, to.magnitude)) * Mathf.Rad2Deg;
                if (Vector3.Angle(ahead, to) > s.Arc + slack || !Seen(chest, c)) continue;
                Vector3 way = (to.normalized + p.transform.right * (_combo == 0 ? -0.5f : _combo == 1 ? 0.5f : 0f)).normalized;
                Hit(p, c, ArmKind.Ember, s.Damage, way, DamageType.Melee, s.Poise);
                Creature beast = c as Creature;
                if (beast != null && !beast.IsDead && !beast.IsBossLike) beast.DrainPoise(s.Poise * 0.5f);
                hits++;
                if (Game.Fx == null) continue;
                Game.Fx.FirePuff(c.ChestPosition, 0.55f);
                Game.Fx.CrystalBurst(c.ChestPosition, LookPower.Light("ember"), Calm ? 4 : 9, 2.4f);
            }
            if (hits == 0) return;
            CombatDirector.HitStop(_combo == 2 ? 0.07f : 0.04f);
            Jolt(_combo == 2 ? 0.32f : 0.16f, 0.4f, 0.6f, 0.12f);
            ArmSounds.Play(ArmSounds.Clip.Burn, chest + ahead, 0.55f);
        }

        // ------------------------------------------------------------------ the wave

        private void ThrowFire(PlayerController p)
        {
            _waveWay = Quaternion.Euler(0f, _wantYaw, 0f) * Vector3.forward;
            _waveAt = p.transform.position + _waveWay * 1.2f + Vector3.up * 0.4f;
            _waveLeft = ArmRules.WaveRange;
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
                if (Game.Fx != null) Game.Fx.CrystalBurst(wall.point, LookPower.Light("ember"), 14, 3f);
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
                LookArmFx.Rise(ground + side * Random.Range(-0.35f, 0.35f), _waveWay * 0.45f, "ember", size, 0.55f);
                if (!Calm) LookArmFx.Rise(ground + side * Random.Range(-0.8f, 0.8f), _waveWay * 0.5f + side * Random.Range(-0.4f, 0.4f), "ember", size * 0.6f, 0.5f);
                if (Game.Fx != null) Game.Fx.FirePuff(ground + Vector3.up * 0.3f, 0.6f);
            }
            List<CharacterBase> foes = Foes(p, _waveAt + Vector3.up * 0.6f, ArmRules.WaveWidth);
            for (int i = 0; i < foes.Count; i++)
            {
                if (_burned.Contains(foes[i])) continue;
                _burned.Add(foes[i]);
                Hit(p, foes[i], ArmKind.Ember, ArmRules.WaveDamage, _waveWay, DamageType.Fire, 0f);
            }
        }
    }
}
