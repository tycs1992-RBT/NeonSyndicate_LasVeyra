using UnityEngine;

namespace NeonSyndicate
{
    // The fight of a pair: how the two walk round the fighters, and their attacks. Every attack has one sign first (a mark on the
    // ground and a sound), then the blow, and one plain answer. Only one sign of a pair is out at a time.
    public sealed partial class WardenPair
    {
        private enum BeastDo { Stand, Follow, Enter, Keep, Move, Join, Lie }

        private WardenMove _move, _last;
        private WardenSpec _spec;
        private float _moveT, _sign, _rest, _beastOff;
        private bool _struck, _byBeast, _firstSlam = true;
        private int _hitMask;
        private Vector3 _from, _dir, _aimAt, _leapFrom, _manFrom, _beastFrom;
        private float _blowAt;
        private TellMark _markA, _markB;
        private BeastDo _beastDo;
        private bool _beastSet, _beastGround;
        private Vector3 _beastPos, _beastVel;
        private float _beastYaw;
        private string _done = "";

        // ================================================================== one frame of the fight

        private void TickFight(float dt)
        {
            Worth();
            Vector3 me = _man.transform.position;
            if (_phase == Phase.Two) Floors();
            else if (_man.Health.Health <= WardenRules.FloorHealth)
            {
                BeginFall(true);
                return;
            }
            if (_phase != Phase.Two && _phase != Phase.One) return;
            TickAnswer(dt);
            if (_phase != Phase.Two && _phase != Phase.One) return;
            if (_move != WardenMove.None)
            {
                TickMove(dt);
                return;
            }
            if (_aim == null)
            {
                Stand(_run.Site.Centre);
                if (_beastDo != BeastDo.Lie) _beastDo = BeastDo.Stand;
                return;
            }
            Walk(dt, me);
            _rest -= dt;
            if (_rest > 0f || _hang > 0f || _run.Quiet) return;
            bool manActs = !_manDown && _man.RivalQuiet, beastActs = _beast != null && !_beastDown && _beast.Led && !_one;
            if (!manActs && !beastActs) return;
            float far = MathUtil.FlatDistance(me, _aim.Feet);
            WardenMove next = WardenRules.Next(_i, _one, beastActs, ThreadUp, far, _last, _run.Book.Roll());
            WardenSpec s = WardenRules.Spec(next, false);
            // One of the two lies or reels: the other one strikes alone.
            if (!_one && !manActs && s.Who != WardenWho.Beast) next = _i == 0 ? WardenMove.BrallCharge : _i == 1 ? WardenMove.SivDive : WardenMove.MaelMaw;
            if (!_one && !beastActs && s.Who != WardenWho.Man) next = WardenMove.Cut;
            if (_one && !manActs) return;
            if (next == WardenMove.Cut && far > WardenRules.Far) return;
            BeginMove(next);
        }

        /// <summary>Between the attacks the two walk round their fighters, three to nine metres off, on opposite sides.</summary>
        private void Walk(float dt, Vector3 me)
        {
            _round += dt * (_i == 1 ? 22f : 13f) * _quick;
            if (_manDown || _hang > 0f)
            {
                Stand(_aim.Feet);
            }
            else
            {
                // Near enough for fists, and never faster away than a fighter walks up to them.
                float ring = WardenRules.Ring(_i);
                Vector3 goal = WardenRules.Round(_aim.Feet, _round, ring);
                float off = MathUtil.FlatDistance(me, goal), pace = MathUtil.FlatDistance(me, _aim.Feet) < ring ? 1.6f : _i == 1 ? 5f : 3.2f;
                _man.RivalHold(goal, off > 0.8f ? pace * _quick : 0f, _aim.Feet);
                if (_i == 0) _man.RivalRaise(0.85f);
            }
            if (_beastDo != BeastDo.Lie && _thrownT <= 0f) _beastDo = _hang > 0f ? BeastDo.Stand : BeastDo.Keep;
        }

