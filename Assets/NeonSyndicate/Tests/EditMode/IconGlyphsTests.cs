using System;
using System.Diagnostics;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The pure shapes of the icons: every id of every kind has a glyph of its own, no two of one kind are nearly the same
    /// picture, nothing is painted outside the plate, painting is quick, and the names, counts and colours agree with the
    /// game's own tables.
    /// </summary>
    public class IconGlyphsTests
    {
        private const int Small = 32, Full = 128;

        private static float Apart(float[] a, float[] b)
        {
            float d = 0f;
            for (int i = 0; i < a.Length; i++) d += Math.Abs(a[i] - b[i]);
            return d / a.Length;
        }

        [Test]
        public void EveryIdOfEveryKindHasItsOwnGlyph()
        {
            IconPainter painter = new IconPainter();
            int total = 0;
            for (int k = 0; k < IconGlyphs.Kinds; k++)
            {
                IconKind kind = (IconKind)k;
                Assert.Greater(IconGlyphs.Count(kind), 0, kind.ToString());
                float[] plain = painter.Cover(kind, -1, Small);
                for (int id = 0; id < IconGlyphs.Count(kind); id++, total++)
                {
                    string what = kind + " " + id;
                    Assert.IsNotEmpty(IconGlyphs.Name(kind, id), what);
                    Assert.Greater(IconGlyphs.Glyph(kind, id).Parts.Count, 0, what);
                    float[] cover = painter.Cover(kind, id, Small);
                    float sum = 0f;
                    for (int i = 0; i < cover.Length; i++) sum += cover[i];
                    Assert.Greater(sum / cover.Length, 0.04f, what + " is nearly empty");
                    Assert.Greater(Apart(cover, plain), 0.03f, what + " is the plain gem");
                    int family = IconGlyphs.FamilyOf(kind, id);
                    Assert.IsTrue(family >= 0 && family <= 3, what);
                }
            }
            Assert.AreEqual(155, total);
        }

        [Test]
        public void NoTwoGlyphsOfOneKindAreNearlyTheSame()
        {
            IconPainter painter = new IconPainter();
            for (int k = 0; k < IconGlyphs.Kinds; k++)
            {
                IconKind kind = (IconKind)k;
                int n = IconGlyphs.Count(kind);
                float[][] cover = new float[n][];
                for (int id = 0; id < n; id++) cover[id] = painter.Cover(kind, id, Small);
                for (int a = 0; a < n; a++)
                    for (int b = a + 1; b < n; b++)
                        Assert.Greater(Apart(cover[a], cover[b]), 0.04f, IconGlyphs.Name(kind, a) + " and " + IconGlyphs.Name(kind, b) + " (" + kind + ") look alike");
            }
        }

        [Test]
        public void NothingIsPaintedOutsideThePlate()
        {
            IconPainter painter = new IconPainter();
            byte[] px = new byte[Full * Full * 4];
            for (int k = 0; k < IconGlyphs.Kinds; k++)
            {
                IconKind kind = (IconKind)k;
                float[] plate = painter.Plate(kind, Full);
                float[] plateSmall = painter.Plate(kind, Small);
                for (int id = -1; id < IconGlyphs.Count(kind); id++)
                {
                    string what = kind + " " + id;
                    painter.Paint(kind, id, IconGlyphs.FamilyOf(kind, id), Full, px, false);
                    for (int i = 0; i < plate.Length; i++)
                        if (plate[i] <= 0f && px[i * 4 + 3] != 0) Assert.Fail(what + " paints outside its plate at pixel " + i);
                    // And the plate cuts next to nothing off the glyph.
                    float[] cover = painter.Cover(kind, id, Small);
                    float all = 0f, lost = 0f;
                    for (int i = 0; i < cover.Length; i++) { all += cover[i]; lost += cover[i] * (1f - plateSmall[i]); }
                    Assert.Less(lost / Math.Max(all, 0.001f), 0.05f, what + " reaches over the edge of its plate");
                }
            }
        }

        [Test]
        public void AnIdOutOfRangeIsThePlainGemAndNeverAnError()
        {
            IconPainter painter = new IconPainter();
            byte[] px = new byte[Full * Full * 4];
            for (int k = 0; k < IconGlyphs.Kinds; k++)
            {
                IconKind kind = (IconKind)k;
                float[] low = painter.Cover(kind, -5, Small), high = painter.Cover(kind, 9999, Small);
                Assert.AreEqual(0f, Apart(low, high), kind.ToString());
                Assert.AreEqual("", IconGlyphs.Name(kind, 9999));
                Assert.DoesNotThrow(() => painter.Paint(kind, int.MinValue, 77, Full, px, true));
            }
            Assert.DoesNotThrow(() => painter.Paint((IconKind)99, 0, -3, Full, px, false));
            Assert.AreEqual(0, IconGlyphs.Count((IconKind)99));
        }

        [Test]
        public void PaintingOneIconStaysCheap()
        {
            IconPainter painter = new IconPainter();
            byte[] px = new byte[Full * Full * 4];
            for (int k = 0; k < IconGlyphs.Kinds; k++) painter.Paint((IconKind)k, 0, 0, Full, px, true);
            double worst = 0.0;
            string worstName = "";
            Stopwatch watch = new Stopwatch();
            for (int k = 0; k < IconGlyphs.Kinds; k++)
                for (int id = 0; id < IconGlyphs.Count((IconKind)k); id++)
                {
                    // The best of three, so a pause of the machine is not counted as painting.
                    double best = double.MaxValue;
                    for (int t = 0; t < 3; t++)
                    {
                        watch.Restart();
                        painter.Paint((IconKind)k, id, IconGlyphs.FamilyOf((IconKind)k, id), Full, px, true);
                        best = Math.Min(best, watch.Elapsed.TotalMilliseconds);
                    }
                    if (best > worst) { worst = best; worstName = IconGlyphs.Name((IconKind)k, id); }
                }
            Assert.Less(worst, 12.0, "slowest icon: " + worstName);
        }

        [Test]
        public void PaintingTwiceGivesTheSamePicture()
        {
            IconPainter one = new IconPainter(), two = new IconPainter();
            byte[] a = new byte[Full * Full * 4], b = new byte[Full * Full * 4];
            one.Paint(IconKind.Trait, 21, 0, Full, a, false);
            two.Paint(IconKind.Power, 3, 1, 64, new byte[64 * 64 * 4], false);
            two.Paint(IconKind.Trait, 21, 0, Full, b, false);
            CollectionAssert.AreEqual(a, b);
            // Rows from the bottom are the same rows in the other order.
            one.Paint(IconKind.Trait, 21, 0, Full, b, true);
            for (int x = 0; x < Full * 4; x++) Assert.AreEqual(a[x], b[(Full - 1) * Full * 4 + x]);
        }

        [Test]
        public void TheRarityRingLiesOnThePlate()
        {
            IconPainter painter = new IconPainter();
            byte[] px = new byte[64 * 64 * 4];
            for (int k = 0; k < IconGlyphs.Kinds; k++)
            {
                float[] plate = painter.Plate((IconKind)k, 64);
                painter.PaintRim((IconKind)k, 64, px, false);
                int lit = 0;
                for (int i = 0; i < plate.Length; i++)
                {
                    if (px[i * 4 + 3] > 0) lit++;
                    if (plate[i] <= 0f) Assert.AreEqual(0, px[i * 4 + 3], ((IconKind)k).ToString());
                }
                Assert.Greater(lit, 200, ((IconKind)k).ToString());
            }
        }

        [Test]
        public void NamesCountsAndFamiliesAgreeWithTheGame()
        {
            Assert.AreEqual(12, IconGlyphs.Count(IconKind.Form));
            Assert.AreEqual(CrystalPowerRules.Count, IconGlyphs.Count(IconKind.Power));
            Assert.AreEqual(FacetRules.Count, IconGlyphs.Count(IconKind.Facet));
            Assert.AreEqual(StrainRules.All.Length, IconGlyphs.Count(IconKind.Strain));
            for (int i = 0; i < 12; i++)
            {
                Assert.AreEqual(GauntletRules.Names[i], IconGlyphs.Name(IconKind.Form, i));
                Assert.AreEqual((int)GauntletRules.Family((ArmKind)i), IconGlyphs.FamilyOf(IconKind.Form, i));
                Assert.AreEqual((int)GauntletRules.Family((ArmKind)i), IconGlyphs.FamilyOf(IconKind.Named, i));
            }
            for (int p = 0; p < CrystalPowerRules.Count; p++)
            {
                Assert.AreEqual((int)CrystalPowerRules.FamilyOf(p), IconGlyphs.FamilyOf(IconKind.Power, p), "power " + p);
                for (int f = 0; f < FacetRules.PerPower; f++)
                {
                    Assert.AreEqual(FacetRules.Name(p, f + 1), IconGlyphs.Name(IconKind.Facet, p * 2 + f));
                    Assert.AreEqual((int)CrystalPowerRules.FamilyOf(p), IconGlyphs.FamilyOf(IconKind.Facet, p * 2 + f));
                }
            }
            for (int i = 0; i < StrainRules.All.Length; i++)
            {
                Assert.AreEqual(StrainRules.NameOf(StrainRules.All[i]), IconGlyphs.Name(IconKind.Strain, i));
                Assert.AreEqual((int)StrainRules.FamilyOf(StrainRules.All[i]), IconGlyphs.FamilyOf(IconKind.Strain, i));
            }
        }

        [Test]
        public void TheFamilyColoursAreThoseOfTheScreens()
        {
            for (int f = 0; f < 4; f++)
            {
                float r, g, b;
                IconGlyphs.FamilyRgb(f, out r, out g, out b);
                Color c = CrystalUi.Family((WarFamily)f);
                Assert.AreEqual(c.r, r, 0.0001f);
                Assert.AreEqual(c.g, g, 0.0001f);
                Assert.AreEqual(c.b, b, 0.0001f);
            }
        }
    }
}
