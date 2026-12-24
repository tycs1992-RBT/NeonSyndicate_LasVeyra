namespace NeonSyndicate
{
    /// <summary>
    /// The Forge may raise the Resonator's core too (its GAUNTLETS tab): the same price and the same result as at
    /// Hearthspire's core, only the place is another one.
    /// </summary>
    public sealed partial class CrystalWarSystem
    {
        /// <summary>Raises the core by one level at a Forge. False with a short reason when it cannot be done now.</summary>
        public bool RaiseCoreAtForge(out string why)
        {
            if (Book == null) { why = "The war is off this session."; return false; }
            why = CorePriceProblem();
            if (why != null) return false;
            string gives = ResonatorRules.NextGives(CoreLevel);
            if (!TakePrice(ResonatorRules.CostFrom(CoreLevel), "Resonator core at the Forge", out why)) return false;
            if (!Book.RaiseCore()) { why = "The core is complete."; return false; }
            ShowCoreRise(gives);
            return true;
        }
    }
}