        // ================================================================== an attack

        private void BeginMove(WardenMove m)
        {
            _spec = WardenRules.Spec(m, m == WardenMove.GateSlam && _firstSlam);
            if (m == WardenMove.GateSlam) _firstSlam = false;
            // As one body the beast's attacks are his own (the maw in his chest).
            if (_one) _spec.Who = WardenWho.Man;
            _byBeast = _spec.Who == WardenWho.Beast;
            CharacterBase by = _byBeast ? (CharacterBase)_beast : _man;
            BattleFighter t = _byBeast && _aim2 != null ? _aim2 : _aim;
            if (by == null || t == null) return;
            _move = m;
            _last = m;
            _moveT = 0f;
            _struck = false;
            _hitMask = 0;
            _sign = WardenRules.Sign(_spec.Sign, _quick, _run.Press);
            _manFrom = _man.transform.position;
            _beastFrom = _beast != null ? _beast.transform.position : _manFrom;
            _from = by.transform.position;
            _from.y = _run.Site.Floor(_from).y;
            _aimAt = _run.Site.Floor(t.Feet);
            _dir = WardenRules.Unit(_aimAt - _from);
            _leapFrom = by.transform.position;
            switch (_spec.Shape)
            {
                case WardenShape.RingSelf:
                    _from += _dir * 1.2f;
                    _markA = BattleFx.Ring(_from, _spec.Reach, _f, _sign);
                    break;
                case WardenShape.RingAim:
                    _markA = BattleFx.Ring(_aimAt, _spec.Reach, _f, _sign);
                    break;
                case WardenShape.Lane:
                    _markA = BattleFx.Line(_from, _from + _dir * _spec.Reach, _spec.Wide * 2f, _f, _sign);
                    break;
                case WardenShape.Cone:
                    _markA = BattleFx.Cone(_from, _dir, _spec.Reach, _spec.Wide, _f, _sign);
                    break;
                case WardenShape.Thread:
                {
                    // Both run the same way, across their own thread, so it sweeps whatever stands between them.
                    Vector3 along = WardenRules.Unit(_beastFrom - _manFrom), mid = (_manFrom + _beastFrom) * 0.5f;
                    Vector3 across = new Vector3(along.z, 0f, -along.x);
                    if (Vector3.Dot(across, _aimAt - mid) < 0f) across = -across;
                    _dir = across;
                    _from = _run.Site.Floor(mid);
                    _markA = BattleFx.Line(_from, _from + _dir * _spec.Reach, Mathf.Clamp(MathUtil.FlatDistance(_manFrom, _beastFrom), 5f, 16f), _f, _sign);
                    if (_thread != null) _thread.Sweeping = true;
                    break;
                }
            }
            bool big = _spec.Heavy || _spec.Shape == WardenShape.Thread;
            BattleSounds.Play(big ? BattleSounds.Clip.TellBig : BattleSounds.Clip.Tell, _f, by.ChestPosition, 0.9f, 0.86f);
            if (!_byBeast)
            {
                BattleFx.Flare(_man.Rig != null ? _man.Rig.HandR : null, _f, big ? 0.9f : 0.6f, _sign);
                if (_suit != null && big) _suit.Roar(_sign + 0.4f);
                if (_suit != null && _spec.Motion == WardenMotion.Leap) _suit.Open(1f);
            }
            if (_spec.Who != WardenWho.Man && _beast != null)
            {
                _beast.SkyAct(m == WardenMove.MaelMaw ? CreatureAction.Breath : CreatureAction.Roar, _sign, 0.2f, 0.9f);
                if (_beastKind != null && big) CreatureAudio.Play(_beastKind, CreatureCry.Roar, _beast.ChestPosition, 2.6f);
            }
            _done = _done.Length > 120 ? m.ToString() : _done + (_done.Length > 0 ? "," : "") + m;
        }

