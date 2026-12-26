using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The four stages of a pet: what they need, what an old pet wakes as, and that a stage never goes back.</summary>
    public sealed class PetStageRulesTests
    {
        private static readonly string[] Kinds = { BondIds.QuartzGuide, BondIds.AshWarden, BondIds.StormSkimmer, BondIds.NeonJackal, BondIds.VioletWyvern };

        [Test]
        public void TheLevelsOfAStageAreEnoughToGrowIntoIt()
        {
            for (int s = PetStageRules.Junior; s <= PetStageRules.Master; s++)
                Assert.IsTrue(PetStageRules.Ready(s - 1, PetStageRules.PetLevelOf(s), PetStageRules.HeartLevelOf(s), PetStageRules.RankOf(s, BondIds.RankBonded)), PetStageRules.Word(s));
            Assert.AreEqual(BondIds.RankBonded, PetStageRules.RankOf(PetStageRules.Senior, BondIds.RankBonded), "only a master is awakened by its stage");
        }

        [Test]
        public void AStageNeedsWhatTheOwnerSaid()
        {
            Assert.IsFalse(PetStageRules.Ready(PetStageRules.Baby, 1, 5, BondIds.RankAwakened));
            Assert.IsTrue(PetStageRules.Ready(PetStageRules.Baby, 2, 1, BondIds.RankBonded));
            Assert.IsFalse(PetStageRules.Ready(PetStageRules.Junior, 4, 2, BondIds.RankAwakened));
            Assert.IsFalse(PetStageRules.Ready(PetStageRules.Junior, 3, 3, BondIds.RankAwakened));
            Assert.IsTrue(PetStageRules.Ready(PetStageRules.Junior, 4, 3, BondIds.RankBonded));
            Assert.IsFalse(PetStageRules.Ready(PetStageRules.Senior, 5, 5, BondIds.RankHarmonized));
            Assert.IsTrue(PetStageRules.Ready(PetStageRules.Senior, 4, 3, BondIds.RankAwakened));
            Assert.IsFalse(PetStageRules.Ready(PetStageRules.Master, 5, 5, BondIds.RankAwakened), "nothing comes after a master");
        }

        [Test]
        public void TheStoryMakesItReadyAtTheLatestAndAMasterComesBeforeTheMiddle()
        {
            Assert.Less(PetStageRules.StoryFrom(PetStageRules.Baby), PetStageRules.StoryFrom(PetStageRules.Junior));
            Assert.Less(PetStageRules.StoryFrom(PetStageRules.Junior), PetStageRules.StoryFrom(PetStageRules.Senior));
            Assert.LessOrEqual(PetStageRules.StoryFrom(PetStageRules.Senior), 6, "twelve missions: a master by the middle");
            for (int stage = 0; stage < PetStageRules.Master; stage++)
            {
                int from = PetStageRules.StoryFrom(stage);
                Assert.IsTrue(PetStageRules.Ready(stage, 1, 1, BondIds.RankBonded, 0, from));
                Assert.AreEqual("", PetStageRules.Missing(stage, 1, 1, BondIds.RankBonded, 0, from));
                Assert.IsFalse(PetStageRules.Ready(stage, 1, 1, BondIds.RankBonded, 0, from - 1));
                StringAssert.Contains("story mission", PetStageRules.Missing(stage, 1, 1, BondIds.RankBonded, 0, from - 1));
                StringAssert.DoesNotContain("story mission", PetStageRules.Missing(stage, 1, 1, BondIds.RankBonded, 0, -1));
            }
            Assert.IsFalse(PetStageRules.Ready(PetStageRules.Master, 5, 5, BondIds.RankAwakened, 999, 12));
        }

        [Test]
        public void WhatIsMissingIsEmptyExactlyWhenItIsReady()
        {
            for (int stage = 0; stage < PetStageRules.Master; stage++)
                for (int level = 1; level <= 5; level++)
                    for (int heart = 1; heart <= 5; heart++)
                        for (int rank = BondIds.RankBonded; rank <= BondIds.RankAwakened; rank++)
                            Assert.AreEqual(PetStageRules.Ready(stage, level, heart, rank), PetStageRules.Missing(stage, level, heart, rank).Length == 0, stage + " " + level + " " + heart + " " + rank);
            Assert.AreEqual("", PetStageRules.Missing(PetStageRules.Master, 1, 1, 1));
        }

        [Test]
        public void AnOldPetWakesAsAJuniorOrASeniorAndNeverAsAMaster()
        {
            for (int rank = 0; rank <= BondIds.RankAwakened; rank++)
                for (int level = 1; level <= 5; level++)
                    Assert.AreEqual(rank == BondIds.RankAwakened && level == 5 ? PetStageRules.Senior : PetStageRules.Junior, PetStageRules.Wakes(rank, level), rank + " " + level);
        }

        [Test]
        public void AStageNeverGoesBack()
        {
            for (int now = 0; now < PetStageRules.Count; now++)
                for (int to = 0; to < PetStageRules.Count; to++)
                    Assert.GreaterOrEqual(PetStageRules.Grown(now, to), now);
            Assert.AreEqual(PetStageRules.Master, PetStageRules.Grown(PetStageRules.Baby, 9));
        }

        [Test]
        public void EachStageIsStrongerWiderAndBiggerThanTheOneBefore()
        {
            for (int s = 1; s < PetStageRules.Count; s++)
            {
                Assert.Greater(PetStageRules.Power(s), PetStageRules.Power(s - 1));
                Assert.Greater(PetStageRules.Reach(s), PetStageRules.Reach(s - 1));
                Assert.Greater(PetStageRules.Height(s), PetStageRules.Height(s - 1));
                Assert.Greater(PetStageRules.HalfWidth(s), PetStageRules.HalfWidth(s - 1));
                Assert.Greater(PetStageRules.Beside(s), PetStageRules.Beside(s - 1));
                Assert.GreaterOrEqual(PetStageRules.Health(s), PetStageRules.Health(s - 1));
            }
            Assert.IsFalse(PetStageRules.CanBeHurt(PetStageRules.Baby));
            Assert.IsFalse(PetStageRules.Partner(PetStageRules.Baby));
            Assert.IsTrue(PetStageRules.Partner(PetStageRules.Junior));
            Assert.IsFalse(PetStageRules.Folds(PetStageRules.Junior));
            Assert.IsTrue(PetStageRules.Folds(PetStageRules.Senior) && PetStageRules.Carries(PetStageRules.Senior));
        }

        [Test]
        public void OnlyAMasterWithAFullBarIsUnleashedAndOnlyItsOwnCrystalGainsNearIt()
        {
            Assert.IsFalse(PetStageRules.CanUnleash(PetStageRules.Senior, 1f));
            Assert.IsFalse(PetStageRules.CanUnleash(PetStageRules.Master, 0.9f));
            Assert.IsTrue(PetStageRules.CanUnleash(PetStageRules.Master, 1f));
            Assert.AreEqual(PetStageRules.MasterWorth, PetStageRules.NearMaster(PetStageRules.Master, true, 5f));
            Assert.AreEqual(1f, PetStageRules.NearMaster(PetStageRules.Master, false, 5f));
            Assert.AreEqual(1f, PetStageRules.NearMaster(PetStageRules.Master, true, 30f));
            Assert.AreEqual(1f, PetStageRules.NearMaster(PetStageRules.Senior, true, 5f));
        }

        [Test]
        public void ASaveKeepsTheStageAndAnOldOneIsDecidedOnce()
        {
            BondSave d = new BondSave();
            bool made;
            CompanionRecord r = BondRoster.Grant(d, BondIds.QuartzGuide, "Glint", "test", BondIds.RankBonded, out made);
            Assert.IsTrue(made);
            Assert.AreEqual(PetStageRules.Baby, r.Stage, "a new pet is a baby");
            r.Stage = PetStageRules.Senior;
            Assert.AreEqual(PetStageRules.Senior, BondRoster.CopyForSave(d).Companions[0].Stage);
            Assert.AreEqual(PetStageRules.Unknown, new CompanionRecord().Stage, "a record without the field is not known yet");
            r.Stage = PetStageRules.Unknown;
            r.Rank = BondIds.RankAwakened;
            BondRoster.Normalize(d);
            Assert.AreEqual(PetStageRules.Unknown, r.Stage, "the pet level is not known to the list, so it waits");
            Assert.AreEqual(1, BondRoster.WakeStages(d, k => 5));
            Assert.AreEqual(PetStageRules.Senior, r.Stage);
            Assert.AreEqual(0, BondRoster.WakeStages(d, k => 1), "decided once");
            Assert.AreEqual(PetStageRules.Senior, r.Stage);
        }

        [Test]
        public void TheSameAnimalGrowsUp()
        {
            foreach (string kind in Kinds)
            {
                float last = 0f, head = 99f;
                CreatureBody small = null;
                for (int s = 0; s < PetStageLooks.Count; s++)
                {
                    CreatureLook k = PetStageLooks.For(kind, 11, s);
                    CreatureBody b = CreatureBuilder.Build(k, 0);
                    Assert.Greater(b.Height, last * 1.3f, kind + " stage " + s + " is clearly taller");
                    float share = k.HeadSize * k.Scale / b.Height;
                    Assert.LessOrEqual(share, head * 1.05f, kind + " stage " + s + " has a smaller head for its size");
                    if (small != null) CollectionAssert.AreEqual(new List<string>(small.Skeleton.Names), new List<string>(b.Skeleton.Names), kind + " keeps its bones");
                    last = b.Height;
                    head = share;
                    small = b;
                }
            }
        }

        [Test]
        public void ABabyPlaysBeforeHimWhereTheCameraSeesIt()
        {
            Vector3 feet = new Vector3(3f, 1f, -2f);
            for (int a = 0; a < 360; a += 45)
            {
                Vector3 f = new Vector3(Mathf.Sin(a * Mathf.Deg2Rad), 0f, Mathf.Cos(a * Mathf.Deg2Rad)), right = new Vector3(f.z, 0f, -f.x);
                foreach (int side in new[] { -1, 1 })
                {
                    Vector3 d = PetStageRules.BabySpot(feet, f * 3f + Vector3.up, side) - feet;
                    Assert.AreEqual(0f, d.y, 0.001f, "on his floor");
                    Assert.AreEqual(PetStageRules.BabyAhead, Vector3.Dot(d, f), 0.001f, "before him");
                    Assert.AreEqual(side * PetStageRules.BabyAside, Vector3.Dot(d, right), 0.001f, "on its side");
                }
            }
            // The camera stands about three and a half metres behind him and sees the ground from two metres before him on.
            Assert.GreaterOrEqual(PetStageRules.BabyAhead, 2f);
            Assert.LessOrEqual(PetStageRules.BabyAhead, 3.5f, "near enough to belong to him");
            Assert.Greater(PetStageRules.BabyAside, PetStageRules.HalfWidth(PetStageRules.Baby) + 0.45f, "never in his way");
            foreach (string pet in new[] { BondIds.QuartzGuide, BondIds.AshWarden, BondIds.StormSkimmer, BondIds.NeonJackal, BondIds.VioletWyvern })
                Assert.Less(PetStageRules.BodyHeight(pet, PetStageRules.Baby) * PetStageRules.BabyOnGround, PetStageRules.BodyHeight(pet, PetStageRules.Junior) * 0.6f, pet + ": still clearly a baby");
            for (int s = PetStageRules.Junior; s <= PetStageRules.Master; s++) Assert.Greater(PetStageRules.Ring(s), PetStageRules.Ring(s - 1), "the ring grows with it");
        }

        [Test]
        public void OnlyTheDarkBabiesWearAYoungCoat()
        {
            // Hide and belly of the three dark babies change, their crystals, eyes, wings and claws do not.
            foreach (string pet in new[] { BondIds.AshWarden, BondIds.NeonJackal, BondIds.VioletWyvern })
            {
                for (int part = 0; part < 8; part++)
                    for (int surface = 0; surface < 19; surface++)
                    {
                        int tint = PetCoat.Tint("pet_" + pet + "_s0", part, surface, 0);
                        bool coat = part < 2 && surface >= 1 && surface <= 6;
                        Assert.AreEqual(coat, tint != 0, pet + " part " + part + " surface " + surface);
                        Assert.Less(tint, PetCoat.Count, "the shader knows no more hide colours");
                    }
                Assert.AreEqual(15, PetCoat.Tint("pet_" + pet + "_s0", 0, 2, 15), "a colour set in Blender stays");
                foreach (string grown in new[] { "_s1", "_s2", "_s3", "_sire" }) Assert.AreEqual(0, PetCoat.Tint("pet_" + pet + grown, 0, 2, 0), pet + grown);
            }
            foreach (string pet in new[] { BondIds.QuartzGuide, BondIds.StormSkimmer }) Assert.AreEqual(0, PetCoat.Tint("pet_" + pet + "_s0", 0, 1, 0), pet);
        }
    }
}
