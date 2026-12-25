using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The crystal light of his hands: its times, which old pieces make a weapon of light, and how a shape is split into pieces.</summary>
    public class HandLightTests
    {
        [Test]
        public void ItIsPouredOutInAMomentAndBreaksInAQuarterSecond()
        {
            Assert.AreEqual(0f, HandLightRules.Grown(0f, HandLightRules.FlashGrow), 1e-5f);
            Assert.AreEqual(1f, HandLightRules.Grown(HandLightRules.FlashGrow, HandLightRules.FlashGrow), 1e-5f);
            Assert.Greater(HandLightRules.Grown(0.03f, HandLightRules.FlashGrow), 0.5f, "fast at first");
            Assert.AreEqual(0f, HandLightRules.Broken(-0.1f, false));
            Assert.AreEqual(1f, HandLightRules.Broken(HandLightRules.BreakSeconds, false), 1e-5f);
            Assert.AreEqual(1f, HandLightRules.Broken(HandLightRules.BreakSeconds * 0.5f, true), 1e-5f, "reduced effects: half the time");
            Assert.Less(HandLightRules.ThrownSize(0f), 0.25f, "small in the hand");
            Assert.AreEqual(1f, HandLightRules.ThrownSize(HandLightRules.ThrowGrow), 1e-5f);
            Assert.LessOrEqual(HandLightRules.ThrowGrow, 0.05f);
            Assert.LessOrEqual(HandLightRules.FlashGrow, 0.06f);
        }

        [Test]
        public void EveryStyleHasAWeaponOfLightAndNoRootsOrGripsInIt()
        {
            for (int k = 0; k < GauntletRules.Forms; k++)
            {
                ArmPiece[] list = LookArmRules.Pieces((ArmKind)k);
                int kept = 0;
                bool pane = k == (int)ArmKind.Glass;
                for (int i = 0; i < list.Length; i++)
                {
                    if (!HandLightRules.InFlash(list[i])) continue;
                    if ((list[i].Bone == ArmBone.Stand) == pane) kept++;
                    StringAssert.DoesNotContain("roots", list[i].Part);
                    StringAssert.DoesNotContain("grip", list[i].Part);
                    Assert.AreNotEqual(ArmBone.UpperArm, list[i].Bone);
                }
                Assert.Greater(kept, 0, "style " + (ArmKind)k + " flashes something");
            }
        }

        [Test]
        public void TheWeaponOfLightIsGreaterThanTheOldWeapon()
        {
            for (int k = 0; k < 12; k++)
            {
                float big = HandLightRules.FlashSize((ArmKind)k);
                if ((ArmKind)k == ArmKind.Glass) Assert.AreEqual(1f, big, 1e-4f, "the shield covers him already");
                else Assert.That(big, Is.InRange(1.2f, 2.5f), ((ArmKind)k).ToString());
            }
            Assert.Greater(HandLightRules.FlashSize(ArmKind.EmberClaws), HandLightRules.FlashSize(ArmKind.StormWhip), "the short ones grow most");
        }

        [Test]
        public void AnOpenHandIsLedByItsMiddleAndAFistByItsWrist()
        {
            Assert.AreEqual(Vector3.zero, HandLightRules.Middle(HandShape.Fist));
            for (int s = 0; s < (int)HandShape.Count; s++)
            {
                HandShape shape = (HandShape)s;
                if (!HandLightRules.PalmFirst(shape)) continue;
                Vector3 m = HandLightRules.Middle(shape);
                Assert.That(m.z, Is.InRange(0.35f, 0.55f), shape + ": between the wrist and the fingertips");
                Assert.LessOrEqual(m.y, 0f, shape + ": never behind the back of the hand");
            }
            Assert.Less(HandLightRules.Middle(HandShape.Grip).y, -0.2f, "what it holds lies in its hollow, not in its bones");
        }

        [Test]
        public void EveryHandShapeHasAnEchoHand()
        {
            for (int s = 0; s < (int)HandShape.Count; s++)
            {
                string instead, part = HandLightRules.HandPart((HandShape)s, out instead);
                StringAssert.StartsWith("hand_", part);
                StringAssert.StartsWith("arm_", instead);
            }
            Assert.IsTrue(HandLightRules.PalmFirst(HandShape.Palm));
            Assert.IsTrue(HandLightRules.PalmFirst(HandShape.Grip), "a claw that closes must not turn over");
            Assert.IsTrue(HandLightRules.PalmFirst(HandShape.Knife));
            Assert.IsFalse(HandLightRules.PalmFirst(HandShape.Fist));
        }

        [Test]
        public void TheLightInTheGlovesBreathesAndFlares()
        {
            float low = float.MaxValue, high = float.MinValue;
            for (int i = 0; i < 200; i++)
            {
                float g = LookGlove.Glow(i * 0.05f, 0f);
                low = Mathf.Min(low, g);
                high = Mathf.Max(high, g);
            }
            Assert.Greater(low, 0.7f, "never dark at rest");
            Assert.Less(high, 1.3f);
            Assert.Greater(high - low, 0.3f, "it breathes");
            Assert.Greater(LookGlove.Glow(0f, 1f), 2.4f, "a kick flares it");
        }

        /// <summary>A strip of many triangles in one body, or many small bodies that share no point.</summary>
        private static void Strip(int count, bool apart, out Vector3[] points, out int[] tris)
        {
            points = new Vector3[count * 3];
            tris = new int[count * 3];
            for (int t = 0; t < count; t++)
            {
                float x = apart ? t * 3f : t * 0.5f;
                bool up = t % 2 == 0 || apart;
                points[t * 3] = new Vector3(x, 0f, 0f);
                points[t * 3 + 1] = up ? new Vector3(x + 0.5f, 1f, 0f) : new Vector3(x + 0.5f, 0f, 0f);
                points[t * 3 + 2] = up ? new Vector3(x + 1f, 0f, 0f) : new Vector3(x, 1f, 0f);
                if (!up) { points[t * 3] = new Vector3(x - 0.5f + 0.5f, 1f, 0f); points[t * 3 + 1] = new Vector3(x + 0.5f, 0f, 0f); points[t * 3 + 2] = new Vector3(x + 1f, 1f, 0f); }
                for (int k = 0; k < 3; k++) tris[t * 3 + k] = t * 3 + k;
            }
        }

        [Test]
        public void OneBodyIsSplitIntoThirtyToSixtyPieces()
        {
            Vector3[] points; int[] tris;
            Strip(2000, false, out points, out tris);
            int[] piece = new int[2000];
            int pieces = HandLightRules.Split(points, tris, 5, piece);
            Assert.GreaterOrEqual(pieces, HandLightRules.FewPieces);
            Assert.LessOrEqual(pieces, HandLightRules.MostPieces);
            bool[] used = new bool[pieces];
            for (int t = 0; t < piece.Length; t++) { Assert.Less(piece[t], pieces); used[piece[t]] = true; }
            for (int p = 0; p < pieces; p++) Assert.IsTrue(used[p], "piece " + p + " has triangles");
            int[] again = new int[2000];
            HandLightRules.Split(points, tris, 5, again);
            CollectionAssert.AreEqual(piece, again, "the same split every time");
        }

        [Test]
        public void BodiesThatShareNoPointArePiecesAlready()
        {
            Vector3[] points; int[] tris;
            Strip(40, true, out points, out tris);
            int[] piece = new int[40];
            Assert.AreEqual(40, HandLightRules.Split(points, tris, 1, piece));
            for (int t = 0; t < 40; t++) Assert.AreEqual(t, piece[t]);
        }

        [Test]
        public void OnlyBordersFoldsAndPieceBordersAreCutEdges()
        {
            // Two triangles of one flat square: the diagonal they share is no cut edge, the four sides are.
            Vector3[] points = { new Vector3(0, 0, 0), new Vector3(0, 1, 0), new Vector3(1, 1, 0), new Vector3(0, 0, 0), new Vector3(1, 1, 0), new Vector3(1, 0, 0) };
            int[] tris = { 0, 1, 2, 3, 4, 5 };
            bool[] one = HandLightRules.SharpEdges(points, tris, new[] { 0, 0 });
            int sharp = 0;
            for (int i = 0; i < one.Length; i++) if (one[i]) sharp++;
            Assert.AreEqual(4, sharp);
            Assert.IsFalse(one[1], "the diagonal lies opposite corner 1 of the first triangle");
            bool[] two = HandLightRules.SharpEdges(points, tris, new[] { 0, 1 });
            for (int i = 0; i < two.Length; i++) Assert.IsTrue(two[i], "between two pieces every edge is a cut edge");
        }
    }
}
