using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>The rest gauntlets and the echo hands: every part is there, hangs on a real bone and stays close to the skin.</summary>
    public class LookGloveRulesTests
    {
        private static readonly string[] Hands = { "hand_fist", "hand_palm", "hand_spread", "hand_claw", "hand_grip" };

        [Test]
        public void EveryHandHasSeventeenPiecesOnSeventeenBones()
        {
            for (int family = 0; family < LookGloveRules.Families; family++)
            {
                GlovePiece[] list = LookGloveRules.Pieces(family, 1.03f, 1.03f);
                Assert.AreEqual(LookGloveRules.PiecesPerHand, list.Length);
                for (int side = 0; side < 2; side++)
                {
                    HashSet<int> bones = new HashSet<int>();
                    foreach (GlovePiece p in list)
                    {
                        int bone = LookGloveRules.Bone(p, side);
                        Assert.IsTrue(bone >= 0 && bone < RigLayout.BoneCount, p.Part);
                        Assert.IsTrue(bones.Add(bone), "two pieces on bone " + bone);
                        Assert.AreEqual(1f, p.Along.magnitude, 0.001f, p.Part);
                    }
                }
                Assert.AreEqual(RigLayout.ForearmL, LookGloveRules.Bone(list[0], 0));
                Assert.AreEqual(RigLayout.HandR, LookGloveRules.Bone(list[1], 1));
                Assert.AreEqual(RigLayout.Finger(1, 4, 2), LookGloveRules.Bone(list[16], 1));
                Assert.AreEqual(1f, list[0].Scale.x, 0.001f, "made for a body of 1.03");
            }
        }

        [Test]
        public void TheFingerPlatesFollowTheBonesOfTheRig()
        {
            RigLayout rig = RigLayout.From(Appearance.Malik());
            float hs = rig.Scale * (rig.Female ? 0.9f : 1f);
            for (int finger = 0; finger < 4; finger++)
            {
                int root = RigLayout.Finger(1, finger, 0);
                Assert.AreEqual(rig.Local[root + 1].magnitude, LookGloveRules.SegmentLength(finger, 0) * hs, 0.0005f, "finger " + finger);
                Assert.AreEqual(rig.Local[root + 2].magnitude, LookGloveRules.SegmentLength(finger, 1) * hs, 0.0005f, "finger " + finger);
                Assert.Less(rig.Local[root + 1].x, 0.001f, "the fingers of the right hand hang straight down");
            }
            int thumb = RigLayout.Finger(1, 4, 0);
            Assert.AreEqual(rig.Local[thumb + 1].magnitude, LookGloveRules.SegmentLength(4, 0) * hs, 0.0005f);
            Assert.AreEqual(rig.Local[thumb + 2].magnitude, LookGloveRules.SegmentLength(4, 1) * hs, 0.0005f);
            GlovePiece[] list = LookGloveRules.Pieces(0, 1f, 1f);
            Assert.Greater(Vector3.Dot(rig.Local[thumb + 1].normalized, list[14].Along), 0.999f, "the thumb plate points along the thumb");
            Vector3 left = LookGloveRules.Mirror(list[14].Along, 0);
            Assert.Greater(Vector3.Dot(rig.Local[RigLayout.Finger(0, 4, 0) + 1].normalized, left), 0.999f, "and its mirror picture along the left thumb");
        }

        [Test]
        public void NothingStandsMoreThanEightCentimetresOffTheArm()
        {
            float[] scales = { 0.9f, 1f, 1.03f, 1.15f };
            foreach (float scale in scales)
            {
                for (int family = 0; family < LookGloveRules.Families; family++)
                {
                    // The limit is 8 cm on the body the parts were made for; a taller body wears a cuff that much bigger.
                    float limit = LookGloveRules.MaxOut * Mathf.Max(1f, scale / LookGloveRules.MadeFor);
                    foreach (GlovePiece p in LookGloveRules.Pieces(family, scale, scale))
                        Assert.LessOrEqual(LookGloveRules.Out(p), limit, p.Part + " at " + scale);
                    for (int stud = 0; stud < LookGloveRules.MasterySteps; stud++)
                        Assert.LessOrEqual(LookGloveRules.Out(LookGloveRules.StudPiece(family, stud, scale)), limit, "stud at " + scale);
                    Assert.LessOrEqual(LookGloveRules.Out(LookGloveRules.HeartPiece(family, LookGloveRules.CoreSteps, scale)) + 0.01f, limit, "heart at " + scale);
                    GlovePiece core = LookGloveRules.CorePiece(family, LookGloveRules.CoreSteps, scale);
                    Assert.LessOrEqual(LookGloveRules.Out(core) + 0.03f, limit, "core stone at " + scale);
                    Assert.Less(core.At.z, -0.03f * scale, "the core stone sits on the back of the cuff");
                    Assert.Greater(core.Scale.x, LookGloveRules.CorePiece(family, 1, scale).Scale.x * 1.5f, "and grows with the core level");
                }
            }
            foreach (string part in LookGloveRules.AllParts()) Assert.LessOrEqual(LookGloveRules.Reach(part), LookGloveRules.MaxOut, part);
            Assert.AreEqual(0.08f, LookGloveRules.MaxOut, 0.0001f, "the design page: nothing further than 8 cm from the arm");
            Assert.AreEqual(4 * 6 + 1 + 10, LookGloveRules.AllParts().Count, "cuff, crest, back, segment, tip and heart of four families, one stud, ten sets of stones");
            Assert.IsNull(LookGloveRules.GemsCuff(0));
            Assert.AreEqual("glove_gems_5_hand", LookGloveRules.GemsHand(9));
        }

        [Test]
        public void ThePlatesFitHisRealHandNotTheBareBones()
        {
            foreach (int family in new[] { 0, 1, 2, 3 })
            {
                GlovePiece[] list = LookGloveRules.Pieces(family, 1.03f, 1.03f);
                Assert.Less(list[1].Roll, -10f, "the back plate is turned with the back of his hand");
                Assert.Greater(list[1].At.x, 0.002f, "and lies on the leather, not in it");
                for (int i = 2; i < list.Length; i++)
                {
                    GlovePiece p = list[i];
                    float bone = LookGloveRules.SegmentThick(p.Finger, p.Joint) * 1.03f / LookGloveRules.SegThick;
                    Assert.Greater(p.Scale.z, bone * 1.15f, "finger " + p.Finger + " joint " + p.Joint + ": the glove is thicker than the bone");
                    Assert.Less(p.At.magnitude, 0.012f, "but the plate stays on its bone");
                }
                // The plates of neighbouring fingers may touch, never cross by more than a few millimetres.
                Assert.Less(list[2].Scale.z * 0.025f, 0.031f);
                Assert.Greater(list[4].Scale.y, list[3].Scale.y * 1.05f, "the tip plate reaches the end of the fingertip");
            }
            Vector3 step = LookGloveRules.OnThumb(new Vector3(1f, 0f, 0f));
            Assert.AreEqual(1f, step.magnitude, 0.001f);
            Assert.Greater(step.x, 0.3f, "out of the thumb is towards the back of the hand");
            Assert.Greater(step.z, 0.3f, "and towards the thumb side");
            Assert.Less(LookGloveRules.PalmAt.x, -0.025f, "the crystal sits in the palm");
        }

        [Test]
        public void EveryPartFileIsThereAndItsPointsStayNearTheBone()
        {
            string kit = Kit();
            if (kit == null) Assert.Ignore("no project folder next to the tests");
            foreach (string part in LookGloveRules.AllParts())
            {
                Vector3 lo, hi;
                int points = Box(Path.Combine(kit, part + ".bytes"), out lo, out hi);
                Assert.Less(points, 9000, part);
                if (part == LookGloveRules.Stud || part.EndsWith("_heart"))
                {
                    // These two sit with their seat at the origin and look along +x; the rules put them on the arm.
                    Assert.LessOrEqual((hi - lo).magnitude, 0.07f, part + " is a small stone");
                    Assert.Greater(hi.x, -lo.x, part + " looks along +x");
                    continue;
                }
                bool finger = part.EndsWith("_seg") || part.EndsWith("_tip");
                bool hand = part.EndsWith("_back") || part.EndsWith("_hand");
                // The skin: a finger is 9 mm thick around its bone, the back of the hand lies 17 mm above it, the sleeve 68 mm around it.
                float skin = finger ? LookGloveRules.SegThick * 0.5f : hand ? 0.017f : 0.068f;
                Assert.LessOrEqual(Mathf.Max(hi.x, -lo.x), skin + LookGloveRules.MaxOut, part + " out of the back");
                Assert.LessOrEqual(Mathf.Max(hi.z, -lo.z), (finger ? skin : hand ? 0.046f : 0.068f) + LookGloveRules.MaxOut, part + " to the sides");
                Assert.LessOrEqual(hi.y, part.EndsWith("_cuff") || part.EndsWith("_crest") ? LookGloveRules.PastElbow : 0.001f, part + " lies down the arm from its bone");
                if (finger) Assert.GreaterOrEqual(lo.y, -LookGloveRules.SegLength - 0.008f, part + " ends at most 8 mm past the finger");
            }
        }

        [Test]
        public void TheFiveEchoHandsAreOneUnitLongAndInPieces()
        {
            string kit = Kit();
            if (kit == null) Assert.Ignore("no project folder next to the tests");
            foreach (string hand in Hands)
            {
                Vector3 lo, hi;
                int points = Box(Path.Combine(kit, hand + ".bytes"), out lo, out hi);
                Assert.Greater(points, 3000, hand);
                Assert.LessOrEqual(hi.z, 1.02f, hand + " is one unit long from the wrist");
                Assert.Less(lo.z, -0.2f, hand + " has its forearm stump behind the wrist");
                Assert.Greater(hi.x, -lo.x - 0.05f, hand + " is a left hand: the thumb on +x");
            }
            Vector3 a, b;
            Box(Path.Combine(kit, "hand_palm.bytes"), out a, out b);
            Assert.AreEqual(1f, b.z, 0.02f, "the open hand reaches exactly one unit");
        }

        [Test]
        public void TheMasteryRowIsFiveStudsOnTheBackOfTheCuff()
        {
            for (int family = 0; family < LookGloveRules.Families; family++)
            {
                float last = 0f;
                for (int stud = 0; stud < LookGloveRules.MasterySteps; stud++)
                {
                    GlovePiece p = LookGloveRules.StudPiece(family, stud, 1.03f);
                    Assert.AreEqual(LookGloveRules.Stud, p.Part);
                    Assert.AreEqual(RigLayout.ForearmR, LookGloveRules.Bone(p, 1));
                    Assert.AreEqual(RigLayout.ForearmL, LookGloveRules.Bone(p, 0));
                    Assert.Less(p.At.y, last - 0.015f, "each stud sits further down the arm than the one before");
                    last = p.At.y;
                    Assert.Greater(-p.At.y, LookGloveRules.ForeLength * 0.36f, "on the cuff, near the elbow");
                    Assert.Less(-p.At.y, LookGloveRules.ForeLength * 0.72f, "and well above the wrist, where the core stone sits");
                    Assert.Greater(p.At.x, 0f, "a little to the outside");
                    Assert.Less(p.At.z, -0.04f, "and on the back, the side a camera behind him sees");
                    Vector3 way;
                    Vector3 skin = LookGloveRules.OnSleeve(-p.At.y, LookGloveRules.StudAngle, 0f, out way);
                    float off = Vector3.Dot(p.At - skin, way);
                    Assert.Greater(off, 0.006f, "the seat lies on the metal, not in the sleeve");
                    Assert.Less(off, 0.03f, "and not in the air");
                    // The stone looks along +x; the roll must turn it out of the sleeve.
                    float roll = p.Roll * Mathf.Deg2Rad;
                    Vector3 looks = new Vector3(Mathf.Cos(roll), 0f, -Mathf.Sin(roll));
                    Assert.Greater(Vector3.Dot(looks, way), 0.999f, "the stud looks out of the sleeve");
                }
            }
            Assert.AreEqual(0, LookGloveRules.StudsLit(-3));
            Assert.AreEqual(1, LookGloveRules.StudsLit(1), "a new form shows one lit stud");
            Assert.AreEqual(GauntletRules.MasteryLevels, LookGloveRules.StudsLit(99), "one stud for each mastery level");
            Assert.AreEqual(GauntletRules.MasteryLevels, LookGloveRules.MasterySteps);
        }

        [Test]
        public void TheChargeClimbsTheCuffFromTheWristToTheElbow()
        {
            GloveGlow rest = GloveGlow.AtRest, fight = new GloveGlow(true, 0f, 99f, 0f), half = new GloveGlow(true, 0.5f, 99f, 0f), full = new GloveGlow(true, 1f, 99f, 0f);
            for (int third = 0; third < GloveGlowRules.Thirds; third++) Assert.Less(GloveGlowRules.CuffLevel(third, rest, 0f, true), 0.1f, "at rest the seams are dark");
            Assert.GreaterOrEqual(GloveGlowRules.CuffLevel(0, fight, 0f, true), GloveGlowRules.Fight, "a fight lights the wrist");
            Assert.Less(GloveGlowRules.CuffLevel(1, fight, 0f, true), 0.1f);
            Assert.Greater(GloveGlowRules.CuffLevel(1, half, 0f, true), 0.9f, "half a charge reaches the middle");
            Assert.Less(GloveGlowRules.CuffLevel(2, half, 0f, true), 0.1f, "and not the elbow");
            Assert.Greater(GloveGlowRules.CuffLevel(2, full, 0f, true), GloveGlowRules.CuffLevel(0, full, 0f, true), "a full charge is brightest at its running edge, the elbow");
            Assert.GreaterOrEqual(GloveGlowRules.CuffLevel(0, full, 0f, true), GloveGlowRules.Full);
            // The hand that does not charge climbs with the other one, at 70 percent of its brightness.
            GloveGlow other = new GloveGlow(true, 1f, 99f, 0f) { Second = true };
            for (int third = 0; third < GloveGlowRules.Thirds; third++)
                Assert.AreEqual(GloveGlowRules.CuffLevel(third, full, 0f, true) * GloveGlowRules.OtherShare, GloveGlowRules.CuffLevel(third, other, 0f, true), 0.01f, "third " + third);
            Assert.Greater(GloveGlowRules.EdgeLevel(GloveGlowRules.Rest), 0.4f, "the plate edges glow steadily at rest");
            Assert.Less(GloveGlowRules.EdgeLevel(GloveGlowRules.Full), GloveGlowRules.Full * 0.5f, "and never as bright as the seams");
            // The wave of a blow passes the wrist before the elbow.
            GloveGlow early = new GloveGlow(true, 0f, 0.13f, 0f), late = new GloveGlow(true, 0f, 0.24f, 0f);
            Assert.Greater(GloveGlowRules.CuffLevel(0, early, 0f, false), 4f);
            Assert.Less(GloveGlowRules.CuffLevel(2, early, 0f, false), 1f);
            Assert.Greater(GloveGlowRules.CuffLevel(2, late, 0f, false), 4f);
            Assert.Less(GloveGlowRules.CuffLevel(1, new GloveGlow(true, 0f, 1f, 0f), 0f, false), 0.1f, "and is gone after it");
        }

        [Test]
        public void TheHeartCrystalGrowsAndBrightensWithTheCore()
        {
            Assert.AreEqual(1, LookGloveRules.CoreStep(0));
            Assert.AreEqual(3, LookGloveRules.CoreStep(3));
            Assert.AreEqual(LookGloveRules.CoreSteps, LookGloveRules.CoreStep(12));
            for (int step = 2; step <= LookGloveRules.CoreSteps; step++)
            {
                Assert.Greater(LookGloveRules.HeartSize(step), LookGloveRules.HeartSize(step - 1) * 1.1f, "each step is plainly bigger");
                Assert.Greater(LookGloveRules.HeartGlow(step), LookGloveRules.HeartGlow(step - 1) + 0.1f, "and brighter");
            }
            Assert.AreEqual(1f, LookGloveRules.HeartSize(LookGloveRules.CoreSteps), 0.0001f);
            for (int family = 0; family < LookGloveRules.Families; family++)
            {
                GlovePiece back = LookGloveRules.Pieces(family, 1.03f, 1.03f)[1];
                GlovePiece small = LookGloveRules.HeartPiece(family, 1, 1.03f), big = LookGloveRules.HeartPiece(family, 5, 1.03f);
                Assert.AreEqual(RigLayout.HandR, LookGloveRules.Bone(big, 1));
                Assert.AreEqual((small.At - big.At).magnitude, 0f, 0.0001f, "it grows out of the same socket");
                Assert.AreEqual(back.Roll, big.Roll, 0.001f, "and is turned like the back plate");
                Assert.Greater(big.At.x, back.At.x + 0.02f, "the socket lies on the plate over the back of the hand");
                Assert.Less(big.At.y, -0.03f);
                Assert.Greater(big.At.y, -0.06f, "between the wrist and the knuckles");
                Assert.AreEqual(LookGloveRules.Heart(family), big.Part);
                // At its full size it stays inside the ring of rarity stones (24.5 mm from the socket).
                Assert.Less(0.0185f * big.Scale.x, 0.0245f);
            }
        }

        /// <summary>Checks the head of an LKM1 file and gives back the points and the box of its near level.</summary>
        private static int Box(string path, out Vector3 lo, out Vector3 hi)
        {
            Assert.IsTrue(File.Exists(path), path);
            byte[] b = File.ReadAllBytes(path);
            Assert.AreEqual("LKM1", Encoding.ASCII.GetString(b, 0, 4), path);
            Assert.AreEqual(3, System.BitConverter.ToInt32(b, 4), path + " has three levels");
            int points = System.BitConverter.ToInt32(b, 8);
            int slots = System.BitConverter.ToInt32(b, 12);
            int at = 16;
            for (int i = 0; i < slots; i++) at += 4 + System.BitConverter.ToInt32(b, at) + 8;
            lo = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            hi = -lo;
            for (int i = 0; i < points; i++)
            {
                Vector3 p = new Vector3(System.BitConverter.ToSingle(b, at + i * 24), System.BitConverter.ToSingle(b, at + i * 24 + 4), System.BitConverter.ToSingle(b, at + i * 24 + 8));
                lo = Vector3.Min(lo, p);
                hi = Vector3.Max(hi, p);
            }
            Assert.Greater(points, 8, path);
            return points;
        }

        private static string Kit()
        {
            string[] roots = { System.Environment.GetEnvironmentVariable("NS_STAGE"), Directory.GetCurrentDirectory(), TestContext.CurrentContext.TestDirectory };
            foreach (string root in roots)
            {
                for (DirectoryInfo d = string.IsNullOrEmpty(root) ? null : new DirectoryInfo(root); d != null; d = d.Parent)
                {
                    string kit = Path.Combine(d.FullName, "Assets", "NeonSyndicate", "Resources", "Look", "Kit");
                    if (File.Exists(Path.Combine(kit, "glove_ember_cuff.bytes"))) return kit;
                }
            }
            return null;
        }
    }
}
