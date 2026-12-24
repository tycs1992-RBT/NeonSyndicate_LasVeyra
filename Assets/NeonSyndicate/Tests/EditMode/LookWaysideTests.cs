using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The wayside things: every kind has its two part files, the signal arm ends at the lantern's hook, the brass marks look up, and a marker never covers the picture.</summary>
    public class LookWaysideTests
    {
        private static readonly PropKind[] Breakable = { PropKind.Hydrant, PropKind.TrashCan, PropKind.NewsBox, PropKind.Mailbox, PropKind.ParkingMeter, PropKind.Barrel, PropKind.Dumpster, PropKind.Cone };
        private static readonly PoiType[] Places = { PoiType.Payphone, PoiType.ATM, PoiType.Vending, PoiType.FoodCart };

        private static string KitFolder()
        {
            return Path.Combine(Directory.GetCurrentDirectory(), "Assets", "NeonSyndicate", "Resources", "Look", "Kit");
        }

        [Test]
        public void EveryBreakableThingAndEveryPavementPlaceHasAKindOfItsOwn()
        {
            HashSet<string> seen = new HashSet<string>();
            foreach (PropKind k in Breakable) Assert.IsTrue(seen.Add(LookWaysideRules.Kind(k)), k.ToString());
            foreach (PoiType t in Places) Assert.IsTrue(seen.Add(LookWaysideRules.Kind(t)), t.ToString());
            Assert.IsFalse(seen.Contains(null));
            Assert.AreEqual(LookWaysideRules.Kinds.Length, seen.Count);
            foreach (string kind in LookWaysideRules.Kinds) Assert.IsTrue(seen.Contains(kind), kind);
            Assert.IsNull(LookWaysideRules.Kind(PropKind.StreetLamp));
            Assert.IsNull(LookWaysideRules.Kind(PropKind.Bench));
            Assert.IsNull(LookWaysideRules.Kind(PoiType.Hospital));
        }

        [Test]
        public void EveryKindComesInTwoShapesAndTwoTones()
        {
            foreach (string kind in LookWaysideRules.Kinds)
            {
                HashSet<string> looks = new HashSet<string>();
                for (int v = 0; v < 4; v++) looks.Add(LookWaysideRules.Part(kind, v) + "/" + LookWaysideRules.Tone(v));
                Assert.AreEqual(4, looks.Count, kind);
                Assert.AreEqual("way_" + kind + "_a", LookWaysideRules.Part(kind, 0));
                Assert.AreEqual("way_" + kind + "_b", LookWaysideRules.Part(kind, 1));
            }
        }

        [Test]
        public void EveryPartFileIsThereAndSmall()
        {
            string folder = KitFolder();
            if (!Directory.Exists(folder)) Assert.Ignore("No kit folder here: " + folder);
            List<string> names = new List<string> { "way_signal" };
            foreach (string kind in LookWaysideRules.Kinds)
                for (int v = 0; v < LookWaysideRules.Looks; v++) names.Add(LookWaysideRules.Part(kind, v));
            foreach (string name in names)
            {
                string file = Path.Combine(folder, name + ".bytes");
                Assert.IsTrue(File.Exists(file), name);
                Assert.Less(new FileInfo(file).Length, 1024L * 1024L, name);
            }
        }

        [Test]
        public void TheSolidBoxesAreTheOldOnes()
        {
            Assert.AreEqual(new Vector3(0.4f, 0.85f, 0.4f), LookWaysideRules.Box(PropKind.Hydrant));
            Assert.AreEqual(new Vector3(0.6f, 1f, 0.6f), LookWaysideRules.Box(PropKind.TrashCan));
            Assert.AreEqual(new Vector3(0.5f, 1.1f, 0.45f), LookWaysideRules.Box(PropKind.NewsBox));
            Assert.AreEqual(new Vector3(0.55f, 1.2f, 0.5f), LookWaysideRules.Box(PropKind.Mailbox));
            Assert.AreEqual(new Vector3(0.25f, 1.45f, 0.25f), LookWaysideRules.Box(PropKind.ParkingMeter));
            Assert.AreEqual(new Vector3(0.6f, 1f, 0.6f), LookWaysideRules.Box(PropKind.Barrel));
            Assert.AreEqual(new Vector3(2f, 1.5f, 1.2f), LookWaysideRules.Box(PropKind.Dumpster));
            Assert.AreEqual(new Vector3(0.35f, 0.7f, 0.35f), LookWaysideRules.Box(PropKind.Cone));
        }

        [Test]
        public void EveryFamilyHasItsCrystalStyle()
        {
            Assert.AreEqual("ember", LookWaysideRules.Style(WarFamily.Ember));
            Assert.AreEqual("storm", LookWaysideRules.Style(WarFamily.Storm));
            Assert.AreEqual("void", LookWaysideRules.Style(WarFamily.Void));
            Assert.AreEqual("glass", LookWaysideRules.Style(WarFamily.Glass));
        }

        [Test]
        public void TheArmLeavesThePostAndEndsAtTheHookOfTheLantern()
        {
            foreach (float arm in new[] { 3.3f, 4.4f, 6.6f })
            {
                const float high = 6.2f;
                Vector2 start = LookWaysideRules.Arm(0f, arm, high), end = LookWaysideRules.Arm(1f, arm, high);
                Assert.AreEqual(0f, start.x, 1e-4f);
                Assert.Less(start.y, high);
                Assert.Greater(start.y, high - 0.6f);
                Assert.AreEqual(arm, end.x, 1e-4f);
                float lanternMiddle = high - LookWaysideRules.LanternDrop;
                Assert.AreEqual(lanternMiddle + LookWaysideRules.LanternHook * LookWaysideRules.LanternScale, end.y, 1e-3f);
                float top = 0f;
                for (int i = 0; i <= 16; i++)
                {
                    Vector2 p = LookWaysideRules.Arm(i / 16f, arm, high);
                    top = Mathf.Max(top, p.y);
                    // A lorry passes under every point of it.
                    Assert.Greater(p.y, 5.5f);
                }
                Assert.Greater(top, end.y + 0.2f, "the arm swells before it comes down to the hook");
                Assert.Less(top, high + 1.6f);
            }
        }

        private static void LooksUpAndFits(List<Vector2> flat, string what)
        {
            Assert.AreEqual(0, flat.Count % 3, what);
            Assert.Greater(flat.Count, 60, what);
            for (int i = 0; i < flat.Count; i += 3)
            {
                Vector2 a = flat[i], b = flat[i + 1], c = flat[i + 2];
                float area = (b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y);
                Assert.Less(area, 0f, what + ": triangle " + i / 3 + " looks down");
                Assert.LessOrEqual(a.magnitude, 1.0001f, what);
                Assert.LessOrEqual(b.magnitude, 1.0001f, what);
                Assert.LessOrEqual(c.magnitude, 1.0001f, what);
            }
        }

        [Test]
        public void TheLandingRoseLooksUpFitsItsCircleAndHasEightPoints()
        {
            List<Vector2> rose = LookWaysideRules.Rose();
            LooksUpAndFits(rose, "rose");
            int far = 0;
            // The tips of the four long points are the only corners between the hub and the rim.
            foreach (Vector2 p in rose) if (p.magnitude > 0.85f && p.magnitude < 0.92f) far++;
            Assert.AreEqual(4, far);
            Assert.LessOrEqual(rose.Count / 3, 150, "a roof mark stays cheap");
        }

        [Test]
        public void TheRingUnderAMarkerIsThinAndLooksUp()
        {
            List<Vector2> ring = LookWaysideRules.MarkRing();
            LooksUpAndFits(ring, "ring");
            float covered = 0f;
            for (int i = 0; i < ring.Count; i += 3)
            {
                Vector2 a = ring[i], b = ring[i + 1], c = ring[i + 2];
                covered += Mathf.Abs((b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y)) * 0.5f;
                Assert.Greater(Mathf.Min(a.magnitude, Mathf.Min(b.magnitude, c.magnitude)), 0.6f, "nothing lies under the person who stands in the ring");
            }
            Assert.Less(covered / Mathf.PI, 0.16f, "a ring of light, not a disc");
        }

        [Test]
        public void AMarkerIsGoneNearTheCameraFullSizeAtFifteenMetresAndFourTimesAsLargeFarAway()
        {
            Assert.AreEqual(0f, LookWaysideRules.MarkSize(0f), 1e-6f);
            Assert.AreEqual(0f, LookWaysideRules.MarkSize(2f), 1e-6f);
            Assert.Greater(LookWaysideRules.MarkSize(3f), 0.2f);
            Assert.Less(LookWaysideRules.MarkSize(3f), 0.8f);
            Assert.AreEqual(1f, LookWaysideRules.MarkSize(4f), 1e-5f);
            Assert.AreEqual(1f, LookWaysideRules.MarkSize(15f), 1e-5f);
            Assert.AreEqual(4f, LookWaysideRules.MarkSize(120f), 1e-5f);
            Assert.AreEqual(4f, LookWaysideRules.MarkSize(900f), 1e-5f);
            float last = 0f;
            for (float d = 0f; d < 200f; d += 0.5f)
            {
                float s = LookWaysideRules.MarkSize(d);
                Assert.GreaterOrEqual(s, last - 1e-5f, "it never jumps back at " + d);
                last = s;
            }
            // Even four times as large the point stays above every head: the stone grows upward from its point.
            Assert.GreaterOrEqual(LookMarker.Hang - 0.07f, 2.7f);
        }
    }
}
