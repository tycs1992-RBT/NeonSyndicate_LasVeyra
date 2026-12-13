using NUnit.Framework;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// Which socketed Strain a Resonance Burst fires: every mark belongs to exactly one war family, and each Strain of
    /// this sprint fires only on its own family's mark (Chainflare on Kindled, Overclock on Stormlit, Event Horizon on
    /// Unmoored). Runs in Unity's Test Runner (it reads the runtime war system); Unity NOT RUN here.
    /// </summary>
    public sealed class CrystalWarStrainTriggerTests
    {
        [Test]
        public void EveryMarkBelongsToOneFamily()
        {
            WarFamily f;
            Assert.That(CrystalWarSystem.FamilyOfMark(ResonanceState.Kindled, out f) && f == WarFamily.Ember, Is.True);
            Assert.That(CrystalWarSystem.FamilyOfMark(ResonanceState.Stormlit, out f) && f == WarFamily.Storm, Is.True);
            Assert.That(CrystalWarSystem.FamilyOfMark(ResonanceState.Unmoored, out f) && f == WarFamily.Void, Is.True);
            Assert.That(CrystalWarSystem.FamilyOfMark(ResonanceState.Glassbound, out f) && f == WarFamily.Glass, Is.True);
            Assert.That(CrystalWarSystem.FamilyOfMark(ResonanceState.None, out f), Is.False, "no mark, no Strain");
        }

        [Test]
        public void EachStrainFiresOnlyOnItsOwnMark()
        {
            ResonanceState[] marks = { ResonanceState.Kindled, ResonanceState.Stormlit, ResonanceState.Unmoored, ResonanceState.Glassbound };
            string[] expected = { StrainRules.Chainflare, StrainRules.Overclock, StrainRules.EventHorizon, null };
            for (int m = 0; m < marks.Length; m++)
            {
                WarFamily f;
                Assert.That(CrystalWarSystem.FamilyOfMark(marks[m], out f), Is.True);
                foreach (string strain in new[] { StrainRules.Chainflare, StrainRules.Overclock, StrainRules.EventHorizon })
                    Assert.That(StrainRules.Triggers(strain, f), Is.EqualTo(strain == expected[m]), strain + " on " + marks[m]);
            }
        }
    }
}
