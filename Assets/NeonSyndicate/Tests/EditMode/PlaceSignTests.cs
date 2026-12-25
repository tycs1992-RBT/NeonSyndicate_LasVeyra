using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The signs in the sky over the hidden places: they hang clear of every way one walks and are big enough to be seen from afar.</summary>
    public class PlaceSignTests
    {
        private static readonly PlaceId[] Signed = { PlaceId.Kiln, PlaceId.Tide, PlaceId.Cage, PlaceId.Rime, PlaceId.Well };

        [Test]
        public void EveryPlaceOnTheGroundHasASignAndTheChoirHangsByItself()
        {
            Assert.AreEqual(0, PlaceSignRules.Pieces(PlaceId.Choir).Count);
            foreach (PlaceId id in Signed)
            {
                List<SignPiece> all = PlaceSignRules.Pieces(id);
                int crystals = 0;
                float low = float.MaxValue, high = 0f;
                foreach (SignPiece p in all)
                {
                    if (p.Family >= 0) crystals++;
                    Assert.That(p.Family, Is.InRange(-1, 3));
                    // 30 m since the pictures from 560 m: at 17 m three of the five signs were a handful of dots.
                    Assert.That(p.Tall, Is.InRange(3f, 30f), id + ": seen from afar, but not a second tower");
                    low = Mathf.Min(low, p.At.y - p.Tall * 0.5f);
                    high = Mathf.Max(high, p.At.y + p.Tall);
                }
                Assert.GreaterOrEqual(crystals, 8, id.ToString());
                Assert.LessOrEqual(all.Count, 40, id + " must stay cheap");
                Assert.GreaterOrEqual(high, 60f, id + " must rise over the land around it");
                Assert.Greater(PlaceSignRules.Turn(id), 0f);
                Assert.GreaterOrEqual(low, 33f, id + " must not reach down to where he stands");
            }
        }

        [Test]
        public void TheCageAndTheRimeKeepFreeOfTheirHighestFloor()
        {
            foreach (SignPiece p in PlaceSignRules.Pieces(PlaceId.Cage))
            {
                float out_ = new Vector2(p.At.x, p.At.z).magnitude;
                Assert.IsTrue(out_ > 24f || p.At.y > 104f, "the top ring at 78 m stays free");
            }
            foreach (SignPiece p in PlaceSignRules.Pieces(PlaceId.Rime)) Assert.Greater(p.At.y - p.Tall * 0.5f, PlaceRimePlan.ButteTop + 2f, "one walks on the butte");
        }

        [Test]
        public void TheTowerOfTheVeilShowsOnlyFromAfarAndOnlyOutside()
        {
            for (float t = 0f; t < 20f; t += 0.7f)
            {
                Assert.AreEqual(0f, PlaceSignRules.Mirage(40f, t, 0f), 1e-5f, "it is gone when one comes near");
                Assert.AreEqual(0f, PlaceSignRules.Mirage(600f, t, 1f), 1e-5f, "in the Veil the real one stands");
                Assert.That(PlaceSignRules.Mirage(600f, t, 0f), Is.InRange(0.4f, 0.95f), "from afar it never leaves quite");
            }
        }
    }
}
