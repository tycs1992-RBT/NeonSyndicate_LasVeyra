using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Short ways to write the rows of a form by the body, not by loose points: the turn and lean of the body and the way the
    /// upper arm and the forearm point (root space, +Z is the enemy, +X his right). The wrists are worked out from the same
    /// bone chain the pose solver uses, so an arm that is written straight is straight. Free of the engine.
    /// </summary>
    internal static class FormMake
    {
        private const float Upper = 0.29f, Fore = 0.26f;

        public static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }

        /// <summary>The shoulder of a key on a body of unit height (side 1 right, -1 left).</summary>
        public static Vector3 Shoulder(ref FormKey k, int side)
        {
            Vector3 pelvis = new Vector3(0f, 0.93f - k.Drop, (k.Step - k.Back) * 0.45f);
            Quaternion rH = QMath.AY(k.Yaw);
            Quaternion rS = rH * (QMath.AX(k.Pitch * 0.55f) * QMath.AY(k.Twist * 0.45f));
            Vector3 pC = pelvis + rH * new Vector3(0f, 0.1f, 0f) + rS * new Vector3(0f, 0.24f, 0f);
            Quaternion rC = rS * (QMath.AX(k.Pitch * 0.45f) * QMath.AY(k.Twist * 0.55f));
            return pC + rC * new Vector3(0.2f * side, 0.19f, 0f);
        }

        private static Vector3 N(Vector3 v)
        {
            float m = Mathf.Sqrt(v.x * v.x + v.y * v.y + v.z * v.z);
            return m > 1e-6f ? v / m : Vector3.down;
        }

        /// <summary>
        /// One key: hips turn (positive is to his right), chest turn on top, forward lean, hip drop, how far the left foot is
        /// ahead and the right foot behind (negative back puts the right foot in front), added width, and the way the upper arm
        /// and the forearm of the weapon arm point.
        /// </summary>
        public static FormKey P(float yaw, float twist, float pitch, float drop, float step, float back, float wide, Vector3 upper, Vector3 fore)
        {
            FormKey k = new FormKey();
            k.Yaw = yaw; k.Twist = twist; k.Pitch = pitch; k.Drop = drop; k.Step = step; k.Back = back; k.Wide = wide;
            Vector3 u = N(upper), f = N(fore);
            k.R = Shoulder(ref k, 1) + u * Upper + f * Fore;
            k.RBlade = f;
            k.RPole = u - f;
            if (k.RPole.sqrMagnitude < 0.01f) k.RPole = new Vector3(0.6f, -0.7f, -0.3f);
            k.REdge = Vector3.up;
            return k;
        }

        /// <summary>The other arm by the way its upper arm and its forearm point. Its crystal runs on along the forearm: point it clear of the body.</summary>
        public static FormKey Off(this FormKey k, Vector3 upper, Vector3 fore)
        {
            Vector3 u = N(upper), f = N(fore);
            k.L = Shoulder(ref k, -1) + u * Upper + f * Fore;
            k.LPole = u - f;
            if (k.LPole.sqrMagnitude < 0.01f) k.LPole = new Vector3(-0.6f, -0.7f, -0.3f);
            k.HasL = true;
            return k;
        }

        /// <summary>The other hand closes on the weapon arm, a little above its wrist (two hands on one weapon).</summary>
        public static FormKey Grip(this FormKey k, float along)
        {
            k.L = k.R - N(k.RBlade) * along + new Vector3(-0.05f, 0.02f, 0f);
            k.LPole = new Vector3(-0.7f, -0.6f, -0.3f);
            k.HasL = true;
            return k;
        }

        /// <summary>Halfway into the hit the arm passes this (as arm directions on the body of this key), so the weapon swings on an arc.</summary>
        public static FormKey Mid(this FormKey k, Vector3 upper, Vector3 fore)
        {
            Vector3 u = N(upper), f = N(fore);
            k.RMid = Shoulder(ref k, 1) + u * Upper + f * Fore;
            k.RBladeMid = f;
            k.HasMid = true;
            return k;
        }

        /// <summary>A whole move.</summary>
        public static FormMove Move(FormKey wind, FormKey hit, FormKey end, float snap)
        {
            FormMove m = new FormMove();
            m.Set = true; m.Wind = wind; m.Hit = hit; m.End = end; m.Snap = snap;
            return m;
        }

        /// <summary>A pose that is held (the rest in a fight, a heavy that charges).</summary>
        public static FormMove Hold(FormKey k) { return Move(k, k, k, 1f); }
    }
}
