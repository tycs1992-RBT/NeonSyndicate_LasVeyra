using UnityEngine;
using static NeonSyndicate.FormMake;

namespace NeonSyndicate
{
    /// <summary>Storm cannon: a boxer with a braced gun for a forearm. Straight lines, no hip swing, the shoulder kicks back after each shot.</summary>
    public static partial class FormPoseBook
    {
        static partial void Storm(FormMove[] row, ref FormStyle s)
        {
            s.Wide = 0f; s.Crouch = 0.04f; s.Lean = 4f; s.HipTurn = 10f; s.StepScale = 0.8f;
            Vector3 underUp = V(-0.1f, -0.8f, 0.55f), underFore = V(0.5f, 0.12f, 0.85f);   // the left palm under the barrel
            Vector3 chinUp = V(-0.3f, -0.85f, 0.4f), chinFore = V(0.15f, 0.9f, 0.4f);      // the left fist at the chin
            // Rest: left foot ahead, the cannon level at the chest, the left palm under it.
            FormKey rest = P(32f, -6f, 7f, 0.07f, 0.14f, 0.14f, 0.02f, V(0.3f, -0.8f, -0.5f), V(-0.2f, 0.04f, 1f)).Off(underUp, underFore);
            row[(int)FormSlot.Rest] = Hold(rest);

            FormKey load = P(36f, 0f, 6f, 0.08f, 0.12f, 0.14f, 0.02f, V(0.3f, -0.7f, -0.65f), V(-0.15f, 0.04f, 1f)).Off(chinUp, chinFore);
            FormKey kick = P(10f, -16f, 4f, 0.07f, 0.28f, 0.10f, 0.02f, V(0.1f, -0.55f, 0.8f), V(-0.05f, 0.16f, 1f)).Off(chinUp, chinFore);
            // 1 jab: the muzzle goes out on a straight line at chest height and the shoulder kicks back.
            row[(int)FormSlot.Light1] = Move(load,
                P(2f, -38f, 8f, 0.07f, 0.32f, 0.06f, 0.02f, V(-0.05f, -0.1f, 1f), V(-0.05f, -0.02f, 1f)).Off(chinUp, chinFore), kick, 0.75f);
            // 2 cross: the same line with the whole right side behind it.
            row[(int)FormSlot.Light2] = Move(
                P(42f, 6f, 6f, 0.09f, 0.14f, 0.16f, 0.02f, V(0.35f, -0.6f, -0.7f), V(-0.1f, 0.04f, 1f)).Off(chinUp, chinFore),
                P(-34f, -34f, 12f, 0.10f, 0.36f, 0.10f, 0.02f, V(-0.03f, -0.06f, 1f), V(-0.03f, 0f, 1f)).Off(chinUp, chinFore),
                P(-12f, -18f, 6f, 0.08f, 0.32f, 0.10f, 0.02f, V(0.1f, -0.5f, 0.85f), V(-0.05f, 0.2f, 1f)).Off(chinUp, chinFore), 0.75f);
            // 3 hook: the elbow comes up level and the barrel is swung in from the side, short.
            row[(int)FormSlot.Light3] = Move(
                P(34f, 22f, 6f, 0.09f, 0.14f, 0.14f, 0.02f, V(0.9f, 0f, -0.1f), V(0.5f, 0f, 0.85f)).Off(chinUp, chinFore),
                P(-30f, -30f, 8f, 0.09f, 0.34f, 0.08f, 0.02f, V(0.3f, -0.05f, 0.95f), V(-0.42f, 0f, 0.9f)).Mid(V(0.75f, 0f, 0.65f), V(0.15f, 0f, 1f)).Off(chinUp, chinFore),
                P(-38f, -36f, 8f, 0.09f, 0.34f, 0.08f, 0.02f, V(0.1f, -0.1f, 0.95f), V(-0.8f, 0f, 0.6f)).Off(chinUp, chinFore), 0.7f);
            // 4 muzzle push: both hands shove the barrel into him with a step.
            FormKey belly = P(14f, 0f, 14f, 0.14f, 0.10f, 0.14f, 0.07f, V(0.25f, -0.92f, -0.25f), V(0f, -0.06f, 1f)).Grip(0.07f);
            row[(int)FormSlot.Light4] = Move(belly,
                P(-10f, -14f, 16f, 0.12f, 0.50f, 0.08f, 0.04f, V(0f, -0.4f, 0.92f), V(0f, -0.08f, 1f)).Grip(0.07f),
                P(-4f, -8f, 8f, 0.10f, 0.44f, 0.10f, 0.04f, V(0.1f, -0.65f, 0.75f), V(0f, 0.2f, 1f)).Grip(0.07f), 0.65f);
            row[(int)FormSlot.More] = Move(load,
                P(-10f, -40f, 10f, 0.09f, 0.36f, 0.06f, 0.02f, V(-0.05f, -0.2f, 1f), V(-0.05f, -0.06f, 1f)).Off(V(-0.1f, -0.2f, 1f), V(0.1f, 0f, 1f)), kick, 0.75f);

            // Heavy: the left hand grips the right wrist, muzzle at belly height, and the shot slides him back 0.3 m.
            FormKey shot = P(-6f, -10f, 14f, 0.16f, 0.30f, 0.12f, 0.08f, V(0f, -0.55f, 0.85f), V(0f, -0.04f, 1f)).Grip(0.07f);
            FormKey slide = P(4f, -4f, -6f, 0.12f, -0.04f, 0.36f, 0.08f, V(0.1f, -0.75f, 0.6f), V(0f, 0.32f, 0.95f)).Grip(0.07f);
            row[(int)FormSlot.Heavy] = Move(belly, shot, slide, 0.5f);
            row[(int)FormSlot.Charge] = Hold(P(16f, 0f, 18f, 0.20f, 0.12f, 0.18f, 0.09f, V(0.25f, -0.95f, -0.15f), V(0f, -0.04f, 1f)).Grip(0.07f));
            row[(int)FormSlot.Finish] = Move(belly, shot, slide, 0.55f);

            // Launch: the muzzle rises from the knee to over his head.
            row[(int)FormSlot.Launch] = Move(
                P(24f, 12f, 22f, 0.22f, 0.12f, 0.12f, 0.03f, V(0.3f, -0.9f, 0.1f), V(0f, -0.5f, 0.87f)).Off(chinUp, chinFore),
                P(-18f, -24f, -4f, 0.0f, 0.44f, 0.06f, 0.03f, V(0f, 0.2f, 0.98f), V(0f, 0.5f, 0.87f)).Mid(V(0.05f, -0.5f, 0.87f), V(0f, 0f, 1f)).Off(chinUp, chinFore),
                P(-14f, -14f, -10f, 0.0f, 0.34f, 0.06f, 0.03f, V(0.1f, 0.6f, 0.8f), V(0f, 0.95f, 0.3f)).Off(chinUp, chinFore), 0.65f);
            row[(int)FormSlot.Roll] = row[(int)FormSlot.Launch];
            row[(int)FormSlot.Dash] = row[(int)FormSlot.Light2];
            row[(int)FormSlot.Air] = row[(int)FormSlot.Light2];
            row[(int)FormSlot.Counter] = row[(int)FormSlot.More];
            // Plunge: the muzzle is driven straight down with both hands.
            row[(int)FormSlot.Plunge] = Move(
                P(0f, 0f, -6f, 0f, 0.06f, 0.06f, 0.04f, V(0.25f, 0.9f, 0.2f), V(0f, 0.2f, 0.98f)).Grip(0.07f),
                P(0f, 0f, 34f, 0.38f, 0.2f, 0.2f, 0.10f, V(0.1f, -0.6f, 0.75f), V(0f, -0.98f, 0.2f)).Grip(0.07f),
                P(0f, 0f, 36f, 0.40f, 0.2f, 0.2f, 0.10f, V(0.1f, -0.6f, 0.75f), V(0f, -1f, 0.1f)).Grip(0.07f), 0.6f);
            // Far: down on the right knee, the barrel braced with both hands.
            FormKey kneel = P(20f, -14f, 6f, 0.46f, 0.34f, 0.42f, 0.03f, V(0.15f, -0.5f, 0.85f), V(-0.04f, 0f, 1f)).Grip(0.09f);
            row[(int)FormSlot.Far] = Move(
                P(26f, -8f, 10f, 0.30f, 0.26f, 0.30f, 0.03f, V(0.3f, -0.85f, -0.3f), V(-0.1f, 0f, 1f)).Grip(0.07f), kneel,
                P(22f, -10f, 0f, 0.46f, 0.34f, 0.42f, 0.03f, V(0.2f, -0.75f, 0.6f), V(-0.04f, 0.22f, 1f)).Grip(0.09f), 0.6f);
            // Special (played mirrored on the off hand): the cannon points straight up.
            FormKey sky = P(10f, 0f, -8f, 0.02f, 0.08f, 0.10f, 0.05f, V(0.3f, 0.9f, 0.2f), V(0f, 1f, 0.06f)).Off(V(-0.55f, -0.75f, 0.2f), V(-0.6f, -0.3f, 0.7f));
            row[(int)FormSlot.Special] = Move(
                P(16f, 8f, 12f, 0.12f, 0.08f, 0.10f, 0.05f, V(0.3f, -0.9f, 0.2f), V(0f, 0.6f, 0.8f)).Off(V(-0.55f, -0.75f, 0.2f), V(-0.6f, -0.3f, 0.7f)), sky,
                P(10f, 0f, -4f, 0.06f, 0.08f, 0.10f, 0.05f, V(0.3f, 0.75f, 0.4f), V(0f, 1f, 0.02f)).Off(V(-0.55f, -0.75f, 0.2f), V(-0.6f, -0.3f, 0.7f)), 0.6f);
        }
    }
}
