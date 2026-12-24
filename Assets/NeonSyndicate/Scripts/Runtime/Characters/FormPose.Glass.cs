using UnityEngine;

namespace NeonSyndicate
{
    public static partial class FormPoseBook
    {
        /// <summary>
        /// Glass shield: square on and crouched behind the shield arm, which is held across the chest with the fist up; the left
        /// fist waits at the ribs. The moves are short, the elbow leads, and he never comes out from behind the pane.
        /// </summary>
        static partial void Glass(FormMove[] row, ref FormStyle s)
        {
            s.Wide = 0.06f; s.Crouch = 0.10f; s.Lean = 8f; s.HipTurn = 0f; s.StepScale = 0.8f;
            // The left fist at the ribs, elbow back: its crystal points forward past the hip, never into him.
            KB.Aim ribs = KB.A(0.1f, -0.75f, 0.45f, 0.5f, -0.5f, -0.3f, -1f);
            // The shield arm across the chest: elbow low on the right, fist up at the height of the chin.
            KB.Aim across = KB.A(-0.4f, 0.3f, 1f, 0.78f, 0.6f, -1f, 0.1f);

            row[(int)FormSlot.Rest] = KB.Hold(KB.K(0f, 0f, 3f, 0.25f, 0f, 0f, 0.08f, across, ribs));

            // 1: the rim cut. The elbow goes first, the forearm whips out after it.
            row[(int)FormSlot.Light1] = KB.M(
                KB.K(28f, 18f, 10f, 0.16f, 0.05f, 0.05f, 0.07f, KB.A(0.1f, 0.1f, 0.5f, 0.45f, 1f, 0.2f, 0.3f), ribs),
                KB.K(-24f, -26f, 16f, 0.18f, 0.50f, 0.05f, 0.07f, KB.A(-0.4f, -0.05f, 1f, 1.0f, 1f, 0.1f, 0.2f), ribs),
                KB.K(-30f, -34f, 16f, 0.18f, 0.50f, 0.05f, 0.07f, KB.A(-0.9f, -0.1f, 0.5f, 0.7f, 0.8f, -0.3f, 0.6f), ribs),
                0.6f, KB.A(0.2f, 0.05f, 1f, 0.6f, 1f, 0.2f, 0.6f));

            // 2: the rim comes back the other way, a backhand that opens from the folded arm.
            row[(int)FormSlot.Light2] = KB.M(
                KB.K(-30f, -30f, 14f, 0.18f, 0.45f, 0.05f, 0.07f, KB.A(-0.9f, -0.05f, 0.4f, 0.6f, 0.6f, -0.2f, 0.8f), ribs),
                KB.K(8f, 8f, 14f, 0.18f, 0.50f, 0.05f, 0.07f, KB.A(0.3f, 0f, 1f, 1.0f, 1f, -0.2f, -0.2f), ribs),
                KB.K(22f, 18f, 12f, 0.17f, 0.50f, 0.05f, 0.07f, KB.A(0.7f, -0.1f, 0.5f, 0.75f, 1f, -0.3f, -0.3f), ribs),
                0.6f, KB.A(-0.2f, 0f, 1f, 0.7f, 0.8f, -0.2f, 0.6f));

            // 3: the pane bash. A step, the shoulder behind the shield, the forearm upright in front of the face.
            row[(int)FormSlot.Light3] = KB.M(
                KB.K(20f, 14f, 6f, 0.18f, 0f, 0.08f, 0.07f, KB.A(-0.3f, 0f, 0.5f, 0.5f, 0.7f, -1f, 0f), ribs),
                KB.K(-34f, -22f, 22f, 0.20f, 0.75f, 0.10f, 0.07f, KB.A(-0.3f, 0.15f, 1f, 0.72f, 0.5f, -1f, 0.3f), KB.A(0.1f, -0.6f, 0.6f, 0.5f, -0.5f, -0.3f, -1f)),
                KB.K(-36f, -24f, 24f, 0.20f, 0.75f, 0.10f, 0.07f, KB.A(-0.35f, 0.1f, 1f, 0.66f, 0.5f, -1f, 0.3f), KB.A(0.1f, -0.6f, 0.6f, 0.5f, -0.5f, -0.3f, -1f)),
                0.55f);

            // The extra hit of mastery: a turn behind the pane, the rim carried round at arm's length.
            row[(int)FormSlot.More] = KB.M(
                KB.K(60f, 25f, 10f, 0.16f, 0f, 0.05f, 0.07f, KB.A(0.6f, 0f, -0.2f, 0.7f, 0.5f, -0.5f, -1f), ribs),
                KB.K(-40f, -30f, 12f, 0.18f, 0.35f, 0.05f, 0.07f, KB.A(-0.3f, 0f, 1f, 1.0f, 1f, -0.2f, -0.2f), ribs),
                KB.K(-55f, -30f, 12f, 0.18f, 0.35f, 0.05f, 0.07f, KB.A(-0.9f, 0f, 0.4f, 0.65f, 0.6f, -0.3f, 0.8f), ribs),
                0.55f, KB.A(0.8f, 0f, 0.7f, 0.95f, 1f, -0.2f, -0.5f));

            // Heavy: the shield is pulled in to the shoulder, then the whole body rams, the left hand braced behind the pane.
            row[(int)FormSlot.Heavy] = KB.M(
                KB.K(30f, 18f, 4f, 0.20f, 0f, 0.12f, 0.08f, KB.A(0.05f, 0f, 0.3f, 0.4f, 1f, -0.5f, 0.2f), ribs),
                KB.K(-30f, -20f, 26f, 0.22f, 0.90f, 0.15f, 0.08f, KB.A(-0.3f, 0.1f, 1f, 0.75f, 0.6f, -0.8f, 0.4f), KB.A(0.05f, -0.3f, 1f, 0.55f, -0.6f, -0.8f, 0f)),
                KB.K(-32f, -22f, 28f, 0.24f, 0.90f, 0.15f, 0.08f, KB.A(-0.3f, 0.05f, 1f, 0.72f, 0.6f, -0.8f, 0.4f), KB.A(0.05f, -0.3f, 1f, 0.55f, -0.6f, -0.8f, 0f)),
                0.5f);

            // Charging: he kneels behind the pane.
            FormKey kneel = KB.K(12f, 8f, 14f, 0.44f, 0.30f, 0.30f, 0.08f, KB.A(-0.45f, 0.2f, 0.6f, 0.62f, 0.6f, -1f, 0.1f), ribs);
            row[(int)FormSlot.Charge] = KB.M(kneel, kneel, kneel, 0.5f);

            // Launcher: the lower rim goes under them and the pane is lifted like a door.
            row[(int)FormSlot.Launch] = KB.M(
                KB.K(20f, 15f, 22f, 0.28f, 0.05f, 0.05f, 0.07f, KB.A(-0.2f, -0.7f, 0.6f, 0.7f, 0.7f, -0.4f, -0.6f), ribs),
                KB.K(-18f, -20f, -4f, 0.06f, 0.40f, 0.05f, 0.07f, KB.A(-0.2f, 0.6f, 0.9f, 0.95f, 0.7f, -1f, 0f), ribs),
                KB.K(-18f, -20f, -8f, 0.05f, 0.40f, 0.05f, 0.07f, KB.A(-0.1f, 0.9f, 0.5f, 0.9f, 0.7f, -1f, 0f), ribs),
                0.55f, KB.A(-0.1f, -0.1f, 1f, 0.85f, 0.7f, -1f, -0.2f));

            // Dash: the ram at a run, lower and longer.
            row[(int)FormSlot.Dash] = KB.M(
                KB.K(25f, 15f, 14f, 0.20f, 0.20f, 0.05f, 0.07f, KB.A(0f, 0f, 0.4f, 0.42f, 1f, -0.5f, 0.2f), ribs),
                KB.K(-34f, -22f, 30f, 0.24f, 1.0f, 0.20f, 0.07f, KB.A(-0.3f, 0.1f, 1f, 0.75f, 0.6f, -0.8f, 0.4f), KB.A(0.05f, -0.3f, 1f, 0.55f, -0.6f, -0.8f, 0f)),
                KB.K(-36f, -24f, 32f, 0.26f, 1.0f, 0.20f, 0.07f, KB.A(-0.3f, 0.05f, 1f, 0.72f, 0.6f, -0.8f, 0.4f), KB.A(0.05f, -0.3f, 1f, 0.55f, -0.6f, -0.8f, 0f)),
                0.55f);

            // In the air: the rim chops down from the left shoulder.
            row[(int)FormSlot.Air] = KB.M(
                KB.K(-30f, -25f, 0f, 0f, 0f, 0f, 0.05f, KB.A(-0.8f, 0.4f, 0.3f, 0.6f, 0.6f, -0.2f, 0.8f), ribs),
                KB.K(8f, 8f, 24f, 0.05f, 0.20f, 0.10f, 0.05f, KB.A(0.2f, -0.4f, 1f, 0.95f, 1f, -0.2f, -0.2f), ribs),
                KB.K(18f, 14f, 26f, 0.06f, 0.20f, 0.10f, 0.05f, KB.A(0.5f, -0.7f, 0.5f, 0.8f, 1f, -0.3f, -0.3f), ribs),
                0.55f, KB.A(-0.2f, 0.1f, 1f, 0.8f, 0.8f, -0.2f, 0.6f));

            // The fall out of the air: he lands on the pane, both forearms under him.
            FormKey icefall = KB.K(0f, 0f, 40f, 0.40f, 0.40f, 0.30f, 0.12f, KB.A(-0.3f, -0.8f, 0.6f, 0.8f, 0.8f, -0.2f, -0.4f), KB.A(0.2f, -0.8f, 0.5f, 0.7f, -0.8f, -0.2f, -0.4f));
            row[(int)FormSlot.Plunge] = KB.M(
                KB.K(0f, 0f, 4f, 0.04f, 0f, 0f, 0.07f, KB.A(-0.3f, 0.5f, 0.6f, 0.6f, 0.7f, -1f, 0f), ribs),
                icefall, icefall, 0.55f);

            // Far move: the pane is thrown flat like a disc, a backhand from across the body.
            row[(int)FormSlot.Far] = KB.M(
                KB.K(-35f, -30f, 8f, 0.14f, 0.10f, 0.05f, 0.07f, KB.A(-1f, 0f, 0.2f, 0.6f, 0.5f, -0.3f, 0.9f), ribs),
                KB.K(20f, 15f, 10f, 0.14f, 0.40f, 0.05f, 0.07f, KB.A(0.4f, 0f, 1f, 1.05f, 1f, -0.2f, -0.2f), ribs),
                KB.K(40f, 30f, 8f, 0.14f, 0.40f, 0.05f, 0.07f, KB.A(1f, 0f, 0.3f, 1.0f, 1f, -0.2f, -0.4f), ribs),
                0.55f, KB.A(-0.2f, 0f, 1f, 0.85f, 0.8f, -0.2f, 0.6f));

            // Special: the pane is lifted and planted on the ground, and he drops to a knee behind it.
            FormKey planted = KB.K(0f, 0f, 30f, 0.42f, 0.35f, 0.30f, 0.10f, KB.A(-0.25f, -0.8f, 0.7f, 0.85f, 1f, -0.2f, -0.2f), KB.A(0.1f, -0.7f, 0.6f, 0.8f, -1f, -0.2f, -0.2f));
            row[(int)FormSlot.Special] = KB.M(
                KB.K(0f, 0f, 4f, 0.10f, 0f, 0f, 0.08f, KB.A(-0.3f, 0.5f, 0.6f, 0.7f, 0.7f, -1f, 0f), ribs),
                planted, planted, 0.55f);

            // The big end of a chain: the shatter wheel, the same turn with the arm fully out and the hips lower.
            row[(int)FormSlot.Finish] = KB.M(
                KB.K(65f, 28f, 10f, 0.20f, 0f, 0.08f, 0.08f, KB.A(0.6f, 0f, -0.3f, 0.8f, 0.5f, -0.5f, -1f), ribs),
                KB.K(-45f, -32f, 14f, 0.22f, 0.45f, 0.08f, 0.08f, KB.A(-0.3f, 0f, 1f, 1.05f, 1f, -0.2f, -0.2f), ribs),
                KB.K(-60f, -32f, 14f, 0.22f, 0.45f, 0.08f, 0.08f, KB.A(-0.95f, 0f, 0.3f, 0.7f, 0.6f, -0.3f, 0.8f), ribs),
                0.5f, KB.A(0.85f, 0f, 0.6f, 1.0f, 1f, -0.2f, -0.5f));

            // Counter after a parry: the edge of the pane goes straight in.
            row[(int)FormSlot.Counter] = KB.M(
                KB.K(20f, 15f, 10f, 0.16f, 0f, 0.05f, 0.07f, KB.A(0.1f, -0.2f, 0.2f, 0.4f, 0.8f, -0.3f, -0.6f), ribs),
                KB.K(-26f, -28f, 18f, 0.18f, 0.60f, 0.05f, 0.07f, KB.A(-0.15f, 0f, 1f, 1.06f, 0.8f, -0.6f, -0.2f), ribs),
                KB.K(-28f, -30f, 18f, 0.18f, 0.60f, 0.05f, 0.07f, KB.A(-0.2f, -0.1f, 1f, 0.9f, 0.8f, -0.6f, -0.2f), ribs),
                0.6f);

            // Out of a roll: a low backhand of the rim at their shins.
            row[(int)FormSlot.Roll] = KB.M(
                KB.K(-30f, -25f, 22f, 0.32f, 0.10f, 0.10f, 0.08f, KB.A(-0.8f, -0.5f, 0.4f, 0.6f, 0.6f, -0.2f, 0.8f), ribs),
                KB.K(8f, 8f, 20f, 0.26f, 0.50f, 0.10f, 0.08f, KB.A(0.3f, -0.5f, 1f, 1.0f, 1f, -0.2f, -0.2f), ribs),
                KB.K(22f, 18f, 16f, 0.22f, 0.50f, 0.10f, 0.08f, KB.A(0.8f, -0.4f, 0.4f, 0.8f, 1f, -0.3f, -0.3f), ribs),
                0.55f, KB.A(-0.2f, -0.55f, 1f, 0.8f, 0.8f, -0.2f, 0.6f));
        }
    }
}
