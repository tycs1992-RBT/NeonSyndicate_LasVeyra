using UnityEngine;

namespace NeonSyndicate
{
    public static partial class FormPoseBook
    {
        /// <summary>
        /// Void fist: a heavy brawler. The big fist hangs low beside the thigh, the shoulders are hunched, the left hand stays up
        /// as a guard, the feet are wide and flat. Every blow is slow, comes over the top or around, and sinks him lower.
        /// </summary>
        static partial void Void(FormMove[] row, ref FormStyle s)
        {
            s.Wide = 0.08f; s.Crouch = 0.07f; s.Lean = 8f; s.HipTurn = 8f; s.StepScale = 0.85f;
            // The left hand as a guard in front of the chin, its forearm upright so its own crystal points away from the face.
            KB.Aim guard = KB.A(0.12f, 0.45f, 1f, 0.58f, -0.7f, -1f, -0.2f);
            KB.Aim guardLow = KB.A(-0.45f, 0.22f, 0.9f, 0.5f, -0.8f, -0.8f, -0.3f);
            KB.Aim thrownBack = KB.A(-0.3f, -0.5f, -0.6f, 0.9f, -1f, -0.3f, -0.6f);

            row[(int)FormSlot.Rest] = KB.Hold(
                KB.K(22f, -12f, 30f, 0.07f, 0.12f, 0.06f, 0.11f, KB.A(0.1f, -1f, 0.5f, 1.0f, 0.5f, -0.2f, -1f), KB.A(0.1f, 0.24f, 1f, 0.44f, -0.8f, -0.8f, -0.3f)));

            // 1: a short overhand. The fist lifts beside the ear, falls over the top, and he ends lower than he began.
            row[(int)FormSlot.Light1] = KB.M(
                KB.K(32f, 16f, 4f, 0.05f, 0.08f, 0.05f, 0.10f, KB.A(0.55f, 0.7f, -0.5f, 0.55f, 1f, 0.1f, -0.5f), KB.A(0.1f, 0.3f, 1f, 0.7f, -0.7f, -1f, -0.2f)),
                KB.K(-28f, -32f, 26f, 0.15f, 0.55f, 0.08f, 0.10f, KB.A(-0.12f, -0.14f, 1f, 1.08f, 1f, 0.3f, -0.2f), guardLow),
                KB.K(-36f, -40f, 32f, 0.18f, 0.55f, 0.08f, 0.10f, KB.A(-0.4f, -0.8f, 0.6f, 0.95f, 1f, -0.2f, -0.3f), guardLow),
                0.50f, KB.A(0.25f, 0.6f, 0.8f, 0.85f, 1f, 0.5f, -0.3f));

            // 2: the long overhand. The body dips first, then the whole back goes into it.
            row[(int)FormSlot.Light2] = KB.M(
                KB.K(42f, 22f, 12f, 0.15f, 0.05f, 0.08f, 0.10f, KB.A(0.65f, 0.45f, -0.7f, 0.62f, 1f, 0.1f, -0.6f), KB.A(0.1f, 0.2f, 1f, 0.8f, -0.7f, -1f, -0.2f)),
                KB.K(-34f, -40f, 30f, 0.19f, 0.75f, 0.12f, 0.10f, KB.A(-0.08f, -0.2f, 1f, 1.08f, 1f, 0.3f, -0.2f), guardLow),
                KB.K(-42f, -48f, 38f, 0.23f, 0.75f, 0.12f, 0.10f, KB.A(-0.45f, -0.85f, 0.45f, 0.95f, 1f, -0.2f, -0.3f), guardLow),
                0.50f, KB.A(0.2f, 0.85f, 0.6f, 0.9f, 1f, 0.5f, -0.3f));

            // 3: the wide hook. The hips turn seventy degrees, the arm comes around level with the elbow high.
            row[(int)FormSlot.Light3] = KB.M(
                KB.K(45f, 30f, 6f, 0.10f, 0.05f, 0.05f, 0.12f, KB.A(1f, 0.05f, -0.55f, 0.95f, 0.3f, -0.3f, -1f), KB.A(0.1f, 0.3f, 1f, 0.75f, -0.7f, -1f, -0.2f)),
                KB.K(-25f, -45f, 16f, 0.17f, 0.45f, 0.05f, 0.12f, KB.A(-0.45f, -0.05f, 1f, 1.0f, 1f, 0.5f, 0f), KB.A(-0.3f, 0.3f, 0.6f, 0.4f, -1f, -0.6f, -0.4f)),
                KB.K(-40f, -60f, 18f, 0.21f, 0.45f, 0.05f, 0.12f, KB.A(-1f, -0.25f, 0.3f, 0.75f, 0.8f, 0.5f, 0.5f), KB.A(-0.6f, -0.2f, -0.5f, 0.8f, -1f, -0.5f, -0.5f)),
                0.50f, KB.A(0.85f, 0f, 0.7f, 1.0f, 1f, 0.3f, -0.5f));

            // The extra hit of mastery: a hammer from straight above.
            row[(int)FormSlot.More] = KB.M(
                KB.K(20f, 10f, -12f, -0.01f, 0.05f, 0f, 0.10f, KB.A(0.25f, 1f, -0.35f, 1.0f, 1f, 0.2f, -0.2f), KB.A(0.05f, 0.2f, 1f, 0.8f, -0.7f, -1f, -0.2f)),
                KB.K(-14f, -16f, 40f, 0.25f, 0.65f, 0.10f, 0.10f, KB.A(0f, -0.5f, 1f, 1.06f, 1f, -0.3f, -0.2f), KB.A(-0.2f, 0.2f, 0.7f, 0.4f, -1f, -0.6f, -0.3f)),
                KB.K(-16f, -18f, 46f, 0.29f, 0.65f, 0.10f, 0.10f, KB.A(0f, -0.9f, 0.55f, 1.0f, 1f, -0.3f, -0.2f), KB.A(-0.2f, 0.2f, 0.7f, 0.4f, -1f, -0.6f, -0.3f)),
                0.50f, KB.A(0.1f, 0.75f, 0.75f, 0.95f, 1f, 0.4f, -0.2f));

            // Heavy: both arms overhead and up on the toes, then down on one knee with the slam.
            row[(int)FormSlot.Heavy] = KB.M(
                KB.K(6f, 4f, -16f, -0.03f, 0f, 0f, 0.12f, KB.A(0.15f, 1f, -0.2f, 1.0f, 1f, 0.3f, 0f), KB.A(-0.15f, 1f, -0.2f, 1.0f, -1f, 0.3f, 0f)),
                KB.K(-4f, -4f, 44f, 0.42f, 0.60f, 0.28f, 0.12f, KB.A(0.02f, -0.75f, 0.9f, 1.06f, 1f, -0.3f, -0.2f), KB.A(-0.05f, -0.7f, 0.85f, 0.95f, -1f, -0.3f, -0.2f)),
                KB.K(-4f, -4f, 40f, 0.40f, 0.60f, 0.28f, 0.12f, KB.A(0.02f, -0.85f, 0.75f, 1.0f, 1f, -0.3f, -0.2f), KB.A(-0.05f, -0.8f, 0.7f, 0.9f, -1f, -0.3f, -0.2f)),
                0.55f, KB.A(0.1f, 0.6f, 0.85f, 1.0f, 1f, 0.4f, -0.2f));

            // Charging: the fist is drawn back behind the hip and the body coils over it, the left hand measures the distance.
            FormKey coil = KB.K(58f, 36f, 18f, 0.24f, 0.05f, 0.10f, 0.12f, KB.A(0.45f, -0.65f, -0.75f, 0.8f, 0.2f, 0.3f, -1f), KB.A(0.12f, -0.05f, 1f, 0.98f, -0.6f, -1f, -0.2f));
            row[(int)FormSlot.Charge] = KB.M(
                KB.K(35f, 20f, 12f, 0.14f, 0.05f, 0.05f, 0.12f, KB.A(0.5f, -0.6f, -0.4f, 0.7f, 0.2f, 0.2f, -1f), KB.A(0.1f, 0f, 1f, 0.85f, -0.6f, -1f, -0.2f)),
                coil, coil, 0.55f);

            // Launcher: he sinks with the fist at his knee and drives it up through them as he stands.
            row[(int)FormSlot.Launch] = KB.M(
                KB.K(30f, 20f, 24f, 0.28f, 0.05f, 0.05f, 0.10f, KB.A(0.35f, -1f, 0.1f, 1.0f, 0.5f, -0.2f, -1f), guard),
                KB.K(-20f, -30f, -10f, -0.02f, 0.35f, 0f, 0.10f, KB.A(-0.1f, 0.8f, 0.75f, 0.95f, 0.6f, -1f, 0.1f), KB.A(-0.3f, -0.3f, 0.2f, 0.5f, -1f, -0.5f, -0.6f)),
                KB.K(-22f, -32f, -14f, -0.03f, 0.35f, 0f, 0.10f, KB.A(0f, 1f, 0.3f, 1.0f, 0.6f, -1f, 0.1f), KB.A(-0.3f, -0.3f, 0.2f, 0.5f, -1f, -0.5f, -0.6f)),
                0.52f, KB.A(0.1f, -0.45f, 1f, 0.9f, 0.6f, -1f, -0.2f));

            // Dash: a dive behind the fist, the left arm thrown back.
            row[(int)FormSlot.Dash] = KB.M(
                KB.K(35f, 25f, 20f, 0.12f, 0.20f, 0.05f, 0.08f, KB.A(0.45f, 0.1f, -0.6f, 0.5f, 1f, 0f, -0.6f), KB.A(0.1f, 0.1f, 1f, 0.8f, -0.7f, -1f, -0.2f)),
                KB.K(-35f, -45f, 38f, 0.21f, 0.95f, 0.22f, 0.08f, KB.A(0f, -0.08f, 1f, 1.08f, 1f, 0.3f, -0.2f), thrownBack),
                KB.K(-38f, -48f, 42f, 0.27f, 0.95f, 0.22f, 0.08f, KB.A(-0.3f, -0.6f, 0.75f, 1.0f, 1f, -0.2f, -0.3f), thrownBack),
                0.55f);

            // In the air: the fist comes from behind the head and drops on them.
            row[(int)FormSlot.Air] = KB.M(
                KB.K(25f, 20f, -8f, 0f, 0f, 0f, 0.05f, KB.A(0.4f, 0.9f, -0.4f, 0.9f, 1f, 0.2f, -0.3f), KB.A(0.1f, 0.1f, 1f, 0.7f, -0.7f, -1f, -0.2f)),
                KB.K(-25f, -30f, 32f, 0.05f, 0.20f, 0.15f, 0.05f, KB.A(0f, -0.6f, 0.85f, 1.06f, 1f, -0.2f, -0.2f), KB.A(-0.4f, 0.2f, -0.6f, 0.8f, -1f, 0.2f, -0.6f)),
                KB.K(-28f, -32f, 36f, 0.08f, 0.20f, 0.15f, 0.05f, KB.A(-0.1f, -0.9f, 0.5f, 1.0f, 1f, -0.2f, -0.2f), KB.A(-0.4f, 0.2f, -0.6f, 0.8f, -1f, 0.2f, -0.6f)),
                0.55f, KB.A(0.2f, 0.5f, 0.9f, 0.95f, 1f, 0.4f, -0.2f));

            // The fall out of the air: both fists into the ground, landing on a knee.
            FormKey crater = KB.K(0f, 0f, 46f, 0.42f, 0.45f, 0.30f, 0.14f, KB.A(0.05f, -0.85f, 0.6f, 1.05f, 1f, -0.3f, -0.2f), KB.A(-0.05f, -0.85f, 0.6f, 1.05f, -1f, -0.3f, -0.2f));
            row[(int)FormSlot.Plunge] = KB.M(
                KB.K(8f, 4f, -12f, 0f, 0f, 0f, 0.08f, KB.A(0.12f, 1f, 0f, 1.0f, 1f, 0.3f, 0f), KB.A(-0.12f, 1f, 0f, 1.0f, -1f, 0.3f, 0f)),
                crater, crater, 0.5f);

            // Far move: a rush with the shoulder of the fist arm first, the forearm across the chest as a ram.
            row[(int)FormSlot.Far] = KB.M(
                KB.K(28f, 10f, 12f, 0.20f, 0f, 0.10f, 0.10f, KB.A(0.3f, -0.6f, -0.3f, 0.6f, 0.4f, 0f, -1f), KB.A(0.1f, 0.1f, 1f, 0.7f, -0.7f, -1f, -0.2f)),
                KB.K(-62f, -22f, 30f, 0.17f, 0.75f, 0.20f, 0.10f, KB.A(-0.75f, -0.25f, 0.45f, 0.5f, 0.4f, 0.1f, 1f), KB.A(-0.3f, -0.6f, -0.75f, 0.95f, -0.6f, 0.2f, -1f)),
                KB.K(-70f, -25f, 36f, 0.21f, 0.75f, 0.20f, 0.10f, KB.A(-0.75f, -0.3f, 0.45f, 0.5f, 0.4f, 0.1f, 1f), KB.A(-0.3f, -0.6f, -0.75f, 0.95f, -0.6f, 0.2f, -1f)),
                0.55f);

            // Special: the open hand reaches out, closes, and the fist is hauled back to the chest as he sinks.
            KB.Aim atSide = KB.A(-0.2f, -0.8f, 0.2f, 0.6f, -0.6f, -0.3f, -1f);
            row[(int)FormSlot.Special] = KB.M(
                KB.K(-12f, -10f, 2f, 0.04f, 0.15f, 0f, 0.10f, KB.A(0.05f, 0.12f, 1f, 1.02f, 0.8f, -0.6f, -0.2f), atSide),
                KB.K(10f, 8f, 10f, 0.13f, 0.10f, 0.05f, 0.10f, KB.A(0.15f, -0.25f, 1f, 0.5f, 0.9f, -0.5f, -0.4f), atSide),
                KB.K(12f, 10f, 12f, 0.15f, 0.10f, 0.05f, 0.10f, KB.A(0.2f, -0.4f, 0.9f, 0.42f, 0.9f, -0.5f, -0.4f), atSide),
                0.5f);

            // The big end of a chain: arched far back with both fists, then everything goes into the floor.
            row[(int)FormSlot.Finish] = KB.M(
                KB.K(0f, 0f, -24f, -0.05f, 0f, 0f, 0.12f, KB.A(0.12f, 1f, -0.4f, 1.0f, 1f, 0.3f, 0f), KB.A(-0.12f, 1f, -0.4f, 1.0f, -1f, 0.3f, 0f)),
                KB.K(0f, 0f, 50f, 0.46f, 0.50f, 0.30f, 0.16f, KB.A(0.04f, -0.8f, 0.8f, 1.05f, 1f, -0.3f, -0.2f), KB.A(-0.04f, -0.8f, 0.8f, 1.05f, -1f, -0.3f, -0.2f)),
                KB.K(0f, 0f, 46f, 0.44f, 0.50f, 0.30f, 0.16f, KB.A(0.04f, -0.9f, 0.65f, 1.0f, 1f, -0.3f, -0.2f), KB.A(-0.04f, -0.9f, 0.65f, 1.0f, -1f, -0.3f, -0.2f)),
                0.55f, KB.A(0.1f, 0.7f, 0.8f, 1.0f, 1f, 0.4f, -0.2f));

            // Counter after a parry: one short hammer blow on the opened guard.
            row[(int)FormSlot.Counter] = KB.M(
                KB.K(24f, 14f, -6f, 0.02f, 0.05f, 0f, 0.10f, KB.A(0.35f, 0.9f, -0.3f, 0.8f, 1f, 0.2f, -0.3f), guard),
                KB.K(-20f, -24f, 36f, 0.22f, 0.55f, 0.08f, 0.10f, KB.A(-0.05f, -0.4f, 1f, 1.06f, 1f, -0.2f, -0.2f), guardLow),
                KB.K(-22f, -26f, 42f, 0.26f, 0.55f, 0.08f, 0.10f, KB.A(-0.1f, -0.85f, 0.6f, 1.0f, 1f, -0.2f, -0.2f), guardLow),
                0.55f, KB.A(0.15f, 0.7f, 0.8f, 0.9f, 1f, 0.4f, -0.2f));

            // Out of a roll: the fist scrapes the floor and comes up through them.
            row[(int)FormSlot.Roll] = KB.M(
                KB.K(30f, 20f, 32f, 0.36f, 0.05f, 0.10f, 0.12f, KB.A(0.3f, -1f, 0.25f, 1.0f, 0.5f, -0.2f, -1f), KB.A(-0.2f, -0.9f, 0.3f, 0.8f, -0.6f, -0.3f, -1f)),
                KB.K(-25f, -30f, 4f, 0.08f, 0.40f, 0.05f, 0.10f, KB.A(-0.05f, 0.35f, 1f, 1.02f, 0.7f, -1f, 0f), KB.A(-0.3f, -0.3f, 0.1f, 0.5f, -1f, -0.5f, -0.6f)),
                KB.K(-28f, -32f, -4f, 0.05f, 0.40f, 0.05f, 0.10f, KB.A(0f, 0.8f, 0.7f, 1.0f, 0.7f, -1f, 0f), KB.A(-0.3f, -0.3f, 0.1f, 0.5f, -1f, -0.5f, -0.6f)),
                0.55f, KB.A(0.1f, -0.6f, 0.9f, 1.0f, 0.6f, -1f, -0.2f));
        }
    }
}
