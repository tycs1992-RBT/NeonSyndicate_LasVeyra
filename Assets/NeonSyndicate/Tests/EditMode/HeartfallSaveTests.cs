using NUnit.Framework;

namespace NeonSyndicate.Tests
{
    /// <summary>What a playthrough keeps of its Heartfalls: old saves, won tiers, the petals of Heartglass.</summary>
    public sealed class HeartfallSaveTests
    {
        [Test]
        public void AnOldSaveWithoutTheBlockStartsAtTierOne()
        {
            HeartfallSave s = HeartfallSave.Fixed(null);
            Assert.AreEqual(HeartfallRules.Tiers, s.Wins.Length);
            Assert.AreEqual(HeartfallRules.Tiers, s.Best.Length);
            Assert.AreEqual(0, s.Highest);
            Assert.AreEqual(0, s.Facets);
            Assert.IsFalse(s.Told);
            Assert.IsTrue(HeartfallRules.Open(1, s.Highest));
            Assert.IsFalse(HeartfallRules.Open(2, s.Highest));
        }

        [Test]
        public void AWonTierOpensTheNextAndNoOther()
        {
            HeartfallSave s = new HeartfallSave();
            for (int t = 1; t <= HeartfallRules.Tiers; t++)
            {
                s.Wins[t - 1] = 1;
                Assert.AreEqual(t, s.Highest);
                for (int k = 1; k <= HeartfallRules.Tiers; k++) Assert.AreEqual(k <= t + 1, HeartfallRules.Open(k, s.Highest), "tier " + k + " after winning " + t);
            }
        }

        [Test]
        public void ListsOfAnotherLengthAndWrongNumbersArePutRight()
        {
            HeartfallSave odd = new HeartfallSave { Wins = new[] { 2, -5 }, Best = null, Glass = 0xff, Begun = -3, Lost = 4, Echoes = 9, Told = true };
            HeartfallSave s = HeartfallSave.Fixed(odd);
            Assert.AreEqual(new[] { 2, 0, 0, 0, 0 }, s.Wins);
            Assert.AreEqual(new int[HeartfallRules.Tiers], s.Best);
            Assert.AreEqual(5, s.Facets);
            Assert.AreEqual(0, s.Begun);
            Assert.AreEqual(4, s.Lost);
            Assert.AreEqual(HeartfallRules.MostFighters - 1, s.Echoes);
            Assert.IsTrue(s.Told);
            HeartfallSave far = new HeartfallSave { Wins = new[] { 1, 1, 1, 1, 1, 1, 1 } };
            Assert.AreEqual(HeartfallRules.Tiers, HeartfallSave.Fixed(far).Wins.Length);
        }

        [Test]
        public void FivePetalsMakeTheHeartWhole()
        {
            HeartfallSave s = new HeartfallSave();
            for (int i = 0; i < 5; i++)
            {
                Assert.IsFalse(s.Has(i));
                Assert.IsFalse(s.Whole);
                s.Glass |= 1 << i;
                Assert.IsTrue(s.Has(i));
                Assert.AreEqual(i + 1, s.Facets);
            }
            Assert.IsTrue(s.Whole);
        }

        [Test]
        public void ACopyDoesNotShareItsListsWithTheSave()
        {
            HeartfallSave a = new HeartfallSave(), b = HeartfallSave.Fixed(a);
            a.Wins[0] = 3;
            a.Best[0] = 700;
            Assert.AreEqual(0, b.Wins[0]);
            Assert.AreEqual(0, b.Best[0]);
        }
    }
}
