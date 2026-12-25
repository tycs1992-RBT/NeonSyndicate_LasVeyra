using NUnit.Framework;
using UnityEngine;

namespace NeonSyndicate.Tests
{
    /// <summary>
    /// The hands: the finger shapes are real shapes (a fist closes on the palm, splayed fingers stand apart, the thumb
    /// opposes), every hand move and every power has a row, nothing is NaN, and at the hit the striking hand is clear of his
    /// outline for a camera behind him.
    /// </summary>
    public sealed class HandPoseTests
    {
        private const float Dt = 1f / 120f;

        /// <summary>The tip of a finger of the right hand in the hand's own space (fingers along -Y, the palm is -X, the thumb's side +Z).</summary>
        private static Vector3 Tip(RigLayout L, HandGrip g, int finger, out Vector3 knuckle)
        {
            Vector3 pos = Vector3.zero;
            Quaternion rot = QMath.Identity;
            knuckle = Vector3.zero;
            for (int j = 0; j < 3; j++)
            {
                int bone = RigLayout.Finger(1, finger, j);
                pos += rot * L.Local[bone];
                if (j == 0) knuckle = pos;
                rot = rot * HandPose.Rotation(1, finger, j, g);
            }
            Vector3 last = finger == 4 ? L.Local[RigLayout.Finger(1, finger, 2)] * 0.8f : Vector3.down * (RigLayout.FingerLength(finger) * 0.24f * L.Scale);
            return pos + rot * last;
        }

        [Test]
        public void FistFingersReachThePalm()
        {
            RigLayout L = RigLayout.From(Appearance.Malik());
            HandGrip fist = HandShapes.Of(HandShape.Fist);
            for (int f = 0; f < 4; f++)
            {
                Vector3 knuckle, tip = Tip(L, fist, f, out knuckle);
                Assert.Less(tip.x, 0f, "finger " + f + " curls to the palm's side");
                Assert.Less(Mathf.Abs(tip.x), 0.045f * L.Scale, "finger " + f + " lies on the palm");
                Assert.Less((tip - knuckle).magnitude, 0.05f * L.Scale, "finger " + f + " is rolled up");
            }
        }

        [Test]
        public void SpreadFingersDoNotTouchAndBendBack()
        {
            RigLayout L = RigLayout.From(Appearance.Malik());
            HandGrip spread = HandShapes.Of(HandShape.Spread), palm = HandShapes.Of(HandShape.Palm);
            Vector3 k;
            for (int f = 0; f < 3; f++)
            {
                float open = (Tip(L, spread, f, out k) - Tip(L, spread, f + 1, out k)).magnitude;
                float closed = (Tip(L, palm, f, out k) - Tip(L, palm, f + 1, out k)).magnitude;
                Assert.Greater(open, 0.03f * L.Scale, "fingers " + f + " and " + (f + 1) + " stand apart");
                Assert.Greater(open, closed * 1.4f);
            }
            Assert.Greater(Tip(L, spread, 1, out k).x, 0.004f * L.Scale, "the splayed fingers bend back, away from the palm");
        }

        [Test]
        public void ThumbOpposes()
        {
            RigLayout L = RigLayout.From(Appearance.Malik());
            Vector3 k;
            Vector3 open = Tip(L, HandShapes.Of(HandShape.Spread), 4, out k), shut = Tip(L, HandShapes.Of(HandShape.Fist), 4, out k);
            Assert.Less(shut.x, -0.03f * L.Scale, "the thumb of a fist is in front of the palm");
            Assert.Less(shut.z, open.z - 0.02f * L.Scale, "the thumb of a fist has crossed towards the fingers");
            Assert.Greater(open.z, 0.05f * L.Scale, "the thumb of a splayed hand stands out to the side");
        }

        [Test]
        public void AnOpenHandShowsFiveFingers()
        {
            RigLayout L = RigLayout.From(Appearance.Malik());
            foreach (HandShape shape in new[] { HandShape.Spread, HandShape.Palm })
            {
                Vector3 root, side;
                Vector3 thumb = Tip(L, HandShapes.Of(shape), 4, out root), index = Tip(L, HandShapes.Of(shape), 0, out side);
                Vector3 way = (thumb - root).normalized;
                Assert.Greater(way.z, 0.6f, shape + ": the thumb stands out to the side");
                Assert.Greater(way.x, -0.45f, shape + ": and not in front of the palm, where nobody sees it from behind him");
                Assert.Less(way.x, 0.15f, shape + ": nor behind the hand");
                Assert.Greater(thumb.z - index.z, 0.02f * L.Scale, shape + ": there is air between the thumb and the first finger");
            }
        }

