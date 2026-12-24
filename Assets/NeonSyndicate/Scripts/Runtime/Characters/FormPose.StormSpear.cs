using UnityEngine;
using static NeonSyndicate.FormMake;

namespace NeonSyndicate
{
    /// <summary>Storm spear: a couched lance. Deep and side on, the right hand back at the hip, the left hand forward on the shaft, heel to point one line.</summary>
    public static partial class FormPoseBook
    {
        static partial void StormSpear(FormMove[] row, ref FormStyle s)
        {
            s.Wide = 0.02f; s.Crouch = 0.06f; s.Lean = 4f; s.HipTurn = 20f; s.StepScale = 1.2f;
            Vector3 backUp = V(-0.3f, -0.3f, -0.9f), backFore = V(-0.2f, -0.25f, -0.95f);   // the left arm thrown back along the line
            // Rest: left foot far ahead, hips low, the shaft level at the hip.
            FormKey rest = P(62f, -8f, 8f, 0.16f, 0.32f, 0.26f, 0.02f, V(0.35f, -0.62f, -0.7f), V(-0.42f, 0.03f, 0.9f)).Grip(-0.3f);
            row[(int)FormSlot.Rest] = Hold(rest);

            FormKey couch = P(70f, 0f, 8f, 0.18f, 0.30f, 0.28f, 0.02f, V(0.4f, -0.45f, -0.8f), V(-0.4f, 0.03f, 0.92f)).Grip(-0.3f);
            // 1 thrust: the front knee goes to 90 and the whole line runs from the back heel to the point.
            FormKey thrust = P(-22f, -26f, 16f, 0.28f, 0.64f, 0.26f, 0.02f, V(-0.04f, -0.14f, 1f), V(0f, 0f, 1f)).Off(backUp, backFore);
            FormKey thrustEnd = P(-14f, -18f, 12f, 0.26f, 0.60f, 0.26f, 0.02f, V(0.1f, -0.4f, 0.9f), V(-0.05f, 0.04f, 1f)).Off(backUp, backFore);
            row[(int)FormSlot.Light1] = Move(couch, thrust, thrustEnd, 0.7f);
            // 2 a short stab: the feet stay, only the hands and the shoulder go.
            row[(int)FormSlot.Light2] = Move(
                P(30f, -10f, 12f, 0.26f, 0.58f, 0.26f, 0.02f, V(0.3f, -0.6f, -0.3f), V(-0.2f, 0.02f, 1f)).Grip(-0.3f),
                P(-6f, -36f, 16f, 0.27f, 0.62f, 0.26f, 0.02f, V(-0.04f, -0.2f, 1f), V(0f, -0.02f, 1f)).Grip(-0.3f),
                P(4f, -24f, 12f, 0.26f, 0.60f, 0.26f, 0.02f, V(0.2f, -0.6f, 0.5f), V(-0.1f, 0.02f, 1f)).Grip(-0.3f), 0.7f);
            // 3 the shaft is swept wide at the height of the waist.
            row[(int)FormSlot.Light3] = Move(
                P(54f, 30f, 8f, 0.18f, 0.30f, 0.26f, 0.03f, V(0.7f, -0.6f, -0.2f), V(0.92f, -0.1f, 0.3f)).Grip(-0.3f),
                P(-36f, -36f, 12f, 0.22f, 0.66f, 0.22f, 0.03f, V(-0.08f, -0.4f, 0.92f), V(-0.22f, -0.05f, 0.97f)).Mid(V(0.5f, -0.5f, 0.7f), V(0.6f, -0.05f, 0.8f)).Off(backUp, backFore),
                P(-60f, -44f, 12f, 0.22f, 0.66f, 0.22f, 0.03f, V(-0.5f, -0.5f, 0.7f), V(-0.85f, -0.05f, 0.5f)).Off(backUp, backFore), 0.6f);
            row[(int)FormSlot.More] = Move(couch, thrust, thrustEnd, 0.7f);
            row[(int)FormSlot.Dash] = Move(couch,
                P(-26f, -28f, 24f, 0.30f, 0.74f, 0.34f, 0.02f, V(-0.02f, -0.08f, 1f), V(0f, 0f, 1f)).Off(backUp, backFore), thrustEnd, 0.75f);

            // Heavy: pulled back to full reach behind him, then the long lunge.
            FormKey drawn = P(82f, 18f, 4f, 0.22f, 0.22f, 0.36f, 0.02f, V(0.3f, -0.2f, -0.93f), V(-0.3f, 0f, 0.95f)).Off(V(-0.3f, -0.15f, 0.94f), V(-0.2f, 0.05f, 0.98f));
            FormKey lunge = P(-30f, -30f, 24f, 0.32f, 0.78f, 0.40f, 0.02f, V(0f, -0.08f, 1f), V(0f, 0f, 1f)).Off(backUp, backFore);
            FormKey lungeEnd = P(-24f, -24f, 18f, 0.30f, 0.74f, 0.38f, 0.02f, V(0.1f, -0.35f, 0.93f), V(-0.04f, 0.03f, 1f)).Off(backUp, backFore);
            row[(int)FormSlot.Heavy] = Move(drawn, lunge, lungeEnd, 0.5f);
            row[(int)FormSlot.Counter] = Move(couch,
                P(-36f, -34f, 28f, 0.32f, 0.86f, 0.36f, 0.02f, V(0f, -0.06f, 1f), V(0f, 0f, 1f)).Off(backUp, backFore), lungeEnd, 0.8f);
            row[(int)FormSlot.Charge] = Hold(P(88f, 22f, 2f, 0.28f, 0.20f, 0.40f, 0.02f, V(0.3f, -0.1f, -0.95f), V(-0.25f, 0.02f, 0.97f)).Off(V(-0.3f, -0.15f, 0.94f), V(-0.2f, 0.05f, 0.98f)));

            // Launch: the point dips and is lifted to the sky.
            row[(int)FormSlot.Launch] = Move(
                P(50f, 0f, 22f, 0.26f, 0.30f, 0.26f, 0.02f, V(0.3f, -0.7f, -0.6f), V(-0.2f, -0.45f, 0.87f)).Grip(-0.3f),
                P(-22f, -20f, -2f, 0.06f, 0.64f, 0.22f, 0.02f, V(0f, 0.05f, 1f), V(0f, 0.36f, 0.93f)).Grip(-0.3f),
                P(-14f, -10f, -10f, 0.04f, 0.56f, 0.22f, 0.02f, V(0.1f, 0.6f, 0.8f), V(0f, 0.9f, 0.4f)).Grip(-0.3f), 0.6f);
            row[(int)FormSlot.Roll] = row[(int)FormSlot.Light2];
            row[(int)FormSlot.Air] = Move(couch, thrust, thrustEnd, 0.7f);
            // Far: the javelin, the arm from behind the ear.
            FormKey ear = P(66f, 10f, -12f, 0.06f, 0.26f, 0.26f, 0.02f, V(0.6f, 0.45f, -0.65f), V(-0.25f, 0.3f, 0.92f)).Off(V(-0.3f, 0.05f, 0.95f), V(-0.15f, 0.2f, 0.97f));
            row[(int)FormSlot.Far] = Move(ear,
                P(-46f, -30f, 22f, 0.16f, 0.60f, 0.22f, 0.02f, V(0f, 0.2f, 0.98f), V(0f, -0.22f, 0.97f)).Mid(V(0.3f, 0.75f, 0.55f), V(0f, 0.25f, 0.97f)).Off(backUp, backFore),
                P(-60f, -36f, 28f, 0.18f, 0.60f, 0.22f, 0.02f, V(-0.3f, -0.5f, 0.8f), V(-0.5f, -0.75f, 0.4f)).Off(backUp, backFore), 0.55f);
            // Plunge and special (the special is played mirrored on the off hand): both hands plant the point downward.
            FormKey raised = P(10f, 0f, -8f, 0.0f, 0.10f, 0.10f, 0.05f, V(0.3f, 0.85f, 0.3f), V(-0.1f, -0.9f, 0.4f)).Grip(0.05f);
            FormKey planted = P(0f, 0f, 20f, 0.26f, 0.14f, 0.14f, 0.09f, V(0.2f, -0.3f, 0.93f), V(-0.12f, -0.98f, 0.12f)).Grip(0.05f);
            FormKey plantedEnd = P(0f, 0f, 24f, 0.30f, 0.14f, 0.14f, 0.09f, V(0.2f, -0.4f, 0.9f), V(-0.12f, -1f, 0.05f)).Grip(0.05f);
            row[(int)FormSlot.Plunge] = Move(raised, planted, plantedEnd, 0.6f);
            row[(int)FormSlot.Special] = Move(raised, planted, plantedEnd, 0.55f);
        }
    }
}
