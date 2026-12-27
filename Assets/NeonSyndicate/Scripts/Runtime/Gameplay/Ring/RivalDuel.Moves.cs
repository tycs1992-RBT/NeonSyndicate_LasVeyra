using UnityEngine;

namespace NeonSyndicate
{
    // What the two do together. Every one of these has a sign first (a mark on the floor and a sound), then the blow, and one plain
    // answer: jump or roll over the red line, guard it, catch the bolts, step out of a ring or a lane.
    public sealed partial class RivalDuel
    {
        private RivalMove _move, _last;
        private float _moveT, _sign, _rest, _laneIn, _side, _reach, _front;
        private int _blow;
        private bool _struck, _spoken;
        private Vector3 _from, _to, _dir, _leapFrom;
        private TellMark _markA, _markB;

        private bool _line;
        private float _lineT;
        private Vector3 _palmWas, _heartWas, _himWas;

        /// <summary>How many of these he has done (for the test bot).</summary>
        internal string Done { get { return _done; } }
        private string _done = "";

        private void BeginMove(RivalMove m, PlayerController p)
        {
            Vector3 me = _man.transform.position, way = MathUtil.Flat(p.transform.position - me);
            float far = way.magnitude;
            _dir = far > 0.2f ? way / far : _man.transform.forward;
            _move = m;
            _moveT = 0f;
            _blow = 0;
            _struck = _spoken = false;
            _sign = RivalRules.Sign(m, _hard);
            if (m != RivalMove.Leap) _last = m;
            _from = me;
            WarFamily g = WarFamily.Glass;
            switch (m)
            {
                case RivalMove.Leap:
                    if (!_beast.LedTake(this))
                    {
                        _move = RivalMove.None;
                        _rest = 1f;
                        return;
                    }
                    _leapFrom = _beast.transform.position;
                    _to = FarSide(p);
                    _do = BeastDo.Leap;
                    break;
                case RivalMove.Sweep:
                    _side = Random.value < 0.5f ? -1f : 1f;
                    _reach = SweepReach(me, _dir, Mathf.Clamp(far + 3.2f, RivalRules.LineShort, RivalRules.LineLong));
                    _to = me + GreatRules.Turned(_dir, -0.5f * RivalRules.SweepWide * _side) * _reach;
                    _to.y = _floor;
                    _do = BeastDo.Go;
                    _markA = BattleFx.Cone(me, _dir, _reach, RivalRules.SweepWide * 0.5f, g, _sign);
                    break;
                case RivalMove.Panes:
                {
                    Vector3 its = _beast.transform.position, on = MathUtil.Flat(p.transform.position - its).normalized;
                    _markA = BattleFx.Line(me, me + _dir * 14f, 0.8f, g, _sign);
                    _markB = BattleFx.Line(its, its + on * 14f, 0.8f, g, _sign);
                    BattleFx.Flare(_man.Rig != null ? _man.Rig.HandL : null, g, 0.7f, _sign);
                    break;
                }
                case RivalMove.Trade:
                    _to = _beast.transform.position;
                    _markA = BattleFx.Ring(me, RivalRules.TradeRound, g, _sign);
                    _markB = BattleFx.Ring(_to, RivalRules.TradeRound, g, _sign);
                    break;
                case RivalMove.Claws:
                    _markA = BattleFx.Cone(me, _dir, RivalRules.ClawReach, RivalRules.ClawHalf, g, _sign);
                    break;
                case RivalMove.Rush:
                {
                    // He runs through him, but never out of the ring.
                    float most = RivalRules.RushLong;
                    while (most > 4f && MathUtil.FlatDistance(me + _dir * most, _place.Centre) > RingPlace.Radius - 0.8f) most -= 0.5f;
                    _to = me + _dir * most;
                    _markA = BattleFx.Line(me, _to, RivalRules.RushWide, g, _sign);
                    break;
                }
                case RivalMove.Howl:
                    _front = 0.6f;
                    _markA = BattleFx.Ring(me, RivalRules.HowlRound, g, _sign);
                    if (_one != null) _one.Roar(_sign + 0.5f);
                    CreatureAudio.Play(CreatureSpeciesDb.Get(BondIds.NeonJackal), CreatureCry.Roar, _man.ChestPosition, 2.4f);
                    break;
                case RivalMove.Inheritance:
                    _laneIn = RivalRules.LaneEvery;
                    RivalFx.Inheritance(me, _dir, RivalRules.LaneLong, RivalRules.LaneWide, _sign, _sign + 1.4f);
                    if (_one != null) _one.Roar(_sign);
                    CreatureAudio.Play(CreatureSpeciesDb.Get(BondIds.NeonJackal), CreatureCry.Roar, _man.ChestPosition, 4f);
                    break;
            }
            _done += (_done.Length > 0 ? "," : "") + m;
            BattleAnswer best = RivalRules.Best(m);
            if (best != BattleAnswer.None) _man.RivalTeach(best);
            BattleSounds.Play(m == RivalMove.Howl || m == RivalMove.Inheritance || m == RivalMove.Sweep ? BattleSounds.Clip.TellBig : BattleSounds.Clip.Tell, g, _man.ChestPosition, 0.9f, 0.86f);
        }

