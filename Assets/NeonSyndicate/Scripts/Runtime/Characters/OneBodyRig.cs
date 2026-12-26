using System;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>How the added bones of the one body move this frame (all plain numbers, see OneBodyRig.Pose).</summary>
    public struct OneBodyMove
    {
        /// <summary>Wings: 0 folded behind his back, 1 spread wide.</summary>
        public float Open;
        /// <summary>The beat of the wings (radians, runs on) and how far it goes (0 still, 1 a strong beat).</summary>
        public float Beat, BeatSize;
        /// <summary>0 upright, 1 lying in the air: the wings then beat across his body and the tail trails behind his feet.</summary>
        public float Prone;
        /// <summary>The tail: a slow wave (radians, runs on), how far it goes, a bend to the side (degrees, plus is right) and a lift (degrees).</summary>
        public float Wave, WaveSize, Bend, Lift;
        /// <summary>The jaw: 0 shut, 1 a roar.</summary>
        public float Jaw;
    }

    /// <summary>
    /// The skeleton of the body he has while he and a Master pet are one: his own 47 bones (so every move, hand shape and
    /// planted foot of his works on), a little wider in the shoulders and larger in the hands, and after them a jaw, two wings and
    /// a tail. The bodies themselves are made in Blender on these places (tools/look/blender/stages/one). Pure numbers.
    /// </summary>
    public static class OneBodyRig
    {
        public const int Jaw = RigLayout.BoneCount, WingL = Jaw + 1, WingR = WingL + WingBones, Tail = WingR + WingBones, Count = Tail + TailBones;
        public const int WingBones = 4, TailBones = 6;

        /// <summary>All bones of a one body, his own first. The files made in Blender carry the same names in the same order.</summary>
        public static readonly string[] Names = MakeNames();
        /// <summary>The parent of every bone (-1 for the hips).</summary>
        public static readonly int[] Parent = MakeParents();

        /// <summary>What a pet does to his frame, in metres of an unscaled person: shoulders and hips out, head and neck, hands (times).</summary>
        private readonly struct Frame
        {
            public readonly float Shoulder, Hip, Hand, HeadUp, HeadAhead, NeckAhead;

            public Frame(float shoulder, float hip, float hand, float headUp, float headAhead, float neckAhead)
            {
                Shoulder = shoulder;
                Hip = hip;
                Hand = hand;
                HeadUp = headUp;
                HeadAhead = headAhead;
                NeckAhead = neckAhead;
            }
        }

        //                                                     shoulder hip    hand   up      ahead  neck
        private static readonly Frame Plain = new Frame(0f, 0f, 1f, 0f, 0f, 0f);
        private static readonly Frame Glint = new Frame(0.035f, 0.000f, 1.30f, 0.030f, 0.045f, 0.015f);
        private static readonly Frame Hob = new Frame(0.115f, 0.040f, 1.55f, -0.030f, 0.075f, 0.040f);
        private static readonly Frame Skein = new Frame(0.030f, 0.000f, 1.22f, 0.030f, 0.040f, 0.015f);
        private static readonly Frame Jackal = new Frame(0.050f, 0.010f, 1.32f, 0.010f, 0.070f, 0.030f);
        private static readonly Frame Wyvern = new Frame(0.050f, 0.010f, 1.32f, 0.035f, 0.065f, 0.025f);

        // The added bones in the rest pose, right side, metres of an unscaled person from the ground between his feet.
        private static readonly Vector3[] WingAt = { new Vector3(0.11f, 1.43f, -0.12f), new Vector3(0.50f, 1.69f, -0.32f), new Vector3(1.05f, 1.86f, -0.39f), new Vector3(1.57f, 1.67f, -0.50f) };
        /// <summary>Where the longest finger of a wing ends in the rest pose, right side.</summary>
        public static readonly Vector3 WingTip = new Vector3(2.09f, 1.31f, -0.66f);
        private static readonly Vector3[] TailAt =
        {
            new Vector3(0f, 0.965f, -0.125f), new Vector3(0f, 0.875f, -0.32f), new Vector3(0f, 0.76f, -0.51f), new Vector3(0f, 0.64f, -0.72f), new Vector3(0f, 0.545f, -0.93f), new Vector3(0f, 0.485f, -1.15f)
        };
        /// <summary>Where the tail ends in the rest pose.</summary>
        public static readonly Vector3 TailTip = new Vector3(0f, 0.455f, -1.38f);
        private static readonly Vector3 JawFromHead = new Vector3(0f, 0.035f, 0.030f);

        // The ways of the four parts of a wing (right side) and of the skin behind them: at rest, folded and spread.
        private static readonly Vector3 SkinRest = new Vector3(0f, -1f, -0.12f);
        private static readonly Vector3[] Folded = { new Vector3(0.58f, -0.10f, -0.82f), new Vector3(0.02f, 0.975f, 0.22f), new Vector3(0.10f, -0.925f, -0.36f), new Vector3(-0.05f, -0.97f, -0.22f) };
        private static readonly Vector3[] FoldedSkin = { new Vector3(-0.15f, -1f, 0f), new Vector3(-0.35f, 0.1f, -0.93f), new Vector3(-0.30f, 0.25f, -0.92f), new Vector3(-0.30f, 0.2f, -0.93f) };
        private static readonly Vector3[] Spread = { new Vector3(0.84f, 0.42f, -0.34f), new Vector3(0.975f, 0.10f, -0.20f), new Vector3(0.95f, -0.20f, -0.24f), new Vector3(0.86f, -0.42f, -0.28f) };
        private static readonly Vector3 SpreadSkin = new Vector3(0f, -0.96f, -0.28f);
        /// <summary>How far the skin between the fingers closes when a wing folds.</summary>
        private const float FoldedDepth = 0.36f;

        private static string[] MakeNames()
        {
            string[] n = new string[Count];
            Array.Copy(RigLayout.Names, n, RigLayout.BoneCount);
            n[Jaw] = "Jaw";
            for (int i = 0; i < WingBones; i++)
            {
                n[WingL + i] = "Wing." + (i + 1) + ".L";
                n[WingR + i] = "Wing." + (i + 1) + ".R";
            }
            for (int i = 0; i < TailBones; i++) n[Tail + i] = "Tail." + (i + 1);
            return n;
        }

        private static int[] MakeParents()
        {
            int[] p = new int[Count];
            Array.Copy(RigLayout.Parent, p, RigLayout.BoneCount);
            p[Jaw] = RigLayout.Head;
            for (int i = 0; i < WingBones; i++)
            {
                p[WingL + i] = i == 0 ? RigLayout.Chest : WingL + i - 1;
                p[WingR + i] = i == 0 ? RigLayout.Chest : WingR + i - 1;
            }
            for (int i = 0; i < TailBones; i++) p[Tail + i] = i == 0 ? RigLayout.Hips : Tail + i - 1;
            return p;
        }

        private static Frame Of(string archetype)
        {
            if (string.IsNullOrEmpty(archetype)) return Plain;
            return archetype == BondIds.AshWarden ? Hob : archetype == BondIds.StormSkimmer ? Skein : archetype == BondIds.NeonJackal ? Jackal : archetype == BondIds.VioletWyvern ? Wyvern : Glint;
        }

        /// <summary>The place of every bone from its parent, for his own skeleton and one pet ("" keeps his own frame).</summary>
        public static Vector3[] Local(string archetype, RigLayout his)
        {
            Frame f = Of(archetype);
            float s = his.Scale;
            Vector3[] l = new Vector3[Count];
            Array.Copy(his.Local, l, RigLayout.BoneCount);
            l[RigLayout.UpperArmL].x -= f.Shoulder * s;
            l[RigLayout.UpperArmR].x += f.Shoulder * s;
            l[RigLayout.ThighL].x -= f.Hip * s;
            l[RigLayout.ThighR].x += f.Hip * s;
            l[RigLayout.Neck].z += f.NeckAhead * s;
            l[RigLayout.Head].y += f.HeadUp * s;
            l[RigLayout.Head].z += f.HeadAhead * s;
            for (int i = RigLayout.BodyBoneCount; i < RigLayout.BoneCount; i++) l[i] *= f.Hand;
            l[Jaw] = JawFromHead * s;
            Vector3 chest = his.World[RigLayout.Chest], hips = his.World[RigLayout.Hips];
            for (int i = 0; i < WingBones; i++)
            {
                Vector3 r = i == 0 ? WingAt[0] * s - chest : (WingAt[i] - WingAt[i - 1]) * s;
                l[WingR + i] = r;
                l[WingL + i] = Mirror(r);
            }
            for (int i = 0; i < TailBones; i++) l[Tail + i] = i == 0 ? TailAt[0] * s - hips : (TailAt[i] - TailAt[i - 1]) * s;
            return l;
        }

        /// <summary>The place of every bone in the rest pose, from the ground between his feet.</summary>
        public static Vector3[] Rest(string archetype, RigLayout his)
        {
            Vector3[] l = Local(archetype, his), at = new Vector3[Count];
            for (int i = 0; i < Count; i++) at[i] = Parent[i] < 0 ? l[i] : at[Parent[i]] + l[i];
            return at;
        }

        /// <summary>
        /// Does a Senior already give him this piece? Its arms from the elbow down, its wings and tail whole, and of the crystals (slot 2
        /// and 3) those on the shoulders, the back and the head. The rest of him stays himself.
        /// </summary>
        public static bool Given(int bone, int slot)
        {
            if (bone >= WingL) return true;
            if (bone == Jaw) return false;
            if (bone >= RigLayout.BodyBoneCount || bone == RigLayout.ForearmL || bone == RigLayout.ForearmR || bone == RigLayout.HandL || bone == RigLayout.HandR) return true;
            bool grown = slot == 2 || slot == 3;
            return grown && (bone == RigLayout.UpperArmL || bone == RigLayout.UpperArmR || bone == RigLayout.Chest || bone == RigLayout.Spine || bone == RigLayout.Neck || bone == RigLayout.Head);
        }

        private static Vector3 Mirror(Vector3 v)
        {
            return new Vector3(-v.x, v.y, v.z);
        }

        /// <summary>
        /// Turns the added bones: rotation (from the parent) and scale of the jaw, the wings and the tail go into the two lists at the
        /// indices of the skeleton; his own bones stay untouched.
        /// </summary>
        public static void Pose(in OneBodyMove m, Quaternion[] turn, Vector3[] scale)
        {
            turn[Jaw] = QMath.AX(26f * Mathf.Clamp01(m.Jaw));
            scale[Jaw] = Vector3.one;
            Wing(m, WingR, false, turn, scale);
            Wing(m, WingL, true, turn, scale);
            float swing = Mathf.Clamp01(m.WaveSize), prone = Mathf.Clamp01(m.Prone);
            for (int i = 0; i < TailBones; i++)
            {
                float k = (i + 1f) / TailBones, late = m.Wave - i * 0.75f;
                float side = Mathf.Sin(late) * (4f + 9f * k) * swing + m.Bend * (0.10f + 0.12f * k);
                float up = Mathf.Sin(late * 0.62f + 0.8f) * 3.5f * swing + m.Lift * (i == 0 ? 0.40f : 0.12f);
                // Upright the tail hangs back and down; lying in the air it runs on behind his legs.
                float down = i == 0 ? -46f * prone : -3f * prone;
                turn[Tail + i] = QMath.AY(-side) * QMath.AX(up + down);
                scale[Tail + i] = Vector3.one;
            }
        }

        private static void Wing(in OneBodyMove m, int first, bool left, Quaternion[] turn, Vector3[] scale)
        {
            float open = QMath.Smooth01(Mathf.Clamp01(m.Open)), size = Mathf.Clamp01(m.BeatSize) * open, prone = Mathf.Clamp01(m.Prone);
            Quaternion up = QMath.Identity;
            for (int i = 0; i < WingBones; i++)
            {
                Vector3 rest = i < WingBones - 1 ? WingAt[i + 1] - WingAt[i] : WingTip - WingAt[i];
                Quaternion from = Frame3(Side(rest, left), Side(SkinRest, left), left);
                Quaternion shut = QMath.Inverse(up) * (Frame3(Side(Folded[i], left), Side(FoldedSkin[i], left), left) * QMath.Inverse(from));
                Quaternion wide = Frame3(Side(Spread[i], left), Side(SpreadSkin, left), left) * QMath.Inverse(from);
                Quaternion before = i == 0 ? QMath.Identity : SpreadTurn(i - 1, left);
                Quaternion local = QMath.Slerp(shut, QMath.Inverse(before) * wide, open);
                // The beat runs out along the wing: the shoulder leads, the tip comes last.
                float a = Mathf.Sin(m.Beat - i * 0.55f) * (i == 0 ? 26f : i == 1 ? 13f : 9f) * size;
                Vector3 axis = Vector3.Lerp(new Vector3(0f, 0.45f, 0.9f), Vector3.up, prone).normalized;
                local = QMath.AngleAxis(left ? -a : a, axis) * local;
                turn[first + i] = local;
                // Only the hand of the wing closes its skin; what hangs on it closes with it.
                scale[first + i] = i == 2 ? new Vector3(1f, Mathf.Lerp(FoldedDepth, 1f, open), 1f) : Vector3.one;
                up = Frame3(Side(Folded[i], left), Side(FoldedSkin[i], left), left) * QMath.Inverse(from);
            }
        }

        private static Quaternion SpreadTurn(int i, bool left)
        {
            Vector3 rest = i < WingBones - 1 ? WingAt[i + 1] - WingAt[i] : WingTip - WingAt[i];
            return Frame3(Side(Spread[i], left), Side(SpreadSkin, left), left) * QMath.Inverse(Frame3(Side(rest, left), Side(SkinRest, left), left));
        }

        private static Vector3 Side(Vector3 v, bool left)
        {
            return left ? Mirror(v) : v;
        }

        /// <summary>A turn whose x runs along the part (outward on both sides) and whose y runs against its skin.</summary>
        private static Quaternion Frame3(Vector3 along, Vector3 skin, bool left)
        {
            Vector3 x = (left ? -along : along).normalized, y = -skin;
            y = (y - x * Vector3.Dot(x, y)).normalized;
            return QMath.FromBasis(x, y, Vector3.Cross(x, y));
        }
    }
}
