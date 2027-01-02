using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What each swarmer does: it climbs out, runs at him, waits its turn in a turning ring, winds up so that he can see it,
    /// leaps and bites, and backs off. Only a few may bite at once (SwarmRules.BitesAtOnce). The Glass Eye throws a slow
    /// shard that can be caught, the Grasp holds his leg.
    /// </summary>
    public sealed partial class HordeSwarm
    {
        private float _nextBite;

        private struct Shard
        {
            public bool On;
            public Vector3 At, Way;
            public float Left;
            public int From;
            public GameObject Body;
            public CharacterBase For;
        }

        private const float ShardSpeed = 11f, ShardReach = 18f, ShardNear = 0.62f;
        private readonly Shard[] _shards = new Shard[6];

        private void Step(int i, PlayerController hero, float dt)
        {
            float now = Time.time;
            int kind = Agents[i].Kind;
            Agents[i].Hurt = Mathf.MoveTowards(Agents[i].Hurt, 0f, dt / 0.15f);
            if (_mind[i].Deed == SwarmDeed.Breaking)
            {
                if (!_mind[i].Asleep) { _mind[i].Asleep = true; _body[i].SwarmSleep(); }
                if (Agents[i].Dying < SwarmMesh.ThrownShare)
                {
                    // Thrown by the blow: it flies whole in a low arc, then the breaking begins where it lands.
                    Vector3 fly = Agents[i].Push;
                    fly.y = 0f;
                    Agents[i].Pos += fly * dt;
                    Agents[i].Lift = SwarmFeelRules.ThrowLift(Agents[i].Dying);
                }
                Agents[i].Dying = Mathf.Min(1f, Agents[i].Dying + dt / SwarmMesh.GoneSeconds);
                if (Agents[i].Dying >= 1f) Agents[i] = default(SwarmAgent);
                return;
            }
            Marked(i, now, dt);
            if (!_alive[i]) return;
            if (_wing[i].On)
            {
                WingStep(i, hero, now, dt);
                return;
            }
            CharacterBase p = PreyOf(i, hero);
            Vector3 him = p.transform.position, to = him - Agents[i].Pos;
            to.y = 0f;
            float dist = Mathf.Max(0f, to.magnitude - _wide);
            if (now < _mind[i].FrozenUntil)
            {
                // Solid glass: it stands where it froze.
                Agents[i].Frozen = Mathf.Clamp01((_mind[i].FrozenUntil - now) / 0.35f);
                Agents[i].Wind = 0f;
                _mind[i].Vel = Vector3.zero;
                return;
            }
            Agents[i].Frozen = 0f;
            if (now < _mind[i].FloatUntil)
            {
                Agents[i].Lift = Mathf.Lerp(Agents[i].Lift, 1f, 1f - Mathf.Exp(-5f * dt));
                Agents[i].Wind = 0f;
                Agents[i].Yaw += 40f * dt * ((i & 1) == 0 ? 1f : -1f);
                _mind[i].Vel *= Mathf.Exp(-1.5f * dt);
                Walk(i, dt, 1f);
                return;
            }
            _mind[i].T += dt;
            float share = _mind[i].Length > 0f ? Mathf.Clamp01(_mind[i].T / _mind[i].Length) : 1f;
            switch (_mind[i].Deed)
            {
                case SwarmDeed.Rise:
                    Agents[i].Rise = 1f - share;
                    Walk(i, dt, 1f);
                    Agents[i].Phase += SwarmRules.RiseSpeed * dt;
                    if (share >= 1f) { Agents[i].Rise = 0f; Do(i, SwarmDeed.Run, 0f); }
                    break;
                case SwarmDeed.Run:
                case SwarmDeed.Circle:
                case SwarmDeed.Rest:
                    Prowl(i, kind, p, him, to, dist, now, dt);
                    break;
                case SwarmDeed.Wind:
                    Agents[i].Wind = share;
                    Turn(i, to, 420f, dt);
                    _mind[i].Vel = Vector3.Lerp(_mind[i].Vel, -to.normalized * 0.5f, 1f - Mathf.Exp(-8f * dt));
                    Walk(i, dt, 1f);
                    if (!Angry || p.IsDead) { Agents[i].Wind = 0f; Do(i, SwarmDeed.Circle, 0f); break; }
                    if (share >= 1f) Leaps(i, kind, p, him, to, dist);
                    break;
                case SwarmDeed.Leap: Leaping(i, kind, p, him, share, dt); break;
                case SwarmDeed.Stun:
                    _mind[i].Vel *= Mathf.Exp(-6f * dt);
                    Walk(i, dt, 1f);
                    Settle(i, dt);
                    if (share >= 1f) { _mind[i].Next = Mathf.Max(_mind[i].Next, now + 0.5f); Do(i, SwarmDeed.Run, 0f); }
                    break;
                case SwarmDeed.Thrown: Flying(i, dt); break;
            }
        }

        private void Do(int i, SwarmDeed deed, float seconds)
        {
            _mind[i].Deed = deed;
            _mind[i].T = 0f;
            _mind[i].Length = seconds;
            _mind[i].Done = false;
            if (deed != SwarmDeed.Wind) Agents[i].Wind = 0f;
            if (deed != SwarmDeed.Leap) Agents[i].Leap = 0f;
        }

        /// <summary>Back to the ground after a leap or a throw.</summary>
        private void Settle(int i, float dt) { Agents[i].Lift = Mathf.MoveTowards(Agents[i].Lift, 0f, 5f * dt); }

        private void Turn(int i, Vector3 way, float degrees, float dt)
        {
            if (way.x * way.x + way.z * way.z < 0.0004f) return;
            Agents[i].Yaw = Mathf.MoveTowardsAngle(Agents[i].Yaw, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, degrees * dt);
        }

        private int Attacking(bool eyes)
        {
            int n = 0;
            for (int i = 0; i < Most; i++)
                if (_alive[i] && (Agents[i].Kind == (int)SwarmKind.GlassEye) == eyes && (_mind[i].Deed == SwarmDeed.Wind || _mind[i].Deed == SwarmDeed.Leap)) n++;
            return n;
        }

        /// <summary>Running at him, or circling while others have their turn.</summary>
        private void Prowl(int i, int kind, CharacterBase p, Vector3 him, Vector3 to, float dist, float now, float dt)
        {
            Settle(i, dt);
            bool eye = kind == (int)SwarmKind.GlassEye, near = dist < SwarmRules.Waits[kind] + 2.5f;
            float strikes = SwarmRules.Strikes[kind];
            bool may = Angry && !p.IsDead && !p.InVehicle && now >= _mind[i].Next && dist < strikes && dist > 0.4f && Mathf.Abs(him.y - Agents[i].Pos.y) < 2.2f;
            if (may && (eye ? Attacking(true) < 2 && FreeShard() >= 0 : MayBite(i, now)))
            {
                if (!eye) TakesBite(i, now);
                Do(i, SwarmDeed.Wind, SwarmRules.WindUp[kind]);
                return;
            }
            // The next ones in line press closer, so that the ring never looks like it politely waits.
            bool closing = Angry && !eye && now >= _mind[i].Next - 0.4f && dist > strikes * 0.8f;
            Vector3 goal = near && !closing || eye ? RingAt(him, i, kind) : him;
            if (now >= _mind[i].LookAt)
            {
                _mind[i].LookAt = now + 0.12f + 0.01f * (i & 7);
                _mind[i].Way = WayTo(Agents[i].Pos, goal, p.IsPlayer);
            }
            Vector3 left = goal - Agents[i].Pos;
            left.y = 0f;
            float speed = SwarmRules.Speed[kind] * (near ? 0.62f : 1f) * Mathf.Clamp01(left.magnitude / 0.8f);
            if (_mind[i].BurnUntil > now) speed *= 1.25f;
            _mind[i].Vel = Vector3.MoveTowards(_mind[i].Vel, _mind[i].Way * speed, SwarmRules.Push[kind] * dt);
            // The shader leans the body into its turn and forward with its speed from this.
            if (Agents[i].Hurt <= 0f) Agents[i].Push = _mind[i].Vel;
            Walk(i, dt, 1f);
            float walked = new Vector2(_mind[i].Vel.x, _mind[i].Vel.z).magnitude;
            Agents[i].Phase += (eye ? 1.1f : walked) * dt;
            Turn(i, near ? to : _mind[i].Vel, near ? 300f : 520f, dt);
        }

        private void Leaps(int i, int kind, CharacterBase p, Vector3 him, Vector3 to, float dist)
        {
            Do(i, SwarmDeed.Leap, SwarmRules.LeapTime[kind]);
            Vector3 way = dist > 0.05f ? to / dist : Vector3.forward;
            if (kind == (int)SwarmKind.GlassEye)
            {
                Throw(i, p);
                return;
            }
            // It aims at where he will be, but only a little: a step aside beats it.
            Vector3 lead = new Vector3(p.Velocity.x, 0f, p.Velocity.z) * (SwarmRules.LeapTime[kind] * 0.4f);
            Vector3 aim = him + Vector3.ClampMagnitude(lead, 0.8f) - Agents[i].Pos;
            aim.y = 0f;
            float far = Mathf.Min(Mathf.Max(0.4f, aim.magnitude - _wide) + SwarmRules.LeapPast, SwarmRules.Strikes[kind] + SwarmRules.LeapPast);
            way = aim.sqrMagnitude > 0.01f ? aim.normalized : way;
            _mind[i].From = Agents[i].Pos;
            _mind[i].To = Agents[i].Pos + way * far;
            _mind[i].Vel = way * (far / SwarmRules.LeapTime[kind]);
        }

        private void Leaping(int i, int kind, CharacterBase p, Vector3 him, float share, float dt)
        {
            Agents[i].Leap = Mathf.Max(0.01f, share);
            if (kind == (int)SwarmKind.GlassEye)
            {
                _mind[i].Vel = Vector3.zero;
                if (share >= 1f) Rests(i, kind);
                return;
            }
            Walk(i, dt, 1f);
            Agents[i].Lift = SwarmRules.LeapHeight(kind, share, Vector3.Distance(_mind[i].From, _mind[i].To));
            Turn(i, _mind[i].Vel, 720f, dt);
            if (!_mind[i].Done && share > 0.25f)
            {
                Vector3 d = him - Agents[i].Pos;
                if (Mathf.Abs(d.y) < 1.5f && d.x * d.x + d.z * d.z < (SwarmRules.BiteReach + _wide) * (SwarmRules.BiteReach + _wide))
                {
                    _mind[i].Done = true;
                    Bite(i, kind, p, d);
                    if (!_alive[i] || _mind[i].Deed != SwarmDeed.Leap) return;
                }
            }
            if (share < 1f) return;
            Agents[i].Lift = 0f;
            Rests(i, kind);
        }

        private void Rests(int i, int kind)
        {
            _mind[i].Next = Time.time + SwarmRules.Rests[kind] * UnityEngine.Random.Range(0.85f, 1.5f) * (_tier >= 4 ? 0.8f : 1f);
            _mind[i].Vel *= 0.4f;
            Do(i, SwarmDeed.Rest, 0f);
        }

        private void Bite(int i, int kind, CharacterBase p, Vector3 way)
        {
            if (p == null || p.IsDead || p.Health == null) return;
            way.y = 0f;
            DamageInfo info = DamageInfo.Make(_bite, p.ChestPosition - way.normalized * 0.25f, way.sqrMagnitude > 0.001f ? way.normalized : p.transform.forward, _body[i].gameObject, DamageType.Melee);
            info.Force = 0.4f;
            info.Flags = DamageFlags.Parryable;
            Biting = true;
            try { p.Health.TakeDamage(info); }
            finally { Biting = false; }
            if (!_alive[i]) return;
            if (p.Health.LastBlocked) return;
            SwarmFx.Bite(p.ChestPosition - way.normalized * 0.3f, kind);
            PlayerController held = p as PlayerController;
            if (kind == (int)SwarmKind.Grasp && held != null && held.Combat != null) held.Combat.Held(SwarmRules.HoldTime);
        }

        /// <summary>He parried a bite: that one breaks and the ring around him is thrown back, open to his answer.</summary>
        internal void Parried(int i)
        {
            Vector3 at = Agents[i].Pos;
            CharacterBase p = Game.Player != null ? PreyOf(i, Game.Player) : null;
            Vector3 him = p != null ? p.transform.position : at;
            Harm(i, 9999f, (WarFamily)Agents[i].Kind, at - him, 6f, true);
            for (int k = 0; k < Most; k++)
            {
                if (!_alive[k] || Agents[k].Lift > 1.4f) continue;
                Vector3 d = Agents[k].Pos - him;
                d.y = 0f;
                if (d.sqrMagnitude < 3.6f * 3.6f) Shove(k, d.normalized * 6.5f, 0.8f);
            }
        }

        // ------------------------------------------------------------------ the shard of the Glass Eye

        private int FreeShard()
        {
            for (int i = 0; i < _shards.Length; i++) if (!_shards[i].On) return i;
            return -1;
        }

        private void Throw(int from, CharacterBase p)
        {
            int s = FreeShard();
            if (s < 0) return;
            Vector3 at = Agents[from].Pos + Vector3.up * (SwarmMesh.EyeFloats + SwarmMesh.Tall[(int)SwarmKind.GlassEye] * 0.5f * Agents[from].Size), way = (p.ChestPosition - at).normalized;
            GameObject body = BattleFx.Bolt(WarFamily.Glass, 0.75f);
            if (body != null) body.transform.SetPositionAndRotation(at + way * 0.5f, Quaternion.LookRotation(way));
            _shards[s] = new Shard { On = true, For = p, At = at + way * 0.5f, Way = way, Left = ShardReach, From = from, Body = body };
        }

        private void TickShards(PlayerController hero, float dt)
        {
            for (int i = 0; i < _shards.Length; i++)
            {
                if (!_shards[i].On) continue;
                float step = ShardSpeed * dt;
                Vector3 at = _shards[i].At, way = _shards[i].Way;
                CharacterBase p = _shards[i].For != null ? _shards[i].For : hero;
                RaycastHit hit;
                bool over = false;
                if (ArmWeapons.Catches(_body[_shards[i].From], WarFamily.Glass, at, way, step, 0.15f, _bite * 1.3f)) { EndShard(i); continue; }
                if (Physics.Raycast(at, way, out hit, step, Layers.WorldMask, QueryTriggerInteraction.Ignore)) over = true;
                else if (p != null && !p.IsDead && p.Health != null)
                {
                    Vector3 chest = p.ChestPosition, d = chest - at;
                    float along = Mathf.Clamp(Vector3.Dot(d, way), 0f, step);
                    if ((at + way * along - chest).sqrMagnitude < ShardNear * ShardNear)
                    {
                        DamageInfo info = DamageInfo.Make(_bite * 1.3f, chest - way * 0.3f, way, _body[_shards[i].From].gameObject, DamageType.Power);
                        info.Crew = true;
                        info.HasFamily = true;
                        info.Family = WarFamily.Glass;
                        info.Best = BattleAnswer.Catch;
                        info.Flags = DamageFlags.Parryable;
                        info.Force = 0.5f;
                        p.Health.TakeDamage(info);
                        over = true;
                    }
                }
                _shards[i].At = at + way * step;
                _shards[i].Left -= step;
                if (_shards[i].Left <= 0f) over = true;
                if (_shards[i].Body != null) _shards[i].Body.transform.position = _shards[i].At;
                if (over)
                {
                    BattleFx.Impact(_shards[i].At, -way, WarFamily.Glass, 0.5f);
                    EndShard(i);
                }
            }
        }

        private void EndShard(int i)
        {
            if (_shards[i].Body != null) BattleFx.Return(_shards[i].Body);
            _shards[i] = default(Shard);
        }

        private void DropShards() { for (int i = 0; i < _shards.Length; i++) if (_shards[i].On) EndShard(i); }
    }
}
