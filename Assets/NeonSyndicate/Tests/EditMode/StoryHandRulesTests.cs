using NUnit.Framework;

namespace NeonSyndicate.Tests
{
    /// <summary>The rules of the story missions told with his hands: which hand opens what, checkpoints, and what they pay.</summary>
    public sealed class StoryHandRulesTests
    {
        [Test]
        public void TheWagonHasThreePlatesAndEachWantsAnotherHand()
        {
            Assert.AreEqual(3, StoryHandRules.PlateMoves.Length);
            CollectionAssert.AllItemsAreUnique(StoryHandRules.PlateMoves);
            CollectionAssert.AreEquivalent(new[] { HandMove.Charged, HandMove.Pound, HandMove.GiantHand }, StoryHandRules.PlateMoves);
        }

        [Test]
        public void APlateGivesOnlyToItsOwnHandMoveAndOnlyFromNear()
        {
            foreach (HandMove plate in StoryHandRules.PlateMoves)
                for (int m = 0; m < HandMoveRules.Moves; m++)
                {
                    HandMove done = (HandMove)m;
                    Assert.AreEqual(done == plate, StoryHandRules.Rips(plate, done, 1f), plate + " against " + done);
                    Assert.IsFalse(StoryHandRules.Rips(plate, done, StoryHandRules.PlateReach + 0.1f));
                }
        }

        [Test]
        public void EveryKeeperFallsToAHandMoveNoOtherKeeperFallsTo()
        {
            for (int m = 0; m < HandMoveRules.Moves; m++)
            {
                int opens = 0;
                for (int k = 0; k < 3; k++) if (StoryHandRules.Opens((KeeperKind)k, (HandMove)m)) opens++;
                Assert.That(opens, Is.LessThanOrEqualTo(1), ((HandMove)m).ToString());
            }
            for (int k = 0; k < 3; k++)
            {
                KeeperKind keeper = (KeeperKind)k;
                Assert.IsTrue(StoryHandRules.Opens(keeper, StoryHandRules.Shown(keeper)), "the move on its body opens it");
                Assert.IsFalse(StoryHandRules.Opens(keeper, HandMove.Fists), "plain fists never do");
                Assert.IsNotEmpty(StoryHandRules.KeeperName(keeper));
            }
            Assert.IsTrue(StoryHandRules.Opens(KeeperKind.Stone, HandMove.Pound));
            Assert.IsTrue(StoryHandRules.Opens(KeeperKind.Floating, HandMove.Volley));
            Assert.IsTrue(StoryHandRules.Opens(KeeperKind.Glass, HandMove.Clap));
            Assert.IsTrue(StoryHandRules.Opens(KeeperKind.Glass, HandMove.Beam));
        }

        [Test]
        public void ThreeRightHandMovesBreakAKeeperAndTheWindowIsTheOldSixMinutes()
        {
            Assert.That(StoryHandRules.KeeperShare * 3f, Is.GreaterThanOrEqualTo(1f));
            Assert.That(StoryHandRules.KeeperShare * 2f, Is.LessThan(1f));
            Assert.AreEqual(360f, StoryHandRules.WardWindow);
            Assert.That(StoryHandRules.Reach(HandMove.Pound), Is.LessThan(StoryHandRules.Reach(HandMove.Volley)));
        }

        // A save stores only the number of the next story mission and the ids of the passed ones (SaveData.StoryProgress,
        // SaveData.Flags). So an old save from the middle of one of these missions starts it at its beginning, and a failed
        // try of this session goes on from the same checkpoint number. Both hold as long as ids and checkpoint counts stay.
        [TestCase("m00_broken_map", 0)] [TestCase("m01_heat_mirrors", 0)] [TestCase("m05_ashline_treaty", 2)]
        [TestCase("m07_glass_saints", 0)] [TestCase("m09_crownless_mile", 2)] [TestCase("m10_long_switch", 1)]
        [TestCase("m11_sunrise_debt", 2)]
        public void CheckpointCountsOfTheStoryStayAsTheyWere(string id, int parts)
        {
            Assert.AreEqual(parts, StoryHandRules.Parts(id));
            Assert.That(SagaDirection04L.Chapter(id), Is.GreaterThanOrEqualTo(0), "the id is still a chapter of the story");
            for (int kept = 0; kept <= 3; kept++)
            {
                int resume = StoryHandRules.Resume(id, kept);
                Assert.AreEqual(kept <= parts ? kept : parts, resume, "an old checkpoint goes on at the same number");
            }
            Assert.AreEqual(0, StoryHandRules.Resume(id, -4));
        }

