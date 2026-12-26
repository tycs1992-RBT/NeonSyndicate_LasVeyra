using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The pet's attack on the assist button: it leaps at the enemy, bites or claws him in the colours of its heart, leaves
    /// that heart's mark and leaps back. Ember burns, Storm jumps to a second enemy, Void drags the enemy a step closer,
    /// Glass slows him. The warden leaps in front of the player and slams the ground before it braces. When the way is
    /// blocked or the enemy is far, the old ranged strike runs with the same heart. Bosses are only hurt and marked.
    /// </summary>
    public sealed partial class BondSystem
    {
        /// <summary>An enemy on his way a step closer.</summary>
        private struct Drag
        {
            /// <summary>The enemy.</summary>
            public CharacterBase Who;
            /// <summary>Metres a second toward the player.</summary>
            public Vector3 Velocity;
            /// <summary>Seconds left.</summary>
            public float Left;
        }

        /// <summary>A person in frost: his own speeds, to give back later.</summary>
        private struct Frosted
        {
            /// <summary>The person.</summary>
            public NpcController Who;
            /// <summary>When it ends, the slow speeds that were set, and his own speeds from before.</summary>
            public float Until, Walk, Run, WalkWas, RunWas;
        }

        private const float DragSeconds = 0.24f;

        private readonly List<Drag> _drags = new List<Drag>();
        private readonly List<Frosted> _frosted = new List<Frosted>();
        private readonly List<CharacterBase> _heartFoes = new List<CharacterBase>();
        private readonly List<CharacterBase> _heartSkip = new List<CharacterBase>();
        private Vector3 _leapAimAt;
        private bool _slammed;
        private Func<Vector3> _leapAimFn, _braceAimFn;

        // ------------------------------------------------------------------ the leap

        /// <summary>Where the leap goes: the enemy's chest, or where it was last when he is gone.</summary>
        private Vector3 LeapAimPoint()
        {
            if (_target != null) _leapAimAt = _target.ChestPosition;
            return _leapAimAt;
        }

        /// <summary>Metres before the enemy's middle the pet stops: his body plus its own.</summary>
        private float LeapStop(CharacterBase target)
        {
            Creature cr = target as Creature;
            float body = cr != null ? cr.Radius : 0.35f;
            return body + _body.Profile.BodyRadius + 0.15f + PetStageRules.Snout(_body.BuiltStage);
        }

        /// <summary>The drakeling bites, the skimmer claws, the warden comes down with its weight.</summary>
        private static CreatureAction BiteOf(string archetype)
        {
            return archetype == BondIds.StormSkimmer || archetype == BondIds.VioletWyvern ? CreatureAction.Claw : (archetype == BondIds.AshWarden ? CreatureAction.Slam : CreatureAction.Bite);
        }

        /// <summary>Leaps at the assist's target. False when it is too far, not a character or the way is blocked.</summary>
        private bool StartLeapStrike(CompanionRecord r)
        {
            if (_target == null || (_target.transform.position - _body.transform.position).magnitude > PetHeartRules.LeapReach) return false;
            return LeapAt(_ak == AssistKind.Lance ? (Action)OnLanceStrike : OnSnareStrike, r.Archetype, 1f);
        }

        private bool LeapAt(Action onHit, string archetype, float pitch)
        {
            EndShowLeap();
            if (_leapAimFn == null) _leapAimFn = LeapAimPoint;
            LeapAimPoint();
            Vector3 from = _body.transform.position;
            if (!_body.StartLeap(_leapAimFn, LeapStop(_target), BiteOf(archetype), onHit, _prevState == (int)CompanionState.Waiting ? LeapEnd.WaitPoint : LeapEnd.BesidePlayer)) return false;
            // The warden sounds heavier, the skimmer lighter.
            PetSounds.Play(PetSounds.Clip.Leap, from, 0.75f, pitch * (archetype == BondIds.AshWarden ? 0.8f : (archetype == BondIds.StormSkimmer ? 1.18f : 1f)));
            if (Game.Fx != null && _body.Profile.Locomotion != CompanionLocomotion.Hover) Game.Fx.GroundDust(from, 0.5f, 5);
            return true;
        }

        /// <summary>The warden leaps to its place in front of the player instead of trotting there.</summary>
        private void StartBraceLeap()
        {
            _slammed = false;
            EndShowLeap();
            if (_braceAimFn == null) _braceAimFn = () => _bracePoint;
            Vector3 from = _body.transform.position;
            if (!_body.StartLeap(_braceAimFn, 0f, CreatureAction.Slam, OnBraceSlam, LeapEnd.Stay)) return;
            PetSounds.Play(PetSounds.Clip.Leap, from, 0.7f, 0.78f);
            if (Game.Fx != null) Game.Fx.GroundDust(from, 0.7f, 6);
        }

        // ------------------------------------------------------------------ the hit

        /// <summary>The heart's part of a pet's hit on an enemy: the show, the mark and the effect.</summary>
        private void HeartHit(CompanionRecord r, CharacterBase target, float damage)
        {
            if (target == null) return;
            WarFamily f = HeartOf(r);
            Vector3 at = target.ChestPosition;
            StrikeShow(f, target.transform.position, at, 0.6f, true);
            FillLink(PetHeartRules.AssistFill);
            if (!target.IsDead) ResonanceSystem.Prime(target, PetHeartRules.MarkOf(f));
            HeartEffect(f, r, target, damage, at);
            WildHit(r, target, damage, at);
        }

        /// <summary>The same for the body of an Underheart boss: the show and the mark on its stand-in, nothing else.</summary>
        private void HeartHitBoss(CompanionRecord r, Vector3 at)
        {
            WarFamily f = HeartOf(r);
            StrikeShow(f, at, at, 0.6f, false);
            FillLink(PetHeartRules.AssistFill);
            UBossLockProxy04E boss = UBossLockProxy04E.Active;
            if (boss != null) ResonanceSystem.Prime(boss, PetHeartRules.MarkOf(f));
        }

        /// <summary>Sparks and crystals in the heart's colour, its sound, and the blink the pet's own body stands still.</summary>
        private void StrikeShow(WarFamily f, Vector3 feet, Vector3 at, float size, bool ground)
        {
            bool calm = ReducedEffectsH8S;
            Color c = PetHeartRules.Crystal(f);
            if (_body != null)
            {
                _body.PauseStrike(0.03f);
                _body.Glow(1.4f);
                if (_body.Leaping) PetSounds.Play(PetSounds.Clip.Bite, at, 0.8f, 1f);
            }
            if (_heartLook != null) _heartLook.Flare(1f);
            PetSounds.Play(PetSounds.StrikeOf(f), at, 0.85f, 1f);
            if (ground) LookPower.Burst(feet, at, PetHeartRules.MarkOf(f), size);
            if (Game.Fx == null) return;
            Game.Fx.CrystalBurst(at, c, calm ? 7 : 20, 0.6f);
            // The crystals that break out of the ground bring their own light.
            if (!ground || calm || !LookMats.On) Game.Fx.Flash(at, c, calm ? 1.6f : 3.4f, 6f, 0.2f);
            switch (f)
            {
                case WarFamily.Ember: Game.Fx.FirePuff(at, 0.55f); break;
                case WarFamily.Storm: Game.Fx.Sparks(at, Vector3.up * 2.4f, calm ? 6 : 14); break;
                case WarFamily.Void: Game.Fx.ShadowBurst(at, c, calm ? 6 : 14, 0.6f); break;
                default: Game.Fx.GlassBurst(at, c, calm ? 5 : 12); break;
            }
        }

        /// <summary>A trail of crystal splinters in one colour between two points (Malik's half of a strike, the warden's wave).</summary>
        private static void Streak(Vector3 from, Vector3 to, Color c)
        {
            if (Game.Fx == null) return;
            int steps = Mathf.Clamp(Mathf.RoundToInt((to - from).magnitude / 1.5f), 3, 9), bits = ReducedEffectsH8S ? 2 : 4;
            for (int i = 1; i < steps; i++) Game.Fx.CrystalBurst(Vector3.Lerp(from, to, i / (float)steps), c, bits, 0.14f);
        }

        /// <summary>What the heart does to the enemy. Bosses only burn or pass the lightning on: nothing moves or slows them.</summary>
        private void HeartEffect(WarFamily f, CompanionRecord r, CharacterBase target, float damage, Vector3 at)
        {
            PlayerController pl = Game.Player;
            if (pl == null) return;
            bool boss = ResonanceSystem.IsBossLike(target);
            switch (f)
            {
                case WarFamily.Ember:
                    if (!target.IsDead && target.Health != null) target.Health.Burning = Mathf.Max(target.Health.Burning, PetHeartRules.BurnSeconds * PetBattleRules.HeartReach(HeartLevelOf(f)));
                    break;
                case WarFamily.Storm:
                    Jump(r, target, Mathf.Max(6f, damage * PetHeartRules.JumpShare), at, pl);
                    break;
                case WarFamily.Void:
                    if (!boss && !target.IsDead) StartDrag(target, pl);
                    break;
                default:
                    if (!boss && !target.IsDead) Freeze(target);
                    break;
            }
        }

        /// <summary>The lightning runs on to the nearest other enemy in sight and marks him too.</summary>
        private void Jump(CompanionRecord r, CharacterBase first, float damage, Vector3 at, PlayerController pl)
        {
            _heartSkip.Clear();
            // These two specializations hit the nearest second enemy on their own: the heart takes the next one.
            if (r.Specialization == BondRules.SpecPrism || r.Specialization == BondRules.SpecStaticNet)
            {
                CharacterBase taken = LootCombat.NearestFoe(at, PetHeartRules.JumpRadius, pl.gameObject, first, null);
                if (taken != null) _heartSkip.Add(taken);
            }
            CharacterBase second = LootCombat.NearestFoe(at, PetHeartRules.JumpRadius, pl.gameObject, first, _heartSkip);
            if (second == null || !IsHostileTarget(second) || !LineClear(at, second.ChestPosition))
            {
                _heartSkip.Clear();
                return;
            }
            _heartSkip.Add(first);
            _heartSkip.Add(second);
            Vector3 to = second.ChestPosition;
            Arc(at, to, PetHeartRules.Crystal(WarFamily.Storm));
            if (LinkFusion.Hit(second, at, damage, pl.gameObject, 12f, WarFamily.Storm) && !second.IsDead) ResonanceSystem.Prime(second, ResonanceState.Stormlit);
            // A grown Storm heart runs on to one or two more.
            for (int hop = PetBattleRules.StormHops(HeartLevelOf(WarFamily.Storm)); hop > 1; hop--)
            {
                CharacterBase next = LootCombat.NearestFoe(to, PetHeartRules.JumpRadius, pl.gameObject, second, _heartSkip);
                if (next == null || !IsHostileTarget(next) || !LineClear(to, next.ChestPosition)) break;
                Arc(to, next.ChestPosition, PetHeartRules.Crystal(WarFamily.Storm));
                if (LinkFusion.Hit(next, to, damage, pl.gameObject, 12f, WarFamily.Storm) && !next.IsDead) ResonanceSystem.Prime(next, ResonanceState.Stormlit);
                _heartSkip.Add(next);
                to = next.ChestPosition;
            }
            _heartSkip.Clear();
        }

        /// <summary>Drags an enemy a step toward the player, never into him.</summary>
        private void StartDrag(CharacterBase c, PlayerController pl)
        {
            if (c.IsRagdolled || c.InVehicle || c.NeverHarmed) return;
            Vector3 to = MathUtil.Flat(pl.transform.position - c.transform.position);
            float metres = Mathf.Min(PetHeartRules.PullMetres * PetBattleRules.HeartReach(HeartLevelOf(WarFamily.Void)), to.magnitude - 2f);
            if (metres < 0.2f) return;
            for (int i = 0; i < _drags.Count; i++)
                if (_drags[i].Who == c) { _drags.RemoveAt(i); break; }
            _drags.Add(new Drag { Who = c, Velocity = to.normalized * (metres / DragSeconds), Left = DragSeconds });
        }

        private static float FrostSeconds { get { return PetHeartRules.SlowSeconds * PetBattleRules.HeartReach(HeartLevelOf(WarFamily.Glass)); } }

        /// <summary>Frost: the enemy walks and runs slower for a few seconds.</summary>
        private void Freeze(CharacterBase c)
        {
            Creature cr = c as Creature;
            if (cr != null)
            {
                cr.Frost(PetHeartRules.SlowFactor, FrostSeconds);
                return;
            }
            NpcController n = c as NpcController;
            if (n == null || n.NeverHarmed) return;
            for (int i = 0; i < _frosted.Count; i++)
                if (_frosted[i].Who == n)
                {
                    Frosted again = _frosted[i];
                    again.Until = Time.time + FrostSeconds;
                    _frosted[i] = again;
                    return;
                }
            Frosted f = new Frosted { Who = n, Until = Time.time + FrostSeconds, WalkWas = n.WalkSpeed, RunWas = n.RunSpeed };
            f.Walk = n.WalkSpeed = f.WalkWas * PetHeartRules.SlowFactor;
            f.Run = n.RunSpeed = f.RunWas * PetHeartRules.SlowFactor;
            _frosted.Add(f);
        }

        // ------------------------------------------------------------------ the warden

        /// <summary>The warden lands: a shock around it and a wave of its crystal that runs to the target. Once per brace.</summary>
        private void OnBraceSlam()
        {
            if (_slammed || _ak != AssistKind.Brace || _body == null) return;
            _slammed = true;
            CompanionRecord r = Find(_assistUid);
            PlayerController pl = Game.Player;
            if (r == null || pl == null) return;
            WarFamily f = HeartOf(r);
            Vector3 feet = _body.transform.position, at = _body.ChestPosition;
            StrikeShow(f, feet, at, 0.7f, true);
            PetSounds.Play(PetSounds.Clip.Slam, feet, 0.9f, 1f);
            if (Game.Fx != null) Game.Fx.GroundDust(feet, 1.2f, 14);
            if (Game.Cam != null) Game.Cam.Shake(0.12f);
            FillLink(PetHeartRules.AssistFill);
            float dmg = OwnWorth(r);
            _heartFoes.Clear();
            _heartFoes.AddRange(LootCombat.FoesAround(at, 3.4f, pl.gameObject));
            CharacterBase aimed = _target;
            bool near = aimed != null && _heartFoes.Remove(aimed);
            if (near || (aimed != null && (aimed.transform.position - feet).magnitude <= PetHeartRules.LeapReach && LineClear(at, aimed.ChestPosition)))
            {
                // The one the player pointed at always comes first.
                _heartFoes.Insert(0, aimed);
                if (!near)
                {
                    LookPower.Burst(aimed.transform.position, aimed.ChestPosition, PetHeartRules.MarkOf(f), 0.5f);
                    Streak(feet + Vector3.up * 0.15f, aimed.transform.position + Vector3.up * 0.15f, PetHeartRules.Crystal(f));
                }
            }
            int struck = 0;
            for (int i = 0; i < _heartFoes.Count && struck < 5; i++)
            {
                CharacterBase c = _heartFoes[i];
                if (!PetBlow(r, c, dmg, 3f, at, 26f, c == aimed, BattleSource.Pet)) continue;
                struck++;
                if (c.IsDead) continue;
                if (f != WarFamily.Storm || c == aimed || struck == 1) HeartEffect(f, r, c, dmg, c.ChestPosition);
            }
            _heartFoes.Clear();
            Taunt(r, pl, feet);
        }

        // ------------------------------------------------------------------ what goes on after the hit

        private void TickHeartEffects(float dt)
        {
            if (dt <= 0f) return;
            for (int i = _drags.Count - 1; i >= 0; i--)
            {
                Drag d = _drags[i];
                CharacterBase c = d.Who;
                if (c == null || c.IsDead || c.IsRagdolled || c.InVehicle || d.Left <= 0f)
                {
                    _drags.RemoveAt(i);
                    continue;
                }
                Vector3 step = d.Velocity * (Mathf.Min(dt, d.Left) * Mathf.Lerp(0.4f, 1.6f, d.Left / DragSeconds));
                Creature cr = c as Creature;
                float body = cr != null ? Mathf.Clamp(cr.Radius * 0.7f, 0.25f, 0.9f) : 0.28f;
                Vector3 from = c.transform.position + Vector3.up * (body + 0.55f);
                float len = step.magnitude;
                // Never through a wall and never over an edge.
                bool free = len > 1e-5f && !Physics.SphereCast(from, body, step / len, out RaycastHit _, len + 0.12f, Layers.WorldMask, QueryTriggerInteraction.Ignore)
                    && Physics.Raycast(from + step, Vector3.down, body + 1.5f, Layers.WorldMask | (1 << Layers.Debris), QueryTriggerInteraction.Ignore);
                if (free) c.transform.position += step;
                else d.Left = 0f;
                d.Left -= dt;
                _drags[i] = d;
            }
            for (int i = _frosted.Count - 1; i >= 0; i--)
            {
                Frosted f = _frosted[i];
                if (f.Who != null && !f.Who.IsDead && Time.time < f.Until) continue;
                Thaw(f);
                _frosted.RemoveAt(i);
            }
        }

        /// <summary>Gives a person his own speed back, unless something else has changed it in the meantime.</summary>
        private static void Thaw(Frosted f)
        {
            if (f.Who == null) return;
            if (Mathf.Approximately(f.Who.WalkSpeed, f.Walk)) f.Who.WalkSpeed = f.WalkWas;
            if (Mathf.Approximately(f.Who.RunSpeed, f.Run)) f.Who.RunSpeed = f.RunWas;
        }

        private void ClearHeartEffects()
        {
            for (int i = 0; i < _frosted.Count; i++) Thaw(_frosted[i]);
            _frosted.Clear();
            _drags.Clear();
            _heartFoes.Clear();
            _heartSkip.Clear();
        }
    }
}