        /// <summary>The attack is over, whether it landed or was broken off.</summary>
        private void EndMove()
        {
            if (_move == RivalMove.None) return;
            _move = RivalMove.None;
            if (_markA != null) _markA.Cancel();
            if (_markB != null) _markB.Cancel();
            _markA = _markB = null;
            _do = _line ? BeastDo.Keep : BeastDo.Stand;
            if (_man != null) _man.RivalFree(0.55f);
            _rest = RivalRules.Rest(Fight, _hard, Random.value);
        }

        private void TickMove(float dt, PlayerController p)
        {
            float was = _moveT;
            _moveT += dt;
            Vector3 me = _man.transform.position, him = p.transform.position;
            // A parry, a hard hit or a fall breaks it off.
            if (_man.IsStaggered || _man.IsRagdolled)
            {
                if (_move == RivalMove.Claws) SayOnce(2, 2.5f);
                EndMove();
                return;
            }
            float k = Mathf.Clamp01(_moveT / _sign);
            switch (_move)
            {
                case RivalMove.Leap:
                    _man.RivalHold(me, 0f, _beast.transform.position);
                    _man.RivalRaise(k);
                    if (_moveT < _sign) return;
                    LineBegins();
                    EndMove();
                    _rest = Mathf.Min(_rest, 1.8f);
                    return;
                case RivalMove.Sweep: TickSweep(p, me, him, k); return;
                case RivalMove.Panes:
                    _man.RivalHold(me, 0f, him);
                    _man.RivalRaise(k);
                    if (_moveT < _sign) return;
                    if (!_struck)
                    {
                        _struck = true;
                        Bolt(_man.RivalHand, p);
                        if (_beast != null && !_beast.IsDead)
                        {
                            _beast.SkyAct(CreatureAction.Spit, 0.5f, 0.1f, 0.4f);
                            Bolt(_beast.ChestPosition + MathUtil.Flat(him - _beast.transform.position).normalized * 1.4f, p);
                        }
                    }
                    if (_moveT > _sign + 0.45f) EndMove();
                    return;
                case RivalMove.Trade: TickTrade(p, me, him, k); return;
                case RivalMove.Claws: TickClaws(p, me, him, dt); return;
                case RivalMove.Rush: TickRush(p, me, k, was); return;
                case RivalMove.Howl:
                {
                    _man.RivalHold(me, 0f, him);
                    _man.RivalRaise(k);
                    if (_moveT < _sign) return;
                    if (!_spoken)
                    {
                        _spoken = true;
                        PetUnleashFx.Wave(WarFamily.Glass, me, 0.8f, RivalRules.HowlRound, 0f, 0.5f, true);
                        BattleSounds.Play(BattleSounds.Clip.WardBreak, WarFamily.Glass, _man.ChestPosition, 1f, 0.7f);
                        if (Game.Cam != null) Game.Cam.Shake(0.3f);
                    }
                    float before = _front, far = MathUtil.FlatDistance(me, him);
                    _front = Mathf.Lerp(0.8f, RivalRules.HowlRound, (_moveT - _sign) / 0.5f);
                    if (!_struck && far >= before - 0.5f && far <= _front + 0.4f)
                    {
                        _struck = true;
                        if (RivalRules.LineMeets(Feet(p))) Hit(p, me, him - me, true, false);
                    }
                    if (_moveT > _sign + 0.7f) EndMove();
                    return;
                }
                case RivalMove.Inheritance: TickInheritance(p, me, k); return;
            }
        }

