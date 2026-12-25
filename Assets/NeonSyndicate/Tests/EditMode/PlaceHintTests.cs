using System.Collections.Generic;
using NUnit.Framework;

namespace NeonSyndicate.Tests
{
    /// <summary>The help lines of the hidden places, and which thing a flying strike goes to.</summary>
    public sealed class PlaceHintTests
    {
        [Test]
        public void EveryStepOfEveryPlaceHasAShortLine()
        {
            HashSet<string> ways = new HashSet<string>();
            for (int id = 0; id < 6; id++)
                for (int beat = 1; beat <= 5; beat++)
                    for (int said = 0; said < PlaceHints.Most; said++)
                        foreach (bool leave in new[] { false, true })
                        {
                            string line = PlaceHints.Line((PlaceId)id, beat, said, leave);
                            Assert.IsNotEmpty(line, (PlaceId)id + " step " + beat);
                            Assert.LessOrEqual(line.Length, PlaceHints.Longest, line);
                            Assert.IsTrue(line.EndsWith("."), line);
                            if (beat < 3) ways.Add(line);
                        }
            Assert.AreEqual(24, ways.Count, "every way and every wheel is told in its own words");
        }

        [Test]
        public void NobodyIsToldAnythingBeforeOrAfterAVisitOrForEver()
        {
            Assert.IsEmpty(PlaceHints.Line(PlaceId.Kiln, 0, 0, false));
            Assert.IsEmpty(PlaceHints.Line(PlaceId.Kiln, 6, 0, false));
            Assert.IsEmpty(PlaceHints.Line(PlaceId.Kiln, 1, PlaceHints.Most, false));
            Assert.IsFalse(PlaceHints.Due(PlaceHints.First - 1f, 0));
            Assert.IsTrue(PlaceHints.Due(PlaceHints.First, 0));
            Assert.IsFalse(PlaceHints.Due(PlaceHints.First, 1), "the second line waits longer");
            Assert.IsTrue(PlaceHints.Due(PlaceHints.Again, 1));
            Assert.IsFalse(PlaceHints.Due(9999f, PlaceHints.Most));
        }

        [Test]
        public void TheLinesSpeakTheTruthAboutTheWheel()
        {
            Assert.AreEqual(WarFamily.Void, PlaceTideRules.Wakes(0), "Void wakes the Ember stone");
            string order = "";
            for (int i = 0; i < 4; i++) order += (i == 0 ? "" : ", ") + PlaceTideRules.StoneFamily(i);
            StringAssert.Contains(order, PlaceHints.Line(PlaceId.Tide, 2, 0, false));
            for (int i = 1; i < 4; i++) Assert.AreEqual(PlaceTideRules.StoneFamily(i - 1), PlaceTideRules.Wakes(i), "each stone wants the crystal of the one before it");
            Assert.IsTrue(GauntletRules.Beats(WarFamily.Storm) == WarFamily.Void);
        }

        [Test]
        public void OnesCountsWhatIsLit()
        {
            Assert.AreEqual(0, PlaceHints.Ones(0));
            Assert.AreEqual(4, PlaceHints.Ones(15));
            Assert.AreEqual(2, PlaceHints.Ones(9));
        }

        [Test]
        public void AStrikeGoesToWhatItIsAimedAt()
        {
            // He stands on a slab (meets 0) and strikes at a lock six metres away: the strike ends at the lock.
            float slab = WorldObjectTable.Order(5f, 1.2f, 0f), aimed = WorldObjectTable.Order(0.1f, 1.2f, 0.95f);
            Assert.Less(aimed, slab);
            // Two things at the end of the strike: the nearer one.
            Assert.Less(WorldObjectTable.Order(0.1f, 1.2f, 0.9f), WorldObjectTable.Order(0.8f, 1.2f, 0.2f));
            // Nothing at the end: the first on the way.
            Assert.Less(WorldObjectTable.Order(9f, 1.2f, 0.2f), WorldObjectTable.Order(4f, 1.2f, 0.6f));
        }
    }
}
