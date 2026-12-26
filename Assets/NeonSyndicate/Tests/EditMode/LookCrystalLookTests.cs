using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The pure parts of the crystal look: the shapes the HUD pictures are painted from and the shown words.</summary>
    public sealed class LookCrystalLookTests
    {
        private static void InRange(Vector2 v, string what)
        {
            Assert.That(v.x, Is.InRange(0f, 1f), what + " brightness");
            Assert.That(v.y, Is.InRange(0f, 1.0001f), what + " body");
        }

        [Test]
        public void EveryShapeStaysBetweenNothingAndFull()
        {
            for (int big = 0; big < 2; big++)
            {
                int s = big == 0 ? CrystalShapes.SmallSize : CrystalShapes.PanelSize;
                for (int y = 0; y < s; y++)
                    for (int x = 0; x < s; x++)
                    {
                        InRange(CrystalShapes.PanelBody(x + 0.5f, y + 0.5f, big == 0), "panel body");
                        InRange(CrystalShapes.PanelLight(x + 0.5f, y + 0.5f, big == 0), "panel light");
                    }
            }
            for (int y = 0; y < CrystalShapes.BarHeight; y++)
                for (int x = 0; x < CrystalShapes.BarWidth; x++)
                {
                    InRange(CrystalShapes.BarBack(x + 0.5f, y + 0.5f), "bar back");
                    InRange(CrystalShapes.BarFill(x + 0.5f, y + 0.5f), "bar fill");
                    InRange(CrystalShapes.BarCuts(x + 0.5f, y + 0.5f), "bar cuts");
                }
            for (int j = 0; j <= 40; j++)
                for (int i = 0; i <= 40; i++)
                {
                    float u = i / 20f - 1f, v = j / 20f - 1f;
                    InRange(CrystalShapes.Gem(u, v), "gem");
                    Vector2 rim = CrystalShapes.GemRim(u, v);
                    Assert.That(rim.x, Is.InRange(0f, 1f), "gem rim brightness");
                    Assert.That(rim.y, Is.InRange(0f, 1.5f), "gem rim body (the painter clamps the bright seam)");
                    InRange(CrystalShapes.RingFace(u, v, 0.5f), "ring");
                    InRange(CrystalShapes.Socket(u, v), "socket");
                    InRange(CrystalShapes.Glow(u, v), "glow");
                    InRange(CrystalShapes.LanternFrame(u, v), "lantern frame");
                    InRange(CrystalShapes.LanternLight(u, v), "lantern light");
                    Color c = CrystalShapes.Coin(u, v);
                    Assert.That(c.a, Is.InRange(0f, 1f), "coin");
                }
        }

        [Test]
        public void ThePanelCornersAreCutAway()
        {
            float s = CrystalShapes.PanelSize;
            Assert.That(CrystalShapes.PanelBody(0.5f, 0.5f, false).y, Is.EqualTo(0f), "top left");
            Assert.That(CrystalShapes.PanelBody(s - 0.5f, s - 0.5f, false).y, Is.EqualTo(0f), "bottom right");
            Assert.That(CrystalShapes.PanelBody(s * 0.5f, s * 0.5f, false).y, Is.EqualTo(1f), "the middle is whole");
            Assert.That(CrystalShapes.Cut(1f, 1f, 64f, 64f, 14f, 6f), Is.LessThan(0f));
            Assert.That(CrystalShapes.Cut(32f, 32f, 64f, 64f, 14f, 6f), Is.GreaterThan(0f));
            Assert.That(CrystalShapes.Coin(0.99f, 0.99f).a, Is.EqualTo(0f), "the coin has no corners");
            Assert.That(CrystalShapes.Coin(0f, 0f).a, Is.GreaterThan(0.9f), "the coin is solid in the middle");
        }

        [Test]
        public void DenserGlassNeverLetsMoreLightThrough()
        {
            Assert.That(CrystalShapes.Dense(0f), Is.EqualTo(0f));
            Assert.That(CrystalShapes.Dense(1f), Is.EqualTo(1f));
            float last = 0f;
            for (int i = 1; i <= 20; i++)
            {
                float d = CrystalShapes.Dense(i / 20f);
                Assert.That(d, Is.GreaterThan(last), "step " + i);
                Assert.That(d, Is.GreaterThanOrEqualTo(i / 20f - 0.0001f), "never thinner than asked");
                last = d;
            }
        }

        [Test]
        public void MoneyIsCountedInVeyAndNeverWithADollarSign()
        {
            Assert.That(LookWords.Coins(5000), Does.EndWith(" " + LookWords.Coin));
            Assert.That(LookWords.Coins(5000), Does.Not.Contain("$"));
            Assert.That(MathUtil.Money(1200), Is.EqualTo(LookWords.Coins(1200)));
            Assert.That(LookWords.LoneAmount(LookWords.Coins(250)), Is.True, "an amount alone gets the coin picture");
            Assert.That(LookWords.LoneAmount("Pay " + LookWords.Coins(250)), Is.False, "a sentence keeps the word");
            Assert.That(LookWords.LoneAmount(null), Is.False);
            Assert.That(LookWords.LoneAmount("vey"), Is.False);
        }

        [Test]
        public void OldCityWordsAreShownAsWardenWords()
        {
            Assert.That(LookWords.Shown("BUSTED"), Is.EqualTo("BOUND"));
            Assert.That(LookWords.Shown("Police Scanner"), Is.EqualTo("Warden Horn"));
            Assert.That(LookWords.Shown("Officer Valez"), Is.EqualTo("Captain Valez"));
            Assert.That(LookWords.Shown("Mara Solane (phone)"), Is.EqualTo("Mara Solane (slate)"));
            Assert.That(LookWords.Shown("Go to LVPD Central now"), Does.Not.Contain("LVPD"));
            Assert.That(LookWords.Shown("Luma"), Is.EqualTo("Luma"), "other words stay as they are");
            Assert.That(LookWords.Shown(null), Is.Null.Or.Empty);
        }
    }
}
