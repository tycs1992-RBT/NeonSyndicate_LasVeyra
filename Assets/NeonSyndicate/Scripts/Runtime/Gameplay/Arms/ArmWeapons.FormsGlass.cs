using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The newer Glass forms. Bow: it draws while the button is held and looses one arrow, which pierces at full draw; in the
    /// off hand five arrows of ice rain on one place. Fans: both fly out in a curve and come home; in the off hand a mirror
    /// pair circles him and turns every bolt back for a moment.
    /// </summary>
    public sealed partial class ArmWeapons
    {
        // ------------------------------------------------------------------ bow

        private void PressBow(PlayerController p)
        {
            Begin(Move.Own, p, CameraYaw(p));
            _charge = 0f;
            ArmSounds.Play(ArmSounds.Clip.ShieldUp, p.ChestPosition, 0.45f, 1.5f);
        }

        /// <summary>The fullest draw his crystal energy pays for.</summary>
        private float BowAffordable()
        {
            if (_free || RelicMods.FarFree || Game.Abilities == null) return 1f;
            float energy = Game.Abilities.Energy / Mathf.Max(0.05f, SkillMods.PowerCost * LootGauntlets.FarCost(_kind)), least = FormMoveRules.ArrowCost(0f);
            return Mathf.Clamp01((energy - least) / (FormMoveRules.ArrowCost(1f) - least));
        }

        private void TickBow(PlayerController p, LookArms look, float dt)
        {
            Brake(p, 0.45f, dt);
            if (_ownStep == 1)
            {
                if (_t > 0.24f) StopMove(p);
                return;
            }
            _wantYaw = GiftYaw(p);
            bool held = _held && _gift <= 0f;
            if (held) _charge = Mathf.Min(FormMoveRules.Draw(_t * LootGauntlets.ChargeSpeed(_kind)), Mathf.Max(0f, BowAffordable()));
            if (look != null) look.Charge = Mathf.Max(0.08f, _charge);
            if (_charge > 0.98f && !_struck)
            {
                // Full draw: a clear beat, so nobody has to count.
                _struck = true;
                if (look != null) look.Kick(0.6f);
                ArmSounds.Play(ArmSounds.Clip.Tick, p.ChestPosition, 0.9f, 1.6f);
                Pad.Rumble(0.2f, 0.7f, 0.10f);
            }
            if ((!held && _t > FormMoveRules.DrawFrom) || _t > 4.8f) Loose(p, look);
        }

        private void Loose(PlayerController p, LookArms look)
        {
            float draw = _charge;
            PayFar(FormMoveRules.ArrowCost(draw));
            Cool(_kind, FormMoveRules.ArrowWait(draw));
            _ownStep = 1;
            _t = 0f;
            Vector3 from = look != null ? look.Fist(false) : p.ChestPosition + p.transform.forward * 0.6f;
            Vector3 eye = Game.Cam != null ? Game.Cam.transform.position : p.ChestPosition, look3 = Game.Cam != null ? Game.Cam.transform.forward : p.transform.forward;
            CharacterBase target = InSight(p, eye, look3, draw > 0.3f ? 8f : 6.5f);
            if (target != null && (target.ChestPosition - from).magnitude > FormMoveRules.ArrowRange) target = null;
            Vector3 way = target != null ? (target.ChestPosition - from).normalized : (p.AimPoint - from).normalized;
            if (way.sqrMagnitude < 0.5f) way = p.transform.forward;
            BattleHooks.RaiseSwung(_kind, GauntletHit.Far, from + way * FormMoveRules.ArrowRange, 0.7f);
            Flyer f = Take(p, _kind, BodyArrow);
            if (f != null)
            {
                f.At = from;
                f.Way = way;
                f.Speed = FormMoveRules.ArrowSpeed;
                f.Range = FormMoveRules.ArrowRange;
                f.Half = 0.3f;
                f.Damage = FormMoveRules.ArrowDamage(draw);
                f.Poise = 20f + 40f * draw;
                f.Pierce = FormMoveRules.Pierces(draw);
                if (f.Body != null) f.Body.transform.SetPositionAndRotation(from, Quaternion.LookRotation(way));
                // The arrow alone is a thin line at ten metres: it flies in a lance of its family's light.
                f.Bolt = BattleFx.Bolt(WarFamily.Glass, 0.75f + 0.6f * draw);
                if (f.Bolt != null) f.Bolt.transform.SetPositionAndRotation(from, Quaternion.LookRotation(way));
            }
            if (look != null) { look.Charge = 0f; look.Kick(1f); }
            ArmSounds.Form(_kind, 2, from, 0.6f + 0.4f * draw);
            Jolt(0.08f + 0.22f * draw, 0.2f + 0.4f * draw, 0.5f, 0.1f);
            if (Game.Fx != null && !Calm && draw > 0.9f) Game.Fx.Flash(from, LookPower.Light("glass"), 2.5f, 6f, 0.1f);
            Alarm(p);
            if (f != null && f.Pierce && LootGauntlets.Named(ArmKind.GlassBow)) RaiseIce(p, way);
        }

        private void FlyArrow(PlayerController p, Flyer f, float dt)
        {
            float step = Mathf.Min(f.Range - f.Gone, f.Speed * dt);
            RaycastHit wall;
            bool stopped = step <= 0.001f;
            Vector3 from = f.At, to = f.At + f.Way * step;
            if (!stopped && Physics.SphereCast(f.At, 0.06f, f.Way, out wall, step, Layers.WorldMask, QueryTriggerInteraction.Ignore))
            {
                to = wall.point;
                stopped = true;
            }
            List<CharacterBase> foes = Passed(p, f, from, to);
            for (int i = 0; i < foes.Count; i++)
            {
                CharacterBase c = foes[i];
                f.Hit.Add(c);
                Late(p, c, f.Kind, f.Damage, f.Way, DamageType.Power, f.Poise, false, f.Weak);
                ArmSounds.Play(ArmSounds.Clip.ShieldHit, c.ChestPosition, 0.8f, 1.35f);
                if (Game.Fx != null) Game.Fx.GlassBurst(c.ChestPosition, LookPower.Light("glass"), Calm ? 3 : 9);
                if (f.Pierce) continue;
                to = c.ChestPosition;
                stopped = true;
                break;
            }
            f.At = to;
            f.Gone += step;
            if (stopped)
            {
                if (Game.Fx != null) Game.Fx.GlassBurst(f.At, LookPower.Light("glass"), Calm ? 3 : 8);
                End(f);
                return;
            }
            if (f.Body != null) f.Body.transform.SetPositionAndRotation(f.At, Quaternion.LookRotation(f.Way));
            if (f.Bolt != null) f.Bolt.transform.SetPositionAndRotation(f.At, Quaternion.LookRotation(f.Way));
        }

        /// <summary>The special: five arrows of ice come down on the place of the target, the first in its middle.</summary>
        private void GlassRain(PlayerController p)
        {
            Vector3 ahead = Quaternion.Euler(0f, _wantYaw, 0f) * Vector3.forward, place;
            if (Fair(_aimed)) place = _aimed.transform.position;
            else
            {
                place = p.AimPoint;
                Vector3 to = Flat(place - p.transform.position);
                if (to.magnitude > _row.Reach || Vector3.Dot(to, ahead) < 0f) place = p.transform.position + ahead * 8f;
            }
            place = PedManager.Ground(place + Vector3.up * 0.8f);
            if (_echoing) place = _rainPlace;
            _rainPlace = place;
            // Where the rain will fall: frost on the floor, never a ring.
            BattleFx.Trace(WarFamily.Glass, place, ahead, 2.2f);
            for (int i = 0; i < 5; i++)
            {
                Vector3 off = i == 0 ? Vector3.zero : Quaternion.Euler(0f, i * 90f + 35f, 0f) * Vector3.forward * 1.5f;
                Add(new Job
                {
                    At = Time.time + 0.30f + i * 0.09f, Kind = _kind, Point = place + off, Damage = _row.Damage * (i == 0 ? 1.6f : 1f), Poise = _row.Poise,
                    Radius = 1.35f, Weak = _weak, Special = true
                });
            }
            LookArms look = LookArms.Of(p);
            BattleFx.Shards(WarFamily.Glass, look != null ? look.Fist(true) : p.ChestPosition, Vector3.up, 26f, 0.12f, 0.5f, 0.4f, Calm ? 3 : 5);
            ArmSounds.Form(_kind, 3, p.ChestPosition, 0.9f);
            Boom(p, 1, WarFamily.Glass);
        }

        // ------------------------------------------------------------------ fans

        private void PressFans(PlayerController p)
        {
            PayFar(_far.Cost);
            Cool(_kind, _far.Wait);
            CharacterBase target = Best(p, _far.Reach, 70f);
            Begin(Move.Own, p, target != null ? YawTo(p, target) : CameraYaw(p));
        }

        private void TickFans(PlayerController p, LookArms look, float dt)
        {
            Swing(p, MeleeAnim.SpinSlash, false, _t / _far.Whole, 0.26f, 0.30f);
            Brake(p, 0.5f, dt);
            if (_ownStep == 0 && _t >= _far.At)
            {
                _ownStep = 1;
                Vector3 ahead = Quaternion.Euler(0f, _wantYaw, 0f) * Vector3.forward, from = p.ChestPosition + ahead * 0.5f;
                RaycastHit wall;
                float reach = Physics.Raycast(from, ahead, out wall, _far.Reach + 0.6f, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? Mathf.Max(1.5f, wall.distance - 0.6f) : _far.Reach;
                // The two mirror fans of Mirage Wings throw as well: a pair to each side, at half strength.
                int most = TakeMirage() ? 6 : 2;
                for (int i = 0; i < most; i++)
                {
                    Flyer f = Take(p, _kind, BodyFan);
                    if (f == null) break;
                    Vector3 to = i < 2 ? ahead : Quaternion.Euler(0f, i < 4 ? 40f : -40f, 0f) * ahead;
                    if (i >= 2) f.Weak *= 0.5f;
                    // Only his own pair comes back into his hands.
                    f.Pierce = i < 2;
                    f.From = from;
                    f.At = from;
                    f.Ahead = to;
                    f.Right = Vector3.Cross(Vector3.up, to);
                    f.Side = (i & 1) == 0 ? 1f : -1f;
                    f.Range = reach;
                    f.Half = 0.9f;
                    f.Damage = _far.Damage;
                    f.Poise = _far.Poise;
                }
                if (look != null) look.Kick(1f);
                ArmSounds.Form(_kind, 2, from, 0.85f);
                if (LootGauntlets.Named(ArmKind.GlassFans)) SetMirage(p);
            }
            if (_t >= _far.Whole) StopMove(p);
        }

        private void FlyFan(PlayerController p, Flyer f, float dt)
        {
            float share = f.Age / FormMoveRules.FanSeconds;
            Vector3 home = p.ChestPosition + p.transform.forward * 0.3f;
            if (share >= 1f)
            {
                End(f);
                if (f.Side > 0f && f.Pierce)
                {
                    ArmSounds.Play(ArmSounds.Clip.Catch, home, 0.7f, 1.2f);
                    Pad.Rumble(0.2f, 0.5f, 0.08f);
                    LookArms look = LookArms.Of(p);
                    if (look != null) look.Kick(0.8f);
                }
                return;
            }
            // Each half of the round may cut everybody once.
            if (f.Phase == 0 && share >= 0.5f)
            {
                f.Phase = 2;
                f.Hit.Clear();
            }
            Vector2 on = FormMoveRules.FanPoint(share, f.Side, f.Range);
            Vector3 to = f.From + f.Right * on.x + f.Ahead * on.y;
            float back = Mathf.SmoothStep(0f, 1f, (share - 0.6f) / 0.4f);
            to = Vector3.Lerp(to, home, back);
            Vector3 from = f.At;
            if (Physics.Linecast(from, to, Layers.WorldMask, QueryTriggerInteraction.Ignore))
            {
                Shatter(from);
                End(f);
                return;
            }
            List<CharacterBase> foes = Passed(p, f, from, to);
            for (int i = 0; i < foes.Count; i++)
            {
                CharacterBase c = foes[i];
                f.Hit.Add(c);
                Late(p, c, f.Kind, f.Damage, to - from, DamageType.Power, f.Poise, false, f.Weak);
                ArmSounds.Play(ArmSounds.Clip.ShieldHit, c.ChestPosition, 0.6f, 1.5f);
                if (Game.Fx != null) Game.Fx.GlassBurst(c.ChestPosition, LookPower.Light("glass"), Calm ? 2 : 6);
            }
            f.At = to;
            // The fan lies flat and spins about its middle.
            if (f.Body != null) f.Body.transform.SetPositionAndRotation(to, Quaternion.Euler(0f, f.Age * 1400f * f.Side % 360f, 0f) * Quaternion.Euler(90f, 0f, 0f));
        }

        /// <summary>The special: one cut all round, then two mirror fans circle him and turn every bolt back.</summary>
        private void MirrorPair(PlayerController p)
        {
            List<CharacterBase> foes = Fan(p, _row.Reach, 180f);
            for (int i = 0; i < foes.Count; i++)
            {
                Hit(p, foes[i], _kind, _row.Damage, Flat(foes[i].ChestPosition - Chest(p)), DamageType.Power, _row.Poise);
                if (Game.Fx != null) Game.Fx.GlassBurst(foes[i].ChestPosition, LookPower.Light("glass"), Calm ? 3 : 8);
            }
            _mirrorUntil = Mathf.Max(_mirrorUntil, Time.time + FormMoveRules.MirrorSeconds * (_echoing ? 0.5f : 1f));
            Arc(p, true, 0.3f, 1.6f);
            Arc(p, false, 0.3f, 1.6f);
            ArmSounds.Form(_kind, 3, p.ChestPosition, 1f);
            Boom(p, foes.Count, WarFamily.Glass);
        }
    }
}