        private void CancelMarks()
        {
            if (_markA != null) _markA.Cancel();
            if (_markB != null) _markB.Cancel();
            _markA = _markB = null;
        }

        /// <summary>The attack is over, whether it landed or was broken off.</summary>
        private void EndMove()
        {
            if (_move == WardenMove.None) return;
            _move = WardenMove.None;
            CancelMarks();
            if (_thread != null) _thread.Sweeping = false;
            if (_suit != null) _suit.Open(0.3f);
            Rehold();
            if (_beastDo == BeastDo.Move) _beastDo = BeastDo.Keep;
            _beastSet = false;
            _rest = WardenRules.Rest(_i, _one, _quick, _run.Press, _run.Book.Roll());
        }

        /// <summary>His arms come down, and his own attacks stay asleep: the pair alone says when he strikes.</summary>
        private void Rehold()
        {
            if (_man == null) return;
            _man.RivalFree(0.5f);
            _man.RivalHold(_man.transform.position, 0f, _man.transform.position + _man.transform.forward * 4f);
        }

        private static MeleeAnim SwingOf(WardenMove m)
        {
            switch (m)
            {
                case WardenMove.Stitch:
                case WardenMove.HookPull: return MeleeAnim.Thrust;
                case WardenMove.GateSweep:
                case WardenMove.ThreadSweep: return MeleeAnim.SpinSlash;
                case WardenMove.HuntClaws: return MeleeAnim.SlashLeft;
                default: return MeleeAnim.SlashRight;
            }
        }

        private void TickMove(float dt)
        {
            _moveT += dt;
            // A hard hit or a fall breaks it off; so does the striker going down.
            if ((!_byBeast || _spec.Who == WardenWho.Both) && (_man.IsStaggered || _man.IsRagdolled || _manDown))
            {
                EndMove();
                return;
            }
            if (_spec.Who != WardenWho.Man && (_beast == null || _beastDown))
            {
                EndMove();
                return;
            }
            float k = Mathf.Clamp01(_moveT / _sign), after = _moveT - _sign;
            Vector3 me = _man.transform.position;
            bool manMoves = _spec.Who != WardenWho.Beast;
            if (manMoves)
            {
                _man.RivalHold(me, 0f, me + _dir * 5f);
                _man.RivalSwing(SwingOf(_move), false, 0.6f, 0.3f, after < 0f ? 0.55f * k : 0.6f + 0.4f * Mathf.Clamp01(after / 0.35f));
            }
            else
            {
                // The other one waits and watches: never two blows at once.
                Stand(_aim != null ? _aim.Feet : me + _man.transform.forward);
            }
            if (_spec.Who != WardenWho.Man) _beastDo = BeastDo.Move;
            float tail = 0.5f;
            switch (_spec.Motion)
            {
                case WardenMotion.Leap:
                {
                    Vector3 land = _aimAt - _dir * 1.4f, at = Vector3.Lerp(_leapFrom, land, k);
                    at.y = Mathf.Lerp(_leapFrom.y, land.y, k) + WardenRules.Arc(k, _byBeast ? 7f : 4.5f);
                    float yaw = MathUtil.YawOf(_dir);
                    if (_byBeast) BeastAt(at, yaw, k >= 1f, dt);
                    else if (after < 0.1f) _man.RivalPlace(at + Vector3.up * 0.02f, yaw);
                    break;
                }
                case WardenMotion.Rush:
                {
                    tail = _spec.Shape == WardenShape.Thread ? 1.15f : 0.5f;
                    if (after < 0f) break;
                    float run = _spec.Shape == WardenShape.Thread ? 1f : 0.35f, b = Mathf.Clamp01(after / run), far = _spec.Reach - (_spec.Shape == WardenShape.Thread ? 0f : 1.5f);
                    float yaw = MathUtil.YawOf(_dir);
                    if (manMoves && b < 1f) _man.RivalPlace(_run.Site.Floor(_manFrom + _dir * (far * b)) + Vector3.up * 0.02f, yaw);
                    if (_spec.Who != WardenWho.Man) BeastAt(_beastFrom + _dir * (far * b), yaw, !WardenRules.BeastFlies(_i), dt);
                    if (_spec.Shape == WardenShape.Thread && b < 1f) ThreadStrikes();
                    break;
                }
                default:
                    if (_spec.Who != WardenWho.Man) BeastAt(_beastFrom, MathUtil.YawOf(_dir), !WardenRules.BeastFlies(_i), dt);
                    break;
            }
            if (after < 0f) return;
            if (!_struck)
            {
                _struck = true;
                Strike();
                if (_move == WardenMove.None) return;
            }
            if (after > tail) EndMove();
        }