        // ================================================================== the held line

        private void LineBegins()
        {
            if (_beast == null || _beast.IsDead) return;
            _line = true;
            _lineT = 0f;
            _do = BeastDo.Keep;
            _palmWas = _man.RivalHand;
            _heartWas = _beast.ChestPosition;
            _himWas = Game.PlayerPosition;
            BondLineFx.Begin(_palmWas, _heartWas, WarFamily.Glass, WarFamily.Glass, 0.35f);
            PetSounds.Play(PetSounds.Clip.Link, _heartWas, 0.9f, 0.82f);
            SayOnce(5, 3f);
        }

        private void LineEnds(PlayerController p)
        {
            if (!_line) return;
            _line = false;
            if (_man != null && _beast != null) BondLineFx.End(_man.RivalHand, _beast.ChestPosition, WarFamily.Glass, 0.5f);
            if (_phase == Phase.Fight && p != null) Loose(p);
            _rest = Mathf.Max(_rest, 3f);
        }

        /// <summary>Between the attacks the line hangs there thin and cold; only when it sweeps it burns thick and red.</summary>
        private void TickLine(float dt)
        {
            if (!_line) return;
            _lineT += dt;
            if (_beast == null || _beast.IsDead) return;
            if (_lineT > RivalRules.LineHolds && _move == RivalMove.None)
            {
                LineEnds(Game.Player);
                return;
            }
            bool hot = _move == RivalMove.Sweep;
            BondLineFx.Draw(_man.RivalHand, _beast.ChestPosition, WarFamily.Glass, WarFamily.Glass, Mathf.Clamp01(_lineT / 0.35f), hot ? 0f : 0.55f, true);
        }

        /// <summary>The place on the other side of him, seen from his lord.</summary>
        private Vector3 FarSide(PlayerController p)
        {
            Vector3 me = _man.transform.position, to = MathUtil.Flat(p.transform.position - me);
            float far = to.magnitude;
            Vector3 goal = me + (far > 0.3f ? to / far : _man.transform.forward) * Mathf.Clamp(far + 4f, RivalRules.LineShort, RivalRules.LineLong);
            if (Game.Cam != null && _beast != null) goal = RivalRules.Aside(p.transform.position, Game.Cam.transform.position, goal, _beast.transform.position);
            return Inside(goal);
        }

        /// <summary>The longest reach whose whole quarter stays on the floor of the ring.</summary>
        private float SweepReach(Vector3 me, Vector3 dir, float reach)
        {
            for (; reach > 4.5f; reach -= 0.5f)
            {
                bool all = true;
                for (int i = -2; i <= 2 && all; i++) all = MathUtil.FlatDistance(me + GreatRules.Turned(dir, i * RivalRules.SweepWide * 0.25f) * reach, _place.Centre) < RingPlace.Radius + 0.6f;
                if (all) return reach;
            }
            return reach;
        }

