using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The rite at a Veyari stone: the cocoon never closes over Malik, the camera goes round once and ends before the new shape.</summary>
    public sealed class RiteRulesTests
    {
        private static readonly string[] Pets = { BondIds.QuartzGuide, BondIds.AshWarden, BondIds.StormSkimmer, BondIds.NeonJackal, BondIds.VioletWyvern };

        private static float Lift(string pet, int stage) { return pet == BondIds.StormSkimmer || pet == BondIds.VioletWyvern ? PetStageRules.Hover(stage) : 0f; }

        [Test]
        public void TheCocoonLeavesHimRoom()
        {
            foreach (string pet in Pets)
                for (int s = PetStageRules.Junior; s < PetStageRules.Count; s++)
                {
                    float tall = PetStageRules.BodyHeight(pet, s), place = RiteRules.Place(tall);
                    Assert.GreaterOrEqual(place - RiteRules.Cocoon(tall) - RiteRules.HandStand, 0.8f, pet + " " + s + ": he stands in the cocoon");
                    Assert.LessOrEqual(place + RiteRules.CameraAway(PetStageRules.Size(pet, s), Lift(pet, s)), 16.5f, pet + " " + s + ": the camera leaves the free ground of the stone");
                    Vector3 beside = RiteRules.Beside(tall, PetStageRules.Size(pet, s), PetStageRules.HalfWidth(s)) - new Vector3(0f, 0f, place);
                    Assert.Greater(Mathf.Abs(Vector3.Dot(beside, RiteRules.Dir(RiteRules.Heading + 90f))), PetStageRules.HalfWidth(s) + 0.5f, pet + " " + s + ": he stands in the new shape");
                    Assert.Greater(new Vector2(beside.x, beside.z + place).magnitude, 1.6f, pet + " " + s + ": he stands in the stone");
                }
        }

        [Test]
        public void TheCameraGoesRoundOnceAndEndsBeforeTheNewShape()
        {
            Assert.AreEqual(360f, RiteRules.CameraTurn(RiteRules.RoundTo) - RiteRules.CameraTurn(RiteRules.RoundFrom), 0.01f);
            float last = -999f;
            for (float t = 0f; t <= 10f; t += 0.05f)
            {
                float a = RiteRules.CameraTurn(t);
                Assert.GreaterOrEqual(a, last - 0.001f, "it never goes back, second " + t);
                last = a;
            }
            // Behind the stone nothing can be seen: that lasts less than half a second.
            float hidden = 0f;
            for (float t = 0f; t <= 10f; t += 0.01f)
                if (Mathf.Abs(RiteRules.CameraTurn(t) - 180f) < 19f) hidden += 0.01f;
            Assert.Less(hidden, 0.45f);
            // The new shape is seen from the front half when the cocoon breaks, and at the end.
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(RiteRules.CameraTurn(RiteRules.Break), RiteRules.Heading)), 65f);
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(RiteRules.CameraTurn(10f), RiteRules.Heading)), 50f);
            foreach (string pet in Pets)
                for (int s = PetStageRules.Junior; s < PetStageRules.Count; s++)
                {
                    PetSize size = PetStageRules.Size(pet, s);
                    float tall = PetStageRules.BodyHeight(pet, s), place = RiteRules.Place(tall);
                    Vector3 end = RiteRules.Camera(9.5f, tall, size, Lift(pet, s)), look = RiteRules.CameraLook(9.5f, tall, size, Lift(pet, s));
                    Assert.Greater(end.z, place + 2f, "in front of the stone");
                    Assert.Less(end.y, look.y, "looking up at it");
                    Assert.Greater(end.y, 0.3f, "over the ground");
                    for (float t = RiteRules.Cut; t <= 10f; t += 0.25f)
                    {
                        Vector3 away = RiteRules.Camera(t, tall, size, Lift(pet, s)) - new Vector3(0f, 0f, place);
                        away.y = 0f;
                        Assert.Greater(away.magnitude, RiteRules.Cocoon(tall) + 0.9f, pet + " " + s + ": outside the cocoon at " + t);
                        Assert.Greater(away.magnitude, size.Front + 2f, pet + " " + s + ": before the snout at " + t);
                    }
                }
        }

        [Test]
        public void TheMomentsComeInOrder()
        {
            Assert.Less(RiteRules.Cut, RiteRules.HandOff + 0.01f);
            Assert.Less(RiteRules.HandOff, RiteRules.Palms);
            Assert.Less(RiteRules.Palms, RiteRules.ShrinkFrom);
            Assert.Less(RiteRules.ShrinkFrom, RiteRules.Closed);
            Assert.Less(RiteRules.Closed, RiteRules.Break);
            Assert.Less(RiteRules.Break, RiteRules.TitleAt);
            Assert.LessOrEqual(RiteRules.TitleAt + RiteRules.TitleFor, PetStageRules.RiteSeconds + 0.5f);
            Assert.AreEqual(0f, RiteRules.InLight(0.5f));
            Assert.AreEqual(RiteRules.ShrinkShare, RiteRules.InLight(RiteRules.Closed), 1e-4f);
            Assert.AreEqual(RiteRules.ShrinkShare, RiteRules.InLight(RiteRules.Break), 1e-4f);
            Assert.AreEqual(0f, RiteRules.InLight(RiteRules.Break + RiteRules.GrowIn), 1e-4f);
        }

        [Test]
        public void EveryPetCanBecomeAMasterByItsBond()
        {
            int high = PetStageRules.MasterPetLevel, trust = PetStageRules.MasterTrust;
            Assert.IsTrue(PetStageRules.Ready(PetStageRules.Senior, high, 1, BondIds.RankHarmonized, trust));
            Assert.IsFalse(PetStageRules.Ready(PetStageRules.Senior, high - 1, 5, BondIds.RankHarmonized, trust));
            Assert.IsFalse(PetStageRules.Ready(PetStageRules.Senior, high, 5, BondIds.RankHarmonized, trust - 1));
            Assert.AreEqual("", PetStageRules.Missing(PetStageRules.Senior, high, 1, BondIds.RankHarmonized, trust));
            StringAssert.Contains("trust " + trust, PetStageRules.Missing(PetStageRules.Senior, high, 1, BondIds.RankHarmonized, 100));
            Assert.LessOrEqual(BondRules.TrustFloor(BondIds.RankAwakened), trust, "the trust of an Awakened pet");
        }

        [Test]
        public void TheMeasuredBodiesGrowWithEveryStage()
        {
            foreach (string pet in Pets)
                for (int s = 1; s < PetStageRules.Count; s++)
                {
                    PetSize small = PetStageRules.Size(pet, s - 1), big = PetStageRules.Size(pet, s);
                    Assert.Greater(big.High, small.High * 1.3f, pet + " " + s);
                    Assert.Greater(big.Long, small.Long * 1.3f, pet + " " + s);
                    Assert.GreaterOrEqual(big.High, PetStageRules.BodyHeight(pet, s), pet + " " + s + ": the crown counts");
                    Assert.IsNotEmpty(PetStageRules.Does(s));
                }
        }

        [Test]
        public void TheCameraRisesOverARockLikeACrane()
        {
            float[] need = new float[RiteRules.CraneCount];
            Assert.Greater((RiteRules.CraneCount - 1) * RiteRules.CraneStep, PetRiteSeconds, "the whole rite is looked at");
            for (float t = 0f; t < PetRiteSeconds; t += 0.1f) Assert.AreEqual(0f, RiteRules.Crane(need, t), 1e-5f, "nothing in the way: it stays where it is");
            need[28] = 2f;
            need[29] = 3f;
            float last = 0f;
            for (float t = 0f; t < PetRiteSeconds; t += 1f / 60f)
            {
                float up = RiteRules.Crane(need, t);
                if (t > RiteRules.Cut + 0.1f) Assert.Less(Mathf.Abs(up - last), 0.075f, "no jump at " + t);
                last = up;
            }
            Assert.GreaterOrEqual(RiteRules.Crane(need, 28 * RiteRules.CraneStep), 2f - 1e-3f);
            Assert.GreaterOrEqual(RiteRules.Crane(need, 29 * RiteRules.CraneStep), 3f - 1e-3f);
            Assert.GreaterOrEqual(RiteRules.Crane(need, 28.5f * RiteRules.CraneStep), 3f - 1e-3f, "between two steps it is already up");
            Assert.AreEqual(0f, RiteRules.Crane(need, 4f), 1e-4f, "long before, it is not");
            need[20] = 50f;
            Assert.LessOrEqual(RiteRules.Crane(need, 5f), RiteRules.CraneMost);
            Assert.AreEqual(0f, RiteRules.Crane(null, 5f));
        }

        private const float PetRiteSeconds = 10f;
    }
}
