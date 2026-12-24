using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Ties the gauntlets to the CRYSTALS page, the facets and the fusion page (called once when the arm weapons start).</summary>
    public sealed partial class ArmWeapons
    {
        private static void WirePages()
        {
            CrystalPage.Battle = () => Gauntlets.Save;
            CrystalPage.OwnsForm = Gauntlets.Owns;
            CrystalPage.InHand = main => main ? Gauntlets.Main : Gauntlets.Off;
            CrystalPage.Wear = (k, main) => { if (main) Gauntlets.SetMain(k); else Gauntlets.SetOff(k); };
            CrystalPage.FacetText = FacetRules.Name;
            CrystalPage.FacetLine = FacetRules.Line;
            CrystalPage.FacetHow = (p, f) => FacetRules.HowToOpen(Gauntlets.Save, p, f);
            CrystalPage.ChooseFacet = (p, f) => { if (FacetRules.Choose(Gauntlets.Save, p, f)) PowerFacets.Chose(); };
            MarkFusionSystem.OffHand = () => Gauntlets.Two ? GauntletRules.Family(Gauntlets.Off) : (WarFamily?)null;
            // The forms won from captains, bosses and the Forge, and the moment each one is shown.
            if (Instance != null) FormRewards.Boot(Instance.transform.parent);
        }
    }
}
