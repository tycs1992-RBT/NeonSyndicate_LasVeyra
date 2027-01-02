using UnityEngine;

namespace NeonSyndicate
{
    // The hands of an Echo: the slam and the ground pound, the volley, the lance, the palm, the pull, setting a mark off, the roll,
    // the bolts in the air and the Link to its pet. Each move is a short clock: the arms move through the body's own blows and
    // raised hand (NpcController.RivalSwing, RivalRaise), and at its moment the move lands on whoever is there.
    internal sealed partial class EchoMind
    {
        private struct Shot
        {
            public bool On;
            public GameObject Look, By;
            public Vector3 At, Last;
            public Aim To;
            public float Damage, Left;
        }

        private const int MostShots = 8, CutTable = 16;

        private readonly float[] _readyAt = new float[9];
        private readonly Shot[] _shots = new Shot[MostShots];
        private readonly float[] _cutAt = new float[HordeSwarm.Most];
        private readonly int[] _cutId = new int[CutTable];
        private readonly float[] _cutTime = new float[CutTable];
        private EchoMove _move;
        private float _moveT, _moveFor, _linkT, _linkEndAt = -999f, _linkTick;
        private bool _landed, _linkOn;
        private int _fired, _cutNext;
        private Aim _moveAim;
        private Vector3 _moveAt, _dodgeTo, _linkPetAt;

        internal bool LinkOn { get { return _linkOn; } }

        private int ReadyBits(float now)
        {
            int bits = 0;
            for (int i = 1; i < _readyAt.Length; i++) if (now >= _readyAt[i]) bits |= 1 << i;
            return bits;
        }

        private void TryMove(float now)
        {
            Vector3 me = _n.transform.position, at = At(ref _aim);
            EchoMove m = EchoRules.Choose(_which, MathUtil.FlatDistance(me, at), _aimHigh, _near, _aimMarked, ReadyBits(now));
            if (m != EchoMove.None) Begin(m, now);
        }

        private void Begin(EchoMove m, float now)
        {
            _move = m;
            _moveT = 0f;
            _moveFor = Mathf.Max(0.1f, EchoRules.Seconds(m));
            _landed = false;
            _fired = 0;
            _moveAim = _aim;
            _readyAt[(int)m] = now + EchoRules.Wait(m);
            Vector3 me = _n.transform.position;
            switch (m)
            {
                case EchoMove.Slam:
                case EchoMove.Pound:
                    BattleSounds.FamilyPlay(FamilySound.Swing, _fam, _n.ChestPosition, 0.5f);
                    break;
                case EchoMove.Pull:
                    _moveAt = At(ref _aim);
                    _moveAt.y = me.y;
                    Say(0, now);
                    break;
                case EchoMove.Dodge:
                {
                    _wantDodge = false;
                    Vector3 away = MathUtil.Flat(me - _dodgeFrom);
                    away = away.sqrMagnitude > 0.01f ? away.normalized : -_n.transform.forward;
                    Vector3 way = (away * 0.6f + Vector3.Cross(Vector3.up, away) * _side).normalized;
                    _side = -_side;
                    _dodgeTo = me + way * 4f;
                    _n.Anim.DodgeDir = _n.transform.InverseTransformDirection(way);
                    BattleSounds.Play(BattleSounds.Clip.Slip, _fam, _n.ChestPosition, 0.4f, 1f);
                    break;
                }
            }
        }

