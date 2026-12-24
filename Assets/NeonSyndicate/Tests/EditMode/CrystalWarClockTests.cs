using System.Collections.Generic;
using NUnit.Framework;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The War Clock (WarClockRules), the Strains (StrainRules), the families and the seeded random source: attack timing
    /// and its two hour announcement, the start gates, the 25 percent loss cap, tribute per day with a cap, the ruins and
    /// the seven day rebuild, all eight Strain ids reserved and at work, and the Strain numbers.
    /// Engine-free; Unity NOT RUN here.
    /// </summary>
    public sealed class CrystalWarClockTests
    {
        [Test]
        public void TheCounterattackComesLaterAndIsAnnouncedTwoHoursAhead()
        {
            for (int i = 0; i < 200; i++)
            {
                float at = WarClockRules.FirstAttackAt(50f, new WarRandom(i));
                Assert.That(at, Is.InRange(50f + WarClockRules.FirstAttackMinHours, 50f + WarClockRules.FirstAttackMaxHours));
                Assert.That(at - WarClockRules.AnnounceAt(at), Is.EqualTo(2f).Within(1e-4f));
            }
            Assert.That(WarClockRules.FirstAttackAt(0f, null), Is.EqualTo(WarClockRules.FirstAttackMinHours));
        }

        [Test]
        public void AnAttackStartsOnlyWhenNothingForbidsIt()
        {
            Assert.That(WarClockRules.MayStart(10f, 10f, false, false, -1f), Is.True);
            Assert.That(WarClockRules.MayStart(9.9f, 10f, false, false, -1f), Is.False, "not yet");
            Assert.That(WarClockRules.MayStart(11f, 10f, true, false, -1f), Is.False, "story mission");
            Assert.That(WarClockRules.MayStart(11f, 10f, false, true, -1f), Is.False, "another siege");
            Assert.That(WarClockRules.MayStart(11f, 10f, false, false, 12f), Is.False, "aftershock ward");
            Assert.That(WarClockRules.MayStart(11f, -1f, false, false, -1f), Is.False, "no attack planned");
            Assert.That(WarClockRules.Postponed(7f), Is.EqualTo(7f + WarClockRules.PostponeHours));
        }

        [Test]
        public void ALossTakesAtMostAQuarterOfTheStoredTribute()
        {
            Assert.That(WarClockRules.LossCap, Is.EqualTo(0.25f));
            Assert.That(WarClockRules.LossDays(2f), Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(WarClockRules.LossDays(10f), Is.EqualTo(0.75f).Within(1e-5f), "never more than a quarter of the capped store");
            Assert.That(WarClockRules.LossDays(-3f), Is.EqualTo(0f));
            Assert.That(WarClockRules.LossDays(float.NaN), Is.EqualTo(0f));
        }

        [Test]
        public void TributePilesUpPerDayToItsCap()
        {
            Assert.That(WarClockRules.Accrue(0f, 24f), Is.EqualTo(1f).Within(1e-5f));
            Assert.That(WarClockRules.Accrue(2.5f, 24f), Is.EqualTo(WarClockRules.TributeCapDays).Within(1e-5f));
            Assert.That(WarClockRules.Accrue(1f, -5f), Is.EqualTo(1f));
            Assert.That(WarClockRules.Accrue(1f, float.PositiveInfinity), Is.EqualTo(1f));
            Assert.That(WarClockRules.Money(1.5f, 400), Is.EqualTo(600));
            Assert.That(WarClockRules.Money(9f, 400), Is.EqualTo(1200), "capped at three days");
            Assert.That(WarClockRules.Material(2.9f, 2), Is.EqualTo(5));
            Assert.That(WarClockRules.Material(2f, 0), Is.EqualTo(0));
        }

        [Test]
        public void AShatteredKeepRuinsForADayAndStandsAgainAfterSeven()
        {
            Assert.That(WarClockRules.RuinEnds(30f), Is.EqualTo(54f));
            Assert.That(WarClockRules.RebuildEnds(30f), Is.EqualTo(30f + 168f));
            Assert.That(WarClockRules.AftershockHours, Is.EqualTo(24f));
        }

        [Test]
        public void AbsoluteHoursCountFromTheFirstDay()
        {
            Assert.That(WarClockRules.AbsoluteHours(1, 15.5f), Is.EqualTo(15.5f));
            Assert.That(WarClockRules.AbsoluteHours(3, 2f), Is.EqualTo(50f));
            Assert.That(WarClockRules.AbsoluteHours(0, 30f), Is.EqualTo(24f), "a broken clock is clamped");
            Assert.That(WarClockRules.AbsoluteHours(2, float.NaN), Is.EqualTo(24f));
        }

        [Test]
        public void AllSixteenStrainIdsAreReservedAndAllAct()
        {
            Assert.That(StrainRules.All.Length, Is.EqualTo(16));
            Assert.That(new HashSet<string>(StrainRules.All).Count, Is.EqualTo(16));
            Assert.That(StrainRules.All, Is.EqualTo(new[]
                {
                    "chainflare", "overclock", "event_horizon", "mirrorskin", "flarequartz", "twin_roc", "afterimage", "tidemend",
                    "cinder_ring", "crosscurrent", "fallstone", "glass_twin", "kilnburst", "splitbolt", "third_toll", "kinlight"
                }), "saves store these ids: never rename or reorder");
            int implemented = 0;
            int[] perFamily = new int[4];
            foreach (string id in StrainRules.All)
            {
                Assert.That(KeepCatalog.SafeId(id), Is.True, id);
                if (StrainRules.Implemented(id)) implemented++;
                perFamily[(int)StrainRules.FamilyOf(id)]++;
                string name = StrainRules.NameOf(id), text = StrainRules.Describe(id);
                Assert.That(name, Is.Not.Empty);
                Assert.That(text, Is.Not.Empty);
                Assert.That(name.IndexOf('\u2014') < 0 && name.IndexOf('\u2013') < 0 && text.IndexOf('\u2014') < 0 && text.IndexOf('\u2013') < 0, Is.True);
            }
            Assert.That(implemented, Is.EqualTo(16));
            Assert.That(perFamily, Is.EqualTo(new[] { 4, 4, 4, 4 }), "four Strains per family");
            Assert.That(StrainRules.Implemented(StrainRules.Chainflare) && StrainRules.Implemented(StrainRules.Overclock) && StrainRules.Implemented(StrainRules.EventHorizon), Is.True);
            Assert.That(StrainRules.IsKnown("chainflare_two"), Is.False);
            Assert.That(StrainRules.SocketCount, Is.EqualTo(2));
        }

        [Test]
        public void AStrainFiresOnlyOnItsOwnFamilysMark()
        {
            Assert.That(StrainRules.Triggers(StrainRules.Chainflare, WarFamily.Ember), Is.True);
            Assert.That(StrainRules.Triggers(StrainRules.Chainflare, WarFamily.Storm), Is.False);
            Assert.That(StrainRules.Triggers(StrainRules.Overclock, WarFamily.Storm), Is.True);
            Assert.That(StrainRules.Triggers(StrainRules.EventHorizon, WarFamily.Void), Is.True);
            Assert.That(StrainRules.Triggers(StrainRules.Mirrorskin, WarFamily.Glass), Is.False, "its power calls it, a burst does not");
        }

        [Test]
        public void TheStrainNumbersHoldTheirPromises()
        {
            Assert.That(StrainRules.OverclockEnergy(100f), Is.EqualTo(30f).Within(1e-4f));
            Assert.That(StrainRules.OverclockEnergy(-5f), Is.EqualTo(0f));
            Assert.That(StrainRules.ChainflareTargets, Is.EqualTo(2));
            Assert.That(StrainRules.HorizonSeconds, Is.EqualTo(3f));
            Assert.That(StrainRules.HorizonPull(StrainRules.HorizonCoreRadius * 0.5f), Is.EqualTo(0f), "inside the core: no pull");
            Assert.That(StrainRules.HorizonPull(StrainRules.HorizonRadius + 0.1f), Is.EqualTo(0f), "beyond the reach: no pull");
            float previous = 0f;
            for (float r = StrainRules.HorizonCoreRadius + 0.2f; r <= StrainRules.HorizonRadius; r += 0.5f)
            {
                float pull = StrainRules.HorizonPull(r);
                Assert.That(pull, Is.GreaterThan(previous), "stronger further out, so the whole circle closes together");
                Assert.That(pull, Is.LessThanOrEqualTo(StrainRules.HorizonPullSpeed));
                previous = pull;
            }
        }

        [Test]
        public void TheFamiliesKeepTheirMarksAndElements()
        {
            Assert.That(WarFamilies.MarkName(WarFamily.Ember), Is.EqualTo("Kindled"));
            Assert.That(WarFamilies.MarkName(WarFamily.Storm), Is.EqualTo("Stormlit"));
            Assert.That(WarFamilies.MarkName(WarFamily.Void), Is.EqualTo("Unmoored"));
            Assert.That(WarFamilies.MarkName(WarFamily.Glass), Is.EqualTo("Glassbound"));
            Assert.That(WarFamilies.ElementName(WarFamily.Storm), Is.EqualTo("Volt"));
            Assert.That(WarFamilies.ElementName(WarFamily.Glass), Is.EqualTo("Frost"));
            WarFamily f;
            Assert.That(WarFamilies.TryParse("Void", out f) && f == WarFamily.Void, Is.True);
            Assert.That(WarFamilies.TryParse("void", out f), Is.False, "exact names only");
        }

        [Test]
        public void TheSeededRandomRepeatsAndStaysInRange()
        {
            WarRandom a = WarRandom.For(61724, 2, 5), b = WarRandom.For(61724, 2, 5), c = WarRandom.For(61724, 3, 5);
            bool differs = false;
            for (int i = 0; i < 500; i++)
            {
                float x = a.Value(), y = b.Value(), z = c.Value();
                Assert.That(x, Is.EqualTo(y));
                Assert.That(x, Is.InRange(0f, 0.99999994f));
                if (x != z) differs = true;
                int k = a.Range(3, 7);
                Assert.That(k, Is.InRange(3, 6));
                b.Range(3, 7);
            }
            Assert.That(differs, Is.True, "another stream gives other numbers");
            Assert.That(new WarRandom(0).NextUInt(), Is.Not.EqualTo(0u));
            Assert.That(a.Range(5, 5), Is.EqualTo(5));
        }
    }
}
