using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The mind of one Echo: six times a second it looks who is there, what the act wants (HeartRun.TaskOf) and whom it means;
    /// every frame it walks the body, runs the move of its hands, flies its bolts, holds its Link and leads its pet.
    /// The choices are in EchoRules; nothing here asks for the hero.
    /// </summary>
    internal sealed partial class EchoMind : IBeastLead
    {
        /// <summary>Whom a blow means: a body, or one of the swarm by its number.</summary>
        private struct Aim
        {
            public CharacterBase Body;
            public int Swarm;
        }

        private const int MostFoes = 40;

        private readonly EchoFighter _f;
        private readonly HeartRun _run;
        private readonly int _which;
        private readonly NpcController _n;
        private readonly WarFamily _fam;
        private readonly GRand _rand;
        private readonly CharacterBase[] _foes = new CharacterBase[MostFoes];
        private readonly Vector3[] _partyAt = new Vector3[HeartfallRules.MostFighters];
        private readonly bool[] _partyMay = new bool[HeartfallRules.MostFighters];
        private readonly float[] _saidAt = { -999f, -999f };
        private int _foeCount, _near, _helping = -1;
        private Aim _aim;
        private bool _hasAim, _aimMarked, _aimHigh, _wantDodge, _presserBusy;
        private EchoTask _task;
        private Vector3 _spot, _dodgeFrom;
        private CharacterBase _asked;
        private NpcController _presser;
        private float _thinkAt, _thoughtAt, _angle, _helpT, _side, _ruledUntil;

        internal EchoMind(EchoFighter f, HeartRun run, int which, NpcController n)
        {
            _f = f;
            _run = run;
            _which = which;
            _n = n;
            _fam = EchoRules.Family(which);
            _rand = new GRand(61724 + which * 7919);
            _side = which == EchoRules.Virel ? -1f : 1f;
            _aim.Swarm = -1;
            _thoughtAt = Time.time;
            CallPet();
        }

        private int Me { get { return Mathf.Clamp(_f.Index, 0, HeartfallRules.MostFighters - 1); } }

        /// <summary>One frame.</summary>
        internal void Tick(float dt, bool down)
        {
            float now = Time.time;
            TickShots(dt);
            TickPet(now, down);
            TickLink(dt, now, down);
            if (_n == null || _n.IsDead) return;
            if (down)
            {
                _n.EchoDrive(_n.transform.position, 0f, _n.transform.position + _n.transform.forward, dt);
                return;
            }
            if (now >= _thinkAt)
            {
                _thinkAt = now + EchoRules.ThinkGap + 0.013f * _which;
                Think(now);
                _thoughtAt = now;
            }
            if (_n.IsRagdolled)
            {
                if (_move != EchoMove.None) EndMove();
                return;
            }
            // Any move can be broken off for a dodge.
            bool away = _wantDodge && _move != EchoMove.Dodge && now >= _readyAt[(int)EchoMove.Dodge];
            if (away && _move != EchoMove.None) EndMove();
            if (away) Begin(EchoMove.Dodge, now);
            else if (_move != EchoMove.None) TickMove(dt);
            else if (_helping < 0 && _task != EchoTask.Flee && _hasAim && Alive(ref _aim)) TryMove(now);
            Steer(dt);
        }

        // ------------------------------------------------------------------ thinking

        private void Think(float now)
        {
            _task = _run.TaskOf(Me, out _spot, out _asked);
            Scan();
            Press();
            Signs(now);
            Help(now);
            PickAim();
            Crowd();
            LinkThink(now);
            if (_which == EchoRules.Ashka && _task == EchoTask.Hold && _near > 0 && MathUtil.FlatDistance(_n.transform.position, _spot) < 3f) Say(0, now);
            if (_which == EchoRules.Virel && _presser != null) Say(1, now);
        }

        /// <summary>Everybody of the battle who can be struck now, but the swarm (it is asked by itself).</summary>
        private void Scan()
        {
            for (int i = 0; i < _foeCount; i++) _foes[i] = null;
            _foeCount = 0;
            BattleParty party = _run.Party;
            IList<CharacterBase> live = Game.Creatures != null ? Game.Creatures.Live : null;
            if (live != null)
            {
                for (int i = 0; i < live.Count && _foeCount < MostFoes; i++)
                {
                    Creature c = live[i] as Creature;
                    if (c == null || c.IsDead || c.Health == null || c.Health.Invulnerable || c.Tag != HeartRun.Tag || c.Swarm != null) continue;
                    if (!c.IsTarget && !c.Targetable) continue;
                    if (party.Of(c.gameObject) != null) continue;
                    _foes[_foeCount++] = c;
                }
            }
            List<NpcController> all = NpcController.All;
            for (int i = 0; i < all.Count && _foeCount < MostFoes; i++)
            {
                NpcController e = all[i];
                if (e == null || e.IsDead || e.Role != NpcRole.Enemy || e.MissionTag != HeartRun.Tag || e.RingRetired) continue;
                if (e.Health == null || e.Health.Invulnerable) continue;
                _foes[_foeCount++] = e;
            }
        }

        /// <summary>
        /// The enemy of the battle who means this body. When his attack begins the Echo may dodge (six of ten); when it ends
        /// and the Echo still stands in front of him, it lands (the blows of a crystal fighter never count on a friend by themselves).
        /// </summary>
        private void Press()
        {
            NpcController p = NpcController.EchoPresser(_n, 4.2f);
            bool busy = p != null && p.EchoStrikes;
            if (p != null && p == _presser)
            {
                if (busy && !_presserBusy)
                {
                    if (EchoRules.Dodges(_rand))
                    {
                        _wantDodge = true;
                        _dodgeFrom = p.transform.position;
                    }
                }
                else if (!busy && _presserBusy && !_f.Slips && MathUtil.FlatDistance(p.transform.position, _n.transform.position) < 3.6f)
                    _f.Struck(_run.Harm(EchoRules.CrewShare), p.transform.position, p, p.CrewFamily, BattleAnswer.None, false, false);
            }
            _presser = p;
            _presserBusy = busy;
        }

        /// <summary>A blow of the battlefield (a Warden, the Titan, a circle on the ground) is about to reach it: six of ten are slipped.</summary>
        private void Signs(float now)
        {
            HeartfallSystem battle = HeartfallSystem.Instance;
            HeartDanger d;
            if (_wantDodge || now < _ruledUntil || battle == null || !battle.Tell(_f, out d) || d.Left > EchoRules.SignLooks || d.What == "foe") return;
            // One roll for one blow.
            _ruledUntil = now + d.Left + 0.15f;
            if (!EchoRules.Dodges(_rand)) return;
            _wantDodge = true;
            _dodgeFrom = d.From;
        }

        /// <summary>A blow landed on the body: a real one (not a nibble) may make it roll away from there.</summary>
        internal void Hit(DamageInfo info, float applied)
        {
            if (_wantDodge || _n == null || _n.Health == null || applied < _n.Health.MaxHealth * 0.04f) return;
            if (!EchoRules.Dodges(_rand)) return;
            _wantDodge = true;
            _dodgeFrom = info.Source != null ? info.Source.transform.position : info.Point;
        }

        /// <summary>Somebody of the party is down and nobody is nearer: it runs there, stands over them and lifts them.</summary>
        private void Help(float now)
        {
            HeartfallBook book = _run.Book;
            BattleParty party = _run.Party;
            int me = Me, found = -1;
            if (book != null)
            {
                int n = Mathf.Min(party.Count, HeartfallRules.MostFighters);
                for (int i = 0; i < n && found < 0; i++)
                {
                    if (i == me || !book.IsDown(i) || !party[i].Here) continue;
                    Vector3 fallen = party[i].Feet;
                    for (int j = 0; j < n; j++)
                    {
                        _partyAt[j] = party[j].Feet;
                        // The one at the screen counts only when he already stands there: he has his own fight.
                        _partyMay[j] = party[j].Here && book.IsUp(j) && (!party[j].Mine || MathUtil.FlatDistance(_partyAt[j], fallen) < 3f);
                    }
                    if (EchoRules.Helper(fallen, _partyAt, _partyMay, n, i) == me) found = i;
                }
            }
            if (found != _helping) _helpT = 0f;
            _helping = found;
            if (_helping < 0) return;
            if (MathUtil.FlatDistance(_n.transform.position, party[_helping].Feet) > EchoRules.HelpReach) return;
            _helpT += now - _thoughtAt;
            if (_helpT < EchoRules.HelpSeconds) return;
            if (book.Help(_helping, me) && _which == EchoRules.Ashka) Say(1, now);
            _helping = -1;
            _helpT = 0f;
        }

        private void PickAim()
        {
            Vector3 me = _n.transform.position;
            bool post = _which == EchoRules.Ashka && _task == EchoTask.Hold;
            Vector3 centre = post ? _spot : me;
            Aim pick = new Aim { Swarm = -1 };
            float best = float.MaxValue;
            bool any = false;
            if (_asked != null && !_asked.IsDead && _asked.Health != null)
            {
                pick.Body = _asked;
                any = true;
            }
            else
            {
                for (int i = 0; i < _foeCount; i++)
                {
                    CharacterBase c = _foes[i];
                    if (c == null || c.IsDead) continue;
                    Vector3 p = c.ChestPosition;
                    float from = MathUtil.FlatDistance(p, centre);
                    if (from > (post ? EchoRules.HoldReach : 60f)) continue;
                    float s = EchoRules.Score(_which, MathUtil.FlatDistance(p, me), p.y - me.y, _which == EchoRules.Onn && ResonanceSystem.StateOf(c) != ResonanceState.None, false);
                    if (s >= best) continue;
                    best = s;
                    pick.Body = c;
                    pick.Swarm = -1;
                    any = true;
                }
                HordeSwarm swarm = _run.Swarm;
                if (swarm != null)
                {
                    int k = swarm.Nearest(centre + Vector3.up * 0.5f, post ? EchoRules.HoldReach : _which == EchoRules.Virel ? EchoRules.ShotReach : 40f);
                    if (_which == EchoRules.Onn)
                    {
                        int marked = MarkedSwarmer(swarm, me, 20f);
                        if (marked >= 0) k = marked;
                    }
                    if (k >= 0)
                    {
                        Vector3 p = swarm.At(k);
                        Creature body = swarm.BodyOf(k);
                        float s = EchoRules.Score(_which, MathUtil.FlatDistance(p, me), p.y - me.y, _which == EchoRules.Onn && body != null && ResonanceSystem.StateOf(body) != ResonanceState.None, false);
                        if (s < best)
                        {
                            best = s;
                            pick.Body = null;
                            pick.Swarm = k;
                            any = true;
                        }
                    }
                }
            }
            _hasAim = any;
            _aim = pick;
            if (!any)
            {
                _aimHigh = _aimMarked = false;
                return;
            }
            Vector3 at = At(ref _aim);
            CharacterBase b = BodyOf(ref _aim);
            _aimHigh = at.y - me.y > 2.6f;
            _aimMarked = b != null && ResonanceSystem.StateOf(b) != ResonanceState.None;
            if (_which == EchoRules.Virel && _aimHigh) Say(0, Time.time);
        }

        /// <summary>The nearest one of the swarm that carries a mark (the Echoes of Storm and Void leave none, so it is somebody else's).</summary>
        private static int MarkedSwarmer(HordeSwarm swarm, Vector3 me, float reach)
        {
            int best = -1;
            float least = reach * reach;
            for (int i = 0; i < HordeSwarm.Most; i++)
            {
                if (!swarm.Lives(i)) continue;
                float d = (swarm.At(i) - me).sqrMagnitude;
                if (d >= least) continue;
                Creature body = swarm.BodyOf(i);
                if (body == null || ResonanceSystem.StateOf(body) == ResonanceState.None) continue;
                least = d;
                best = i;
            }
            return best;
        }

        /// <summary>How many stand where its crowd move would land: round Ashka, round Onn's aim.</summary>
        private void Crowd()
        {
            _near = 0;
            if (_which == EchoRules.Virel || (_which == EchoRules.Onn && !_hasAim)) return;
            Vector3 at = _which == EchoRules.Ashka ? _n.transform.position : At(ref _aim);
            float reach = _which == EchoRules.Ashka ? EchoRules.PoundReach : EchoRules.PullReach;
            if (_run.Swarm != null) _near += _run.Swarm.Near(at, reach);
            for (int i = 0; i < _foeCount; i++)
            {
                CharacterBase c = _foes[i];
                if (c == null || c.IsDead) continue;
                Vector3 p = c.ChestPosition;
                if (Mathf.Abs(p.y - at.y) < 3f && MathUtil.FlatDistance(p, at) < reach) _near++;
            }
        }

        // ------------------------------------------------------------------ walking

        private void Steer(float dt)
        {
            Vector3 me = _n.transform.position, goal = me, face = me + _n.transform.forward * 4f;
            BattleParty party = _run.Party;
            bool aim = _hasAim && Alive(ref _aim);
            Vector3 aimAt = aim ? At(ref _aim) : me;
            float speed = -1f;
            bool still = false;
            if (aim) face = aimAt;
            if (_move == EchoMove.Dodge)
            {
                goal = _dodgeTo;
                speed = 9f;
            }
            else if (_helping >= 0 && _helping < party.Count)
            {
                Vector3 fallen = party[_helping].Feet, off = MathUtil.Flat(me - fallen);
                goal = fallen + (off.sqrMagnitude > 0.01f ? off.normalized : Vector3.forward) * 0.9f;
                still = true;
            }
            else if (_linkOn && _task == EchoTask.Cut)
            {
                goal = EchoRules.CutStand(_spot, _linkPetAt, 5f);
                face = _spot;
                still = true;
            }
            else if (_task == EchoTask.Flee) { goal = _spot; still = true; }
            else if (_task == EchoTask.Follow) goal = Circle(_spot, me, _which == EchoRules.Virel ? 6f : 3.2f + 0.8f * _which, dt, _which == EchoRules.Virel);
            else if (_task == EchoTask.Hold)
            {
                if (_which == EchoRules.Ashka) { goal = aim && !_aimHigh && MathUtil.FlatDistance(aimAt, _spot) < EchoRules.HoldReach ? Stand(aimAt, me, EchoRules.Range(_which, false)) : _spot; still = true; }
                else goal = Circle(_spot, me, _which == EchoRules.Virel ? 8f : 3.5f, dt, _which == EchoRules.Virel);
            }
            else if (aim)
            {
                if (_which == EchoRules.Virel) goal = Circle(aimAt, me, EchoRules.Range(_which, _aimHigh), dt, true);
                else { goal = Stand(aimAt, me, EchoRules.Range(_which, _aimHigh)); still = true; }
            }
            else if (_spot.sqrMagnitude > 0.01f) goal = Circle(_spot, me, 3f + _which, dt, _which == EchoRules.Virel);
            // Two metres from everybody else of the party.
            for (int j = 0; j < party.Count; j++)
            {
                BattleFighter o = party[j];
                if (o == _f || !o.Here || j == _helping) continue;
                goal += EchoRules.Spread(me, o.Feet) * 1.5f;
            }
            goal.y = me.y;
            float far = MathUtil.FlatDistance(me, goal);
            if (speed < 0f) speed = far > 5f ? _n.RunSpeed : far > 0.9f ? Mathf.Max(2.6f, _n.RunSpeed * 0.6f) : 0f;
            // The hands of a fighter on the ground need the feet to stand; Virel shoots on the run.
            if (_move != EchoMove.None && _move != EchoMove.Dodge && (_which != EchoRules.Virel || still)) speed = 0f;
            _n.EchoDrive(goal, speed, face, dt);
        }

        /// <summary>The place at a range from an aim on my side of it.</summary>
        private static Vector3 Stand(Vector3 aim, Vector3 me, float range)
        {
            Vector3 d = MathUtil.Flat(me - aim);
            d = d.sqrMagnitude > 0.01f ? d.normalized : Vector3.forward;
            return new Vector3(aim.x, me.y, aim.z) + d * range;
        }

        /// <summary>A place on a ring round a middle; the one who never stands still keeps running round it.</summary>
        private Vector3 Circle(Vector3 centre, Vector3 me, float radius, float dt, bool runs)
        {
            Vector3 d = MathUtil.Flat(me - centre);
            if (!runs)
            {
                // Its own third of the ring, so that three Echoes do not want the same place.
                float slot = (Me * 2.1f + _which * 1.3f) % 6.283f;
                return EchoRules.Orbit(centre, slot, radius);
            }
            float now = d.sqrMagnitude > 0.01f ? Mathf.Atan2(d.x, d.z) : _angle;
            _angle = now + _side * Mathf.Clamp(5f / Mathf.Max(2f, radius), 0.25f, 1.4f);
            return EchoRules.Orbit(centre, _angle, radius);
        }

        // ------------------------------------------------------------------ whom a blow means

        private bool Alive(ref Aim a)
        {
            if (a.Swarm >= 0) return _run.Swarm != null && _run.Swarm.Lives(a.Swarm);
            return a.Body != null && !a.Body.IsDead && a.Body.Health != null;
        }

        private Vector3 At(ref Aim a)
        {
            if (a.Swarm >= 0) return _run.Swarm != null ? _run.Swarm.At(a.Swarm) : Vector3.zero;
            return a.Body != null ? a.Body.ChestPosition : Vector3.zero;
        }

        private CharacterBase BodyOf(ref Aim a)
        {
            if (a.Swarm >= 0) return _run.Swarm != null && _run.Swarm.Lives(a.Swarm) ? _run.Swarm.BodyOf(a.Swarm) : null;
            return a.Body;
        }

        /// <summary>One blow of the Echo or its pet on an enemy. The source says whose it was (BattleParty.Of).</summary>
        private bool Hurt(CharacterBase b, Vector3 at, float amount, Vector3 from, GameObject source, bool heavy)
        {
            if (b == null || b.Health == null || b.IsDead || source == null) return false;
            Vector3 way = at - from;
            way = way.sqrMagnitude > 1e-4f ? way.normalized : Vector3.forward;
            DamageInfo info = DamageInfo.Make(amount, at - way * 0.3f, way, source, DamageType.Power);
            info.HasFamily = true;
            info.Family = _fam;
            info.Force = heavy ? 6f : 2.5f;
            info.Poise = amount;
            if (b == _asked && _run.Book != null) info.Amount *= EchoRules.Worth(_run.Book.Act);
            if (heavy) info.Flags |= DamageFlags.Heavy;
            if (_run.Team != null) _run.Team.Blow(_f, b, _fam, amount, source);
            if (b.IsDead) return true;
            b.Health.TakeDamage(info);
            return true;
        }

        private Vector3 Hand()
        {
            return _n.Rig != null && _n.Rig.HandR != null ? _n.Rig.HandR.position : _n.ChestPosition;
        }

        // ------------------------------------------------------------------ words

        /// <summary>One of its two lines, when nobody of the party spoke for forty seconds.</summary>
        private void Say(int line, float now)
        {
            if (now - _saidAt[line] < 120f || Game.Hud == null) return;
            float last = -999f;
            BattleParty party = _run.Party;
            for (int j = 0; j < party.Count; j++)
            {
                EchoFighter e = party[j] as EchoFighter;
                if (e != null && e.SpokeAt > last) last = e.SpokeAt;
            }
            if (!EchoRules.MaySpeak(last, now)) return;
            _f.SpokeAt = now;
            _saidAt[line] = now;
            Game.Hud.SubtitleAfter(EchoRules.Name(_which), EchoRules.Line(_which, line), 2.6f);
        }

        /// <summary>It went down: hands, roll and help rest.</summary>
        internal void Stop()
        {
            if (_move != EchoMove.None) EndMove();
            if (_linkOn) LinkEnd();
            _wantDodge = false;
            _helping = -1;
            _helpT = 0f;
        }

        /// <summary>The battle is over: everything it made goes.</summary>
        internal void End()
        {
            if (_move != EchoMove.None && _n != null) EndMove();
            if (_linkOn) LinkEnd();
            DropShots();
            EndPet();
        }

        internal bool Dodging { get { return _move == EchoMove.Dodge; } }

        internal string DebugLine
        {
            get
            {
                string aim = !_hasAim ? "none" : _aim.Swarm >= 0 ? "swarm" + _aim.Swarm : _aim.Body != null ? _aim.Body.name : "lost";
                return _task + " aim " + aim + (_aimHigh ? " high" : "") + (_aimMarked ? " marked" : "") + " move " + _move + " near " + _near + " foes " + _foeCount +
                       (_helping >= 0 ? " helps " + _helping : "") + (_linkOn ? " link" : "") + " pet " + (_pet != null ? (_petGoes ? "goes" : "out") : _job != null ? "making" : "none");
            }
        }
    }
}
