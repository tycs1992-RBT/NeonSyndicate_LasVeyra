using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The rules of the hit star, the parry star, the braided cable and the crown of a fusion (pure, no engine needed).</summary>
    public class BattleFxHitRulesTests
    {
        private static readonly WarFamily[] All = { WarFamily.Ember, WarFamily.Storm, WarFamily.Void, WarFamily.Glass };

        [Test]
        public void LightHeavyAndChargedAreThreeSteps()
        {
            Assert.AreEqual(0, BattleFxHitRules.Tier(0.5f));
            Assert.AreEqual(1, BattleFxHitRules.Tier(1f));
            Assert.AreEqual(2, BattleFxHitRules.Tier(1.6f));
            Assert.Less(BattleFxHitRules.Size(0), BattleFxHitRules.Size(1) * 0.7f, "a light hit is clearly smaller");
            Assert.Greater(BattleFxHitRules.Size(2), BattleFxHitRules.Size(1) * 1.35f, "a charged hit is clearly bigger");
        }

        [Test]
        public void AStrongerBlowThrowsMoreSplintersAndSparksInEveryFamily()
        {
            foreach (WarFamily f in All)
            {
                int light = BattleFxHitRules.Splinters(f, 0, false), heavy = BattleFxHitRules.Splinters(f, 1, false), charged = BattleFxHitRules.Splinters(f, 2, false);
                Assert.GreaterOrEqual(light, 2, f + ": a few real splinters even for a light blow");
                Assert.Greater(heavy, light, f + " heavy");
                Assert.Greater(charged, heavy, f + " charged");
                Assert.LessOrEqual(charged, 8, f + ": never a crowd of them");
                Assert.Less(BattleFxHitRules.Splinters(f, 2, true), charged, f + ": reduced effects take some away");
            }
            Assert.Greater(BattleFxHitRules.Sparks(1, false), BattleFxHitRules.Sparks(0, false));
            Assert.Greater(BattleFxHitRules.Sparks(2, false), BattleFxHitRules.Sparks(1, false));
        }

        [Test]
        public void AHordeNeverHoldsMoreThanSixtySplinters()
        {
            Assert.AreEqual(60, BattleFxHitRules.SpikeCap);
            Assert.AreEqual(8, BattleFxHitRules.Allowed(8, 0));
            Assert.AreEqual(3, BattleFxHitRules.Allowed(8, 57));
            Assert.AreEqual(0, BattleFxHitRules.Allowed(8, 60));
            Assert.AreEqual(0, BattleFxHitRules.Allowed(8, 75));
        }

        [Test]
        public void EachFamilyHasItsOwnShapeOfSplinter()
        {
            Assert.Greater(BattleFxHitRules.Thick(WarFamily.Ember), BattleFxHitRules.Thick(WarFamily.Glass) * 1.8f, "slag is thick, a blade of Glass thin");
            Assert.Greater(BattleFxHitRules.Thick(WarFamily.Void), BattleFxHitRules.Thick(WarFamily.Storm) * 2.5f, "a slab against a spike");
            Assert.Greater(BattleFxHitRules.Length(WarFamily.Glass, 0, 0f), BattleFxHitRules.Length(WarFamily.Glass, 1, 1f), "one blade of Glass is the long one");
            Assert.Greater(BattleFxHitRules.Length(WarFamily.Glass, 0, 0.5f), BattleFxHitRules.Length(WarFamily.Void, 0, 0.5f) * 2f, "long blades against short slabs");
            foreach (WarFamily f in All)
            {
                // Seen from 3 m a light splinter must still be a hand long, and a charged one never taller than a man.
                Assert.Greater(BattleFxHitRules.Length(f, 1, 0f) * BattleFxHitRules.Size(0), 0.15f, f + " light");
                Assert.Less(BattleFxHitRules.Length(f, 0, 1f) * BattleFxHitRules.Size(2), 1.4f, f + " charged");
            }
        }

        [Test]
        public void ASplinterShootsOutStandsAndBreaks()
        {
            Assert.AreEqual(0f, BattleFxHitRules.Out(0f), 1e-5f);
            Assert.Greater(BattleFxHitRules.Out(BattleFxHitRules.Grow), 0.99f, "out within " + BattleFxHitRules.Grow + " s");
            Assert.LessOrEqual(BattleFxHitRules.Out(BattleFxHitRules.Grow * 1.7f), 1.13f, "a little over, never a jump");
            Assert.AreEqual(1f, BattleFxHitRules.Out(0.3f), 1e-4f, "then still");
            foreach (WarFamily f in All)
            {
                Assert.Greater(BattleFxHitRules.Stand(f, 0f), BattleFxHitRules.Grow, f + ": it stands before it breaks");
                Assert.Less(BattleFxHitRules.Stand(f, 1f), 0.25f, f + ": it breaks soon, it does not fade as a sheet");
            }
            Assert.Less(BattleFxHitRules.CoreSeconds, 0.1f, "the core is very short");
        }

        [Test]
        public void BodyIsDarkLitFaceAndEdgeAreSaturatedAndNeverWhite()
        {
            foreach (WarFamily f in All)
            {
                Color body = BattleFxHitRules.Body(f), lit = BattleFxHitRules.Lit(f), edge = BattleFxHitRules.Edge(f);
                Assert.Less(Mathf.Max(body.r, Mathf.Max(body.g, body.b)), 0.35f, f + ": a dark body");
                Assert.Greater(BattleFxHitRules.Saturation(body), 0.7f, f + ": dark, but of its colour");
                Assert.Greater(BattleFxHitRules.Saturation(lit), 0.8f, f + " lit face");
                Assert.Greater(BattleFxHitRules.Saturation(edge), 0.75f, f + ": an edge that stays a colour at twice a white wall");
                Assert.Greater(Mathf.Max(lit.r, Mathf.Max(lit.g, lit.b)), Mathf.Max(body.r, Mathf.Max(body.g, body.b)) * 2.5f, f + ": the faces differ, so it has depth");
            }
            Assert.That(BattleFxFamilyRules.Hue(BattleFxHitRules.Edge(WarFamily.Ember)), Is.InRange(10f, 30f), "lava orange, not yellow");
        }

        [Test]
        public void TheThreeFacesOfASplinterStandApartAndTakeDifferentLight()
        {
            Vector2 a = BattleFxHitRules.Corner(0, 0.4f), b = BattleFxHitRules.Corner(1, 0.4f), c = BattleFxHitRules.Corner(2, 0.4f), d = BattleFxHitRules.Corner(3, 0.4f);
            Assert.AreEqual(1f, a.magnitude, 1e-4f);
            Assert.AreEqual((a - b).magnitude, (b - c).magnitude, 1e-3f, "three even sides");
            Assert.AreEqual(0f, (a - d).magnitude, 1e-3f, "the fourth corner is the first again");
            Assert.Greater(BattleFxHitRules.Shade(Vector3.up, Vector3.up), 0.99f);
            Assert.Less(BattleFxHitRules.Shade(Vector3.down, Vector3.up), 0.01f);
            Assert.That(BattleFxHitRules.Shade(Vector3.right, Vector3.up), Is.InRange(0.2f, 0.3f));
        }

        [Test]
        public void AtNightTheBodyIsTurnedDown()
        {
            Assert.AreEqual(1f, BattleFxHitRules.NightBody(1f), 1e-5f);
            Assert.AreEqual(1f, BattleFxHitRules.NightBody(0f), 1e-5f, "no eye known: day");
            Assert.That(BattleFxHitRules.NightBody(3.5f), Is.InRange(0.5f, 0.62f));
            Assert.That(MarkFusionRules.NightLamp(3.5f), Is.InRange(0.35f, 0.45f));
            Assert.AreEqual(1f, MarkFusionRules.NightLamp(1f), 1e-5f);
        }

        [Test]
        public void TheParryStarStandsBetweenTheChestsNeverAtTheKnees()
        {
            Assert.AreEqual(11.2f, BattleFxHitRules.ParryHeight(10f, 10f), 1e-4f, "a point on the floor is lifted to 1.2 m");
            Assert.AreEqual(11.2f, BattleFxHitRules.ParryHeight(10f, 10.5f), 1e-4f, "a point at the knee too");
            Assert.AreEqual(11.3f, BattleFxHitRules.ParryHeight(10f, 11.3f), 1e-4f, "a point at the chest stays");
            Assert.AreEqual(11.4f, BattleFxHitRules.ParryHeight(10f, 12.5f), 1e-4f, "a point over the head comes down");
            Assert.AreEqual(0.35f, BattleFxHitRules.ParryReach(0.2f), 1e-4f);
            Assert.AreEqual(0.6f, BattleFxHitRules.ParryReach(1.2f), 1e-4f, "halfway to the attacker");
            Assert.AreEqual(0.7f, BattleFxHitRules.ParryReach(5f), 1e-4f, "never far from his own chest");
        }

        [Test]
        public void TheParryRingOpensOnceAndSlows()
        {
            Assert.AreEqual(0.12f, BattleFxHitRules.ParryRing(0f), 1e-4f);
            Assert.AreEqual(0.62f, BattleFxHitRules.ParryRing(1f), 1e-4f);
            float last = 0f, lastStep = 1f;
            for (int i = 0; i <= 10; i++)
            {
                float r = BattleFxHitRules.ParryRing(i / 10f);
                Assert.Greater(r, last, "it only opens");
                if (i > 0) { Assert.LessOrEqual(r - last, lastStep + 1e-5f, "and slows"); lastStep = r - last; }
                last = r;
            }
            Assert.LessOrEqual(BattleFxHitRules.ParryRingSeconds, 0.25f);
        }

        [Test]
        public void TheCableOfTheWhipIsNeverWiderThanTwentyCentimetres()
        {
            Assert.AreEqual(0.2f, BattleFxHitRules.CableWidth, 1e-5f);
            for (int s = 0; s < BattleFxHitRules.CableStrands; s++)
            {
                for (int i = 0; i <= 40; i++)
                {
                    Vector2 off = BattleFxHitRules.CableOffset(i / 40f, s, 9f, 0.07f);
                    Assert.LessOrEqual(off.magnitude + BattleFxHitRules.CableDark * 0.5f, BattleFxHitRules.CableWidth * 0.5f + 1e-4f, "strand " + s + " at " + i);
                }
                Assert.AreEqual(0f, BattleFxHitRules.CableOffset(0f, s, 9f, 0f).magnitude, 1e-4f, "the braid closes at the fist");
                Assert.AreEqual(0f, BattleFxHitRules.CableOffset(1f, s, 9f, 0f).magnitude, 1e-3f, "and at the far end");
            }
            Vector2 a = BattleFxHitRules.CableOffset(0.5f, 0, 9f, 0f), b = BattleFxHitRules.CableOffset(0.5f, 1, 9f, 0f);
            Assert.Greater((a - b).magnitude, 0.08f, "the strands lie apart in the middle: a braid, not one line");
        }

        [Test]
        public void TheCrownOfAFusionHasAnEmptyMiddleAndStaysAColour()
        {
            Assert.Greater(MarkFusionRules.CrownHole, 0.25f, "more than half of its width is empty: one sees who is hit");
            Assert.Greater(MarkFusionRules.CrownRidge, MarkFusionRules.CrownHole);
            for (int i = 0; i < 28; i++)
            {
                Assert.Greater(MarkFusionRules.CrownRadius(i), MarkFusionRules.CrownRidge, "ray " + i);
                Assert.LessOrEqual(MarkFusionRules.CrownRadius(i), 0.5f, "ray " + i);
            }
            Assert.AreNotEqual(MarkFusionRules.CrownRadius(0), MarkFusionRules.CrownRadius(1), "rays, not a round ring");
            Color pale = MarkFusionRules.CrownColor(new Color(0.80f, 0.92f, 1f, 1f));
            Assert.Greater(BattleFxHitRules.Saturation(pale), 0.85f, "a pale light is made a colour");
            Assert.LessOrEqual(Mathf.Max(pale.r, Mathf.Max(pale.g, pale.b)), 1.6f + 1e-4f);
            Assert.LessOrEqual(pale.a, 0.5f, "never more than half covering");
            Assert.LessOrEqual(MarkFusionRules.LineLight, 2f, "at most twice a white wall");
            Assert.AreEqual(0f, MarkFusionRules.CrownColor(new Color(0f, 0f, 0f, 1f)).a, 1e-5f);
        }

        [Test]
        public void TheGhostOfASlipIsDarkCrystal()
        {
            Assert.That(BattleFxHitRules.GhostInside, Is.InRange(0.5f, 0.75f), "dark enough to read by day, not a black cut-out");
            Assert.AreEqual(3, AnswerFeel.SlipGhosts);
            Assert.AreEqual(0.45f, AnswerFeel.SlipGhostFade, 1e-5f);
        }

        [Test]
        public void TheCoresOfTheFamiliesAreNoLongerWhite()
        {
            foreach (WarFamily f in All) Assert.Greater(BattleFxHitRules.Saturation(BattleFxFamilyRules.Core(f)), 0.6f, f.ToString());
        }
    }
}
