using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The three moves a horde boss makes wholly out of its swarm and its own run: a ring of swarmers that closes on the
    /// player, swarmers it lights so they burst where they stand, and a rush down a line through its own swarm. Each has
    /// its sign on the ground in the crystal colour, and its hit is marked like every crystal attack, so the answers work.
    /// </summary>
    public sealed partial class HordeBoss
    {
        private const float HighReach = 3f;

        private void TickOwn(PlayerController p, float dt)
        {
            _t += dt;
            switch (_m.Act)
            {
                case HordeAct.CallRing: RingSign(); break;
                case HordeAct.Burst: BurstSign(); break;
                default: RideSign(p, dt); break;
            }
            if (_m == null) return;
            if (_sign - _t < HordeBossRules.LastMoment && Inside(p)) _insideAt = Time.time;
            if (_t < _sign) return;
            switch (_m.Act)
            {
                case HordeAct.CallRing: RingLands(p); break;
                case HordeAct.Burst: BurstLands(p); break;
                default: RideLeaves(); break;
            }
        }

        /// <summary>Seconds until its own move lands on the player where he stands now. Minus 1 when it has passed.</summary>
        private float OwnLeft()
        {
            if (_m == null) return -1f;
            if (_m.Act != HordeAct.Ride) return _stage == Stage.Sign ? Mathf.Max(0f, _sign - _t) : -1f;
            PlayerController p = Game.Player;
            if (p == null) return -1f;
            float along = Mathf.Clamp(Vector3.Dot(MathUtil.Flat(p.transform.position - _from), _way), 0f, Mathf.Max(1f, _len));
            float run = _live * along / Mathf.Max(1f, _len);
            return _stage == Stage.Sign ? Mathf.Max(0f, _sign - _t) + run : Mathf.Max(0f, run - _t);
        }

        /// <summary>True while the player stands where the move will land.</summary>
        private bool Inside(PlayerController p)
        {
            Vector3 at = p.transform.position;
            switch (_m.Act)
            {
                case HordeAct.CallRing:
                    return MathUtil.FlatDistance(at, _centre) < _ringR && Mathf.Abs(at.y - _centre.y) < HighReach;
                case HordeAct.Burst:
                    if (Swarm == null) return false;
                    for (int k = 0; k < _heldN; k++)
                    {
                        int i = _held[k];
                        if (i >= 0 && Swarm.BossLives(i) && MathUtil.FlatDistance(at, Swarm.Agents[i].Pos) < _m.Radius + 0.3f) return true;
                    }
                    return false;
                default:
                    return InLane(at, -1f, _len + 1f);
            }
        }

        private bool InLane(Vector3 at, float fromAlong, float toAlong)
        {
            Vector3 d = at - _from;
            if (Mathf.Abs(d.y) > HighReach) return false;
            float along = d.x * _way.x + d.z * _way.z;
            Vector3 right = MathUtil.RightOf(_way);
            float side = d.x * right.x + d.z * right.z;
            return along >= fromAlong && along <= toAlong && Mathf.Abs(side) < _m.Radius + 0.45f;
        }

        /// <summary>One hit of its own on the player, marked like every attack of the crystal fighters.</summary>
        private void Strike(PlayerController p, float strikes, Vector3 point, Vector3 way, DamageFlags flags, float force)
        {
            if (p.IsDead || p.Health == null) return;
            _own.Damage = strikes;
            _own.Hits = 1;
            float amount = BossCrystalRules.Hit(_own, _strike, p.Health.MaxHealth, (int)Settings.Difficulty, CombatDirector.PlayerDamageTaken);
            _hurt = true;
            if (p.InVehicle)
            {
                if (p.CurrentVehicle != null) p.CurrentVehicle.ApplyDamage(amount * 2f, Body.gameObject);
                return;
            }
            DamageInfo info = DamageInfo.Make(amount, point, way, Body.gameObject, DamageType.Power);
            info.Crew = true;
            info.HasFamily = true;
            info.Family = _family;
            info.Best = _m.Best;
            info.Flags = flags;
            info.Force = force;
            info.Poise = amount;
            _listening = true;
            try { p.Health.TakeDamage(info); }
            finally { _listening = false; }
        }

        /// <summary>He left the place at the very last moment with a roll: that is a Slip too.</summary>
        private void SlipCheck(PlayerController p)
        {
            if (_hurt || Time.time - _insideAt > 0.42f || p.Combat == null) return;
            _listening = true;
            try { p.Combat.SlippedOut(Body, _family); }
            finally { _listening = false; }
        }

        private void OwnOver()
        {
            if (_answered != BattleAnswer.None) Reward(_answered);
            EndMove();
        }

        // ================================================================== the ring of swarmers

        private void BeginRing(PlayerController p)
        {
            _stage = Stage.Sign;
            _crystalOn = false;
            _t = 0f;
            _hurt = false;
            _insideAt = -9f;
            _centre = p.transform.position;
            _ringR = _m.Radius;
            _heldN = 0;
            int n = _round == 0 ? _m.Bodies : Mathf.Max(3, _m.Bodies / 2);
            float turn = UnityEngine.Random.value * 360f;
            if (Swarm != null)
            {
                for (int k = 0; k < n && _heldN < MostHeld; k++)
                {
                    Vector3 dir = MathUtil.DirFromYaw(turn + k * 360f / n);
                    int i = Swarm.Add((int)_family, _centre + dir * _ringR, -dir);
                    if (i >= 0) _held[_heldN++] = i;
                }
            }
            ClearMarks();
            _marks[0] = BattleFx.Ring(_centre, _ringR, _family, _sign);
            Transform core = _look != null ? _look.Core : null;
            if (core != null) _flare = BattleFx.Flare(core, _family, Mathf.Clamp(0.5f + Wide * 0.3f, 0.6f, 1.6f), _sign);
            BattleSounds.Play(BattleSounds.Clip.TellBig, _family, _centre, 0.95f, 0.95f / _sign);
            HordeBossSounds.Play(HordeBossSounds.Clip.Call, _family, Body.ChestPosition, 1f, 1f);
            MoveBook.Teach(AnswerRules.Lesson(_m.Best));
        }

        private void RingSign()
        {
            if (Swarm == null) return;
            float k01 = Mathf.Clamp01(_t / _sign), r = Mathf.Lerp(_ringR, 1.3f, k01 * k01);
            for (int k = 0; k < _heldN; k++)
            {
                int i = _held[k];
                if (i < 0) continue;
                if (!Swarm.BossLives(i)) { _held[k] = -1; continue; }
                Vector3 d = Swarm.Agents[i].Pos - _centre;
                d.y = 0f;
                Vector3 dir = d.sqrMagnitude > 0.01f ? d.normalized : Vector3.forward;
                Swarm.BossDrag(i, _centre + dir * r, _ringR / _sign * 2.2f, 0f);
                Swarm.BossLight(i, k01);
            }
        }

        private void RingLands(PlayerController p)
        {
            ClearMarks();
            BattleFx.Ring(_family, _centre + Vector3.up * 0.15f, Vector3.up, _ringR, 0.6f, 0.3f, 0.3f, false);
            BattleFx.Impact(_centre + Vector3.up * 0.4f, Vector3.up, _family, 1.6f);
            BattleSounds.Play(BattleSounds.Clip.Bolt, _family, _centre, 0.9f, 0.8f);
            if (Swarm != null) for (int k = 0; k < _heldN; k++) if (_held[k] >= 0) Swarm.BossLight(_held[k], 0f);
            if (Inside(p))
            {
                Vector3 away = MathUtil.Flat(p.transform.position - _centre);
                Strike(p, _m.Damage, p.ChestPosition, away.sqrMagnitude > 0.01f ? away.normalized : Vector3.forward, DamageFlags.Unblockable | DamageFlags.Heavy, 6f);
            }
            else SlipCheck(p);
            _round++;
            // The Static Brood, overcharged: the ring closes a second time where he stands now.
            if (_answered == BattleAnswer.None && Changed && Tier == 2 && _round == 1)
            {
                if (_beast != null && _move >= 0) _beast.HordePose(_move);
                BeginRing(p);
                return;
            }
            OwnOver();
        }

        // ================================================================== lit swarmers

        private void BeginBurst(PlayerController p)
        {
            _stage = Stage.Sign;
            _crystalOn = false;
            _t = 0f;
            _heldN = 0;
            ClearMarks();
            if (Swarm != null)
            {
                Vector3 him = p.transform.position;
                for (int k = 0; k < _m.Bodies && k < MostMarks && _heldN < MostHeld; k++)
                {
                    int i = Swarm.BossNearest(him, 11f, _held, _heldN);
                    if (i < 0) break;
                    _marks[_heldN] = BattleFx.Ring(Swarm.Agents[i].Pos, _m.Radius, _family, _sign);
                    _held[_heldN++] = i;
                }
            }
            if (_heldN == 0)
            {
                // Nobody near him to light: it lets the move go.
                _m = _extraMove;
                EndMove();
                _rest = 0.5f;
                return;
            }
            Transform core = _look != null ? _look.Core : null;
            if (core != null) _flare = BattleFx.Flare(core, _family, Mathf.Clamp(0.5f + Wide * 0.3f, 0.6f, 1.6f), _sign);
            BattleSounds.Play(BattleSounds.Clip.Tell, _family, p.transform.position, 0.95f, 0.5f / _sign);
            HordeBossSounds.Play(HordeBossSounds.Clip.Call, _family, Body.ChestPosition, 0.9f, 1.4f);
            MoveBook.Teach(AnswerRules.Lesson(_m.Best));
        }

        private void BurstSign()
        {
            if (Swarm == null) return;
            float k01 = Mathf.Clamp01(_t / _sign);
            for (int k = 0; k < _heldN; k++)
            {
                int i = _held[k];
                if (i < 0) continue;
                if (!Swarm.BossLives(i))
                {
                    // Killed before it went off: its ring is gone.
                    _held[k] = -1;
                    if (k < MostMarks && _marks[k] != null) { _marks[k].Cancel(); _marks[k] = null; }
                    continue;
                }
                Swarm.BossDrag(i, Swarm.Agents[i].Pos, 0f, 0f);
                Swarm.BossLight(i, k01);
            }
        }

        private void BurstLands(PlayerController p)
        {
            bool hit = false;
            Vector3 from = Vector3.zero, him = p.transform.position;
            int burst = 0;
            if (Swarm != null)
            {
                for (int k = 0; k < _heldN; k++)
                {
                    int i = _held[k];
                    if (i < 0 || !Swarm.BossLives(i)) continue;
                    Vector3 at = Swarm.Agents[i].Pos;
                    if (!hit && MathUtil.FlatDistance(him, at) < _m.Radius + 0.3f && Mathf.Abs(him.y - at.y) < HighReach) { hit = true; from = at; }
                    BattleFx.Impact(at + Vector3.up * 0.5f, Vector3.up, _family, 1.3f);
                    BattleFx.Ring(_family, at + Vector3.up * 0.12f, Vector3.up, 0.3f, _m.Radius, 0.2f, 0.3f, false);
                    Swarm.BossBreak(i, Vector3.up);
                    burst++;
                }
            }
            ClearMarks();
            if (burst > 0) BattleSounds.Play(BattleSounds.Clip.Bolt, _family, him, 0.9f, 1.2f);
            if (hit)
            {
                Vector3 away = MathUtil.Flat(him - from);
                // A burst can be guarded: no flag forbids it.
                Strike(p, _m.Damage, p.ChestPosition, away.sqrMagnitude > 0.01f ? away.normalized : Vector3.forward, DamageFlags.None, 5f);
            }
            OwnOver();
        }

        // ================================================================== the rush

        private void BeginRide(PlayerController p)
        {
            _stage = Stage.Sign;
            _crystalOn = false;
            _t = 0f;
            _set = false;
            _passed = false;
            _from = Body.transform.position;
            Vector3 to = MathUtil.Flat(p.transform.position - _from);
            float far = to.magnitude;
            _way = far > 0.2f ? to / far : (_beast != null ? _beast.HordeFacing : Body.transform.forward);
            _len = Mathf.Clamp(far + 5f, 8f, _m.Reach);
            _faceWay = true;
            ClearMarks();
            _marks[0] = BattleFx.Line(_from + _way * (Wide * 0.4f), _from + _way * _len, _m.Radius * 2f, _family, _sign);
            Transform core = _look != null ? _look.Core : null;
            if (core != null) _flare = BattleFx.Flare(core, _family, Mathf.Clamp(0.5f + Wide * 0.3f, 0.6f, 1.6f), _sign);
            BattleSounds.Play(BattleSounds.Clip.TellBig, _family, Body.ChestPosition, 0.95f, 0.95f / _sign);
            MoveBook.Teach(AnswerRules.Lesson(_m.Best));
        }

        private void RideSign(PlayerController p, float dt)
        {
            if (_set) return;
            if (_t < _sign * HordeBossRules.Follow)
            {
                // It follows him at first, then it has to stand by its aim.
                Vector3 to = MathUtil.Flat(p.transform.position - _from);
                float far = to.magnitude;
                if (far > 0.2f)
                {
                    _way = Vector3.RotateTowards(_way, to / far, 420f * Mathf.Deg2Rad * dt, 0f);
                    _way.y = 0f;
                    _way.Normalize();
                    _len = Mathf.Clamp(far + 5f, 8f, _m.Reach);
                }
                if (_marks[0] != null && _marks[0].Live) _marks[0].Aim(_from + _way * (Wide * 0.4f), _from + _way * _len);
                return;
            }
            _set = true;
            _len = SafeRun(_from, _way, _len);
            if (_len < 4f)
            {
                // No room to run: it lets the move go.
                EndMove();
                _rest = 0.6f;
                return;
            }
            if (_marks[0] != null && _marks[0].Live) _marks[0].Aim(_from + _way * (Wide * 0.4f), _from + _way * _len);
        }

        /// <summary>How far it can run along a way: as far as there is ground at its height and no wall.</summary>
        private float SafeRun(Vector3 from, Vector3 way, float want)
        {
            Vector3 eye = from + Vector3.up * Mathf.Max(1f, Tall * 0.4f);
            for (float far = want; far >= 4f; far -= 1.5f)
            {
                Vector3 to = from + way * far;
                float y;
                if (!CreatureDirector.GroundAt(to, 3f, out y) || Mathf.Abs(y - from.y) > 2.5f) continue;
                Vector3 there = new Vector3(to.x, y + (eye.y - from.y), to.z);
                if (Physics.Linecast(eye, there, Layers.WorldMask, QueryTriggerInteraction.Ignore)) continue;
                return far;
            }
            return 0f;
        }

        private void RideLeaves()
        {
            if (!_set) { _set = true; _len = SafeRun(_from, _way, _len); }
            if (_len < 4f) { EndMove(); _rest = 0.6f; return; }
            _stage = Stage.Live;
            _t = 0f;
            _prev = 0f;
            _live = Mathf.Max(_m.Live, _len / 26f);
            BattleSounds.Play(BattleSounds.Clip.Bolt, _family, Body.ChestPosition, 1f, 0.7f);
        }

        private void RideLive(PlayerController p, float dt)
        {
            _t += dt;
            float k01 = Mathf.Clamp01(_t / Mathf.Max(0.05f, _live)), along = _len * k01;
            if (_beast != null) _beast.HordePlace(_from + _way * along);
            // What stands in its way is thrown ahead of it; the Mirror Matron breaks hers.
            if (Swarm != null) Swarm.BossClearLane(_from, _way, _prev - 0.5f, along + Wide + 0.5f, _m.Radius + 0.3f, Tier == 4);
            Vector3 him = p.transform.position;
            float mine = Vector3.Dot(MathUtil.Flat(him - _from), _way);
            bool lane = InLane(him, -1f, _len + 1f);
            if (lane && !_passed) _insideAt = Time.time;
            if (!_passed && lane && mine <= along + Wide + 0.4f && mine >= _prev - Wide)
            {
                _passed = true;
                // The run throws him to the side it passes on, never ahead of itself, or it would end on top of him.
                Vector3 aside = Vector3.Cross(Vector3.up, _way);
                if (Vector3.Dot(aside, him - _from) < 0f) aside = -aside;
                Strike(p, _m.Damage, p.ChestPosition - _way * 0.3f, (aside + _way * 0.35f).normalized, DamageFlags.Unblockable | DamageFlags.Heavy, 8f);
            }
            else if (!_passed && along - Wide > mine)
            {
                _passed = true;
                SlipCheck(p);
            }
            _prev = along;
            if (k01 < 1f) return;
            if (!_passed) SlipCheck(p);
            Vector3 end = _from + _way * _len;
            BattleFx.Ring(_family, end + Vector3.up * 0.15f, Vector3.up, Wide * 0.5f, Wide + 3f, 0.25f, 0.4f, false);
            if (Game.Cam != null) Game.Cam.Shake(0.35f);
            ClearMarks();
            OwnOver();
        }
    }
}
