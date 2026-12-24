using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>Ember blade: a fencer. Side on, the blade arm long, the other hand behind the hip, every cut ends with a straight arm.</summary>
    public static partial class FormPoseBook
    {
        static partial void Ember(FormMove[] row, ref FormStyle s)
        {
            s.Wide = 0f; s.Crouch = 0.03f; s.Lean = 2f; s.HipTurn = -25f; s.StepScale = 1.1f;
            Vector3 behindUp = FormMake.V(-0.35f, -0.8f, -0.45f), behindFore = FormMake.V(-0.6f, -0.45f, -0.65f);
            // Rest: weapon side leads, the point at the enemy's eyes, weight on the back foot.
            FormKey rest = FormMake.P(-58f, 6f, -5f, 0.07f, -0.24f, -0.30f, 0f, FormMake.V(0.2f, -0.6f, 0.78f), FormMake.V(-0.04f, 0.27f, 1f)).Off(behindUp, behindFore);
            row[(int)FormSlot.Rest] = FormMake.Hold(rest);

            // 1 forehand down with a step: blade back over the shoulder, hips open, then the hips close and the arm ends straight.
            row[(int)FormSlot.Light1] = FormMake.Move(
                FormMake.P(-18f, 30f, -8f, 0.04f, -0.26f, -0.22f, 0f, FormMake.V(0.75f, 0.35f, -0.55f), FormMake.V(0.25f, 0.9f, -0.35f)).Off(FormMake.V(-0.2f, -0.5f, 0.8f), FormMake.V(-0.1f, 0.2f, 1f)),
                FormMake.P(-62f, -24f, 15f, 0.10f, -0.22f, -0.58f, 0f, FormMake.V(-0.12f, -0.22f, 1f), FormMake.V(-0.22f, -0.32f, 1f)).Mid(FormMake.V(0.3f, 0.35f, 0.9f), FormMake.V(0.1f, 0.75f, 0.65f)).Off(behindUp, behindFore),
                FormMake.P(-76f, -38f, 21f, 0.12f, -0.22f, -0.58f, 0f, FormMake.V(-0.45f, -0.6f, 0.65f), FormMake.V(-0.75f, -0.6f, 0.3f)).Off(behindUp, behindFore), 0.6f);

            // 2 backhand rising, no step: from low on his left up across to high on his right.
            row[(int)FormSlot.Light2] = FormMake.Move(
                FormMake.P(-80f, -44f, 18f, 0.10f, -0.24f, -0.34f, 0f, FormMake.V(-0.6f, -0.5f, 0.6f), FormMake.V(-0.85f, -0.5f, 0.1f)).Off(behindUp, behindFore),
                FormMake.P(-38f, 22f, -2f, 0.04f, -0.24f, -0.34f, 0f, FormMake.V(0.4f, 0.12f, 0.9f), FormMake.V(0.3f, 0.42f, 0.88f)).Mid(FormMake.V(-0.1f, -0.3f, 1f), FormMake.V(-0.1f, -0.1f, 1f)).Off(FormMake.V(-0.5f, -0.6f, -0.6f), FormMake.V(-0.8f, -0.2f, -0.6f)),
                FormMake.P(-26f, 36f, -6f, 0.03f, -0.24f, -0.34f, 0f, FormMake.V(0.8f, 0.4f, 0.4f), FormMake.V(0.6f, 0.75f, 0.2f)).Off(FormMake.V(-0.5f, -0.6f, -0.6f), FormMake.V(-0.8f, -0.2f, -0.6f)), 0.6f);

            // 3 two hands overhead, the hips drop 0.14 under the chop.
            row[(int)FormSlot.Light3] = FormMake.Move(
                FormMake.P(-14f, 0f, -12f, 0.02f, -0.2f, -0.24f, 0.03f, FormMake.V(0.2f, 0.95f, -0.15f), FormMake.V(0f, 0.7f, -0.7f)).Off(FormMake.V(-0.15f, 0.95f, 0.1f), FormMake.V(0.45f, 0.75f, -0.35f)),
                FormMake.P(-22f, -6f, 28f, 0.16f, -0.18f, -0.52f, 0.05f, FormMake.V(-0.1f, -0.3f, 1f), FormMake.V(-0.1f, -0.5f, 1f)).Mid(FormMake.V(0.05f, 0.6f, 0.8f), FormMake.V(0f, 0.55f, 0.85f)).Off(FormMake.V(0.2f, -0.35f, 1f), FormMake.V(0.3f, -0.45f, 1f)),
                FormMake.P(-24f, -8f, 36f, 0.19f, -0.18f, -0.52f, 0.05f, FormMake.V(-0.1f, -0.55f, 0.85f), FormMake.V(-0.1f, -0.95f, 0.5f)).Off(FormMake.V(0.2f, -0.6f, 0.8f), FormMake.V(0.3f, -0.85f, 0.5f)), 0.55f);

            // More: a thrust out of a coil, the left hand points first.
            FormKey coil = FormMake.P(6f, 30f, 4f, 0.10f, -0.14f, -0.12f, 0.02f, FormMake.V(0.45f, -0.5f, -0.75f), FormMake.V(0f, 0.08f, 1f)).Off(FormMake.V(-0.2f, -0.15f, 1f), FormMake.V(-0.1f, 0.1f, 1f));
            FormKey lunge = FormMake.P(-72f, -16f, 22f, 0.22f, -0.38f, -0.78f, 0f, FormMake.V(0f, -0.04f, 1f), FormMake.V(0f, 0f, 1f)).Off(FormMake.V(-0.25f, -0.35f, -0.9f), FormMake.V(-0.3f, -0.25f, -0.9f));
            FormKey lungeEnd = FormMake.P(-70f, -12f, 18f, 0.20f, -0.36f, -0.74f, 0f, FormMake.V(0.05f, -0.2f, 1f), FormMake.V(0f, 0.05f, 1f)).Off(FormMake.V(-0.25f, -0.5f, -0.8f), FormMake.V(-0.4f, -0.4f, -0.8f));
            row[(int)FormSlot.More] = FormMake.Move(coil, lunge, lungeEnd, 0.6f);
            row[(int)FormSlot.Counter] = FormMake.Move(coil, lunge, lungeEnd, 0.7f);

            // Heavy: the blade goes behind the back, then a chop to the floor.
            FormKey behind = FormMake.P(-8f, 26f, -14f, 0.05f, -0.22f, -0.2f, 0.04f, FormMake.V(0.35f, 0.9f, -0.35f), FormMake.V(-0.25f, -0.55f, -0.8f)).Off(FormMake.V(-0.25f, -0.2f, 0.95f), FormMake.V(-0.1f, 0.35f, 0.95f));
            FormKey floor = FormMake.P(-40f, -18f, 40f, 0.26f, -0.2f, -0.62f, 0.05f, FormMake.V(-0.05f, -0.5f, 0.9f), FormMake.V(-0.05f, -0.8f, 0.75f)).Mid(FormMake.V(0.1f, 0.8f, 0.6f), FormMake.V(0f, 0.9f, 0.4f)).Off(FormMake.V(-0.5f, -0.5f, -0.6f), FormMake.V(-0.8f, -0.1f, -0.6f));
            FormKey floorEnd = FormMake.P(-44f, -20f, 46f, 0.30f, -0.2f, -0.62f, 0.05f, FormMake.V(-0.1f, -0.7f, 0.7f), FormMake.V(-0.1f, -1f, 0.45f)).Off(FormMake.V(-0.5f, -0.5f, -0.6f), FormMake.V(-0.8f, -0.1f, -0.6f));
            row[(int)FormSlot.Heavy] = FormMake.Move(behind, floor, floorEnd, 0.45f);
            // Charged: blade held high and back, the back knee bent deep.
            row[(int)FormSlot.Charge] = FormMake.Hold(FormMake.P(-4f, 34f, -18f, 0.16f, -0.3f, -0.16f, 0.05f, FormMake.V(0.45f, 0.85f, -0.4f), FormMake.V(0.1f, 0.75f, -0.7f)).Off(FormMake.V(-0.25f, -0.2f, 0.95f), FormMake.V(-0.1f, 0.35f, 0.95f)));

            // Launch: from the floor straight up, he rises onto his toes.
            row[(int)FormSlot.Launch] = FormMake.Move(
                FormMake.P(-50f, -30f, 30f, 0.26f, -0.2f, -0.4f, 0.03f, FormMake.V(-0.2f, -0.85f, 0.4f), FormMake.V(-0.3f, -0.85f, 0.45f)).Off(behindUp, behindFore),
                FormMake.P(-44f, 10f, -12f, -0.03f, -0.2f, -0.46f, 0.03f, FormMake.V(0.1f, 0.45f, 0.9f), FormMake.V(0.05f, 0.62f, 0.78f)).Mid(FormMake.V(0f, -0.1f, 1f), FormMake.V(0f, 0.1f, 1f)).Off(FormMake.V(-0.5f, -0.6f, -0.5f), FormMake.V(-0.8f, -0.4f, -0.4f)),
                FormMake.P(-40f, 16f, -16f, -0.03f, -0.2f, -0.46f, 0.03f, FormMake.V(0.3f, 0.9f, 0.3f), FormMake.V(0.2f, 0.9f, -0.35f)).Off(FormMake.V(-0.5f, -0.6f, -0.5f), FormMake.V(-0.8f, -0.4f, -0.4f)), 0.6f);

            // Dash: the cut of the first light, lower and longer.
            row[(int)FormSlot.Dash] = FormMake.Move(
                FormMake.P(-20f, 34f, 10f, 0.14f, -0.3f, -0.3f, 0f, FormMake.V(0.8f, 0.1f, -0.55f), FormMake.V(0.6f, 0.6f, -0.5f)).Off(FormMake.V(-0.2f, -0.5f, 0.8f), FormMake.V(-0.1f, 0.2f, 1f)),
                FormMake.P(-70f, -30f, 24f, 0.2f, -0.3f, -0.8f, 0f, FormMake.V(-0.2f, -0.1f, 1f), FormMake.V(-0.4f, -0.1f, 0.95f)).Mid(FormMake.V(0.6f, 0f, 0.8f), FormMake.V(0.7f, 0.1f, 0.7f)).Off(behindUp, behindFore),
                FormMake.P(-84f, -40f, 24f, 0.2f, -0.3f, -0.8f, 0f, FormMake.V(-0.7f, -0.3f, 0.6f), FormMake.V(-0.95f, -0.2f, 0f)).Off(behindUp, behindFore), 0.65f);

            // Air: the same cut with the knees up is left to the legs of the jump; the arm does the work.
            row[(int)FormSlot.Air] = row[(int)FormSlot.Light1];
            // Plunge: both hands drive the point down.
            row[(int)FormSlot.Plunge] = FormMake.Move(
                FormMake.P(-14f, 0f, -10f, 0.0f, -0.1f, -0.1f, 0.03f, FormMake.V(0.2f, 0.95f, 0f), FormMake.V(0f, 0.9f, -0.4f)).Off(FormMake.V(-0.15f, 0.95f, 0.1f), FormMake.V(0.45f, 0.8f, -0.2f)),
                FormMake.P(-20f, 0f, 38f, 0.34f, -0.1f, -0.4f, 0.08f, FormMake.V(-0.1f, -0.75f, 0.65f), FormMake.V(-0.1f, -1f, 0.3f)).Off(FormMake.V(0.2f, -0.8f, 0.6f), FormMake.V(0.3f, -1f, 0.3f)),
                FormMake.P(-20f, 0f, 40f, 0.38f, -0.1f, -0.4f, 0.08f, FormMake.V(-0.1f, -0.8f, 0.6f), FormMake.V(-0.1f, -1f, 0.2f)).Off(FormMake.V(0.2f, -0.8f, 0.6f), FormMake.V(0.3f, -1f, 0.2f)), 0.6f);

            // Far: the long lunge, arm and back leg in one line.
            row[(int)FormSlot.Far] = FormMake.Move(coil,
                FormMake.P(-76f, -14f, 26f, 0.26f, -0.44f, -0.86f, 0f, FormMake.V(0f, 0.02f, 1f), FormMake.V(0f, 0.06f, 1f)).Off(FormMake.V(-0.2f, -0.4f, -0.9f), FormMake.V(-0.25f, -0.35f, -0.9f)),
                lungeEnd, 0.6f);
            // Special (played mirrored on the off hand): the fist is raised and punched down into the ground.
            row[(int)FormSlot.Special] = FormMake.Move(
                FormMake.P(14f, 20f, -10f, 0.02f, 0.05f, 0.1f, 0.04f, FormMake.V(0.35f, 0.9f, 0.1f), FormMake.V(0.1f, 0.95f, 0.25f)).Off(FormMake.V(-0.6f, -0.6f, 0.4f), FormMake.V(-0.7f, -0.2f, 0.7f)),
                FormMake.P(-24f, -20f, 40f, 0.40f, 0.2f, 0.25f, 0.08f, FormMake.V(0.05f, -0.9f, 0.45f), FormMake.V(0f, -1f, 0.15f)).Off(FormMake.V(-0.7f, -0.3f, -0.55f), FormMake.V(-0.85f, 0.2f, -0.45f)),
                FormMake.P(-24f, -20f, 42f, 0.42f, 0.2f, 0.25f, 0.08f, FormMake.V(0.05f, -0.9f, 0.4f), FormMake.V(0f, -1f, 0.1f)).Off(FormMake.V(-0.7f, -0.3f, -0.55f), FormMake.V(-0.85f, 0.2f, -0.45f)), 0.55f);
            // Finish (the ring of fire) keeps the shared spin, bent by the style. Roll: the rising cut.
            row[(int)FormSlot.Roll] = row[(int)FormSlot.Launch];
        }
    }
}
