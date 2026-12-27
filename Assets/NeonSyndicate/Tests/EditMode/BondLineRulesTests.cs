using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The Link: whom the line cuts and how hard, where the pet stands, what the bar does.</summary>
    public sealed class BondLineRulesTests
    {
        private static readonly Vector3 Palm = new Vector3(0f, 1.2f, 0f), Heart = new Vector3(0f, 1.6f, 8f);

        [Test]
        public void ALineThatRestsOnSomebodyDoesNothing()
        {
            float along, side;
            Vector3 foe = new Vector3(0.1f, 0f, 4f);
            Assert.IsTrue(BondLineRules.Touches(Palm, Heart, foe, Palm, Heart, foe, 0.55f, out along, out side));
            Assert.AreEqual(0.5f, along, 1e-3f);
            Assert.IsFalse(BondLineRules.Cuts(false, 9f, 0f), "nobody moved");
            Assert.IsFalse(BondLineRules.Cuts(true, 9f, 1f), "too slow to cut again");
        }

        [Test]
        public void WalkingRoundTheCrowdCutsEverybodyOnce()
        {
            // He walks a quarter circle round five who stand together, the pet on the far side.
            Vector3[] foes = { new Vector3(0f, 0f, 4f), new Vector3(0.9f, 0f, 4.6f), new Vector3(-0.9f, 0f, 4.4f), new Vector3(0.5f, 0f, 3.2f), new Vector3(-0.6f, 0f, 5.3f) };
            Vector3 middle = new Vector3(0f, 0f, 4.3f), heart = new Vector3(0f, 1.2f, 8.4f);
            int[] cuts = new int[foes.Length];
            float[] last = { -9f, -9f, -9f, -9f, -9f };
            bool[] inside = new bool[foes.Length];
            const float dt = 1f / 60f;
            Vector3 was = Vector3.zero;
            float best = 0f;
            for (int i = 0; i <= 240; i++)
            {
                float t = i * dt, a = (-60f + t * 32f) * Mathf.Deg2Rad;
                Vector3 palm = middle + new Vector3(Mathf.Sin(a), 0f, -Mathf.Cos(a)) * 4.6f + Vector3.up * 1.2f;
                if (i == 0) was = palm;
                Vector3 speed = (palm - was) / dt;
                for (int k = 0; k < foes.Length; k++)
                {
                    float along, side;
                    bool now = BondLineRules.Touches(was, heart, foes[k], palm, heart, foes[k], 0.55f, out along, out side);
                    if (now)
                    {
                        float v = BondLineRules.Across(palm, heart, speed, Vector3.zero, along, Vector3.zero);
                        if (BondLineRules.Cuts(inside[k], t - last[k], v))
                        {
                            cuts[k]++;
                            last[k] = t;
                            best = Mathf.Max(best, v);
                        }
                    }
                    inside[k] = now;
                }
                was = palm;
            }
            for (int k = 0; k < cuts.Length; k++) Assert.That(cuts[k], Is.InRange(1, 2), "enemy " + k);
            Assert.Greater(best, BondLineRules.SlowCut * 0.5f);
        }

        [Test]
        public void ALineThatJumpsOverSomebodyHasPassedHim()
        {
            float along, side;
            Vector3 foe = new Vector3(0f, 0f, 4f), left = new Vector3(-3f, 1.2f, 0f), right = new Vector3(3f, 1.2f, 0f), hl = new Vector3(-3f, 1.6f, 8f), hr = new Vector3(3f, 1.6f, 8f);
            Assert.IsTrue(BondLineRules.Touches(left, hl, foe, right, hr, foe, 0.5f, out along, out side));
            Assert.IsFalse(BondLineRules.Touches(left, hl, foe + Vector3.forward * 9f, right, hr, foe + Vector3.forward * 9f, 0.5f, out along, out side), "behind the pet nothing is cut");
        }

        [Test]
        public void AFasterCutIsAHarderOne()
        {
            for (int s = PetStageRules.Junior; s <= PetStageRules.Master; s++)
            {
                Assert.AreEqual(BondLineRules.Damage(s, 1f), BondLineRules.Damage(s, 0f) * 2f, 1e-3f);
                if (s > PetStageRules.Junior) Assert.Greater(BondLineRules.Damage(s, 0.5f), BondLineRules.Damage(s - 1, 0.5f));
            }
            Assert.AreEqual(0f, BondLineRules.Speed01(1.5f), 1e-4f);
            Assert.AreEqual(1f, BondLineRules.Speed01(6f), 1e-4f);
            Assert.AreEqual(1f, BondLineRules.Points(0.3f), 1e-4f);
            Assert.AreEqual(2f, BondLineRules.Points(1f), 1e-4f);
            Assert.Greater(BondLineRules.Half(BondIds.AshWarden), BondLineRules.Half(BondIds.QuartzGuide));
            Assert.IsFalse(BondLineRules.Holds(PetStageRules.Baby));
            Assert.IsTrue(BondLineRules.Holds(PetStageRules.Junior));
        }

        [Test]
        public void AFullBarLastsTwentySecondsAndAnswersCannotFeedItForEver()
        {
            float bar = 1f, t = 0f;
            while (bar > 0f && t < 60f)
            {
                bar = BondLineRules.Drain(bar, 0.02f);
                t += 0.02f;
            }
            Assert.AreEqual(BondLineRules.FullSeconds, t, 0.1f);
            bar = 0.3f;
            for (int i = 0; i < 40; i++) bar = BondLineRules.Back(bar, 0.4f, 0.16f);
            Assert.AreEqual(0.4f + BondLineRules.MostBack, bar, 1e-3f);
            Assert.AreEqual(0.9f, BondLineRules.Back(0.9f, 0.3f, 0.16f), 1e-4f, "it never takes away");
        }

        [Test]
        public void ThePetSpringsToTheFarSideAndKeepsTheLineTight()
        {
            Vector3 hero = new Vector3(10f, 0f, 10f), middle = hero + Vector3.forward * 4f;
            Vector3 far = BondLineRules.Far(hero, middle, Vector3.right, 0);
            Assert.AreEqual(7.6f, (far - hero).magnitude, 1e-3f);
            Assert.Greater(far.z, middle.z + 2f, "beyond the crowd");
            for (int i = 0; i < 9; i++)
            {
                Vector3 p = BondLineRules.Far(hero, hero + Vector3.right * 40f, Vector3.right, i);
                Assert.That((p - hero).magnitude, Is.InRange(5.99f, 9.01f));
            }
            Assert.AreEqual(30f, BondLineRules.Round(1), 1e-4f);
            Assert.AreEqual(-30f, BondLineRules.Round(2), 1e-4f);
            Assert.AreEqual(60f, BondLineRules.Round(3), 1e-4f);
            Vector3 pet = hero + Vector3.forward * 7f;
            Assert.AreEqual(0f, (BondLineRules.Keep(hero, pet) - pet).magnitude, 1e-4f, "it stands");
            Assert.AreEqual(BondLineRules.ShortTo, (BondLineRules.Keep(hero, hero + Vector3.forward * 2f) - hero).magnitude, 1e-3f);
            Assert.AreEqual(BondLineRules.LongTo, (BondLineRules.Keep(hero, hero + Vector3.forward * 14f) - hero).magnitude, 1e-3f);
            Assert.AreEqual(0f, BondLineRules.Strain(12.9f), 1e-4f);
            Assert.AreEqual(1f, BondLineRules.Strain(16f), 1e-4f);
        }
    }
}
