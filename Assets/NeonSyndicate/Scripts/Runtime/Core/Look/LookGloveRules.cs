using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>What a piece of the rest gauntlet hangs on.</summary>
    public enum GloveBone
    {
        /// <summary>The forearm (the elbow at 0, the wrist down the arm).</summary>
        Forearm,
        /// <summary>The hand (the wrist at 0).</summary>
        Hand,
        /// <summary>One finger joint, see <see cref="GlovePiece.Finger"/> and <see cref="GlovePiece.Joint"/>.</summary>
        Finger
    }

    /// <summary>One piece of the gauntlet he wears at rest: its file, its bone, and how it is turned and sized there.</summary>
    public struct GlovePiece
    {
        /// <summary>File name in Resources/Look/Kit.</summary>
        public string Part;
        /// <summary>What it hangs on.</summary>
        public GloveBone Bone;
        /// <summary>Finger 0 to 3 from the index to the little finger, 4 the thumb; joint 0 to 2 from the hand outwards.</summary>
        public int Finger, Joint;
        /// <summary>Where it sits on the bone, in the axes of the RIGHT hand's bones (metres, already scaled).</summary>
        public Vector3 At;
        /// <summary>Where the part's own "down the arm" (0, -1, 0) must point on the bone, for the RIGHT hand.</summary>
        public Vector3 Along;
        /// <summary>Its size: x and z across, y along the bone.</summary>
        public Vector3 Scale;
        /// <summary>How far it is rolled round the arm, in degrees, for the RIGHT hand (the left one goes the other way).</summary>
        public float Roll;
    }

    /// <summary>
    /// Look Revamp, hand moves: which Blender parts (tools/look/blender/hand_forge.py) make the pair of crystal gauntlets
    /// Malik wears at rest, and where each one hangs. Everything is given for the RIGHT hand in the axes of the game's
    /// bones: the arm points along -y, +x is the back of the hand and +z the thumb. The left hand is the mirror picture:
    /// use <see cref="Mirror"/> on At and Along and a negative x scale. To hang a piece: parent it to the bone, local
    /// position At, local rotation the short turn from (0, -1, 0) to Along, local scale Scale.
    /// </summary>
    public static partial class LookGloveRules
    {
        /// <summary>Body scale the cuff and the back plate were made for, and the finger segment the plates were made for.</summary>
        public const float MadeFor = 1.03f, SegLength = 0.035f, SegThick = 0.018f;
        /// <summary>Nothing of the rest gauntlet may stand further off the arm than this (the crests of the forged cuffs come close to it).</summary>
        public const float MaxOut = 0.08f;
        /// <summary>How far a cuff may reach up past the elbow (the prongs of Storm and the fan of Glass do).</summary>
        public const float PastElbow = 0.14f;
        /// <summary>Four families, seventeen pieces a hand (cuff, back plate, five fingers of three joints), five gem steps.</summary>
        public const int Families = 4, PiecesPerHand = 17, GemSteps = 5;

        private static readonly string[] Names = { "ember", "storm", "void", "glass" };
        /// <summary>How thick each finger is at its root (index to little finger, thumb), and how it thins joint by joint.</summary>
        private static readonly float[] Thick = { 0.017f, 0.018f, 0.017f, 0.015f, 0.020f };
        private static readonly float[] Taper = { 1f, 0.92f, 0.85f };
        /// <summary>How the length of a finger is shared between its three joints (RigLayout.SetFingers gives 0.44 and 0.32).</summary>
        private static readonly float[] Share = { 0.44f, 0.32f, 0.24f };
        private static readonly float[] ThumbLength = { 0.024f, 0.01728f, 0.0152f };
        private static readonly Vector3 ThumbAlong = new Vector3(-0.55f, -0.62f, 0.5f).normalized;

        // How the parts fit his real hand, measured in Blender on his own model in the coat and gloves he wears: the leather is
        // thicker than the bones the plates were made for, the back of the hand is turned a little round the arm, and his
        // fingertips are longer. Steps in metres on a body of scale 1, sizes as factors.
        private const float BackRoll = -17f, TipLong = 1.5f;
        private static readonly Vector3 BackStep = new Vector3(0.0045f, 0f, 0.002f);
        private static readonly Vector3[] FingerStep = { new Vector3(0.001f, 0f, -0.0022f), new Vector3(0.001f, 0f, -0.0015f), new Vector3(0.0016f, 0f, -0.0012f), new Vector3(0.002f, 0f, -0.0022f) };
        private static readonly Vector3[] FingerSize = { new Vector3(1.22f, 1.02f, 1.22f), new Vector3(1.18f, 1.02f, 1.22f), new Vector3(1.20f, 1.02f, 1.22f), new Vector3(1.25f, 1.02f, 1.30f) };
        /// <summary>The three thumb plates, in the plate's own axes: out of the thumb, along it, across it.</summary>
        private static readonly Vector3[] ThumbStep = { new Vector3(-0.002f, 0f, 0f), new Vector3(0.0045f, 0f, -0.0025f), new Vector3(0.005f, -0.004f, -0.0065f) };
        private static readonly Vector3[] ThumbSize = { new Vector3(1.30f, 1.15f, 1.45f), new Vector3(1.25f, 1.50f, 1.35f), new Vector3(1.25f, 1.50f, 1.25f) };

        /// <summary>The crystal in the middle of the palm: where it sits on the hand bone of the right hand and how big it is, on a body the parts were made for.</summary>
        public static readonly Vector3 PalmAt = new Vector3(-0.0345f, -0.0618f, 0.004f);
        public const float PalmSize = 0.0165f, PalmRoll = BackRoll;

        /// <summary>A small step in a thumb plate's own axes as the bone of the right thumb sees it (the axes LookGlove.Turned gives the plate).</summary>
        public static Vector3 OnThumb(Vector3 step)
        {
            Vector3 y = -ThumbAlong, face = new Vector3(1f, 0f, 1f);
            Vector3 x = (face - y * Vector3.Dot(face, y)).normalized;
            return x * step.x + y * step.y + Vector3.Cross(x, y) * step.z;
        }

        /// <summary>The family's name inside the file names: 0 Ember, 1 Storm, 2 Void, 3 Glass.</summary>
        public static string Family(int family) { return Names[((family % Families) + Families) % Families]; }

        /// <summary>File of the bracer on the forearm.</summary>
        public static string Cuff(int family) { return "glove_" + Family(family) + "_cuff"; }
        /// <summary>File of the plate on the back of the hand.</summary>
        public static string Back(int family) { return "glove_" + Family(family) + "_back"; }
        /// <summary>File of the plate on one finger joint.</summary>
        public static string Segment(int family) { return "glove_" + Family(family) + "_seg"; }
        /// <summary>File of the plate on a fingertip.</summary>
        public static string Tip(int family) { return "glove_" + Family(family) + "_tip"; }

        /// <summary>The small stones of a rarity on the cuff (forearm bone, hung like the cuff); null for step 0.</summary>
        public static string GemsCuff(int step) { return step <= 0 ? null : "glove_gems_" + Mathf.Min(step, GemSteps); }
        /// <summary>The small stones of a rarity around the stone of the back plate (hand bone, hung like the back plate); null for step 0.</summary>
        public static string GemsHand(int step) { return step <= 0 ? null : "glove_gems_" + Mathf.Min(step, GemSteps) + "_hand"; }
        /// <summary>Gem step of a rarity counted from 0 (Common, no stones) to 5 (Mythic).</summary>
        public static int GemStep(int rarity) { return Mathf.Clamp(rarity, 0, GemSteps); }

        /// <summary>Length of one finger joint on a body of scale 1 (finger 4 is the thumb).</summary>
        public static float SegmentLength(int finger, int joint)
        {
            joint = Mathf.Clamp(joint, 0, 2);
            return finger >= 4 ? ThumbLength[joint] : RigLayout.FingerLength(Mathf.Clamp(finger, 0, 3)) * Share[joint];
        }

        /// <summary>Thickness of one finger joint on a body of scale 1.</summary>
        public static float SegmentThick(int finger, int joint) { return Thick[Mathf.Clamp(finger, 0, 4)] * Taper[Mathf.Clamp(joint, 0, 2)]; }

        /// <summary>
        /// The seventeen pieces of one hand. bodyScale is the body's scale (RigLayout.Scale), handScale the scale of its
        /// hands (the same, times 0.9 for a woman), as RigLayout.SetFingers uses them.
        /// </summary>
        public static GlovePiece[] Pieces(int family, float bodyScale, float handScale)
        {
            GlovePiece[] list = new GlovePiece[PiecesPerHand];
            float big = bodyScale / MadeFor;
            list[0] = new GlovePiece { Part = Cuff(family), Bone = GloveBone.Forearm, Along = Vector3.down, Scale = new Vector3(big, big, big) };
            float hand = handScale / MadeFor;
            list[1] = new GlovePiece { Part = Back(family), Bone = GloveBone.Hand, At = BackStep * handScale, Along = Vector3.down, Roll = BackRoll, Scale = new Vector3(hand, hand, hand) };
            int n = 2;
            for (int finger = 0; finger < RigLayout.FingerCount; finger++)
            {
                for (int joint = 0; joint < RigLayout.FingerJoints; joint++)
                {
                    float across = SegmentThick(finger, joint) * handScale / SegThick;
                    float along = SegmentLength(finger, joint) * handScale / SegLength;
                    bool thumb = finger == 4, tip = joint == RigLayout.FingerJoints - 1;
                    Vector3 fit = thumb ? ThumbSize[joint] : FingerSize[finger];
                    if (tip && !thumb) fit.y *= TipLong;
                    list[n++] = new GlovePiece
                    {
                        Part = tip ? Tip(family) : Segment(family),
                        Bone = GloveBone.Finger, Finger = finger, Joint = joint,
                        At = (thumb ? OnThumb(ThumbStep[joint]) : FingerStep[finger]) * handScale,
                        Along = thumb ? ThumbAlong : Vector3.down,
                        Scale = new Vector3(across * fit.x, along * fit.y, across * fit.z)
                    };
                }
            }
            return list;
        }

        /// <summary>The RigLayout bone a piece hangs on; side 0 is the left hand, 1 the right.</summary>
        public static int Bone(GlovePiece p, int side)
        {
            if (p.Bone == GloveBone.Forearm) return side == 0 ? RigLayout.ForearmL : RigLayout.ForearmR;
            if (p.Bone == GloveBone.Hand) return side == 0 ? RigLayout.HandL : RigLayout.HandR;
            return RigLayout.Finger(side, p.Finger, p.Joint);
        }

        /// <summary>A point or direction of the right hand as the given hand needs it: the left hand (side 0) is its mirror picture in x.</summary>
        public static Vector3 Mirror(Vector3 v, int side) { return side == 0 ? new Vector3(-v.x, v.y, v.z) : v; }

        /// <summary>How far a part file stands off the skin at its own size, in metres (measured by hand_forge.py, REACH lines).</summary>
        public static float Reach(string part)
        {
            if (string.IsNullOrEmpty(part)) return 0f;
            if (part.StartsWith("glove_gems_")) return part.EndsWith("_hand") ? 0.0125f : 0.0138f;
            if (part == Stud) return 0.0096f;
            if (part.EndsWith("_cuff") || part.EndsWith("_crest")) return 0.0785f;
            if (part.EndsWith("_back")) return 0.0236f;
            if (part.EndsWith("_heart")) return 0.0265f;
            if (part.EndsWith("_seg") || part.EndsWith("_tip")) return 0.006f;
            return float.MaxValue;
        }

        /// <summary>How far a hung piece stands off the skin, with its size.</summary>
        public static float Out(GlovePiece p) { return Reach(p.Part) * Mathf.Max(p.Scale.x, p.Scale.z); }

        /// <summary>Every file the rest gauntlets can ask for.</summary>
        public static List<string> AllParts()
        {
            List<string> all = new List<string>();
            for (int f = 0; f < Families; f++) { all.Add(Cuff(f)); all.Add(Back(f)); all.Add(Segment(f)); all.Add(Tip(f)); all.Add(Heart(f)); all.Add(Crest(f)); }
            all.Add(Stud);
            for (int step = 1; step <= GemSteps; step++) { all.Add(GemsCuff(step)); all.Add(GemsHand(step)); }
            return all;
        }
    }
}
