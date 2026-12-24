using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The number that carries how hard and with which crystal a body was struck.</summary>
    public sealed class HitTintTests
    {
        [Test]
        public void StrengthAndCrystalComeBackAsTheyWentIn()
        {
            for (int crystal = 0; crystal <= 4; crystal++)
                for (int s = 0; s <= 10; s++)
                {
                    float strength = s * 0.1f;
                    float packed = HitTint.Pack(strength, crystal);
                    if (strength > 0.05f && HitTint.Crystal(packed) != crystal) Assert.Fail("crystal " + crystal + " at " + strength + " came back as " + HitTint.Crystal(packed));
                    if (Mathf.Abs(HitTint.Strength(packed) - strength) > 0.02f) Assert.Fail("strength " + strength + " of crystal " + crystal + " came back as " + HitTint.Strength(packed));
                }
        }

        [Test]
        public void EveryCrystalHasItsOwnLight()
        {
            for (int a = 1; a <= 4; a++)
                for (int b = a + 1; b <= 4; b++)
                {
                    Color x = HitTint.Light(a);
                    Color y = HitTint.Light(b);
                    float apart = Mathf.Abs(x.r - y.r) + Mathf.Abs(x.g - y.g) + Mathf.Abs(x.b - y.b);
                    if (apart < 0.4f) Assert.Fail("crystals " + a + " and " + b + " look alike: " + x + " and " + y);
                }
        }
    }
}