        private void TickMove(float dt)
        {
            _moveT += dt;
            float k = Mathf.Clamp01(_moveT / _moveFor), at = EchoRules.LandsAt(_move);
            bool lands = !_landed && k >= at;
            if (lands) _landed = true;
            switch (_move)
            {
                case EchoMove.Slam:
                    _n.RivalSwing(_which == EchoRules.Ashka ? MeleeAnim.Slam : MeleeAnim.Hook, false, at, 0.2f, k);
                    if (lands) LandSlam();
                    break;
                case EchoMove.Pound:
                    _n.RivalSwing(MeleeAnim.Overhead, false, at, 0.2f, k);
                    if (lands) LandPound();
                    break;
                case EchoMove.Volley:
                    _n.RivalRaise(k * 3f);
                    while (_fired < 3 && k >= at + 0.2f * _fired)
                    {
                        _fired++;
                        if (Alive(ref _moveAim)) Fire(Hand(), _moveAim, EchoRules.Damage(EchoMove.Volley), _n.gameObject);
                    }
                    break;
                case EchoMove.Palm:
                    _n.RivalRaise(k * 3f);
                    if (lands && Alive(ref _moveAim)) Fire(Hand(), _moveAim, EchoRules.Damage(EchoMove.Palm), _n.gameObject);
                    break;
                case EchoMove.Lance:
                    _n.RivalRaise(k * 3f);
                    if (lands) LandLance();
                    break;
                case EchoMove.Pull:
                    _n.RivalRaise(k * 2f);
                    if (k > 0.15f && !_landed) PullStep(dt);
                    if (lands) LandPull();
                    break;
                case EchoMove.SetOff:
                    _n.RivalRaise(k * 3f);
                    if (lands) LandSetOff();
                    break;
                case EchoMove.Dodge:
                    _n.Anim.DodgeT = k;
                    break;
            }
            if (k >= 1f) EndMove();
        }

        private void EndMove()
        {
            _move = EchoMove.None;
            if (_n == null) return;
            _n.Anim.AttackT = -1f;
            _n.Anim.DodgeT = -1f;
            _n.RivalRaise(0f);
        }

        // ------------------------------------------------------------------ landings

        private bool InSlam(Vector3 p, Vector3 me, Vector3 ahead)
        {
            Vector3 d = MathUtil.Flat(p - me);
            return Mathf.Abs(p.y - me.y) < 3f && d.magnitude <= EchoRules.SlamReach && (d.sqrMagnitude < 0.25f || Vector3.Angle(ahead, d) <= EchoRules.SlamHalfAngle);
        }

        private void LandSlam()
        {
            Vector3 me = _n.transform.position, ahead = _n.transform.forward;
            float damage = EchoRules.Damage(EchoMove.Slam);
            for (int i = 0; i < _foeCount; i++)
            {
                CharacterBase c = _foes[i];
                if (c != null && !c.IsDead && InSlam(c.ChestPosition, me, ahead)) Hurt(c, c.ChestPosition, damage, me, _n.gameObject, true);
            }
            HordeSwarm swarm = _run.Swarm;
            if (swarm != null)
            {
                int hit = 0;
                for (int i = 0; i < HordeSwarm.Most && hit < 8; i++)
                {
                    if (!swarm.Lives(i)) continue;
                    Vector3 p = swarm.At(i);
                    if (!InSlam(p, me, ahead)) continue;
                    hit++;
                    Hurt(swarm.BodyOf(i), p, damage, me, _n.gameObject, true);
                }
            }
            // The aim the act named hangs where no list finds it (a seal): the blow counts when it is in reach.
            CharacterBase named = BodyOf(ref _moveAim);
            if (named != null && _moveAim.Swarm < 0 && named == _asked && InSlam(named.ChestPosition, me, ahead) && !Listed(named)) Hurt(named, named.ChestPosition, damage, me, _n.gameObject, true);
            Vector3 at = me + ahead * 1.6f + Vector3.up * 0.2f;
            BattleFx.Impact(at, Vector3.up, _fam, 1.3f);
            BattleSounds.Play(BattleSounds.Clip.Zone, _fam, at, 0.55f, 1.15f);
        }

        private bool Listed(CharacterBase c)
        {
            for (int i = 0; i < _foeCount; i++) if (_foes[i] == c) return true;
            return false;
        }

