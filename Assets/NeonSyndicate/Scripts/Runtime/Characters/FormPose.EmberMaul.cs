using UnityEngine;
using static NeonSyndicate.FormMake;

namespace NeonSyndicate
{
    /// <summary>Ember maul: a smith. Upright, feet wide, the maul on the right shoulder with the left hand on the haft; slow, whole body blows.</summary>
    public static partial class FormPoseBook
    {
        static partial void EmberMaul(FormMove[] row, ref FormStyle s)
        {
            s.Wide = 0.08f; s.Crouch = 0.02f; s.Lean = 0f; s.HipTurn = 8f; s.StepScale = 0.9f;
            // Rest: tall, wide, the head of the maul behind the right shoulder.
            FormKey rest = P(12f, 0f, -6f, 0.03f, 0.08f, 0.06f, 0.13f, V(0.45f, -0.3f, 0.82f), V(-0.1f, 0.92f, -0.38f)).Grip(0.03f);
            row[(int)FormSlot.Rest] = Hold(rest);

            // 1 level swing from the hips, turn 55, the follow through carries a step.
            row[(int)FormSlot.Light1] = Move(
                P(55f, 36f, 2f, 0.08f, 0.02f, 0.10f, 0.13f, V(0.8f, -0.3f, -0.5f), V(0.55f, 0.12f, -0.82f)).Grip(0.03f),
                P(-42f, -30f, 14f, 0.12f, 0.58f, 0.06f, 0.10f, V(-0.08f, -0.25f, 1f), V(-0.3f, -0.08f, 0.95f)).Mid(V(0.7f, -0.25f, 0.65f), V(0.78f, 0f, 0.62f)).Off(V(-0.6f, -0.5f, -0.5f), V(-0.9f, -0.1f, -0.3f)),
                P(-78f, -46f, 14f, 0.12f, 0.62f, -0.10f, 0.10f, V(-0.6f, -0.2f, 0.75f), V(-0.95f, 0.05f, 0.2f)).Off(V(-0.6f, -0.5f, -0.5f), V(-0.9f, -0.1f, -0.3f)), 0.45f);
            // 2 overhead with both hands: the heels lift, then everything drops.
            FormKey up = P(6f, 0f, -14f, -0.05f, 0.08f, 0.06f, 0.12f, V(0.2f, 0.95f, -0.12f), V(0.05f, 0.6f, -0.8f)).Grip(0.03f);
            row[(int)FormSlot.Light2] = Move(up,
                P(-6f, -4f, 36f, 0.22f, 0.38f, 0.06f, 0.14f, V(0f, -0.32f, 1f), V(0f, -0.55f, 0.85f)).Mid(V(0.05f, 0.7f, 0.7f), V(0f, 0.75f, 0.65f)).Grip(0.03f),
                P(-6f, -4f, 42f, 0.26f, 0.38f, 0.06f, 0.14f, V(0f, -0.6f, 0.8f), V(0f, -0.9f, 0.45f)).Grip(0.03f), 0.45f);
            // More: a low sweep all the way round, the body carried after it.
            row[(int)FormSlot.More] = Move(
                P(62f, 40f, 12f, 0.16f, 0.0f, 0.12f, 0.14f, V(0.8f, -0.5f, -0.4f), V(0.6f, -0.35f, -0.7f)).Grip(0.03f),
                P(-50f, -34f, 20f, 0.2f, 0.5f, 0.06f, 0.12f, V(-0.1f, -0.45f, 0.9f), V(-0.35f, -0.35f, 0.87f)).Mid(V(0.7f, -0.45f, 0.55f), V(0.8f, -0.3f, 0.5f)).Off(V(-0.6f, -0.5f, -0.5f), V(-0.9f, -0.1f, -0.3f)),
                P(-95f, -50f, 20f, 0.2f, 0.5f, -0.1f, 0.12f, V(-0.7f, -0.4f, 0.6f), V(-0.95f, -0.3f, 0f)).Off(V(-0.6f, -0.5f, -0.5f), V(-0.9f, -0.1f, -0.3f)), 0.45f);

            // Heavy: the maul far behind and low, the body up on its toes, then the slam.
            FormKey back = P(34f, 30f, -14f, -0.06f, 0.06f, 0.10f, 0.12f, V(0.5f, -0.5f, -0.7f), V(0.3f, -0.72f, -0.63f)).Off(V(-0.3f, 0.2f, 0.9f), V(-0.1f, 0.6f, 0.8f));
            FormKey slam = P(-10f, -8f, 46f, 0.32f, 0.40f, 0.08f, 0.16f, V(0f, -0.6f, 0.8f), V(0f, -0.85f, 0.52f)).Mid(V(0.15f, 0.9f, 0.3f), V(0f, 0.9f, 0.45f)).Grip(0.03f);
            FormKey slamEnd = P(-10f, -8f, 50f, 0.36f, 0.40f, 0.08f, 0.16f, V(0f, -0.75f, 0.65f), V(0f, -0.97f, 0.25f)).Grip(0.03f);
            row[(int)FormSlot.Heavy] = Move(back, slam, slamEnd, 0.4f);
            row[(int)FormSlot.Finish] = Move(up, slam, slamEnd, 0.45f);
            row[(int)FormSlot.Plunge] = Move(up, slam, slamEnd, 0.6f);
            // Charged: he leans back 15 under the weight held high behind him.
            row[(int)FormSlot.Charge] = Hold(P(20f, 24f, -17f, 0.04f, 0.10f, 0.12f, 0.14f, V(0.35f, 0.85f, -0.4f), V(0.15f, 0.35f, -0.92f)).Off(V(-0.3f, 0.2f, 0.9f), V(-0.1f, 0.6f, 0.8f)));

            // Launch: the head comes up from the floor in front of him.
            row[(int)FormSlot.Launch] = Move(
                P(30f, 20f, 34f, 0.28f, 0.1f, 0.1f, 0.14f, V(0.4f, -0.8f, -0.3f), V(0.2f, -0.95f, -0.2f)).Grip(0.03f),
                P(-20f, -6f, -10f, -0.02f, 0.5f, 0.06f, 0.12f, V(0f, 0.3f, 0.95f), V(0f, 0.55f, 0.83f)).Mid(V(0.1f, -0.6f, 0.8f), V(0f, -0.4f, 0.9f)).Grip(0.03f),
                P(-24f, -6f, -16f, -0.03f, 0.5f, 0.06f, 0.12f, V(0.1f, 0.85f, 0.5f), V(0f, 0.95f, -0.2f)).Grip(0.03f), 0.45f);
            row[(int)FormSlot.Roll] = row[(int)FormSlot.Launch];
            // Dash, air, counter and far: the overhead, from the run, from the jump (the knees belong to the jump) and as the answer.
            row[(int)FormSlot.Dash] = Move(up, slam, slamEnd, 0.5f);
            row[(int)FormSlot.Air] = row[(int)FormSlot.Light2];
            row[(int)FormSlot.Counter] = Move(up, slam, slamEnd, 0.55f);
            row[(int)FormSlot.Far] = Move(
                P(6f, 0f, -18f, -0.06f, 0.06f, 0.06f, 0.10f, V(0.2f, 0.95f, -0.2f), V(0.05f, 0.45f, -0.9f)).Grip(0.03f), slam, slamEnd, 0.45f);
            // Special (played mirrored on the off hand): the head is dragged along the ground from behind to the front.
            row[(int)FormSlot.Special] = Move(
                P(44f, 24f, 20f, 0.18f, 0.0f, 0.14f, 0.12f, V(0.4f, -0.7f, -0.6f), V(0.2f, -0.8f, -0.57f)).Off(V(-0.5f, -0.5f, 0.6f), V(-0.6f, 0.1f, 0.8f)),
                P(-34f, -20f, 26f, 0.24f, 0.5f, 0.06f, 0.12f, V(0f, -0.7f, 0.7f), V(0f, -0.55f, 0.83f)).Mid(V(0.3f, -0.9f, 0.2f), V(0.1f, -0.95f, 0.3f)).Off(V(-0.6f, -0.5f, -0.5f), V(-0.9f, -0.1f, -0.3f)),
                P(-40f, -24f, 10f, 0.14f, 0.5f, 0.06f, 0.12f, V(0f, -0.2f, 0.98f), V(0f, 0.3f, 0.95f)).Off(V(-0.6f, -0.5f, -0.5f), V(-0.9f, -0.1f, -0.3f)), 0.45f);
        }
    }
}
