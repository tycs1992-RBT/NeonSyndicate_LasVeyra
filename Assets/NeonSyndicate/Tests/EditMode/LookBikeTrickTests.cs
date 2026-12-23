using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The pure rules of the hover bike tricks: directions, whole turns, landings, points, names and prizes.</summary>
    public sealed class LookBikeTrickTests
    {
        private static BikeTrickRun Fly(BikeTrick want, float side, float held, float after)
        {
            BikeTrickRun run = new BikeTrickRun();
            run.Reset();
            const float dt = 1f / 60f;
            for (float t = 0f; t < held; t += dt) run.Step(want, side, dt);
            for (float t = 0f; t < after; t += dt) run.Step(BikeTrick.None, side, dt);
            return run;
        }

        [Test]
        public void TheStickPicksTheTrick()
        {
            Assert.That(BikeTrickRules.Choose(0f, 0f), Is.EqualTo(BikeTrick.None));
            Assert.That(BikeTrickRules.Choose(0.2f, -0.3f), Is.EqualTo(BikeTrick.None));
            Assert.That(BikeTrickRules.Choose(-1f, 0f), Is.EqualTo(BikeTrick.Spin));
            Assert.That(BikeTrickRules.Choose(0f, 1f), Is.EqualTo(BikeTrick.FrontFlip));
            Assert.That(BikeTrickRules.Choose(0f, -1f), Is.EqualTo(BikeTrick.BackFlip));
            // Two keys at once are a stick at 45 degrees.
            Assert.That(BikeTrickRules.Choose(0.707f, 0.707f), Is.EqualTo(BikeTrick.Roll));
            Assert.That(BikeTrickRules.Choose(-0.707f, -0.707f), Is.EqualTo(BikeTrick.Roll));
        }

        [Test]
        public void LettingGoAfterHalfATurnFinishesIt()
        {
            BikeTrickRun run = Fly(BikeTrick.BackFlip, 1f, 0.6f, 0.6f);
            Assert.That(run.Kind, Is.EqualTo(BikeTrick.None), "the turn is finished");
            Assert.That(run.Done.Count, Is.EqualTo(1));
            Assert.That(run.Done[0].Turns, Is.EqualTo(1));
            float miss;
            Assert.That(run.Land(out miss), Is.True);
            Assert.That(BikeTrickRules.Name(run.Done), Is.EqualTo("Back flip"));
        }

        [Test]
        public void AShortTapTurnsBackAndCountsForNothing()
        {
            BikeTrickRun run = Fly(BikeTrick.Spin, 1f, 0.2f, 0.5f);
            Assert.That(run.Done, Is.Empty);
            Assert.That(run.Kind, Is.EqualTo(BikeTrick.None));
            Assert.That(run.Angle, Is.EqualTo(0f));
        }

        [Test]
        public void ALandingHalfwayIsBadAndCountsForNothing()
        {
            BikeTrickRun run = Fly(BikeTrick.FrontFlip, 1f, 0.45f, 0f);
            float miss;
            Assert.That(run.Land(out miss), Is.False);
            Assert.That(run.Done, Is.Empty);
            Assert.That(BikeTrickRules.Points(run.Done), Is.EqualTo(0));
        }

        [Test]
        public void ALandingNearTheWholeTurnIsClean()
        {
            BikeTrickRun run = Fly(BikeTrick.FrontFlip, 1f, 0.86f, 0f);
            float miss;
            Assert.That(run.Land(out miss), Is.True, "angle " + run.Angle);
            Assert.That(Mathf.Abs(miss), Is.LessThan(BikeTrickRules.CleanMiss));
            Assert.That(run.Done[0].Turns, Is.EqualTo(1));
        }

        [Test]
        public void ADifferentDirectionFinishesTheFirstTrickAndStartsTheNext()
        {
            BikeTrickRun run = new BikeTrickRun();
            run.Reset();
            const float dt = 1f / 60f;
            for (int i = 0; i < 45; i++) run.Step(BikeTrick.BackFlip, 1f, dt);
            for (int i = 0; i < 61; i++) run.Step(BikeTrick.Spin, -1f, dt);
            float miss;
            run.Land(out miss);
            Assert.That(run.Done.Count, Is.EqualTo(2), "turns " + run.Angle);
            Assert.That(run.Done[0].Kind, Is.EqualTo(BikeTrick.BackFlip));
            Assert.That(run.Done[1].Kind, Is.EqualTo(BikeTrick.Spin));
            Assert.That(BikeTrickRules.Points(run.Done), Is.EqualTo(380), "200 and 100 with a quarter more");
            Assert.That(BikeTrickRules.Name(run.Done), Is.EqualTo("Back flip + Flat spin"));
        }

        [Test]
        public void MoreTurnsAreWorthMoreAndHaveNames()
        {
            BikeTrickDone one = new BikeTrickDone { Kind = BikeTrick.Roll, Turns = 1 };
            BikeTrickDone two = new BikeTrickDone { Kind = BikeTrick.Roll, Turns = 2 };
            BikeTrickDone four = new BikeTrickDone { Kind = BikeTrick.Roll, Turns = 4 };
            Assert.That(BikeTrickRules.Points(two), Is.GreaterThan(2 * BikeTrickRules.Points(one)));
            Assert.That(BikeTrickRules.Name(two), Is.EqualTo("Double barrel roll"));
            Assert.That(BikeTrickRules.Name(four), Is.EqualTo("4x barrel roll"));
            Assert.That(BikeTrickRules.Id(two), Is.EqualTo("Roll2"));
            Assert.That(BikeTrickRules.Id(four), Is.EqualTo("Roll3"));
            Assert.That(BikeTrickRules.FirstPrize(four), Is.EqualTo(BikeTrickRules.FirstPrize(new BikeTrickDone { Kind = BikeTrick.Roll, Turns = 3 })));
        }

        [Test]
        public void TheBoostIsShortAndCapped()
        {
            Assert.That(BikeTrickRules.Boost(0), Is.EqualTo(0f));
            Assert.That(BikeTrickRules.Boost(100), Is.InRange(3f, 4f));
            Assert.That(BikeTrickRules.Boost(100000), Is.EqualTo(BikeTrickRules.MaxBoost));
        }

        [Test]
        public void EveryTrickTurnsTheRightWay()
        {
            Vector3 nose = BikeTrickRules.Turn(BikeTrick.FrontFlip, 1f, 90f) * Vector3.forward;
            Assert.That(nose.y, Is.LessThan(-0.99f), "a front flip starts nose down");
            nose = BikeTrickRules.Turn(BikeTrick.BackFlip, 1f, 90f) * Vector3.forward;
            Assert.That(nose.y, Is.GreaterThan(0.99f), "a back flip starts nose up");
            nose = BikeTrickRules.Turn(BikeTrick.Spin, 1f, 90f) * Vector3.forward;
            Assert.That(nose.x, Is.GreaterThan(0.99f), "a spin to the right turns the nose right");
            Vector3 top = BikeTrickRules.Turn(BikeTrick.Roll, 1f, 90f) * Vector3.up;
            Assert.That(top.x, Is.GreaterThan(0.99f), "a roll to the right tips the top right");
        }
    }
}
