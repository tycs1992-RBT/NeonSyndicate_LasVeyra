using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The moves of a horde boss as they run: the swarm work before the sign, the sign, the blow, and the rest after it.
    /// Blows that are a cone, a ring from its body, a bolt or a ray are played by the shared boss attack code (BossCrystal),
    /// so all five answers work on them as on every boss. The ring of swarmers, the lit swarmers and the rush are its own.
    /// </summary>
    public sealed partial class HordeBoss
    {
        private const int MostHeld = 10, MostMarks = 6;

        /// <summary>Swarmers the move uses now (rows of the swarm; -1 when that one is gone).</summary>
        private readonly int[] _held = new int[MostHeld];
        private readonly TellMark[] _marks = new TellMark[MostMarks];
        private readonly HordeMove _extraMove = new HordeMove { Name = "", Act = HordeAct.Blow, Best = BattleAnswer.Slip, Rest = 1.6f };
        private int _heldN, _eaten, _round, _rounds;
        private float _sign, _ct, _load, _power, _dragSpeed, _fxT, _insideAt = -9f, _len, _live, _prev, _ringR;
        private bool _crystalOn, _hurt, _passed, _set, _faceWay, _hadOne;
        private BattleAnswer _answered;
        private BossCrystalMove _follow;
        private Vector3 _from, _way, _centre;
        private TellMark _flare;

        // ================================================================== start, end

        private void StartMove(int i, PlayerController p)
        {
            _move = i;
            _last = i;
            _m = _row.Moves[i];
            _waits[i] = _m.Wait;
            _t = 0f;
            _eaten = 0;
            _heldN = 0;
            _round = 0;
            _rounds = 1;
            _power = 1f;
            _hurt = _passed = _set = _faceWay = _hadOne = false;
            _answered = BattleAnswer.None;
            _insideAt = -9f;
            _follow = null;
            _sign = Mathf.Clamp(_m.Sign * CombatDirector.EnemyWindupScale, HordeBossRules.GoodSign, 1.4f);
            Vector3 feet = Body.transform.position;
            if (Swarm != null) Swarm.BossGiveWay(feet, Wide + 3.5f, 6f, _held, 0);
            Angry(false);
            if (Game.Hud != null) Game.Hud.CombatText(_m.Name, BattleFx.Hot(_family));
            if (_beast != null) _beast.HordePose(i);
            switch (_m.Act)
            {
                case HordeAct.Blow:
                    if (Changed && Tier == 4) _follow = _row.HalfBlow;
                    BeginCrystal(_m.Crystal, 1f);
                    break;
                case HordeAct.Eat: BeginEat(); break;
                case HordeAct.Throw: BeginThrow(); break;
                case HordeAct.CallRing: BeginRing(p); break;
                case HordeAct.Burst: BeginBurst(p); break;
                case HordeAct.Court: BeginCourt(); break;
                default: BeginRide(p); break;
            }
        }

        /// <summary>A blow that belongs to no move of its own (the ring The Tear Itself owes when it turns).</summary>
        private void BeginExtra(BossCrystalMove blow)
        {
            _m = _extraMove;
            _t = 0f;
            _heldN = 0;
            _round = 0;
            _rounds = 1;
            _hurt = _passed = _set = _faceWay = false;
            _answered = BattleAnswer.None;
            _follow = null;
            Angry(false);
            if (_beast != null) _beast.HordePose(_row.Moves.Length);
            BeginCrystal(blow, 1f);
        }

        /// <summary>Hands a blow to the shared boss attack code. power scales its damage (a meal makes it stronger).</summary>
        private void BeginCrystal(BossCrystalMove src, float power)
        {
            if (src == null) { EndMove(); return; }
            _shot.Boss = src.Boss;
            _shot.Name = src.Name;
            _shot.Shape = src.Shape;
            _shot.Best = src.Best;
            _shot.Sign = src.Sign;
            _shot.Reach = src.Reach;
            _shot.Size = src.Size;
            _shot.Damage = src.Damage * power;
            _shot.Live = src.Live;
            _shot.Hits = src.Hits;
            _crystal.Begin(_shot, Body, null, null, _family, _strike, Wide, null);
            _stage = Stage.Sign;
            _crystalOn = _crystal.Busy;
            _ct = 0f;
            if (!_crystalOn) { EndMove(); return; }
            // The light of the sign sits in its breach core, not at its feet.
            Transform core = _look != null ? _look.Core : null;
            if (core != null) _flare = BattleFx.Flare(core, _family, Mathf.Clamp(0.5f + Wide * 0.3f, 0.6f, 1.6f), _crystal.Sign);
        }

        private void ClearMarks()
        {
            for (int i = 0; i < _marks.Length; i++)
            {
                if (_marks[i] != null) _marks[i].Cancel();
                _marks[i] = null;
            }
            if (_flare != null) _flare.Cancel();
            _flare = null;
        }

        /// <summary>The move is over as planned: it rests, and the swarm presses.</summary>
        private void EndMove()
        {
            float rest = _m != null ? _m.Rest : 1.5f;
            if (_crystal.Busy) _crystal.Stop();
            ClearMarks();
            _crystalOn = false;
            _faceWay = false;
            _heldN = 0;
            _m = null;
            _move = -1;
            _stage = Stage.Rest;
            // After half it rests a little shorter.
            _rest = Mathf.Max(_rest, rest * (Changed ? 0.85f : 1f));
            Angry(true);
        }

        /// <summary>The move is broken off (its balance broke, a mark was set off on it, it changed, the fight ended).</summary>
        private void StopMove()
        {
            if (_crystal.Busy) _crystal.Stop();
            ClearMarks();
            _crystalOn = false;
            _faceWay = false;
            _heldN = 0;
            _follow = null;
            if (_m != null && _beast != null) _beast.HordePoseEnd();
            _m = null;
            _move = -1;
            if (_stage == Stage.Prelude || _stage == Stage.Sign || _stage == Stage.Live) _stage = Stage.Rest;
            _rest = Mathf.Max(_rest, 0.8f);
        }

        private void TickMove(PlayerController p, float dt)
        {
            if (_m == null) { _stage = Stage.Rest; return; }
            switch (_stage)
            {
                case Stage.Prelude:
                    _t += dt;
                    if (_m.Act == HordeAct.Eat) EatPrelude(dt);
                    else if (_m.Act == HordeAct.Throw) ThrowPrelude();
                    else if (_t >= _m.Prelude) BeginCrystal(_m.Crystal, 1f);
                    break;
                case Stage.Sign:
                    if (_crystalOn) TickCrystal(p, dt);
                    else TickOwn(p, dt);
                    break;
                case Stage.Live:
                    RideLive(p, dt);
                    break;
            }
        }

        private void TickCrystal(PlayerController p, float dt)
        {
            _ct += dt;
            if (_m.Act == HordeAct.Throw && !ThrowHold()) return;
            bool over = _crystal.Tick(dt);
            BattleAnswer a = _crystal.TakeAnswer();
            if (a != BattleAnswer.None) _answered = a;
            if (!over) return;
            _crystalOn = false;
            _flare = null;
            if (_answered != BattleAnswer.None)
            {
                Reward(_answered);
                EndMove();
                return;
            }
            if (_m.Act == HordeAct.Throw && Changed && Tier == 1) AddZone(p.transform.position);
            _round++;
            if (_round < _rounds)
            {
                if (_beast != null && _move >= 0) _beast.HordePose(_move);
                if (_m.Act == HordeAct.Throw) BeginThrow();
                else BeginCrystal(_m.Crystal, _power);
                return;
            }
            if (_follow != null)
            {
                BossCrystalMove f = _follow;
                _follow = null;
                if (_beast != null) _beast.HordePose(_row.Moves.Length);
                BeginCrystal(f, 1f);
                return;
            }
            EndMove();
        }

        /// <summary>The right answer to one of its blows: it reels, and the pause after it belongs to the player.</summary>
        private void Reward(BattleAnswer a)
        {
            if (_beast == null) return;
            if (a == BattleAnswer.Parry || a == BattleAnswer.Clash) _beast.Stagger(1.4f);
            else if (a == BattleAnswer.Catch) _beast.Stagger(1f);
            else if (a == BattleAnswer.Slip) _beast.Stagger(0.6f);
        }

        // ================================================================== eating

        private void BeginEat()
        {
            _stage = Stage.Prelude;
            Vector3 feet = Body.transform.position;
            float farthest = 2f;
            if (Swarm != null)
            {
                for (int k = 0; k < _m.Bodies && _heldN < MostHeld; k++)
                {
                    int i = Swarm.BossNearest(feet, _m.Far + Wide, _held, _heldN);
                    if (i < 0) break;
                    _held[_heldN++] = i;
                    farthest = Mathf.Max(farthest, MathUtil.FlatDistance(Swarm.Agents[i].Pos, feet));
                }
            }
            _hadOne = _heldN > 0;
            _dragSpeed = Mathf.Clamp(farthest / Mathf.Max(0.4f, _m.Prelude) * 1.2f, 4f, 16f);
            _fxT = 0f;
            HordeBossSounds.Play(HordeBossSounds.Clip.Call, _family, Body.ChestPosition, 0.9f, 0.85f);
        }

        private void EatPrelude(float dt)
        {
            Vector3 mouth = Mouth(), under = mouth;
            under.y = Body.transform.position.y;
            float high = Mathf.Max(0.2f, mouth.y - under.y - 0.4f);
            int live = 0;
            for (int k = 0; k < _heldN; k++)
            {
                int i = _held[k];
                if (i < 0) continue;
                // One that was killed on the way is a meal it does not get.
                if (Swarm == null || !Swarm.BossLives(i)) { _held[k] = -1; continue; }
                live++;
                float far = MathUtil.FlatDistance(Swarm.Agents[i].Pos, under);
                if (far < Wide * 0.55f + 0.8f)
                {
                    Vector3 at = Swarm.BossMiddle(i);
                    Swarm.BossEat(i);
                    _held[k] = -1;
                    Ate(at, mouth);
                    continue;
                }
                Swarm.BossDrag(i, under, _dragSpeed, far < 3.5f ? high * (1f - far / 3.5f) : 0f);
                Swarm.BossLight(i, _t / Mathf.Max(0.2f, _m.Prelude));
            }
            _fxT -= dt;
            if (_fxT <= 0f)
            {
                _fxT = 0.2f;
                BattleFx.Inward(_family, mouth, 2.2f + Wide, 6, 0.12f);
            }
            bool late = _t >= _m.Prelude + 0.5f;
            if (!late && (live > 0 || _t < 0.45f)) return;
            _heldN = 0;
            _power = HordeBossRules.Fed(_eaten, _m.Bodies);
            _rounds = _m.Times > 1 ? HordeBossRules.Volley(_eaten, _m.Times) : 1;
            BeginCrystal(_m.Crystal, _power);
        }

        private void Ate(Vector3 at, Vector3 mouth)
        {
            _eaten++;
            if (Body.Health != null) Body.Health.Heal(Body.Health.MaxHealth * HordeBossRules.EatHeals);
            _load = Mathf.Clamp01(_load + 1f / Mathf.Max(1, _m.Bodies));
            BattleFx.Impact(mouth, Vector3.up, _family, 0.8f);
            BattleFx.Motes(_family, at, (mouth - at).normalized, 10f, 0.3f, 0.16f, 0.4f, 5);
            HordeBossSounds.Play(HordeBossSounds.Clip.Eat, _family, mouth, 0.9f, 0.9f + 0.07f * _eaten);
        }

        // ================================================================== throwing

        /// <summary>Where it holds the swarmer it is about to throw: before its chest.</summary>
        private Vector3 ThrowPoint()
        {
            Vector3 facing = _beast != null ? _beast.HordeFacing : Body.transform.forward;
            return Body.ChestPosition + facing * (Wide * 0.7f + 0.5f);
        }

        private void BeginThrow()
        {
            _stage = Stage.Prelude;
            _t = 0f;
            _rounds = Mathf.Max(1, _m.Times);
            _heldN = 1;
            _held[0] = Swarm != null ? Swarm.BossNearest(Body.transform.position, 14f + Wide, _held, 0) : -1;
            _hadOne = _held[0] >= 0;
        }

        private void ThrowPrelude()
        {
            ThrowCarry(0f);
            if (_t >= _m.Prelude) BeginCrystal(_m.Crystal, 1f);
        }

        private void ThrowCarry(float glow)
        {
            int i = _held[0];
            if (i < 0 || Swarm == null) return;
            if (!Swarm.BossLives(i)) { _held[0] = -1; return; }
            Vector3 at = ThrowPoint(), under = at;
            under.y = Body.transform.position.y;
            float far = MathUtil.FlatDistance(Swarm.Agents[i].Pos, under);
            Swarm.BossDrag(i, under, 14f, far < 2.5f ? (at.y - under.y) * (1f - far / 2.5f) : 0f);
            Swarm.BossLight(i, glow);
        }

        /// <summary>While the sign of a throw fills it holds the swarmer up. False when the throw was spoiled.</summary>
        private bool ThrowHold()
        {
            if (!_hadOne) return true;
            int i = _held[0];
            if (i >= 0 && (Swarm == null || !Swarm.BossLives(i)))
            {
                // He killed what it was about to throw: no bolt, and it stumbles.
                _held[0] = -1;
                _crystal.Stop();
                _crystalOn = false;
                _flare = null;
                if (_beast != null) _beast.Stagger(0.7f);
                EndMove();
                return false;
            }
            if (i < 0) return true;
            float leaves = _crystal.Sign - (_m.Crystal != null ? _m.Crystal.Live : 0.3f);
            if (_ct < leaves) { ThrowCarry(_ct / Mathf.Max(0.1f, leaves)); return true; }
            // It leaves the claw wrapped in crystal: the bolt is the swarmer.
            Vector3 at = Swarm.BossMiddle(i);
            Swarm.BossEat(i);
            _held[0] = -1;
            BattleFx.Impact(at, Vector3.up, _family, 0.6f);
            HordeBossSounds.Play(HordeBossSounds.Clip.Throw, _family, at, 0.9f, 1f + 0.08f * _round);
            return true;
        }

        // ================================================================== the court

        private readonly int[] _court = new int[MostHeld];
        private int _courtN;
        private bool _courtUp;
        private float _courtUntil;
        private WardLook _ward;

        private void BeginCourt()
        {
            _stage = Stage.Prelude;
            if (_courtUp || Swarm == null) return;
            Vector3 feet = Body.transform.position;
            _courtN = 0;
            for (int k = 0; k < _m.Bodies && _courtN < MostHeld; k++)
            {
                Vector3 dir = MathUtil.DirFromYaw(k * 360f / _m.Bodies);
                int i = Swarm.Add((int)_family, feet + dir * (_m.Radius + Wide), dir);
                if (i >= 0) _court[_courtN++] = i;
            }
            if (_courtN < HordeBossRules.CourtHolds) { _courtN = 0; return; }
            _courtUp = true;
            _courtUntil = _clock + 14f;
            _ringR = _m.Radius + Wide;
            _ward = BattleFx.Ward(Body, _family);
            BattleSounds.Play(BattleSounds.Clip.WardUp, _family, Body.ChestPosition, 1f, 0.8f);
            HordeBossSounds.Play(HordeBossSounds.Clip.Call, _family, Body.ChestPosition, 0.9f, 1.2f);
        }

        /// <summary>The court stands in a slow ring around her and cannot bite; while enough of it lives her ward holds.</summary>
        private void TickCourt(float dt)
        {
            if (!_courtUp) return;
            if (Swarm == null) { EndCourt(false); return; }
            Vector3 feet = Body.transform.position;
            int live = 0, n = Mathf.Max(1, _courtN);
            for (int k = 0; k < _courtN; k++)
            {
                int i = _court[k];
                if (i < 0) continue;
                if (!Swarm.BossLives(i)) { _court[k] = -1; continue; }
                live++;
                Vector3 want = feet + MathUtil.DirFromYaw(k * 360f / n + _clock * 22f) * _ringR;
                Swarm.BossDrag(i, want, 5f, 0f);
            }
            if (_ward != null) _ward.Set(live / (float)n);
            if (live < HordeBossRules.CourtHolds) EndCourt(true);
            else if (_clock > _courtUntil) EndCourt(false);
        }

        /// <summary>The ward is gone. broken: enough of the court was killed, so it bursts and she reels.</summary>
        private void EndCourt(bool broken)
        {
            if (!_courtUp) return;
            _courtUp = false;
            _courtN = 0;
            if (_ward != null)
            {
                if (broken) _ward.Break();
                else _ward.Remove();
                _ward = null;
            }
            if (!broken || Body == null) return;
            BattleSounds.Play(BattleSounds.Clip.WardBreak, _family, Body.ChestPosition, 1f, 1f);
            if (_beast != null) _beast.Stagger(1.2f);
        }

        // ================================================================== burning ground (the Gleaner after half)

        private const int MostZones = 3;
        private const float ZoneRadius = 2.4f, ZoneSeconds = 6f;
        private readonly Vector3[] _zoneAt = new Vector3[MostZones];
        private readonly float[] _zoneUntil = new float[MostZones];
        private readonly ZoneLook[] _zoneLook = new ZoneLook[MostZones];
        private float _zoneTick;

        private void AddZone(Vector3 at)
        {
            int slot = 0;
            for (int i = 1; i < MostZones; i++) if (_zoneUntil[i] < _zoneUntil[slot]) slot = i;
            if (_zoneLook[slot] != null) _zoneLook[slot].End();
            _zoneAt[slot] = at;
            _zoneUntil[slot] = _clock + ZoneSeconds;
            _zoneLook[slot] = BattleFx.Zone(at, ZoneRadius, _family, ZoneSeconds);
            BattleSounds.Play(BattleSounds.Clip.Zone, _family, at, 0.8f, 1f);
        }

        private void TickZones(PlayerController p, float dt)
        {
            _zoneTick -= dt;
            if (_zoneTick > 0f) return;
            _zoneTick = 0.5f;
            if (p == null || p.IsDead || p.Health == null || p.InVehicle) return;
            for (int i = 0; i < MostZones; i++)
            {
                if (_zoneUntil[i] <= _clock) continue;
                Vector3 d = p.transform.position - _zoneAt[i];
                if (d.x * d.x + d.z * d.z > ZoneRadius * ZoneRadius || Mathf.Abs(d.y) > 2.5f) continue;
                _own.Damage = 0.22f;
                _own.Hits = 1;
                float amount = BossCrystalRules.Hit(_own, _strike, p.Health.MaxHealth, (int)Settings.Difficulty, CombatDirector.PlayerDamageTaken);
                DamageInfo info = DamageInfo.Make(amount, p.transform.position, Vector3.up, Body.gameObject, DamageType.Fire);
                info.HasFamily = true;
                info.Family = _family;
                info.Flags = DamageFlags.Unblockable;
                p.Health.TakeDamage(info);
                return;
            }
        }

        private void DropZones()
        {
            for (int i = 0; i < MostZones; i++)
            {
                if (_zoneLook[i] != null) _zoneLook[i].End();
                _zoneLook[i] = null;
                _zoneUntil[i] = 0f;
            }
        }
    }
}