        private void LandPound()
        {
            Vector3 me = _n.transform.position;
            float damage = EchoRules.Damage(EchoMove.Pound);
            int marks = 0;
            for (int i = 0; i < _foeCount; i++)
            {
                CharacterBase c = _foes[i];
                if (c == null || c.IsDead) continue;
                Vector3 p = c.ChestPosition;
                if (Mathf.Abs(p.y - me.y) > 3f || MathUtil.FlatDistance(p, me) > EchoRules.PoundReach) continue;
                Hurt(c, p, damage, me, _n.gameObject, true);
                // Ashka's pound leaves her mark for somebody else to set off.
                if (marks < 6 && !c.IsDead && ResonanceSystem.StateOf(c) == ResonanceState.None)
                {
                    marks++;
                    ResonanceSystem.Prime(c, ResonanceState.Kindled, true);
                    if (_run.Team != null) _run.Team.Marks(_f, c);
                }
            }
            HordeSwarm swarm = _run.Swarm;
            if (swarm != null)
            {
                for (int i = 0; i < HordeSwarm.Most; i++)
                {
                    if (!swarm.Lives(i)) continue;
                    Vector3 p = swarm.At(i);
                    if (Mathf.Abs(p.y - me.y) > 3f || MathUtil.FlatDistance(p, me) > EchoRules.PoundReach) continue;
                    Hurt(swarm.BodyOf(i), p, damage, me, _n.gameObject, true);
                }
            }
            PetUnleashFx.Wave(_fam, me, 0.4f, EchoRules.PoundReach, 0f, 0.3f, true);
            BattleFx.Impact(me + Vector3.up * 0.2f, Vector3.up, _fam, 2.1f);
            BattleSounds.Play(BattleSounds.Clip.Zone, _fam, me, 0.9f, 0.85f);
        }

        private void LandLance()
        {
            if (!Alive(ref _moveAim)) return;
            Vector3 from = Hand(), to = At(ref _moveAim);
            BattleFx.Cable(_fam, from, to, 0.25f);
            BattleFx.Impact(to, (from - to).normalized, _fam, 1.2f);
            BattleSounds.Play(BattleSounds.Clip.Beam, _fam, from, 0.6f, 1.1f);
            Hurt(BodyOf(ref _moveAim), to, EchoRules.Damage(EchoMove.Lance), from, _n.gameObject, true);
        }

        /// <summary>The crowd slides toward the middle of the pull.</summary>
        private void PullStep(float dt)
        {
            HordeSwarm swarm = _run.Swarm;
            if (swarm == null) return;
            for (int i = 0; i < HordeSwarm.Most; i++)
            {
                if (!swarm.Lives(i)) continue;
                Vector3 p = swarm.Agents[i].Pos, d = MathUtil.Flat(_moveAt - p);
                float far = d.magnitude;
                if (far > EchoRules.PullReach || far < 1.2f || Mathf.Abs(p.y - _moveAt.y) > 3f) continue;
                swarm.Agents[i].Pos = p + d / far * Mathf.Min(6f * dt, far - 1.2f);
            }
        }

        private void LandPull()
        {
            float damage = EchoRules.Damage(EchoMove.Pull);
            Vector3 from = _n.transform.position;
            for (int i = 0; i < _foeCount; i++)
            {
                CharacterBase c = _foes[i];
                if (c == null || c.IsDead) continue;
                Vector3 p = c.ChestPosition;
                if (Mathf.Abs(p.y - _moveAt.y) < 3f && MathUtil.FlatDistance(p, _moveAt) < EchoRules.PullBall) Hurt(c, p, damage, from, _n.gameObject, false);
            }
            HordeSwarm swarm = _run.Swarm;
            if (swarm != null)
            {
                for (int i = 0; i < HordeSwarm.Most; i++)
                {
                    if (!swarm.Lives(i)) continue;
                    Vector3 p = swarm.At(i);
                    if (Mathf.Abs(p.y - _moveAt.y) < 3f && MathUtil.FlatDistance(p, _moveAt) < EchoRules.PullBall) Hurt(swarm.BodyOf(i), p, damage, from, _n.gameObject, false);
                }
            }
            PetUnleashFx.Wave(_fam, _moveAt, EchoRules.PullReach, 0.6f, 0f, 0.3f, false);
            BattleFx.Impact(_moveAt + Vector3.up * 0.6f, Vector3.up, _fam, 1.6f);
            BattleSounds.Play(BattleSounds.Clip.Zone, _fam, _moveAt, 0.7f, 0.7f);
        }

