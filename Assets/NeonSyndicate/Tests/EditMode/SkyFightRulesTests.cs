using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The fights in the air: signs, reach, help and storms.</summary>
    public class SkyFightRulesTests
    {
        [Test]
        public void EveryAttackShowsASignAndLeavesAnOpening()
        {
            for (int i = 1; i < (int)SkyMove.Count; i++)
            {
                SkyMove m = (SkyMove)i;
                Assert.GreaterOrEqual(SkyFightRules.Sign(m, false), 0.6f, m + " shows a sign");
                Assert.GreaterOrEqual(SkyFightRules.Sign(m, true), 0.4f, m + " late");
                Assert.Greater(SkyFightRules.Open(m, true), 0.5f, m + " leaves an opening");
                Assert.GreaterOrEqual(SkyFightRules.Open(m, true), SkyFightRules.Open(m, false), m + " missed is never worse for him");
            }
        }

        [Test]
        public void NoAttackComesTwiceInARow()
        {
            for (int kind = 0; kind < 5; kind++)
                for (int late = 0; late < 2; late++)
                    for (int l = 0; l < (int)SkyMove.Count; l++)
                        for (float dice = 0.05f; dice < 1f; dice += 0.1f)
                        {
                            SkyMove m = SkyFightRules.Pick(kind, 15f, 0f, late == 1, dice, (SkyMove)l);
                            Assert.AreNotEqual((SkyMove)l, m, "kind " + kind);
                            Assert.AreNotEqual(SkyMove.None, m);
                        }
        }

        [Test]
        public void OneThatGivesUpGoesToItsOwnSide()
        {
            Assert.AreEqual(1f, SkyFightRules.GoSide(Vector3.forward, new Vector3(4f, 0f, 9f)));
            Assert.AreEqual(-1f, SkyFightRules.GoSide(Vector3.forward, new Vector3(-4f, 0f, 9f)));
            Assert.AreEqual(1f, SkyFightRules.GoSide(Vector3.right, new Vector3(9f, 0f, -4f)), "right of east is south");
            Assert.Greater(SkyFightRules.SteadyGuard, SkyFightRules.MetRest, "a bite as it comes throws a guardian sooner than plain blows do");
        }

        [Test]
        public void StoryIsKinder()
        {
            Assert.AreEqual(1, SkyFightRules.AtOnce(0));
            Assert.AreEqual(3, SkyFightRules.AtOnce(2));
            Assert.Less(SkyFightRules.Damage(0), SkyFightRules.Damage(1));
            Assert.Greater(SkyFightRules.Rest(0, false), SkyFightRules.Rest(2, false));
            Assert.Less(SkyFightRules.GuardianHealth(2, true, 0), SkyFightRules.GuardianHealth(2, true, 1));
            Assert.Less(SkyFightRules.Pace(PetRideRules.Fly(BondIds.QuartzGuide, PetStageRules.Senior, false), false) * 1.2f, PetRideRules.Fly(BondIds.QuartzGuide, PetStageRules.Senior, true), "a race outruns them");
        }

        [Test]
        public void TheJawsReachAheadAndNotBehind()
        {
            Assert.IsTrue(SkyFightRules.Bites(new Vector3(0f, 0f, 5f), 5f, 0.5f));
            Assert.IsTrue(SkyFightRules.Bites(new Vector3(2f, 2f, 4f), 5f, 0.5f));
            Assert.IsFalse(SkyFightRules.Bites(new Vector3(0f, 0f, -5f), 5f, 0.5f));
            Assert.IsFalse(SkyFightRules.Bites(new Vector3(0f, 0f, 9f), 5f, 0.5f));
            Assert.IsTrue(SkyFightRules.InCone(new Vector3(0f, -8f, 0.5f), Vector3.down, 40f, 16f, 0.5f));
            Assert.IsFalse(SkyFightRules.InCone(new Vector3(8f, -8f, 0f), Vector3.down, 40f, 16f, 0.5f));
        }

        [Test]
        public void ThePetComesLevelByItself()
        {
            Assert.AreEqual(0f, SkyFightRules.Level(0.3f));
            Assert.Greater(SkyFightRules.Level(6f), 1f);
            Assert.Less(SkyFightRules.Level(-6f), -1f);
            Assert.LessOrEqual(SkyFightRules.Level(100f), 11f);
        }

        [Test]
        public void StormsKnowTheirOwn()
        {
            for (int heart = 0; heart < 4; heart++)
                for (int storm = 0; storm < 4; storm++)
                {
                    Assert.AreEqual(heart == storm, SkyFightRules.StormOpens(2, heart, storm), "a senior passes its own");
                    Assert.IsTrue(SkyFightRules.StormOpens(3, heart, storm), "a master passes any");
                    Assert.IsFalse(SkyFightRules.StormOpens(1, heart, storm));
                }
        }

        [Test]
        public void ALaneIsMeasuredAcross()
        {
            Assert.AreEqual(2f, SkyFightRules.FromLane(Vector3.zero, Vector3.forward * 10f, new Vector3(2f, 0f, 5f)), 1e-4f);
            Assert.AreEqual(3f, SkyFightRules.FromLane(Vector3.zero, Vector3.forward * 10f, new Vector3(0f, 0f, 13f)), 1e-4f);
            Vector3 lead = SkyFightRules.Lead(Vector3.zero, Vector3.forward * 20f, 1f);
            Assert.Greater(lead.z, 15f);
        }
    }
}
