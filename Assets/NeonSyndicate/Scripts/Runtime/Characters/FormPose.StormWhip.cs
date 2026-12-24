using UnityEngine;
using static NeonSyndicate.FormMake;

namespace NeonSyndicate
{
    /// <summary>Storm whip: tall and loose. The whip arm hangs out behind him, the left arm points at the enemy, and he leans away from him.</summary>
    public static partial class FormPoseBook
    {
        static partial void StormWhip(FormMove[] row, ref FormStyle s)
        {
            s.Wide = 0f; s.Crouch = 0f; s.Lean = -6f; s.HipTurn = 20f; s.StepScale = 0.7f;
            Vector3 pointUp = V(-0.3f, -0.1f, 0.95f), pointFore = V(-0.12f, 0.06f, 1f);    // the left arm points at the enemy
            Vector3 outUp = V(-0.8f, -0.4f, 0.4f), outFore = V(-0.9f, 0f, 0.4f);           // the left arm thrown out for balance
            // Rest: side on, upright, the whip arm low out behind.
            FormKey rest = P(52f, 0f, -9f, 0.0f, 0.12f, 0.16f, 0f, V(0.55f, -0.75f, -0.35f), V(0.55f, -0.5f, -0.67f)).Off(pointUp, pointFore);
            row[(int)FormSlot.Rest] = Hold(rest);

            // 1 a wide crack from behind, the arm ends fully long.
            row[(int)FormSlot.Light1] = Move(
                P(66f, 24f, -10f, 0.0f, 0.10f, 0.18f, 0f, V(0.7f, 0.25f, -0.7f), V(0.5f, 0.4f, -0.77f)).Off(pointUp, pointFore),
                P(-30f, -30f, -3f, 0.03f, 0.24f, 0.14f, 0f, V(0.08f, -0.04f, 1f), V(0f, -0.05f, 1f)).Mid(V(0.9f, 0.2f, 0.4f), V(0.95f, 0.1f, 0.3f)).Off(outUp, outFore),
                P(-44f, -36f, 0f, 0.03f, 0.24f, 0.14f, 0f, V(-0.3f, -0.3f, 0.9f), V(-0.6f, -0.4f, 0.7f)).Off(outUp, outFore), 0.6f);
            // 2 the crack comes back over his head.
            row[(int)FormSlot.Light2] = Move(
                P(-50f, -36f, -2f, 0.02f, 0.22f, 0.14f, 0f, V(-0.6f, 0.1f, 0.8f), V(-0.9f, 0.25f, 0.35f)).Off(outUp, outFore),
                P(-8f, -10f, -4f, 0.02f, 0.22f, 0.14f, 0f, V(0.12f, 0.12f, 1f), V(0.04f, -0.08f, 1f)).Mid(V(0f, 0.92f, 0.38f), V(0f, 1f, 0.05f)).Off(outUp, outFore),
                P(20f, 14f, -6f, 0.02f, 0.22f, 0.14f, 0f, V(0.5f, -0.4f, 0.77f), V(0.6f, -0.6f, 0.53f)).Off(pointUp, pointFore), 0.6f);
            // 3 a circle above his head; the body stands still under it.
            row[(int)FormSlot.Light3] = Move(
                P(30f, 0f, -6f, 0.0f, 0.12f, 0.16f, 0.02f, V(0.35f, 0.9f, -0.1f), V(0.6f, 0.75f, -0.3f)).Off(outUp, outFore),
                P(30f, 0f, -6f, 0.0f, 0.12f, 0.16f, 0.02f, V(0.25f, 0.95f, 0.1f), V(-0.6f, 0.75f, 0.3f)).Mid(V(0.3f, 0.9f, 0.2f), V(0.3f, 0.75f, 0.6f)).Off(outUp, outFore),
                P(30f, 0f, -6f, 0.0f, 0.12f, 0.16f, 0.02f, V(0.3f, 0.95f, -0.1f), V(-0.4f, 0.75f, -0.5f)).Off(outUp, outFore), 0.55f);
            // More: one long flick straight at him.
            FormKey flickBack = P(60f, 20f, -8f, 0.02f, 0.10f, 0.18f, 0f, V(0.5f, -0.3f, -0.8f), V(0.2f, 0.3f, -0.93f)).Off(pointUp, pointFore);
            FormKey flick = P(-40f, -30f, 6f, 0.06f, 0.34f, 0.14f, 0f, V(0.04f, 0f, 1f), V(0f, 0.02f, 1f)).Off(outUp, outFore);
            FormKey flickEnd = P(-34f, -24f, 2f, 0.05f, 0.34f, 0.14f, 0f, V(0.1f, -0.3f, 0.95f), V(0f, -0.2f, 0.98f)).Off(outUp, outFore);
            row[(int)FormSlot.More] = Move(flickBack, flick, flickEnd, 0.6f);
            row[(int)FormSlot.Counter] = Move(flickBack, flick, flickEnd, 0.65f);

            // Heavy: the arm circles overhead and the lash comes straight down.
            FormKey high = P(40f, 14f, -14f, -0.02f, 0.10f, 0.16f, 0.02f, V(0.3f, 0.9f, -0.3f), V(0.25f, 0.7f, -0.67f)).Off(pointUp, pointFore);
            FormKey lash = P(-20f, -20f, 18f, 0.10f, 0.40f, 0.12f, 0.02f, V(0.04f, -0.2f, 1f), V(0f, -0.3f, 0.95f)).Mid(V(0.2f, 0.9f, 0.35f), V(0f, 0.9f, 0.45f)).Off(outUp, outFore);
            FormKey lashEnd = P(-24f, -22f, 22f, 0.12f, 0.40f, 0.12f, 0.02f, V(0f, -0.6f, 0.8f), V(0f, -0.75f, 0.66f)).Off(outUp, outFore);
            row[(int)FormSlot.Heavy] = Move(high, lash, lashEnd, 0.45f);
            row[(int)FormSlot.Charge] = Hold(P(46f, 16f, -16f, 0.03f, 0.10f, 0.18f, 0.03f, V(0.4f, 0.88f, -0.25f), V(0.6f, 0.6f, -0.53f)).Off(pointUp, pointFore));
            row[(int)FormSlot.Plunge] = Move(high, lash, lashEnd, 0.6f);
            row[(int)FormSlot.Air] = Move(high, lash, lashEnd, 0.6f);

            // Launch: an underarm lift, the line pulled up to the sky.
            row[(int)FormSlot.Launch] = Move(
                P(50f, 10f, 8f, 0.08f, 0.12f, 0.16f, 0f, V(0.4f, -0.8f, -0.45f), V(0.3f, -0.85f, -0.43f)).Off(pointUp, pointFore),
                P(-20f, -14f, -8f, 0.0f, 0.26f, 0.12f, 0f, V(0.05f, 0.2f, 0.98f), V(0f, 0.3f, 0.95f)).Mid(V(0.2f, -0.8f, 0.55f), V(0.1f, -0.5f, 0.87f)).Off(outUp, outFore),
                P(-10f, -6f, -14f, 0.0f, 0.26f, 0.12f, 0f, V(0.2f, 0.9f, 0.4f), V(0.1f, 0.95f, -0.3f)).Off(outUp, outFore), 0.55f);
            row[(int)FormSlot.Roll] = row[(int)FormSlot.Light1];
            row[(int)FormSlot.Dash] = row[(int)FormSlot.Light2];
            // Far: one long underarm throw, the body turned side on.
            row[(int)FormSlot.Far] = Move(
                P(72f, 16f, -4f, 0.06f, 0.10f, 0.20f, 0f, V(0.3f, -0.8f, -0.52f), V(0.2f, -0.6f, -0.77f)).Off(pointUp, pointFore),
                P(-62f, -18f, 4f, 0.08f, 0.40f, 0.14f, 0f, V(0f, -0.15f, 1f), V(0f, 0.1f, 1f)).Mid(V(0.2f, -0.9f, 0.4f), V(0.1f, -0.6f, 0.8f)).Off(V(-0.3f, -0.4f, -0.87f), V(-0.4f, -0.3f, -0.87f)),
                P(-66f, -20f, 2f, 0.08f, 0.40f, 0.14f, 0f, V(0.05f, 0.1f, 1f), V(0f, 0.3f, 0.95f)).Off(V(-0.3f, -0.4f, -0.87f), V(-0.4f, -0.3f, -0.87f)), 0.55f);
            // Special (played mirrored on the off hand): the arm goes up and the wrist turns a circle.
            row[(int)FormSlot.Special] = Move(
                P(20f, 0f, -6f, 0.0f, 0.12f, 0.14f, 0.02f, V(0.5f, 0.6f, 0.4f), V(0.3f, 0.9f, 0.3f)).Off(V(-0.6f, -0.75f, 0.1f), V(-0.7f, -0.5f, 0.5f)),
                P(20f, 0f, -8f, 0.0f, 0.12f, 0.14f, 0.02f, V(0.25f, 0.95f, 0.1f), V(-0.25f, 0.95f, -0.1f)).Mid(V(0.3f, 0.95f, 0.1f), V(0.2f, 0.95f, 0.25f)).Off(V(-0.6f, -0.75f, 0.1f), V(-0.7f, -0.5f, 0.5f)),
                P(20f, 0f, -8f, 0.0f, 0.12f, 0.14f, 0.02f, V(0.25f, 0.95f, 0.1f), V(0.25f, 0.95f, -0.15f)).Off(V(-0.6f, -0.75f, 0.1f), V(-0.7f, -0.5f, 0.5f)), 0.55f);
        }
    }
}
