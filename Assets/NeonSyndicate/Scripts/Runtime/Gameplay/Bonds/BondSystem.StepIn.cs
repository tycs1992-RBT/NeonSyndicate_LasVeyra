using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The pet throws itself in front of one blow that would knock Malik down (or take most of what he has left). The blow
    /// breaks on its crystal, whoever struck reels, and it has to rest before it can do that again: the higher the bond, the
    /// shorter the rest. Runs as a player damage hook, so a dodge, a guard or an answer always comes first.
    /// </summary>
    public sealed partial class BondSystem
    {
        private float _stepReadyAt;

        /// <summary>Seconds until the pet can step in again (0 = ready).</summary>
        public float StepInLeft { get { return Mathf.Max(0f, _stepReadyAt - Time.time); } }

        private bool StepIn(ref DamageInfo info)
        {
            if (_formOn) return FormShell(ref info);
            CompanionRecord r = Active;
            PlayerController pl = Game.Player;
            if (r == null || pl == null || pl.InVehicle || info.Source == null || info.FromPlayer || Time.time < _stepReadyAt) return true;
            if (info.Type == DamageType.Fall || info.Type == DamageType.Vehicle || info.Type == DamageType.Fire) return true;
            if (_body == null || _body.Hidden || _riding || _revealT >= 0f || _bracing || _synergyRunning04N || Spent || !Partner(r)) return true;
            if (r.State != (int)CompanionState.Following && r.State != (int)CompanionState.Waiting && r.State != (int)CompanionState.Assisting) return true;
            // It never gives its last strength: a nearly beaten pet keeps out of the way.
            if (_lineOn && Time.time < _tauntUntil) info.Amount *= BondLineRules.TauntShare;
            if (r.Health01 < 0.2f || (!_lineOn && (_body.transform.position - pl.transform.position).magnitude > PetBattleRules.StepInReach)) return true;
            bool knock = (info.Flags & DamageFlags.Knockdown) != 0, heavy = (info.Flags & DamageFlags.Heavy) != 0;
            if (!PetBattleRules.WorthStepping(knock, heavy, info.Amount, pl.Health.Health + pl.Health.Armor * 0.5f)) return true;
            CharacterBase attacker = info.Source.GetComponentInParent<CharacterBase>();
            StepBetween(r, pl, attacker, info);
            return false;
        }

        private void StepBetween(CompanionRecord r, PlayerController pl, CharacterBase attacker, DamageInfo info)
        {
            ShowSign(SignGuard, r);
            _stepReadyAt = Time.time + ArtifactRules.StepRest(PetBattleRules.StepInCooldown(r.Rank), RelicMods.StepSooner);
            Vector3 way = MathUtil.Flat(-info.Direction);
            if (way.sqrMagnitude < 0.01f && attacker != null) way = MathUtil.Flat(attacker.transform.position - pl.transform.position);
            if (way.sqrMagnitude < 0.01f) way = pl.transform.forward;
            way.Normalize();
            if (_lineOn)
            {
                StepAcross(r, pl, attacker, info, way);
                return;
            }
            EndAssist();
            _body.StopLeap();
            _body.ClearAction();
            Vector3 was = _body.ChestPosition, to = BracePoint(pl.transform.position, way);
            WarFamily f = HeartOf(r);
            _body.Teleport(to, MathUtil.YawOf(way));
            _body.PlayAction(CreatureAction.Charge, 0.8f, 0.05f, 0.4f, null);
            _body.Glow(2f);
            Vector3 chest = to + Vector3.up * 0.9f;
            Streak(was, chest, PetHeartRules.Crystal(f));
            // A thread from his hand and the trail behind it say who jumped in: no words over the fight.
            LinkSign.PetThread(pl, _body, f, was);
            BattleFx.Answer(BattleAnswer.Guard, chest + way * 0.4f, chest + way * 2f, f, 1.7f);
            BattleSounds.Play(BattleSounds.Clip.WardBreak, f, chest, 0.9f, 1.1f);
            if (Game.Fx != null) Game.Fx.CrystalBurst(chest, PetHeartRules.Crystal(f), 14, 0.5f);
            if (Game.Cam != null) Game.Cam.Shake(0.25f);
            Pad.Rumble(0.6f, 0.5f, 0.2f);
            CombatDirector.MarkCombat();
            CombatDirector.HitStop(0.08f);
            HurtActive(Mathf.Min(info.Amount * 0.6f, MaxHealthOf(r) * 0.3f), info.Direction);
            // Whoever struck reels from the crystal he hit.
            if (attacker != null && !attacker.IsDead && !attacker.IsPlayer && (attacker.transform.position - pl.transform.position).magnitude < 5f) Pin(attacker, 1f);
            MoveBook.Teach("pet.guard");
            _cardRefreshH8S = 0f;
        }
    }
}
