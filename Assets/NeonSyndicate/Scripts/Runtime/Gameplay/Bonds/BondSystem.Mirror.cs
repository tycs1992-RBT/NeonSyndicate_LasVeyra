using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The mirror: while the Link holds, the pet repeats each of his ten hand moves from its own place, a moment later, in the crystal of its
    /// heart, at whoever stands near it. The numbers and shapes are MirrorRules, the light is BondMirrorFx.
    /// </summary>
    public sealed partial class BondSystem
    {
        private struct MirrorBlow
        {
            public HandMove Move;
            public float At, Worth, Charge;
        }

        private readonly List<MirrorBlow> _mirrors = new List<MirrorBlow>(4);
        private readonly List<CharacterBase> _mirrorNear = new List<CharacterBase>(32);
        private bool _mirrorFull, _mirrorRay;
        private float _mirrorRayAt, _mirrorRayWorth;
        private int _mirrorDone;

        private void ClearMirror()
        {
            _mirrors.Clear();
            _mirrorFull = _mirrorRay = false;
        }

        /// <summary>He did one of his ten hand moves (ArmWeapons.Did): the pet will repeat it.</summary>
        internal void MirrorHand(HandMove m, ArmKind form)
        {
            CompanionRecord r = Active;
            PlayerController pl = Game.Player;
            if (!_lineOn || !_lineAtPlace || r == null || pl == null || _mirrors.Count >= 3) return;
            float charge = m == HandMove.Charged && pl.Combat != null ? pl.Combat.Charged : 0.5f;
            float worth = GauntletMoves.BaseDamage(form) * MirrorRules.Blows(m, charge) * (1f + 0.05f * (Gauntlets.Level(form) - 1)) * PlayerCombat.CoreBonus * LootGauntlets.Worth(form) * MirrorRules.Share(StageOf(r));
            _mirrors.Add(new MirrorBlow { Move = m, At = Time.time + MirrorRules.After(m), Worth = worth, Charge = charge });
        }

        private void TickMirror(CompanionRecord r, PlayerController pl, float dt)
        {
            for (int i = _mirrors.Count - 1; i >= 0; i--)
            {
                MirrorBlow b = _mirrors[i];
                if (Time.time < b.At) continue;
                _mirrors.RemoveAt(i);
                if (b.Move == HandMove.Beam)
                {
                    _mirrorRay = true;
                    _mirrorRayAt = 0f;
                    _mirrorRayWorth = b.Worth;
                    _mirrorDone++;
                }
                else MirrorStrike(r, pl, b);
            }
            if (_mirrorRay) MirrorRay(r, pl);
        }

        /// <summary>Whom the pet's answer goes at: whoever he fights when it reaches him, else the nearest to the pet.</summary>
        private CharacterBase MirrorAim(PlayerController pl, Vector3 from, float reach)
        {
            CharacterBase his = EngagedTargetH8S(pl);
            if (his != null && !his.IsDead && MathUtil.Flat(his.transform.position - from).magnitude < reach) return his;
            List<CharacterBase> foes = LootCombat.FoesAround(from + Vector3.up, reach + 2f, pl.gameObject);
            CharacterBase best = null;
            float least = float.MaxValue;
            for (int i = 0; i < foes.Count; i++)
            {
                if (!IsHostileTarget(foes[i]) || foes[i].NeverHarmed) continue;
                float d = (foes[i].transform.position - from).sqrMagnitude;
                if (d >= least) continue;
                least = d;
                best = foes[i];
            }
            return best;
        }

        private static CreatureAction MirrorAction(MirrorShape s)
        {
            switch (s)
            {
                case MirrorShape.Cone:
                case MirrorShape.Ray: return CreatureAction.Breath;
                case MirrorShape.Fan: return CreatureAction.Spit;
                case MirrorShape.Ground:
                case MirrorShape.Ring:
                case MirrorShape.Paw: return CreatureAction.Slam;
                case MirrorShape.Wave: return CreatureAction.Howl;
                case MirrorShape.Lunge: return CreatureAction.Pounce;
                default: return CreatureAction.Claw;
            }
        }

        private void MirrorStrike(CompanionRecord r, PlayerController pl, MirrorBlow b)
        {
            if (_body.Leaping || _revealT >= 0f) return;
            int stage = StageOf(r);
            MirrorShape shape = MirrorRules.Shape(b.Move);
            float reach = MirrorRules.Reach(b.Move, b.Charge) * MirrorRules.Long(stage), worth = b.Worth;
            Vector3 feet = _body.transform.position;
            CharacterBase aim = MirrorAim(pl, feet, reach);
            Vector3 way = MathUtil.Flat(aim != null ? aim.transform.position - feet : pl.transform.forward);
            way = way.sqrMagnitude > 0.01f ? way.normalized : _body.transform.forward;
            if (_mirrorFull)
            {
                worth /= MirrorRules.Share(stage);
                _mirrorFull = false;
            }
            _mirrorDone++;
            WarFamily f = HeartOf(r);
            LineLook(aim != null ? aim.ChestPosition : feet + way * 5f + Vector3.up, 0.6f);
            _body.PlayAction(MirrorAction(shape), 0.42f, 0.05f, 0.2f, null);
            bool mouth = shape == MirrorShape.Cone || shape == MirrorShape.Fan;
            Vector3 from = mouth ? _body.MouthPosition : _body.ChestPosition, dir = mouth && aim != null ? (aim.ChestPosition - from).normalized : way;
            Vector3 centre = aim != null ? aim.transform.position : feet + way * reach * 0.6f;
            BondMirrorFx.Hand(PetBattleRules.Index(r.Archetype), b.Move, f, shape == MirrorShape.Paw || shape == MirrorShape.Pillar ? centre : from, dir, reach, 0.5f);
            BattleSounds.Play(shape == MirrorShape.Claw ? BattleSounds.Clip.Swing : shape == MirrorShape.Wave || shape == MirrorShape.Ring || shape == MirrorShape.Paw ? BattleSounds.Clip.Special : BattleSounds.Clip.Bolt, f, from,
                shape == MirrorShape.Claw ? 0.4f : 0.65f, 1.15f);
            _mirrorNear.Clear();
            if (shape == MirrorShape.Pillar)
            {
                if (aim != null) _mirrorNear.Add(aim);
            }
            else if (shape == MirrorShape.Paw) _mirrorNear.AddRange(LootCombat.FoesAround(centre + Vector3.up * 0.8f, 2.4f, pl.gameObject));
            else _mirrorNear.AddRange(LootCombat.FoesAround(feet + Vector3.up, reach + 1f, pl.gameObject));
            Quaternion turn = Quaternion.Inverse(Quaternion.LookRotation(way));
            int hits = 0;
            for (int i = 0; i < _mirrorNear.Count && hits < 14; i++)
            {
                CharacterBase c = _mirrorNear[i];
                if (c == null || c.IsDead || !IsHostileTarget(c) || c.NeverHarmed || c.InVehicle) continue;
                Vector3 at = turn * MathUtil.Flat(c.transform.position - feet);
                if (shape != MirrorShape.Pillar && shape != MirrorShape.Paw && !MirrorRules.Hits(shape, at.x, at.z, reach, Girth(c))) continue;
                if (!PetBlow(r, c, worth, 0.75f, from, MirrorRules.Push(b.Move), true, BattleSource.Pet)) continue;
                hits++;
                if (c == null || c.IsDead) continue;
                if (shape == MirrorShape.Pillar && Light(c) && !Creature.InSwarm(c)) Hold(c, pl, 0.5f);
                else if (hits < 4) SmallEffect(r, c, worth);
            }
            _mirrorNear.Clear();
        }

        /// <summary>As long as his beam burns, a ray of the pet burns too and turns after the nearest enemy.</summary>
        private void MirrorRay(CompanionRecord r, PlayerController pl)
        {
            if (ArmWeapons.Instance == null || !ArmWeapons.Instance.Beaming || _body.Leaping)
            {
                _mirrorRay = false;
                return;
            }
            int stage = StageOf(r);
            float reach = MirrorRules.Reach(HandMove.Beam, 0.5f) * MirrorRules.Long(stage);
            Vector3 from = _body.MouthPosition;
            CharacterBase aim = MirrorAim(pl, _body.transform.position, reach);
            Vector3 way = aim != null ? (aim.ChestPosition - from).normalized : _body.transform.forward;
            LineLook(from + way * 4f, 0.3f);
            if (!_body.ActionPlaying) _body.PlayAction(CreatureAction.Breath, 0.8f, 0.05f, 0.6f, null);
            BondMirrorFx.Hand(PetBattleRules.Index(r.Archetype), HandMove.Beam, HeartOf(r), from, way, reach, 0.12f);
            if (Time.time < _mirrorRayAt) return;
            _mirrorRayAt = Time.time + 0.25f;
            _mirrorNear.Clear();
            _mirrorNear.AddRange(LootCombat.FoesAround(from + way * (reach * 0.5f), reach * 0.5f + 1f, pl.gameObject));
            Vector3 flat = MathUtil.Flat(way);
            if (flat.sqrMagnitude < 0.01f) return;
            Quaternion turn = Quaternion.Inverse(Quaternion.LookRotation(flat));
            int hits = 0;
            for (int i = 0; i < _mirrorNear.Count && hits < 10; i++)
            {
                CharacterBase c = _mirrorNear[i];
                if (c == null || c.IsDead || !IsHostileTarget(c) || c.NeverHarmed || c.InVehicle) continue;
                Vector3 at = turn * MathUtil.Flat(c.transform.position - from);
                if (!MirrorRules.Hits(MirrorShape.Ray, at.x, at.z, reach, Girth(c))) continue;
                if (PetBlow(r, c, _mirrorRayWorth * 0.25f, 0.4f, from, MirrorRules.Push(HandMove.Beam), true, BattleSource.Pet)) hits++;
            }
            _mirrorNear.Clear();
        }
    }
}