        /// <summary>The blow itself: light, sound, and everybody of the party who stands in its shape.</summary>
        private void Strike()
        {
            CharacterBase by = _byBeast ? (CharacterBase)_beast : _man;
            Vector3 up = Vector3.up;
            switch (_spec.Shape)
            {
                case WardenShape.RingSelf:
                case WardenShape.RingAim:
                {
                    Vector3 c = _spec.Shape == WardenShape.RingSelf ? _from : _aimAt;
                    PetUnleashFx.Wave(_f, c, 0.4f, _spec.Reach, 0f, 0.3f, true);
                    BattleSounds.Play(BattleSounds.Clip.HitBig, _f, c, 1f, 0.8f);
                    if (Game.Cam != null) Game.Cam.Shake(0.3f);
                    break;
                }
                case WardenShape.Lane:
                    BattleFx.Shards(_f, _from + up * 1.1f + _dir * 2f, _dir, 12f, 0.5f, 0.16f, 0.45f, 8);
                    BattleSounds.Play(BattleSounds.Clip.Special, _f, _from, 1f, 0.8f);
                    break;
                case WardenShape.Cone:
                    BattleFx.Shards(_f, _from + up * 1.3f + _dir * 1.6f, _dir, 9f, 0.7f, 0.12f, 0.35f, 6);
                    BattleSounds.Play(BattleSounds.Clip.Swing, _f, _from, 0.9f, 0.85f);
                    break;
                case WardenShape.Thread:
                    BattleSounds.Play(BattleSounds.Clip.Beam, _f, _from, 0.9f, 0.8f);
                    return;
            }
            if (_suit != null && !_byBeast) _suit.Burn(0.4f);
            if (_byBeast && _beast != null) _beast.SkyAct(_move == WardenMove.BrallCharge ? CreatureAction.Slam : _move == WardenMove.MaelMaw ? CreatureAction.Bite : CreatureAction.Pounce, 0.5f, 0.1f, 0.4f);
            _blowAt = Time.time;
            for (int i = 0; i < _run.Party.Count; i++)
            {
                BattleFighter f = _run.Party[i];
                if (!_run.Book.IsUp(i) || !f.Here) continue;
                if (_spec.Low && HeartRun.Over(f, _from.y)) continue;
                if (!WardenRules.Reaches(in _spec, f.Feet, _from, _dir, _aimAt, 0.35f)) continue;
                bool hit = Blow(f, i, by, by.transform.position);
                if (hit && _spec.Motion == WardenMotion.Pull)
                {
                    // The hook drags whoever it caught to his feet.
                    Vector3 back = MathUtil.Flat(_man.transform.position - f.Feet);
                    f.Throw(back.normalized * Mathf.Clamp(back.magnitude * 1.4f, 4f, 12f) + up * 3f, 0.8f);
                }
            }
        }

