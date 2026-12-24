using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// A pet on loan: at the Proving Ring Malik may fight beside any of the five pets with any of the four hearts, also before
    /// he has them. The lent one takes the place of his own as long as the loan lasts. It is never written into a save, earns
    /// nothing, and his own pet waits where it was.
    /// </summary>
    public sealed partial class BondSystem
    {
        /// <summary>The five pets in the order of the ring's panel.</summary>
        public static readonly string[] LoanNames = { "Glint", "Hob", "Skein", "Neon Jackal", "Violet Wyvern" };

        private static readonly string[] LoanKinds = { BondIds.QuartzGuide, BondIds.AshWarden, BondIds.StormSkimmer, BondIds.NeonJackal, BondIds.VioletWyvern };

        private CompanionRecord _loan;
        private int _loanIndex = -1;

        /// <summary>Which pet is on loan (0 to 4), or -1.</summary>
        public int OnLoan { get { return _loan != null ? _loanIndex : -1; } }

        /// <summary>Lends a pet with a heart; an index of -1 gives it back and his own pet returns.</summary>
        public void Loan(int index, WarFamily heart)
        {
            if (index == OnLoan && (_loan == null || HeartOf(_loan) == heart)) return;
            EndLoan();
            if (index < 0 || index >= LoanKinds.Length) return;
            List<string> aspects = new List<string>();
            PetHeartRules.SetHeart(aspects, heart);
            _loanIndex = index;
            _loan = new CompanionRecord
            {
                Uid = -1000 - index * 10 - (int)heart, Archetype = LoanKinds[index], Name = LoanNames[index], Rank = BondIds.RankHarmonized,
                Health01 = 1f, State = (int)CompanionState.Following, Aspects = aspects, Seed = 4200 + index, Milestones = new List<string>()
            };
            _revealT = 0f;
            _cardRefreshH8S = 0f;
            ReportStatus();
        }

        private void EndLoan()
        {
            if (_loan == null) return;
            EndForm();
            EndAssist();
            EndBrace(false);
            DespawnBody();
            _loan = null;
            _loanIndex = -1;
            _revealT = 0f;
            _cardRefreshH8S = 0f;
            ReportStatus();
        }

        /// <summary>The lent pet rests and heals like his own.</summary>
        private void TickLoan(float dt)
        {
            if (_loan == null) return;
            if (BondRules.TickTimers(_loan, dt)) StandUp(_loan);
            if (_loan.State != (int)CompanionState.Downed && Time.time - _lastHurt > BondRules.RegenDelay && !CombatDirector.InCombat)
                _loan.Health01 = Mathf.Min(1f, _loan.Health01 + BondRules.RegenPerSecond * dt);
        }

        /// <summary>Fills the bond bar up to a share (the ring's first minute shows the Bond Form right away).</summary>
        public void FillBond(float share)
        {
            if (Active == null || _formOn) return;
            float add = Mathf.Clamp01(share) - _linkMeter;
            if (add > 0f) FillLink(add / Mathf.Max(0.01f, ResonatorRules.BondRate(HearthCore.Level())));
        }
    }
}
