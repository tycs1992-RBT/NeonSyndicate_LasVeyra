using System;
using UnityEngine;

namespace NeonSyndicate
{
    // Lending: for the time of a bout every form may be worn, every power cast and a pet borrowed. What he owns is kept aside
    // and comes back exactly as it was: main and off hand, quick powers, facets, pet and energy. Nothing lent is ever saved.
    public sealed partial class RingSystem
    {
        private bool _loan;
        private BattleSave _loanSave;
        private int[] _ownQuick, _ownFacet, _ownUse;

        /// <summary>True while the ring's loan is on.</summary>
        public bool Lending { get { return _loan; } }

        /// <summary>True when the ring would lend him this form (he has not earned it).</summary>
        public static bool LentForm(int form)
        {
            return form >= 0 && form < GauntletRules.Forms && !Gauntlets.Earned((ArmKind)form);
        }

        /// <summary>True when the ring would lend him this power.</summary>
        public static bool LentPower(int power)
        {
            return Game.Abilities != null && !Game.Abilities.Owns(power);
        }

        private void StartLoan()
        {
            if (_loan) return;
            _loan = true;
            BattleSave s = Save;
            _loanSave = s;
            _ownQuick = (int[])s.Quick.Clone();
            _ownFacet = (int[])s.Facet.Clone();
            _ownUse = (int[])s.FormUse.Clone();
            Gauntlets.Lend(true);
            if (Game.Abilities != null) Game.Abilities.LendAll();
        }

        /// <summary>Puts on what the panel shows (a free bout, the endless breach) or what the trial asks for. The first bout leaves his hands as they are.</summary>
        private void ApplySetup()
        {
            BattleSave s = Save;
            if (_mode == RingMode.Free || _mode == RingMode.Endless || _mode == RingMode.Hands)
            {
                _setup.Fix(BondSystem.LoanNames.Length);
                Gauntlets.SetMain((ArmKind)_setup.Main);
                Gauntlets.SetOff((ArmKind)_setup.Off);
                for (int i = 0; i < 4 && i < s.Quick.Length; i++) s.Quick[i] = _setup.Quick[i];
                if (Game.Bonds != null)
                {
                    if (_setup.Pet >= 0) Game.Bonds.Loan(_setup.Pet, (WarFamily)_setup.Heart);
                    Game.Bonds.FillBond(_setup.BondFull ? 1f : 0f);
                }
                return;
            }
            if (_mode == RingMode.Rival)
            {
                RivalPet();
                return;
            }
            if (_mode != RingMode.Trial) return;
            if (_trial.Main >= 0) Gauntlets.SetMain((ArmKind)_trial.Main);
            if (_trial.Bond)
            {
                EnsurePet();
                if (Game.Bonds != null) Game.Bonds.FillBond(1f);
            }
        }

        /// <summary>A pet button needs a pet that can fight: when his own rests at home, or is too young, the ring lends the first.</summary>
        private static void EnsurePet()
        {
            BondSystem b = Game.Bonds;
            if (b == null || b.OnLoan >= 0) return;
            CompanionRecord r = b.Active;
            if (BondSystem.Partner(r) && r.State == (int)CompanionState.Following) return;
            b.Loan(0, WarFamily.Ember);
        }

        /// <summary>Ends the loan. With back his own powers and energy return; his hands, quick buttons, facets and pet always do.</summary>
        private void EndLoan(bool back)
        {
            if (!_loan) return;
            _loan = false;
            try
            {
                Gauntlets.Lend(false);
                BattleSave s = Save;
                // After a load or a new game the block is another one: the loaded values are the truth then.
                if (ReferenceEquals(s, _loanSave)) OwnInto(s);
                if (Game.Abilities != null) Game.Abilities.EndLoan(back);
                if (Game.Bonds != null && Game.Bonds.OnLoan >= 0) Game.Bonds.Loan(-1, WarFamily.Ember);
            }
            catch (Exception e) { Log.Exception(LogPrefix + "Giving back what was lent", e); }
            _loanSave = null;
        }

        /// <summary>His own quick powers and facets, and half of the mastery the bout brought to forms he owns.</summary>
        private void OwnInto(BattleSave s)
        {
            if (s == null || _ownQuick == null) return;
            for (int i = 0; i < s.Quick.Length && i < _ownQuick.Length; i++) s.Quick[i] = _ownQuick[i];
            for (int i = 0; i < s.Facet.Length && i < _ownFacet.Length; i++) s.Facet[i] = _ownFacet[i];
            int[] now = _loanSave != null ? _loanSave.FormUse : s.FormUse;
            for (int i = 0; i < s.FormUse.Length && i < _ownUse.Length; i++)
                s.FormUse[i] = Gauntlets.Earned((ArmKind)i) ? RingRules.MasteryKept(_ownUse[i], now[i]) : _ownUse[i];
        }

        /// <summary>A save is being written in the middle of a bout: his own things go into it, never the lent ones.</summary>
        private void WriteOwn(SaveData d)
        {
            if (!_loan || d == null) return;
            if (Game.Abilities != null) Game.Abilities.WriteOwn(d);
            BattleSave b = d.CrystalWar != null ? d.CrystalWar.Battle : null;
            // The war wrote a copy of its block just before; the live block itself is put right when the bout ends.
            if (b != null && !ReferenceEquals(b, _loanSave)) OwnInto(b);
        }
    }
}