        private void TickSweep(PlayerController p, Vector3 me, Vector3 him, float k)
        {
            _man.RivalHold(me, 0f, _beast.transform.position);
            _man.RivalRaise(0.4f + 0.6f * k);
            Vector3 palm = _man.RivalHand, heart = _beast.ChestPosition;
            if (_moveT < _sign)
            {
                _palmWas = palm;
                _heartWas = heart;
                _himWas = him;
                return;
            }
            if (_do != BeastDo.Sweep)
            {
                _do = BeastDo.Sweep;
                _beast.SkyAct(CreatureAction.Roar, 0.5f, 0.1f, 0.4f);
                BattleSounds.Play(BattleSounds.Clip.Beam, WarFamily.Glass, heart, 0.9f, 0.7f);
            }
            float run = (_moveT - _sign) / RivalRules.SweepSeconds(_hard), along, off;
            if (!_struck && BondLineRules.Touches(_palmWas, _heartWas, _himWas, palm, heart, him, RivalRules.LineHalf + 0.25f, out along, out off))
            {
                _struck = true;
                if (RivalRules.LineMeets(Feet(p)))
                {
                    Vector3 line = MathUtil.Flat(heart - palm).normalized;
                    Hit(p, palm, GreatRules.Turned(line, 90f * _side), true, true);
                    BondLineFx.Cut(p.ChestPosition, line, WarFamily.Glass, 1f);
                    if (p.Health.LastBlocked)
                    {
                        // The line stops at his guard, and the pull goes through both of them.
                        SayOnce(6, 2.5f);
                        Reel(RivalRules.Reel);
                        return;
                    }
                }
            }
            _palmWas = palm;
            _heartWas = heart;
            _himWas = him;
            if (run >= 1f) EndMove();
        }

        /// <summary>Both lose their footing for a moment: his chance.</summary>
        private void Reel(float seconds)
        {
            EndMove();
            _rest += seconds;
            _man.RingSway(seconds);
            if (_beast != null && !_beast.IsDead && _beast.Led) _beast.SkyAct(CreatureAction.Stagger, seconds, 0.1f, 0.9f);
            _do = BeastDo.Stand;
            BattleSounds.Play(BattleSounds.Clip.WardBreak, WarFamily.Glass, _man.ChestPosition, 0.9f, 1.1f);
        }

        private void TickTrade(PlayerController p, Vector3 me, Vector3 him, float k)
        {
            if (!_struck)
            {
                _man.RivalHold(me, 0f, him);
                _man.RivalRaise(k);
                if (_moveT < _sign) return;
                _struck = true;
                Vector3 its = _beast.transform.position, up = Vector3.up;
                BondLineFx.Trade(me + up, its + up, WarFamily.Glass, 0.25f);
                BattleSounds.Play(BattleSounds.Clip.Slip, WarFamily.Glass, me, 0.9f, 0.8f);
                Vector3 to = Inside(its);
                _from = me;
                _to = to;
                _man.RivalPlace(PedManager.Ground(to + up * 0.5f) + up * 0.02f, MathUtil.YawOf(him - to));
                _beast.LedSet(me, MathUtil.YawOf(him - me), Vector3.zero, true, 0.02f);
                _palmWas = _man.RivalHand;
                _heartWas = _beast.ChestPosition;
                _man.RivalSwing(MeleeAnim.SpinSlash, false, 0.2f, 0.4f, 0f);
                _beast.SkyAct(CreatureAction.Claw, 0.45f, 0.15f, 0.4f);
                return;
            }
            float t = _moveT - _sign;
            _man.RivalHold(_man.transform.position, 0f, him);
            _man.RivalSwing(MeleeAnim.SpinSlash, false, 0.2f, 0.4f, t / 0.5f);
            if (_blow == 0 && t > 0.14f)
            {
                _blow = 1;
                PetUnleashFx.Wave(WarFamily.Glass, _from, 0.4f, RivalRules.TradeRound, 0f, 0.22f, true);
                PetUnleashFx.Wave(WarFamily.Glass, _to, 0.4f, RivalRules.TradeRound, 0f, 0.22f, true);
                BattleSounds.Play(BattleSounds.Clip.HitBig, WarFamily.Glass, _to, 0.9f, 0.9f);
                bool a = MathUtil.FlatDistance(him, _from) < RivalRules.TradeRound + 0.3f, b = MathUtil.FlatDistance(him, _to) < RivalRules.TradeRound + 0.3f;
                if ((a || b) && Feet(p) < 1.6f) Hit(p, a ? _from : _to, him - (a ? _from : _to), true, false);
            }
            if (t > 0.6f) EndMove();
        }

