using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Volt Dash: Malik turns into a bolt and is about 12 m further on a moment later. The way is measured before he leaves,
    /// step by step: it follows the ground (stairs and slopes included), keeps his height in the air, and ends before the first
    /// wall. Foes are struck as he passes them, and a small ring of lightning goes off where he arrives. Also here: the
    /// tug of Null Dart's last shard, because both move a body through a world with walls.
    /// </summary>
    public sealed partial class Abilities
    {
        private const float PathStep = 0.6f, StepUp = 0.62f, StepDown = 0.95f, BodyWide = 0.34f;

        private struct Pull
        {
            public CharacterBase Who;
            public Vector3 Way;
            public float Left, Speed;
        }

        private readonly List<Vector3> _dashPath = new List<Vector3>(32);
        private readonly List<CharacterBase> _dashFoes = new List<CharacterBase>(16);
        private readonly List<float> _dashAt = new List<float>(16);
        private readonly Pull[] _pulls = new Pull[4];
        private bool _dashing, _dashTookBody;
        private int _dashFrames, _dashMet;
        private float _dashTime, _dashLength, _dashDamage, _dashRing, _dashSpare, _dashBoltIn;
        private Vector3 _dashDir, _dashPut;

        /// <summary>True while Malik is a bolt.</summary>
        public bool Dashing { get { return _dashing; } }

        private static int BodyMask { get { return Layers.WorldMask | (1 << Layers.VehicleShell) | (1 << Layers.Debris); } }

        private float CrystalCooldown(int index)
        {
            float full = CrystalPowerRules.Cooldown(index, Spells[index].Cooldown, _ranks);
            if (index != CrystalPowerRules.VoltDash || _ranks.DoubleStep <= 0) return full;
            // Double Step: the first dash leaves the second one ready until the first would have recharged anyway.
            if (_dashSpare > 0f)
            {
                _dashSpare = 0f;
                return full;
            }
            _dashSpare = full;
            return CrystalPowerRules.DashAgain;
        }

        /// <summary>
        /// Walks a line over the ground in small steps and writes the points into path (the start first). It ends before a
        /// wall, a step that is too high, or, when it needs ground, where the ground ends. Past an edge it goes on level.
        /// Returns the length walked.
        /// </summary>
        private static float TracePath(List<Vector3> path, Vector3 start, Vector3 dir, float length, bool onGround, bool needsGround)
        {
            path.Clear();
            path.Add(start);
            int mask = BodyMask;
            Vector3 at = start;
            float done = 0f;
            while (done < length - 0.05f)
            {
                float step = Mathf.Min(PathStep, length - done);
                RaycastHit hit;
                // The thin ray finds a wall he already leans on, which the wide sweep does not report.
                if (Physics.Raycast(at + Vector3.up * 1.05f, dir, step + BodyWide, mask, QueryTriggerInteraction.Ignore)) break;
                if (Physics.SphereCast(at + Vector3.up * 1.05f, BodyWide, dir, out hit, step + 0.1f, mask, QueryTriggerInteraction.Ignore)) break;
                Vector3 next = at + dir * step;
                if (onGround)
                {
                    if (Physics.Raycast(next + Vector3.up * (StepUp + 0.4f), Vector3.down, out hit, StepUp + 0.4f + StepDown, mask, QueryTriggerInteraction.Ignore))
                    {
                        if (hit.point.y - at.y > StepUp) break;
                        next.y = hit.point.y + 0.03f;
                    }
                    else if (needsGround) break;
                }
                // Room for the upper body at every point (the legs are left out, or stairs would end the way).
                if (Physics.CheckCapsule(next + Vector3.up * 1f, next + Vector3.up * 1.45f, BodyWide * 0.9f, mask, QueryTriggerInteraction.Ignore)) break;
                at = next;
                done += step;
                path.Add(at);
            }
            return done;
        }

        private static Vector3 AlongPath(List<Vector3> path, float at)
        {
            if (path.Count == 1) return path[0];
            float f = Mathf.Clamp(at / PathStep, 0f, path.Count - 1f);
            int i = Mathf.Min((int)f, path.Count - 2);
            return Vector3.Lerp(path[i], path[i + 1], f - i);
        }

        private bool _dashGround;

        private bool VoltDash(PlayerController p)
        {
            if (_dashing) return false;
            if (p.InVehicle)
            {
                if (Game.Hud != null) Game.Hud.Notify("Volt Dash works on foot.", 1.5f);
                return false;
            }
            // Not from a wall, a ledge or the middle of a roll: those moves hold the body themselves.
            if (p.Climbing || p.FreeRunning || p.Entering || p.HeldPerson != null || p.HeldVehicle != null || p.Controller == null) return false;
            Vector3 fwd = Game.Cam != null ? Game.Cam.FlatForward : p.transform.forward, dir = fwd;
            Vector2 move = GInput.Move;
            if (move.sqrMagnitude > 0.12f) dir = fwd * move.y + MathUtil.RightOf(fwd) * move.x;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) return false;
            dir.Normalize();
            float length = TracePath(_dashPath, p.transform.position, dir, CrystalPowerRules.DashReach(_ranks), p.IsGroundedPublic, false);
            if (length < CrystalPowerRules.DashMin)
            {
                if (Game.Hud != null) Game.Hud.Notify("No room to dash.", 1.2f);
                return false;
            }
            PowerFx fx = Visuals;
            float scale = (Power ? 1.35f : 1f) * PowerScale;
            _dashDir = dir;
            _dashLength = length;
            _dashDamage = CrystalPowerRules.DashDamage * scale;
            _dashRing = CrystalPowerRules.DashRingDamage * scale;
            _dashTime = 0f;
            _dashFrames = 0;
            _dashMet = 0;
            _dashBoltIn = 0f;
            _dashFoes.Clear();
            _dashAt.Clear();
            Vector3 start = p.transform.position;
            _dashPut = start;
            List<CharacterBase> foes = FoesIn(start + dir * (length * 0.5f), length * 0.5f + 3f);
            for (int i = 0; i < foes.Count; i++)
            {
                Vector3 rel = foes[i].transform.position - start;
                float along = Mathf.Clamp(rel.x * dir.x + rel.z * dir.z, 0f, length);
                Vector3 seen = rel;
                seen.y -= AlongPath(_dashPath, along).y - start.y;
                if (!CrystalPowerRules.InLane(seen, dir, length, CrystalPowerRules.DashHalfWidth, WidthOf(foes[i]), 2.2f, 2.4f)) continue;
                _dashFoes.Add(foes[i]);
                _dashAt.Add(along);
            }
            if (_facet == 2) LeapPath(p, dir);
            // The body is moved here for a few frames; the walking code rests, so speed, flight and glide carry on after it.
            _dashing = true;
            _dashTookBody = p.Controller.enabled;
            _dashGround = p.IsGroundedPublic;
            p.Controller.enabled = false;
            p.enabled = false;
            if (p.Anim != null)
            {
                // Low and stretched forward, like the first step of a sprint.
                p.Anim.Travel = TravelPose.Surge;
                p.Anim.TravelBlend = 1f;
                p.Anim.TravelLean = new Vector3(34f, 0f, 0f);
                p.Anim.Grounded = true;
            }
            Vector3 chest = Vector3.up * 1.1f, end = _dashPath[_dashPath.Count - 1];
            if (Game.Fx != null)
            {
                if (p.Rig != null) Game.Fx.TravelAfterimage(p.Rig.Body, 0.35f, WarFamily.Storm);
                Game.Fx.GroundDust(start, 0.5f, 5);
            }
            fx.Glow(WarFamily.Storm, start + chest, 2.4f, 0.4f, 0.2f);
            for (int i = 0; i < (PowerFx.Calm ? 1 : 3); i++) fx.Bolt(start + chest + Random.insideUnitSphere * 0.4f, end + chest + Random.insideUnitSphere * 0.4f, i == 0 ? 0.16f : 0.07f, 0.24f);
            return true;
        }

        private void TickDash(PlayerController p, float dt)
        {
            if (_dashSpare > 0f) _dashSpare -= Time.unscaledDeltaTime;
            TickPulls(dt);
            if (!_dashing) return;
            // Someone else moved him (a scene, a respawn): the dash is over and must not drag him back.
            bool broken = p.IsDead || p.IsRagdolled || p.InVehicle || !Game.IsPlaying || (p.transform.position - _dashPut).sqrMagnitude > 1f;
            _dashTime += dt * _dashPace;
            _dashFrames++;
            float k = CrystalPowerRules.DashEase(_dashTime / CrystalPowerRules.DashSeconds), gone = k * _dashLength;
            if (!broken)
            {
                _dashPut = AlongPath(_dashPath, gone);
                p.transform.position = _dashPut;
            }
            for (int i = 0; i < _dashFoes.Count; i++)
            {
                CharacterBase c = _dashFoes[i];
                if (c == null || _dashAt[i] > gone + 0.5f) continue;
                _dashFoes[i] = null;
                if (!CanHurt(c)) continue;
                _dashMet++;
                Vector3 at = c.ChestPosition;
                Visuals.Bolt(p.ChestPosition, at, 0.08f, 0.22f);
                if (Game.Fx != null) Game.Fx.CrystalBurst(at, PowerFx.LightOf(WarFamily.Storm), PowerFx.Calm ? 4 : 12, 2.5f);
                Hurt(c, _dashDamage, at, _dashDir, DamageType.Power, 4f, CrystalPowerRules.VoltDash);
                Jolt(c, 0.7f);
            }
            _dashBoltIn -= dt;
            if (!broken && _dashBoltIn <= 0f && !PowerFx.Calm)
            {
                _dashBoltIn = 0.045f;
                if (Game.Fx != null && p.Rig != null) Game.Fx.TravelAfterimage(p.Rig.Body, 0.28f, WarFamily.Storm);
            }
            if (!broken && (_dashTime < CrystalPowerRules.DashSeconds || _dashFrames < 3)) return;
            EndDash(p, broken);
        }

        private void EndDash(PlayerController p, bool broken)
        {
            _dashing = false;
            p.enabled = true;
            if (p.Controller != null && _dashTookBody && !p.IsRagdolled && !p.InVehicle && !p.IsDead) p.Controller.enabled = true;
            Physics.SyncTransforms();
            // Feet on the ground at once: without this he hung in the falling pose for a moment, arms in the air.
            if (!broken && _dashGround && p.Controller != null && p.Controller.enabled) p.Controller.Move(Vector3.down * 0.3f);
            float back = CrystalPowerRules.DashRefund(_ranks, _dashMet);
            if (back > 0f) AddEnergy(back);
            _dashFoes.Clear();
            _dashAt.Clear();
            if (broken) return;
            Vector3 feet = p.transform.position, chest = feet + Vector3.up * 1.1f;
            PowerFx fx = Visuals;
            fx.Glow(WarFamily.Storm, chest, 0.6f, 3.2f, 0.22f);
            int bolts = PowerFx.Calm ? 3 : 7;
            for (int i = 0; i < bolts; i++)
            {
                float a = (i + Random.value * 0.6f) * Mathf.PI * 2f / bolts;
                fx.Bolt(chest, feet + new Vector3(Mathf.Sin(a), 0.05f, Mathf.Cos(a)) * (CrystalPowerRules.DashRingRadius * Random.Range(0.7f, 1f)), 0.06f, 0.26f);
            }
            if (p.IsGroundedPublic) fx.Grow(WarFamily.Storm, true, feet - Vector3.up * 0.05f, Quaternion.Euler(0f, Random.value * 360f, 0f), 0.7f, 0.06f, 0.12f, 0.22f);
            if (Game.Fx != null)
            {
                Game.Fx.TravelLanding(feet, 0.35f);
                Game.Fx.Flash(chest, PowerFx.LightOf(WarFamily.Storm), 4f, 10f, 0.2f);
            }
            PowerSounds.At(PowerSounds.Clip.DashRing, chest, 0.8f, Random.Range(0.96f, 1.05f));
            if (Game.Cam != null) Game.Cam.Shake(0.14f);
            Pad.Rumble(0.5f, 0.7f, 0.14f);
            List<CharacterBase> foes = FoesIn(chest, CrystalPowerRules.DashRingRadius);
            for (int i = foes.Count - 1; i >= 0; i--)
            {
                CharacterBase c = foes[i];
                if (!Reaches(chest, c)) continue;
                Vector3 away = MathUtil.Flat(c.transform.position - feet);
                Hurt(c, _dashRing, c.ChestPosition, away.sqrMagnitude > 0.01f ? away : _dashDir, DamageType.Power, 3f, CrystalPowerRules.VoltDash);
                Jolt(c, 0.5f);
            }
        }

        // ================================================================== the tug of the Null Dart

        /// <summary>Pulls a normal foe a step toward Malik. Bosses, riders and people on the ground stay where they are.</summary>
        private void Tug(CharacterBase c)
        {
            PlayerController p = Game.Player;
            if (p == null || !CanHurt(c) || Heavyweight(c) || c.InVehicle || c.IsRagdolled) return;
            Vector3 to = MathUtil.Flat(p.transform.position - c.transform.position);
            float way = CrystalPowerRules.TugDistance(_ranks, to.magnitude);
            if (way < 0.1f) return;
            Jolt(c, 0.5f);
            for (int i = 0; i < _pulls.Length; i++)
            {
                if (_pulls[i].Who != null && _pulls[i].Who != c) continue;
                _pulls[i] = new Pull { Who = c, Way = to.normalized, Left = way, Speed = way / 0.16f };
                return;
            }
        }

        private void TickPulls(float dt)
        {
            for (int i = 0; i < _pulls.Length; i++)
            {
                Pull t = _pulls[i];
                if (t.Who == null) continue;
                float step = Mathf.Min(t.Left, t.Speed * dt);
                bool stop = t.Who.IsDead || t.Who.IsRagdolled || t.Who.InVehicle;
                Vector3 feet = t.Who.transform.position;
                RaycastHit hit;
                if (!stop && Physics.SphereCast(feet + Vector3.up * 1f, 0.3f, t.Way, out hit, step + 0.15f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) stop = true;
                if (!stop)
                {
                    t.Who.transform.position = feet + t.Way * step;
                    t.Left -= step;
                }
                if (stop || t.Left <= 0.01f) t.Who = null;
                _pulls[i] = t;
            }
        }
    }
}
