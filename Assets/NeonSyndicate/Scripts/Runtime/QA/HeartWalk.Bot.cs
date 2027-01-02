using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The eyes and hands of the battle's test player. He reads the signs on the field a quarter of a second late, answers as well
    /// as his skill allows, and presses a few keys a second like a person.
    /// </summary>
    public sealed partial class HeartWalk
    {
        private const float Reaction = 0.28f, TurnRate = 330f, PitchRate = 170f;

        private readonly Dictionary<KeyCode, float> _hold = new Dictionary<KeyCode, float>();
        private readonly Dictionary<KeyCode, float> _again = new Dictionary<KeyCode, float>();
        private readonly List<KeyCode> _gone = new List<KeyCode>(8);
        private Vector3 _go;
        private Vector3? _look;
        private bool _run, _rise, _sink;
        private string _does = "";

        // the blow he sees coming
        private bool _threat, _threatDoes, _threatDone;
        private string _threatWhat = "";
        private float _threatAt, _seenAt, _off, _busy;
        private int _seen, _tried, _links, _greats, _songs, _tonics, _ones, _side = 1, _lights;
        private float _palmAt, _sideAt, _linkAt, _greatAt, _tonicAt, _breathAt, _songAt, _oneAt, _rideAt;

        private float Roll() { return (float)_rnd.NextDouble(); }

        /// <summary>Holds a key for so long; the same key is not pressed again before "again" seconds are over.</summary>
        private bool Press(KeyCode key, float seconds, float again = 0f)
        {
            float next;
            if (_again.TryGetValue(key, out next) && _now < next) return false;
            _hold[key] = _now + seconds;
            _again[key] = _now + Mathf.Max(again, seconds + 0.05f);
            return true;
        }

        private bool Held(KeyCode key)
        {
            float to;
            return _hold.TryGetValue(key, out to) && _now < to;
        }

        private void LetGo(KeyCode key) { _hold.Remove(key); }

        /// <summary>The keys and the mouse of this frame.</summary>
        private void Drive(PlayerController p)
        {
            PlayerCamera cam = Game.Cam;
            float dt = Time.unscaledDeltaTime * _fast;
            if (_look.HasValue)
            {
                Vector3 to = _look.Value - cam.transform.position;
                if (to.sqrMagnitude > 0.5f)
                {
                    float yaw = MathUtil.YawOf(to), pitch = -Mathf.Atan2(to.y, MathUtil.Flat(to).magnitude) * Mathf.Rad2Deg;
                    cam.Yaw = Mathf.MoveTowardsAngle(cam.Yaw, yaw, TurnRate * dt);
                    cam.Pitch = Mathf.MoveTowards(cam.Pitch, Mathf.Clamp(pitch, -50f, 60f), PitchRate * dt);
                }
            }
            Vector3 go = MathUtil.Flat(_go);
            if (go.sqrMagnitude > 0.04f)
            {
                float turn = Mathf.DeltaAngle(cam.Yaw, MathUtil.YawOf(go)) * Mathf.Deg2Rad, f = Mathf.Cos(turn), s = Mathf.Sin(turn);
                if (f > 0.38f) TestKeys.Hold(Keys.Forward);
                else if (f < -0.38f) TestKeys.Hold(Keys.Back);
                if (s > 0.38f) TestKeys.Hold(Keys.Right);
                else if (s < -0.38f) TestKeys.Hold(Keys.Left);
                if (_run && !Held(Keys.Sprint)) TestKeys.Hold(Keys.Sprint);
            }
            if (_rise) TestKeys.Hold(Keys.Jump);
            if (_sink) TestKeys.Hold(Keys.Crouch);
            _gone.Clear();
            foreach (KeyValuePair<KeyCode, float> h in _hold)
            {
                if (_now < h.Value) TestKeys.Hold(h.Key);
                else _gone.Add(h.Key);
            }
            for (int i = 0; i < _gone.Count; i++) _hold.Remove(_gone[i]);
        }

        // ================================================================== what he does in this frame

        private void Play(PlayerController p, HeartRun r)
        {
            TestKeys.Next();
            _go = Vector3.zero;
            _look = null;
            _run = _rise = _sink = false;
            HeartfallSystem s = HeartfallSystem.Instance;
            BattleFighter me = r.Party.Mine;
            if (!r.Book.IsUp(me.Index))
            {
                Lie(p, r);
                Drive(p);
                return;
            }
            bool answers = Answer(p, r, s, me);
            float hp = me.Share;
            if (_good && hp < 0.42f && !p.Mounted && !Game.Bonds.Whole && p.Combat.Tonics > 0 && _now >= _tonicAt && !answers)
            {
                _tonicAt = _now + 9f;
                _tonics++;
                Press(Keys.Heal, 0.1f);
                _busy = _now + 1.1f;
            }
            switch (r.Book.Act)
            {
                case HeartAct.Fall: Fall(p, r, s); break;
                case HeartAct.Storm: Storm(p, r, s); break;
                case HeartAct.Wardens: Wardens(p, r, s); break;
                case HeartAct.Titan: Titan(p, r, s); break;
            }
            if (_now < _dodgeTo) { _go = _dodgeWay; _run = false; }
            else if (_now < _outTo) _go = _outWay;
            if (_now < _noRun) _run = false;
            Drive(p);
        }

        /// <summary>Sees the next blow, and answers it when the moment has come. True while his hands belong to the answer.</summary>
        private bool Answer(PlayerController p, HeartRun r, HeartfallSystem s, BattleFighter me)
        {
            HeartDanger d;
            if (!s.Tell(me, out d))
            {
                if (_threat && _now > _seenAt + 0.4f) _threat = false;
                return _now < _busy;
            }
            float speed = Mathf.Max(0.05f, Time.timeScale / _fast), left = d.Left / speed, lands = _now + left;
            if (!_threat || d.What != _threatWhat || Mathf.Abs(lands - _threatAt) > 0.45f)
            {
                _threat = true;
                _threatDone = false;
                _threatWhat = d.What;
                _seenAt = _now;
                _threatDoes = Roll() < _skill;
                _off = (Roll() + Roll() - 1f) * 0.07f;
                _seen++;
            }
            _threatAt = lands;
            if (_threatDone || _now - _seenAt < Reaction) return _now < _busy;
            if (!_threatDoes)
            {
                // He saw it too late: sometimes the guard is up in time, without the right moment.
                if (left < 0.34f)
                {
                    _threatDone = true;
                    if (!p.Mounted && Roll() < 0.5f) Guard(0.5f);
                }
                return _now < _busy;
            }
            bool one = Game.Bonds.Whole;
            if (p.Mounted)
            {
                if (left < 0.34f + _off)
                {
                    _threatDone = true;
                    _tried++;
                    if (p.MountAir) Dodge(p, d);
                    else Press(Keys.Jump, 0.12f);
                }
                return _now < _busy;
            }
            if (d.What == "tide")
            {
                // Off the ground: on the pet if it is near, else a jump and a hope.
                if (left < 1.6f && Ride(p)) { _tried++; _threatDone = true; }
                else if (left < 0.25f) { Press(Keys.Jump, 0.3f); _threatDone = true; }
                return _now < _busy;
            }
            if (d.Jump)
            {
                if (left < 0.26f + _off)
                {
                    _threatDone = true;
                    _tried++;
                    Press(Keys.Jump, 0.12f);
                    _busy = _now + 0.3f;
                }
                return _now < _busy;
            }
            // A ring on the ground is left on foot while there is time; the dodge is for what is left of it.
            if (d.What == "circle" && left > 0.24f)
            {
                _outWay = MathUtil.Flat(p.transform.position - d.From);
                if (_outWay.sqrMagnitude < 0.1f) _outWay = MathUtil.Flat(p.transform.forward);
                _outTo = _now + 0.08f;
            }
            if (d.Best != BattleAnswer.Parry && d.Best != BattleAnswer.Guard && d.Best != BattleAnswer.Catch && left < 0.5f) _noRun = _now + 0.1f;
            switch (d.Best)
            {
                case BattleAnswer.Parry:
                case BattleAnswer.Guard:
                case BattleAnswer.Catch:
                    if (left < 0.13f + _off)
                    {
                        _threatDone = true;
                        _tried++;
                        Guard(0.26f);
                    }
                    break;
                default:
                    if (left < 0.21f + _off)
                    {
                        _threatDone = true;
                        _tried++;
                        Dodge(p, d);
                    }
                    break;
            }
            if (left < 0.3f && !one) LetGo(KeyCode.Mouse0);
            return _now < _busy || left < 0.3f;
        }

        private void Guard(float seconds)
        {
            LetGo(KeyCode.Mouse0);
            _hold[KeyCode.Mouse1] = _now + seconds;
            _busy = _now + seconds + 0.06f;
        }

        /// <summary>A dodge: across the line of the blow, or away from the middle of a ring.</summary>
        private void Dodge(PlayerController p, HeartDanger d)
        {
            LetGo(KeyCode.Mouse0);
            LetGo(KeyCode.Mouse1);
            _side = -_side;
            Vector3 to = MathUtil.Flat(d.From - p.transform.position);
            bool ring = d.What == "circle" || d.What == "lance" || d.What == "grasp" || d.What == "crown flare";
            _dodgeWay = to.sqrMagnitude < 0.2f ? MathUtil.RightOf(MathUtil.Flat(p.transform.forward).normalized) * _side : ring ? -to.normalized : MathUtil.RightOf(to.normalized) * _side;
            _hold[Keys.Sprint] = _now + 0.09f;
            _dodgeTo = _now + 0.35f;
            _busy = _now + 0.4f;
        }

        private Vector3 _dodgeWay, _outWay;
        private float _outTo = -9f, _noRun = -9f;
        private float _dodgeTo = -9f;

        // ------------------------------------------------------------------ down

        private void Lie(PlayerController p, HeartRun r)
        {
            _does = "down";
            LetGo(KeyCode.Mouse1);
            int i = r.Swarm != null ? r.Swarm.Nearest(p.transform.position, 20f) : -1;
            CharacterBase foe = HeartfallSystem.Instance.FoeNear(p.transform.position, 16f);
            if (i >= 0) _look = r.Swarm.At(i);
            else if (foe != null) _look = foe.ChestPosition;
            if (_look.HasValue && r.Book.Who[r.Party.Mine.Index].Left < HeartfallRules.DownSeconds - 0.8f) Press(KeyCode.Mouse0, 0.07f, _good ? 0.34f : 0.9f);
        }

        // ------------------------------------------------------------------ on the pet

        private float _swayTo;

        private bool Ride(PlayerController p)
        {
            if (p.Mounted) return true;
            Transform pet = Game.Bonds.ActiveBody;
            if (Game.Bonds.WhyNoRide().Length > 0 || pet == null) return false;
            float far = MathUtil.FlatDistance(pet.position, p.transform.position);
            if (far > 3.4f)
            {
                _go = pet.position - p.transform.position;
                _run = far > 7f;
                _look = pet.position + Vector3.up;
                return false;
            }
            return Press(Keys.Interact, 0.08f, 0.7f) && false || p.Mounted;
        }

        private void Dismount(PlayerController p)
        {
            _does = "gets off";
            if (p.MountAir) _sink = true;
            else Press(Keys.Interact, 0.08f, 0.7f);
        }

        /// <summary>Flies (or runs, on a pet without wings) to a place.</summary>
        private void Fly(PlayerController p, Vector3 to, bool fast)
        {
            Vector3 me = p.transform.position;
            float far = MathUtil.FlatDistance(me, to), up = to.y - me.y;
            _look = new Vector3(to.x, Mathf.Max(to.y, me.y - 4f) + 1.5f, to.z);
            _go = to - me;
            _run = fast && far > 22f;
            if (!p.MountAir)
            {
                if (up > 3f || far < 90f) Press(Keys.Jump, 0.14f, 0.5f);
                return;
            }
            _rise = up > 2f;
            _sink = up < -3.5f;
        }

        /// <summary>A place round the middle of the field on the way to another one, so that nobody flies through the ward or the Titan.</summary>
        private static Vector3 Round(Vector3 c, Vector3 me, Vector3 to, float radius)
        {
            float a = MathUtil.YawOf(me - c), b = MathUtil.YawOf(to - c), turn = Mathf.DeltaAngle(a, b);
            if (MathUtil.FlatDistance(me, c) > radius * 2.4f || Mathf.Abs(turn) < 34f) return to;
            Vector3 at = c + MathUtil.DirFromYaw(a + Mathf.Sign(turn) * 38f) * radius;
            at.y = to.y;
            return at;
        }

        /// <summary>Fights something from the saddle: keeps his distance, bites when it is near, breathes when it can.</summary>
        private void Strike(PlayerController p, Vector3 at, float keep, bool grounded)
        {
            Vector3 me = p.transform.position + Vector3.up * 1.5f, to = at - me;
            float far = to.magnitude, flat = MathUtil.Flat(to).magnitude;
            _look = at;
            // The pet strikes where it flies to: he holds it with its head toward the target and only sways now and then.
            if (_now >= _sideAt)
            {
                _sideAt = _now + 2.6f + Roll() * 1.4f;
                _swayTo = _now + 0.35f;
                _side = -_side;
            }
            if (flat > keep) _go = to;
            else if (_now < _swayTo) _go = to.normalized * 0.4f + MathUtil.RightOf(MathUtil.Flat(to).normalized) * _side;
            if (!grounded)
            {
                if (!p.MountAir) Press(Keys.Jump, 0.14f, 0.5f);
                _rise = to.y > 2f;
                _sink = to.y < -3f;
            }
            if (_now < _busy) return;
            if (_good && _now >= _breathAt && far < 16f)
            {
                _breathAt = _now + 2.6f;
                Press(KeyCode.Mouse0, 0.45f);
                _busy = _now + 0.6f;
            }
            else if (far < 8f) Press(KeyCode.Mouse0, 0.08f, 0.5f);
        }

        // ================================================================== act 1

        private void Fall(PlayerController p, HeartRun r, HeartfallSystem s)
        {
            Vector3 c = r.Site.Centre, me = p.transform.position;
            if (!p.Mounted)
            {
                _does = "mounts";
                if (!Ride(p) && MathUtil.FlatDistance(me, c) > 60f && Game.Bonds.WhyNoRide().Length > 0) { _go = c - me; _run = true; _look = c + Vector3.up * 8f; }
                return;
            }
            CharacterBase seal = null;
            float best = 999f;
            for (int i = 0; i < 3; i++)
            {
                CharacterBase one = s.SealAt(i);
                if (one == null || r.Book.Seals[i] <= 0f) continue;
                float d = (one.ChestPosition - me).sqrMagnitude;
                if (seal == null || d < best) { best = d; seal = one; }
            }
            if (seal == null)
            {
                _does = "to the field";
                Fly(p, r.Site.At(180f, 20f) + Vector3.up * 8f, true);
                return;
            }
            Vector3 at = seal.ChestPosition, outward = MathUtil.Flat(at - c).normalized, stand = at + outward * 9f + Vector3.down * 1.5f;
            if (MathUtil.FlatDistance(me, stand) > 13f || Vector3.Dot(MathUtil.Flat(me - c), outward) < 30f)
            {
                _does = "flies to a seal";
                bool far = MathUtil.FlatDistance(me, c) > 110f;
                Fly(p, far ? new Vector3(stand.x, stand.y + 8f, stand.z) : Round(c, me, stand, 46f), true);
                return;
            }
            _does = "strikes a seal";
            Strike(p, at, 7f, false);
        }

        // ================================================================== act 2

        private void Storm(PlayerController p, HeartRun r, HeartfallSystem s)
        {
            HeartfallBook b = r.Book;
            Vector3 me = p.transform.position;
            int k = -1;
            float best = 9999f;
            for (int i = 0; i < 3; i++)
            {
                if (!b.Stands(i)) continue;
                float d = MathUtil.FlatDistance(me, s.AnchorAt(i));
                if ((b.WaveAims & (1 << i)) == 0) d += 300f;
                // He stays where the fight is, and goes to another anchor when that one bleeds more.
                d -= (1f - b.Anchors[i] / Mathf.Max(1f, b.AnchorFull)) * ((b.WaveAims & (1 << i)) != 0 ? 60f : 0f);
                if (d < best) { best = d; k = i; }
            }
            if (k < 0) k = 0;
            Vector3 foot = s.AnchorAt(k), stand = foot + MathUtil.Flat(s.MouthAt(k) - foot).normalized * 5f;
            float away = MathUtil.FlatDistance(me, stand);
            if (p.Mounted)
            {
                if (away > 11f)
                {
                    _does = "rides to an anchor";
                    Fly(p, stand + Vector3.up * (away > 30f ? 7f : 1f), true);
                }
                else Dismount(p);
                return;
            }
            if (_good && b.MaySing(k) && r.Swarm != null && r.Swarm.Near(foot, HeartfallRules.SongRing(b.Fighters)) >= 16 && _now >= _songAt)
            {
                _does = "goes to sing";
                if (MathUtil.FlatDistance(me, foot) > 2.6f) { _go = foot - me; _run = true; _look = foot + Vector3.up; return; }
                _songAt = _now + 1.5f;
                _songs++;
                Press(Keys.Interact, 0.08f);
                return;
            }
            int near = r.Swarm != null ? r.Swarm.Nearest(me, 30f) : -1;
            NpcController foe = s.FoeNear(me, 13f);
            if (away > 17f && (near < 0 || (r.Swarm.At(near) - me).magnitude > 5f))
            {
                _does = "runs to an anchor";
                _go = stand - me;
                _run = true;
                _look = stand + Vector3.up;
                return;
            }
            _does = "holds an anchor";
            Crowd(p, r, near, foe, stand);
        }

        /// <summary>His hands against a crowd: fists near, palms far, the Link through the thick of it, the great attack when it is full.</summary>
        private void Crowd(PlayerController p, HeartRun r, int near, NpcController foe, Vector3 stand)
        {
            Vector3 me = p.transform.position;
            Vector3 at = near >= 0 ? r.Swarm.At(near) : foe != null ? foe.ChestPosition : Vector3.zero;
            float far = near >= 0 || foe != null ? MathUtil.FlatDistance(at, me) : 99f;
            if (foe != null && MathUtil.FlatDistance(foe.transform.position, me) < Mathf.Max(4f, far))
            {
                at = foe.ChestPosition;
                far = MathUtil.FlatDistance(at, me);
            }
            if (far > 28f)
            {
                if (MathUtil.FlatDistance(me, stand) > 2f) _go = stand - me;
                _look = stand + MathUtil.Flat(stand - r.Site.Centre).normalized * 12f + Vector3.up * 2f;
                return;
            }
            _look = at;
            int round = r.Swarm != null ? r.Swarm.Near(me, 10f) : 0;
            if (_good && Great(round >= 10 || foe != null && far < 7f)) return;
            if (_good && Link(round >= 8)) { }
            if (Game.Bonds.LineOn)
            {
                // The line is a blade: he runs across, so that it sweeps the crowd between him and the pet.
                if (_now >= _sideAt) { _sideAt = _now + 1.5f; _side = -_side; }
                _go = MathUtil.RightOf(MathUtil.Flat(at - me).normalized) * _side + MathUtil.Flat(stand - me) * 0.06f;
                _run = false;
            }
            else if (far > 2.3f) _go = at - me;
            Hands(far);
        }

        /// <summary>Fists when it is near, palms when it is not.</summary>
        private void Hands(float far)
        {
            if (_now < _busy) return;
            if (far < 3f)
            {
                if (Held(KeyCode.Mouse0)) return;
                if (_lights >= 4)
                {
                    if (!Press(KeyCode.Mouse0, 0.5f, 0.62f)) return;
                    _lights = 0;
                }
                else if (Press(KeyCode.Mouse0, 0.07f, 0.29f)) _lights++;
            }
            else if (_good && far < 15f && _now >= _palmAt)
            {
                // Open palms: the blast.
                _hold[KeyCode.Mouse1] = _now + 0.36f;
                _palmAt = _now + 0.62f;
                _palmTap = _now + 0.13f;
            }
            if (_palmTap > 0f && _now >= _palmTap)
            {
                _palmTap = -1f;
                _hold[KeyCode.Mouse0] = _now + 0.07f;
            }
        }

        private float _palmTap = -1f;

        /// <summary>The great attack (or the Unleash): right mouse held, C tapped.</summary>
        private bool Great(bool worth)
        {
            if (_cTap > 0f && _now >= _cTap)
            {
                _cTap = -1f;
                _hold[Keys.Shoulder] = _now + 0.08f;
            }
            if (_now < _greatTo) return true;
            if (!worth || _now < _greatAt || _now < _busy || !Game.Bonds.UnleashReady || Game.Bonds.LineOn) return false;
            _greatAt = _now + 4f;
            _greatTo = _now + 0.6f;
            _cTap = _now + 0.18f;
            _hold[KeyCode.Mouse1] = _now + 0.5f;
            _greats++;
            return true;
        }

        private float _cTap = -1f, _greatTo = -9f;

        /// <summary>The Link: right mouse held, C pressed (longer when the great attack waits on the same keys).</summary>
        private bool Link(bool worth, float from = 0.4f)
        {
            BondSystem b = Game.Bonds;
            if (b.LineOn || !worth || _now < _linkAt || _now < _busy || !b.LineReady || b.LinkMeter < from) return false;
            _linkAt = _now + 3.5f;
            _hold[KeyCode.Mouse1] = _now + 0.75f;
            _hold[Keys.Shoulder] = _now + (b.UnleashReady ? 0.6f : 0.16f);
            _busy = _now + 0.5f;
            _links++;
            return true;
        }
    }
}
