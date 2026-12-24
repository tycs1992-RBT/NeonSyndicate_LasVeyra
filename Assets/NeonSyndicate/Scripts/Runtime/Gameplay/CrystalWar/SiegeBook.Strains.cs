namespace NeonSyndicate
{
    /// <summary>
    /// The book's requests for the eight Strains of the battle (StrainBattleRules): an echo that comes from a held Shatter
    /// Night or from a keep siphoned again, and one grown at Hearthspire's core for family crystals. An echo is carried and
    /// infused like a keep's first one.
    /// </summary>
    public sealed partial class SiegeBook
    {
        /// <summary>The battle Strain the next extra echo would be: of one family for a keep, of any for a night. Null when none is left.</summary>
        public string NextEcho(WarFamily? family)
        {
            return StrainBattleRules.NextEcho(_owned, _pending, family);
        }

        /// <summary>The player carries one more echo. False when the Strain is unknown, owned or carried already.</summary>
        public bool AddEcho(string strain)
        {
            if (!StrainRules.IsKnown(strain) || _owned.Contains(strain) || _pending.Contains(strain)) return false;
            _pending.Add(strain);
            Changed();
            return true;
        }

        /// <summary>
        /// A battle Strain grows at the core (the caller has checked and taken its price) and takes a free socket, if one is
        /// empty. A keep's own echo can never be bought.
        /// </summary>
        public bool Grow(string strain, bool homeReady)
        {
            if (!homeReady || StrainBattleRules.Price(strain) == null || _owned.Contains(strain)) return false;
            if (!_pending.Contains(strain)) _pending.Add(strain);
            return InfuseEcho(strain, true);
        }
    }
}
