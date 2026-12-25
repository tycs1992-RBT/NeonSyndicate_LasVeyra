using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The newer Storm forms. Whip: a lash of eight metres through everybody in its line that drags the light ones a step
    /// closer; in the off hand a ring of lightning that ties up to three. Spear: thrown, it sticks in the first enemy and
    /// comes back through whoever stands between; in the off hand a spear planted in the ground that shocks for a while.
    /// </summary>
    public sealed partial class ArmWeapons
    {
        // ------------------------------------------------------------------ whip

        private void PressWhip(PlayerController p)
        {
            PayFar(_far.Cost);
            Cool(_kind, _far.Wait);
            CharacterBase target = Best(p, _far.Reach + 0.5f, 50f);
            Begin(Move.Own, p, YawTo(p, target));
            Vector3 chest = p.ChestPosition, way = Quaternion.Euler(0f, _wantYaw, 0f) * Vector3.forward;
            if (target != null) way = (target.ChestPosition - chest).normalized;
            RaycastHit wall;
            _ownAt = Physics.Raycast(chest, way, out wall, _far.Reach, Layers.WorldMask, QueryTriggerInteraction.Ignore) ? wall.point : chest + way * _far.Reach;
            ArmSounds.Form(_kind, 2, chest, 0.8f);
        }

        private void TickWhip(PlayerController p, LookArms look, float dt)
        {
            const float from = 0.06f;
            Swing(p, MeleeAnim.SlashRight, false, _t / _far.Whole, 0.30f, 0.30f);
            Brake(p, 0.5f, dt);
            if (look != null && _t >= from)
            {
                look.LashLeft = false;
                look.LashTo = _ownAt;
                look.LashShare = Mathf.Clamp01((_t - from) / (_far.Whole - from));
                look.Cutting = _t < _far.At + 0.1f;
            }
            if (_ownStep == 0 && _t >= _far.At)
            {
                _ownStep = 1;
                Crack(p, look);
            }
            if (_t >= _far.Whole) StopMove(p);
        }

        private void Crack(PlayerController p, LookArms look)
        {
            Vector3 fist = look != null ? look.Fist(false) : p.ChestPosition, chest = p.ChestPosition;
            List<CharacterBase> foes = Foes(p, (chest + _ownAt) * 0.5f, _far.Reach * 0.5f + 2f);
            _fan.Clear();
            _fan.AddRange(foes);
            int hits = 0;
            Vector3 last = _ownAt;
            for (int i = 0; i < _fan.Count; i++)
            {
                CharacterBase c = _fan[i];
                if (Off(chest, _ownAt, c.ChestPosition) > 1.1f + Girth(c) || !Seen(chest, c)) continue;
                Vector3 to = Flat(c.transform.position - p.transform.position);
                _hit.Add(c);
                if (hits == 0 || (c.ChestPosition - chest).sqrMagnitude > (last - chest).sqrMagnitude) last = c.ChestPosition;
                Hit(p, c, _kind, _far.Damage, to, DamageType.Power, _far.Poise);
                hits++;
                BattleFx.Hit(WarFamily.Storm, c.ChestPosition, -to.normalized, 1f);
                if (c.IsDead || !LightOne(c) || Spare(p, c)) continue;
                float far = to.magnitude - 1.4f - Girth(c);
                if (far > 0.1f) Drag(c, -to.normalized * Mathf.Min(FormMoveRules.WhipDrag, far));
            }
            // A braided cable of light, never wider than 0.2 m, with a crack at its end: the old loose bolt hid the target.
            BattleFx.Cable(WarFamily.Storm, fist, _ownAt, 0.22f);
            BattleFx.FarShot(5, fist, _ownAt, 0f);
            if (LootGauntlets.Named(ArmKind.StormWhip)) Fork(p, last);
            if (look != null) look.Kick(0.9f);
            ArmSounds.Play(ArmSounds.Clip.Bolt, _ownAt, 0.7f, 1.6f, 90f);
            if (hits > 0) CombatDirector.HitStop(0.03f);
            Jolt(hits > 0 ? 0.28f : 0.12f, 0.4f, 0.6f, 0.1f);
            if (Game.Fx != null && !Calm) Game.Fx.Flash(_ownAt, LookPower.Light("storm"), 2.5f, 6f, 0.1f);
        }

        /// <summary>The special: a ring of wire and lightning around him. The three nearest are tied where they stand.</summary>
        private void WireRing(PlayerController p)
        {
            LookArms look = LookArms.Of(p);
            Vector3 middle = Chest(p), fist = look != null && !_echoing ? look.Fist(true) : middle;
            List<CharacterBase> foes = Fan(p, _row.Reach, 180f);
            for (int i = 0; i < foes.Count; i++)
            {
                CharacterBase c = foes[i];
                Hit(p, c, _kind, _row.Damage, Flat(c.ChestPosition - middle), DamageType.Power, _row.Poise);
                if (i >= 3 || c.IsDead) continue;
                Tie(c, 2.5f);
                LookArmFx.Strike(fist, c.ChestPosition, 0.11f, 0.5f);
                LookPower.Burst(c.transform.position, c.ChestPosition, ResonanceState.Stormlit, 0.6f);
            }
            // Forks that jump outward from him, not a closed ring: rings belong to the enemies' signs.
            int n = Calm ? 4 : 7;
            float r = _row.Reach * 0.85f, turn = Random.value * 360f;
            for (int i = 0; i < n; i++)
            {
                Vector3 d = Quaternion.Euler(0f, turn + i * 360f / n + Random.Range(-12f, 12f), 0f) * Vector3.forward;
                Vector3 a = middle + d * 0.5f, b = middle + d * (r * Random.Range(0.7f, 1f)) - Vector3.up * Random.Range(0.2f, 0.9f);
                LookArmFx.Strike(a, b, 0.05f, 0.3f);
            }
            Arc(p, true, 0.3f, 1.6f);
            BattleFx.Trace(WarFamily.Storm, Feet(p), p.transform.forward, _row.Reach * 0.5f);
            ArmSounds.Form(_kind, 3, middle, 1f);
            Boom(p, foes.Count, WarFamily.Storm);
        }

        // ------------------------------------------------------------------ spear

        private void PressSpear(PlayerController p)
        {
            PayFar(_far.Cost);
            Cool(_kind, _far.Wait);
            Begin(Move.Own, p, CameraYaw(p));
            CharacterBase locked = p.Combat.LockTarget;
            if (Fair(locked)) _wantYaw = YawTo(p, locked);
            CharacterBase target = InSight(p, p.ChestPosition, Quaternion.Euler(0f, _wantYaw, 0f) * Vector3.forward, 14f);
            if (target != null && (target.ChestPosition - p.ChestPosition).magnitude > _far.Reach + 4f) target = null;
            if (target != null) _wantYaw = YawTo(p, target);
            _ownWho = target;
        }

        private void TickSpear(PlayerController p, LookArms look, float dt)
        {
            Swing(p, MeleeAnim.Thrust, false, _t / _far.Whole, 0.30f, 0.30f);
            Brake(p, 0.5f, dt);
            if (_ownStep == 0 && _t >= _far.At)
            {
                _ownStep = 1;
                Vector3 ahead = Quaternion.Euler(0f, _wantYaw, 0f) * Vector3.forward, from = p.ChestPosition + ahead * 0.7f, way;
                if (Fair(_ownWho)) way = (_ownWho.ChestPosition - from).normalized;
                else
                {
                    Vector3 aim = (p.AimPoint - from).normalized;
                    way = Vector3.Dot(aim, ahead) > 0.5f ? aim : ahead;
                }
                Flyer f = Take(p, _kind, BodySpear);
                if (f != null)
                {
                    f.At = from;
                    f.Way = way;
                    f.Ahead = way;
                    f.Speed = FormMoveRules.SpearSpeed;
                    f.Range = _far.Reach;
                    f.Half = 0.55f;
                    f.Damage = _far.Damage;
                    f.Poise = _far.Poise;
                }
                if (look != null) look.Kick(1f);
                ArmSounds.Form(_kind, 2, from, 0.85f);
            }
            if (_t >= _far.Whole) StopMove(p);
        }

        private void FlySpear(PlayerController p, Flyer f, float dt)
        {
            Vector3 home = p.ChestPosition + p.transform.forward * 0.3f;
            if (f.Age > 5f) { End(f); return; }
            if (f.Phase == 1)
            {
                if (f.In != null && !f.In.IsDead) f.At = f.In.ChestPosition;
                if (Time.time >= f.Until || (f.In != null && f.In.IsDead))
                {
                    f.Phase = 2;
                    f.Hit.Clear();
                    if (f.In != null) f.Hit.Add(f.In);
                    ArmSounds.Play(ArmSounds.Clip.Throw, f.At, 0.6f, 0.8f);
                }
            }
            else
            {
                bool back = f.Phase == 2;
                if (back) f.Way = (home - f.At).normalized;
                float step = f.Speed * dt * (back ? 1.15f : 1f);
                if (back && (home - f.At).magnitude < step + 0.5f)
                {
                    End(f);
                    ArmSounds.Play(ArmSounds.Clip.Catch, home, 0.7f, 0.85f);
                    Pad.Rumble(0.2f, 0.5f, 0.08f);
                    LookArms look = LookArms.Of(p);
                    if (look != null) look.Kick(0.8f);
                    return;
                }
                RaycastHit wall;
                if (!back && Physics.SphereCast(f.At, 0.12f, f.Way, out wall, step, Layers.WorldMask, QueryTriggerInteraction.Ignore))
                {
                    f.At = wall.point - f.Way * 0.2f;
                    f.Phase = 1;
                    f.In = null;
                    f.Until = Time.time + 0.3f;
                    BattleFx.Impact(wall.point, wall.normal, WarFamily.Storm, 0.8f);
                    ArmSounds.Play(ArmSounds.Clip.Wall, wall.point, 0.7f, 1.3f, 70f);
                }
                else
                {
                    Vector3 from = f.At, to = f.At + f.Way * step;
                    List<CharacterBase> foes = Passed(p, f, from, to);
                    f.At = to;
                    f.Gone += step;
                    for (int i = 0; i < foes.Count; i++)
                    {
                        CharacterBase c = foes[i];
                        f.Hit.Add(c);
                        Late(p, c, f.Kind, back ? FormMoveRules.SpearBack : f.Damage, f.Way, DamageType.Power, back ? 20f : f.Poise, false, f.Weak);
                        if (Game.Fx != null) Game.Fx.Sparks(c.ChestPosition, -f.Way * 4f, Calm ? 4 : 10);
                        if (back) continue;
                        // It sticks in the first one it meets.
                        f.Phase = 1;
                        f.In = c;
                        f.At = c.ChestPosition;
                        f.Until = Time.time + FormMoveRules.SpearStuck;
                        LookArmFx.Strike(f.At + Vector3.up * 5f, f.At, 0.10f, 0.25f);
                        ArmSounds.Play(ArmSounds.Clip.Bolt, f.At, 0.8f, 1.2f, 90f);
                        CombatDirector.HitStop(0.04f);
                        break;
                    }
                    if (f.Phase == 0 && f.Gone >= f.Range)
                    {
                        f.Phase = 2;
                        f.Hit.Clear();
                    }
                }
            }
            // The point leads on the way out; called back it flies shaft first.
            if (f.Body != null) f.Body.transform.SetPositionAndRotation(f.At, Quaternion.FromToRotation(Vector3.left, f.Ahead));
        }

        /// <summary>The special: a spear of lightning planted in the ground. It shocks everybody near it for some seconds.</summary>
        private void StormRod(PlayerController p)
        {
            Vector3 ahead = Quaternion.Euler(0f, _wantYaw, 0f) * Vector3.forward;
            Vector3 feet = Feet(p), place = Fair(_aimed) && Flat(_aimed.transform.position - feet).magnitude < 8f ? _aimed.transform.position : feet + ahead * 3f;
            place = PedManager.Ground(place + Vector3.up * 0.8f);
            if (Mathf.Abs(place.y - feet.y) > 2f) place = feet + ahead * 1.5f;
            // The second strike of an Aftershock comes down where the spear stands already.
            if (_echoing) place = _rodPlace;
            _rodPlace = place;
            if (_rod == null)
            {
                _rod = LookArmShape.Hang(LookArmRules.SpearLoose, transform, false);
                if (_rod != null) _rod.transform.localScale = Vector3.one * (BodyScale(p) * 1.25f);
            }
            if (_rod != null)
            {
                _rod.SetActive(true);
                _rod.transform.SetPositionAndRotation(place + Vector3.up * 1.0f, Quaternion.FromToRotation(Vector3.left, Vector3.down));
            }
            _rodUntil = Time.time + FormMoveRules.RodSeconds;
            // The strike of the planting, then one shock every half second.
            Add(new Job { At = Time.time, Kind = _kind, Point = place, Damage = _row.Damage, Poise = _row.Poise, Radius = _row.Reach, Weak = _weak, Special = true });
            Add(new Job
            {
                At = Time.time + FormMoveRules.RodEvery, Every = FormMoveRules.RodEvery, Left = Mathf.RoundToInt(FormMoveRules.RodSeconds / FormMoveRules.RodEvery) - 2, Kind = _kind,
                Point = place, Damage = FormMoveRules.RodDamage, Poise = 12f, Radius = _row.Reach, Weak = _weak, Special = true
            });
            BattleFx.Trace(WarFamily.Storm, place, Flat(place - p.transform.position), _row.Reach * 0.55f);
            LookArmFx.Strike(place + Vector3.up * 9f, place, 0.2f, 0.35f);
            ArmSounds.Form(_kind, 3, place, 1f);
            if (LootGauntlets.Named(ArmKind.StormSpear)) CallNine(place);
            Boom(p, 1, WarFamily.Storm);
        }
    }
}
