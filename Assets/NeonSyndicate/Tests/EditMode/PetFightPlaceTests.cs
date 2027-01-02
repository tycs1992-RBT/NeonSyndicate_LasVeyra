using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>In a fight the pet stands where the camera behind him sees it: beside or behind the enemy, never in front of him.</summary>
    public sealed class PetFightPlaceTests
    {
        /// <summary>The fight camera: some metres behind him, looking at the enemy; half of the picture is about 45 degrees wide.</summary>
        private static float Angle(Vector3 hero, Vector3 foe, Vector3 pet, float behind, out float ahead)
        {
            Vector3 look = (foe - hero).normalized, cam = hero - look * behind, to = pet - cam;
            ahead = Vector3.Dot(to, look);
            return Mathf.Atan2(Mathf.Abs(Vector3.Dot(to, new Vector3(look.z, 0f, -look.x))), ahead) * Mathf.Rad2Deg;
        }

        [Test]
        public void ItStandsInThePictureAndNeverBetweenCameraAndHero()
        {
            foreach (float far in new[] { 1.6f, 2.5f, 5f, 9f })
                for (int stage = PetStageRules.Junior; stage <= PetStageRules.Master; stage++)
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector3 hero = new Vector3(10f, 0f, -4f), foe = hero + new Vector3(0.6018f, 0f, 0.7986f) * far;
                        Vector3 pet = PetFightPlace.Spot(hero, foe, side, stage);
                        float ahead, a = Angle(hero, foe, pet, 4.5f + stage, out ahead);
                        Assert.Less(a, 40f, "in the picture: " + far + " m, stage " + stage);
                        Assert.Greater(a, 9f, "not on top of him: " + far + " m, stage " + stage);
                        Assert.Greater(ahead, 3.5f, "ahead of the camera");
                        Assert.Greater((pet - hero).magnitude, PetStageRules.BodyRadius(stage) + 0.9f, "never inside him");
                        Assert.AreEqual(foe.y, pet.y, 0.001f);
                    }
        }

        [Test]
        public void ABigOneTowersBehindTheEnemyAsTheCameraSeesHim()
        {
            Vector3 hero = new Vector3(3f, 0.2f, 8f);
            foreach (float turn in new[] { 0f, 65f, 200f })
                foreach (float far in new[] { 1.2f, 3f, 7f, 11f })
                    foreach (float off in new[] { -40f, 0f, 40f })
                        for (int stage = PetStageRules.Senior; stage <= PetStageRules.Master; stage++)
                            for (int side = -1; side <= 1; side += 2)
                            {
                                float a = turn * Mathf.Deg2Rad, b = (turn + off) * Mathf.Deg2Rad;
                                Vector3 look = new Vector3(Mathf.Sin(a), -0.15f, Mathf.Cos(a)), camera = hero + new Vector3(-look.x, 0.42f, -look.z) * 4.6f;
                                Vector3 foe = hero + new Vector3(Mathf.Sin(b), 0f, Mathf.Cos(b)) * far;
                                Vector3 at = PetFightPlace.Behind(look, hero, foe, side, stage);
                                string where = "turn " + turn + ", " + far + " m, " + off + " degrees, stage " + stage + ", side " + side;
                                Vector3 toFoe = foe - camera, toPet = at - camera;
                                Assert.Greater(toPet.x * look.x + toPet.z * look.z, toFoe.x * look.x + toFoe.z * look.z + 1f, "behind the enemy: " + where);
                                Assert.Less((at - foe).magnitude, 9f, "near enough to strike: " + where);
                                // On one of the two sides it is always seen; straight ahead on both.
                                bool here = PetFightPlace.Good(camera, look, hero, foe, at, stage);
                                bool there = PetFightPlace.Good(camera, look, hero, foe, PetFightPlace.Behind(look, hero, foe, -side, stage), stage);
                                Assert.IsTrue(off == 0f ? here && there : here || there, "seen: " + where);
                            }
        }

        [Test]
        public void AWideEnemyPushesItFurtherOutAndItStaysInThePicture()
        {
            Vector3 camera = new Vector3(0f, 2f, -4.6f), look = Vector3.forward, hero = Vector3.zero;
            for (int stage = PetStageRules.Senior; stage <= PetStageRules.Master; stage++)
                foreach (float far in new[] { 3f, 5f, 8f })
                {
                    Vector3 foe = new Vector3(0f, 0f, far);
                    Vector3 slim = PetFightPlace.Behind(look, hero, foe, 1, stage, 0.4f), wide = PetFightPlace.Behind(look, hero, foe, 1, stage, 1.8f);
                    Assert.Greater(wide.x, slim.x + 0.5f);
                    Assert.Greater(slim.x - PetStageRules.HalfWidth(stage), 1.5f, "the enemy stands free beside it");
                    Assert.IsTrue(PetFightPlace.Good(camera, look, hero, foe, wide, stage), "stage " + stage + " at " + far);
                    Assert.Less(PetFightPlace.Behind(look, hero, foe, -1, stage, 1.8f).x, -slim.x);
                }
        }

        [Test]
        public void ABigOneInTheWayOrOutOfSightIsToldToMove()
        {
            Vector3 camera = new Vector3(0f, 2f, -4.6f), look = Vector3.forward, hero = Vector3.zero;
            Assert.IsFalse(PetFightPlace.Seen(camera, look, hero, new Vector3(0.5f, 0f, -2f), PetStageRules.Master), "between the camera and him");
            Assert.IsFalse(PetFightPlace.Seen(camera, look, hero, new Vector3(4.6f, 0f, 0f), PetStageRules.Master), "beside him, half in the picture");
            Assert.IsFalse(PetFightPlace.Seen(camera, look, hero, new Vector3(0f, 0f, -9f), PetStageRules.Senior), "behind the camera");
            Assert.IsTrue(PetFightPlace.Seen(camera, look, hero, new Vector3(-3f, 0f, 6f), PetStageRules.Master));
            Vector3 foe = new Vector3(0f, 0f, -3f);
            Assert.Greater(PetFightPlace.Behind(look, hero, foe, 1, PetStageRules.Senior).z, 3f, "an enemy at his back does not draw it before the camera");
            Assert.IsFalse(PetFightPlace.Large(PetStageRules.Junior));
        }

        [Test]
        public void TheTwoSidesAreMirrored()
        {
            Vector3 hero = Vector3.zero, foe = new Vector3(0f, 0f, 3f);
            for (int stage = 1; stage < PetStageRules.Count; stage++)
            {
                Vector3 r = PetFightPlace.Spot(hero, foe, 1, stage), l = PetFightPlace.Spot(hero, foe, -1, stage);
                Assert.Greater(r.x, 1f, "plus one is his right");
                Assert.AreEqual(r.x, -l.x, 0.001f);
                Assert.AreEqual(r.z, l.z, 0.001f);
            }
            Assert.IsFalse(float.IsNaN(PetFightPlace.Spot(hero, hero, 1, 1).x), "he stands on the enemy");
        }
    }
}
