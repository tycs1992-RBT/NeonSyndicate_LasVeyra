using System;

namespace NeonSyndicate
{
    /// <summary>
    /// What the crystal battle remembers (CrystalWarSave.Battle): the forms in both hands, which forms are owned and how much
    /// each was used, the four quick powers, the facets, the pets' own experience, the heart levels and the trials won.
    /// Append fields only, with a default that suits an old save. Version 0 is a save from before Run 3.
    /// </summary>
    [Serializable]
    public sealed class BattleSave
    {
        public int Version;
        /// <summary>The forms in the main and the off hand (ArmKind numbers).</summary>
        public int Main;
        public int Off = 1;
        /// <summary>One bit for each owned form (the four story forms are worked out from the story).</summary>
        public int Forms;
        /// <summary>Mastery points of each form (twelve entries).</summary>
        public int[] FormUse = new int[12];
        /// <summary>The four quick powers (power numbers, -1 for an empty button).</summary>
        public int[] Quick = { 0, 3, 14, 15 };
        /// <summary>The chosen facet of each power: 0 none, 1 or 2 (17 entries), which facets are open (bit 1 and bit 2), and how often each power was used.</summary>
        public int[] Facet = new int[17];
        public int[] FacetOpen = new int[17];
        public int[] PowerUse = new int[17];
        /// <summary>Experience each pet earned in fights (index: BondRules species order) and experience of the four crystal hearts.</summary>
        public int[] PetXp = new int[8];
        public int[] HeartXp = new int[4];
        /// <summary>Bits of the Proving Ring trials won, the lessons already shown, and other things that happen once.</summary>
        public int Trials;
        public int Taught;
        public int Once;
        /// <summary>Best time in seconds of each trial (0: none yet).</summary>
        public float[] TrialBest = new float[12];
        /// <summary>Fusions made and answers given so far (index: BattleAnswer), for the page and the fight tester.</summary>
        public int Fusions;
        public int[] Answers = new int[6];
    }
}