        /// <summary>One blow on one fighter, through every answer that fighter has. True when it landed.</summary>
        private bool Blow(BattleFighter f, int index, CharacterBase by, Vector3 from)
        {
            _hitMask |= 1 << index;
            _striking = index;
            _strikingBeast = by != null && by == (CharacterBase)_beast;
            _blowAt = Time.time;
            bool hit = f.Struck(_run.Harm(Mathf.Min(_spec.Share, WardenRules.MostShare)), from, by, _f, _spec.Best, _spec.Block, _spec.Heavy);
            _lastStruck = index;
            _striking = -1;
            return hit;
        }

        /// <summary>The white thread sweeps low over the ground: whoever it passes and is not in the air is cut once.</summary>
        private void ThreadStrikes()
        {
            if (_thread == null || _thread.IsCut || _beast == null) return;
            Vector3 a = _man.transform.position, b = _beast.transform.position;
            for (int i = 0; i < _run.Party.Count; i++)
            {
                if ((_hitMask & (1 << i)) != 0) continue;
                BattleFighter f = _run.Party[i];
                if (!_run.Book.IsUp(i) || !f.Here || HeartRun.Over(f, _from.y)) continue;
                if (WardenRules.OffLine(f.Feet, a, b) > _spec.Wide) continue;
                Blow(f, i, _man, f.Feet - _dir);
            }
        }

        // ================================================================== the beast, step by step

        private void BeastAt(Vector3 at, float yaw, bool ground, float dt)
        {
            if (_beast == null) return;
            _beastVel = dt > 0f ? (at - _beastPos) / dt : Vector3.zero;
            if (_beastVel.sqrMagnitude > 900f) _beastVel = _beastVel.normalized * 30f;
            _beastPos = at;
            _beastYaw = yaw;
            _beastGround = ground;
            _beastSet = true;
        }

        /// <summary>One frame of the beast while it is led (called by its own body).</summary>
        public void StepBeast(float dt)
        {
            if (_beast == null || _man == null) return;
            Vector3 at = _beast.transform.position, me = _man.transform.position;
            Vector3 face = _aim2 != null ? _aim2.Feet : _run.Site.Centre;
            bool flies = WardenRules.BeastFlies(_i);
            switch (_beastDo)
            {
                case BeastDo.Move:
                    if (_beastSet) _beast.LedSet(_beastPos, _beastYaw, _beastVel, _beastGround, dt);
                    else _beast.LedGo(at, 0f, face, dt);
                    return;
                case BeastDo.Enter:
                {
                    Vector3 right = Vector3.Cross(Vector3.up, MathUtil.Flat(_run.Site.Centre - _enter).normalized);
                    Vector3 to = _enter + right * (_i == 1 ? 1.5f : 4.5f) + Vector3.up * (_beastOff + (_i == 1 ? -1.2f : 0f));
                    _beast.LedSet(to, MathUtil.YawOf(MathUtil.Flat(_run.Site.Centre - to)), Vector3.zero, false, dt);
                    return;
                }
                case BeastDo.Follow:
                {
                    Vector3 right = _man.transform.right;
                    _beast.LedGo(me + right * 4.5f - _man.transform.forward * 1.5f, 4.5f, _run.Site.Centre, dt);
                    return;
                }
                case BeastDo.Join:
                    _beast.LedGo(me, 11f, me, dt);
                    return;
                case BeastDo.Keep:
                {
                    // Always on the other side of whoever it means.
                    Vector3 goal = WardenRules.Round(face, _round + 180f, flies ? 8.5f : 7.2f);
                    if (!flies)
                    {
                        _beast.LedGo(goal, 6.5f * _quick, face, dt);
                        return;
                    }
                    goal.y = _run.Site.Floor(goal).y + 3.6f;
                    Vector3 to = Vector3.MoveTowards(at, goal, 10f * _quick * dt);
                    _beast.LedSet(to, MathUtil.YawOf(MathUtil.Flat(face - to)), dt > 0f ? (to - at) / dt : Vector3.zero, false, dt);
                    return;
                }
                default:
                    _beast.LedGo(at, 0f, face, dt);
                    return;
            }
        }
    }
}
