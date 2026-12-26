using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// A goal for the hands, laid over everything else the body does: a point in the world that the right fist is driven
    /// to (a clash: knuckles against the enemy's knuckles; a big hand of light: his arm stretched out below it), or that both
    /// open palms are stretched at (a beam clash). The
    /// two bone arm solver of the pose does the work; this only says where the wrist has to be so that the FIST ends on
    /// the point, keeps the elbow bent outwards and never stretched past 172 degrees, and blends in and out softly.
    /// </summary>
    public sealed partial class HumanoidPose
    {
        /// <summary>Seconds to blend in and out, the metres from the wrist to the knuckles, and the widest the elbow may open (degrees).</summary>
        public const float GoalIn = 0.12f, GoalOut = 0.2f, GoalFist = 0.07f, GoalElbow = 172f;

        /// <summary>The point in the world. Set every frame while it is wanted.</summary>
        public Vector3 HandGoal;
        /// <summary>0 none (it blends out), 1 the right fist goes to the point, 2 both palms are stretched at it, 3 the left fist goes to it, 4 the right palm is laid on it.</summary>
        public int HandGoalKind;
        /// <summary>The shape of the hands that go to the point. Count leaves them as they are.</summary>
        public HandShape HandGoalShape = HandShape.Count;

        private float _goalW;
        private int _goalShown;
        private Vector3 _goalKept;

        /// <summary>His real place and the share the solver's world is shrunk by while he is drawn larger (HumanoidAnimator.Grow); 1 is the plain world.</summary>
        public Vector3 GoalRoot;
        public float GoalShrink = 1f;

        /// <summary>How much of the goal shows right now, 0 to 1.</summary>
        public float HandGoalWeight { get { return _goalW; } }

        private void HandGoals(ref PoseInput p, ref Body b, float dt)
        {
            if (HandGoalKind > 0)
            {
                _goalShown = HandGoalKind;
                _goalKept = HandGoal;
            }
            _goalW = Mathf.MoveTowards(_goalW, HandGoalKind > 0 ? 1f : 0f, dt / (HandGoalKind > 0 ? GoalIn : GoalOut));
            if (_goalW <= 0.001f || _goalShown <= 0) return;
            Vector3 point = QMath.AY(-p.RootYaw) * (GoalShrink != 1f ? (_goalKept - GoalRoot) * GoalShrink : _goalKept - p.RootPosition);
            Body a = b;
            if (HandGoalShape != HandShape.Count && HandGoalKind > 0 && _goalW > 0.3f)
            {
                if (_goalShown != 3) ShapeWishR = HandGoalShape;
                if (_goalShown == 2 || _goalShown == 3) ShapeWishL = HandGoalShape;
            }
            if (_goalShown == 1 || _goalShown == 4) a.AR = GoalArm(ref b, 1, point);
            else if (_goalShown == 3) a.AL = GoalArm(ref b, -1, point);
            else
            {
                // Two palms side by side, arms stretched at the point however far it is.
                Vector3 mid = (Shoulder(ref b, 1) + Shoulder(ref b, -1)) * 0.5f, way = Nrm(point - mid);
                Vector3 near = mid + way * ((_lu + _lf) * 0.97f);
                a.AR = GoalArm(ref b, 1, near + Vector3.right * (0.08f * _s));
                a.AL = GoalArm(ref b, -1, near - Vector3.right * (0.08f * _s));
            }
            // A palm that lies flat on a wall: the hand bent back at the wrist, the fingers up.
            if (_goalShown == 4) a.AR.Wrist = QMath.AX(-58f);
            Blend(ref b, ref a, _goalW * _goalW * (3f - 2f * _goalW));
        }

        /// <summary>
        /// The arm whose knuckles end on the point: the wrist stands a fist's length short of it along the forearm (found in
        /// three rounds, because the forearm turns as the wrist moves), the elbow leans outwards and a little down, the
        /// wrist is straight in line with the forearm.
        /// </summary>
        private Arm GoalArm(ref Body b, int side, Vector3 point)
        {
            Vector3 sh = Shoulder(ref b, side), pole = new Vector3(side * 0.85f, -0.5f, -0.15f);
            float most = HandGoalRules.Reach(_lu, _lf, GoalElbow), fist = GoalFist * _s;
            Vector3 hand = point - Nrm(point - sh) * fist;
            for (int i = 0; i < 3; i++)
            {
                Vector3 to = hand - sh;
                float far = to.magnitude;
                if (far > most) hand = sh + to * (most / far);
                else if (far < 0.12f * _s) hand = sh + Nrm(to) * (0.12f * _s);
                Vector3 elbow = HandGoalRules.Elbow(sh, hand, pole, _lu, _lf);
                hand = point - Nrm(hand - elbow) * fist;
            }
            Vector3 last = hand - sh;
            if (last.magnitude > most) hand = sh + last * (most / last.magnitude);
            Arm arm = IkArm(ref b, side, hand, pole);
            arm.Wrist = QMath.Identity;
            return arm;
        }
    }

    /// <summary>The plain geometry of a hand goal. Engine-free.</summary>
    public static class HandGoalRules
    {
        /// <summary>How far the wrist can be from the shoulder while the elbow opens no wider than this many degrees.</summary>
        public static float Reach(float upper, float fore, float elbowDegrees)
        {
            float c = Mathf.Cos(elbowDegrees * Mathf.Deg2Rad);
            return Mathf.Sqrt(Mathf.Max(0f, upper * upper + fore * fore - 2f * upper * fore * c));
        }

        /// <summary>Where the elbow of a two bone arm stands, bent to the side the pole points to.</summary>
        public static Vector3 Elbow(Vector3 shoulder, Vector3 hand, Vector3 pole, float upper, float fore)
        {
            Vector3 to = hand - shoulder;
            float far = Mathf.Clamp(to.magnitude, 1e-4f, upper + fore - 1e-4f);
            Vector3 dir = to.sqrMagnitude < 1e-8f ? Vector3.forward : to.normalized;
            float along = (upper * upper - fore * fore + far * far) / (2f * far);
            float off = Mathf.Sqrt(Mathf.Max(0f, upper * upper - along * along));
            Vector3 side = pole - dir * Vector3.Dot(pole, dir);
            side = side.sqrMagnitude < 1e-8f ? Vector3.down : side.normalized;
            return shoulder + dir * along + side * off;
        }

        /// <summary>The angle of the elbow in degrees (180 is a straight arm).</summary>
        public static float ElbowAngle(Vector3 shoulder, Vector3 elbow, Vector3 hand) { return Vector3.Angle(shoulder - elbow, hand - elbow); }
    }
}
