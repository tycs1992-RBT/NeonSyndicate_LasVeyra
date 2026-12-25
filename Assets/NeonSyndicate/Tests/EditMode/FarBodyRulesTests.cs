using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The bodies of the far moves: big enough to see from behind the hero, in the colours of their family.</summary>
    public class FarBodyRulesTests
    {
        [Test]
        public void EveryFormHasAWholeBodyWithinItsBudget()
        {
            for (int form = 0; form < FarBodyRules.Forms; form++)
            {
                float[] parts = FarBodyRules.Parts(form);
                Assert.AreEqual(0, parts.Length % FarBodyRules.Stride, "form " + form);
                Assert.GreaterOrEqual(parts.Length / FarBodyRules.Stride, 6, "form " + form);
                Assert.LessOrEqual(FarBodyRules.Triangles(parts, FarBodyRules.Twins(form)) + FarBodyRules.Triangles(FarBodyRules.Crown(FarBodyRules.Family(form)), 1), FarBodyRules.MostTriangles, "form " + form);
                bool dark = false, lit = false;
                for (int i = 0; i < parts.Length; i += FarBodyRules.Stride)
                {
                    if (parts[i] > 0.5f) lit = true; else dark = true;
                    Vector3 way = new Vector3(parts[i + 4], parts[i + 5], parts[i + 6]).normalized;
                    // A part that points exactly along x has no side to build its ring on.
                    Assert.Greater(Vector3.Cross(way, Vector3.right).magnitude, 0.03f, "form " + form + " part " + i / FarBodyRules.Stride);
                    Assert.GreaterOrEqual(parts[i + 10], 4f);
                    Assert.Greater(parts[i + 7], 0.2f);
                }
                Assert.IsTrue(dark && lit, "form " + form + " needs a body and an edge");
            }
        }

        [Test]
        public void EveryBodyIsThickEnoughOnTheScreen()
        {
            for (int form = 0; form < FarBodyRules.Forms; form++)
            {
                Assert.GreaterOrEqual(FarBodyRules.Thick(form), 0.25f);
                Assert.GreaterOrEqual(FarBodyRules.Length(form), 1.2f);
                Assert.GreaterOrEqual(FarBodyRules.Pixels(FarBodyRules.Thick(form) * FarBodyRules.Grow(14f), 14f), 26f, "form " + form);
            }
            Assert.AreEqual(1f, FarBodyRules.Grow(0f), 1e-4f);
            Assert.LessOrEqual(FarBodyRules.Grow(100f), 1.6f);
        }

        [Test]
        public void ColoursStayInTheirFamilyAndNeverTurnWhiteOrPink()
        {
            Assert.Less(Mathf.Max(FarBodyRules.VoidBody.r, FarBodyRules.VoidBody.g, FarBodyRules.VoidBody.b), 0.12f);
            Assert.Less(FarBodyRules.VoidEdge.r, FarBodyRules.VoidEdge.b * 0.6f, "more red than that reads as pink");
            for (int f = 0; f < 4; f++)
                for (int e = 0; e < 2; e++)
                {
                    Color c = FarBodyRules.Tone((WarFamily)f, e == 1);
                    float low = Mathf.Min(c.r, c.g, c.b), high = Mathf.Max(c.r, c.g, c.b);
                    if (FarBodyRules.Bright((WarFamily)f, e == 1)) Assert.Less(low, high * 0.2f, "a bright part must be a saturated colour");
                    else Assert.Less(high, 0.25f, "a dark part must stay dark");
                    Color g = FarBodyRules.Glow((WarFamily)f, e == 1);
                    Assert.LessOrEqual(Mathf.Max(g.r, g.g, g.b), 1.2f);
                }
            Assert.AreEqual(0.125f, FarBodyRules.EmberFill, 1e-5f);
            Assert.AreEqual(0.4f / 1.6f, FarBodyRules.RimShare(1.6f), 1e-4f);
            Assert.LessOrEqual(FarBodyRules.RimShare(0.3f), 0.45f);
            Assert.AreEqual(1f - (1f - 0.35f) * 0.5f, FarBodyRules.SlipKeep, 1e-5f);
        }

        [Test]
        public void TimesHoldTheirFloor()
        {
            Assert.AreEqual(0.18f, FarBodyRules.ShotSeconds(0f), 1e-5f);
            Assert.AreEqual(0.5f, FarBodyRules.ShotSeconds(0.5f), 1e-5f);
            Assert.AreEqual(0f, FarBodyRules.BiteSize(0f, false));
            Assert.AreEqual(1f, FarBodyRules.BiteSize(0.2f, false), 1e-4f);
            Assert.LessOrEqual(FarBodyRules.BiteSize(0.06f, true), 1.0001f);
            Assert.AreEqual(0f, FarBodyRules.BiteSize(FarBodyRules.BiteSeconds, false));
            for (int f = 0; f < 4; f++) Assert.AreEqual(0, FarBodyRules.Crown((WarFamily)f).Length % FarBodyRules.Stride);
        }
    }
}
