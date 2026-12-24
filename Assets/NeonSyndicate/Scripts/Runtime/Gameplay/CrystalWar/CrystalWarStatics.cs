namespace NeonSyndicate
{
    /// <summary>
    /// One reset hub for every static the Crystal War adds (Enter Play Mode without domain reload starts clean). It is
    /// called from CrystalEncounterStatics, which Game.ResetStatics already calls, so Game.cs stays byte-frozen.
    /// </summary>
    public static class CrystalWarStatics
    {
        public static void ResetStatics()
        {
            CrystalWarSystem.ResetStatics();
            CrystalWarSounds.ResetStatics();
            CrystalWarProof.ResetStatics();
            StrainSounds.ResetStatics();
            HorizonLook.ResetStatics();
            KeepLook.ResetStatics();
            CrystalPage.ResetStatics();
            GauntletsPage.ResetStatics();
            FormRewards.ResetStatics();
        }
    }
}
