using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The wishes of the hands (which shape, where the palm looks) and the short layer of a crystal power over the upper body.
    /// The rows of the powers are in <see cref="PowerHands"/>, the rows of the hand moves in FormPose.Hands.cs.
    /// </summary>
    public sealed partial class HumanoidPose
    {
        /// <summary>The shape a move or a power wants for each hand in this frame; Count = no wish, the grip of the hold stays.</summary>
        public HandShape ShapeWishR = HandShape.Count, ShapeWishL = HandShape.Count;

        /// <summary>The power whose hands are shown: 0 none, else its place in CrystalPowerRules plus one. Set by the animator (CastPower).</summary>
        public int PowerHand;
        /// <summary>How far the hands of that power are, 0 to 1 over PowerHands.Total.</summary>
        public float PowerPhase;

        /// <summary>Keeps the shapes a key names. A mirrored move swaps the hands.</summary>
        private void WishShapes(ref FormKey k, bool mirror)
        {
            if (!k.Shaped) return;
            if (mirror) { ShapeWishR = k.ShapeL; ShapeWishL = k.ShapeR; }
            else { ShapeWishR = k.ShapeR; ShapeWishL = k.ShapeL; }
        }

        /// <summary>
        /// Turns the wrist so the palm faces one way and the fingers point another (side 1 right, -1 left). With only one of
        /// the two given the other is chosen: fingers along the forearm, or the palm down and a little inwards.
        /// </summary>
        private void HandWish(ref Arm arm, int side, Vector3 palm, Vector3 fingers)
        {
            bool hasPalm = palm.sqrMagnitude > 0.01f, hasFingers = fingers.sqrMagnitude > 0.01f;
            if (!hasPalm && !hasFingers) return;
            Vector3 f, n;
            if (hasFingers)
            {
                f = Nrm(fingers);
                n = hasPalm ? palm : new Vector3(-0.35f * side, -1f, 0f);
                n -= f * Vector3.Dot(n, f);
                if (n.sqrMagnitude < 1e-4f) n = Vector3.Cross(f, Vector3.right);
                n = Nrm(n);
            }
            else
            {
                n = Nrm(palm);
                f = arm.Hand - arm.Elbow;
                f -= n * Vector3.Dot(f, n);
                if (f.sqrMagnitude < 1e-4f * _s * _s) f = Vector3.up - n * n.y;
                if (f.sqrMagnitude < 1e-6f) f = Vector3.forward;
                f = Nrm(f);
            }
            arm.Blade = f;
            // The palm is the hand's -X on the right and +X on the left; +Z is the side of the thumb.
            arm.Edge = side > 0 ? Vector3.Cross(n, f) : Vector3.Cross(f, n);
            arm.HandW = 1f;
        }

        /// <summary>The held beam shakes the hands a little.</summary>
        private void BeamShake(ref FormKey k)
        {
            float a = Mathf.Sin(_idleT * 47f) * 0.006f, c = Mathf.Sin(_idleT * 61f + 1.3f) * 0.005f;
            k.R += new Vector3(a, c, 0f);
            k.L += new Vector3(-c, a, 0f);
        }

        /// <summary>The hands of a power, laid over the upper body; the legs keep walking.</summary>
        private void PowerLayer(ref PoseInput p, ref Body b)
        {
            if (PowerHand <= 0 || PowerHand > PowerHands.Count) return;
            float w;
            FormKey k = PowerHands.Key(PowerHand - 1, PowerPhase, out w);
            if (w <= 0.001f) return;
            Body a = FormBody(ref b, ref k, false, 0.6f);
            a.Urgency = b.Urgency;
            a.Plant = b.Plant;
            a.LL = b.LL;
            a.LR = b.LR;
            Blend(ref b, ref a, w);
            if (w > 0.4f) WishShapes(ref k, false);
        }
    }
}
