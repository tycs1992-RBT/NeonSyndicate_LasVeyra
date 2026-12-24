using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The newer Void forms. Scythe: a wide low crescent that runs along the ground through everybody; in the off hand a
    /// reaping pull that drags a crowd to him. Hook: the chain flies out and brings an ordinary enemy to Malik, or Malik to a
    /// big one or to the wall he aims at; in the off hand it throws the caught enemy down on the others.
    /// </summary>
    public sealed partial class ArmWeapons
    {
        // ------------------------------------------------------------------ scythe

        private void PressScythe(PlayerController p)
        {
            PayFar(_far.Cost);
            Cool(_kind, _far.Wait);
            Begin(Move.Own, p, YawTo(p, Best(p, _far.Reach, 60f)));
            ArmSounds.Form(_kind, 2, p.ChestPosition, 0.85f);
        }

        private void TickScythe(PlayerController p, LookArms look, float dt)
        {
            Swing(p, MeleeAnim.SlashRight, false, _t / _far.Whole, 0.34f, 0.30f);
            Brake(p, 0.5f, dt);
            if (look != null) look.Cutting = _t > _far.At - 0.1f && _t < _far.At + 0.16f;
            if (_ownStep == 0 && _t >= _far.At)
            {
                _ownStep = 1;
                Vector3 way = Quaternion.Euler(0f, _wantYaw, 0f) * Vector3.forward;
                Flyer f = Take(p, _kind, -1);
                if (f != null)
                {
                    f.At = p.transform.position + way * 1.2f + Vector3.up * 0.6f;
                    f.Way = way;
                    f.Right = Vector3.Cross(Vector3.up, way);
                    f.Speed = FormMoveRules.CrescentSpeed;
                    f.Range = _far.Reach;
                    f.Half = FormMoveRules.CrescentHalf;
                    f.Damage = _far.Damage;
                    f.Poise = _far.Poise;
                    f.Bolt = BattleFx.Bolt(WarFamily.Void, 1.4f);
                    if (f.Bolt != null) f.Bolt.transform.localScale = new Vector3(4.2f, 0.5f, 1.3f);
                    if (LootGauntlets.Named(ArmKind.VoidScythe)) Sickle(f, way, f.Range);
                }
                if (look != null) look.Kick(1f);
                Jolt(0.25f, 0.5f, 0.3f, 0.14f);
            }
            if (_t >= _far.Whole) StopMove(p);
        }

        private void FlyCrescent(PlayerController p, Flyer f, float dt)
        {
            if (f.Phase == 2 && !Homeward(p, f, dt)) return;
            float step = Mathf.Min(f.Range - f.Gone, f.Speed * dt);
            RaycastHit wall;
            if (step <= 0.001f || (Physics.Raycast(f.At, f.Way, out wall, step + 0.3f, Layers.WorldMask, QueryTriggerInteraction.Ignore) && wall.normal.y < 0.6f))
            {
                // Harrow turns at the end of its way, or at a wall, and comes back.
                if (TurnHome(p, f)) return;
                if (Game.Fx != null) Game.Fx.ShadowBurst(f.At, LookPower.Light("void"), Calm ? 5 : 12, 1f);
                End(f);
                return;
            }
            f.At += f.Way * step;
            f.Gone += step;
            f.Next -= step;
            Vector3 ground = PedManager.Ground(f.At + Vector3.up * 0.5f);
            if (Mathf.Abs(ground.y + 0.6f - f.At.y) > 1.6f)
            {
                f.At -= f.Way * step;
                if (!TurnHome(p, f)) End(f);
                return;
            }
            f.At.y = ground.y + 0.6f;
            if (f.Next <= 0f)
            {
                f.Next = 1.3f;
                f.Side = -f.Side;
                LookArmFx.Rise(ground + f.Right * (f.Side * f.Half * 0.7f), f.Way * 0.5f, "void", Random.Range(0.45f, 0.7f), 0.5f);
            }
            List<CharacterBase> foes = Foes(p, f.At, f.Half + 1.5f);
            for (int i = 0; i < foes.Count; i++)
            {
                CharacterBase c = foes[i];
                Vector3 to = c.ChestPosition - f.At;
                if (f.Hit.Contains(c) || Mathf.Abs(Vector3.Dot(to, f.Right)) > f.Half + Girth(c) || Mathf.Abs(Vector3.Dot(to, f.Way)) > 0.8f + step + Girth(c) || Mathf.Abs(to.y) > 2f) continue;
                f.Hit.Add(c);
                Late(p, c, f.Kind, f.Damage, f.Way, DamageType.Power, f.Poise, false, f.Weak);
                if (Game.Fx != null) Game.Fx.ShadowBurst(c.ChestPosition, LookPower.Light("void"), Calm ? 3 : 8, 0.7f);
            }
            if (f.Bolt != null) f.Bolt.transform.SetPositionAndRotation(f.At, Quaternion.LookRotation(f.Way));
        }

        /// <summary>The special: one turn of the scythe that reaps inward. Everybody around is cut and dragged to him.</summary>
        private void Reap(PlayerController p)
        {
            Vector3 centre = Feet(p), middle = Chest(p), ahead = Quaternion.Euler(0f, _wantYaw, 0f) * Vector3.forward;
            List<CharacterBase> foes = Fan(p, _row.Reach, 180f);
            for (int i = 0; i < foes.Count; i++)
            {
                CharacterBase c = foes[i];
                Vector3 pull = ArmRules.Pull(centre + Flat(c.transform.position - centre).normalized * 1.3f, c.transform.position);
                if (!ResonanceSystem.IsBossLike(c) && !Spare(p, c)) c.Knockdown(pull, c.ChestPosition, 1.2f);
                Hit(p, c, _kind, _row.Damage, Flat(pull).sqrMagnitude > 0.1f ? Flat(pull) : ahead, DamageType.Power, _row.Poise);
            }
            BattleFx.Inward(WarFamily.Void, middle, _row.Reach, Calm ? 8 : 18, 0.5f);
            Arc(p, true, 0.3f, 1.6f);
            BattleFx.Trace(WarFamily.Void, centre + ahead * 0.6f, ahead, _row.Reach * 0.6f);
            LookPower.Burst(centre, middle, ResonanceState.Unmoored, 1.1f);
            ArmSounds.Form(_kind, 3, middle, 1f);
            Boom(p, foes.Count, WarFamily.Void);
            if (Game.Fx != null) Game.Fx.CrystalDust(WarFamily.Void, centre, 1.4f, Calm ? 5 : 12);
        }

        // ------------------------------------------------------------------ hook

        private void PressHook(PlayerController p)
        {
            PayFar(_far.Cost);
            Cool(_kind, _far.Wait);
            Vector3 chest = p.ChestPosition, eye = Game.Cam != null ? Game.Cam.transform.position : chest;
            Vector3 look3 = Game.Cam != null ? Game.Cam.transform.forward : p.transform.forward;
            CharacterBase target = InSight(p, eye, look3, 8f);
            if (target != null && (target.ChestPosition - chest).magnitude > _far.Reach) target = null;
            if (target == null) target = Best(p, _far.Reach, 40f);
            Begin(Move.Own, p, target != null ? YawTo(p, target) : CameraYaw(p));
            _ownWho = target;
            _ownFrom = 0f;
            if (target != null)
            {
                _ownAt = target.ChestPosition;
                _ownBring = FormMoveRules.HookBrings(Girth(target), ResonanceSystem.IsBossLike(target));
            }
            else
            {
                // Nobody there: the hook goes for the wall or ledge he aims at.
                Vector3 way = (p.AimPoint - chest).normalized;
                if (Vector3.Dot(way, Quaternion.Euler(0f, _wantYaw, 0f) * Vector3.forward) < 0.3f) way = Quaternion.Euler(0f, _wantYaw, 0f) * Vector3.forward;
                RaycastHit wall;
                _ownWall = Physics.Raycast(chest, way, out wall, _far.Reach + 2f, Layers.WorldMask, QueryTriggerInteraction.Ignore) && (wall.point - chest).magnitude > 3f;
                // A hook that flies by itself never drags him to a wall.
                if (_gift > 0f) _ownWall = false;
                _ownAt = _ownWall ? wall.point : chest + way * (_far.Reach * 0.7f);
            }
            ArmSounds.Form(_kind, 2, chest, 0.85f);
        }

        private void TickHook(PlayerController p, LookArms look, float dt)
        {
            Vector3 chest = p.ChestPosition;
            Swing(p, MeleeAnim.Thrust, false, Mathf.Min(_t / 0.4f, 0.6f), 0.30f, 0.40f);
            Brake(p, 0.8f, dt);
            float share = 0f;
            if (_ownStep == 0)
            {
                // The head flies out.
                if (Fair(_ownWho)) _ownAt = _ownWho.ChestPosition;
                float fly = Mathf.Max(0.1f, (_ownAt - chest).magnitude / 45f);
                share = 0.38f * Mathf.Clamp01(_t / fly);
                if (_t >= fly) Bite(p, look);
            }
            else if (_ownStep == 1)
            {
                // The chain holds: Malik is pulled to what it bit.
                share = 0.46f;
                bool big = Fair(_ownWho);
                if (big) _ownAt = _ownWho.ChestPosition;
                Vector3 to = _ownAt - chest;
                float keep = big ? Girth(_ownWho) + 1.4f : 1.3f;
                if (to.magnitude <= keep || _t - _ownFrom > 0.9f || (!big && !_ownWall) || (_ownWho != null && !big))
                {
                    _ownStep = 2;
                    _ownFrom = _t;
                    p.AddExternalVelocity(Vector3.up * 2.5f);
                }
                else
                {
                    p.HangAt(0f);
                    Step(p, to.normalized * Mathf.Min(to.magnitude - keep + 0.05f, FormMoveRules.HookSpeed * dt));
                    if (Game.Fx != null && !Calm && p.IsGroundedPublic) Game.Fx.CrystalDust(WarFamily.Void, p.transform.position, 0.4f, 1);
                }
            }
            else
            {
                // The chain comes home.
                if (_ownBring && Fair(_ownWho)) _ownAt = _ownWho.ChestPosition;
                share = Mathf.Lerp(0.55f, 1f, (_t - _ownFrom) / 0.2f);
                if (_t - _ownFrom >= 0.2f) { StopMove(p); return; }
            }
            if (look == null) return;
            look.LashLeft = false;
            look.LashTo = _ownAt;
            look.LashShare = share;
        }

        /// <summary>The hook arrives: it hurts what it bites, and then one of the two is pulled.</summary>
        private void Bite(PlayerController p, LookArms look)
        {
            _ownFrom = _t;
            if (look != null) look.Kick(1f);
            if (!Fair(_ownWho))
            {
                _ownWho = null;
                _ownStep = _ownWall ? 1 : 2;
                if (_ownWall)
                {
                    BattleFx.Impact(_ownAt, (p.ChestPosition - _ownAt).normalized, WarFamily.Void, 0.8f);
                    ArmSounds.Play(ArmSounds.Clip.Wall, _ownAt, 0.8f, 1.3f, 70f);
                }
                return;
            }
            CharacterBase c = _ownWho;
            Vector3 to = Flat(c.transform.position - p.transform.position);
            float far = to.magnitude;
            Hit(p, c, _kind, _far.Damage, to, DamageType.Melee, _far.Poise);
            ArmSounds.Form(_kind, 1, c.ChestPosition, 0.9f);
            CombatDirector.HitStop(0.05f);
            Jolt(0.4f, 0.8f, 0.5f, 0.16f);
            if (Game.Fx != null) Game.Fx.ShadowBurst(c.ChestPosition, LookPower.Light("void"), Calm ? 5 : 12, 0.9f);
            if (_ownBring)
            {
                // An ordinary enemy comes to him and lies at his feet.
                if (far > 2.2f && !c.IsDead && !Spare(p, c)) c.Knockdown(-to.normalized * Mathf.Clamp(far * 2.4f, 5f, 22f) + Vector3.up * 3.2f, c.ChestPosition, 1.1f);
                if (LootGauntlets.Named(ArmKind.VoidHook)) BringMore(p, c);
                _ownStep = 2;
            }
            else _ownStep = _gift > 0f ? 2 : 1;
        }

        /// <summary>The special: the hook takes one enemy and throws it down among the others.</summary>
        private void ThrowDown(PlayerController p)
        {
            CharacterBase c = Fair(_aimed) && (_aimed.ChestPosition - Chest(p)).magnitude < _row.Reach + 2f ? _aimed : null;
            if (c == null)
            {
                List<CharacterBase> ahead = Fan(p, _row.Reach, _row.Half);
                if (ahead.Count > 0) c = ahead[0];
            }
            ArmSounds.Form(_kind, 3, p.ChestPosition, 1f);
            if (c == null)
            {
                Boom(p, 0, WarFamily.Void);
                return;
            }
            _offLashFrom = Time.time;
            _offLashTo = c.ChestPosition;
            // Where the others stand: there it comes down.
            Vector3 at = c.transform.position, sum = Vector3.zero;
            int others = 0;
            List<CharacterBase> near = Foes(p, c.ChestPosition, 6f);
            for (int i = 0; i < near.Count; i++)
            {
                if (near[i] == c) continue;
                sum += near[i].transform.position;
                others++;
            }
            Vector3 fall = others > 0 ? Flat(sum / others - at) : Vector3.zero;
            bool boss = ResonanceSystem.IsBossLike(c);
            Hit(p, c, _kind, _row.Damage, Vector3.down, DamageType.Melee, _row.Poise);
            if (!boss && !c.IsDead && !Spare(p, c)) c.Knockdown(Vector3.ClampMagnitude(fall * 2.2f, 9f) + Vector3.up * 5.5f, c.ChestPosition, 1.6f);
            Add(new Job
            {
                At = Time.time + (boss ? 0.05f : 0.55f), Kind = _kind, Who = c, OnWho = true, Point = at, Damage = _row.Damage * 0.7f, Poise = 90f, Radius = 3f,
                Weak = _weak, Special = true
            });
            Boom(p, 1, WarFamily.Void);
        }
    }
}
