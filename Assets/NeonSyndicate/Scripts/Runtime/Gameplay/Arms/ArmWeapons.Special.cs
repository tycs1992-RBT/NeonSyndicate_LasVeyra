using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The specials of the off hand: Ember a ring of fire, Storm a thunderclap that jumps on, Void the slam that drags everybody
    /// close, Glass a fan of splinters that staggers. They set off up to two marks.
    /// </summary>
    public sealed partial class ArmWeapons
    {
        private readonly List<CharacterBase> _fan = new List<CharacterBase>(16);

        private void TickSpecial(PlayerController p, LookArms look, float dt)
        {
            float f = _t / _row.Whole;
            Swing(p, _row.Anim, true, f, _row.Windup, _row.Active);
            Brake(p, 0.35f, dt);
            if (_aimed != null && !_aimed.IsDead && f < _row.Windup) _wantYaw = YawTo(p, _aimed);
            if (look != null)
            {
                look.CutLeft = true;
                look.Cutting = f > _row.Windup * 0.6f && f < _row.Windup + _row.Active + 0.12f;
            }
            if (!_struck && _t >= _row.At)
            {
                _struck = true;
                if (look != null) look.Kick(1f, true);
                StrikeSpecial(p);
                RememberStrike(p);
            }
            // After its hit it can be broken off into a dodge, a guard or the next attack.
            bool wants = Act.StrikePressed || Act.PadHeavy || Act.Dodge || ((Act.PadGuardHeld || GInput.GameMouse(1)) && _t > _row.At + 0.12f);
            if (f >= 1f || (_struck && _t > _row.At + 0.06f && wants)) StopMove(p);
        }

        /// <summary>The special strikes: its own one for a newer form, else the one of its family. The Aftershock comes through here too.</summary>
        private void StrikeSpecial(PlayerController p)
        {
            if (OwnSpecial(p)) return;
            switch (GauntletRules.Family(_kind))
            {
                case WarFamily.Ember: Flare(p); break;
                case WarFamily.Storm: Clap(p); break;
                case WarFamily.Void: Slam(p); break;
                default: Splinter(p); break;
            }
        }

        /// <summary>Everybody in front of him inside a cone (half the angle in degrees; 180 is all round), the nearest first.</summary>
        private List<CharacterBase> Fan(PlayerController p, float reach, float half)
        {
            Vector3 ahead = Quaternion.Euler(0f, _wantYaw, 0f) * Vector3.forward, at = Chest(p);
            _fan.Clear();
            List<CharacterBase> foes = Foes(p, at, reach);
            for (int i = 0; i < foes.Count; i++)
            {
                CharacterBase c = foes[i];
                Vector3 to = Flat(c.ChestPosition - at);
                if (half < 179f && to.magnitude > 1.2f && Vector3.Angle(ahead, to) > half + Mathf.Atan2(Girth(c), Mathf.Max(0.6f, to.magnitude)) * Mathf.Rad2Deg) continue;
                if (!Seen(at, c)) continue;
                int n = 0;
                while (n < _fan.Count && (_fan[n].ChestPosition - at).sqrMagnitude < (c.ChestPosition - at).sqrMagnitude) n++;
                _fan.Insert(n, c);
            }
            return _fan;
        }

        private void Flare(PlayerController p)
        {
            List<CharacterBase> foes = Fan(p, _row.Reach, 180f);
            Vector3 feet = Feet(p);
            for (int i = 0; i < foes.Count; i++) Hit(p, foes[i], _kind, _row.Damage, Flat(foes[i].ChestPosition - Chest(p)), DamageType.Fire, _row.Poise);
            int n = Calm ? 6 : 12;
            for (int i = 0; i < n; i++)
            {
                Vector3 way = Quaternion.Euler(0f, i * 360f / n + Random.Range(-8f, 8f), 0f) * Vector3.forward;
                Vector3 at = PedManager.Ground(feet + way * (_row.Reach * Random.Range(0.55f, 0.85f)) + Vector3.up * 0.6f);
                LookArmFx.Rise(at, way * 0.55f, "ember", Random.Range(0.55f, 0.95f), 0.6f);
                if (Game.Fx != null && i % 2 == 0) Game.Fx.FirePuff(at + Vector3.up * 0.35f, 0.7f);
            }
            ArmSounds.Play(ArmSounds.Clip.Burn, Chest(p), 1f, 1.1f, 90f);
            ArmSounds.Play(ArmSounds.Clip.SlashHeavy, Chest(p), 0.8f, 0.85f);
            Boom(p, foes.Count, WarFamily.Ember);
        }

        private void Clap(PlayerController p)
        {
            LookArms look = LookArms.Of(p);
            Vector3 ahead = Quaternion.Euler(0f, _wantYaw, 0f) * Vector3.forward;
            Vector3 fist = look != null && !_echoing ? look.Fist(true) : Chest(p) + ahead * 0.6f;
            List<CharacterBase> foes = Fan(p, _row.Reach, _row.Half);
            _hit.Clear();
            int most = Mathf.Min(foes.Count, 5);
            for (int i = 0; i < most; i++)
            {
                CharacterBase c = foes[i];
                _hit.Add(c);
                LookArmFx.Strike(fist, c.ChestPosition, 0.16f, 0.28f);
                Hit(p, c, _kind, _row.Damage, Flat(c.ChestPosition - fist), DamageType.Power, _row.Poise);
            }
            // The thunder jumps on from the last one.
            if (most > 0) Jump(p, _hit[most - 1], 0.35f);
            for (int i = -2; i <= 2; i++)
            {
                Vector3 way = Quaternion.Euler(0f, i * _row.Half * 0.5f, 0f) * ahead;
                if (most == 0 || Mathf.Abs(i) == 2) LookArmFx.Strike(fist, fist + way * (_row.Reach * Random.Range(0.6f, 0.95f)), 0.07f, 0.22f);
                Vector3 at = PedManager.Ground(Feet(p) + way * Random.Range(2f, 3.4f) + Vector3.up * 0.6f);
                LookArmFx.Rise(at, way * 0.35f, "storm", Random.Range(0.45f, 0.75f), 0.55f);
            }
            ArmSounds.Play(ArmSounds.Clip.BigBolt, fist, 1f, 1.18f, 120f);
            Boom(p, most, WarFamily.Storm);
        }

        private void Splinter(PlayerController p)
        {
            Vector3 ahead = Quaternion.Euler(0f, _wantYaw, 0f) * Vector3.forward;
            List<CharacterBase> foes = Fan(p, _row.Reach, _row.Half);
            for (int i = 0; i < foes.Count; i++)
            {
                CharacterBase c = foes[i];
                Hit(p, c, _kind, _row.Damage, Flat(c.ChestPosition - Chest(p)), DamageType.Power, _row.Poise);
                if (Game.Fx != null) Game.Fx.GlassBurst(c.ChestPosition, LookPower.Light("glass"), Calm ? 5 : 14);
            }
            int n = Calm ? 5 : 9;
            for (int i = 0; i < n; i++)
            {
                float turn = Mathf.Lerp(-_row.Half, _row.Half, i / (float)(n - 1));
                Vector3 way = Quaternion.Euler(0f, turn, 0f) * ahead;
                Vector3 at = PedManager.Ground(Feet(p) + way * (_row.Reach * Random.Range(0.35f, 0.8f)) + Vector3.up * 0.6f);
                LookArmFx.Rise(at, way * 0.9f, "glass", Random.Range(0.6f, 1.05f), 0.6f);
            }
            if (Game.Fx != null) Game.Fx.GlassBurst(Chest(p) + ahead * 1.2f, LookPower.Light("glass"), Calm ? 8 : 24);
            ArmSounds.Play(ArmSounds.Clip.Shatter, Chest(p) + ahead, 1f, 1.12f, 90f);
            Boom(p, foes.Count, WarFamily.Glass);
        }

        /// <summary>The weight of a special: a short stop, a jolt and one flash of its family.</summary>
        private void Boom(PlayerController p, int hits, WarFamily family)
        {
            if (hits > 0) CombatDirector.HitStop(0.07f);
            Jolt(hits > 0 ? 0.42f : 0.2f, 0.8f, 0.6f, 0.2f);
            if (Game.Fx != null && !Calm) Game.Fx.Flash(Chest(p), LookPower.Light(ArmRules.Family((ArmKind)(int)family)), 5f, 9f, 0.14f);
            Alarm(p);
        }
    }
}