        [TestCase("m09_crownless_mile")] [TestCase("m07_glass_saints")] [TestCase("m01_heat_mirrors")]
        public void TheHandMissionsPayInCrystalNotInCoin(string id)
        {
            Assert.AreEqual(0, StoryHandRules.Coin(id));
            Assert.That(StoryHandRules.Chunks(id), Is.GreaterThan(0));
            Assert.That(StoryHandRules.Mastery(id), Is.GreaterThan(0));
            Assert.That(StoryHandRules.PairRarity(id), Is.InRange(0, 5));
        }

        [Test]
        public void OtherMissionsKeepTheirCoin()
        {
            Assert.AreEqual(-1, StoryHandRules.Coin("m04_flooded_grid"));
            Assert.AreEqual(0, StoryHandRules.Chunks("m04_flooded_grid"));
            Assert.AreEqual(-1, StoryHandRules.PairRarity("m04_flooded_grid"));
        }

        [Test]
        public void EverySignHasAShapeAndADeepColour()
        {
            for (int m = 0; m < HandMoveRules.Moves; m++)
            {
                UnityEngine.Color c = StoryHandRules.Tint((HandMove)m);
                float least = UnityEngine.Mathf.Min(c.r, UnityEngine.Mathf.Min(c.g, c.b)), most = UnityEngine.Mathf.Max(c.r, UnityEngine.Mathf.Max(c.g, c.b));
                Assert.That(most - least, Is.GreaterThan(0.6f), "saturated, never white: " + (HandMove)m);
                Assert.That(StoryHandRules.Shape((HandMove)m), Is.Not.EqualTo(HandShape.Count));
            }
            Assert.AreEqual(HandShape.Grip, StoryHandRules.Shape(HandMove.GiantHand));
            Assert.AreEqual(HandShape.Fist, StoryHandRules.Shape(HandMove.Charged));
        }

        [Test]
        public void NobodyIsPutIntoACanalBedOrOntoARoof()
        {
            Assert.IsTrue(StoryHandRules.SameGround(10f, 10f));
            Assert.IsTrue(StoryHandRules.SameGround(9f, 10f));
            Assert.IsTrue(StoryHandRules.SameGround(11.9f, 10f));
            Assert.IsFalse(StoryHandRules.SameGround(7.9f, 10f), "a canal bed two metres down is not the street");
            Assert.IsFalse(StoryHandRules.SameGround(12.5f, 10f), "a roof is not the street");
        }

        [Test]
        public void TheWayHomeOfAShardIsSeenForAboutFiveSeconds()
        {
            Assert.That(StoryHandRules.ShardStream, Is.InRange(4f, 6f));
            Assert.That(StoryHandRules.ShardCircle, Is.InRange(0.8f, 1.6f), "one round about him, not a carousel");
            Assert.That(StoryHandRules.ShardRadius, Is.InRange(1.5f, 3f));
            Assert.Greater(StoryHandRules.ShardRibbon * StoryHandRules.ShardSpeed, 20f, "a long ribbon behind each shard");
        }

