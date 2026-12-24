namespace NeonSyndicate
{
    /// <summary>
    /// What the worn Artifact changes for others: wards, the rest of the pet, the far move, crystals and the strength of his
    /// blows. While he wears none, every number stands at "no change". Artifacts fills it when he puts one on, takes it off or
    /// loads a save; the systems named at each number only read it. Free of the engine.
    /// </summary>
    public static class RelicMods
    {
        /// <summary>Reader's Eye: times the edge the better family has against a ward (GauntletRules.WardFactor).</summary>
        public static float WardEdge = 1f;
        /// <summary>Reader's Eye: the sign of what a foe fears stands over it at any distance (Hud.Answers).</summary>
        public static bool SeesFears;
        /// <summary>Deepcoil Scale: what is left of the rest of the pet's tag move (BondSystem.TagWait).</summary>
        public static float TagRest = 1f;
        /// <summary>Deepcoil Scale: seconds that stepping into the partner rests less (BondSystem.StepIn).</summary>
        public static float StepSooner;
        /// <summary>Keepbreaker Sigil: the far move keeps its strength without energy (ArmWeapons).</summary>
        public static bool FarFree;
        /// <summary>Harvest Sickle: crystals more from a node and from a wave of a breach (HordeSystem.Pay, the nodes).</summary>
        public static int MoreCrystals;
        /// <summary>Horde Crown: what his blows are worth now, 1 to 1.4 (LootGauntlets.FightWorth). ArtifactEffects moves it with each kill.</summary>
        public static float Worth = 1f;
        /// <summary>True while an Artifact itself deals damage, so that a kill it makes starts no second throw.</summary>
        public static bool Striking;

        /// <summary>Sets everything for the one he wears now (-1 for none). A row of kills never carries over.</summary>
        public static void Put(int worn)
        {
            WardEdge = worn == ArtifactRules.ReadersEye ? ArtifactRules.EyeWard : 1f;
            SeesFears = worn == ArtifactRules.ReadersEye;
            TagRest = worn == ArtifactRules.DeepcoilScale ? ArtifactRules.ScaleTag : 1f;
            StepSooner = worn == ArtifactRules.DeepcoilScale ? ArtifactRules.ScaleStep : 0f;
            FarFree = worn == ArtifactRules.KeepbreakerSigil;
            MoreCrystals = worn == ArtifactRules.HarvestSickle ? ArtifactRules.SickleMore : 0;
            Worth = 1f;
        }

        /// <summary>Back to "wears nothing" (GameExtras.ResetStatics).</summary>
        public static void ResetStatics()
        {
            Put(-1);
            Striking = false;
        }
    }
}
