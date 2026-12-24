using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>Look Revamp: a pet never stands between the player and the fight.</summary>
    public sealed class LookPetViewTests
    {
        private static readonly Vector3 Camera = new Vector3(0.5f, 1.7f, -2f), Look = Vector3.forward, Malik = new Vector3(0f, 1.3f, 0f);

        [Test]
        public void WingsInFrontOfTheAimDissolve()
        {
            float span = CompanionViewRules.Span(0.45f, true);
            Assert.That(CompanionViewRules.Fade(Camera, Look, Malik, new Vector3(1.2f, 1.7f, 0.4f), span, true), Is.GreaterThan(0.6f));
            Assert.That(CompanionViewRules.Fade(Camera, Look, Malik, Camera + Vector3.forward * 0.3f, span, false), Is.EqualTo(CompanionViewRules.Most));
        }

        [Test]
        public void APetBesideBehindOrFarAwayStaysSolid()
        {
            Assert.That(CompanionViewRules.Fade(Camera, Look, Malik, new Vector3(0.9f, 0.3f, 0.2f), CompanionViewRules.Span(0.3f, false), false), Is.LessThan(0.2f), "Glint at Malik's feet");
            Assert.That(CompanionViewRules.Fade(Camera, Look, Malik, new Vector3(0f, 2f, -6f), 1.2f, true), Is.EqualTo(0f), "behind the camera");
            Assert.That(CompanionViewRules.Fade(Camera, Look, Malik, new Vector3(0f, 1.5f, 12f), 1.2f, true), Is.EqualTo(0f), "at the enemy");
        }

        [Test]
        public void AFlyerClimbsOutOfThePictureInAFight()
        {
            Assert.That(CompanionViewRules.Hover(1.7f, false), Is.EqualTo(1.7f));
            float high = CompanionViewRules.Hover(1.7f, true);
            Vector3 up = new Vector3(0f, high, 0f) - Camera;
            Assert.That(Mathf.Atan2(up.y, up.z) * Mathf.Rad2Deg, Is.GreaterThan(35f), "above the upper edge of the picture");
        }
    }
}
