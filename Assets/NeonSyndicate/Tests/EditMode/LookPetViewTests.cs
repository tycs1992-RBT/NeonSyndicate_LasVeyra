using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>Look Revamp: a pet never stands between the player and the fight.</summary>
    public sealed class LookPetViewTests
    {
        private static readonly Vector3 Camera = new Vector3(0.5f, 1.9f, -4.4f), Malik = new Vector3(0f, 1.3f, 0f);

        private static float Gone(Vector3 at) { return CompanionViewRules.Gone(Camera, Malik, CompanionViewRules.HeroWindow, at); }

        [Test]
        public void WhatCoversMalikVanishesAndTheRestOfTheBodyStays()
        {
            Assert.That(Gone(Vector3.Lerp(Camera, Malik, 0.7f)), Is.EqualTo(CompanionViewRules.Most).Within(0.001f), "a wing right before him");
            Assert.That(Gone(Camera + Vector3.forward * 0.4f), Is.EqualTo(CompanionViewRules.Most).Within(0.001f), "right before the lens");
            Assert.That(Gone(Vector3.Lerp(Camera, Malik, 0.7f) + Vector3.right * 2.2f), Is.EqualTo(0f), "the same wing, two metres beside him");
            Assert.That(Gone(Vector3.Lerp(Camera, Malik, 0.7f) + Vector3.up * 2.2f), Is.EqualTo(0f), "and above his head");
        }

        [Test]
        public void APetBesideOnHisShoulderOrAtTheEnemyStaysSolid()
        {
            Assert.That(Gone(Malik + new Vector3(-0.2f, 0.35f, -0.05f)), Is.EqualTo(0f), "a baby on his shoulder");
            Assert.That(Gone(Malik + new Vector3(1.1f, -0.8f, 0.2f)), Is.EqualTo(0f), "at his feet");
            Assert.That(Gone(new Vector3(0f, 1.5f, 6f)), Is.EqualTo(0f), "at the enemy");
            Assert.That(CompanionViewRules.Gone(Camera, Malik, 0f, Vector3.Lerp(Camera, Malik, 0.6f)), Is.EqualTo(0f), "no window, no hole");
        }

        [Test]
        public void AFlyerClimbsOutOfThePictureInAFight()
        {
            Vector3 cam = new Vector3(0.5f, 1.7f, -2f);
            Assert.That(CompanionViewRules.Hover(1.7f, false), Is.EqualTo(1.7f));
            float high = CompanionViewRules.Hover(1.7f, true);
            Vector3 up = new Vector3(0f, high, 0f) - cam;
            Assert.That(Mathf.Atan2(up.y, up.z) * Mathf.Rad2Deg, Is.GreaterThan(35f), "above the upper edge of the picture");
        }
    }
}
