using System.Collections.Generic;

namespace NeonSyndicate
{
    /// <summary>
    /// The fourth skill tree, Crystal: one lane for each crystal family, five nodes deep. The first makes the family hit
    /// harder, then come its fast power, its movement or defence, its heavy power, and at the end a skill that changes how
    /// the family plays. The nodes carry no stats; the power code asks for their ranks (CrystalPowerRules). Free of the engine.
    /// </summary>
    public static class CrystalTree
    {
        public const int Tiers = 5, Lanes = 4;

        /// <summary>Points in the earlier tiers of this tree that open a tier. Small, so one family can be finished alone.</summary>
        public static readonly int[] TierPoints = { 0, 1, 3, 5, 8 };

        public const string EmberHeart = "crystal_ember_heart", TwinSuns = "crystal_ember_twin_suns", HotQuartz = "crystal_ember_hot_quartz", LongFire = "crystal_ember_long_fire", SecondSky = "crystal_ember_second_sky";
        public const string StormHeart = "crystal_storm_heart", ForkedLance = "crystal_storm_forked_lance", LiveWire = "crystal_storm_live_wire", LongCall = "crystal_storm_long_call", DoubleStep = "crystal_storm_double_step";
        public const string VoidHeart = "crystal_void_heart", FourthShard = "crystal_void_fourth_shard", ShortNight = "crystal_void_short_night", DeepWell = "crystal_void_deep_well", EventEdge = "crystal_void_event_edge";
        public const string GlassHeart = "crystal_glass_heart", FineEdge = "crystal_glass_fine_edge", ClearWater = "crystal_glass_clear_water", TallGarden = "crystal_glass_tall_garden", Through = "crystal_glass_through";

        /// <summary>Adds the twenty nodes to the skill list (SkillDb.All).</summary>
        public static void AddTo(List<SkillNode> l)
        {
            Lane(l, 0,
                EmberHeart, "Ember Heart", "Ember powers hit 6% harder per rank.",
                TwinSuns, "Twin Suns", "Sunbolt and Ember Chain recharge 20% faster per rank.",
                HotQuartz, "Hot Quartz", "While Quartz Ward holds, it burns every foe within 4 m of you.",
                LongFire, "Long Fire", "The burning crystals of Cinderfall stand 2 seconds longer per rank and reach 15% further.",
                SecondSky, "Second Sky", "Cinderfall brings a second, smaller crystal down on the same spot right after the first.");
            Lane(l, 1,
                StormHeart, "Storm Heart", "Storm powers hit 6% harder per rank.",
                ForkedLance, "Forked Lance", "Static Lance jumps on to one more foe near its target per rank.",
                LiveWire, "Live Wire", "Volt Dash goes 4 m further, and every foe on its line gives back 3 crystal energy (up to 15).",
                LongCall, "Long Call", "Roc Call costs 15% less per rank and comes back 20% sooner.",
                DoubleStep, "Double Step", "Volt Dash can be used twice in a row before it has to recharge.");
            Lane(l, 2,
                VoidHeart, "Void Heart", "Void powers hit 6% harder per rank.",
                FourthShard, "Fourth Shard", "Null Dart throws one more shard per rank.",
                ShortNight, "Short Night", "Mirage Step costs a quarter less and is ready 1 second sooner.",
                DeepWell, "Deep Well", "Brass Gravity Well crushes what it holds for 25 more damage per rank and recharges 15% faster.",
                EventEdge, "Event Edge", "Null Dart pulls more than twice as far, and every shard that hits gives back 2 crystal energy.");
            Lane(l, 3,
                GlassHeart, "Glass Heart", "Glass powers hit 6% harder per rank.",
                FineEdge, "Fine Edge", "Glass Needles throws one more needle per rank.",
                ClearWater, "Clear Water", "Canal Mend costs a quarter less and is ready 4 seconds sooner.",
                TallGarden, "Tall Garden", "Shardfall Garden grows 3 m longer per rank and cuts 15% deeper.",
                Through, "Through and Through", "Glass Needles fly on through every foe they hit.");
        }

        private static void Lane(List<SkillNode> l, int lane, string heart, string heartName, string heartText, string fast, string fastName, string fastText,
            string move, string moveName, string moveText, string heavy, string heavyName, string heavyText, string last, string lastName, string lastText)
        {
            Add(l, heart, 0, lane, heartName, 3, 1, heartText, null, false);
            Add(l, fast, 1, lane, fastName, 2, 1, fastText, heart, false);
            Add(l, move, 2, lane, moveName, 1, 2, moveText, fast, false);
            Add(l, heavy, 3, lane, heavyName, 2, 2, heavyText, move, false);
            Add(l, last, 4, lane, lastName, 1, 3, lastText, heavy, true);
        }

        private static void Add(List<SkillNode> l, string id, int tier, int lane, string name, int ranks, int cost, string text, string needs, bool signature)
        {
            l.Add(new SkillNode
            {
                Id = id, Name = name, Tree = SkillTreeId.Crystal, Tier = tier, Lane = lane, MaxRank = ranks, Cost = cost, Text = text,
                Prereqs = needs == null ? new string[0] : new[] { needs }, Signature = signature
            });
        }

        /// <summary>The learned ranks in the form the power rules take. A missing book reads as nothing learned.</summary>
        public static CrystalRanks Read(SkillBook b)
        {
            CrystalRanks r = new CrystalRanks();
            if (b == null) return r;
            r.EmberHeart = b.Rank(EmberHeart); r.TwinSuns = b.Rank(TwinSuns); r.HotQuartz = b.Rank(HotQuartz); r.LongFire = b.Rank(LongFire); r.SecondSky = b.Rank(SecondSky);
            r.StormHeart = b.Rank(StormHeart); r.ForkedLance = b.Rank(ForkedLance); r.LiveWire = b.Rank(LiveWire); r.LongCall = b.Rank(LongCall); r.DoubleStep = b.Rank(DoubleStep);
            r.VoidHeart = b.Rank(VoidHeart); r.FourthShard = b.Rank(FourthShard); r.ShortNight = b.Rank(ShortNight); r.DeepWell = b.Rank(DeepWell); r.EventEdge = b.Rank(EventEdge);
            r.GlassHeart = b.Rank(GlassHeart); r.FineEdge = b.Rank(FineEdge); r.ClearWater = b.Rank(ClearWater); r.TallGarden = b.Rank(TallGarden); r.Through = b.Rank(Through);
            return r;
        }
    }
}
