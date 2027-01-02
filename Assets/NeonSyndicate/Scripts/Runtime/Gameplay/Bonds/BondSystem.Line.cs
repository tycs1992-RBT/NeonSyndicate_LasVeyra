using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The Link: a held line of crystal light from his hand to the heart of his pet. The pet springs to the far side of the crowd and
    /// holds its end there; he walks round them, and whoever the line is swept through is cut and carries the mark of the pet. The line
    /// burns the Bond bar and breaks when the two are too far apart or a wall stands between them. The numbers are BondLineRules, the
    /// light is BondLineFx, trading places is in BondSystem.Trade, the repeated hand moves are in BondSystem.Mirror.
    /// </summary>
    public sealed partial class BondSystem
    {
        /// <summary>What the line knows of one enemy near it.</summary>
        private sealed class LineFoe
        {
            public Vector3 At;
            public float Cut = -9f, Point = -9f;
            public bool In;
        }

        private readonly Dictionary<int, LineFoe> _lineFoes = new Dictionary<int, LineFoe>(64);
        private readonly List<CharacterBase> _lineNear = new List<CharacterBase>(64);
        private bool _lineOn, _lineLeapt, _lineAtPlace, _lineRight, _lineArm, _lineShows;
        private int _lineUid;
        private float _lineT, _lineBegan, _lineRestAt, _lineWallT, _lineCalmT, _lineOwnAt, _lineRoomAt, _lineWindowAt, _lineSparkAt, _lineSoundAt, _lineTeachAt, _lineShowsAt, _lineFaceUntil;
        private int _lineCuts, _lineTurn = 1, _lineHits, _lineKills;
        private Vector3 _lineSpot, _lineMiddle, _lineFace, _linePalm, _lineHeart, _lineHeroWas, _linePetWas;

        /// <summary>True while the line of light joins the two.</summary>
        public bool LineOn { get { return _lineOn; } }

        /// <summary>True when the two buttons of the Link begin it now.</summary>
        public bool LineReady { get { return WhyNoLine().Length == 0; } }

        /// <summary>How many cuts the line has given and how many of them were the last (for tests and the workshop page).</summary>
        public int LineHits { get { return _lineHits; } }
        public int LineKills { get { return _lineKills; } }

        /// <summary>Why no line can be drawn now ("" when it can).</summary>
        public string WhyNoLine()
        {
            CompanionRecord r = Active;
            PlayerController pl = Game.Player;
            if (r == null || pl == null) return "You have no pet.";
            if (!BondLineRules.Holds(StageOf(r)) || !Partner(r)) return NameOf(r) + " is still too small for the Link.";
            if (_lineOn || _formOn || Spent || RiteOn || _synergyRunning04N) return NameOf(r) + " is busy.";
            if (r.State == (int)CompanionState.Downed) return NameOf(r) + " is down.";
            if (r.State == (int)CompanionState.Resting || r.State == (int)CompanionState.Fused) return NameOf(r) + " is busy.";
            if (_folded) return "There is no room for the Link here.";
            if (_body == null || _body.Hidden || _riding || _revealT >= 0f) return "Hold N to call " + NameOf(r) + " first.";
            if (pl.IsDead || pl.InVehicle || pl.Mounted || pl.IsRagdolled || pl.Climbing || pl.Entering || pl.HeldPerson != null || pl.HeldVehicle != null) return "Not now.";
            if (Time.time < _lineRestAt) return "The line rests: " + Mathf.CeilToInt(_lineRestAt - Time.time) + " s.";
            if (_linkMeter < BondLineRules.Needs) return "The Link needs a quarter of the bond bar.";
            if ((_body.transform.position - pl.transform.position).magnitude > BondLineRules.Breaks + LineLonger) return NameOf(r) + " is too far away.";
            if (!CombatDirector.InCombat && !FoeNear(pl.transform.position, BondLineRules.FightNear)) return "The Link is made for fights.";
            return "";
        }

        /// <summary>Draws the line. Also the door for tests and pictures.</summary>
        public bool StartLine()
        {
            if (WhyNoLine().Length > 0) return false;
            CompanionRecord r = Active;
            PlayerController pl = Game.Player;
            EndAssist();
            EndBrace(false);
            _body.StopLeap();
            _body.ClearAction();
            if (r.State == (int)CompanionState.Waiting)
            {
                r.State = (int)CompanionState.Following;
                _body.Mode = CompanionMode.Follow;
                _body.ClearBlock();
            }
            _lineOn = true;
            _lineUid = r.Uid;
            _lineLeapt = _lineAtPlace = false;
            _lineT = _lineWallT = _lineCalmT = 0f;
            _lineBegan = _linkMeter;
            _lineHits = _lineKills = _lineCuts = 0;
            _lineOwnAt = Time.time + BondLineRules.OwnEvery;
            _lineSpot = _body.transform.position;
            _lineHeroWas = pl.transform.position;
            _linePetWas = _lineSpot;
            _lineFoes.Clear();
            _lineFaceUntil = 0f;
            _tradeAt = Time.time + 0.6f;
            ClearMirror();
            LineMiddle(pl);
            LineEnds(pl);
            WarFamily f = HeartOf(r);
            BondLineFx.Begin(_linePalm, _lineHeart, GauntletRules.Family(Gauntlets.Main), f, BondLineRules.GrowSeconds);
            PetSounds.Play(PetSounds.Clip.Link, _lineHeart, 0.9f, 1f);
            BattleSounds.Play(BattleSounds.Clip.WardUp, f, _linePalm, 0.55f, 1.25f);
            _body.Glow(2f);
            if (_heartLook != null) _heartLook.Flare(1.2f);
            Pad.Rumble(0.25f, 0.5f, 0.2f);
            CombatDirector.MarkCombat();
            MoveBook.Used("pet.line");
            if (!MoveBook.Known("pet.trade")) MoveBook.Teach("pet.trade");
            _cardRefreshH8S = 0f;
            return true;
        }

        /// <summary>The line goes out. A text says why ("" and null say nothing).</summary>
        public void EndLine(string why)
        {
            if (!_lineOn) return;
            _lineOn = false;
            _lineRestAt = Time.time + BondLineRules.Rest;
            CompanionRecord r = Active;
            WarFamily f = r != null ? HeartOf(r) : WarFamily.Ember;
            BondLineFx.End(_linePalm, _lineHeart, f, 0.5f);
            BattleSounds.Play(BattleSounds.Clip.WardBreak, f, _linePalm, 0.4f, 1.3f);
            ClearMirror();
            _lineFoes.Clear();
            _ownAt = Time.time + 0.8f;
            _cardRefreshH8S = 0f;
            LineArm(Game.Player, false);
            if (!string.IsNullOrEmpty(why)) Say(why, 2.5f, true);
        }

        private void ClearLine()
        {
            if (_lineOn) EndLine(null);
            _lineRestAt = _tradeAt = 0f;
            _tradeTurn = 0f;
            _chordT = -1f;
            _lineWaitUp = false;
        }

        // ------------------------------------------------------------------ one frame

        /// <summary>One frame of the line. Runs in every fight, also to teach it.</summary>
        private void TickLine(CompanionRecord r, PlayerController pl, float dt)
        {
            TickTrade(pl);
            if (!_lineOn)
            {
                if (Time.time < _lineShowsAt) return;
                _lineShowsAt = Time.time + 0.25f;
                _lineShows = CombatDirector.InCombat && LineReady;
                if (!_lineShows || MoveBook.Known("pet.line") || Time.time < _lineTeachAt) return;
                _lineTeachAt = Time.time + 9f;
                MoveBook.Teach("pet.line");
                return;
            }
            string over = LineOver(r, pl, dt);
            if (over != null)
            {
                EndLine(over);
                return;
            }
            _lineT += dt;
            _linkMeter = BondLineRules.Drain(_linkMeter, dt);
            LineMiddle(pl);
            if (!_lineLeapt && _lineT >= BondLineRules.LeapAfter) LeapOut(r, pl);
            if (_lineLeapt && !_lineAtPlace && _lineT > 0.4f && !_body.Leaping && _revealT < 0f)
            {
                _lineAtPlace = true;
                _lineHeroWas = pl.transform.position;
                _linePetWas = _body.transform.position;
            }
            if (_lineAtPlace) LineCuts(r, pl, dt);
            _lineHeroWas = pl.transform.position;
            _linePetWas = _body.transform.position;
            TickMirror(r, pl, dt);
            if (Time.time >= _lineOwnAt) LineOwn(r, pl);
        }

        /// <summary>Null while the line holds, "" when it ends without a word, else what is said.</summary>
        private string LineOver(CompanionRecord r, PlayerController pl, float dt)
        {
            if (r == null || pl == null || r.Uid != _lineUid || pl.IsDead || pl.InVehicle || pl.Mounted || pl.Entering || _formOn || Spent || RiteOn || QaTools.Busy) return "";
            if (r.State == (int)CompanionState.Downed || r.State == (int)CompanionState.Resting || r.State == (int)CompanionState.Fused || Game.State != GameState.Playing) return "";
            if (_folded) return "No room for " + NameOf(r) + ": the line goes out.";
            if (_body == null || _body.Hidden || _riding) return "";
            if (_linkMeter <= 0f) return "The bond is burnt down: the line goes out.";
            float far = MathUtil.Flat(_body.transform.position - pl.transform.position).magnitude;
            if (far > BondLineRules.Breaks + LineLonger || Mathf.Abs(_body.transform.position.y - pl.transform.position.y) > 9f) return "Too far apart: the line broke.";
            _lineWallT = LineClear(pl.ChestPosition, _body.ChestPosition) ? 0f : _lineWallT + dt;
            if (_lineWallT > BondLineRules.WallSeconds) return "A wall cut the line.";
            _lineCalmT = CombatDirector.InCombat || _lineMiddle != Vector3.zero ? 0f : _lineCalmT + dt;
            return _lineCalmT > BondLineRules.CalmSeconds ? "" : null;
        }

        /// <summary>The middle of the enemies round him (zero when there is nobody).</summary>
        private void LineMiddle(PlayerController pl)
        {
            List<CharacterBase> foes = LootCombat.FoesAround(pl.ChestPosition, BondLineRules.Around, pl.gameObject);
            Vector3 sum = Vector3.zero;
            int n = 0;
            for (int i = 0; i < foes.Count; i++)
            {
                if (!IsHostileTarget(foes[i]) || foes[i].NeverHarmed) continue;
                sum += foes[i].transform.position;
                n++;
            }
            _lineMiddle = n > 0 ? sum / n : Vector3.zero;
        }

        // ------------------------------------------------------------------ the place of the pet

        private void LeapOut(CompanionRecord r, PlayerController pl)
        {
            _lineLeapt = true;
            Vector3 spot = Vector3.zero, hero = pl.transform.position, middle = _lineMiddle != Vector3.zero ? _lineMiddle : hero;
            int stage = StageOf(r);
            bool found = false;
            for (int i = 0; i < 9 && !found; i++)
            {
                spot = BondLineRules.Far(hero, middle, pl.transform.forward, i);
                found = LineRoom(pl, stage, ref spot);
            }
            if (!found) spot = _body.transform.position;
            _lineSpot = spot;
            _body.FightSet = true;
            _body.FightAt = spot;
            _body.FightFace = middle != hero ? middle + Vector3.up : pl.ChestPosition;
            if (!found) return;
            Vector3 aim = spot + Vector3.up * (_body.Profile.Locomotion == CompanionLocomotion.Hover ? _body.Profile.HoverHeight : 0f);
            if ((spot - _body.transform.position).magnitude < 1.2f) return;
            if (!_body.StartLeap(() => aim, 0f, CreatureAction.Roar, null, LeapEnd.Stay)) Shift(r);
        }

        /// <summary>True when a body of this stage finds ground and room there, on his level and in his sight. Puts the place on the ground.</summary>
        private bool LineRoom(PlayerController pl, int stage, ref Vector3 spot)
        {
            RaycastHit hit;
            if (!Physics.Raycast(spot + Vector3.up * 2.4f, Vector3.down, out hit, 5.6f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return false;
            if (hit.normal.y < 0.6f || !WorldBounds.SameLayer(hit.point, pl.transform.position) || !RoomAt(hit.point, stage)) return false;
            if (!LineClear(pl.ChestPosition, hit.point + Vector3.up * Mathf.Max(0.8f, PetStageRules.Height(stage) * 0.5f))) return false;
            spot = hit.point;
            return true;
        }

        /// <summary>The pet holds its end of the line: it stays where it stands, steps back when he comes too near, comes after him when he runs off.</summary>
        private void LinePlace(CompanionRecord r, PlayerController pl)
        {
            _body.FightSet = true;
            if (_lineAtPlace && Time.time >= _lineRoomAt)
            {
                _lineRoomAt = Time.time + 0.15f;
                Vector3 hero = pl.transform.position, want = BondLineRules.Keep(hero, _lineSpot);
                // The jackal cannot stand still: it circles the crowd and drags its end of the line along.
                if (want == _lineSpot && r.Archetype == BondIds.NeonJackal && _lineMiddle != Vector3.zero)
                {
                    Vector3 round = Quaternion.Euler(0f, 5f * _lineTurn, 0f) * MathUtil.Flat(_lineSpot - _lineMiddle);
                    if (round.sqrMagnitude > 1f) want = BondLineRules.Keep(hero, new Vector3(_lineMiddle.x + round.x, _lineSpot.y, _lineMiddle.z + round.z));
                    Vector3 test = want;
                    if (!LineRoom(pl, StageOf(r), ref test)) _lineTurn = -_lineTurn;
                }
                if (want != _lineSpot && LineRoom(pl, StageOf(r), ref want)) _lineSpot = want;
            }
            _body.FightAt = _lineSpot;
            _body.FightFace = Time.time < _lineFaceUntil ? _lineFace : _lineMiddle != Vector3.zero ? _lineMiddle + Vector3.up : pl.ChestPosition;
        }

        /// <summary>From its place it sends a lance of its own now and then.</summary>
        private void LineOwn(CompanionRecord r, PlayerController pl)
        {
            _lineOwnAt = Time.time + BondLineRules.OwnEvery;
            if (!_lineAtPlace || _body.ActionPlaying || _body.Leaping) return;
            CharacterBase target = OwnTarget(r, pl);
            if (target == null) return;
            LineLook(target.ChestPosition, 0.8f);
            _body.PlayAction(r.Archetype == BondIds.StormSkimmer ? CreatureAction.Spit : CreatureAction.Breath, 0.6f, 0.2f, 0.4f, null);
            FarShot(r, _body.MouthPosition, target, OwnWorth(r) * 0.8f, true, 0.18f);
            BattleSounds.Play(BattleSounds.Clip.Bolt, HeartOf(r), _body.MouthPosition, 0.5f, 1.2f);
        }

        private void LineLook(Vector3 at, float seconds)
        {
            _lineFace = at;
            _lineFaceUntil = Time.time + seconds;
            _body.SetLook(at);
        }

        // ------------------------------------------------------------------ the cuts

        private void LineCuts(CompanionRecord r, PlayerController pl, float dt)
        {
            Vector3 palm = pl.transform.position, heart = _body.transform.position, palmSpeed = (palm - _lineHeroWas) / dt, heartSpeed = (heart - _linePetWas) / dt;
            float len = MathUtil.Flat(heart - palm).magnitude, half = BondLineRules.Half(r.Archetype);
            if (Time.time >= _lineWindowAt)
            {
                _lineWindowAt = Time.time + 0.1f;
                _lineCuts = 0;
            }
            _lineNear.Clear();
            _lineNear.AddRange(LootCombat.FoesAround((palm + heart) * 0.5f + Vector3.up, len * 0.5f + 1.6f, pl.gameObject));
            if (_lineFoes.Count > 220) _lineFoes.Clear();
            for (int i = 0; i < _lineNear.Count; i++)
            {
                CharacterBase c = _lineNear[i];
                if (c == null || c.IsDead || !IsHostileTarget(c) || c.NeverHarmed || c.InVehicle) continue;
                Vector3 at = c.transform.position;
                LineFoe f;
                int id = c.GetInstanceID();
                if (!_lineFoes.TryGetValue(id, out f))
                {
                    f = new LineFoe { At = at };
                    _lineFoes.Add(id, f);
                }
                float along, side;
                bool now = BondLineRules.Touches(_lineHeroWas, _linePetWas, f.At, palm, heart, at, half + Girth(c), out along, out side)
                    && Mathf.Abs(at.y - Mathf.Lerp(palm.y, heart.y, Mathf.Clamp01(along))) < 2.8f;
                float speed = now ? BondLineRules.Across(palm, heart, palmSpeed, heartSpeed, along, Vector3.ClampMagnitude((at - f.At) / dt, 9f)) : 0f;
                if (now && _lineCuts < BondLineRules.MostCuts && BondLineRules.Cuts(f.In, Time.time - f.Cut, speed)) LineCut(r, pl, c, f, along, BondLineRules.Speed01(speed));
                f.In = now;
                f.At = at;
            }
            _lineNear.Clear();
        }

        private static float Girth(CharacterBase c) { return Mathf.Clamp(0.35f + c.BodyRadius, 0.25f, 1.8f); }

        /// <summary>The line goes through one enemy: damage in the crystal of the heart, a push, a point of the pet's mark.</summary>
        private void LineCut(CompanionRecord r, PlayerController pl, CharacterBase c, LineFoe f, float along, float speed01)
        {
            _lineCuts++;
            f.Cut = Time.time;
            bool small = Creature.InSwarm(c);
            float dmg = LineWorth(r, speed01), points = 0f;
            if (small) dmg = Mathf.Max(dmg, c.Health.MaxHealth / BondLineRules.SwarmCuts(HordeSystem.TierNow) + 1f);
            else if (Time.time - f.Point >= BondLineRules.PointRest)
            {
                f.Point = Time.time;
                points = BondLineRules.Points(speed01);
            }
            Vector3 on = Vector3.Lerp(_linePalm, _lineHeart, Mathf.Clamp01(along)), at = c.ChestPosition, way = _lineHeart - _linePalm;
            at.y = Mathf.Clamp(on.y, c.transform.position.y + 0.3f, Mathf.Max(c.transform.position.y + 0.6f, c.HeadPosition.y));
            bool hit;
            // The line goes round the cover a crew gives each other: that is what it is for.
            CrewBattle.FullWorth(true);
            try { hit = PetBlow(r, c, dmg, points, on, BondLineRules.Push(r.Archetype, speed01), true, BattleSource.Pet); }
            finally { CrewBattle.FullWorth(false); }
            if (!hit) return;
            _lineHits++;
            WarFamily family = HeartOf(r);
            BondLineFx.Cut(at, way.normalized, family, speed01);
            if (Time.time >= _lineSoundAt)
            {
                _lineSoundAt = Time.time + 0.06f;
                BattleSounds.Play(speed01 > 0.6f ? BattleSounds.Clip.HitBig : BattleSounds.Clip.Hit, family, at, Mathf.Lerp(0.35f, 0.65f, speed01), Random.Range(1.05f, 1.3f));
                Pad.Rumble(0.1f + 0.2f * speed01, 0.25f, 0.08f);
            }
            if (c.IsDead)
            {
                _lineKills++;
                LineBack(BondLineRules.KillGives * (small ? CrowdGives : 1f));
                return;
            }
            if (small) return;
            if (family == WarFamily.Storm) LineSpark(r, pl, c, dmg * 0.5f, at);
            else if (family == WarFamily.Void && Light(c)) LinePull(c, on);
            else SmallEffect(r, c, dmg);
        }

        /// <summary>What a cut is worth: its own numbers with the rank, the level and the heart of this pet.</summary>
        private float LineWorth(CompanionRecord r, float speed01)
        {
            int stage = StageOf(r);
            return BondLineRules.Damage(stage, speed01) * OwnWorth(r) / Mathf.Max(0.01f, PetStageRules.Power(stage) * PetBattleRules.OwnDamage(r.Archetype));
        }

        /// <summary>A storm heart: the cut jumps on to one more who stands near.</summary>
        private void LineSpark(CompanionRecord r, PlayerController pl, CharacterBase first, float dmg, Vector3 at)
        {
            if (Time.time < _lineSparkAt) return;
            CharacterBase next = LootCombat.NearestFoe(at, 4f, pl.gameObject, first, null);
            if (next == null || !IsHostileTarget(next) || next.NeverHarmed || !LineClear(at, next.ChestPosition)) return;
            _lineSparkAt = Time.time + 0.25f;
            Arc(at, next.ChestPosition, PetHeartRules.Crystal(WarFamily.Storm));
            PetBlow(r, next, dmg, 0f, at, 6f, false, BattleSource.Pet);
        }

        /// <summary>A void heart: the line drags a light one a step along itself, so that the crowd closes up.</summary>
        private void LinePull(CharacterBase c, Vector3 on)
        {
            if (c.IsRagdolled || c.InVehicle) return;
            Vector3 middle = _lineMiddle != Vector3.zero ? _lineMiddle : on, to = MathUtil.Flat(middle - c.transform.position);
            if (to.magnitude < 0.8f) return;
            for (int i = 0; i < _drags.Count; i++)
                if (_drags[i].Who == c) { _drags.RemoveAt(i); break; }
            _drags.Add(new Drag { Who = c, Velocity = to.normalized * (1.2f / DragSeconds), Left = DragSeconds });
        }

        /// <summary>Something good in a fight feeds the bar while the line burns it, up to the ceiling of this Link.</summary>
        private void LineBack(float add) { _linkMeter = Mathf.Max(_linkMeter, Mathf.Min(_linkMeter + add, Mathf.Min(1f, _lineBegan + BondLineRules.MostBack))); }

        // ------------------------------------------------------------------ one guard for both

        /// <summary>
        /// While the line holds, his guard covers the pet as well: a blow on it costs him half the stamina and no health of the pet. A guard
        /// that comes up as the blow lands throws the attacker back and makes the next repeated hand move as strong as his own.
        /// </summary>
        private bool GuardedForBoth(CompanionRecord r, DamageInfo info)
        {
            PlayerController pl = Game.Player;
            if (!_lineOn || pl == null || pl.Combat == null || !pl.Combat.Guarding) return false;
            CharacterBase who = info.Source != null ? info.Source.GetComponentInParent<CharacterBase>() : null;
            bool parry = pl.Combat.GuardSeconds <= PlayerCombat.ParrySeconds;
            if (!parry && !pl.Combat.PayGuard(info, BondLineRules.SharedGuard)) return false;
            WarFamily f = HeartOf(r);
            Vector3 at = _body.ChestPosition, way = info.Direction.sqrMagnitude > 0.01f ? -info.Direction.normalized : _body.transform.forward;
            BattleAnswer a = parry ? BattleAnswer.Parry : BattleAnswer.Guard;
            BattleFx.Answer(a, at + way * 0.5f, at + way * 2f, f, parry ? 1.5f : 1.1f);
            BattleSounds.Play(parry ? BattleSounds.Clip.ParryRing : BattleSounds.Clip.Guard, f, at, 0.8f, 0.95f);
            _linkMeter = BondLineRules.Back(_linkMeter, _lineBegan, AnswerRules.Bond(a, parry));
            if (!parry) return true;
            _mirrorFull = true;
            if (who != null && !who.IsDead && !who.IsPlayer) Pin(who, 1f);
            if (Game.Hud != null) Game.Hud.CombatText(AnswerRules.Word(a) + " FOR BOTH", AnswerRules.Tint(a));
            return true;
        }

        /// <summary>The pet takes a heavy blow for him across the line, without leaving its place.</summary>
        private void StepAcross(CompanionRecord r, PlayerController pl, CharacterBase attacker, DamageInfo info, Vector3 way)
        {
            WarFamily f = HeartOf(r);
            Vector3 chest = pl.ChestPosition;
            Streak(_body.ChestPosition, chest, PetHeartRules.Crystal(f));
            BattleFx.Answer(BattleAnswer.Guard, chest + way * 0.5f, chest + way * 2f, f, 1.7f);
            BattleSounds.Play(BattleSounds.Clip.WardBreak, f, chest, 0.9f, 1.1f);
            _body.Glow(2f);
            if (Game.Cam != null) Game.Cam.Shake(0.25f);
            Pad.Rumble(0.6f, 0.5f, 0.2f);
            CombatDirector.MarkCombat();
            CombatDirector.HitStop(0.08f);
            HurtActive(Mathf.Min(info.Amount * 0.6f, MaxHealthOf(r) * 0.3f), info.Direction);
            if (attacker != null && !attacker.IsDead && !attacker.IsPlayer && (attacker.transform.position - pl.transform.position).magnitude < 5f) Pin(attacker, 1f);
            _cardRefreshH8S = 0f;
        }

        // ------------------------------------------------------------------ the light and his arm

        /// <summary>After everybody has moved: the two ends of the line where his palm and its heart are now.</summary>
        private void LateUpdate()
        {
            PlayerController pl = Game.Player;
            if (!_lineOn || _body == null || pl == null)
            {
                if (_lineArm) LineArm(pl, false);
                return;
            }
            LineEnds(pl);
            CompanionRecord r = Active;
            if (r == null) return;
            BondLineFx.Draw(_linePalm, _lineHeart, GauntletRules.Family(Gauntlets.Main), HeartOf(r), Mathf.Clamp01(_lineT / BondLineRules.GrowSeconds),
                BondLineRules.Strain(MathUtil.Flat(_lineHeart - _linePalm).magnitude), false);
            LineArm(pl, true);
        }

        /// <summary>The hand on the side of the pet holds the line.</summary>
        private void LineEnds(PlayerController pl)
        {
            Vector3 to = pl.transform.InverseTransformPoint(_body.transform.position);
            if (to.x > 0.6f) _lineRight = true;
            else if (to.x < -0.6f) _lineRight = false;
            _linePalm = ArmWeapons.HandPoint(pl, !_lineRight);
            _lineHeart = _body.ChestPosition;
        }

        /// <summary>While his hands are free that arm is held out at the pet, as if he led it on a rope of light.</summary>
        private void LineArm(PlayerController pl, bool on)
        {
            HumanoidPose pose = pl != null && pl.Anim != null ? pl.Anim.Pose : null;
            if (pose == null)
            {
                _lineArm = false;
                return;
            }
            bool free = on && pl.Combat != null && pl.Combat.State == PlayerCombat.Phase.Free && !pl.Combat.Guarding && !CrewBattle.InClash && !pl.Climbing && !pl.IsRagdolled && Act.Bare
                && !Act.FarAimHeld && pl.TravelState == TravelMode.None && (ArmWeapons.Instance == null || !ArmWeapons.Instance.Busy);
            if (!free)
            {
                if (_lineArm && !CrewBattle.InClash) SetHands(pose, pose.HandGoal, 0, HandShape.Count);
                _lineArm = false;
                return;
            }
            Vector3 way = MathUtil.Flat(_body.transform.position - pl.transform.position);
            float turn = Mathf.DeltaAngle(pl.transform.eulerAngles.y, MathUtil.YawOf(way)), side = _lineRight ? 1f : -1f;
            turn = side * Mathf.Clamp(turn * side, -12f, 112f);
            Vector3 dir = Quaternion.Euler(0f, pl.transform.eulerAngles.y + turn, 0f) * Vector3.forward;
            SetHands(pose, pl.ChestPosition + pl.transform.right * (0.17f * side) + dir * 0.62f + Vector3.up * 0.05f, _lineRight ? 1 : 3, HandShape.Palm);
            _lineArm = true;
        }

        // ------------------------------------------------------------------ the screen

        /// <summary>The line of text under the Bond bar while the two are linked.</summary>
        private string LineHint()
        {
            PlayerController pl = Game.Player;
            bool pad = Pad.Connected && Pad.LastUsed;
            string key = pad ? Pad.Tag(PadButton.North) : Act.Bare ? AssistKeyName() : "U", chord = pad ? Pad.Tag(PadButton.LT) + "+" + key : "RMB+C";
            float far = pl != null && _body != null ? MathUtil.Flat(_body.transform.position - pl.transform.position).magnitude : 0f;
            if (far > BondLineRules.Warn + LineLonger) return "TOO FAR: go back to " + NameOf(Active);
            float wait = _tradeAt - Time.time;
            return "LINK " + Mathf.CeilToInt(_linkMeter * BondLineRules.FullSeconds) + "s  " + key + (wait > 0f ? ": swap in " + Mathf.CeilToInt(wait) : ": swap") + "  hold " + chord + ": end";
        }

        /// <summary>For tests and the workshop page.</summary>
        public string LineState
        {
            get
            {
                PlayerController pl = Game.Player;
                float far = pl != null && _body != null ? MathUtil.Flat(_body.transform.position - pl.transform.position).magnitude : 0f;
                return "line " + _lineOn + " t " + _lineT.ToString("0.0") + " at place " + _lineAtPlace + " long " + far.ToString("0.0") + " bar " + _linkMeter.ToString("0.00") + " cuts " + _lineHits + " kills " + _lineKills
                    + " mirrored " + _mirrorDone + " why not: " + (_lineOn ? "" : WhyNoLine());
            }
        }
    }
}