        [Test]
        public void EveryShapeIsItsOwn()
        {
            RigLayout L = RigLayout.From(Appearance.Malik());
            for (int a = 0; a < (int)HandShape.Count; a++)
                for (int b = a + 1; b < (int)HandShape.Count; b++)
                {
                    float d = 0f;
                    Vector3 k;
                    for (int f = 0; f < 5; f++) d += (Tip(L, HandShapes.Of((HandShape)a), f, out k) - Tip(L, HandShapes.Of((HandShape)b), f, out k)).magnitude;
                    Assert.Greater(d, 0.02f * L.Scale, (HandShape)a + " and " + (HandShape)b + " look alike");
                }
        }

        private static Vector3[] World(HumanoidPose pose)
        {
            RigLayout L = pose.Layout;
            Vector3[] pos = new Vector3[RigLayout.BodyBoneCount];
            Quaternion[] rot = new Quaternion[RigLayout.BodyBoneCount];
            for (int i = 0; i < RigLayout.BodyBoneCount; i++)
            {
                int parent = RigLayout.Parent[i];
                Vector3 local = i == 0 ? pose.HipsPosition : L.Local[i];
                Assert.IsFalse(float.IsNaN(pose.Local[i].x + pose.Local[i].w + local.x), "bone " + i + " is NaN");
                if (parent < 0) { pos[i] = local; rot[i] = pose.Local[i]; }
                else { pos[i] = pos[parent] + rot[parent] * local; rot[i] = rot[parent] * pose.Local[i]; }
            }
            return pos;
        }

        private static PoseInput Input(int slot, float t)
        {
            PoseInput p = PoseInput.Idle();
            p.Ready = 1f;
            p.Form1 = FormPoseBook.Hands + 1;
            if (slot > 0)
            {
                p.FormSlot = slot;
                p.FormTime = FormPoseBook.HandSeconds((FormSlot)slot);
                p.AttackT = t;
                p.AttackWindup = 0.3f;
                p.AttackActive = 0.2f;
            }
            return p;
        }

        private static HumanoidPose AtHit(FormSlot slot)
        {
            HumanoidPose pose = new HumanoidPose(RigLayout.From(Appearance.Malik()));
            PoseInput p;
            for (int i = 0; i < 200; i++) { p = Input(0, -1f); pose.Solve(ref p, Dt); }
            float total = FormPoseBook.HandSeconds(slot);
            for (float t = Dt; t <= total * 0.5f; t += Dt) { p = Input((int)slot, t / total); pose.Solve(ref p, Dt); }
            return pose;
        }

        [Test]
        public void EveryHandMoveHasARowAndAShape()
        {
            ArmKind hands = (ArmKind)FormPoseBook.Hands;
            FormSlot[] need = { FormSlot.Rest, FormSlot.Light1, FormSlot.Light2, FormSlot.Light3, FormSlot.Light4, FormSlot.More, FormSlot.Heavy, FormSlot.Charge, FormSlot.Launch,
                FormSlot.Slam, FormSlot.Dash, FormSlot.Air, FormSlot.Plunge, FormSlot.Roll, FormSlot.Counter, FormSlot.Palm, FormSlot.PalmLeft, FormSlot.Volley, FormSlot.Clap,
                FormSlot.Beam, FormSlot.Grab, FormSlot.Throw };
            foreach (FormSlot s in need)
            {
                FormMove m = FormPoseBook.Get(hands, s);
                Assert.IsTrue(m.Set, s + " has no row");
                Assert.IsTrue(m.Wind.Shaped && m.Hit.Shaped && m.End.Shaped, s + " does not name its hands");
                Assert.Greater(HumanoidPose.FormSeconds(hands, s), 0.2f);
            }
            // The chain goes right, left: the second light strikes with the left hand.
            Assert.Greater(FormPoseBook.Get(hands, FormSlot.Light1).Hit.R.z, FormPoseBook.Get(hands, FormSlot.Light1).Hit.L.z + 0.4f);
            Assert.Greater(FormPoseBook.Get(hands, FormSlot.Light2).Hit.L.z, FormPoseBook.Get(hands, FormSlot.Light2).Hit.R.z + 0.4f);
        }

