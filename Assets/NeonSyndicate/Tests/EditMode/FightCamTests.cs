using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The fight camera's maths: how far back, how far to the side, the tilt that keeps Malik and the target in view, scenery in the way.</summary>
    public sealed class FightCamTests
    {
        [Test]
        public void WithoutALockTheViewGoesHomeFromTheSkyAndFromTheFloor()
        {
            Assert.That(FightCamRules.Level(-35f), Is.EqualTo(FightCamRules.LevelLow));
            Assert.That(FightCamRules.Level(60f), Is.EqualTo(FightCamRules.LevelHigh));
            Assert.That(FightCamRules.Level(11f), Is.EqualTo(11f), "his own tilt inside the band stays");
        }

        [Test]
        public void ItEasesBackByTheOrderedAmounts()
        {
            Assert.AreEqual(FightCamRules.PullOne, FightCamRules.Pull(1f), 0.001f);
            Assert.AreEqual(FightCamRules.PullMany, FightCamRules.Pull(9f), 0.001f);
            Assert.That(FightCamRules.PullOne, Is.InRange(0.5f, 1.3f), "one enemy: the fighters stay tall in the picture");
            Assert.That(FightCamRules.PullMany, Is.InRange(1.4f, 2.4f), "many: the circle round him fits in");
            Assert.AreEqual(3f, FightCamRules.Fov(1f, false), 0.001f);
            Assert.AreEqual(5f, FightCamRules.Fov(FightCamRules.ManyFoes, false), 0.001f);
            Assert.AreEqual(0f, FightCamRules.Fov(4f, true), 0.001f, "reduced effects leave the field of view alone");
            for (int n = 1; n < 8; n++) Assert.GreaterOrEqual(FightCamRules.Pull(n + 1), FightCamRules.Pull(n));
        }

        [Test]
        public void ANearEnemyIsNotSeenFromAbove()
        {
            // View point 1.6 m over his feet, enemies of his own height at every distance.
            foreach (float away in new[] { 0.8f, 1.5f, 3f, 6f, 12f })
            {
                Assert.AreEqual(FightCamRules.RestOne, FightCamRules.Rest(-1.6f, 0.2f, -1.6f, 0.2f, away, 1f), 0.001f, away + " m");
                Assert.AreEqual(FightCamRules.RestMany, FightCamRules.Rest(-1.6f, 0.2f, -1.6f, 0.2f, away, 9f), 0.001f, away + " m, many");
            }
            Assert.Less(FightCamRules.Rest(1.4f, 3.2f, -1.6f, 0.2f, 4f, 1f), FightCamRules.RestOne - 5f, "a launched enemy: the camera looks up");
            Assert.Greater(FightCamRules.Rest(-5f, -3.2f, -1.6f, 0.2f, 4f, 1f), FightCamRules.RestOne + 5f, "one below him: it looks down");
            Assert.That(FightCamRules.Rest(-60f, -58f, -1.6f, 0.2f, 2f, 1f), Is.LessThanOrEqualTo(38f), "never straight down");
        }

        [Test]
        public void ATargetNeverLeavesThePictureSideways()
        {
            float half = FightCamRules.HalfWide(58f, 16f / 9f), keep = half * FightCamRules.KeepSide;
            foreach (float away in new[] { 0.5f, 1f, 2f, 4f, 8f, 15f, 25f })
                foreach (float dist in new[] { 2f, 4.4f, 5.6f, 7.4f })
                {
                    float most = FightCamRules.MaxSide(away, dist, keep), least = FightCamRules.MinSide(away, dist);
                    foreach (float off in new[] { -170f, -90f, -30f, -5f, 0f, 5f, 30f, 90f, 170f })
                        foreach (float shoulder in new[] { -1f, 1f })
                        {
                            float want = FightCamRules.SideYaw(off, shoulder, least, most);
                            Assert.LessOrEqual(FightCamRules.ScreenSide(away, dist, want), keep + 0.01f, away + " m, camera " + dist + " m, turned " + off);
                            Assert.LessOrEqual(Mathf.Abs(want), FightCamRules.MostAround + 0.01f);
                        }
                }
        }

        [Test]
        public void ANearTargetStandsBesideMalikAndNotBehindHim()
        {
            float keep = FightCamRules.HalfWide(58f, 16f / 9f) * FightCamRules.KeepSide;
            foreach (float away in new[] { 1.5f, 2f, 3f, 4.5f })
                foreach (float dist in new[] { 4.4f, 5.6f, 7f })
                {
                    float most = FightCamRules.MaxSide(away, dist, keep), least = FightCamRules.MinSide(away, dist);
                    // Straight behind his back, and a little on the wrong side: both end beside him.
                    foreach (float off in new[] { 0f, 3f, -3f, -20f })
                    {
                        float want = FightCamRules.SideYaw(off, 1f, least, most);
                        Assert.GreaterOrEqual(FightCamRules.ScreenSide(away, dist, want), FightCamRules.BesideMalik - 0.6f, away + " m at " + dist);
                        Assert.Greater(want, 0f, "it goes to the shoulder's side");
                    }
                }
            Assert.AreEqual(0f, FightCamRules.MinSide(FightCamRules.FarFrom + 1f, 6f), 0.001f, "a far target shows over his head");
        }

        [Test]
        public void ThePlayersOwnTurnStaysInsideTheLimits()
        {
            Assert.AreEqual(20f, FightCamRules.SideYaw(20f, 1f, 0f, 37f), 0.001f);
            Assert.AreEqual(-20f, FightCamRules.SideYaw(-20f, 1f, 0f, 37f), 0.001f);
            Assert.AreEqual(37f, FightCamRules.SideYaw(80f, 1f, 0f, 37f), 0.001f);
            Assert.AreEqual(30f, FightCamRules.SideYaw(30f, 1f, 24f, 60f), 0.001f);
            Assert.AreEqual(-60f, FightCamRules.SideYaw(-60f, 1f, 24f, 90f), 0.001f, "far round on the other side it stays there");
        }

        [Test]
        public void TheTiltKeepsBothInThePictureAlsoInTheAirNearAndFar()
        {
            const float feet = -1.8f, head = 0.3f, keep = 29f * 0.8f;
            foreach (float away in new[] { 0.6f, 2f, 6f, 12f, 25f })
                foreach (float up in new[] { -1.5f, 0f, 2f, 5f })
                    foreach (float wish in new[] { -10f, 7.5f, 13f, 40f })
                    {
                        float low = feet + up, high = low + 1.8f, extra;
                        float dist = 5.6f + Mathf.Clamp(away * 0.22f, 0f, 2.4f);
                        float pitch = FightCamRules.FitPitch(away, 20f, low, high, feet, head, dist, wish, keep, out extra);
                        Assert.LessOrEqual(FightCamRules.Miss(away, 20f, low, high, feet, head, dist + extra, pitch, keep), 0.001f, away + " m away, " + up + " m up, wished " + wish);
                        Assert.LessOrEqual(extra, FightCamRules.MostExtra + 0.001f);
                    }
        }

        [Test]
        public void ATiltThatAlreadyShowsBothIsLeftAlone()
        {
            float extra;
            float pitch = FightCamRules.FitPitch(4f, 20f, -1.8f, 0f, -1.8f, 0.3f, 6f, 12.4f, 23f, out extra);
            Assert.AreEqual(12.4f, pitch, 0.001f);
            Assert.AreEqual(0f, extra, 0.001f);
        }

        [Test]
        public void BackMatchesTheWayTheCameraHangs()
        {
            Vector3 b = FightCamRules.Back(0f, 0f);
            Assert.AreEqual(-1f, b.z, 0.001f);
            b = FightCamRules.Back(90f, 0f);
            Assert.AreEqual(-1f, b.x, 0.001f);
            b = FightCamRules.Back(0f, 30f);
            Assert.AreEqual(0.5f, b.y, 0.001f, "tilted down, the camera hangs higher");
            Assert.AreEqual(1f, b.magnitude, 0.001f);
        }

        [Test]
        public void AStallRoofBetweenCameraAndMalikIsLookedOver()
        {
            // A market stall 2.8 m wide, 2.34 m high and 1.6 m deep, two metres behind him; the camera would hang inside it.
            List<Vector3> mins = new List<Vector3> { new Vector3(-1.4f, 0f, -3.6f) }, maxs = new List<Vector3> { new Vector3(1.4f, 2.34f, -2f) };
            Vector3 pivot = new Vector3(0f, 1.75f, 0f);
            Assert.Less(FightCamRules.Blocked(pivot, pivot + FightCamRules.Back(0f, 8f) * 6.8f, mins, maxs), 1f, "at the usual tilt the roof is in the way");
            float lift = FightCamRules.Lift(pivot, 0f, 8f, 6.8f, mins, maxs);
            Assert.Greater(lift, 0f);
            Assert.AreEqual(1f, FightCamRules.Blocked(pivot, pivot + FightCamRules.Back(0f, 8f + lift) * 6.8f, mins, maxs), 0.001f);
            // From the other side nothing is in the way and nothing is lifted.
            Assert.AreEqual(0f, FightCamRules.Lift(pivot, 180f, 8f, 6.8f, mins, maxs), 0.001f);
            // Standing under the roof himself it is not treated as a wall.
            Assert.AreEqual(1f, FightCamRules.Blocked(new Vector3(0f, 1.75f, -2.8f), new Vector3(0f, 2.5f, 3f), mins, maxs), 0.001f);
        }

        [Test]
        public void TheViewSwingsRoundABossAtHisBackUntilMalikShows()
        {
            Vector3 pivot = new Vector3(0f, 1.9f, 0f);
            Assert.IsTrue(FightCamRules.Hides(2.9f, 0.5f), "a tall one hides him");
            Assert.IsTrue(FightCamRules.Hides(1.6f, 1.4f), "a wide one too");
            Assert.IsFalse(FightCamRules.Hides(1.9f, 0.4f), "a man covers only a bit of him");
            Vector3 a, b;
            // A boss of 2.9 m that ran through him and stands two metres behind him; the camera hangs eight metres back.
            FightCamRules.BodyBox(new Vector3(0.1f, 0f, -2f), 0.5f, 2.9f, out a, out b);
            List<Vector3> mins = new List<Vector3> { a }, maxs = new List<Vector3> { b };
            float turn = FightCamRules.Swing(pivot, 0f, 9f, 8f, 1f, mins, maxs);
            Assert.That(Mathf.Abs(turn), Is.InRange(15f, 75f), "it turns, but not all the way round");
            Assert.AreEqual(1f, FightCamRules.Blocked(pivot, pivot + FightCamRules.Back(turn, 9f) * 8f, mins, maxs), 0.001f);
            Assert.AreEqual(0f, FightCamRules.Swing(pivot, turn, 9f, 8f, 1f, mins, maxs), 0.001f, "there it stays");
            Assert.AreEqual(0f, FightCamRules.Swing(pivot, 180f, 9f, 8f, 1f, mins, maxs), 0.001f, "in front of Malik he is no trouble");
            // A tail of six joints that lies between him and the camera hides him as well as a body does.
            List<Vector3> tailMin = new List<Vector3>(), tailMax = new List<Vector3>();
            for (int i = 0; i < 6; i++)
            {
                Vector3 c, d;
                FightCamRules.TailBox(new Vector3(-2f + i * 0.8f, 1.2f + i * 0.2f, -2.5f), 0.7f - i * 0.08f, out c, out d);
                Assert.Greater(d.x - c.x, 0.3f);
                tailMin.Add(c);
                tailMax.Add(d);
            }
            Assert.Less(FightCamRules.Blocked(pivot, pivot + FightCamRules.Back(0f, 9f) * 8f, tailMin, tailMax), 1f);
            float round = FightCamRules.Swing(pivot, 0f, 9f, 8f, 1f, tailMin, tailMax);
            Assert.AreEqual(1f, FightCamRules.Blocked(pivot, pivot + FightCamRules.Back(round, 9f) * 8f, tailMin, tailMax), 0.001f, "the view finds the way round it");
            // Straight behind him both ways are as long: it goes on to the side it was turning to.
            FightCamRules.BodyBox(new Vector3(0f, 0f, -2f), 0.5f, 2.9f, out a, out b);
            mins[0] = a; maxs[0] = b;
            Assert.Greater(FightCamRules.Swing(pivot, 0f, 9f, 8f, 1f, mins, maxs), 0f);
            Assert.Less(FightCamRules.Swing(pivot, 0f, 9f, 8f, -1f, mins, maxs), 0f);
            // On his very spot, and a low beast the camera looks over anyway: nothing turns.
            FightCamRules.BodyBox(Vector3.zero, 0.5f, 2.9f, out a, out b);
            Assert.AreEqual(0f, FightCamRules.Swing(pivot, 0f, 9f, 8f, 1f, new List<Vector3> { a }, new List<Vector3> { b }), 0.001f);
            FightCamRules.BodyBox(new Vector3(0f, 0f, -3f), 1f, 1.2f, out a, out b);
            Assert.AreEqual(0f, FightCamRules.Swing(pivot, 0f, 14f, 8f, 1f, new List<Vector3> { a }, new List<Vector3> { b }), 0.001f);
        }

        [Test]
        public void TheWayIntoABoxIsFound()
        {
            float at;
            Assert.IsTrue(FightCamRules.SegmentBox(new Vector3(0f, 1f, 0f), new Vector3(0f, 1f, -10f), new Vector3(-1f, 0f, -6f), new Vector3(1f, 2f, -4f), out at));
            Assert.AreEqual(0.4f, at, 0.001f);
            Assert.IsFalse(FightCamRules.SegmentBox(new Vector3(0f, 3f, 0f), new Vector3(0f, 3f, -10f), new Vector3(-1f, 0f, -6f), new Vector3(1f, 2f, -4f), out at));
            Assert.IsFalse(FightCamRules.SegmentBox(new Vector3(0f, 1f, 0f), new Vector3(0f, 1f, -3f), new Vector3(-1f, 0f, -6f), new Vector3(1f, 2f, -4f), out at), "it ends before the box");
        }

        [Test]
        public void TheViewTurnsToTheSireAndRestsBesideIt()
        {
            Assert.AreEqual(0f, FightCamRules.SireTurn(FightCamRules.SireOff - 1f, 0.02f), 0.001f, "beside the middle of the picture it is left alone");
            Assert.AreEqual(0f, FightCamRules.SireTurn(-FightCamRules.SireOff + 1f, 0.02f), 0.001f);
            foreach (float start in new[] { 170f, -90f, 40f })
            {
                float off = start, time = 0f, most = 0f;
                while (Mathf.Abs(off) > FightCamRules.SireOff + 0.5f && time < 5f)
                {
                    float turn = FightCamRules.SireTurn(off, 0.02f);
                    Assert.AreEqual(Mathf.Sign(off), Mathf.Sign(turn), "always towards it");
                    most = Mathf.Max(most, Mathf.Abs(turn) / 0.02f);
                    off -= turn;
                    time += 0.02f;
                }
                Assert.Less(time, 2.6f, "from " + start + " degrees off");
                Assert.LessOrEqual(most, FightCamRules.SirePace + 0.1f, "never a jerk");
                Assert.AreEqual(Mathf.Sign(start), Mathf.Sign(off), "it does not swing past");
            }
            Assert.Less(FightCamRules.SideTurn(true), FightCamRules.SideTurn(false) * 0.3f, "in a crowd the view hardly turns by itself");
        }
    }
}
