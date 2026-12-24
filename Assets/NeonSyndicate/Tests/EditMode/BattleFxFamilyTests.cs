using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The plain rules behind the four languages of light: ribbons, colours, how light grows and dies, and what stays on the ground.</summary>
    public class BattleFxFamilyTests
    {
        private static readonly WarFamily[] All = { WarFamily.Ember, WarFamily.Storm, WarFamily.Void, WarFamily.Glass };

        [Test]
        public void ASwingLivesForItsHitWindowAndATenthOfASecondMore()
        {
            Assert.AreEqual(0.10f + 0.12f, BattleFxFamilyRules.SwingLife(0.10f), 1e-5f);
            Assert.AreEqual(0.02f + 0.12f, BattleFxFamilyRules.SwingLife(0f), 1e-5f, "a swing without a window is still drawn for a blink");
            foreach (WarFamily f in All)
            {
                Assert.LessOrEqual(BattleFxFamilyRules.RibbonSeconds(f, 1.6f), 0.21f, f + ": no ribbon hangs longer than the panes of Glass");
                Assert.Greater(BattleFxFamilyRules.RibbonSeconds(f, 0.5f), 0.05f);
            }
            Assert.AreEqual(BattleFxFamilyRules.PaneHang, BattleFxFamilyRules.RibbonSeconds(WarFamily.Glass, 1f), 1e-5f, "panes hang 0.2 s");
            Assert.Less(BattleFxFamilyRules.RibbonSeconds(WarFamily.Storm, 1f), BattleFxFamilyRules.RibbonSeconds(WarFamily.Ember, 1f), "the jagged line is the shortest");
        }

        [Test]
        public void TheRibbonSitsOnTheWeaponOfEveryForm()
        {
            float[] tips = { 0.96f, 0.50f, 0.52f, 0.46f, 0.81f, 2.85f, 1.05f, 0.68f, 0.56f, 1.58f, 2.17f, 0.78f };
            const float arm = 0.268f;
            for (int i = 0; i < tips.Length; i++)
            {
                bool stiff = i != 5 && i != 10;
                float tip = BattleFxFamilyRules.WeaponTip(tips[i], arm, stiff), mid = BattleFxFamilyRules.WeaponMid(tip, arm);
                Assert.LessOrEqual(tip, tips[i] + 1e-4f, "form " + i + ": never beyond the weapon");
                Assert.GreaterOrEqual(tip, arm + 0.12f - 1e-4f, "form " + i + ": past the fist");
                Assert.Less(mid, tip - 0.1f, "form " + i + ": a ribbon has a width");
                Assert.GreaterOrEqual(mid, arm * 0.7f - 1e-4f, "form " + i + ": never back on the forearm, where it would cover his body");
            }
            Assert.LessOrEqual(BattleFxFamilyRules.WeaponTip(2.85f, arm, false), 1f, "a hanging whip is not stiff");
        }

        [Test]
        public void EachFamilyGrowsAndDiesItsOwnWay()
        {
            // Ember swells for 0.12 s and is gone 0.6 s later.
            Assert.Less(BattleFxFamilyRules.Bright(WarFamily.Ember, 0.02f, false), BattleFxFamilyRules.Bright(WarFamily.Ember, 0.12f, false));
            Assert.AreEqual(1f, BattleFxFamilyRules.Bright(WarFamily.Ember, 0.12f, false), 1e-4f);
            Assert.Greater(BattleFxFamilyRules.Bright(WarFamily.Ember, 0.5f, false), 0f);
            Assert.AreEqual(0f, BattleFxFamilyRules.Bright(WarFamily.Ember, 0.73f, false), 1e-4f);
            // Storm is on in the first frame, flickers three times and is gone in 0.15 s.
            Assert.AreEqual(1f, BattleFxFamilyRules.Bright(WarFamily.Storm, 0f, false), 1e-4f);
            int dips = 0;
            bool low = false;
            for (float t = 0f; t < 0.15f; t += 0.001f)
            {
                bool now = BattleFxFamilyRules.Bright(WarFamily.Storm, t, false) < 0.5f;
                if (now && !low) dips++;
                low = now;
            }
            Assert.AreEqual(3, dips);
            Assert.AreEqual(0f, BattleFxFamilyRules.Bright(WarFamily.Storm, 0.15f, false), 1e-4f);
            // With reduced effects Storm never flickers: it only fades.
            float last = 2f;
            for (float t = 0f; t < 0.16f; t += 0.005f)
            {
                float b = BattleFxFamilyRules.Bright(WarFamily.Storm, t, true);
                Assert.LessOrEqual(b, last + 1e-5f);
                last = b;
            }
            // The Void is dark first, then shows its rim.
            Assert.AreEqual(0f, BattleFxFamilyRules.Bright(WarFamily.Void, 0.05f, false), 1e-4f);
            Assert.Greater(BattleFxFamilyRules.Bright(WarFamily.Void, 0.12f, false), 0.8f);
            // Glass is one glint.
            Assert.AreEqual(1f, BattleFxFamilyRules.Bright(WarFamily.Glass, 0.04f, false), 1e-4f);
            Assert.AreEqual(0f, BattleFxFamilyRules.Bright(WarFamily.Glass, 0.4f, false), 1e-4f);
            foreach (WarFamily f in All) Assert.AreEqual(0f, BattleFxFamilyRules.Bright(f, -1f, false));
        }

        [Test]
        public void NoFamilySparkIsYellowAndTheFourAreToldApartByColour()
        {
            foreach (WarFamily f in All)
                for (int i = 0; i <= 10; i++)
                {
                    Color c = BattleFxFamilyRules.Spark(f, i / 10f);
                    float max = Mathf.Max(c.r, Mathf.Max(c.g, c.b)), min = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
                    if (max - min < 0.12f) continue;
                    float hue = BattleFxFamilyRules.Hue(c);
                    Assert.IsFalse(hue > 42f && hue < 75f, f + " spark at " + i + " is yellow (hue " + hue + ")");
                }
            float ember = BattleFxFamilyRules.Hue(BattleFxFamilyRules.Deep(WarFamily.Ember)), storm = BattleFxFamilyRules.Hue(BattleFxFamilyRules.Deep(WarFamily.Storm));
            float dark = BattleFxFamilyRules.Hue(BattleFxFamilyRules.Deep(WarFamily.Void)), glass = BattleFxFamilyRules.Hue(BattleFxFamilyRules.Deep(WarFamily.Glass));
            Assert.Less(ember, 20f, "deep red");
            Assert.That(storm, Is.InRange(160f, 190f), "teal");
            Assert.That(dark, Is.InRange(255f, 290f), "violet");
            Assert.That(glass, Is.InRange(195f, 225f), "pale blue");
            Assert.That(BattleFxFamilyRules.Hue(BattleFxFamilyRules.Core(WarFamily.Ember)), Is.InRange(15f, 40f), "an orange core, not a yellow one");
            for (int pane = 0; pane < 12; pane++)
            {
                Color r = BattleFxFamilyRules.Rainbow(pane);
                Assert.GreaterOrEqual(Mathf.Min(r.r, Mathf.Min(r.g, r.b)), 0.59f, "the rainbow stays pale");
            }
            Assert.AreNotEqual(BattleFxFamilyRules.Rainbow(0), BattleFxFamilyRules.Rainbow(1));
        }

        [Test]
        public void VoidCrystalShowsSixTenthsOfItsLightAtNight()
        {
            Assert.AreEqual(1f, BattleFxFamilyRules.VoidShare(0f), 1e-5f);
            Assert.AreEqual(0.6f, BattleFxFamilyRules.VoidShare(1f), 1e-5f);
            Assert.AreEqual(0.6f, BattleFxFamilyRules.VoidShare(3f), 1e-5f);
            Assert.AreEqual(0.8f, BattleFxFamilyRules.VoidShare(0.5f), 1e-5f);
        }

        [Test]
        public void ReducedEffectsHalveThePiecesAndAStrongBlowThrowsMore()
        {
            Assert.AreEqual(10, BattleFxFamilyRules.Count(10, 1f, false));
            Assert.AreEqual(5, BattleFxFamilyRules.Count(10, 1f, true));
            Assert.AreEqual(16, BattleFxFamilyRules.Count(10, 1.6f, false));
            Assert.AreEqual(16, BattleFxFamilyRules.Count(10, 9f, false), "power is capped");
            Assert.GreaterOrEqual(BattleFxFamilyRules.Count(1, 0.1f, true), 1);
        }

        [Test]
        public void AGroundTraceIsNeverARingALineOrACone()
        {
            Vector2[] a = new Vector2[BattleFxFamilyRules.TraceSegments], b = new Vector2[BattleFxFamilyRules.TraceSegments];
            float[] w = new float[BattleFxFamilyRules.TraceSegments];
            foreach (WarFamily f in All)
                for (int seed = 1; seed < 40; seed++)
                {
                    const float size = 1.5f;
                    int n = BattleFxFamilyRules.Trace(f, seed * 977, size, a, b, w);
                    Assert.That(n, Is.InRange(5, BattleFxFamilyRules.TraceSegments), f + " pieces");
                    float minX = 9f, maxX = -9f, minY = 9f, maxY = -9f, bend = 0f;
                    for (int i = 0; i < n; i++)
                    {
                        Assert.Greater(w[i], 0f);
                        Assert.Less(w[i], size * 0.07f, f + ": thin pieces, never a filled zone");
                        Assert.Greater((b[i] - a[i]).magnitude, 0.01f);
                        minX = Mathf.Min(minX, Mathf.Min(a[i].x, b[i].x)); maxX = Mathf.Max(maxX, Mathf.Max(a[i].x, b[i].x));
                        minY = Mathf.Min(minY, Mathf.Min(a[i].y, b[i].y)); maxY = Mathf.Max(maxY, Mathf.Max(a[i].y, b[i].y));
                        bend = Mathf.Max(bend, Mathf.Abs(Vector2.Dot((b[i] - a[i]).normalized, Vector2.right)));
                    }
                    Assert.Less(maxX - minX, size * 2.6f, f + ": it stays about its size");
                    Assert.Less(maxY - minY, size * 2.6f);
                    Assert.Less(BattleFxFamilyRules.Roundness(a, b, n), 0.62f, f + " seed " + seed + ": it must not run around its middle like a ring");
                    Assert.Greater(bend, 0.3f, f + " seed " + seed + ": it must not be one straight line");
                    Assert.Greater(maxX - minX, size * 0.25f, f + " seed " + seed + ": it has a breadth, so it is no line");
                }
        }

        [Test]
        public void ARingWouldBeCaughtByTheRoundnessRule()
        {
            Vector2[] a = new Vector2[24], b = new Vector2[24];
            for (int i = 0; i < 24; i++)
            {
                float u = i * Mathf.PI * 2f / 24f, v = (i + 1) * Mathf.PI * 2f / 24f;
                a[i] = new Vector2(Mathf.Sin(u), Mathf.Cos(u));
                b[i] = new Vector2(Mathf.Sin(v), Mathf.Cos(v));
            }
            Assert.Greater(BattleFxFamilyRules.Roundness(a, b, 24), 0.95f);
        }

        [Test]
        public void TheSameSeedDrawsTheSameTraceAndAnotherSeedADifferentOne()
        {
            Vector2[] a = new Vector2[24], b = new Vector2[24], c = new Vector2[24], d = new Vector2[24];
            float[] w = new float[24];
            int n = BattleFxFamilyRules.Trace(WarFamily.Storm, 5, 1f, a, b, w), m = BattleFxFamilyRules.Trace(WarFamily.Storm, 5, 1f, c, d, w);
            Assert.AreEqual(n, m);
            for (int i = 0; i < n; i++) Assert.AreEqual(b[i], d[i]);
            BattleFxFamilyRules.Trace(WarFamily.Storm, 6, 1f, c, d, w);
            Assert.AreNotEqual(b[1], d[1]);
        }

        [Test]
        public void EmberCracksCoolFromTheirFarEndsAndAreBlackAtTheEnd()
        {
            Assert.AreEqual(1f, BattleFxFamilyRules.Heat(0f, 0f), 1e-5f);
            Assert.AreEqual(1f, BattleFxFamilyRules.Heat(0f, 1f), 1e-5f, "all of it is hot when it opens");
            Assert.Less(BattleFxFamilyRules.Heat(0.5f, 1f), BattleFxFamilyRules.Heat(0.5f, 0f));
            Assert.AreEqual(0f, BattleFxFamilyRules.Heat(1f, 0f), 1e-5f);
            float last = 2f;
            for (int i = 0; i <= 20; i++)
            {
                float h = BattleFxFamilyRules.Heat(i / 20f, 0.5f);
                Assert.LessOrEqual(h, last + 1e-5f);
                last = h;
            }
        }

        [Test]
        public void VoidStonesRiseHangAndDropAtOnePointTwoSeconds()
        {
            Assert.AreEqual(0f, BattleFxFamilyRules.Float(0f, 0.5f), 1e-5f);
            Assert.AreEqual(0.5f, BattleFxFamilyRules.Float(0.25f, 0.5f), 0.01f);
            Assert.That(BattleFxFamilyRules.Float(0.8f, 0.5f), Is.InRange(0.46f, 0.54f));
            Assert.Less(BattleFxFamilyRules.Float(1.35f, 0.5f), 0.4f);
            Assert.AreEqual(0f, BattleFxFamilyRules.Float(2f, 0.5f), 1e-5f, "they lie on the floor at the end");
        }

        [Test]
        public void AJaggedLineKeepsItsEndsOnTheWeaponAndTheEmberTailTearsWithAge()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                Assert.AreEqual(0f, BattleFxFamilyRules.Jag(seed, 0, 6));
                Assert.AreEqual(0f, BattleFxFamilyRules.Jag(seed, 6, 6));
                Assert.That(BattleFxFamilyRules.Jag(seed, 3, 6), Is.InRange(-1f, 1f));
                Assert.That(BattleFxFamilyRules.Hash(seed, 3), Is.InRange(0f, 0.99999f));
            }
            for (int slice = 0; slice < 30; slice++)
            {
                Assert.AreEqual(0f, BattleFxFamilyRules.Tear(0.2f, slice), 1e-5f, "the fresh ribbon is whole");
                Assert.Greater(BattleFxFamilyRules.Tear(1f, slice), 0.4f, "the old end is torn");
                Assert.LessOrEqual(BattleFxFamilyRules.Tear(1f, slice), 1f);
            }
        }

        [Test]
        public void ThePatchesAreUnevenAndLongerAlongTheMoveThanAcrossIt()
        {
            foreach (WarFamily f in new[] { WarFamily.Void, WarFamily.Glass })
            {
                int n = f == WarFamily.Glass ? 14 : 6;
                float minR = 9f, maxR = 0f, wide = 0f, tall = 0f;
                for (int i = 0; i < n; i++)
                {
                    Vector2 p = BattleFxFamilyRules.Patch(f, 77, 1f, i, n);
                    minR = Mathf.Min(minR, p.magnitude); maxR = Mathf.Max(maxR, p.magnitude);
                    wide = Mathf.Max(wide, Mathf.Abs(p.x)); tall = Mathf.Max(tall, Mathf.Abs(p.y));
                }
                Assert.Greater(maxR / minR, 1.25f, f + ": a round patch would read as an enemy zone");
                Assert.Greater(tall, wide, f + ": longer along the move");
            }
        }

        [Test]
        public void IceOfGlassIsAquaAndNeverWhite()
        {
            for (int i = 0; i <= 20; i++)
            {
                Color k = BattleFxFamilyRules.IceTone(i / 20f, 1f);
                float max = Mathf.Max(k.r, Mathf.Max(k.g, k.b));
                Assert.Less(k.r, max * 0.5f, "share " + i + ": red under half of the brightest channel, so it never reads white or milk");
                Assert.That(BattleFxFamilyRules.Hue(k), Is.InRange(170f, 205f), "share " + i + " is aqua to teal");
            }
            Assert.Less(BattleFxFamilyRules.IceTone(0f, 1f).g, BattleFxFamilyRules.IceTone(0.5f, 1f).g, "the deep body is darker than the body");
            Assert.Less(BattleFxFamilyRules.IceTone(0.5f, 1f).g, BattleFxFamilyRules.IceTone(1f, 1f).g, "the cut edge is the brightest");
            Assert.AreEqual(0.3f, BattleFxFamilyRules.IceTone(0.5f, 0.3f).a, 1e-5f);
        }

        [Test]
        public void PrismOfAPaneIsColdAndSaturated()
        {
            bool differs = false;
            for (int pane = 0; pane < 40; pane++)
            {
                Color k = BattleFxFamilyRules.IcePrism(pane);
                float max = Mathf.Max(k.r, Mathf.Max(k.g, k.b)), min = Mathf.Min(k.r, Mathf.Min(k.g, k.b)), hue = BattleFxFamilyRules.Hue(k);
                Assert.GreaterOrEqual(max - min, 0.55f, "pane " + pane + " is not pale");
                Assert.That(hue, Is.InRange(140f, 290f), "pane " + pane + " stays between sea green and violet (hue " + hue + ")");
                if (pane > 0 && k != BattleFxFamilyRules.IcePrism(pane - 1)) differs = true;
            }
            Assert.IsTrue(differs, "the colour walks from pane to pane");
        }

        [Test]
        public void APaneIsASheetYouSeeThroughAndNeverABoard()
        {
            float last = 1f;
            for (int i = 0; i <= 40; i++)
            {
                float age = i * BattleFxFamilyRules.PaneHang / 40f, cover = BattleFxFamilyRules.PaneCover(age);
                Assert.LessOrEqual(cover, 0.35f, "never more than a third covered");
                Assert.LessOrEqual(cover, last + 1e-5f, "it only thins out");
                if (age <= 0.1f) Assert.GreaterOrEqual(cover, 0.15f, "a sheet for its first tenth of a second");
                last = cover;
            }
            Assert.LessOrEqual(BattleFxFamilyRules.PaneCover(BattleFxFamilyRules.PaneHang), 0.05f, "almost gone when it breaks");
            Assert.AreEqual(1f, BattleFxFamilyRules.PaneEdge(0f), 1e-5f);
            Assert.Less(BattleFxFamilyRules.PaneEdge(BattleFxFamilyRules.PaneHang), 0.35f);
            Assert.AreEqual(0f, BattleFxFamilyRules.PaneInside(0.05f), 1e-5f, "edge on: no lines inside, so no bar");
            Assert.AreEqual(0f, BattleFxFamilyRules.PaneInside(-0.05f), 1e-5f);
            Assert.AreEqual(1f, BattleFxFamilyRules.PaneInside(0.9f), 1e-5f);
            Assert.AreEqual(1f, BattleFxFamilyRules.PaneInside(-0.9f), 1e-5f, "both sides of a pane count");
        }
    }
}
