using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The pet repeats his hand moves: every move has an answer, a grown pet answers stronger and further, no answer is worth more than his own move.</summary>
    public sealed class MirrorRulesTests
    {
        [Test]
        public void ABlowWithTheCrystalWeaponIsAnsweredToo()
        {
            Assert.AreEqual(HandMove.Fists, MirrorRules.Styled(true, false, false));
            Assert.AreEqual(HandMove.Charged, MirrorRules.Styled(false, false, false));
            Assert.AreEqual(HandMove.UpperSlam, MirrorRules.Styled(false, false, true));
            Assert.AreEqual(HandMove.Pound, MirrorRules.Styled(false, true, false));
        }

        [Test]
        public void EveryHandMoveHasAnAnswerOfItsOwn()
        {
            System.Collections.Generic.HashSet<MirrorShape> seen = new System.Collections.Generic.HashSet<MirrorShape>();
            for (int i = 0; i < HandMoveRules.Moves; i++)
            {
                HandMove m = (HandMove)i;
                Assert.IsTrue(seen.Add(MirrorRules.Shape(m)), m + " looks like another one");
                Assert.Greater(MirrorRules.Reach(m, 0.5f), 2f);
                Assert.Greater(MirrorRules.Blows(m, 0.5f), 0.5f);
                Assert.That(MirrorRules.After(m), Is.InRange(0.1f, 0.3f));
                Assert.Greater(MirrorRules.Push(m), 0f);
            }
        }

        [Test]
        public void AGrownPetAnswersStrongerAndFurtherButNeverAsStrongAsHe()
        {
            for (int s = PetStageRules.Junior; s < PetStageRules.Master; s++)
            {
                Assert.Less(MirrorRules.Share(s), MirrorRules.Share(s + 1));
                Assert.Less(MirrorRules.Long(s), MirrorRules.Long(s + 1));
            }
            Assert.Less(MirrorRules.Share(PetStageRules.Master), 1f);
            Assert.Greater(MirrorRules.Reach(HandMove.Charged, 1f), MirrorRules.Reach(HandMove.Charged, 0f));
        }

        [Test]
        public void TheShapesHitWhatStandsInThem()
        {
            Assert.IsTrue(MirrorRules.Hits(MirrorShape.Ring, 0f, -3f, 3.5f, 0.35f), "a ring hits behind it too");
            Assert.IsFalse(MirrorRules.Hits(MirrorShape.Claw, 0f, -2f, 3f, 0.35f));
            Assert.IsTrue(MirrorRules.Hits(MirrorShape.Cone, 1f, 4f, 6f, 0.35f));
            Assert.IsFalse(MirrorRules.Hits(MirrorShape.Cone, 4f, 2f, 6f, 0.35f));
            Assert.IsTrue(MirrorRules.Hits(MirrorShape.Ray, 0.5f, 13f, 14f, 0.35f));
            Assert.IsFalse(MirrorRules.Hits(MirrorShape.Ray, 1.2f, 6f, 14f, 0.35f));
            Assert.IsTrue(MirrorRules.Hits(MirrorShape.Ground, 0.9f, 5f, 9f, 0.35f));
            Assert.IsTrue(MirrorRules.Hits(MirrorShape.Wave, 4f, 4f, 7f, 0.35f));
            Assert.IsTrue(MirrorRules.Hits(MirrorShape.Cone, 0.2f, 0.1f, 6f, 0.35f), "whoever stands on it is hit");
        }
    }
}