        /// <summary>Onn sets off the mark somebody else left: a line of light runs from the palm to it and on to the one at the screen.</summary>
        private void LandSetOff()
        {
            CharacterBase b = BodyOf(ref _moveAim);
            if (b == null || b.IsDead) return;
            Vector3 hand = Hand(), at = _moveAim.Swarm >= 0 ? At(ref _moveAim) : b.ChestPosition;
            if (ResonanceSystem.StateOf(b) == ResonanceState.None || !ResonanceSystem.SetOff(b, _fam, EchoRules.Damage(EchoMove.SetOff), _n.gameObject, BattleSource.Pet))
            {
                Fire(hand, _moveAim, EchoRules.Damage(EchoMove.Palm), _n.gameObject);
                return;
            }
            BattleFx.Cable(_fam, hand, at, 0.3f);
            BattleFighter mine = _run.Party.Mine;
            if (mine != null && mine.Here)
            {
                BattleFx.Cable(_fam, _n.ChestPosition, mine.Middle, 0.3f);
                mine.FillBar(0.04f);
            }
        }

        // ------------------------------------------------------------------ bolts

        /// <summary>One hand bolt that follows its aim and counts for the one who threw it.</summary>
        private void Fire(Vector3 from, Aim to, float damage, GameObject by)
        {
            for (int i = 0; i < MostShots; i++)
            {
                if (_shots[i].On) continue;
                _shots[i].On = true;
                _shots[i].At = from;
                _shots[i].To = to;
                _shots[i].Last = At(ref to);
                _shots[i].Damage = damage;
                _shots[i].By = by;
                _shots[i].Left = 3f;
                _shots[i].Look = BattleFx.Bolt(_fam, 0.6f);
                if (_shots[i].Look != null) _shots[i].Look.transform.position = from;
                BattleSounds.Play(BattleSounds.Clip.Bolt, _fam, from, 0.35f, 1f + 0.05f * i);
                return;
            }
        }

        private void TickShots(float dt)
        {
            for (int i = 0; i < MostShots; i++)
            {
                if (!_shots[i].On) continue;
                bool lives = Alive(ref _shots[i].To);
                if (lives) _shots[i].Last = At(ref _shots[i].To);
                Vector3 way = _shots[i].Last - _shots[i].At;
                float far = way.magnitude, step = 28f * dt;
                way = far > 0.001f ? way / far : Vector3.forward;
                _shots[i].Left -= dt;
                if (far <= step + 0.35f)
                {
                    if (lives && _shots[i].By != null) Hurt(BodyOf(ref _shots[i].To), _shots[i].Last, _shots[i].Damage, _shots[i].At, _shots[i].By, false);
                    BattleFx.Impact(_shots[i].Last, -way, _fam, 0.7f);
                    DropShot(i);
                    continue;
                }
                if (_shots[i].Left <= 0f) { DropShot(i); continue; }
                _shots[i].At += way * step;
                if (_shots[i].Look != null) _shots[i].Look.transform.SetPositionAndRotation(_shots[i].At, Quaternion.LookRotation(way));
            }
        }

        private void DropShot(int i)
        {
            if (_shots[i].Look != null) BattleFx.Return(_shots[i].Look);
            _shots[i].Look = null;
            _shots[i].By = null;
            _shots[i].To.Body = null;
            _shots[i].On = false;
        }

        private void DropShots()
        {
            for (int i = 0; i < MostShots; i++) if (_shots[i].On) DropShot(i);
        }

        // ------------------------------------------------------------------ the Link

        internal bool Line(out Vector3 a, out Vector3 b)
        {
            a = b = _n != null ? _n.transform.position : Vector3.zero;
            if (!_linkOn || _pet == null || _n == null) return false;
            a = Hand();
            b = _pet.ChestPosition;
            return true;
        }

        private bool OtherHolds()
        {
            BattleParty party = _run.Party;
            for (int j = 0; j < party.Count; j++)
            {
                EchoFighter e = party[j] as EchoFighter;
                if (e != null && e != _f && e.Holds) return true;
            }
            return false;
        }

