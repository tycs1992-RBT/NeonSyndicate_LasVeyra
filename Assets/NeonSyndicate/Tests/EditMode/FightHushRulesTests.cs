using NUnit.Framework;

namespace NeonSyndicate.Tests
{
    /// <summary>The city builds nobody in the middle of a fight, and the field of plants is sorted in time.</summary>
    public sealed class FightHushRulesTests
    {
        [Test]
        public void InPeaceEverybodyComes()
        {
            Assert.IsTrue(FightHushRules.MayCome(0f, 0f));
        }

        [Test]
        public void NobodyComesInTheFirstPartOfAFight()
        {
            for (float t = 0.01f; t <= FightHushRules.Still; t += 1f) Assert.IsFalse(FightHushRules.MayCome(t, 99f), "after " + t + " s");
        }

        [Test]
        public void ALongFightLetsThemComeOneByOne()
        {
            float t = FightHushRules.Still + 1f;
            Assert.IsTrue(FightHushRules.MayCome(t, FightHushRules.Gap));
            Assert.IsFalse(FightHushRules.MayCome(t, FightHushRules.Gap * 0.5f));
        }

        [Test]
        public void TheFieldIsSortedAgainWhenTheCameraMovesTurnsOrZooms()
        {
            Assert.IsFalse(LookFieldRules.Again(0.2f, 1f, 0f));
            Assert.IsTrue(LookFieldRules.Again(0.4f, 1f, 0f));
            Assert.IsTrue(LookFieldRules.Again(0f, UnityEngine.Mathf.Cos(4.2f * UnityEngine.Mathf.Deg2Rad), 0f));
            Assert.IsTrue(LookFieldRules.Again(0f, 1f, 0.6f));
        }

        [Test]
        public void OnlyACutIsTooMuchForTheSlackAtTheEdges()
        {
            // What a turn, a step and a zoom that still wait for the worker can uncover stays under the slack of one edge.
            float turn = UnityEngine.Mathf.Acos(0.9903f) * UnityEngine.Mathf.Rad2Deg, zoom = 6f * 0.5f;
            Assert.Less(turn, LookFieldRules.Slack * 0.5f);
            Assert.Less(zoom, LookFieldRules.Slack * 0.5f);
            Assert.IsFalse(LookFieldRules.Cut(8f, 0.9905f, 5f));
            Assert.IsTrue(LookFieldRules.Cut(10f, 1f, 0f));
            Assert.IsTrue(LookFieldRules.Cut(0f, 0.98f, 0f));
            Assert.IsTrue(LookFieldRules.Cut(0f, 1f, 7f));
        }
    }
}
