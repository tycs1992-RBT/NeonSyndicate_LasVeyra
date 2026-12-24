using UnityEngine;
using static NeonSyndicate.FormMake;

namespace NeonSyndicate
{
    /// <summary>Ember claws: an animal. Low, round back, both hands open in front at knee height, short rakes and a leap.</summary>
    public static partial class FormPoseBook
    {
        static partial void EmberClaws(FormMove[] row, ref FormStyle s)
        {
            s.Wide = 0.04f; s.Crouch = 0.12f; s.Lean = 14f; s.HipTurn = 0f; s.StepScale = 0.8f;
            Vector3 pawUp = V(-0.3f, -0.55f, 0.75f), pawFore = V(-0.1f, -0.45f, 0.9f);     // the other hand, low in front
            Vector3 tuckUp = V(-0.55f, -0.7f, -0.2f), tuckFore = V(-0.45f, -0.2f, 0.85f);  // the other hand, pulled to the ribs
            // Rest: square on, deep crouch, both hands low in front.
            FormKey rest = P(4f, 0f, 34f, 0.30f, 0.12f, 0.10f, 0.09f, V(0.32f, -0.55f, 0.75f), V(0.08f, -0.45f, 0.9f)).Off(pawUp, pawFore);
            row[(int)FormSlot.Rest] = Hold(rest);

            // 1 right rake across.
            row[(int)FormSlot.Light1] = Move(
                P(24f, 22f, 30f, 0.28f, 0.10f, 0.10f, 0.09f, V(0.9f, -0.1f, 0.3f), V(0.75f, 0.15f, 0.65f)).Off(pawUp, pawFore),
                P(-30f, -34f, 34f, 0.30f, 0.32f, 0.10f, 0.09f, V(-0.25f, -0.3f, 0.9f), V(-0.7f, -0.25f, 0.65f)).Mid(V(0.45f, -0.15f, 0.9f), V(0.1f, -0.15f, 1f)).Off(tuckUp, tuckFore),
                P(-40f, -42f, 36f, 0.32f, 0.32f, 0.10f, 0.09f, V(-0.5f, -0.5f, 0.7f), V(-0.9f, -0.35f, 0.25f)).Off(tuckUp, tuckFore), 0.7f);
            // 2 the rake comes back from his left, the other hand paws forward with it.
            row[(int)FormSlot.Light2] = Move(
                P(-42f, -40f, 36f, 0.32f, 0.30f, 0.10f, 0.09f, V(-0.5f, -0.45f, 0.75f), V(-0.9f, -0.2f, 0.35f)).Off(tuckUp, tuckFore),
                P(20f, 26f, 30f, 0.28f, 0.34f, 0.10f, 0.09f, V(0.5f, -0.25f, 0.85f), V(0.55f, -0.2f, 0.8f)).Mid(V(0f, -0.3f, 1f), V(0f, -0.2f, 1f)).Off(V(-0.2f, -0.35f, 0.9f), V(-0.2f, -0.3f, 0.95f)),
                P(30f, 34f, 28f, 0.28f, 0.34f, 0.10f, 0.09f, V(0.85f, -0.3f, 0.45f), V(0.95f, -0.1f, 0.3f)).Off(V(-0.2f, -0.45f, 0.85f), V(-0.2f, -0.35f, 0.9f)), 0.7f);
            // 3 both hands cross and tear outward.
            FormKey cross = P(0f, 0f, 40f, 0.34f, 0.16f, 0.10f, 0.09f, V(0.1f, -0.5f, 0.85f), V(-0.6f, -0.3f, 0.75f)).Off(V(-0.1f, -0.45f, 0.9f), V(0.6f, -0.1f, 0.8f));
            FormKey tear = P(0f, 0f, 26f, 0.24f, 0.36f, 0.10f, 0.10f, V(0.55f, -0.2f, 0.8f), V(0.7f, -0.1f, 0.7f)).Mid(V(0.1f, -0.3f, 1f), V(0.05f, -0.2f, 1f)).Off(V(-0.6f, -0.2f, 0.8f), V(-0.75f, -0.1f, 0.65f));
            FormKey torn = P(0f, 0f, 22f, 0.22f, 0.36f, 0.10f, 0.10f, V(0.9f, -0.2f, 0.4f), V(0.95f, 0f, 0.2f)).Off(V(-0.9f, -0.2f, 0.4f), V(-0.95f, 0f, 0.2f));
            row[(int)FormSlot.Light3] = Move(cross, tear, torn, 0.7f);
            // 4 the right hand reaches high and pulls down.
            row[(int)FormSlot.Light4] = Move(
                P(10f, 14f, 12f, 0.16f, 0.18f, 0.10f, 0.08f, V(0.25f, 0.6f, 0.75f), V(0.05f, 0.8f, 0.6f)).Off(pawUp, pawFore),
                P(-16f, -18f, 42f, 0.36f, 0.36f, 0.10f, 0.09f, V(0f, -0.5f, 0.85f), V(-0.05f, -0.7f, 0.7f)).Mid(V(0.1f, 0.2f, 1f), V(0f, 0.1f, 1f)).Off(tuckUp, tuckFore),
                P(-18f, -20f, 46f, 0.38f, 0.36f, 0.10f, 0.09f, V(0f, -0.75f, 0.6f), V(-0.1f, -0.9f, 0.4f)).Off(tuckUp, tuckFore), 0.65f);
            row[(int)FormSlot.More] = Move(cross, tear, torn, 0.7f);
            row[(int)FormSlot.Counter] = Move(cross, tear, torn, 0.75f);

            // Heavy: both hands back at the hips, then the whole body is thrown forward behind them.
            FormKey coil = P(0f, 0f, 40f, 0.36f, 0.08f, 0.14f, 0.08f, V(0.35f, -0.35f, -0.9f), V(0.3f, -0.5f, -0.8f)).Off(V(-0.35f, -0.35f, -0.9f), V(-0.3f, -0.5f, -0.8f));
            FormKey stab = P(-8f, -6f, 44f, 0.20f, 0.62f, 0.34f, 0.05f, V(0.05f, -0.02f, 1f), V(-0.05f, -0.06f, 1f)).Off(V(-0.05f, -0.02f, 1f), V(0.05f, -0.06f, 1f));
            FormKey stabEnd = P(-8f, -6f, 38f, 0.24f, 0.58f, 0.30f, 0.05f, V(0.15f, -0.3f, 0.95f), V(0f, -0.3f, 0.95f)).Off(V(-0.15f, -0.3f, 0.95f), V(0f, -0.3f, 0.95f));
            row[(int)FormSlot.Heavy] = Move(coil, stab, stabEnd, 0.5f);
            row[(int)FormSlot.Charge] = Hold(P(0f, 0f, 46f, 0.44f, 0.06f, 0.16f, 0.10f, V(0.4f, -0.3f, -0.9f), V(0.35f, -0.3f, -0.9f)).Off(V(-0.4f, -0.3f, -0.9f), V(-0.35f, -0.3f, -0.9f)));

            // Launch: from the floor the right claw rips straight up.
            FormKey rip = P(-10f, 14f, -8f, 0.0f, 0.3f, 0.08f, 0.06f, V(0.1f, 0.5f, 0.87f), V(0f, 0.7f, 0.7f)).Mid(V(0.1f, -0.3f, 1f), V(0f, 0f, 1f)).Off(tuckUp, tuckFore);
            row[(int)FormSlot.Launch] = Move(
                P(16f, 10f, 46f, 0.40f, 0.14f, 0.10f, 0.09f, V(0.3f, -0.85f, 0.4f), V(0.1f, -0.9f, 0.4f)).Off(pawUp, pawFore), rip,
                P(-6f, 18f, -12f, -0.02f, 0.3f, 0.08f, 0.06f, V(0.2f, 0.9f, 0.4f), V(0.1f, 0.95f, 0.1f)).Off(tuckUp, tuckFore), 0.7f);
            row[(int)FormSlot.Roll] = row[(int)FormSlot.Launch];
            // Dash and far: the pounce, body flat, both arms forward.
            FormKey flat = P(-6f, 0f, 62f, 0.26f, 0.7f, 0.4f, 0.04f, V(0.08f, 0.1f, 1f), V(-0.04f, 0f, 1f)).Off(V(-0.08f, 0.1f, 1f), V(0.04f, 0f, 1f));
            row[(int)FormSlot.Dash] = Move(coil, flat, stabEnd, 0.7f);
            row[(int)FormSlot.Far] = Move(coil, flat, stabEnd, 0.55f);
            row[(int)FormSlot.Air] = row[(int)FormSlot.Light4];
            row[(int)FormSlot.Plunge] = Move(
                P(0f, 0f, 10f, 0.05f, 0.05f, 0.05f, 0.06f, V(0.3f, 0.85f, 0.3f), V(0.1f, 0.9f, 0.3f)).Off(V(-0.3f, 0.85f, 0.3f), V(-0.1f, 0.9f, 0.3f)),
                P(0f, 0f, 48f, 0.42f, 0.2f, 0.2f, 0.10f, V(0.2f, -0.7f, 0.65f), V(0.05f, -0.95f, 0.3f)).Off(V(-0.2f, -0.7f, 0.65f), V(-0.05f, -0.95f, 0.3f)),
                P(0f, 0f, 50f, 0.44f, 0.2f, 0.2f, 0.10f, V(0.2f, -0.75f, 0.6f), V(0.05f, -1f, 0.2f)).Off(V(-0.2f, -0.75f, 0.6f), V(-0.05f, -1f, 0.2f)), 0.7f);
            // Special (played mirrored on the off hand): a low whirl, both arms flung wide.
            row[(int)FormSlot.Special] = Move(
                P(50f, 30f, 38f, 0.34f, 0.1f, 0.1f, 0.10f, V(0.2f, -0.5f, 0.8f), V(-0.6f, -0.3f, 0.7f)).Off(V(-0.2f, -0.5f, 0.8f), V(0.6f, -0.2f, 0.75f)),
                P(-70f, -30f, 30f, 0.36f, 0.1f, 0.1f, 0.12f, V(0.95f, -0.3f, 0.1f), V(1f, -0.25f, 0f)).Off(V(-0.95f, -0.3f, 0.1f), V(-1f, -0.25f, 0f)),
                P(-100f, -36f, 30f, 0.36f, 0.1f, 0.1f, 0.12f, V(0.9f, -0.4f, -0.2f), V(0.95f, -0.3f, -0.2f)).Off(V(-0.9f, -0.4f, 0.2f), V(-0.95f, -0.3f, 0.2f)), 0.6f);
        }
    }
}