        [Test]
        public void AClapOrAPoundCloseToAKeeperCountsByItself()
        {
            Assert.IsTrue(StoryHandRules.CloseMoveCounts(HandMove.Clap, 5.5f, 0.9f), "he claps in front of it, a step away");
            Assert.IsFalse(StoryHandRules.CloseMoveCounts(HandMove.Clap, 5.5f, -0.5f), "he claps with his back to it");
            Assert.IsFalse(StoryHandRules.CloseMoveCounts(HandMove.Clap, 9f, 1f), "too far away");
            Assert.IsTrue(StoryHandRules.CloseMoveCounts(HandMove.Pound, 4f, -1f), "the ground shakes on every side");
            Assert.IsFalse(StoryHandRules.CloseMoveCounts(HandMove.Volley, 3f, 1f), "a volley has to hit");
        }
            [Test]
        public void ATrailIsThinNearTheCameraAndGrowsFarFromIt()
        {
            Assert.AreEqual(StoryHandRules.TrailNear, StoryHandRules.TrailWidth(1f), 0.001f);
            Assert.AreEqual(StoryHandRules.TrailNear, StoryHandRules.TrailWidth(4f), 0.001f);
            Assert.AreEqual(StoryHandRules.TrailFar, StoryHandRules.TrailWidth(StoryHandRules.TrailFarFrom), 0.001f);
            Assert.GreaterOrEqual(StoryHandRules.TrailNear, 0.4f, "four times the thin line of before");
            Assert.AreEqual(StoryHandRules.TrailFar, StoryHandRules.TrailWidth(60f), 0.001f);
            Assert.Less(StoryHandRules.TrailWidth(7f), StoryHandRules.TrailFar);
            Assert.Greater(StoryHandRules.TrailWidth(7f), StoryHandRules.TrailNear);
            Assert.AreEqual(2f, StoryHandRules.ShardTrail, 0.001f);
            // While they circle him the trails are lines, one above the other, never one white band.
            Assert.LessOrEqual(StoryHandRules.TrailRound, StoryHandRules.RoundStep * 0.6f, "a gap between two circles");
            Assert.Greater(StoryHandRules.RoundLift(1f) - StoryHandRules.RoundLift(-1f), 0.5f, "the circles stand apart");
            Assert.Less(StoryHandRules.RoundLift(1f), 0.5f, "and stay at the height of his chest");
        }

        [Test]
        public void AKeeperIsAGiantWithOneRingForEveryRightMove()
        {
            Assert.AreEqual(3, StoryHandRules.SealRings);
            Assert.That(StoryHandRules.SealRings * StoryHandRules.KeeperShare, Is.GreaterThan(1f), "the third move ends it");
            Assert.AreEqual(1.9f, StoryHandRules.KeeperSize(KeeperKind.Stone), 0.001f);
            Assert.AreEqual(1.75f, StoryHandRules.KeeperSize(KeeperKind.Floating), 0.001f);
            Assert.AreEqual(1.8f, StoryHandRules.KeeperSize(KeeperKind.Glass), 0.001f);
            Assert.AreEqual(1.9f, StoryHandRules.KeeperGrow(KeeperKind.Stone, 1.16f) * 1.16f, 0.001f, "the scale makes up what the body lacks");
            Assert.AreEqual(1.75f, StoryHandRules.KeeperGrow(KeeperKind.Floating, 3f) * 1.2f, 0.001f, "a body is never built taller than 1.2");
            Assert.Greater(StoryHandRules.KeeperReachOf(KeeperKind.Stone, HandMove.Pound), StoryHandRules.Reach(HandMove.Pound), "the reach grows with the giant");
            Assert.AreEqual(12, StoryHandRules.PlateMoves.Length * StoryHandRules.ShardsOfPlate, "a third of the cage for each plate");
        }

        [Test]
        public void EachHandMoveCracksAKeeperOnce()
        {
            // One pound, then quick punches: only the pound counts.
            Assert.IsTrue(StoryHandRules.StillCounts(HandMove.Pound, 10.1f, 10f, -99f), "the pound itself");
            Assert.IsFalse(StoryHandRules.StillCounts(HandMove.Pound, 10.7f, 10f, 10f), "a punch after a pound that has counted");
            Assert.IsTrue(StoryHandRules.StillCounts(HandMove.Pound, 11.3f, 11.2f, 10f), "the next pound");
            Assert.IsFalse(StoryHandRules.StillCounts(HandMove.Pound, 10f + StoryHandRules.KeeperWindow + 0.1f, 10f, -99f), "a pound too long ago");
            // The coals of an Ember volley go off half a second after its shards.
            Assert.IsFalse(StoryHandRules.StillCounts(HandMove.Volley, 5.9f, 5.2f, 5.2f), "the coals of the same volley");
        }

        [Test]
        public void ABeamCountsOnlyWhileItBurns()
        {
            Assert.IsTrue(StoryHandRules.StillCounts(HandMove.Beam, 20.5f, 20.5f, 20f), "it burns on");
            Assert.IsFalse(StoryHandRules.StillCounts(HandMove.Beam, 21f, 20.5f, 20f), "a punch after it went out");
        }
    }
}