        private void TickClaws(PlayerController p, Vector3 me, Vector3 him, float dt)
        {
            if (_moveT < _sign)
            {
                _man.RivalHold(me, 0f, me + _dir * 4f);
                _man.RivalSwing(MeleeAnim.SlashRight, false, 0.45f, 0.3f, 0.4f * _moveT / _sign);
                return;
            }
            float t = _moveT - _sign, one = RivalRules.ClawPause;
            int now = Mathf.Min(RivalRules.Claws - 1, Mathf.FloorToInt(t / one));
            // He follows him slowly while he swings, so a step aside gets out of it.
            Vector3 want = MathUtil.Flat(him - me).normalized;
            _dir = Vector3.RotateTowards(_dir, want, 70f * Mathf.Deg2Rad * dt, 0f);
            _man.RivalHold(me + _dir * 2f, MathUtil.FlatDistance(me, him) > 2f ? 3.4f : 0f, me + _dir * 4f);
            _man.RivalSwing((now & 1) == 0 ? MeleeAnim.SlashRight : MeleeAnim.SlashLeft, (now & 1) != 0, 0.25f, 0.5f, 0.25f + 0.75f * Mathf.Repeat(t, one) / one);
            if (_blow < RivalRules.Claws && t >= _blow * one + 0.1f)
            {
                _blow++;
                BattleSounds.Play(BattleSounds.Clip.Swing, WarFamily.Glass, _man.ChestPosition, 0.8f, 0.8f + 0.06f * _blow);
                Vector3 off = MathUtil.Flat(him - me);
                BattleFx.Shards(WarFamily.Glass, me + Vector3.up * 1.5f + _dir * 1.8f, _dir, 9f, 0.5f, 0.12f, 0.35f, 6);
                if (off.magnitude < RivalRules.ClawReach + 0.4f && Vector3.Angle(_dir, off) < RivalRules.ClawHalf + 6f && Feet(p) < 2.4f) Hit(p, me, off, true, _blow == RivalRules.Claws);
            }
            if (t > RivalRules.Claws * one + 0.25f) EndMove();
        }

        private void TickRush(PlayerController p, Vector3 me, float k, float was)
        {
            if (_moveT < _sign)
            {
                _man.RivalHold(me, 0f, _to);
                _man.RivalSwing(MeleeAnim.Thrust, false, 0.6f, 0.3f, 0.55f * k);
                return;
            }
            float a = Mathf.Clamp01((was - _sign) / RivalRules.RushSeconds), b = Mathf.Clamp01((_moveT - _sign) / RivalRules.RushSeconds);
            Vector3 way = _to - _from;
            if (!_spoken)
            {
                _spoken = true;
                BattleSounds.Play(BattleSounds.Clip.Special, WarFamily.Glass, _man.ChestPosition, 1f, 0.8f);
                if (_one != null) _one.Burn(0.5f);
            }
            _man.RivalHold(me, 0f, _to + _dir * 4f);
            _man.RivalSwing(MeleeAnim.Thrust, false, 0.6f, 0.3f, 0.6f + 0.4f * b);
            if (a < 1f)
            {
                Vector3 at = PedManager.Ground(_from + way * b + Vector3.up * 0.8f) + Vector3.up * 0.02f;
                _man.RivalPlace(at, MathUtil.YawOf(_dir));
                BattleFx.Shards(WarFamily.Glass, at + Vector3.up * 1.2f, -_dir, 6f, 0.6f, 0.14f, 0.4f, 3);
                if (!_struck && Feet(p) < 2.2f && RivalRules.InLane(_from + way * a, _dir, way.magnitude * (b - a), RivalRules.RushWide, p.transform.position, 0.45f))
                {
                    _struck = true;
                    Hit(p, at, _dir, true, true);
                }
            }
            if (_moveT > _sign + RivalRules.RushSeconds + 0.4f) EndMove();
        }

