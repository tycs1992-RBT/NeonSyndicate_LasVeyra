using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The numbers of riding: who carries him, where he sits, how fast each pet goes and what a ram and a dive are worth.</summary>
    public sealed class PetRideRulesTests
    {
        private static readonly string[] Kinds = { BondIds.QuartzGuide, BondIds.AshWarden, BondIds.StormSkimmer, BondIds.NeonJackal, BondIds.VioletWyvern };

        [Test]
        public void EverySaddleSitsOnABoneOfItsPetAndUnderTheSky()
        {
            foreach (string kind in Kinds)
                for (int stage = PetStageRules.Senior; stage <= PetStageRules.Master; stage++)
                {
                    SaddlePoint[] s = PetRideRules.Saddle(kind, stage);
                    string who = kind + " " + stage;
                    Assert.AreEqual(PetRideRules.Points, s.Length, who);
                    Vector3 seat = s[PetRideRules.Seat].At;
                    Assert.AreEqual(0f, seat.x, 0.001f, who + " the seat lies in the middle");
                    Assert.Greater(seat.y, 1f, who);
                    Assert.Less(seat.y, PetStageRules.Size(kind, stage).High, who + " the seat lies on the back, not above its highest point");
                    Assert.Less(s[PetRideRules.HoldL].At.x, 0f, who);
                    Assert.Greater(s[PetRideRules.HoldR].At.x, 0f, who);
                    Assert.AreEqual(-s[PetRideRules.FootL].At.x, s[PetRideRules.FootR].At.x, 0.001f, who);
                    Assert.Greater(s[PetRideRules.HoldL].At.z, seat.z, who + " he holds on in front of him");
                    Assert.Less(s[PetRideRules.FootL].At.y, seat.y - 0.4f, who + " his feet hang below the seat");
                    // His arms and legs have to reach: he is about 1.78 m tall.
                    Assert.Less(Vector3.Distance(seat + new Vector3(0f, 0.55f, 0.1f), s[PetRideRules.HoldL].At), 0.95f, who + " arm");
                    Assert.Less(Vector3.Distance(seat + new Vector3(-0.1f, 0.05f, 0f), s[PetRideRules.FootL].At), 1.02f, who + " leg");
                }
        }

        [Test]
        public void AMasterIsFasterThanASeniorAndAGallopFasterThanATrot()
        {
            foreach (string kind in Kinds)
            {
                Assert.Greater(PetRideRules.Run(kind, PetStageRules.Senior, true), PetRideRules.Run(kind, PetStageRules.Senior, false) * 1.5f, kind);
                Assert.Greater(PetRideRules.Run(kind, PetStageRules.Master, true), PetRideRules.Run(kind, PetStageRules.Senior, true), kind);
                Assert.Greater(PetRideRules.Run(kind, PetStageRules.Senior, true), 14f, kind + " is faster than he can sprint");
            }
        }

        [Test]
        public void WhoFliesDoesNotLeapAndWhoLeapsDoesNotFly()
        {
            int fly = 0;
            foreach (string kind in Kinds)
            {
                bool wings = PetRideRules.Flies(kind);
                if (wings) fly++;
                Assert.AreEqual(!wings, PetRideRules.LeapHeight(kind, PetStageRules.Senior) > 0f, kind);
                Assert.AreEqual(wings, PetRideRules.Climb(kind, PetStageRules.Senior, false) > 0f, kind);
                if (wings) Assert.Greater(PetRideRules.Fly(kind, PetStageRules.Senior, true), PetRideRules.Fly(kind, PetStageRules.Senior, false), kind);
            }
            Assert.AreEqual(3, fly, "Glint, Skein and the wyvern");
            Assert.Greater(PetRideRules.LeapHeight(BondIds.NeonJackal, PetStageRules.Master), PetRideRules.LeapHeight(BondIds.NeonJackal, PetStageRules.Senior));
        }

        [Test]
        public void ALeapReachesItsHeight()
        {
            const float g = 22f;
            float v = PetRideRules.LeapSpeed(5f, g), y = 0f, top = 0f;
            for (int i = 0; i < 400; i++)
            {
                y += v * 0.005f;
                v -= g * 0.005f;
                top = Mathf.Max(top, y);
            }
            Assert.AreEqual(5f, top, 0.12f);
            Assert.AreEqual(0f, PetRideRules.LeapSpeed(-1f, g));
        }

        [Test]
        public void ItTurnsOnTheSpotFirstAndWideAtAGallop()
        {
            Assert.AreEqual(1f, PetRideRules.Through(0f));
            Assert.AreEqual(0f, PetRideRules.Through(180f));
            Assert.AreEqual(PetRideRules.Through(60f), PetRideRules.Through(-60f), 0.0001f);
            for (int stage = PetStageRules.Senior; stage <= PetStageRules.Master; stage++)
                Assert.Greater(PetRideRules.Turn(stage, 0f, 20f), PetRideRules.Turn(stage, 20f, 20f) * 1.8f);
            Assert.Greater(PetRideRules.Turn(PetStageRules.Senior, 0f, 20f), PetRideRules.Turn(PetStageRules.Master, 0f, 20f), "a great beast turns slower");
        }

        [Test]
        public void TheTiltsKeepTheirLimits()
        {
            for (float up = -60f; up <= 60f; up += 5f)
                for (float along = 0f; along <= 50f; along += 10f)
                {
                    float n = PetRideRules.Nose(up, along);
                    Assert.LessOrEqual(Mathf.Abs(n), 52f);
                    if (up > 1f) Assert.Less(n, 0f, "it climbs with its nose up");
                    if (up < -1f) Assert.Greater(n, 0f, "it dives with its nose down");
                }
            for (float yaw = -400f; yaw <= 400f; yaw += 50f)
            {
                Assert.LessOrEqual(Mathf.Abs(PetRideRules.Bank(yaw, 30f, true)), 42f);
                Assert.LessOrEqual(Mathf.Abs(PetRideRules.Bank(yaw, 30f, false)), 11f);
            }
            Assert.AreEqual(0f, PetRideRules.Bank(300f, 0f, true), "nobody leans while standing");
        }

        [Test]
        public void ABlowFromItsBackIsWorthMoreWithSpeedAndHeight()
        {
            foreach (string kind in Kinds)
                Assert.Greater(PetRideRules.Ram(kind, 20f, 20f), PetRideRules.Ram(kind, 11f, 20f), kind);
            Assert.Greater(PetRideRules.DiveWorth(30f), PetRideRules.DiveWorth(3f));
            Assert.AreEqual(PetRideRules.DiveWorth(30f), PetRideRules.DiveWorth(300f), "a dive from the clouds is worth no more than one from a tower");
            Assert.Greater(PetRideRules.DiveReach(PetStageRules.Master), PetRideRules.DiveReach(PetStageRules.Senior));
        }

        [Test]
        public void TheSaddleShieldsHimButNeverWholly()
        {
            for (int stage = PetStageRules.Baby; stage <= PetStageRules.Master; stage++)
            {
                Assert.Greater(PetRideRules.Shelter(stage), 0.4f);
                Assert.Less(PetRideRules.Shelter(stage), 1f);
            }
            Assert.Less(PetRideRules.Shelter(PetStageRules.Master), PetRideRules.Shelter(PetStageRules.Senior));
        }

        [Test]
        public void HisHipsReachTheSeatOfEveryPetHoweverHighItIs()
        {
            foreach (string kind in Kinds)
                for (int stage = PetStageRules.Senior; stage <= PetStageRules.Master; stage++)
                {
                    SaddlePoint[] saddle = PetRideRules.Saddle(kind, stage);
                    HumanoidPose pose = new HumanoidPose(RigLayout.From(Appearance.Malik()));
                    for (int i = 0; i < 90; i++)
                    {
                        PoseInput p = PoseInput.Idle();
                        p.Ride = RidePose.Beast;
                        p.Grounded = false;
                        p.RideAnchors = 31;
                        p.SeatPos = saddle[PetRideRules.Seat].At;
                        p.HandleL = saddle[PetRideRules.HoldL].At;
                        p.HandleR = saddle[PetRideRules.HoldR].At;
                        p.PegL = saddle[PetRideRules.FootL].At;
                        p.PegR = saddle[PetRideRules.FootR].At;
                        pose.Solve(ref p, 1f / 60f);
                    }
                    Assert.That(pose.HipsPosition.y, Is.EqualTo(HipsOver(saddle)).Within(0.06f), kind + " stage " + stage);
                }
        }

        /// <summary>Where the middle of his hips lies when he sits: a hand above the skin of its back.</summary>
        private static float HipsOver(SaddlePoint[] saddle) { return saddle[PetRideRules.Seat].At.y + 0.13f; }

        [Test]
        public void TheBodyThatMustFitIsAsTallAsHimOnItsBack()
        {
            foreach (string kind in Kinds)
                for (int stage = PetStageRules.Senior; stage <= PetStageRules.Master; stage++)
                {
                    float h = PetRideRules.Height(kind, stage);
                    Assert.Greater(h, PetRideRules.Saddle(kind, stage)[PetRideRules.Seat].At.y + 0.8f, kind);
                    Assert.Greater(h, PetRideRules.Radius(stage) * 2f, kind + " a standing capsule");
                    // The camera looks at him: from high enough that the animal under him never hides him, and near enough to see him.
                    float back = PetRideRules.CameraBack(stage), pitch = (PlayerCamera.FootPitch + PetRideRules.CameraTilt(stage)) * Mathf.Deg2Rad;
                    float over = PetRideRules.CameraOver(stage) + Mathf.Sin(pitch) * back, away = Mathf.Cos(pitch) * back;
                    Assert.Greater(Mathf.Atan2(over, away) * Mathf.Rad2Deg, 24f, kind + " the camera looks down on him");
                    Assert.Less(Mathf.Atan2(over + 0.6f, away) * Mathf.Rad2Deg - pitch * Mathf.Rad2Deg, 27f, kind + " his feet stay in the picture");
                    Assert.Less(away, 6.5f, kind + " he is large enough to be seen");
                }
        }
    }
}
