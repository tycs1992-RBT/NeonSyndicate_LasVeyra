using UnityEngine;

namespace NeonSyndicate
{
    // His arm while a bolt sits in the palm: it comes up beside his head, the open palm turned up and back, so that everybody
    // behind him sees the ball above it. The numbers stand in CatchArm. When the hand strikes or throws its own pose wins.
    public sealed partial class ArmWeapons
    {
        private readonly float[] _holdUp = new float[2];

        /// <summary>After the pose of the body and before the visible body copies it (LiveCastVisual, 2010).</summary>
        internal void HoldCaught()
        {
            PlayerController p = Game.Player;
            if (p == null || p.Rig == null || p.Anim == null || GameTime.Paused || p.Anim.RestFrame == Time.frameCount) return;
            float dt = Time.deltaTime;
            bool free = p.Combat != null && p.Combat.State == PlayerCombat.Phase.Free && !p.IsDead && !p.IsRagdolled;
            for (int h = 0; h < 2; h++)
            {
                // The other hand may strike meanwhile.
                bool own = _move == Move.None || (_move == Move.Hand && _hand == HandMove.Palm && _palmLeft != (h == 1));
                bool holds = _palmBolts[h].Full && free && own && _throws != h;
                _holdUp[h] = Mathf.MoveTowards(_holdUp[h], holds ? 1f : 0f, dt / (holds ? 0.13f : 0.10f));
                if (_holdUp[h] > 0.001f) LiftArm(p.Rig, p.transform.rotation, h == 1, Mathf.SmoothStep(0f, 1f, _holdUp[h]), CatchArm.Wrist(h == 1 ? -1 : 1), CatchArm.Pole(h == 1 ? -1 : 1), CatchArm.Fingers(h == 1 ? -1 : 1), CatchArm.Palm(h == 1 ? -1 : 1), CatchArm.Fingertips);
            }
        }

        /// <summary>The guard of an enemy who knows a move: both forearms upright before his chest. Shove pushes them aside (metres, his right is positive).</summary>
        internal static void GuardArms(HumanoidRig rig, Quaternion body, float w, float shove)
        {
            for (int side = -1; side <= 1; side += 2)
                LiftArm(rig, body, side < 0, w, CatchArm.GuardWrist(side) + new Vector3(shove, -0.4f * Mathf.Abs(shove), 0f), CatchArm.GuardPole(side), CatchArm.GuardFingers(side), CatchArm.GuardPalm(side), HandGrip.Fist);
        }

        /// <summary>Brings one arm into a pose with the weight w: its wrist (from the shoulder), the way of the elbow, the fingers and the palm, all seen from the body.</summary>
        private static void LiftArm(HumanoidRig rig, Quaternion body, bool left, float w, Vector3 wristAt, Vector3 pole, Vector3 fingers, Vector3 palmTo, HandGrip grip)
        {
            Transform upper = left ? rig.UpperArmL : rig.UpperArmR, fore = left ? rig.ForearmL : rig.ForearmR, hand = left ? rig.HandL : rig.HandR;
            if (upper == null || fore == null || hand == null) return;
            Vector3 root = upper.position, wrist;
            float a = (fore.position - root).magnitude, b = (hand.position - fore.position).magnitude;
            Vector3 goal = Vector3.Lerp(hand.position, root + body * (wristAt * rig.Scale), w);
            Vector3 elbow = CatchArm.Elbow(root, goal, body * pole, a, b, out wrist);
            // Half of the turn of the hand comes from the forearm, as in a real arm.
            Vector3 inner = left ? Vector3.right : Vector3.left, palm = body * palmTo, along = wrist - elbow;
            upper.rotation = QMath.FromTo(fore.position - root, elbow - root) * upper.rotation;
            fore.rotation = QMath.FromTo(hand.position - fore.position, along) * fore.rotation;
            fore.rotation = QMath.AngleAxis(CatchArm.Twist(fore.rotation * inner, palm, along) * 0.5f * w, along.normalized) * fore.rotation;
            Quaternion open = QMath.LookRotation(body * fingers, palm) * QMath.Inverse(QMath.LookRotation(Vector3.down, inner));
            hand.rotation = QMath.Slerp(hand.rotation, open, w);
            if (rig.Bones == null || rig.Detail == 0) return;
            for (int finger = 0; finger < RigLayout.FingerCount; finger++)
                for (int joint = 0; joint < RigLayout.FingerJoints; joint++)
                {
                    int bone = RigLayout.Finger(left ? 0 : 1, finger, joint);
                    if (bone < rig.Bones.Length && rig.Bones[bone] != null)
                        rig.Bones[bone].localRotation = QMath.Slerp(rig.Bones[bone].localRotation, HandPose.Rotation(left ? 0 : 1, finger, joint, grip), w);
                }
        }

        /// <summary>After everything that moves the hands: every caught bolt sits above its palm and never behind his back.</summary>
        internal void PlaceCaught()
        {
            PlayerController p = Game.Player;
            if (p == null || p.Rig == null) return;
            for (int h = 0; h < _palmBolts.Length; h++)
            {
                PalmBolt b = _palmBolts[h];
                if (!b.Full || b.Look == null) continue;
                bool left = h == 1;
                float held = Time.time - b.Since;
                b.Look.Place(Vector3.Lerp(b.From, Seat(p, left), Mathf.SmoothStep(0f, 1f, held / CatchThrowRules.Settle)), held, CatchThrowRules.Trembles(held));
            }
        }

        private Vector3 Seat(PlayerController p, bool left)
        {
            Transform hand = left ? p.Rig.HandL : p.Rig.HandR;
            if (hand == null) return HandPoint(p, left);
            float scale = p.Rig.Scale;
            Vector3 palm = hand.rotation * (left ? Vector3.right : Vector3.left), at = hand.TransformPoint(0f, -0.09f * scale, 0f) + palm * (CatchArm.Over * scale);
            // A hand's width of air under it: the open fingers are seen below the ball.
            at.y += 0.06f * scale;
            // Beside his shoulders: from the camera behind him it has to be seen past his body. A hand that throws takes it along.
            Vector3 side = p.transform.right * (left ? -1f : 1f);
            float wide = Vector3.Dot(at - p.transform.position, side);
            if (_throws != (left ? 1 : 0) && wide < CatchThrowRules.Wide) at += side * (CatchThrowRules.Wide - wide);
            return at;
        }
    }

    /// <summary>Lifts the arm that holds a bolt and the arms of enemies who know a move, after the pose of the body (0) and before everything that follows it (2000 and more).</summary>
    [DefaultExecutionOrder(1500)]
    public sealed class CaughtArmRunner : MonoBehaviour
    {
        private void LateUpdate()
        {
            if (ArmWeapons.Instance != null) ArmWeapons.Instance.HoldCaught();
            BattleFx.HoldReads();
        }
    }

    /// <summary>Puts the caught bolts above the palms after the gauntlets were placed (LookArms runs at 2100).</summary>
    [DefaultExecutionOrder(2140)]
    public sealed class CaughtBoltRunner : MonoBehaviour
    {
        private void LateUpdate() { if (ArmWeapons.Instance != null) ArmWeapons.Instance.PlaceCaught(); }
    }
}
