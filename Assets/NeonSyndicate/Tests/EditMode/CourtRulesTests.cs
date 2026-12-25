using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The carved things of the squares and the cacti: sizes that fit their old collision, and water that lands where water is.</summary>
    public sealed class CourtRulesTests
    {
        [Test]
        public void ACactusKeepsTheHeightOfItsSpot()
        {
            int[] seen = new int[CourtRules.Cacti.Length];
            for (int i = -3000; i < 3000; i++)
            {
                int seed = i * 7919 + 13;
                float size;
                int kind = CourtRules.Cactus(seed, out size);
                seen[kind]++;
                Assert.That(CourtRules.CactusHeight(seed), Is.InRange(2.5f, 5.4f));
                Assert.AreEqual(CourtRules.CactusHeight(seed), CourtRules.CactusHigh[kind] * size, 0.001f);
                Assert.That(size, Is.InRange(0.62f, 1.37f), "seed " + seed);
            }
            for (int k = 0; k < seen.Length; k++) Assert.Greater(seen[k], 200, CourtRules.Cacti[k]);
        }

        [Test]
        public void TheWaterFallsIntoTheBowlBelow()
        {
            CourtJet[] jets = CourtRules.Jets();
            Assert.AreEqual(12, jets.Length);
            for (int i = 0; i < jets.Length; i++)
            {
                CourtJet j = jets[i];
                bool low = i < 8;
                Vector3 end = j.At(j.Time);
                float from = new Vector2(j.From.x, j.From.z).magnitude, to = new Vector2(end.x, end.z).magnitude;
                Assert.Greater(j.Time, 0.2f);
                // It leaves outside its own bowl and lands inside the next one.
                Assert.Greater(from, CourtRules.Bowls[low ? 0 : 1].y + 0.1f, "jet " + i);
                Assert.Less(to + 0.2f, low ? CourtRules.PoolReach : CourtRules.Bowls[0].y, "jet " + i);
                Assert.AreEqual(low ? CourtRules.Pool : CourtRules.Bowls[0].x, end.y, 0.001f, "jet " + i);
                Assert.Greater(to, from);
            }
            // The lower jets leave through the sides of the basin wall's eight, never through a corner post.
            Assert.Less(CourtRules.PoolReach, CourtRules.Basin);
        }

        [Test]
        public void EveryStoneHasItsFamily()
        {
            Assert.AreEqual("ember", CourtRules.Family("rose"));
            Assert.AreEqual("glass", CourtRules.Family("pale"));
            Assert.AreEqual("void", CourtRules.Family("dark"));
            Assert.AreEqual("storm", CourtRules.Family("grey"));
            int whole = 0, ruined = 0;
            for (int seed = 0; seed < 7000; seed++) { if (CourtRules.Broken(seed, "grey")) whole++; if (CourtRules.Broken(seed, "dark")) ruined++; }
            Assert.That(whole / 7000f, Is.InRange(0.10f, 0.18f));
            Assert.That(ruined / 7000f, Is.InRange(0.28f, 0.38f));
        }
    }
}
