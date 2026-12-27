using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The pet fights the whole fight beside Malik. Without any order it leaps at an enemy, bites and comes back, or throws a
    /// crystal lance from where it stands, always in the family of its heart. Its hits fill marks and set marks off like a
    /// third hand, but Malik's own set off comes first (PetBattleRules.HeroFirst). An order always goes before its own ideas.
    /// </summary>
    public sealed partial class BondSystem
    {
        /// <summary>A crystal lance on its way from the pet (or from the wings of the Bond Form).</summary>
        private sealed class PetShot
        {
            public GameObject Body;
            public CharacterBase Who;
            public Vector3 At, To;
            public WarFamily Family;
            public float Speed, Wait, Damage, Points, Size;
            public bool Takes, Drops, Shown;
            /// <summary>A far attack drawn by PetFx: which pet, in which stage, how wide (-1 = a plain lance).</summary>
            public int Pet = -1, Stage;
            public float Reach = 1f;
            public BattleSource Source;
        }

        private struct MarkedFoe
        {
            public CharacterBase Who;
            public float At;
        }

        private readonly List<PetShot> _shots = new List<PetShot>(16);
        private readonly Stack<PetShot> _shotPool = new Stack<PetShot>(16);
        private readonly List<MarkedFoe> _heroMarks = new List<MarkedFoe>(8);
        private float _ownAt, _petTookAt = -99f;
        private int _ownCount;
        private PetStandIn _standIn;

        /// <summary>The stand-in enemies go for while the pet is out (null while it is down or away).</summary>
        public PetStandIn StandIn { get { return _standIn; } }

        /// <summary>One frame of the partner: lances in flight, its own attacks, held and taunted enemies, the Bond Form, growing.</summary>
        private void TickFight(float dt)
        {
            CompanionRecord r = Active;
            PlayerController pl = Game.Player;
            TickStandIn(r);
            TickForm(r, pl, dt);
            if (dt <= 0f) return;
            TickShots(dt);
            TickHeld(dt);
            TickPull(pl, dt);
            TickTaunt();
            TickGetUp(r, pl, dt);
            TickGrowth(r, pl, dt);
            TickStages(r);
            TickSaddle(r, pl);
            TickSky(r, pl);
            TickPlace(r, pl);
            TickBaby(r, pl);
            TickFoldedFight(r, pl);
            TickUnleash(r, pl, dt);
            TickGreat(r, pl, dt);
            TickFoot(r, pl);
            TickLine(r, pl, dt);
            if (_lineOn) return;
            if (!FightsNow(r, pl))
            {
                _ownAt = Mathf.Max(_ownAt, Time.time + 0.6f);
                return;
            }
            if (Time.time < _ownAt) return;
            CharacterBase target = OwnTarget(r, pl);
            if (target == null)
            {
                _ownAt = Time.time + 0.4f;
                return;
            }
            StartOwn(r, pl, target);
        }

        private bool _footOn;

        /// <summary>The ring on the ground under the pet, as long as a fight is on and it stands there in its own body.</summary>
        private void TickFoot(CompanionRecord r, PlayerController pl)
        {
            bool on = r != null && pl != null && _body != null && !_body.Hidden && !_folded && !_formOn && !Spent && Partner(r) && CombatDirector.InCombat && !pl.Mounted && !pl.InVehicle
                && r.State != (int)CompanionState.Downed && r.State != (int)CompanionState.Fused;
            if (on) PetFx.Foot(_body.transform, HeartOf(r), PetStageRules.Ring(StageOf(r)), true);
            else if (_footOn) PetFx.Foot(null, WarFamily.Ember, 0f, false);
            _footOn = on;
        }

        /// <summary>A fight is on, nobody told the pet to do something else, and Malik is not sneaking up on anybody.</summary>
        private bool FightsNow(CompanionRecord r, PlayerController pl)
        {
            if (r == null || pl == null || pl.IsDead || pl.InVehicle || pl.Mounted || pl.Crouched || !CombatDirector.InCombat || !Partner(r) || Spent || RiteOn) return false;
            if (_body == null || _body.Hidden || _riding || _formOn || _revealT >= 0f || AssistBusy || _bracing || _body.Leaping || _body.ActionPlaying) return false;
            return r.State == (int)CompanionState.Following || r.State == (int)CompanionState.Waiting;
        }

        /// <summary>
        /// Whom it goes for: an enemy whose mark it may take, then whoever is close to Malik but not already in his hands, then the
        /// one Malik fights.
        /// </summary>
        private CharacterBase OwnTarget(CompanionRecord r, PlayerController pl)
        {
            List<CharacterBase> foes = LootCombat.FoesAround(pl.ChestPosition, PetBattleRules.FightReach, pl.gameObject);
            CharacterBase his = EngagedTargetH8S(pl), best = null;
            float least = float.MaxValue;
            Vector3 me = _body.transform.position;
            for (int i = 0; i < foes.Count; i++)
            {
                CharacterBase c = foes[i];
                if (!IsHostileTarget(c) || c.NeverHarmed || c.InVehicle || !WorldBounds.SameLayer(me, c.transform.position)) continue;
                float score = (c.transform.position - me).magnitude + 0.5f * (c.transform.position - pl.transform.position).magnitude;
                if (MayTake(r, c)) score -= 14f;
                else if (c == his) score += foes.Count > 1 ? 4f : 0f;
                if (IsHeld(c)) score += 12f;
                if (score >= least || !LineClear(_body.HeadPosition, c.ChestPosition)) continue;
                least = score;
                best = c;
            }
            return best;
        }

        private void StartOwn(CompanionRecord r, PlayerController pl, CharacterBase target)
        {
            int level = PetBattleRules.PetLevel(PetXp(r));
            _ownAt = Time.time + PetBattleRules.Pause(level, LootCombat.FoesAround(pl.ChestPosition, 12f, pl.gameObject).Count) * UnityEngine.Random.Range(0.85f, 1.15f);
            bool afar = PetBattleRules.FromAfar(_ownCount++, r.Health01) || r.State == (int)CompanionState.Waiting;
            BeginAssist(r, AssistKind.Own);
            _stage = 1;
            _target = target;
            _bossTarget = null;
            _leapAimAt = target.ChestPosition;
            _body.SetGoal(_body.transform.position, 0.5f, _body.Flying);
            _body.SetLook(_leapAimAt);
            _body.Glow(0.9f);
            if (!afar && (target.transform.position - _body.transform.position).magnitude <= PetHeartRules.LeapReach && LeapAt(OnOwnBite, r.Archetype, 1.06f)) return;
            _body.PlayAction(r.Archetype == BondIds.StormSkimmer ? CreatureAction.Spit : CreatureAction.Breath, 0.6f, 0.35f, 0.55f, OnOwnLance);
        }

        /// <summary>Breaks off what the pet does on its own, so that an order can begin at once.</summary>
        private void StopOwn()
        {
            EndAssist();
            if (_body == null) return;
            if (_body.Leaping) _body.StopLeap();
            _body.ClearAction();
        }

        private void OnOwnBite()
        {
            if (_ak != AssistKind.Own || _body == null) return;
            CompanionRecord r = Find(_assistUid);
            if (r == null || !TargetLive() || !LineClear(_body.HeadPosition, TargetPoint)) return;
            CharacterBase c = _target;
            Vector3 at = c.ChestPosition, feet = c.transform.position;
            ShowOwn(r, feet, at);
            float dmg = OwnWorth(r);
            if (PetBlow(r, c, dmg, 1.5f, _body.MouthPosition, 14f, true, BattleSource.Pet)) SmallEffect(r, c, dmg);
            Wide(r, c, at, PetStageRules.Wide(StageOf(r)), dmg * 0.6f);
            PetXpAdd(r, PetBattleRules.XpOwnHit);
        }

        private void OnOwnLance()
        {
            if (_ak != AssistKind.Own || _body == null) return;
            CompanionRecord r = Find(_assistUid);
            if (r == null || !TargetLive()) return;
            FarShot(r, _body.MouthPosition, _target, OwnWorth(r) * 0.9f, true);
            BattleSounds.Play(BattleSounds.Clip.Bolt, HeartOf(r), _body.MouthPosition, 0.5f, 1.2f);
            PetXpAdd(r, PetBattleRules.XpOwnHit);
        }

        /// <summary>What one hit of this pet is worth now: its kind, its rank and tuning, its level and the level of its heart.</summary>
        private float OwnWorth(CompanionRecord r)
        {
            return PetStageRules.Power(StageOf(r)) * PetBattleRules.OwnDamage(r.Archetype) * BondRules.RankPower(PetStageRules.RankOf(StageOf(r), r.Rank)) * BondRules.TuningPower(r.Tuning)
                * PetBattleRules.PetPower(PetBattleRules.PetLevel(PetXp(r))) * PetBattleRules.HeartPower(HeartLevelOf(HeartOf(r)));
        }

        /// <summary>The small part of the heart in an ordinary bite: fire burns on, frost slows. The rest belongs to the tag move.</summary>
        private void SmallEffect(CompanionRecord r, CharacterBase c, float dmg)
        {
            WarFamily f = HeartOf(r);
            if (f == WarFamily.Ember || f == WarFamily.Glass) HeartEffect(f, r, c, dmg, c.ChestPosition);
        }

        // ------------------------------------------------------------------ the third hand

        /// <summary>A mark of Malik was noted (OnPlayerMarked): from now on the pet waits a moment before it touches it.</summary>
        private void NoteHeroMark(CharacterBase c)
        {
            for (int i = _heroMarks.Count - 1; i >= 0; i--)
            {
                if (_heroMarks[i].Who == c) return;
                if (_heroMarks[i].Who == null || Time.time - _heroMarks[i].At > 12f) _heroMarks.RemoveAt(i);
            }
            _heroMarks.Add(new MarkedFoe { Who = c, At = Time.time });
        }

        private float MarkAge(CharacterBase c)
        {
            for (int i = 0; i < _heroMarks.Count; i++) if (_heroMarks[i].Who == c) return Time.time - _heroMarks[i].At;
            return 99f;
        }

        /// <summary>True when the next hit of the pet may set off what this enemy carries.</summary>
        private bool MayTake(CompanionRecord r, CharacterBase c)
        {
            ResonanceState s = ResonanceSystem.StateOf(c);
            if (s == ResonanceState.None || c.IsDead) return false;
            return PetBattleRules.TakesMark(s == PetHeartRules.MarkOf(HeartOf(r)), MarkAge(c), GauntletMarks.Spent(c), Time.time - _petTookAt);
        }

        /// <summary>
        /// One hit of the pet's side in the family of its heart: damage, then the mark it finds goes off or its own mark fills.
        /// False when the enemy could not be hurt.
        /// </summary>
        private bool PetBlow(CompanionRecord r, CharacterBase c, float damage, float points, Vector3 from, float poise, bool takes, BattleSource source)
        {
            PlayerController pl = Game.Player;
            if (r == null || pl == null) return false;
            WarFamily f = HeartOf(r);
            if (!LinkFusion.Hit(c, from, damage, pl.gameObject, poise, f)) return false;
            CombatDirector.MarkCombat();
            if (c.IsDead)
            {
                ShowSign(SignFinish, r);
                return true;
            }
            if (takes && MayTake(r, c) && ResonanceSystem.SetOff(c, f, damage * 1.5f, pl.gameObject, source))
            {
                _petTookAt = Time.time;
                PetXpAdd(r, PetBattleRules.XpSetOff);
                ShowSign(SignSetOff, r);
                if (_heartLook != null) _heartLook.Flare(1f);
                return true;
            }
            GauntletMarks.PetMark(c, f, points);
            return true;
        }

        // ------------------------------------------------------------------ lances

        /// <summary>Sends a crystal lance at an enemy. It follows him and hurts only him.</summary>
        private void Lance(Vector3 from, CharacterBase who, WarFamily f, float size, float speed, float wait, float damage, float points, bool takes, BattleSource source)
        {
            if (who == null || _shots.Count >= 24) return;
            PetShot s = _shotPool.Count > 0 ? _shotPool.Pop() : new PetShot();
            s.Body = null;
            s.Who = who;
            s.At = from;
            s.To = who.ChestPosition;
            s.Family = f;
            s.Size = size;
            s.Speed = speed;
            s.Wait = wait;
            s.Damage = damage;
            s.Points = points;
            s.Takes = takes;
            s.Drops = false;
            s.Shown = false;
            s.Pet = -1;
            s.Source = source;
            _shots.Add(s);
        }

        private void TickShots(float dt)
        {
            for (int i = _shots.Count - 1; i >= 0; i--)
            {
                PetShot s = _shots[i];
                if (s.Wait > 0f)
                {
                    s.Wait -= dt;
                    if (s.Wait > 0f) continue;
                }
                if (s.Pet >= 0)
                {
                    if (!s.Shown) PetFx.Far(s.Pet, s.Family, s.Stage, s.At, s.To, Mathf.Max(0.08f, (s.To - s.At).magnitude / s.Speed), s.Reach);
                    s.Shown = true;
                }
                else if (s.Body == null)
                {
                    s.Body = BattleFx.Bolt(s.Family, s.Size);
                    if (s.Body != null) s.Body.transform.position = s.At;
                }
                bool live = s.Who != null && !s.Who.IsDead;
                if (live) s.To = s.Who.ChestPosition;
                Vector3 way = s.To - s.At;
                float step = s.Speed * dt;
                if (way.magnitude > step + 0.35f)
                {
                    s.At += way.normalized * step;
                    if (s.Body != null) s.Body.transform.SetPositionAndRotation(s.At, Quaternion.LookRotation(way));
                    continue;
                }
                if (s.Pet >= 0) PetFx.FarLand(s.Pet, s.Family, s.Stage, s.To, way.sqrMagnitude > 1e-4f ? way.normalized : Vector3.forward, s.Reach);
                else BattleFx.Impact(s.To, -way, s.Family, 0.7f * s.Size + 0.2f);
                if (live) LanceLands(s, way);
                DropShot(i);
            }
        }

        private void LanceLands(PetShot s, Vector3 way)
        {
            CompanionRecord r = Active;
            CharacterBase c = s.Who;
            if (r == null || !PetBlow(r, c, s.Damage, s.Points, s.At, 16f, s.Takes, s.Source)) return;
            BattleSounds.Play(BattleSounds.Clip.Catch, s.Family, s.To, 0.35f, UnityEngine.Random.Range(1.25f, 1.45f));
            if (s.Drops) DropHeld(c, r);
            else LiftHeld(c, 0.35f);
            if (s.Pet >= 0) Wide(r, c, s.To, PetStageRules.Wide(s.Stage), s.Damage * 0.6f);
        }

        private void DropShot(int i)
        {
            PetShot s = _shots[i];
            _shots.RemoveAt(i);
            if (s.Body != null) BattleFx.Return(s.Body);
            s.Body = null;
            s.Who = null;
            _shotPool.Push(s);
        }

        // ------------------------------------------------------------------ whom enemies go for

        private void TickStandIn(CompanionRecord r)
        {
            bool out_ = r != null && _body != null && !_body.Hidden && !_riding && !_formOn && !RiteOn && PetStageRules.CanBeHurt(StageOf(r))
                && r.State != (int)CompanionState.Downed && Game.State == GameState.Playing;
            if (out_ && _standIn == null) _standIn = PetStandIn.Make(_body);
            else if (!out_ && _standIn != null)
            {
                Destroy(_standIn.gameObject);
                _standIn = null;
            }
            if (_standIn != null && _standIn.transform.parent != _body.transform)
            {
                Destroy(_standIn.gameObject);
                _standIn = null;
            }
        }

        /// <summary>An enemy hit the pet (PetStandIn). Its shell takes most of it, more while it taunts on purpose.</summary>
        internal void HurtByFoe(DamageInfo info)
        {
            CompanionRecord r = Active;
            if (r == null || _body == null || info.Amount <= 0f || GuardedForBoth(r, info)) return;
            bool taunts = Time.time < _tauntUntil;
            HurtActive(info.Amount * (taunts ? PetBattleRules.TauntTakes : PetBattleRules.HuntedTakes), info.Direction);
            if (info.HasFamily) BattleFx.Impact(_body.ChestPosition, -info.Direction, info.Family, 0.6f);
        }

        /// <summary>A new game, a loaded one or a menu: nothing of a fight is left.</summary>
        private void ClearFight()
        {
            for (int i = _shots.Count - 1; i >= 0; i--) DropShot(i);
            ClearLine();
            _heroMarks.Clear();
            _ownAt = 0f;
            _petTookAt = -99f;
            _ownCount = 0;
            ClearHeld();
            ClearForm();
            ClearGrowth();
            _tauntUntil = 0f;
            _taunted.Clear();
            _pullLeft = 0f;
            _stepReadyAt = 0f;
            if (_standIn != null) Destroy(_standIn.gameObject);
            _standIn = null;
        }
    }
}
