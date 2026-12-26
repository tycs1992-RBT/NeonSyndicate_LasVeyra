using NUnit.Framework;

namespace NeonSyndicate.Tests
{
    /// <summary>The numbers of the pet as a partner: levels, its own attacks, the tag move, stepping in, getting up, the Bond Form.</summary>
    public sealed class PetBattleRulesTests
    {
        private static readonly string[] Pets = { BondIds.QuartzGuide, BondIds.AshWarden, BondIds.StormSkimmer, BondIds.NeonJackal, BondIds.VioletWyvern };

        [Test]
        public void EveryPetHasItsOwnPlaceForExperience()
        {
            for (int i = 0; i < Pets.Length; i++) Assert.That(PetBattleRules.Index(Pets[i]), Is.EqualTo(i));
            Assert.That(PetBattleRules.Index("glass_mite"), Is.EqualTo(-1));
            Assert.That(Pets.Length, Is.LessThanOrEqualTo(new BattleSave().PetXp.Length));
        }

        [Test]
        public void LevelsRiseFromOneToFiveAndNeverFall()
        {
            int pet = 1, heart = 1;
            for (int xp = 0; xp <= 2000; xp += 5)
            {
                Assert.That(PetBattleRules.PetLevel(xp), Is.InRange(pet, PetBattleRules.MostLevel));
                Assert.That(PetBattleRules.HeartLevel(xp), Is.InRange(heart, PetBattleRules.MostLevel));
                Assert.That(PetBattleRules.PetProgress(xp), Is.InRange(0f, 1f));
                Assert.That(PetBattleRules.HeartProgress(xp), Is.InRange(0f, 1f));
                pet = PetBattleRules.PetLevel(xp);
                heart = PetBattleRules.HeartLevel(xp);
            }
            Assert.That(PetBattleRules.PetLevel(0), Is.EqualTo(1));
            for (int level = 1; level <= PetBattleRules.MostLevel; level++)
            {
                Assert.That(PetBattleRules.PetLevel(PetBattleRules.PetXpAt(level)), Is.EqualTo(level));
                Assert.That(PetBattleRules.HeartLevel(PetBattleRules.HeartXpAt(level)), Is.EqualTo(level));
            }
            Assert.That(pet, Is.EqualTo(5));
            Assert.That(heart, Is.EqualTo(5));
            Assert.That(PetBattleRules.PetProgress(2000), Is.EqualTo(1f));
        }

        [Test]
        public void EachLevelMakesItBetter()
        {
            for (int l = 1; l < PetBattleRules.MostLevel; l++)
            {
                Assert.That(PetBattleRules.Pause(l + 1, 1), Is.LessThan(PetBattleRules.Pause(l, 1)));
                Assert.That(PetBattleRules.PetPower(l + 1), Is.GreaterThan(PetBattleRules.PetPower(l)));
                Assert.That(PetBattleRules.HeartPower(l + 1), Is.GreaterThan(PetBattleRules.HeartPower(l)));
                Assert.That(PetBattleRules.HeartReach(l + 1), Is.GreaterThan(PetBattleRules.HeartReach(l)));
                Assert.That(PetBattleRules.StormHops(l + 1), Is.GreaterThanOrEqualTo(PetBattleRules.StormHops(l)));
                Assert.That(PetBattleRules.Lances(l + 1), Is.GreaterThanOrEqualTo(PetBattleRules.Lances(l)));
                foreach (string pet in Pets)
                    Assert.That(PetBattleRules.TagCooldown(pet, BondIds.RankBonded, l + 1), Is.LessThanOrEqualTo(PetBattleRules.TagCooldown(pet, BondIds.RankBonded, l)));
            }
            Assert.That(PetBattleRules.Pause(5, 1), Is.GreaterThan(1.2f));
            Assert.That(PetBattleRules.StormHops(5), Is.EqualTo(3));
        }

        [Test]
        public void ThePlayerSetsHisOwnMarkOffFirst()
        {
            Assert.That(PetBattleRules.TakesMark(false, 0.5f, false, 99f), Is.False, "fresh");
            Assert.That(PetBattleRules.TakesMark(false, PetBattleRules.HeroFirst + 0.1f, false, 99f), Is.True);
            Assert.That(PetBattleRules.TakesMark(true, 9f, false, 99f), Is.False, "its own crystal");
            Assert.That(PetBattleRules.TakesMark(false, 9f, true, 99f), Is.False, "spent");
            Assert.That(PetBattleRules.TakesMark(false, 9f, false, 1f), Is.False, "too soon after the last one");
            Assert.That(PetBattleRules.HeroFirst, Is.LessThan(MarkRules.SwapWindow));
        }

        [Test]
        public void AHigherBondShortensTheRests()
        {
            float last = 999f;
            for (int rank = BondIds.RankBonded; rank <= BondIds.RankAwakened; rank++)
            {
                Assert.That(PetBattleRules.StepInCooldown(rank), Is.LessThan(last));
                last = PetBattleRules.StepInCooldown(rank);
                foreach (string pet in Pets) Assert.That(PetBattleRules.TagCooldown(pet, rank, 1), Is.InRange(5f, 14f));
            }
        }

        [Test]
        public void ItStepsInOnlyForABlowThatMatters()
        {
            Assert.That(PetBattleRules.WorthStepping(false, false, 8f, 100f), Is.False);
            Assert.That(PetBattleRules.WorthStepping(true, false, 8f, 100f), Is.True, "throws him down");
            Assert.That(PetBattleRules.WorthStepping(false, true, 20f, 100f), Is.True, "heavy");
            Assert.That(PetBattleRules.WorthStepping(false, false, 12f, 15f), Is.True, "nearly the last");
        }

        [Test]
        public void EveryPetHasATagMoveAndAForm()
        {
            foreach (string pet in Pets)
            {
                Assert.That(PetBattleRules.TagName(pet), Is.Not.Empty);
                Assert.That(PetBattleRules.TagText(pet).Length, Is.InRange(20, 130));
                Assert.That(PetBattleRules.FormOf(pet), Is.InRange(0, PetBattleRules.FormNames.Length - 1));
                Assert.That(PetBattleRules.OwnDamage(pet), Is.InRange(8f, 20f));
            }
            Assert.That(PetBattleRules.FormOf(BondIds.QuartzGuide), Is.EqualTo(0));
            Assert.That(PetBattleRules.FormOf(BondIds.AshWarden), Is.EqualTo(1));
            Assert.That(PetBattleRules.FormOf(BondIds.StormSkimmer), Is.EqualTo(2));
            Assert.That(PetBattleRules.FormSeconds, Is.EqualTo(15f));
            Assert.That(PetBattleRules.FormTexts.Length, Is.EqualTo(PetBattleRules.FormNames.Length));
        }

        [Test]
        public void AFallenPetGetsUpDuringTheFight()
        {
            CompanionRecord r = new CompanionRecord { Uid = 1, Archetype = BondIds.QuartzGuide, State = (int)CompanionState.Following };
            Assert.That(BondRules.Hurt(r, 9999f, 100f), Is.True);
            Assert.That(r.RecoverIn, Is.LessThanOrEqualTo(20f));
            Assert.That(BondRules.TickTimers(r, r.RecoverIn + 0.1f), Is.True);
            Assert.That(r.State, Is.EqualTo((int)CompanionState.Following));
            Assert.That(r.Health01, Is.GreaterThanOrEqualTo(0.5f));
        }
    }
}
