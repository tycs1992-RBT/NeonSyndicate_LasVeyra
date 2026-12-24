using NUnit.Framework;

namespace NeonSyndicate.Tests
{
    /// <summary>Fable F4: the last words of the crime city are gone from what the player reads, and the icon ids of the pages stay inside their kinds.</summary>
    public class LookScreenWordsTests
    {
        [Test]
        public void OldCityWordsAreSwappedWhereTheyAreShown()
        {
            Assert.That(LookWords.Shown("Street races are marked with a white F. Drive into the marker to race Nico's crew."), Does.Not.Contain("Street race").And.Not.Contain("Drive"));
            Assert.That(LookWords.Shown("Bike is ugly, loud, and probably stolen already. Perfect."), Does.Not.Contain("stolen"));
            Assert.That(LookWords.Shown("A payphone is ringing"), Does.Not.Contain("payphone"));
            Assert.That(LookWords.Shown("Lose the police."), Is.EqualTo("Lose the wardens."));
            Assert.That(LookWords.Shown("There's a helicopter on its way."), Does.Contain("lantern construct"));
            Assert.That(LookWords.Shown("Police Scanner"), Is.EqualTo("Warden Horn"), "the older swaps still win");
            Assert.That(LookWords.Shown("Luma"), Is.EqualTo("Luma"));
        }

        [Test]
        public void TheRaceHasOneNameEverywhere()
        {
            Assert.That(Activities.RaceWord, Does.Not.Contain("Street"));
            Assert.That(LookWords.Shown(Activities.RaceWord + ": Strip Sprint"), Is.EqualTo(Activities.RaceWord + ": Strip Sprint"), "the new name is not swapped again");
        }

        [Test]
        public void EveryFacetAndStrainOfThePagesHasItsOwnIcon()
        {
            // PageIcons asks for Facet power * 2 + facet - 1 and for a Strain by its place in StrainRules.All.
            Assert.That(IconGlyphs.Count(IconKind.Facet), Is.EqualTo(FacetRules.Count));
            Assert.That(IconGlyphs.Count(IconKind.Strain), Is.EqualTo(StrainRules.All.Length));
            Assert.That(IconGlyphs.Count(IconKind.Power) * FacetRules.PerPower, Is.EqualTo(FacetRules.Count));
            Assert.That(IconGlyphs.Count(IconKind.Form), Is.EqualTo(GauntletRules.Forms));
            Assert.That(IconGlyphs.Count(IconKind.Answer), Is.EqualTo((int)BattleAnswer.Clash));
            for (int i = 0; i < StrainRules.All.Length; i++)
                Assert.That(IconGlyphs.FamilyOf(IconKind.Strain, i), Is.EqualTo((int)StrainRules.FamilyOf(StrainRules.All[i])), StrainRules.All[i]);
        }
    }
}