        [Test]
        public void StrikingHandIsClearOfHisOutlineFromBehind()
        {
            // Not in this list on purpose: Clap, Beam and Slam end with the hands in front of the chest (the order says so).
            FormSlot[] slots = { FormSlot.Light1, FormSlot.Light2, FormSlot.Light3, FormSlot.Light4, FormSlot.More, FormSlot.Heavy, FormSlot.Launch, FormSlot.Dash, FormSlot.Roll,
                FormSlot.Counter, FormSlot.Palm, FormSlot.PalmLeft, FormSlot.Volley, FormSlot.Grab, FormSlot.Throw };
            foreach (FormSlot slot in slots)
            {
                HumanoidPose pose = AtHit(slot);
                Vector3[] w = World(pose);
                float s = pose.Layout.Scale;
                bool left = slot == FormSlot.Light2 || slot == FormSlot.PalmLeft;
                Vector3 hand = w[left ? RigLayout.HandL : RigLayout.HandR], chest = w[RigLayout.Chest], head = w[RigLayout.Head];
                bool wide = Mathf.Abs(hand.x - chest.x) > 0.27f * s, high = hand.y > head.y + 0.02f * s && Mathf.Abs(hand.x - head.x) > 0.13f * s;
                Assert.IsTrue(wide || high, slot + ": the hand is hidden by his back (x " + (hand.x - chest.x) + ", y " + hand.y + ", head " + head.y + ")");
                Assert.AreNotEqual(HandShape.Count, left ? pose.ShapeWishL : pose.ShapeWishR, slot + " names no hand shape at the hit");
            }
        }

        [Test]
        public void EveryPowerHasItsOwnHands()
        {
            RigLayout L = RigLayout.From(Appearance.Malik());
            for (int a = 0; a < PowerHands.Count; a++)
            {
                PowerHandRow r = PowerHands.Row(a);
                Assert.IsTrue(r.Start.Shaped && r.Leave.Shaped, "power " + a);
                Assert.That(r.In, Is.InRange(0.10f, 0.18f));
                Assert.AreEqual(0.25f, r.Out, 1e-4f);
                float w0, w1, wm;
                PowerHands.Key(a, 0f, out w0);
                PowerHands.Key(a, 1f, out w1);
                PowerHands.Key(a, PowerHands.LeaveAt(a) + 0.01f, out wm);
                Assert.AreEqual(0f, w0, 1e-4f);
                Assert.AreEqual(0f, w1, 1e-4f);
                Assert.AreEqual(1f, wm, 1e-4f);
                for (int b = a + 1; b < PowerHands.Count; b++)
                {
                    PowerHandRow o = PowerHands.Row(b);
                    bool same = (r.Leave.R - o.Leave.R).magnitude + (r.Leave.L - o.Leave.L).magnitude < 0.2f && r.Leave.ShapeR == o.Leave.ShapeR && r.Leave.ShapeL == o.Leave.ShapeL;
                    Assert.IsFalse(same, "powers " + a + " and " + b + " leave the hands alike");
                }
                // Played over a standing body: nothing is NaN and the wish is there when it leaves.
                HumanoidPose pose = new HumanoidPose(L);
                PoseInput p;
                for (int i = 0; i < 60; i++) { p = PoseInput.Idle(); pose.Solve(ref p, Dt); }
                float total = PowerHands.Total(a);
                for (float t = Dt; t <= r.In + 0.05f; t += Dt) { p = PoseInput.Idle(); pose.PowerHand = a + 1; pose.PowerPhase = t / total; pose.Solve(ref p, Dt); }
                World(pose);
                Assert.AreEqual(r.Leave.ShapeR, pose.ShapeWishR, "power " + a);
            }
        }

        [Test]
        public void FreeHandsOutsideAFightHaveNoWish()
        {
            HumanoidPose pose = new HumanoidPose(RigLayout.From(Appearance.Malik()));
            PoseInput p;
            for (int i = 0; i < 60; i++) { p = PoseInput.Idle(); pose.Solve(ref p, Dt); }
            Assert.AreEqual(HandShape.Count, pose.ShapeWishR);
            Assert.AreEqual(HandShape.Count, pose.ShapeWishL);
        }
    }
}
