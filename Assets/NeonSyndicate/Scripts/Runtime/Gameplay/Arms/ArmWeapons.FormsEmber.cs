using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The newer Ember forms. Claws: a leap at one enemy and two rakes; in the off hand two burning turns around him.
    /// Maul: he throws himself forward and slams the ground under a crowd; in the off hand the ground bursts in a line.
    /// </summary>
    public sealed partial class ArmWeapons
    {
        // ------------------------------------------------------------------ claws

        private void PressClaws(PlayerController p)
        {
            PayFar(_far.Cost);
            Cool(_kind, _far.Wait);
            CharacterBase target = Best(p, _far.Reach, 60f);
            Begin(Move.Own, p, YawTo(p, target));
            _ownWho = target;
            _lungeWay = Quaternion.Euler(0f, _wantYaw, 0f) * Vector3.forward;
            _lunge = FormMoveRules.Leap(target != null ? Flat(target.transform.position - p.transform.position).magnitude - Girth(target) : 0f, target != null, 1.0f, _far.Reach - 1f);
            ArmSounds.Form(_kind, 2, p.ChestPosition, 0.8f);
        }

        private void TickClaws(PlayerController p, LookArms look, float dt)
        {
            Swing(p, MeleeAnim.Flurry, false, _t / _far.Whole, 0.38f, 0.44f);
            Brake(p, 0.8f, dt);
            if (_t >= 0.04f && _t < _far.At && Rush(p, (_far.Reach - 1f) / (_far.At - 0.06f), dt) && Game.Fx != null && !Calm) Game.Fx.FirePuff(p.transform.position + Vector3.up * 0.3f, 0.35f);
            if (look != null) look.Cutting = _t > _far.At - 0.06f && _t < _far.At + 0.32f;
            if (_ownStep < _far.Hits && _t >= _far.At + 0.16f * _ownStep)
            {
                _ownStep++;
                Rake(p, look, _ownStep == _far.Hits);
            }
            if (_t >= _far.Whole) StopMove(p);
        }

        /// <summary>One rake of the claws: only the one enemy he leapt at.</summary>
        private void Rake(PlayerController p, LookArms look, bool last)
        {
            CharacterBase c = _ownWho;
            if (!Fair(c) || Flat(c.transform.position - p.transform.position).magnitude > 2.3f + Girth(c)) c = Best(p, 2.2f, 80f);
            if (look != null) look.Kick(last ? 1f : 0.6f);
            ArmSounds.Form(_kind, last ? 1 : 0, p.ChestPosition + _lungeWay * 0.6f, 0.85f);
            if (c == null) return;
            _ownWho = c;
            _lunge = 0f;
            Vector3 at = c.ChestPosition;
            Hit(p, c, _kind, _far.Damage, _lungeWay, DamageType.Fire, _far.Poise);
            BattleFx.Shards(WarFamily.Ember, at, last ? -p.transform.right : p.transform.right, 6f, 0.5f, 0.45f, 0.35f, Calm ? 3 : 6);
            if (Game.Fx != null) Game.Fx.FirePuff(at, 0.6f);
            CombatDirector.HitStop(last ? 0.06f : 0.03f);
            Jolt(last ? 0.35f : 0.2f, 0.6f, 0.5f, 0.1f);
        }

        /// <summary>The special: two burning turns around him.</summary>
        private void Rend(PlayerController p)
        {
            Vector3 feet = Feet(p);
            List<CharacterBase> foes = Fan(p, _row.Reach, 180f);
            for (int i = 0; i < foes.Count; i++) Hit(p, foes[i], _kind, _row.Damage, Flat(foes[i].ChestPosition - Chest(p)), DamageType.Fire, _row.Poise);
            Arc(p, true, 0.3f, 1.6f);
            BattleFx.Trace(WarFamily.Ember, feet, p.transform.forward, _row.Reach * 0.6f);
            int n = Calm ? 4 : 8;
            for (int i = 0; i < n && Game.Fx != null; i++) Game.Fx.FirePuff(feet + Quaternion.Euler(0f, i * 360f / n, 0f) * Vector3.forward * (_row.Reach * 0.7f) + Vector3.up * 0.8f, 0.5f);
            ArmSounds.Form(_kind, 3, p.ChestPosition, 1f);
            Boom(p, foes.Count, WarFamily.Ember);
            Add(new Job { At = Time.time + 0.2f, Kind = _kind, Damage = _row.Damage, Poise = _row.Poise, Radius = _row.Reach, Weak = _weak, Point = feet, Follow = !_echoing, Special = true });
        }

        // ------------------------------------------------------------------ maul

        private void PressMaul(PlayerController p)
        {
            PayFar(_far.Cost);
            Cool(_kind, _far.Wait);
            CharacterBase target = Best(p, _far.Reach + 2f, 60f);
            Begin(Move.Own, p, YawTo(p, target));
            _lungeWay = Quaternion.Euler(0f, _wantYaw, 0f) * Vector3.forward;
            _lunge = FormMoveRules.Leap(target != null ? Flat(target.transform.position - p.transform.position).magnitude - Girth(target) : 0f, target != null, 1.6f, _far.Reach);
            ArmSounds.Form(_kind, 2, p.ChestPosition, 0.9f);
        }

        private void TickMaul(PlayerController p, LookArms look, float dt)
        {
            Swing(p, MeleeAnim.Slam, false, _t / _far.Whole, _far.At / _far.Whole * 0.92f, 0.2f);
            Brake(p, 0.8f, dt);
            if (_t >= 0.12f && _t < _far.At - 0.04f) Rush(p, _far.Reach / (_far.At - 0.16f), dt);
            if (look != null) look.Cutting = _t > _far.At - 0.16f && _t < _far.At + 0.1f;
            if (_ownStep == 0 && _t >= _far.At)
            {
                _ownStep = 1;
                Crash(p, look);
            }
            if (_t >= _far.Whole) StopMove(p);
        }

        /// <summary>The maul comes down: everybody around the place is hit and thrown off balance, the light ones off their feet.</summary>
        private void Crash(PlayerController p, LookArms look)
        {
            Vector3 centre = PedManager.Ground(p.transform.position + _lungeWay * 1.5f + Vector3.up * 0.5f);
            if (Mathf.Abs(centre.y - p.transform.position.y) > 1.2f) centre = p.transform.position + _lungeWay * 0.8f;
            Vector3 middle = centre + Vector3.up * 0.9f;
            List<CharacterBase> foes = Foes(p, middle, FormMoveRules.MaulRadius);
            _fan.Clear();
            _fan.AddRange(foes);
            for (int i = 0; i < _fan.Count; i++)
            {
                CharacterBase c = _fan[i];
                if (!Seen(middle, c)) continue;
                Vector3 away = Flat(c.transform.position - centre);
                if (LightOne(c) && !Spare(p, c)) c.Knockdown(away.normalized * 3.5f + Vector3.up * 4.2f, c.ChestPosition, 1.3f);
                Hit(p, c, _kind, _far.Damage, away.sqrMagnitude > 0.05f ? away : _lungeWay, DamageType.Fire, _far.Poise);
            }
            if (look != null) look.Kick(1f);
            LookPower.Burst(centre, middle, ResonanceState.Kindled, 1.3f);
            int n = Calm ? 5 : 9;
            for (int i = 0; i < n; i++)
            {
                Vector3 way = Quaternion.Euler(0f, i * 360f / n + Random.Range(-10f, 10f), 0f) * Vector3.forward;
                LookArmFx.Rise(PedManager.Ground(centre + way * Random.Range(1.2f, 2.6f) + Vector3.up * 0.6f), way * 0.6f, "ember", Random.Range(0.6f, 1.1f), 0.7f);
            }
            ArmSounds.Form(_kind, 1, centre, 1f);
            CombatDirector.HitStop(0.07f);
            Jolt(0.75f, 1f, 0.6f, 0.3f);
            if (LootGauntlets.Named(ArmKind.EmberMaul)) Melt(centre);
            if (Game.Fx == null) return;
            Game.Fx.CrystalDust(WarFamily.Ember, centre, 1.6f, Calm ? 6 : 14);
            Game.Fx.FirePuff(middle, 1.2f);
            Game.Fx.Decal(centre + Vector3.up * 0.02f, Vector3.up, Mats.Scorch, 4f);
        }

        /// <summary>The special: the ground bursts open in a line ahead of him, one eruption after the other.</summary>
        private void FaultLine(PlayerController p)
        {
            Vector3 ahead = Quaternion.Euler(0f, _wantYaw, 0f) * Vector3.forward;
            int bursts = Mathf.Max(2, Mathf.RoundToInt(_row.Reach / 2.2f));
            _lineHit.Clear();
            Add(new Job
            {
                At = Time.time, Every = 0.07f, Kind = _kind, Point = Feet(p) + ahead * 1.6f, Step = ahead * 2.2f, Left = bursts - 1, Damage = _row.Damage,
                Poise = _row.Poise, Radius = 1.7f, Weak = _weak, Once = true, Special = true
            });
            ArmSounds.Form(_kind, 3, p.ChestPosition, 1f);
            Boom(p, 1, WarFamily.Ember);
        }
    }
}
