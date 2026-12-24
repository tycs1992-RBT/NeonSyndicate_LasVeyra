using System;
using System.Collections.Generic;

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
        /// <summary>The Proving Ring: the best medal of each trial (0 none, 1 bronze, 2 silver, 3 gold) and what happened there once (bit 1: the first bout was finished, bit 2: the keeper called).</summary>
        public int[] TrialMedal = new int[12];
        public int Ring;
        /// <summary>
        /// The hidden places and the objects of the world: what was done in each place (PlaceRules bits, six entries), how often
        /// he opened something of each family (two bits each, up to three: then the button is no longer shown), one bit for each
        /// opened object (WorldObjectTable.Bit), the day the cut crystal nodes were cut on, a bit for each stone text he read and
        /// the number of nodes he cut.
        /// </summary>
        public int[] PlaceState = new int[6];
        public int PlaceTaught;
        public int[] ObjOpen = new int[32];
        public int NodeDay;
        public int Steles;
        public int NodesCut;
        /// <summary>
        /// The loot gauntlets he carries, the one he wears on each form (its Uid, 0 for none, twelve entries), the last Uid given
        /// out, and a bit for each named one he has found.
        /// </summary>
        public List<LootGauntletSave> Shells = new List<LootGauntletSave>();
        public int[] Worn = new int[12];
        public int ShellSerial;
        public int NamedFound;
        /// <summary>The Artifacts: a bit for each he owns (ArtifactRules), the one he wears, and the newest one he has not looked at yet (-1 for none).</summary>
        public int Artifacts;
        public int Artifact = -1;
        public int ArtifactNew = -1;

        /// <summary>A copy with every list at its right length and every number in its range; a missing block gives a fresh one.</summary>
        public static BattleSave Fixed(BattleSave from)
        {
            BattleSave s = new BattleSave();
            if (from == null) return s;
            s.Version = Math.Max(0, from.Version);
            s.Main = Limit(from.Main, 0, 11);
            s.Off = Limit(from.Off, 0, 11);
            s.Forms = from.Forms & 0xfff;
            Fill(s.FormUse, from.FormUse, 0, 1000000);
            Fill(s.Quick, from.Quick, -1, 16);
            Fill(s.Facet, from.Facet, 0, 2);
            Fill(s.FacetOpen, from.FacetOpen, 0, 3);
            Fill(s.PowerUse, from.PowerUse, 0, 1000000);
            Fill(s.PetXp, from.PetXp, 0, 10000000);
            Fill(s.HeartXp, from.HeartXp, 0, 10000000);
            s.Trials = Math.Max(0, from.Trials);
            s.Taught = from.Taught;
            s.Once = from.Once;
            for (int i = 0; from.TrialBest != null && i < Math.Min(s.TrialBest.Length, from.TrialBest.Length); i++)
                s.TrialBest[i] = from.TrialBest[i] > 0f && from.TrialBest[i] < 100000f ? from.TrialBest[i] : 0f;
            s.Fusions = Math.Max(0, from.Fusions);
            Fill(s.Answers, from.Answers, 0, 10000000);
            Fill(s.TrialMedal, from.TrialMedal, 0, 3);
            s.Ring = Math.Max(0, from.Ring);
            Fill(s.PlaceState, from.PlaceState, 0, 0xffff);
            s.PlaceTaught = from.PlaceTaught & 0xff;
            Fill(s.ObjOpen, from.ObjOpen, int.MinValue, int.MaxValue);
            s.NodeDay = Math.Max(0, from.NodeDay);
            s.Steles = from.Steles & 0x3fff;
            s.NodesCut = Limit(from.NodesCut, 0, 1000000);
            for (int i = 0; from.Shells != null && i < from.Shells.Count && s.Shells.Count < LootGauntletRules.MostInBag; i++)
            {
                LootGauntletSave shell = LootGauntletRules.Fixed(from.Shells[i]);
                if (shell != null) s.Shells.Add(shell);
            }
            Fill(s.Worn, from.Worn, 0, int.MaxValue);
            s.ShellSerial = Math.Max(0, from.ShellSerial);
            s.NamedFound = from.NamedFound & 0xfff;
            s.Artifacts = from.Artifacts & ArtifactRules.All;
            s.Artifact = Limit(from.Artifact, -1, ArtifactRules.Count - 1);
            s.ArtifactNew = Limit(from.ArtifactNew, -1, ArtifactRules.Count - 1);
            return s;
        }

        private static int Limit(int v, int least, int most) { return Math.Max(least, Math.Min(most, v)); }

        private static void Fill(int[] to, int[] from, int least, int most)
        {
            for (int i = 0; from != null && i < Math.Min(to.Length, from.Length); i++) to[i] = Limit(from[i], least, most);
        }
    }
}
