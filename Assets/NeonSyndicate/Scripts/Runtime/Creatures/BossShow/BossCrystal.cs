using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Plays the crystal attack of one of the six bosses that had no new attack (BossCrystalRules lists them): the sign on the
    /// ground, on his hand and over his head, the blow, rush, lance, wave or ray itself, and which answer the player gave.
    /// It carries the same marks as an attack of the crystal fighters, so guard, parry, catch, slip and clash work by
    /// themselves. BossShow decides when it starts and what a good answer is worth. Stop() takes everything away at once.
    /// </summary>
    public sealed class BossCrystal : ICrystalSign
    {
        /// <summary>Metres above or below the boss within which a blow, a rush or a wave still hits.</summary>
        private const float Tall = 3f;
        /// <summary>How high a player's feet must be to let a wave run through under them.</summary>
        private const float Over = 1.5f;
        /// <summary>Degrees per second the ray follows the player while it burns.</summary>
        private const float RayTurn = 34f;

        private BossCrystalMove _m;
        private CharacterBase _body;
        private CreatureBoss _brain;
        private UnderBossFight _under;
        private BossShards _shards;
        private WarFamily _family;
        private float _strike, _wide;
        private float _t, _sign, _total, _leave, _speed, _reach, _stop, _front, _tick, _row, _pulse;
        private float _insideAt = -9f, _charge;
        private Vector3 _from, _to, _way, _aim, _shotAt, _shotWay;
        private bool _set, _landed, _passed, _hurt, _runs, _left, _meet, _clash, _listening;
        private int _clashEnd;
        private BattleAnswer _given;
        private TellMark _mark, _flare;
        private BeamLook _beam;
        private GameObject _bolt;

        /// <summary>True from the first light until the last of it is gone, and while its clash runs.</summary>
        public bool Busy { get { return _m != null; } }
        /// <summary>True while the boss and the player push against each other.</summary>
        public bool Clashing { get { return _clash; } }
        /// <summary>The attack that runs, or null.</summary>
        public BossCrystalMove Move { get { return _m; } }
        /// <summary>Seconds of its sign.</summary>
        public float Sign { get { return _sign; } }

        /// <summary>
        /// Debug: the boss uses his crystal attack at once (null: the boss that is being fought). Returns what happened in
        /// words. It works for the six of BossCrystalRules only; BossDebug.Start(0) begins a fight with one of them.
        /// </summary>
        public static string DebugNow(CharacterBase boss)
        {
            return BossShow.Instance != null ? BossShow.Instance.DebugCrystal(boss) : "The boss show is not running. Start or load a game first.";
        }

        // ================================================================== start and end

        /// <summary>Begins the attack. strike is the damage of one strike of this boss, wide the radius of his body.</summary>
        internal void Begin(BossCrystalMove m, CharacterBase body, CreatureBoss brain, UnderBossFight under, WarFamily family, float strike, float wide, BossShards shards)
        {
            Stop();
            PlayerController p = Game.Player;
            if (m == null || body == null || p == null) return;
            _m = m;
            _body = body;
            _brain = brain;
            _under = under;
            _family = family;
            _strike = strike;
            _wide = wide;
            _shards = shards;
            _sign = BossCrystalRules.Sign(m, CombatDirector.EnemyWindupScale);
            _t = _tick = _row = _pulse = 0f;
            _insideAt = -9f;
            _set = _landed = _passed = _hurt = _runs = _left = _meet = _clash = _listening = false;
            _clashEnd = 0;
            _given = BattleAnswer.None;
            _from = Feet;
            Vector3 to = MathUtil.Flat(Where(p) - _from);
            _way = to.sqrMagnitude > 0.04f ? to.normalized : MathUtil.Flat(Facing);
            // A great machine strikes where it looks, and turns towards the player while it lifts its arm.
            if (under != null && m.Shape == BossCrystalShape.Blow) _way = MathUtil.Flat(Facing).normalized;
            _reach = m.Reach + wide;
            _leave = _sign;
            _total = _sign + (m.Shape == BossCrystalShape.Ray ? m.Live + 0.3f : 0.6f);
            if (m.Shape == BossCrystalShape.Rush) _reach = Lane(to.magnitude);
            if (m.Shape == BossCrystalShape.Lance) _leave = _sign - m.Live;
            if (m.Shape == BossCrystalShape.Wave) _speed = BossCrystalRules.WaveSpeed(to.magnitude, wide, _sign);
            Show(p);
            if (brain != null) brain.ShowHold(_total);
            if (under != null) under.CrystalBegin(_way, _sign, _total);
            BattleHooks.Answered += OnAnswered;
        }

        private void Show(PlayerController p)
        {
            Vector3 foot = _from + _way * (_wide * 0.4f);
            switch (_m.Shape)
            {
                case BossCrystalShape.Blow: _mark = BattleFx.Cone(_from, _way, _reach, _m.Size, _family, _sign); break;
                case BossCrystalShape.Wave: _mark = BattleFx.Ring(_from, _reach, _family, _sign); break;
                case BossCrystalShape.Lance: _mark = BattleFx.Line(foot, Where(p), _m.Size * 2f, _family, _sign); break;
                default: _mark = BattleFx.Line(foot, _from + _way * _reach, _m.Size * 2f, _family, _sign); break;
            }
            _flare = BattleFx.Flare(Hand, _family, Mathf.Clamp(0.34f + _wide * 0.24f, 0.4f, 1.2f), _sign);
            // Both calls end in a strike: it falls together with the blow.
            float big = 0.95f / _sign;
            if (big <= 1.3f) BattleSounds.Play(BattleSounds.Clip.TellBig, _family, Chest, 0.95f, big);
            else BattleSounds.Play(BattleSounds.Clip.Tell, _family, Chest, 0.95f, 0.5f / _sign);
            MoveBook.Teach(AnswerRules.Lesson(_m.Best));
        }

        /// <summary>Everything of it is gone at once: marks, bolt, beam and a clash that still runs. Nothing lands any more.</summary>
        public void Stop()
        {
            if (_m == null) return;
            bool clash = _clash;
            End();
            _given = BattleAnswer.None;
            if (clash) CrewBattle.BreakOff();
        }

        private bool End()
        {
            BattleHooks.Answered -= OnAnswered;
            if (_mark != null) _mark.Cancel();
            if (_flare != null) _flare.Cancel();
            if (_beam != null) _beam.Off();
            if (_bolt != null) BattleFx.Return(_bolt);
            if (_under != null) _under.CrystalEnd();
            _mark = null;
            _flare = null;
            _beam = null;
            _bolt = null;
            _m = null;
            _body = null;
            _brain = null;
            _under = null;
            _clash = false;
            _listening = false;
            return true;
        }

        /// <summary>The right answer, once, in the frame it was given; otherwise None.</summary>
        internal BattleAnswer TakeAnswer()
        {
            BattleAnswer a = _given;
            _given = BattleAnswer.None;
            return a;
        }

        // ================================================================== where everything is

        private Vector3 Feet
        {
            get { return _under != null ? _under.BodyTransform != null ? _under.BodyTransform.position : _under.ArenaCenter : _body.transform.position; }
        }

        private Vector3 Facing
        {
            get { return _under != null && _under.BodyTransform != null ? _under.BodyTransform.forward : _body.transform.forward; }
        }

        private Vector3 Chest { get { return _under != null ? _under.BodyCenter : _body.ChestPosition; } }

        private Transform Hand { get { return _under != null ? _under.CrystalHand : _brain != null ? _brain.CrystalHand : _body.transform; } }

        private Vector3 HandPoint()
        {
            Transform h = _body != null ? Hand : null;
            return h != null ? h.position : _body != null ? Chest : _from;
        }

        private static Vector3 Where(PlayerController p) { return p.InVehicle && p.CurrentVehicle != null ? p.CurrentVehicle.transform.position : p.transform.position; }

        /// <summary>The way of a rush: through the player and a few metres on.</summary>
        private float Lane(float distance) { return Mathf.Clamp(distance + 4.5f, 7f, _m.Reach); }

        // ================================================================== frame

        /// <summary>One frame of the attack. True when all of it is over.</summary>
        internal bool Tick(float dt)
        {
            PlayerController p = Game.Player;
            if (_m == null) return true;
            if (p == null || p.Combat == null || _body == null) return End();
            if (_clash) return Push(p);
            _t += dt;
            if (_t < _sign) Follow(p, dt);
            Settle(p);
            if (_meet || !_landed && _t >= _sign && _m.Best == BattleAnswer.Clash && p.Combat.ReadyToClash && Inside(p) && !Blocked(p))
            {
                // His blow meets the player's charged hit.
                if (!_meet) _charge = p.Combat.Charged;
                _meet = false;
                if (ClashBegins()) return false;
            }
            Travel(p, dt);
            if (_m == null) return true;
            if (!_landed && _t >= _sign)
            {
                _landed = true;
                _mark = null;
                _flare = null;
                Land(p);
                if (_m == null) return true;
            }
            if (_landed && _m.Shape == BossCrystalShape.Ray && _given == BattleAnswer.None) Burn(p, dt);
            // A drunk lance or ray is gone at once.
            if (_given == BattleAnswer.Catch) return End();
            return _t >= _total && End();
        }

        /// <summary>The sign: he follows the player at first, then he has to stand by his aim.</summary>
        private void Follow(PlayerController p, float dt)
        {
            Vector3 at = Where(p), to = MathUtil.Flat(at - _from);
            bool follows = _t < _sign * BossCrystalRules.Follow || _m.Shape == BossCrystalShape.Lance && _t < _leave;
            if (follows)
            {
                if (to.sqrMagnitude > 0.04f)
                {
                    float turn = _under != null && _m.Shape == BossCrystalShape.Blow ? _under.CrystalTurnRate : 420f;
                    _way = Vector3.RotateTowards(_way, to.normalized, turn * Mathf.Deg2Rad * dt, 0f);
                }
                if (_m.Shape == BossCrystalShape.Rush) _reach = Lane(to.magnitude);
                if (_under != null) _under.CrystalFace(_way);
                if (_mark != null && _mark.Live && _m.Shape != BossCrystalShape.Wave)
                {
                    Vector3 foot = _from + _way * (_wide * 0.4f);
                    if (_m.Shape == BossCrystalShape.Blow) _mark.Aim(_from, _from + _way);
                    else _mark.Aim(foot, _m.Shape == BossCrystalShape.Lance ? at : _from + _way * _reach);
                }
            }
            if (_sign - _t < BossCrystalRules.LastMoment && Inside(p)) _insideAt = Time.time;
        }

        /// <summary>From one moment on the aim stands, and a rush or a ring leaves so that it arrives at the end of the sign.</summary>
        private void Settle(PlayerController p)
        {
            if (_set) return;
            float distance = MathUtil.FlatDistance(Where(p), _from);
            if (_m.Shape == BossCrystalShape.Wave)
            {
                // A ring has no aim to stand by: it waits as long as the player's distance allows.
                float start = BossCrystalRules.WaveStart(distance, _wide, _sign, _speed);
                if (_t < start) return;
                _set = true;
                _leave = Mathf.Max(start, _t - 0.05f);
                _total = _leave + _m.Reach / _speed + 0.2f;
                _front = _row = _wide;
                return;
            }
            if (_t < _sign * BossCrystalRules.Follow) return;
            _set = true;
            if (_m.Shape == BossCrystalShape.Rush)
            {
                _leave = Mathf.Max(_t, BossCrystalRules.RushStart(distance, _reach, _sign, _m.Live));
                _total = _leave + _m.Live + 0.4f;
                // His body goes as far as there is safe ground; the fire runs the whole way.
                _runs = false;
                _stop = 0f;
                for (float far = _reach; far > 2.5f && !_runs; far -= 1.5f)
                {
                    Vector3 to = _from + _way * far;
                    if (_brain == null || !_brain.CrystalPlace(ref to)) continue;
                    _to = to;
                    _stop = far;
                    _runs = true;
                }
            }
        }

        // ================================================================== what travels

        private void Travel(PlayerController p, float dt)
        {
            if (_t < _leave) return;
            switch (_m.Shape)
            {
                case BossCrystalShape.Lance: Fly(p, dt); break;
                case BossCrystalShape.Rush: Run(p); break;
                case BossCrystalShape.Wave: Spread(p); break;
            }
        }

        private void Fly(PlayerController p, float dt)
        {
            if (_passed) return;
            if (!_left)
            {
                // It leaves now, a little ahead of a runner, so fast that it arrives at the end of the sign.
                _left = true;
                _shotAt = HandPoint();
                if (Physics.Linecast(Chest, _shotAt, Layers.WorldMask, QueryTriggerInteraction.Ignore)) _shotAt = Chest;
                _aim = p.ChestPosition + Vector3.ClampMagnitude(MathUtil.Flat(p.Velocity) * (_m.Live * 0.6f), 2.5f);
                Vector3 way = _aim - _shotAt;
                float far = Mathf.Max(1f, way.magnitude);
                _shotWay = way / far;
                _speed = far / Mathf.Max(0.05f, _sign - _t);
                _stop = _m.Reach + 6f;
                _bolt = BattleFx.Bolt(_family, 2.1f);
                if (_bolt != null) _bolt.transform.SetPositionAndRotation(_shotAt, Quaternion.LookRotation(_shotWay));
                BattleSounds.Play(BattleSounds.Clip.Bolt, _family, _shotAt, 1f, 0.8f);
                return;
            }
            float step = _speed * dt;
            if (PalmTakes(p, step)) return;
            RaycastHit wall;
            bool stands = Physics.Raycast(_shotAt, _shotWay, out wall, step, Layers.WorldMask, QueryTriggerInteraction.Ignore);
            if (stands) step = wall.distance;
            Vector3 next = _shotAt + _shotWay * step, near = Nearest(p.ChestPosition, _shotAt, next);
            bool hit = Vector3.Distance(near, p.ChestPosition) < _m.Size + Mathf.Max(0.35f, p.BodyRadius);
            _shotAt = hit ? near : next;
            _stop -= step;
            if (_bolt != null) _bolt.transform.SetPositionAndRotation(_shotAt, Quaternion.LookRotation(_shotWay));
            if (!hit && !stands && _stop > 0f) return;
            _passed = true;
            if (_bolt != null) BattleFx.Return(_bolt);
            _bolt = null;
            if (hit) Hurt(p, 1f, _shotAt, _shotWay, DamageFlags.Parryable | DamageFlags.Heavy, 6f);
            if (_given == BattleAnswer.None) BattleFx.Impact(_shotAt, stands ? wall.normal : -_shotWay, _family, 1.8f);
            if (!hit) SlipCheck(p);
        }

        /// <summary>One of his open palms took the bolt out of the air (ArmWeapons.CatchThrow): that counts as the answer.</summary>
        private bool PalmTakes(PlayerController p, float step)
        {
            if (p.Health == null) return false;
            bool taken;
            _listening = true;
            try { taken = ArmWeapons.Catches(_body, _family, _shotAt, _shotWay, step, _m.Size * 0.5f, BossCrystalRules.Hit(_m, _strike, p.Health.MaxHealth, (int)Settings.Difficulty, CombatDirector.PlayerDamageTaken)); }
            finally { _listening = false; }
            if (!taken) return false;
            _passed = true;
            if (_bolt != null) BattleFx.Return(_bolt);
            _bolt = null;
            return true;
        }

        private void Run(PlayerController p)
        {
            float share = Mathf.Clamp01((_t - _leave) / Mathf.Max(0.05f, _m.Live)), along = _reach * share;
            if (!_left)
            {
                _left = true;
                _bolt = BattleFx.Bolt(_family, 2.4f);
                BattleFx.Impact(_from + Vector3.up, _way, _family, 1.8f);
                BattleSounds.Play(BattleSounds.Clip.Bolt, _family, _from, 1f, 0.7f);
            }
            if (_runs && _brain != null)
            {
                float far = Mathf.Min(along, _stop);
                _brain.CrystalMove(Vector3.Lerp(_from, _to, far / Mathf.Max(0.1f, _stop)), MathUtil.YawOf(_way));
                // Where he comes to a halt he is himself again.
                if (share >= 1f) _runs = false;
            }
            Vector3 head = _from + _way * along;
            head.y = Mathf.Lerp(_from.y, _stop > 0f ? _to.y : _from.y, share);
            if (_bolt != null) _bolt.transform.SetPositionAndRotation(head + Vector3.up * 1.2f, Quaternion.LookRotation(_way));
            while (_shards != null && _row < along)
            {
                // Ember breaks out of the ground on both sides of his way.
                _row += 1.5f;
                Vector3 side = MathUtil.RightOf(_way) * (_m.Size * 0.9f), foot = _from + _way * _row;
                foot.y = head.y;
                _shards.Spike(foot + side, _family, 0.9f, 0f, MathUtil.RightOf(_way) * 0.35f);
                _shards.Spike(foot - side, _family, 0.9f, 0f, -MathUtil.RightOf(_way) * 0.35f);
            }
            float mine = Vector3.Dot(MathUtil.Flat(Where(p) - _from), _way);
            if (!_passed && (along >= mine || share >= 1f))
            {
                _passed = true;
                if (Inside(p) && !Blocked(p)) Hurt(p, 1f, p.ChestPosition - _way * 0.3f, _way, DamageFlags.Parryable | DamageFlags.Heavy, 7f);
                else SlipCheck(p);
                if (Game.Cam != null) Game.Cam.Shake(0.25f);
            }
            if (share < 1f || _bolt == null) return;
            BattleFx.Return(_bolt);
            _bolt = null;
            BattleFx.Impact(head + Vector3.up, _way, _family, 1.6f);
        }

        private void Spread(PlayerController p)
        {
            _front = _wide + (_t - _leave) * _speed;
            float end = _wide + _m.Reach;
            if (_front < end && _t >= _pulse)
            {
                if (_pulse <= 0f) BattleSounds.Play(BattleSounds.Clip.Zone, _family, _from, 1f, 0.9f);
                _pulse = _t + 0.05f;
                BattleFx.Ring(_family, _from + Vector3.up * 0.25f, Vector3.up, _front, _front + _speed * 0.05f, 0.5f, 0.24f, true);
            }
            while (_shards != null && _row < Mathf.Min(_front, end))
            {
                _row += 1.9f;
                int n = Mathf.Clamp(Mathf.RoundToInt(_row * 2.4f), 8, 24);
                float turn = Random.value * 360f;
                for (int i = 0; i < n; i++)
                {
                    Vector3 d = BossPatterns.Turn(Vector3.forward, turn + i * 360f / n), foot = _from + d * _row;
                    float g;
                    if (!CreatureDirector.GroundAt(foot, 3f, out g) || Mathf.Abs(g - _from.y) > 2.5f) continue;
                    foot.y = g;
                    _shards.Spike(foot, _family, 0.85f, 0f, d * 0.5f);
                }
            }
            if (_passed) return;
            Vector3 to = MathUtil.Flat(Where(p) - _from);
            float mine = to.magnitude;
            if (_front < mine - _m.Size * 0.5f) return;
            _passed = true;
            if (Inside(p) && !Blocked(p)) Hurt(p, 1f, p.ChestPosition, mine > 0.1f ? to / mine : _way, DamageFlags.Unblockable | DamageFlags.Heavy, 6f);
        }

        // ================================================================== what lands

        private void Land(PlayerController p)
        {
            if (_m.Shape == BossCrystalShape.Ray)
            {
                _beam = BattleFx.Beam(_family);
                _shotWay = (p.ChestPosition - HandPoint()).normalized;
                // It begins where he aimed, not where the player has gone since.
                Vector3 flat = MathUtil.Flat(_shotWay);
                _shotWay = new Vector3(_way.x * flat.magnitude, _shotWay.y, _way.z * flat.magnitude).normalized;
                _tick = 0f;
                BattleSounds.Play(BattleSounds.Clip.Beam, _family, HandPoint(), 1f, 0.85f);
                return;
            }
            if (_m.Shape != BossCrystalShape.Blow) return;
            if (_under != null) _under.CrystalLanded();
            Vector3 at = _from + _way * (_wide + 1.8f);
            BattleFx.Impact(at + Vector3.up * 0.4f, _way + Vector3.up * 0.4f, _family, 3f);
            BattleSounds.Play(BattleSounds.Clip.Zone, _family, at, 1f, 0.8f);
            if (Game.Cam != null) Game.Cam.Shake(0.4f);
            for (int row = 0; _shards != null && row < 3; row++)
            {
                float far = _wide + 1.2f + row * (_m.Reach - 1.2f) / 3f;
                for (int i = -2; i <= 2; i++)
                {
                    Vector3 d = BossPatterns.Turn(_way, i * _m.Size * 0.42f), foot = _from + d * far;
                    float g;
                    if (!CreatureDirector.GroundAt(foot, 3f, out g) || Mathf.Abs(g - _from.y) > 2.5f) continue;
                    foot.y = g;
                    _shards.Spike(foot, _family, 1.3f - row * 0.2f, row * 0.05f, d * 0.6f);
                }
            }
            if (Inside(p) && !Blocked(p)) Hurt(p, 1f, p.ChestPosition - _way * 0.3f, MathUtil.Flat(Where(p) - _from), DamageFlags.Parryable | DamageFlags.Heavy, 7f);
            else SlipCheck(p);
        }

        private void Burn(PlayerController p, float dt)
        {
            if (_t >= _sign + _m.Live)
            {
                if (_beam != null) _beam.Off();
                _beam = null;
                return;
            }
            Vector3 from = HandPoint(), want = (p.ChestPosition - from).normalized;
            _shotWay = Vector3.RotateTowards(_shotWay, want, RayTurn * Mathf.Deg2Rad * dt, 0f);
            _way = MathUtil.Flat(_shotWay).normalized;
            if (_under != null) _under.CrystalFace(_way);
            float reach = _m.Reach + _wide + 6f;
            RaycastHit wall;
            Vector3 end = from + _shotWay * reach;
            if (Physics.Raycast(from, _shotWay, out wall, reach, Layers.WorldMask, QueryTriggerInteraction.Ignore)) end = wall.point;
            Vector3 near = Nearest(p.ChestPosition, from, end);
            bool hit = Vector3.Distance(near, p.ChestPosition) < _m.Size * 0.6f + Mathf.Max(0.35f, p.BodyRadius);
            if (hit) end = near;
            if (_beam != null) _beam.Set(from, end, _m.Size);
            _tick -= dt;
            if (_tick > 0f || !hit) return;
            _tick = _m.Live / Mathf.Max(1, _m.Hits);
            Hurt(p, 1f, end, _shotWay, DamageFlags.Parryable, 2.5f);
        }

        /// <summary>True while the player stands where it will land (or runs).</summary>
        private bool Inside(PlayerController p)
        {
            Vector3 at = Where(p), d = MathUtil.Flat(at - _from);
            float high = at.y - _from.y;
            if (Mathf.Abs(high) > Tall) return false;
            float body = Mathf.Max(0.35f, p.BodyRadius);
            switch (_m.Shape)
            {
                case BossCrystalShape.Blow: return BossCrystalRules.InBlow(d.magnitude, Vector3.Angle(_way, d), _reach, _m.Size, body);
                case BossCrystalShape.Rush: return BossCrystalRules.InLane(Vector3.Dot(d, _way), Vector3.Dot(d, MathUtil.RightOf(_way)), _reach, _m.Size, body);
                case BossCrystalShape.Wave: return d.magnitude < _reach + body && high < Over;
                default: return false;
            }
        }

        /// <summary>A wall stands between him and the player.</summary>
        private bool Blocked(PlayerController p) { return Physics.Linecast(_from + Vector3.up * 1.6f, p.ChestPosition, Layers.WorldMask, QueryTriggerInteraction.Ignore); }

        private static Vector3 Nearest(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 d = b - a;
            float l = d.sqrMagnitude;
            return l < 1e-6f ? a : a + d * Mathf.Clamp01(Vector3.Dot(p - a, d) / l);
        }

        /// <summary>One hit on the player, marked like every attack of the crystal fighters, so all five answers work.</summary>
        private void Hurt(PlayerController p, float share, Vector3 point, Vector3 way, DamageFlags flags, float force)
        {
            if (p.IsDead || p.Health == null) return;
            float amount = BossCrystalRules.Hit(_m, _strike, p.Health.MaxHealth, (int)Settings.Difficulty, CombatDirector.PlayerDamageTaken) * share;
            GameObject source = _body.gameObject;
            _hurt = true;
            if (p.InVehicle)
            {
                if (p.CurrentVehicle != null) p.CurrentVehicle.ApplyDamage(amount * 2f, source);
                return;
            }
            DamageInfo info = DamageInfo.Make(amount, point, way, source, DamageType.Power);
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

        /// <summary>The player left it at the very last moment with a roll: that is a Slip too.</summary>
        private void SlipCheck(PlayerController p)
        {
            if (_hurt || Time.time - _insideAt > 0.42f) return;
            _listening = true;
            try { p.Combat.SlippedOut(_body, _family); }
            finally { _listening = false; }
        }

        private void OnAnswered(BattleAnswer a, CharacterBase attacker, WarFamily f)
        {
            // Only what the player answered while this attack touched him, and only the answer it asks for.
            if (_listening && _m != null && a == _m.Best && attacker == _body) _given = a;
        }

        // ================================================================== the clash

        /// <summary>The great blow is on its way: a charged hit on him meets it.</summary>
        private bool ClashWaits
        {
            get { return _m != null && _m.Best == BattleAnswer.Clash && !_clash && !_hurt && _t > _sign * BossCrystalRules.ClashFrom && _t < _sign + 0.12f; }
        }

        /// <summary>He was hit (BossShow listens to his health): a charged hit of a gauntlet starts the clash.</summary>
        internal void Struck(DamageInfo info)
        {
            if (!ClashWaits || !info.FromPlayer || info.Type != DamageType.Melee || Game.Player.Combat == null || !Game.Player.Combat.MeetsClash) return;
            _meet = true;
            _charge = Game.Player.Combat.Charged;
        }

        private bool ClashBegins()
        {
            if (!CrewBattle.Begin(_body, _family, _charge, true, HandPoint, OnClashOver)) return false;
            _clash = true;
            _clashEnd = 0;
            if (_mark != null) _mark.Cancel();
            if (_flare != null) _flare.Cancel();
            _mark = null;
            _flare = null;
            if (_under != null) _under.CrystalPress(true);
            return true;
        }

        private void OnClashOver(bool playerWon) { _clashEnd = playerWon ? 1 : -1; }

        /// <summary>While both push he only stands and holds against it (CrewBattle runs the clash itself).</summary>
        private bool Push(PlayerController p)
        {
            if (_clashEnd == 0 && CrewBattle.Clashing)
            {
                if (_brain != null) _brain.ShowHold(0.35f);
                if (_under != null) _under.CrystalStay(0.35f);
                return false;
            }
            _clash = false;
            if (_clashEnd > 0) _given = BattleAnswer.Clash;
            // The blow he held back comes down after all, broken but heavy enough.
            else if (_clashEnd < 0) Hurt(p, BossCrystalRules.ClashLost, p.ChestPosition, MathUtil.Flat(Where(p) - Feet), DamageFlags.Unblockable, 4f);
            return End();
        }

        // ================================================================== what is seen

        /// <summary>The pose of a boss who fights with his own hands (the bodies of the Underheart pose themselves).</summary>
        internal void Pose(HumanoidAnimator a)
        {
            if (_clash)
            {
                a.Telegraph = 0.6f;
                a.AttackT = -1f;
                a.CrystalCast04G = 1f;
                a.CrystalStyle04G = CrystalBehavior.PrismThread;
                return;
            }
            float strikes = _m.Shape == BossCrystalShape.Blow ? _sign : Mathf.Min(_leave, _sign), all = strikes + _m.Live + 0.5f;
            a.Telegraph = _t < _sign ? Mathf.Lerp(0.4f, 1f, _t / _sign) : 0.2f;
            a.CrystalCast04G = 0f;
            a.AttackAnim = _m.Shape == BossCrystalShape.Blow ? MeleeAnim.Slam : MeleeAnim.Thrust;
            a.AttackMirror = false;
            a.AttackWindup = strikes / all;
            a.AttackActive = Mathf.Max(0.1f, _m.Live) / all;
            a.AttackT = Mathf.Clamp01(_t / all);
        }

        /// <summary>Seconds until it lands on the player where he is now. Minus 1 when it has passed.</summary>
        private float Left()
        {
            if (_m == null || _clash || _passed || _landed && _m.Shape != BossCrystalShape.Wave && _m.Shape != BossCrystalShape.Rush) return -1f;
            PlayerController p = Game.Player;
            if (!_set || p == null) return _sign - _t;
            float wait = Mathf.Max(0f, _leave - _t);
            if (_m.Shape == BossCrystalShape.Wave)
            {
                float mine = MathUtil.FlatDistance(Where(p), _from);
                return mine > _reach + 0.5f ? -1f : wait + Mathf.Max(0f, mine - _m.Size * 0.5f - (_t < _leave ? _wide : _front)) / Mathf.Max(0.1f, _speed);
            }
            if (_m.Shape == BossCrystalShape.Rush)
            {
                float along = Mathf.Clamp(Vector3.Dot(MathUtil.Flat(Where(p) - _from), _way), 0f, _reach);
                return Mathf.Max(0f, _leave + _m.Live * along / Mathf.Max(0.1f, _reach) - _t);
            }
            return _sign - _t;
        }

        public bool CrystalSign(out BattleAnswer best, out float run, out float left)
        {
            best = BattleAnswer.None;
            run = 0f;
            left = Left();
            if (left < 0f || _body == null) return false;
            best = _m.Best;
            run = Mathf.Clamp01(1f - left / _sign);
            return true;
        }

        public Vector3 SignHead { get { return _under != null ? _under.HeadPoint + Vector3.up * 0.6f : _body != null ? _body.HeadPosition + Vector3.up * 0.5f : _from; } }

        public Vector3 SignChest { get { return _body != null ? Chest : _from; } }
    }
}
