using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The plain rules of the stone roads, the lamp posts and the carriage parts of hover cars.</summary>
    public class LookRoadTests
    {
        private static readonly RoadKind[] Kinds = { RoadKind.Street, RoadKind.Avenue, RoadKind.Boulevard, RoadKind.Highway, RoadKind.Rural };

        private static RoadStoneZone ZoneAt(RoadKind kind, float across)
        {
            int lanes; float median; bool parking;
            float width = CityLayout.RoadWidth(kind, out lanes, out median, out parking);
            float lane = kind == RoadKind.Highway ? 3.7f : 3.5f;
            return LookRoadStoneRules.Zone(kind, width * 0.5f, lanes, median, lane, across);
        }

        [Test]
        public void WheelTracksLieWhereTrafficRuns()
        {
            foreach (RoadKind kind in Kinds)
            {
                if (kind == RoadKind.Rural) continue;
                int lanes; float median; bool parking;
                CityLayout.RoadWidth(kind, out lanes, out median, out parking);
                float lane = kind == RoadKind.Highway ? 3.7f : 3.5f;
                for (int k = 0; k < lanes; k++)
                {
                    float c = LookRoadStoneRules.LaneCentre(median, lane, k);
                    Assert.AreEqual(RoadStoneZone.Track, ZoneAt(kind, c), kind + " lane " + k);
                    Assert.AreEqual(RoadStoneZone.Track, ZoneAt(kind, -c), kind + " lane " + k + " other side");
                    Assert.AreNotEqual(RoadStoneZone.Track, ZoneAt(kind, c + lane * 0.5f - 0.3f), kind + " between tracks");
                }
            }
        }

        [Test]
        public void EveryRoadHasItsMiddleAndTownRoadsTheirGutter()
        {
            foreach (RoadKind kind in Kinds)
            {
                int lanes; float median; bool parking;
                float half = CityLayout.RoadWidth(kind, out lanes, out median, out parking) * 0.5f;
                Assert.AreEqual(RoadStoneZone.Middle, ZoneAt(kind, 0.05f), kind.ToString());
                Assert.AreEqual(kind == RoadKind.Rural ? RoadStoneZone.Setts : RoadStoneZone.Gutter, ZoneAt(kind, half - 0.3f), kind.ToString());
                for (float x = 0f; x < half; x += 0.07f) Assert.AreEqual(ZoneAt(kind, x), ZoneAt(kind, -x), kind + " at " + x);
            }
        }

        [Test]
        public void AStreetHasAStandingStripBesideItsLane()
        {
            Assert.AreEqual(RoadStoneZone.LaneCourse, ZoneAt(RoadKind.Street, 3.5f));
            Assert.AreEqual(RoadStoneZone.Standing, ZoneAt(RoadKind.Street, 4.4f));
            Assert.AreEqual(RoadStoneZone.LaneCourse, ZoneAt(RoadKind.Avenue, 0.5f + 3.5f));
            Assert.AreNotEqual(RoadStoneZone.Standing, ZoneAt(RoadKind.Avenue, 4.4f));
        }

        [Test]
        public void FromAfarARoadIsALightBandWithDarkTracksAndADarkEdge()
        {
            float setts = LookRoadStoneRules.Tone(RoadStoneZone.Setts);
            Assert.Less(LookRoadStoneRules.Tone(RoadStoneZone.Track), setts * 0.75f);
            Assert.Less(LookRoadStoneRules.Tone(RoadStoneZone.Gutter), setts * 0.75f);
            Assert.Greater(LookRoadStoneRules.Tone(RoadStoneZone.Middle), setts * 1.15f);
        }

        [Test]
        public void AJunctionsSizeRidesInItsCorners()
        {
            float[] halves = { 4f, 5f, 6.1f, 7.5f, 13f, 13.5f, 20f, 27f };
            foreach (float half in halves)
            {
                for (int s = -4; s <= 4; s++)
                {
                    float local = half * s / 4f;
                    float packed = LookRoadStoneRules.Pack(local, half);
                    Assert.AreEqual(half, LookRoadStoneRules.PackedHalf(packed), 0.07f, "half " + half);
                    Assert.AreEqual(local, LookRoadStoneRules.PackedLocal(packed), 0.004f, "local " + local + " of " + half);
                }
            }
        }

        [Test]
        public void LozengesAreWideApartAndNeverOnAPlantedMedian()
        {
            Assert.AreEqual(0f, LookRoadStoneRules.LozengeEvery(RoadKind.Boulevard, 6f));
            Assert.AreEqual(0f, LookRoadStoneRules.LozengeEvery(RoadKind.Highway, 2f));
            Assert.GreaterOrEqual(LookRoadStoneRules.LozengeEvery(RoadKind.Street, 0f), 8f);
            Assert.Greater(LookRoadStoneRules.LozengeEvery(RoadKind.Rural, 0f), LookRoadStoneRules.LozengeEvery(RoadKind.Street, 0f));
        }

        [Test]
        public void FamilyCrystalsAreDeepAndFourDifferentColours()
        {
            WarFamily[] all = { WarFamily.Ember, WarFamily.Storm, WarFamily.Void, WarFamily.Glass };
            for (int i = 0; i < all.Length; i++)
            {
                Color c = LookRoadStoneRules.Crystal(all[i]);
                Assert.Less(Mathf.Min(c.r, Mathf.Min(c.g, c.b)), 0.35f, all[i] + " must not be near white");
                for (int k = i + 1; k < all.Length; k++)
                {
                    Color o = LookRoadStoneRules.Crystal(all[k]);
                    Assert.Greater(Mathf.Abs(c.r - o.r) + Mathf.Abs(c.g - o.g) + Mathf.Abs(c.b - o.b), 0.4f);
                }
            }
        }

        [Test]
        public void AboutEveryFourthLampPostHangsSomething()
        {
            int hung = 0, all = 0;
            for (int x = -40; x < 40; x++)
                for (int z = -40; z < 40; z++)
                {
                    all++;
                    if (LookRoadStoneRules.LampHangs(x * 31.7f, z * 29.3f)) hung++;
                }
            Assert.Greater(hung, all * 0.15f);
            Assert.Less(hung, all * 0.35f);
        }

        [Test]
        public void LacquerIsDeepAndEarthyButKeepsTheHue()
        {
            Color[] paints =
            {
                new Color(0.75f, 0.05f, 0.06f), new Color(0.05f, 0.10f, 0.35f), new Color(0.92f, 0.92f, 0.94f), new Color(0.04f, 0.04f, 0.05f),
                new Color(0.95f, 0.70f, 0.05f), new Color(0.08f, 0.35f, 0.18f), new Color(0.85f, 0.20f, 0.55f), new Color(0.98f, 0.98f, 0.30f), new Color(0f, 0f, 0f)
            };
            foreach (Color p in paints)
            {
                Color c = LookCarPartsRules.Lacquer(p);
                float max = Mathf.Max(c.r, Mathf.Max(c.g, c.b)), min = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
                Assert.LessOrEqual(max, 0.47f, "too bright: " + p);
                Assert.GreaterOrEqual(max, 0.13f, "too dark: " + p);
                Assert.LessOrEqual((max - min) / max, 0.70f, "too loud: " + p);
            }
            Color red = LookCarPartsRules.Lacquer(paints[0]), blue = LookCarPartsRules.Lacquer(paints[1]);
            Assert.Greater(red.r, red.g * 1.8f);
            Assert.Greater(blue.b, blue.r * 1.4f);
        }

        [Test]
        public void TheKeelNeverReachesTheRoad()
        {
            for (float clearance = 0.10f; clearance < 0.5f; clearance += 0.02f)
                Assert.Less(LookCarPartsRules.KeelDepth(clearance), clearance, "clearance " + clearance);
            Assert.IsTrue(LookCarPartsRules.KeepsLivery(VehicleClass.Police));
            Assert.IsFalse(LookCarPartsRules.KeepsLivery(VehicleClass.Sedan));
        }
    }
}
