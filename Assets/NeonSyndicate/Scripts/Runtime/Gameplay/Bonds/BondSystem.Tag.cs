using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The tag moves: one press of the pet button in the middle of a combo. Glint throws a light enemy into the air and holds
    /// him there with lances, a strong one it pins. Hob slams down in front, taunts everybody near and shares its armour. Skein
    /// runs lightning through the marked enemies and pulls Malik to his target. The jackal runs from enemy to enemy, the wyvern
    /// gathers, lifts and drops them.
    /// </summary>
    public sealed partial class BondSystem
    {
        /// <summary>A light enemy in the air.</summary>
        private struct HeldFoe
        {
            public CharacterBase Who;
            public float Until, Height;
        }

        private readonly List<HeldFoe> _held = new List<HeldFoe>(8);
        private readonly List<CharacterBase> _taunted = new List<CharacterBase>(8);
        private readonly List<CharacterBase> _tagList = new List<CharacterBase>(8);
        private float _tauntUntil, _pullLeft, _packAt;
        private Vector3 _pullTo, _tagFrom;
        private int _packLeft;

        /// <summary>The pet button in a fight. True when the pet did its tag move.</summary>
        private bool TryTag()
        {
            CompanionRecord r = Active;
            PlayerController pl = Game.Player;
            if (r == null || pl == null || _body == null || (_body.Hidden && !_folded) || _formOn || Spent || !Partner(r)) return false;
            if (pl.InVehicle || pl.IsRagdolled || pl.HeldPerson != null || pl.HeldVehicle != null) return false;
            if (r.State == (int)CompanionState.Downed || r.State == (int)CompanionState.Fused || r.State == (int)CompanionState.Resting || CombatCooldownLeft(r.Uid) > 0f) return false;
            // The team chain has its own moment and goes first.
            if (_synergyRunning04N || ResonanceSystem.Chains04N.Available(Time.time) || _bracing) return false;
            if (AssistBusy && _ak != AssistKind.Own) return false;
            CharacterBase target = TogetherTarget(pl);
            if (target == null || !IsHostileTarget(target)) return false;
            if (_folded && !UnfoldNow(r, pl)) return FoldedTag(r, pl, target);
            if ((_body.transform.position - pl.transform.position).magnitude > PetHeartRules.LinkRange) return false;
            if (AssistBusy) EndAssist();
            if (_body.Leaping) _body.StopLeap();
            _body.ClearAction();
            NoteCommandH8S(false);
            BracketTargetH8S(target, false);
            ShiftFirst(r, pl);
            StartTag(r, pl, target);
            return true;
        }

        private void StartTag(CompanionRecord r, PlayerController pl, CharacterBase target)
        {
            int level = PetBattleRules.PetLevel(PetXp(r));
            WarFamily f = HeartOf(r);
            if (r.Archetype == BondIds.AshWarden)
            {
                // Hob's own leap and shell do the first half (OnBraceSlam), the taunt and the armour follow where it lands.
                StartCombat(r, target, null, Vector3.zero);
                SetCooldown(r.Uid, true, TagWait(r, level));
                TagDone(r, target);
                return;
            }
            BeginAssist(r, AssistKind.Tag);
            _stage = 1;
            _target = target;
            _bossTarget = null;
            _leapAimAt = target.ChestPosition;
            _tagFrom = _body.ChestPosition;
            _packLeft = r.Archetype == BondIds.NeonJackal ? PetBattleRules.PackBites(level) : 0;
            _packAt = 0f;
            _tagList.Clear();
            SetCooldown(r.Uid, true, TagWait(r, level));
            _body.SetGoal(_body.transform.position, 0.5f, _body.Flying);
            _body.SetLook(_leapAimAt);
            _body.Glow(1.8f);
            bool chain = r.Archetype == BondIds.StormSkimmer;
            if (chain || !LeapAt(OnTagHit, r.Archetype, 1.1f))
                _body.PlayAction(chain ? CreatureAction.Spit : CreatureAction.Breath, 0.5f, 0.22f, 0.45f, OnTagHit);
            if (r.Archetype == BondIds.NeonJackal)
                PetPack.Begin(_body.Rig != null ? _body.Rig.Renderer : null, _body.transform, f, StageOf(r), PetStageRules.BodyHeight(r.Archetype, StageOf(r)), target.transform.position);
            BattleSounds.Play(BattleSounds.Clip.WardUp, f, _body.ChestPosition, 0.6f, 1.25f);
            TagDone(r, target);
        }

        /// <summary>The showpiece of the tag move, large and in the crystal of its heart.</summary>
        private void ShowTag(CompanionRecord r, Vector3 at, float seconds)
        {
            Vector3 dir = MathUtil.Flat(at - _body.transform.position);
            PetFx.Tag(PetBattleRules.Index(r.Archetype), HeartOf(r), StageOf(r), _body.transform.position, at, dir.sqrMagnitude > 0.01f ? dir.normalized : _body.transform.forward, ReachOf(r), seconds);
            if (Game.Cam != null) Game.Cam.Shake(0.12f + 0.05f * StageOf(r));
        }

        private void TagDone(CompanionRecord r, CharacterBase target)
        {
            FillLink(PetHeartRules.AssistFill * 0.5f);
            // One line of its light from the pet to whom it goes for (Skein's chain is that line already).
            if (_body != null && target != null && r.Archetype != BondIds.StormSkimmer) BattleFx.Cable(HeartOf(r), _body.ChestPosition, target.ChestPosition, 0.3f);
            ShowTagName(r);
            MoveBook.Used("pet.assist");
            BattleHooks.RaisePetTagged(target);
        }

        private void TickTag()
        {
            // The jackal's next leap starts a frame after the bite, never inside it.
            if (_packAt > 0f && Time.time >= _packAt)
            {
                _packAt = 0f;
                CompanionRecord r = Find(_assistUid);
                CharacterBase next = NextPrey();
                if (r != null && next != null)
                {
                    _body.StopLeap();
                    _body.ClearAction();
                    _target = next;
                    _at = 0f;
                    if (LeapAt(OnTagHit, r.Archetype, 1.2f))
                    {
                        PetPack.Next(_body.transform.position, next.transform.position);
                        return;
                    }
                }
                _packLeft = 0;
            }
            if ((!_body.ActionPlaying && !_body.Leaping && _packAt <= 0f && _at > 0.25f) || _at > 5f) EndAssist();
        }

        private void OnTagHit()
        {
            if (_ak != AssistKind.Tag || _body == null) return;
            CompanionRecord r = Find(_assistUid);
            PlayerController pl = Game.Player;
            if (r == null || pl == null) return;
            switch (r.Archetype)
            {
                case BondIds.StormSkimmer: StormChain(r, pl); break;
                case BondIds.NeonJackal: PackBite(r); break;
                case BondIds.VioletWyvern: TalonLift(r, pl); break;
                default: LanceDance(r, pl); break;
            }
        }

        // ------------------------------------------------------------------ Glint

        private void LanceDance(CompanionRecord r, PlayerController pl)
        {
            if (!TargetLive()) return;
            WarFamily f = HeartOf(r);
            CharacterBase c = _target;
            int level = PetBattleRules.PetLevel(PetXp(r)), n = PetBattleRules.Lances(level);
            float dmg = OwnWorth(r);
            Vector3 at = c.ChestPosition;
            ShowTag(r, at, 0.5f + 0.26f * n);
            PetBlow(r, c, dmg, 2f, _body.MouthPosition, 24f, true, BattleSource.Pet);
            HeartEffect(f, r, c, dmg * 0.5f, at);
            Wide(r, c, at, PetStageRules.Wide(StageOf(r)), dmg * 0.6f);
            PetXpAdd(r, PetBattleRules.XpTagHit);
            bool light = !c.IsDead && Light(c) && c is NpcController;
            if (light) Hold(c, pl, PetBattleRules.HoldSeconds + 0.12f * n);
            else if (!c.IsDead) Pin(c, 0.9f);
            // The lances come down in a ring around him, one after the other. The last one of a held enemy drives him into the ground.
            for (int i = 0; i < n; i++)
            {
                float a = i * 360f / n + 40f;
                Vector3 from = c.ChestPosition + Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0f, 3.4f) + Vector3.up * (light ? 3.6f : 4.2f);
                Lance(from, c, f, 1.15f, 21f, 0.34f + 0.26f * i, dmg * 0.55f, 1f, i == n - 1, BattleSource.Pet);
                if (_shots.Count > 0 && i == n - 1) _shots[_shots.Count - 1].Drops = light;
            }
        }

        /// <summary>A strong enemy is nailed to his place for a moment. Bosses only lose balance.</summary>
        private static void Pin(CharacterBase c, float seconds)
        {
            Creature cr = c as Creature;
            NpcController n = c as NpcController;
            bool boss = ResonanceSystem.IsBossLike(c);
            if (cr != null)
            {
                if (boss) cr.DrainPoise(cr.MaxPoise * 0.25f);
                else cr.Stagger(seconds);
            }
            else if (n != null)
            {
                if (boss) n.Poise -= n.MaxPoise * 0.25f;
                else n.Open(n.Elite || n.IsChampion ? seconds * 0.8f : seconds, true);
            }
        }

        // ------------------------------------------------------------------ enemies in the air

        private void Hold(CharacterBase c, PlayerController pl, float seconds)
        {
            Vector3 ground = PedManager.Ground(c.transform.position + Vector3.up * 0.5f);
            c.Knockdown(Vector3.up * 6.8f + MathUtil.Flat(c.transform.position - pl.transform.position).normalized * 0.6f, c.ChestPosition, seconds + 0.8f);
            if (!c.IsRagdolled) return;
            for (int i = _held.Count - 1; i >= 0; i--) if (_held[i].Who == c) _held.RemoveAt(i);
            _held.Add(new HeldFoe { Who = c, Until = Time.time + seconds, Height = ground.y + PetBattleRules.HoldHeight });
        }

        private bool IsHeld(CharacterBase c)
        {
            for (int i = 0; i < _held.Count; i++) if (_held[i].Who == c) return true;
            return false;
        }

        private void LiftHeld(CharacterBase c, float up)
        {
            for (int i = 0; i < _held.Count; i++)
                if (_held[i].Who == c)
                {
                    HeldFoe h = _held[i];
                    h.Height += up;
                    _held[i] = h;
                }
        }

        /// <summary>He floats: his body is drawn to a point above the ground, a little slower each moment.</summary>
        private void TickHeld(float dt)
        {
            for (int i = _held.Count - 1; i >= 0; i--)
            {
                HeldFoe h = _held[i];
                Rigidbody hips = h.Who != null && h.Who.IsRagdolled ? h.Who.Ragdoll.HipsBody : null;
                if (hips == null || hips.isKinematic || h.Who.IsDead || Time.time > h.Until)
                {
                    _held.RemoveAt(i);
                    continue;
                }
                float want = Mathf.Clamp((h.Height - hips.position.y) * 5f, -3f, 6f);
                Vector3 v = hips.linearVelocity;
                hips.linearVelocity = new Vector3(Mathf.MoveTowards(v.x, 0f, dt * 9f), Mathf.MoveTowards(v.y, want, dt * 45f), Mathf.MoveTowards(v.z, 0f, dt * 9f));
            }
        }

        /// <summary>The last lance drives a held enemy into the ground.</summary>
        private void DropHeld(CharacterBase c, CompanionRecord r)
        {
            bool was = false;
            for (int i = _held.Count - 1; i >= 0; i--) if (_held[i].Who == c) { _held.RemoveAt(i); was = true; }
            if (!was || c.IsDead || !c.IsRagdolled || c.Ragdoll.HipsBody == null) return;
            c.Ragdoll.HipsBody.linearVelocity = Vector3.down * 13f;
            WarFamily f = HeartOf(r);
            Vector3 feet = PedManager.Ground(c.ChestPosition);
            if (r.Archetype == BondIds.VioletWyvern) PetFx.TagLink(4, f, feet + Vector3.up * 2.2f, feet, ReachOf(r), 0.6f);
            else LookPower.Burst(feet, feet + Vector3.up * 0.8f, PetHeartRules.MarkOf(f), ReducedEffectsH8S ? 0.6f : 0.95f);
            PetSounds.Play(PetSounds.Clip.Slam, feet, 0.8f, 1.1f);
            if (Game.Cam != null) Game.Cam.Shake(0.2f);
        }

        private void ClearHeld()
        {
            _held.Clear();
            _packLeft = 0;
            _packAt = 0f;
            _tagList.Clear();
        }

        // ------------------------------------------------------------------ Hob

        /// <summary>Hob landed in front of Malik: everybody near goes for it, and Malik wears a part of its armour.</summary>
        private void Taunt(CompanionRecord r, PlayerController pl, Vector3 at)
        {
            int level = PetBattleRules.PetLevel(PetXp(r));
            float armor = PetBattleRules.SharedArmor(r.Rank, level);
            pl.Health.AddArmor(armor);
            WarFamily f = HeartOf(r);
            // Rings on the ground belong to the enemy's signs: Hob throws up crystal instead.
            ShowTag(r, at, PetBattleRules.TauntSeconds);
            Wide(r, null, at + Vector3.up, PetStageRules.Wide(StageOf(r)) * 1.6f, OwnWorth(r) * 0.8f);
            BattleSounds.Play(BattleSounds.Clip.WardUp, f, at, 0.9f, 0.8f);
            Streak(at + Vector3.up * 0.6f, pl.ChestPosition, PetHeartRules.Crystal(f));
            if (Game.Hud != null) Game.Hud.CombatText("+" + Mathf.RoundToInt(armor) + " kiln armour", PetHeartRules.Ink(f));
            PetXpAdd(r, PetBattleRules.XpTagHit);
            _taunted.Clear();
            _tauntUntil = Time.time + PetBattleRules.TauntSeconds;
            List<CharacterBase> foes = LootCombat.FoesAround(at, 11f, pl.gameObject);
            for (int i = 0; i < foes.Count && _taunted.Count < 6; i++)
                if (IsHostileTarget(foes[i]) && !ResonanceSystem.IsBossLike(foes[i])) _taunted.Add(foes[i]);
        }

        /// <summary>Taunted enemies keep going for the pet, whatever their own plans say.</summary>
        private void TickTaunt()
        {
            if (_taunted.Count == 0) return;
            bool over = Time.time >= _tauntUntil || _standIn == null;
            for (int i = _taunted.Count - 1; i >= 0; i--)
            {
                Creature cr = _taunted[i] as Creature;
                NpcController n = _taunted[i] as NpcController;
                if (_taunted[i] == null || _taunted[i].IsDead)
                {
                    _taunted.RemoveAt(i);
                    continue;
                }
                if (over)
                {
                    if (cr != null && cr.Target == _standIn) cr.Target = Game.Player;
                    if (n != null && (n.Target == _standIn || n.Target == null)) n.Target = Game.Player;
                    continue;
                }
                if (cr != null && cr.Target != _standIn) cr.Provoke(_standIn);
                // People of the city's own scenes may only fight whom their scene allows.
                if (n != null && n.CityActor04F == null) n.Target = _standIn;
            }
            if (over) _taunted.Clear();
        }

        // ------------------------------------------------------------------ Skein

        /// <summary>Lightning from the target through the marked enemies first, then the near ones; then Malik is pulled to his target.</summary>
        private void StormChain(CompanionRecord r, PlayerController pl)
        {
            if (!TargetLive()) return;
            WarFamily f = HeartOf(r);
            int most = 3 + PetBattleRules.PetLevel(PetXp(r)) / 2 + Mathf.Max(0, StageOf(r) - PetStageRules.Junior);
            ShowTag(r, _target.ChestPosition, 0.8f);
            float dmg = OwnWorth(r) * 1.3f;
            CharacterBase main = _target, now = main;
            Vector3 from = _body.MouthPosition;
            _tagList.Clear();
            for (int hop = 0; hop <= most && now != null; hop++)
            {
                Vector3 to = now.ChestPosition;
                PetFx.TagLink(2, f, from, to, ReachOf(r), 0.8f);
                _tagList.Add(now);
                PetBlow(r, now, dmg * Mathf.Pow(0.88f, hop), 2f, from, 22f, true, BattleSource.Pet);
                if (hop == 0) HeartEffect(f == WarFamily.Storm ? WarFamily.Glass : f, r, now, dmg * 0.4f, to);
                from = to;
                now = NextInChain(from, pl);
            }
            _tagList.Clear();
            BattleSounds.Play(BattleSounds.Clip.Beam, f, main.ChestPosition, 0.8f, 1.3f);
            PetXpAdd(r, PetBattleRules.XpTagHit);
            if (!pl.Mounted) PullTo(pl, main);
        }

        private CharacterBase NextInChain(Vector3 from, PlayerController pl)
        {
            List<CharacterBase> foes = LootCombat.FoesAround(from, PetBattleRules.ChainReach, pl.gameObject);
            CharacterBase best = null;
            float least = float.MaxValue;
            for (int i = 0; i < foes.Count; i++)
            {
                CharacterBase c = foes[i];
                if (_tagList.Contains(c) || !IsHostileTarget(c) || c.NeverHarmed) continue;
                WarFamily fam;
                bool marked = ResonanceSystem.StateOf(c) != ResonanceState.None || GauntletMarks.Filled(c, out fam) > 0f;
                float score = (c.ChestPosition - from).magnitude - (marked ? 20f : 0f);
                if (score >= least || !LineClear(from, c.ChestPosition)) continue;
                least = score;
                best = c;
            }
            return best;
        }

        /// <summary>Malik is drawn along the lightning to a step before his target. Never through a wall or over an edge.</summary>
        private void PullTo(PlayerController pl, CharacterBase target)
        {
            if (target == null || pl.IsRagdolled || pl.InVehicle) return;
            Vector3 to = MathUtil.Flat(target.transform.position - pl.transform.position);
            float stop = PetBattleRules.PullStop + Mathf.Max(0f, target.BodyRadius), go = to.magnitude - stop;
            if (go < 0.9f || to.magnitude > PetBattleRules.PullReach || Mathf.Abs(target.transform.position.y - pl.transform.position.y) > 2.2f) return;
            Vector3 way = to.normalized, end = pl.transform.position + way * go;
            if (Physics.SphereCast(pl.transform.position + Vector3.up * 1f, 0.35f, way, out RaycastHit _, go, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return;
            if (!Physics.Raycast(end + Vector3.up * 1.4f, Vector3.down, 3.4f, Layers.GroundMask, QueryTriggerInteraction.Ignore)) return;
            _pullTo = end;
            _pullLeft = 0.2f;
            LookArmFx.Strike(pl.ChestPosition, target.ChestPosition, 0.16f, 0.26f);
        }

        private void TickPull(PlayerController pl, float dt)
        {
            if (_pullLeft <= 0f) return;
            if (pl == null || pl.IsDead || pl.InVehicle || pl.IsRagdolled)
            {
                _pullLeft = 0f;
                return;
            }
            Vector3 rest = MathUtil.Flat(_pullTo - pl.transform.position);
            float share = Mathf.Clamp01(dt / Mathf.Max(dt, _pullLeft));
            Vector3 step = rest * share;
            if (pl.IsGroundedPublic) step.y -= 0.04f;
            pl.Controller.Move(step);
            _pullLeft -= dt;
        }

        // ------------------------------------------------------------------ the tamed ones

        private void PackBite(CompanionRecord r)
        {
            _packLeft--;
            if (TargetLive())
            {
                WarFamily f = HeartOf(r);
                CharacterBase c = _target;
                float dmg = OwnWorth(r) * 1.1f;
                Vector3 at = c.ChestPosition;
                if (_tagList.Count == 0)
                {
                    Vector3 dir = MathUtil.Flat(at - _tagFrom);
                    PetFx.Tag(3, f, StageOf(r), _tagFrom, at, dir.sqrMagnitude > 0.01f ? dir.normalized : _body.transform.forward, ReachOf(r), 1.1f);
                }
                PetFx.TagLink(3, f, _tagFrom, at, ReachOf(r), 0.7f);
                PetBlow(r, c, dmg, 2f, _body.MouthPosition, 20f, true, BattleSource.Pet);
                Wide(r, c, at, PetStageRules.Wide(StageOf(r)), dmg * 0.6f);
                _tagFrom = at;
                HeartEffect(f == WarFamily.Storm ? WarFamily.Glass : f, r, c, dmg * 0.4f, c.ChestPosition);
                if (!c.IsDead) Pin(c, 0.45f);
                _tagList.Add(c);
                PetXpAdd(r, PetBattleRules.XpTagHit);
            }
            if (_packLeft > 0) _packAt = Time.time + 0.05f;
        }

        /// <summary>The nearest enemy the jackal has not bitten in this run, else the last one again.</summary>
        private CharacterBase NextPrey()
        {
            PlayerController pl = Game.Player;
            if (pl == null) return null;
            CharacterBase next = LootCombat.NearestFoe(_body.ChestPosition, PetHeartRules.LeapReach * 0.8f, pl.gameObject, _target, _tagList);
            if (next != null && IsHostileTarget(next) && LineClear(_body.HeadPosition, next.ChestPosition)) return next;
            return TargetLive() ? _target : null;
        }

        /// <summary>The wyvern drags the light enemies around together, lifts them and lets them fall.</summary>
        private void TalonLift(CompanionRecord r, PlayerController pl)
        {
            if (!TargetLive()) return;
            WarFamily f = HeartOf(r);
            CharacterBase main = _target;
            float dmg = OwnWorth(r) * 1.4f;
            ShowTag(r, main.ChestPosition, 1.5f);
            GatherLight(r, main, main.ChestPosition, pl);
            _tagList.Clear();
            _tagList.AddRange(LootCombat.FoesAround(main.ChestPosition, 5.5f, pl.gameObject));
            int up = 0;
            for (int i = 0; i < _tagList.Count && up < 5; i++)
            {
                CharacterBase c = _tagList[i];
                if (!IsHostileTarget(c) || c.NeverHarmed) continue;
                up++;
                PetBlow(r, c, c == main ? dmg : dmg * 0.6f, 2f, _body.ChestPosition, 24f, c == main, BattleSource.Pet);
                if (c.IsDead) continue;
                if (Light(c) && c is NpcController)
                {
                    Hold(c, pl, 1.1f);
                    Lance(c.ChestPosition + Vector3.up * 5f, c, f, 1f, 24f, 0.95f, dmg * 0.5f, 1f, false, BattleSource.Pet);
                    if (_shots.Count > 0) _shots[_shots.Count - 1].Drops = true;
                }
                else Pin(c, 0.7f);
            }
            _tagList.Clear();
            PetXpAdd(r, PetBattleRules.XpTagHit);
        }
    }
}
