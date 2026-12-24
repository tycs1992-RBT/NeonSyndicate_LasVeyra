using UnityEngine;

namespace NeonSyndicate
{
    public static partial class FormPoseBook
    {
        /// <summary>
        /// Void scythe: he stands tall with the feet together, the scythe arm folded across the body so the crescent rises behind
        /// the left shoulder. Every cut is a long low arc with a straight arm that turns his whole body, and the hips stay at one
        /// height through it so the head travels level.
        /// </summary>
        static partial void VoidScythe(FormMove[] row, ref FormStyle s)
        {
            s.Wide = -0.02f; s.Crouch = 0.03f; s.Lean = 2f; s.HipTurn = 14f; s.StepScale = 0.9f;
            // The left arm is the counterweight of the crescent: it always goes where the scythe is not.
            KB.Aim leftFront = KB.A(-0.3f, 0.1f, 0.9f, 0.8f, -0.7f, -0.7f, -0.2f);
            KB.Aim leftBack = KB.A(-0.5f, -0.3f, -0.8f, 0.9f, -0.8f, -0.2f, -0.6f);
            KB.Aim leftDown = KB.A(-0.15f, -1f, -0.1f, 0.97f, -0.5f, -0.2f, -1f);

            row[(int)FormSlot.Rest] = KB.Hold(
                KB.K(0f, 0f, -3f, 0f, 0f, 0f, -0.05f, KB.A(-0.3f, -0.05f, 0.2f, 0.66f, 0.3f, -1f, 0.6f), leftDown));

            // 1: the reap. From far behind on the right, knee high across the front, to far behind on the left: 190 degrees of chest.
            row[(int)FormSlot.Light1] = KB.M(
                KB.K(65f, 25f, 4f, 0.12f, 0f, 0.05f, 0.02f, KB.A(0.75f, -0.4f, -0.6f, 1.05f, 0.3f, -0.3f, -1f), leftFront),
                KB.K(-45f, -30f, 8f, 0.12f, 0.60f, 0.05f, 0.02f, KB.A(-0.15f, -0.5f, 1f, 1.1f, 0.8f, -0.4f, -0.3f), leftBack),
                KB.K(-65f, -30f, 6f, 0.12f, 0.60f, 0.05f, 0.02f, KB.A(-1f, -0.45f, 0.25f, 1.05f, 0.4f, -0.4f, 0.8f), leftBack),
                0.55f, KB.A(0.9f, -0.5f, 0.5f, 1.1f, 0.5f, -0.4f, -0.8f));

            // 2: the same back, as a backhand. The hips unwind first and the long arm is dragged after them.
            row[(int)FormSlot.Light2] = KB.M(
                KB.K(-65f, -30f, 4f, 0.12f, 0.55f, 0.05f, 0.02f, KB.A(-1f, -0.45f, 0.2f, 1.05f, 0.4f, -0.4f, 0.8f), leftBack),
                KB.K(5f, 5f, 8f, 0.12f, 0.60f, 0.05f, 0.02f, KB.A(0.2f, -0.5f, 1f, 1.1f, 0.8f, -0.4f, -0.3f), KB.A(-0.6f, 0f, 0.3f, 0.7f, -0.8f, -0.6f, -0.2f)),
                KB.K(65f, 25f, 6f, 0.12f, 0.60f, 0.05f, 0.02f, KB.A(1f, -0.45f, -0.1f, 1.05f, 0.4f, -0.4f, -0.8f), leftFront),
                0.55f, KB.A(-0.6f, -0.5f, 0.85f, 1.1f, 0.5f, -0.4f, 0.6f));

            // 3: the crescent, a full turning cut at hip height. The hips do not rise or sink by a finger.
            row[(int)FormSlot.Light3] = KB.M(
                KB.K(70f, 30f, 2f, 0.10f, 0f, 0f, 0.02f, KB.A(0.6f, -0.25f, -0.8f, 1.05f, 0.3f, -0.3f, -1f), leftFront),
                KB.K(-50f, -35f, 4f, 0.10f, 0.35f, 0f, 0.02f, KB.A(-0.25f, -0.3f, 1f, 1.1f, 0.8f, -0.4f, -0.3f), leftBack),
                KB.K(-70f, -35f, 4f, 0.10f, 0.35f, 0f, 0.02f, KB.A(-1f, -0.3f, -0.1f, 1.05f, 0.4f, -0.4f, 0.8f), leftBack),
                0.55f, KB.A(0.95f, -0.3f, 0.4f, 1.1f, 0.5f, -0.4f, -0.8f));

            // The extra hit of mastery: the crescent set like a moon, over the top and down.
            row[(int)FormSlot.More] = KB.M(
                KB.K(15f, 10f, -10f, 0.04f, 0f, 0f, 0.02f, KB.A(0.2f, 1f, -0.3f, 1.05f, 1f, 0.2f, -0.2f), KB.A(-0.2f, -0.3f, 0.9f, 0.7f, -0.7f, -0.7f, -0.2f)),
                KB.K(-12f, -14f, 26f, 0.14f, 0.60f, 0.05f, 0.02f, KB.A(0f, -0.45f, 1f, 1.1f, 0.8f, -0.4f, -0.2f), leftBack),
                KB.K(-14f, -16f, 32f, 0.16f, 0.60f, 0.05f, 0.02f, KB.A(-0.1f, -0.85f, 0.6f, 1.05f, 0.8f, -0.4f, -0.2f), leftBack),
                0.55f, KB.A(0.1f, 0.7f, 0.8f, 1.1f, 1f, 0.3f, -0.2f));

            // Heavy: the scythe trails behind and low, then one great level turn with a step in.
            row[(int)FormSlot.Heavy] = KB.M(
                KB.K(75f, 30f, 6f, 0.16f, 0f, 0.10f, 0.04f, KB.A(0.5f, -0.6f, -0.8f, 1.05f, 0.3f, -0.3f, -1f), KB.A(-0.4f, 0.2f, 0.8f, 0.8f, -0.7f, -0.7f, -0.2f)),
                KB.K(-50f, -35f, 8f, 0.16f, 0.70f, 0.05f, 0.04f, KB.A(-0.2f, -0.4f, 1f, 1.1f, 0.8f, -0.4f, -0.3f), leftBack),
                KB.K(-70f, -35f, 8f, 0.16f, 0.70f, 0.05f, 0.04f, KB.A(-1f, -0.4f, -0.2f, 1.05f, 0.4f, -0.4f, 0.8f), leftBack),
                0.52f, KB.A(1f, -0.45f, 0.35f, 1.1f, 0.5f, -0.4f, -0.8f));

            // Charging: he turns his back on them, the scythe pointing away, and looks over the shoulder.
            FormKey away = KB.K(72f, 30f, 8f, 0.18f, 0f, 0.12f, 0.04f, KB.A(0.25f, -0.55f, -1f, 1.05f, 0.3f, -0.3f, -1f), KB.A(0.5f, -0.3f, 0.5f, 0.55f, -0.6f, -1f, 0.2f));
            row[(int)FormSlot.Charge] = KB.M(away, away, away, 0.55f);

            // Launcher: the moon rises. From low on the left, up through them, to high on the right.
            row[(int)FormSlot.Launch] = KB.M(
                KB.K(-40f, -25f, 14f, 0.20f, 0.10f, 0f, 0.02f, KB.A(-0.7f, -0.8f, 0.3f, 1.05f, 0.4f, -0.4f, 0.8f), leftBack),
                KB.K(20f, 15f, -8f, 0.06f, 0.45f, 0f, 0.02f, KB.A(0.2f, 0.75f, 0.8f, 1.1f, 0.8f, -0.6f, -0.2f), KB.A(-0.5f, -0.6f, -0.3f, 0.9f, -0.8f, -0.2f, -0.6f)),
                KB.K(40f, 25f, -10f, 0.04f, 0.45f, 0f, 0.02f, KB.A(0.6f, 0.9f, -0.1f, 1.05f, 0.8f, -0.2f, -0.6f), KB.A(-0.5f, -0.6f, -0.3f, 0.9f, -0.8f, -0.2f, -0.6f)),
                0.55f, KB.A(-0.1f, -0.3f, 1f, 1.1f, 0.6f, -0.6f, 0.2f));

            // Dash: the reap at a run, lower and with a long step.
            row[(int)FormSlot.Dash] = KB.M(
                KB.K(60f, 25f, 8f, 0.18f, 0.20f, 0.05f, 0.02f, KB.A(0.75f, -0.5f, -0.6f, 1.05f, 0.3f, -0.3f, -1f), leftFront),
                KB.K(-45f, -30f, 12f, 0.20f, 0.90f, 0.15f, 0.02f, KB.A(-0.15f, -0.5f, 1f, 1.1f, 0.8f, -0.4f, -0.3f), leftBack),
                KB.K(-65f, -30f, 10f, 0.20f, 0.90f, 0.15f, 0.02f, KB.A(-1f, -0.5f, 0.2f, 1.05f, 0.4f, -0.4f, 0.8f), leftBack),
                0.5f, KB.A(0.9f, -0.55f, 0.5f, 1.1f, 0.5f, -0.4f, -0.8f));

            // In the air: a backhand moon that falls from the left shoulder.
            row[(int)FormSlot.Air] = KB.M(
                KB.K(-50f, -25f, -4f, 0f, 0f, 0f, 0f, KB.A(-0.8f, 0.5f, 0.1f, 1.0f, 0.4f, -0.4f, 0.8f), leftBack),
                KB.K(5f, 5f, 20f, 0.04f, 0.20f, 0.10f, 0f, KB.A(0.2f, -0.6f, 0.9f, 1.1f, 0.8f, -0.4f, -0.3f), KB.A(-0.6f, 0.2f, -0.3f, 0.8f, -0.8f, -0.2f, -0.6f)),
                KB.K(55f, 20f, 16f, 0.04f, 0.20f, 0.10f, 0f, KB.A(1f, -0.6f, -0.1f, 1.05f, 0.4f, -0.4f, -0.8f), leftFront),
                0.5f, KB.A(-0.5f, -0.1f, 0.9f, 1.1f, 0.5f, -0.4f, 0.6f));

            // The fall out of the air: the point of the crescent goes into the ground in front of him.
            FormKey eclipse = KB.K(-10f, -10f, 36f, 0.34f, 0.45f, 0.25f, 0.08f, KB.A(0f, -0.8f, 0.7f, 1.05f, 0.8f, -0.4f, -0.2f), leftBack);
            row[(int)FormSlot.Plunge] = KB.M(
                KB.K(15f, 10f, -12f, 0f, 0f, 0f, 0.02f, KB.A(0.2f, 1f, -0.2f, 1.05f, 1f, 0.2f, -0.2f), leftFront),
                eclipse, eclipse, 0.5f, KB.A(0.1f, 0.5f, 0.9f, 1.1f, 1f, 0.3f, -0.2f));

            // Far move: a low sweep that ends on one knee.
            row[(int)FormSlot.Far] = KB.M(
                KB.K(60f, 25f, 6f, 0.16f, 0f, 0.05f, 0.04f, KB.A(0.75f, -0.5f, -0.6f, 1.05f, 0.3f, -0.3f, -1f), leftFront),
                KB.K(-40f, -30f, 14f, 0.30f, 0.60f, 0.20f, 0.04f, KB.A(-0.15f, -0.45f, 1f, 1.1f, 0.8f, -0.4f, -0.3f), leftBack),
                KB.K(-60f, -30f, 16f, 0.44f, 0.60f, 0.30f, 0.04f, KB.A(-1f, -0.3f, 0.3f, 1.05f, 0.4f, -0.4f, 0.8f), leftBack),
                0.55f, KB.A(0.9f, -0.5f, 0.5f, 1.1f, 0.5f, -0.4f, -0.8f));

            // Special: the arm goes out long, then the crescent is hauled back to the chest and he leans away with it.
            row[(int)FormSlot.Special] = KB.M(
                KB.K(-25f, -20f, 6f, 0.06f, 0.30f, 0f, 0.02f, KB.A(-0.05f, -0.05f, 1f, 1.1f, 0.8f, -0.5f, -0.2f), leftBack),
                KB.K(15f, 10f, -8f, 0.10f, 0.10f, 0.10f, 0.02f, KB.A(-0.35f, -0.15f, 0.5f, 0.6f, 0.6f, -1f, 0.3f), leftDown),
                KB.K(20f, 12f, -10f, 0.10f, 0.10f, 0.10f, 0.02f, KB.A(-0.4f, -0.1f, 0.35f, 0.6f, 0.6f, -1f, 0.3f), leftDown),
                0.5f);

            // The big end of a chain: the widest turn of all, a hand higher so it takes heads and not knees.
            row[(int)FormSlot.Finish] = KB.M(
                KB.K(75f, 32f, 4f, 0.14f, 0f, 0.10f, 0.06f, KB.A(0.5f, 0.05f, -0.9f, 1.05f, 0.3f, -0.3f, -1f), KB.A(-0.4f, 0.1f, 0.8f, 0.9f, -0.7f, -0.7f, -0.2f)),
                KB.K(-52f, -36f, 6f, 0.14f, 0.75f, 0.05f, 0.06f, KB.A(-0.2f, -0.12f, 1f, 1.1f, 0.8f, -0.4f, -0.3f), leftBack),
                KB.K(-72f, -36f, 6f, 0.14f, 0.75f, 0.05f, 0.06f, KB.A(-1f, -0.15f, -0.2f, 1.05f, 0.4f, -0.4f, 0.8f), leftBack),
                0.52f, KB.A(1f, -0.1f, 0.35f, 1.1f, 0.5f, -0.4f, -0.8f));

            // Counter after a parry: a short reap at the neck, no step back first.
            row[(int)FormSlot.Counter] = KB.M(
                KB.K(45f, 20f, 0f, 0.08f, 0.05f, 0f, 0.02f, KB.A(0.9f, 0.1f, -0.3f, 1.0f, 0.3f, -0.3f, -1f), leftFront),
                KB.K(-45f, -30f, 6f, 0.08f, 0.65f, 0.05f, 0.02f, KB.A(-0.15f, -0.1f, 1f, 1.1f, 0.8f, -0.4f, -0.3f), leftBack),
                KB.K(-62f, -30f, 6f, 0.08f, 0.65f, 0.05f, 0.02f, KB.A(-1f, -0.2f, 0.2f, 1.05f, 0.4f, -0.4f, 0.8f), leftBack),
                0.5f, KB.A(0.8f, 0f, 0.7f, 1.1f, 0.5f, -0.4f, -0.8f));

            // Out of a roll: the hook of the crescent goes for the heel and pulls up.
            row[(int)FormSlot.Roll] = KB.M(
                KB.K(-35f, -20f, 20f, 0.34f, 0.10f, 0.10f, 0.06f, KB.A(-0.6f, -0.9f, 0.3f, 1.05f, 0.4f, -0.4f, 0.8f), leftBack),
                KB.K(15f, 10f, 8f, 0.14f, 0.50f, 0.05f, 0.04f, KB.A(0.1f, -0.5f, 1f, 1.1f, 0.8f, -0.5f, -0.2f), KB.A(-0.5f, -0.6f, -0.3f, 0.9f, -0.8f, -0.2f, -0.6f)),
                KB.K(35f, 20f, 0f, 0.10f, 0.50f, 0.05f, 0.04f, KB.A(0.6f, 0.3f, 0.6f, 1.05f, 0.8f, -0.3f, -0.5f), KB.A(-0.5f, -0.6f, -0.3f, 0.9f, -0.8f, -0.2f, -0.6f)),
                0.5f, KB.A(-0.3f, -0.8f, 0.9f, 1.1f, 0.6f, -0.6f, 0.2f));
        }
    }
}
