using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// How he holds a caught bolt, free of the engine: the arm stands out beside him, the palm looks up and the fingers close
    /// round the crystal that turns above it. Side is 1 for his right hand and -1 for the left one; x is his right, z his front.
    /// </summary>
    public static class CatchArm
    {
        /// <summary>From his shoulder to his wrist, in metres for a body of scale 1.</summary>
        public static Vector3 Wrist(int side) { return new Vector3(0.25f * side, -0.14f, 0.27f); }

        /// <summary>Where the elbow goes: down, out and a little back.</summary>
        public static Vector3 Pole(int side) { return new Vector3(0.7f * side, -0.65f, -0.3f); }

        /// <summary>Where his fingers point and where his palm looks.</summary>
        public static Vector3 Fingers(int side) { return new Vector3(0.42f * side, 0.18f, 0.89f); }
        public static Vector3 Palm(int side) { return new Vector3(0.22f * side, 1f, -0.1f); }

        /// <summary>Metres from the middle of the palm to the middle of the bolt.</summary>
        public const float Over = 0.16f;

        /// <summary>A hand about to close: the palm open, the fingers bent up round the crystal.</summary>
        public static HandGrip Fingertips { get { return new HandGrip { Curl = 0.16f, IndexCurl = 0.10f, ThumbCurl = -0.35f, Spread = 1.1f, Claw = 0.55f }; } }

        /// <summary>
        /// Two bones of these lengths from the shoulder to a point: gives the elbow, bent the way of pole, and the point the wrist
        /// really reaches (a point too far away is brought near).
        /// </summary>
        public static Vector3 Elbow(Vector3 shoulder, Vector3 wrist, Vector3 pole, float upper, float lower, out Vector3 reached)
        {
            Vector3 to = wrist - shoulder;
            float far = to.magnitude;
            Vector3 n = far > 0.0001f ? to / far : Vector3.down;
            far = Mathf.Clamp(far, Mathf.Abs(upper - lower) + 0.01f, (upper + lower) * 0.995f);
            reached = shoulder + n * far;
            float along = (upper * upper - lower * lower + far * far) / (2f * far);
            Vector3 bend = pole - n * Vector3.Dot(pole, n);
            if (bend.sqrMagnitude < 1e-6f) bend = Vector3.Cross(n, Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.right);
            return shoulder + n * along + bend.normalized * Mathf.Sqrt(Mathf.Max(0f, upper * upper - along * along));
        }

        /// <summary>The turn from one direction to another round an axis, in degrees.</summary>
        public static float Twist(Vector3 from, Vector3 to, Vector3 axis)
        {
            Vector3 a = axis.normalized, f = from - a * Vector3.Dot(from, a), t = to - a * Vector3.Dot(to, a);
            if (f.sqrMagnitude < 1e-6f || t.sqrMagnitude < 1e-6f) return 0f;
            return Mathf.Atan2(Vector3.Dot(Vector3.Cross(f, t), a), Vector3.Dot(f, t)) * Mathf.Rad2Deg;
        }
    }
}
