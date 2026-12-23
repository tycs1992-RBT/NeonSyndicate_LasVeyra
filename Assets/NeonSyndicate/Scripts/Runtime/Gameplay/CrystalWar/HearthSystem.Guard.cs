using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The Conservatory at work: pets that rest heal faster, and one resting pet of the player's choice keeps guard at the
    /// roost. The guard is a second body of the same pet, only there while the player is near home; during a night it
    /// strikes the closest attacker. It cannot be hurt, and it leaves when the player calls that pet to his side.
    /// </summary>
    public sealed partial class HearthSystem
    {
        private const float RestPerSecond = 0.05f;

        private CompanionBodyFactory.Job _guardJob;
        private CompanionController _guard;
        private int _guardShown;
        private float _guardStrike, _guardRetry;

        private static CompanionRecord PetOf(int uid)
        {
            return uid > 0 && Game.Bonds != null ? Game.Bonds.Find(uid) : null;
        }

        /// <summary>A pet may guard while it rests at home: not at the player's side, not down, not fused.</summary>
        private static bool MayGuard(CompanionRecord r)
        {
            return r != null && Game.Bonds != null && r != Game.Bonds.Active && r.State == (int)CompanionState.Resting;
        }

        /// <summary>The guard pet's name, or null when none is posted.</summary>
        public string GuardName()
        {
            CompanionRecord r = PetOf(_book.GuardUid);
            return r == null ? null : BondSystem.NameOf(r) + (MayGuard(r) ? "" : " (away)");
        }

        /// <summary>Posts the next resting pet as the guard; after the last one, none.</summary>
        public void NextGuard()
        {
            if (Game.Bonds == null) return;
            IList<CompanionRecord> all = Game.Bonds.Roster;
            int now = -1, next = 0;
            for (int i = 0; i < all.Count; i++) if (all[i] != null && all[i].Uid == _book.GuardUid) now = i;
            for (int i = now + 1; i < all.Count && next == 0; i++) if (MayGuard(all[i])) next = all[i].Uid;
            if (next == 0 && _book.GuardUid == 0) Note("No pet rests here. A pet at your side cannot guard.", 4f);
            _book.GuardUid = next;
            DropGuard();
        }

        /// <summary>Resting and fallen pets come back sooner, wherever the player is.</summary>
        private void TickRest(float dt)
        {
            float extra = HearthRules.RestSpeed(_book.Level(HearthModule.Conservatory)) - 1f;
            if (extra <= 0f || Game.Bonds == null) return;
            IList<CompanionRecord> all = Game.Bonds.Roster;
            for (int i = 0; i < all.Count; i++)
            {
                CompanionRecord r = all[i];
                if (r == null || r == Game.Bonds.Active && r.State != (int)CompanionState.Downed) continue;
                if (r.State == (int)CompanionState.Downed) { if (r.RecoverIn > 0.05f) r.RecoverIn = Mathf.Max(0.05f, r.RecoverIn - dt * extra); }
                else if (r.State == (int)CompanionState.Resting && r.Health01 < 1f) r.Health01 = Mathf.Min(1f, r.Health01 + RestPerSecond * dt * extra);
            }
        }

        private void DropGuard()
        {
            if (_guardJob != null) _guardJob.Cancelled = true;
            _guardJob = null;
            if (_guard != null) Destroy(_guard.gameObject);
            _guard = null;
            _guardShown = 0;
        }

        private void TickGuard(float dt)
        {
            int level = _book.Level(HearthModule.Conservatory);
            CompanionRecord r = level > 0 ? PetOf(_book.GuardUid) : null;
            if (!MayGuard(r))
            {
                if (_guardShown != 0) DropGuard();
                return;
            }
            if (_guardShown != r.Uid)
            {
                DropGuard();
                _guardShown = r.Uid;
                _guardRetry = 0f;
            }
            if (_guard == null)
            {
                BringGuard(r, dt);
                return;
            }
            _guardStrike -= dt;
            CharacterBase t = _fight != null ? NearestFoe(_guard.transform.position, HearthRules.GuardReach) : null;
            if (t == null)
            {
                _guard.ClearLook();
                return;
            }
            _guard.SetLook(t.ChestPosition);
            if (_guardStrike > 0f) return;
            _guardStrike = HearthRules.GuardInterval;
            float damage = HearthRules.GuardDamage(level);
            Color c = BondSystem.ProfileOf(r).Accent;
            _guard.PlayAction(CreatureAction.Spit, 0.7f, 0.4f, 0.6f, delegate { GuardHit(t, damage, c); });
        }

        private void GuardHit(CharacterBase t, float damage, Color c)
        {
            if (_guard == null || t == null || t.IsDead || t.NeverHarmed || t.Health == null) return;
            Vector3 from = _guard.MouthPosition, to = t.ChestPosition;
            // No source, like the turrets: attackers keep their own goal.
            DamageInfo info = DamageInfo.Make(damage, to, to - from, null, DamageType.Power);
            info.Force = 2f;
            t.Health.TakeDamage(info);
            if (Game.Fx == null) return;
            Game.Fx.Tracer(from, to);
            Game.Fx.CrystalBurst(to, c, 8, 1f);
        }

        private CharacterBase NearestFoe(Vector3 from, float reach)
        {
            CharacterBase best = null;
            float near = reach * reach;
            for (int i = 0; i < _foes.Count; i++)
            {
                if (_foes[i].Gone) continue;
                float d = (_foes[i].Body.transform.position - from).sqrMagnitude;
                if (d < near) { near = d; best = _foes[i].Body; }
            }
            return best;
        }

        private void BringGuard(CompanionRecord r, float dt)
        {
            _guardRetry -= dt;
            if (_guardJob == null)
            {
                if (_guardRetry > 0f) return;
                _guardRetry = 20f;
                int evo = BondRules.EvolutionStage(r.Rank, r.Evolution);
                _guardJob = CompanionBodyFactory.Request(r.Archetype, r.Seed, evo, r.Specialization ?? "", CompanionLooks.DetailFor(r.Archetype, GraphicsPreset.Low));
                return;
            }
            if (!_guardJob.Finished) return;
            CompanionBodyFactory.Job job = _guardJob;
            _guardJob = null;
            if (job.Failed || job.Body == null) return;
            try
            {
                Vector3 at = Ground(RoostSpot.x, RoostSpot.z);
                _guard = CompanionController.Create(job.Body, BondSystem.ProfileOf(r), at, 180f, transform);
                // A negative number: this second body never counts as the pet itself.
                _guard.Uid = -r.Uid;
                _guard.DisplayName = BondSystem.NameOf(r);
                _guard.WaitPoint = at;
                _guard.Mode = CompanionMode.Wait;
            }
            catch (Exception e)
            {
                Log.Exception(LogPrefix + "Guard pet", e);
            }
        }
    }
}