        private void TickInheritance(PlayerController p, Vector3 me, float k)
        {
            _man.RivalHold(me, 0f, me + _dir * 6f);
            _man.RivalRaise(1f);
            // A great attack thrown against it meets it: both of the two lose their footing.
            if (!_struck && Game.Bonds != null && Game.Bonds.GreatHolds)
            {
                SayOnce(10, 3f);
                Reel(RivalRules.GreatReel);
                return;
            }
            if (_struck || _moveT < _sign + 0.12f)
            {
                if (_struck && _moveT > _sign + 1.1f) EndMove();
                return;
            }
            _struck = true;
            BattleSounds.Play(BattleSounds.Clip.ClashWin, WarFamily.Glass, me + _dir * 8f, 1f, 0.55f);
            if (Game.Cam != null) Game.Cam.Shake(0.6f);
            if (Feet(p) < 5f && RivalRules.InLane(me, _dir, RivalRules.LaneLong, RivalRules.LaneWide, p.transform.position, 0.3f)) Hit(p, me, _dir, false, true);
        }

        // ================================================================== a blow

        private float Feet(PlayerController p) { return p.Mounted && !p.MountAir ? 0f : p.transform.position.y - _floor; }

        /// <summary>One blow of the two on him, through every answer he has.</summary>
        private void Hit(PlayerController p, Vector3 from, Vector3 way, bool block, bool heavy)
        {
            _man.RivalHurt(p, RivalRules.Raw(_move, _hard, CombatPressureRules.IncomingDamage((DifficultyLevel)Mathf.Clamp(_hard, 0, 2))), MathUtil.Flat(way), RivalRules.Best(_move), block, heavy);
        }

        private void Bolt(Vector3 from, PlayerController p)
        {
            _man.RivalBolt(from, p.ChestPosition - from, RivalRules.Raw(RivalMove.Panes, _hard, CombatPressureRules.IncomingDamage((DifficultyLevel)Mathf.Clamp(_hard, 0, 2))), RivalRules.Best(RivalMove.Panes));
            BattleSounds.Play(BattleSounds.Clip.Bolt, WarFamily.Glass, from, 0.8f, 1f);
        }

        // ================================================================== Vesk, step by step

        /// <summary>One frame of Vesk while it is led.</summary>
        public void StepBeast(float dt)
        {
            PlayerController p = Game.Player;
            if (_beast == null || p == null) return;
            Vector3 at = _beast.transform.position, me = _man != null ? _man.transform.position : at, him = p.transform.position;
            switch (_do)
            {
                case BeastDo.Keep: _beast.LedGo(FarSide(p), 7.5f, him, dt); return;
                case BeastDo.Go: _beast.LedGo(_to, 17f, me, dt); return;
                case BeastDo.Join: _beast.LedGo(me, 8f, me, dt); return;
                case BeastDo.Leap:
                {
                    float k = Mathf.Clamp01((_moveT / Mathf.Max(0.1f, _sign) - 0.25f) / 0.72f);
                    if (k <= 0f)
                    {
                        _beast.LedGo(at, 0f, _to, dt);
                        return;
                    }
                    Vector3 to = Vector3.Lerp(_leapFrom, _to, k), way = _to - _leapFrom;
                    to.y = Mathf.Lerp(_leapFrom.y, _to.y, k) + Mathf.Sin(k * Mathf.PI) * 3.6f;
                    _beast.LedSet(to, MathUtil.YawOf(way), k < 1f ? (to - at) / Mathf.Max(0.001f, dt) : Vector3.zero, k >= 1f, dt);
                    return;
                }
                case BeastDo.Sweep:
                {
                    float k = Mathf.Clamp01((_moveT - _sign) / RivalRules.SweepSeconds(_hard));
                    Vector3 to = RivalRules.Round(me, _to, _side, k), way = GreatRules.Turned(MathUtil.Flat(to - me).normalized, 90f * _side);
                    to.y = at.y;
                    _beast.LedSet(to, MathUtil.YawOf(way), way * (_reach * RivalRules.SweepWide * Mathf.Deg2Rad / RivalRules.SweepSeconds(_hard)), true, dt);
                    return;
                }
                default: _beast.LedGo(at, 0f, _phase == Phase.Leave ? me : him, dt); return;
            }
        }
    }
}