        /// <summary>The Link begins when the act asks for a cut or a crowd stands between the Echo and its pet.</summary>
        private void LinkThink(float now)
        {
            if (_linkOn || _pet == null || _pet.IsDead) return;
            bool cut = _task == EchoTask.Cut;
            if (now - _linkEndAt < EchoRules.LinkEvery - EchoRules.LinkSeconds) return;
            Vector3 palm = Hand(), heart = _pet.ChestPosition;
            int crowd = 0;
            HordeSwarm swarm = _run.Swarm;
            if (!cut && swarm != null && (heart - palm).sqrMagnitude > 9f)
            {
                float along;
                for (int i = 0; i < HordeSwarm.Most && crowd < EchoRules.LinkCrowd; i++)
                    if (swarm.Lives(i) && EchoRules.OffLine(palm, heart, swarm.At(i), out along) < 2.2f) crowd++;
            }
            if (!EchoRules.LinkDue(cut, crowd, now - _linkEndAt, true, OtherHolds())) return;
            _linkOn = true;
            _linkT = 0f;
            _linkTick = 0f;
            Vector3 me = _n.transform.position, d = MathUtil.Flat(_spot - me);
            _linkPetAt = cut ? _spot + (d.sqrMagnitude > 0.01f ? d.normalized : _n.transform.forward) * 5f : _pet.transform.position;
            BondLineFx.Begin(palm, heart, _fam, _fam, 0.25f);
            if (cut && _which == EchoRules.Onn) Say(1, now);
        }

        private void TickLink(float dt, float now, bool down)
        {
            if (!_linkOn) return;
            _linkT += dt;
            if (down || _n == null || _pet == null || _pet.IsDead || _linkT >= EchoRules.LinkSeconds) { LinkEnd(); return; }
            Vector3 palm = Hand(), heart = _pet.ChestPosition;
            if ((heart - palm).sqrMagnitude > 22f * 22f) { LinkEnd(); return; }
            BondLineFx.Draw(2 + Mathf.Clamp(_which, 0, 2), palm, heart, _fam, _fam, Mathf.Clamp01(_linkT / 0.25f), 0f);
            _linkTick -= dt;
            if (_linkTick > 0f || _linkT < 0.25f) return;
            _linkTick = 0.1f;
            CutAlong(palm, heart, now);
        }

        /// <summary>Everybody the line touches takes its cut, each at most once in 0.8 seconds.</summary>
        private void CutAlong(Vector3 palm, Vector3 heart, float now)
        {
            Vector3 dir = (heart - palm).normalized;
            float along;
            int shown = 0;
            HordeSwarm swarm = _run.Swarm;
            if (swarm != null)
            {
                for (int i = 0; i < HordeSwarm.Most; i++)
                {
                    if (!swarm.Lives(i) || !EchoRules.MayCut(_cutAt[i], now)) continue;
                    Vector3 p = swarm.At(i);
                    if (EchoRules.OffLine(palm, heart, p, out along) > EchoRules.LinkHalf) continue;
                    _cutAt[i] = now;
                    Hurt(swarm.BodyOf(i), p, EchoRules.LinkDamage, palm, _n.gameObject, false);
                    if (shown++ < 3) BondLineFx.Cut(p, dir, _fam, 0.6f);
                }
            }
            for (int i = 0; i < _foeCount; i++)
            {
                CharacterBase c = _foes[i];
                if (c == null || c.IsDead) continue;
                Vector3 p = c.ChestPosition;
                if (EchoRules.OffLine(palm, heart, p, out along) > EchoRules.LinkHalf + 0.3f) continue;
                int id = c.GetInstanceID(), slot = -1;
                for (int k = 0; k < CutTable; k++) if (_cutId[k] == id) { slot = k; break; }
                if (slot >= 0 && !EchoRules.MayCut(_cutTime[slot], now)) continue;
                if (slot < 0) { slot = _cutNext; _cutNext = (_cutNext + 1) % CutTable; }
                _cutId[slot] = id;
                _cutTime[slot] = now;
                Hurt(c, p, EchoRules.LinkDamage, palm, _n.gameObject, false);
                if (shown++ < 3) BondLineFx.Cut(p, dir, _fam, 0.6f);
            }
        }

        private void LinkEnd()
        {
            if (!_linkOn) return;
            _linkOn = false;
            _linkEndAt = Time.time;
            if (_n != null && _pet != null) BondLineFx.End(Hand(), _pet.ChestPosition, _fam, 0.3f);
        }
    }
}
