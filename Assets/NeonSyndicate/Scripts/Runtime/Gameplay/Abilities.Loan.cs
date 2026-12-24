using UnityEngine;

namespace NeonSyndicate
{
    // The Proving Ring lends every power for a bout. What he really knows is kept aside and comes back afterwards; a save made
    // in between gets his own list (WriteOwn), so nothing lent is ever saved.
    public sealed partial class Abilities
    {
        private bool[] _ownUnlocked;
        private float _ownEnergy;
        private int _ownSelected;

        /// <summary>True while the ring's loan is on.</summary>
        public bool Lent { get { return _ownUnlocked != null; } }

        /// <summary>True when he knows this power himself (a lent one does not count).</summary>
        public bool Owns(int index)
        {
            bool[] own = _ownUnlocked ?? Unlocked;
            return index >= 0 && index < own.Length && own[index];
        }

        /// <summary>Lends all powers and fills the energy. Calling it again only fills the energy.</summary>
        public void LendAll()
        {
            if (!Lent)
            {
                _ownUnlocked = (bool[])Unlocked.Clone();
                _ownEnergy = Energy;
                _ownSelected = Selected;
                for (int i = 0; i < Unlocked.Length; i++) Unlocked[i] = true;
            }
            Refill();
        }

        /// <summary>Full energy and no power waiting (between bouts of the ring).</summary>
        public void Refill()
        {
            Energy = MaxEnergy;
            for (int i = 0; i < _cooldown.Length; i++) _cooldown[i] = 0f;
        }

        /// <summary>
        /// Ends the loan. With giveBack his own powers, energy and chosen power return; without it the loan is only forgotten
        /// (after a load or a new game, when the session code has already written the right values).
        /// </summary>
        public void EndLoan(bool giveBack)
        {
            if (!Lent) return;
            bool[] own = _ownUnlocked;
            _ownUnlocked = null;
            if (!giveBack) return;
            for (int i = 0; i < Unlocked.Length && i < own.Length; i++) Unlocked[i] = own[i];
            Energy = Mathf.Clamp(_ownEnergy, 0f, MaxEnergy);
            Selected = Mathf.Clamp(_ownSelected, 0, Spells.Length - 1);
            if (!Unlocked[Selected]) for (int i = 0; i < Unlocked.Length; i++) if (Unlocked[i]) { Selected = i; break; }
        }

        /// <summary>A save is being written during the loan: his own powers and energy go into it.</summary>
        public void WriteOwn(SaveData d)
        {
            if (!Lent || d == null) return;
            if (d.Spells != null)
            {
                d.Spells.Clear();
                d.Spells.AddRange(_ownUnlocked);
            }
            d.Energy = _ownEnergy;
            d.SelectedSpell = _ownSelected;
        }
    }
}
