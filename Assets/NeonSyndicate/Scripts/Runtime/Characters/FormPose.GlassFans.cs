using UnityEngine;

namespace NeonSyndicate
{
    public static partial class FormPoseBook
    {
        /// <summary>
        /// Glass fans: a dancer. The arms are wide, the right high in front and the left low behind, the weight on the back leg
        /// with the front foot set out long. In every key the two arms point opposite ways (or mirror each other across the
        /// chest), so he always reads as one long slanted line that turns.
        /// </summary>
        static partial void GlassFans(FormMove[] row, ref FormStyle s)
        {
            s.Wide = -0.03f; s.Crouch = 0.02f; s.Lean = -2f; s.HipTurn = 10f; s.StepScale = 1.1f;

            row[(int)FormSlot.Rest] = KB.Hold(
                KB.K(20f, -10f, -4f, 0.03f, 0.30f, 0f, -0.04f, KB.A(0.5f, 0.6f, 0.7f, 1.0f, 0.7f, -0.6f, -0.3f), KB.A(-0.5f, -0.6f, -0.6f, 1.0f, -0.7f, -0.2f, -0.7f)));

            // 1: the open cut. The right fan comes round from high behind, the left goes the other way.
            row[(int)FormSlot.Light1] = KB.M(
                KB.K(35f, 25f, -2f, 0.04f, 0.10f, 0f, -0.03f, KB.A(0.8f, 0.5f, -0.4f, 1.0f, 0.5f, -0.5f, -0.8f), KB.A(-0.8f, -0.4f, 0.5f, 1.0f, -0.6f, -0.7f, 0.2f)),
                KB.K(-30f, -35f, 4f, 0.06f, 0.50f, 0f, -0.03f, KB.A(-0.2f, 0.1f, 1f, 1.08f, 0.7f, -0.7f, -0.2f), KB.A(0.1f, -0.2f, -1f, 1.0f, -0.7f, -0.4f, -0.5f)),
                KB.K(-40f, -45f, 4f, 0.06f, 0.50f, 0f, -0.03f, KB.A(-0.9f, -0.2f, 0.5f, 1.0f, 0.5f, -0.7f, 0.5f), KB.A(0.8f, 0.1f, -0.6f, 1.0f, -0.6f, -0.5f, -0.6f)),
                0.7f, KB.A(0.7f, 0.3f, 0.7f, 1.05f, 0.7f, -0.6f, -0.5f));

            // 2: the closing cut, the same line turned back.
            row[(int)FormSlot.Light2] = KB.M(
                KB.K(-40f, -45f, 4f, 0.06f, 0.50f, 0f, -0.03f, KB.A(-0.9f, -0.2f, 0.5f, 1.0f, 0.5f, -0.7f, 0.5f), KB.A(0.8f, 0.1f, -0.6f, 1.0f, -0.6f, -0.5f, -0.6f)),
                KB.K(5f, 5f, 2f, 0.05f, 0.50f, 0f, -0.03f, KB.A(0.25f, 0f, 1f, 1.08f, 0.7f, -0.7f, -0.2f), KB.A(-0.3f, 0f, -1f, 1.0f, -0.7f, -0.4f, -0.5f)),
                KB.K(30f, 25f, 0f, 0.04f, 0.50f, 0f, -0.03f, KB.A(0.9f, 0.3f, 0.3f, 1.0f, 0.6f, -0.6f, -0.6f), KB.A(-0.9f, -0.3f, -0.2f, 1.0f, -0.6f, -0.6f, -0.4f)),
                0.7f, KB.A(-0.5f, -0.1f, 0.9f, 1.05f, 0.5f, -0.7f, 0.3f));

            // 3: the turn. Both fans level, the whole line of the arms goes round like a rotor.
            row[(int)FormSlot.Light3] = KB.M(
                KB.K(65f, 25f, 0f, 0.04f, 0.10f, 0f, -0.03f, KB.A(0.6f, 0.15f, -0.8f, 1.0f, 0.4f, -0.5f, -0.9f), KB.A(-0.6f, -0.15f, 0.8f, 1.0f, -0.6f, -0.7f, 0.2f)),
                KB.K(-40f, -35f, 0f, 0.05f, 0.40f, 0f, -0.03f, KB.A(-0.15f, 0.1f, 1f, 1.08f, 0.7f, -0.7f, -0.2f), KB.A(0.15f, -0.1f, -1f, 1.0f, -0.7f, -0.4f, -0.5f)),
                KB.K(-65f, -35f, 0f, 0.05f, 0.40f, 0f, -0.03f, KB.A(-1f, 0f, 0f, 1.0f, 0.5f, -0.7f, 0.5f), KB.A(1f, 0f, -0.3f, 1.0f, -0.6f, -0.5f, -0.6f)),
                0.7f, KB.A(0.9f, 0.15f, 0.5f, 1.05f, 0.7f, -0.6f, -0.5f));

            // 4: the rising cut. He comes up onto the toes as the right fan climbs and the left one falls.
            row[(int)FormSlot.Light4] = KB.M(
                KB.K(-30f, -20f, 10f, 0.10f, 0.20f, 0f, -0.03f, KB.A(-0.5f, -0.8f, 0.4f, 1.0f, 0.5f, -0.6f, 0.5f), KB.A(0.3f, 0.8f, -0.3f, 1.0f, -0.8f, 0.2f, -0.5f)),
                KB.K(15f, 15f, -8f, -0.02f, 0.45f, 0f, -0.03f, KB.A(0.1f, 0.7f, 0.8f, 1.05f, 0.7f, -0.7f, -0.2f), KB.A(-0.3f, -0.8f, -0.5f, 1.0f, -0.7f, -0.2f, -0.7f)),
                KB.K(25f, 20f, -10f, -0.03f, 0.45f, 0f, -0.03f, KB.A(0.4f, 0.9f, 0.2f, 1.0f, 0.7f, -0.5f, -0.4f), KB.A(-0.4f, -0.9f, -0.2f, 1.0f, -0.7f, -0.2f, -0.7f)),
                0.7f, KB.A(-0.2f, -0.1f, 1f, 1.08f, 0.6f, -0.7f, 0.2f));

            // The extra hit of mastery: two moons, the turn again with one fan high and one low.
            row[(int)FormSlot.More] = KB.M(
                KB.K(65f, 25f, -2f, 0.04f, 0.10f, 0f, -0.03f, KB.A(0.5f, 0.6f, -0.7f, 1.0f, 0.4f, -0.5f, -0.9f), KB.A(-0.5f, -0.6f, 0.7f, 1.0f, -0.6f, -0.7f, 0.2f)),
                KB.K(-40f, -35f, 2f, 0.06f, 0.45f, 0f, -0.03f, KB.A(-0.15f, 0.45f, 1f, 1.08f, 0.7f, -0.7f, -0.2f), KB.A(0.15f, -0.45f, -1f, 1.0f, -0.7f, -0.4f, -0.5f)),
                KB.K(-65f, -35f, 2f, 0.06f, 0.45f, 0f, -0.03f, KB.A(-1f, -0.5f, 0f, 1.0f, 0.5f, -0.7f, 0.5f), KB.A(1f, 0.5f, -0.3f, 1.0f, -0.6f, -0.3f, -0.6f)),
                0.7f, KB.A(0.9f, 0.6f, 0.5f, 1.05f, 0.7f, -0.6f, -0.5f));

            // Heavy: both arms cross at the chest, then open in a turn.
            row[(int)FormSlot.Heavy] = KB.M(
                KB.K(40f, 20f, 10f, 0.10f, 0.05f, 0f, -0.02f, KB.A(-0.7f, -0.1f, 0.5f, 0.6f, 0.5f, -1f, 0.5f), KB.A(0.7f, -0.1f, 0.5f, 0.6f, -0.5f, -1f, 0.5f)),
                KB.K(-45f, -30f, -4f, 0.04f, 0.50f, 0f, -0.02f, KB.A(0.1f, 0.15f, 1f, 1.08f, 0.7f, -0.7f, -0.2f), KB.A(-0.1f, -0.15f, -1f, 1.0f, -0.7f, -0.4f, -0.5f)),
                KB.K(-60f, -30f, -4f, 0.04f, 0.50f, 0f, -0.02f, KB.A(-0.9f, 0.2f, 0.3f, 1.0f, 0.5f, -0.7f, 0.5f), KB.A(0.9f, -0.2f, -0.4f, 1.0f, -0.6f, -0.5f, -0.6f)),
                0.65f, KB.A(0.95f, 0f, 0.4f, 1.05f, 0.7f, -0.6f, -0.5f));

            // Charging: the fans stay crossed at the chest and he sinks and bows over them.
            FormKey crossed = KB.K(30f, 15f, 14f, 0.16f, 0.10f, 0f, -0.02f, KB.A(-0.7f, -0.1f, 0.5f, 0.6f, 0.5f, -1f, 0.5f), KB.A(0.7f, -0.1f, 0.5f, 0.6f, -0.5f, -1f, 0.5f));
            row[(int)FormSlot.Charge] = KB.M(crossed, crossed, crossed, 0.65f);

            // Launcher: lifting the veil. From a low bow the right fan climbs straight up through them.
            row[(int)FormSlot.Launch] = KB.M(
                KB.K(-25f, -15f, 18f, 0.18f, 0.15f, 0f, -0.03f, KB.A(-0.3f, -0.9f, 0.4f, 1.0f, 0.5f, -0.6f, 0.5f), KB.A(0.2f, 0.7f, -0.6f, 1.0f, -0.8f, 0.2f, -0.5f)),
                KB.K(10f, 10f, -10f, -0.02f, 0.45f, 0f, -0.03f, KB.A(0f, 0.8f, 0.7f, 1.05f, 0.7f, -0.7f, -0.2f), KB.A(-0.2f, -0.8f, -0.6f, 1.0f, -0.7f, -0.2f, -0.7f)),
                KB.K(15f, 12f, -14f, -0.03f, 0.45f, 0f, -0.03f, KB.A(0.2f, 1f, 0.1f, 1.0f, 0.7f, -0.5f, -0.4f), KB.A(-0.2f, -1f, -0.2f, 1.0f, -0.7f, -0.2f, -0.7f)),
                0.65f, KB.A(-0.1f, -0.1f, 1f, 1.08f, 0.6f, -0.7f, 0.2f));

            // Dash: the gliding step, long and low, a backhand that opens the whole line of the arms.
            row[(int)FormSlot.Dash] = KB.M(
                KB.K(-40f, -35f, 8f, 0.10f, 0.30f, 0f, -0.03f, KB.A(-0.9f, -0.1f, 0.4f, 1.0f, 0.5f, -0.7f, 0.5f), KB.A(0.8f, 0.1f, -0.6f, 1.0f, -0.6f, -0.5f, -0.6f)),
                KB.K(5f, 5f, 6f, 0.16f, 0.95f, 0.15f, -0.03f, KB.A(0.25f, 0f, 1f, 1.08f, 0.7f, -0.7f, -0.2f), KB.A(-0.3f, 0f, -1f, 1.0f, -0.7f, -0.4f, -0.5f)),
                KB.K(30f, 25f, 4f, 0.14f, 0.95f, 0.15f, -0.03f, KB.A(0.9f, 0.2f, 0.3f, 1.0f, 0.6f, -0.6f, -0.6f), KB.A(-0.9f, -0.2f, -0.2f, 1.0f, -0.6f, -0.6f, -0.4f)),
                0.7f, KB.A(-0.5f, -0.1f, 0.9f, 1.05f, 0.5f, -0.7f, 0.3f));

            // In the air: the rotor, level.
            row[(int)FormSlot.Air] = KB.M(
                KB.K(60f, 25f, 0f, 0f, 0f, 0f, -0.03f, KB.A(0.6f, 0.1f, -0.8f, 1.0f, 0.4f, -0.5f, -0.9f), KB.A(-0.6f, -0.1f, 0.8f, 1.0f, -0.6f, -0.7f, 0.2f)),
                KB.K(-40f, -35f, 6f, 0f, 0.15f, 0.05f, -0.03f, KB.A(-0.15f, -0.15f, 1f, 1.08f, 0.7f, -0.7f, -0.2f), KB.A(0.15f, 0.15f, -1f, 1.0f, -0.7f, -0.4f, -0.5f)),
                KB.K(-60f, -35f, 6f, 0f, 0.15f, 0.05f, -0.03f, KB.A(-1f, -0.2f, 0f, 1.0f, 0.5f, -0.7f, 0.5f), KB.A(1f, 0.2f, -0.3f, 1.0f, -0.6f, -0.5f, -0.6f)),
                0.7f, KB.A(0.9f, 0f, 0.5f, 1.05f, 0.7f, -0.6f, -0.5f));

            // The fall out of the air: one fan down in front of him and one straight up behind, a single upright line.
            FormKey mirror = KB.K(-20f, -15f, 20f, 0.34f, 0.45f, 0.25f, 0f, KB.A(0f, -0.85f, 0.55f, 1.05f, 0.7f, -0.4f, -0.4f), KB.A(0f, 0.85f, -0.5f, 1.0f, -0.8f, 0.2f, -0.5f));
            row[(int)FormSlot.Plunge] = KB.M(
                KB.K(20f, 10f, -8f, 0f, 0f, 0f, -0.03f, KB.A(0.2f, 0.95f, -0.2f, 1.0f, 0.8f, 0.2f, -0.4f), KB.A(-0.2f, -0.95f, 0.2f, 1.0f, -0.7f, -0.4f, -0.3f)),
                mirror, mirror, 0.65f);

            // Far move: from crossed at the chest both arms throw outward, then come half way back for the catch.
            row[(int)FormSlot.Far] = KB.M(
                KB.K(0f, 0f, 8f, 0.08f, 0.10f, 0f, -0.02f, KB.A(-0.7f, -0.1f, 0.5f, 0.6f, 0.5f, -1f, 0.5f), KB.A(0.7f, -0.1f, 0.5f, 0.6f, -0.5f, -1f, 0.5f)),
                KB.K(0f, 0f, -4f, 0.04f, 0.40f, 0f, -0.02f, KB.A(0.75f, 0.1f, 0.65f, 1.05f, 0.7f, -0.7f, -0.2f), KB.A(-0.75f, 0.1f, 0.65f, 1.05f, -0.7f, -0.7f, -0.2f)),
                KB.K(0f, 0f, 0f, 0.05f, 0.40f, 0f, -0.02f, KB.A(0.5f, 0.1f, 0.6f, 0.72f, 0.7f, -0.7f, -0.2f), KB.A(-0.5f, 0.1f, 0.6f, 0.72f, -0.7f, -0.7f, -0.2f)),
                0.7f);

            // Special: both fans crossed in front of the face.
            FormKey veil = KB.K(0f, 0f, 2f, 0.06f, 0.20f, 0f, -0.02f, KB.A(-0.5f, 0.4f, 0.8f, 0.62f, 0.6f, -1f, 0.3f), KB.A(0.5f, 0.4f, 0.8f, 0.62f, -0.6f, -1f, 0.3f));
            row[(int)FormSlot.Special] = KB.M(
                KB.K(10f, 0f, -2f, 0.03f, 0.25f, 0f, -0.03f, KB.A(0.8f, 0.3f, 0.5f, 0.95f, 0.7f, -0.6f, -0.3f), KB.A(-0.8f, 0.3f, 0.5f, 0.95f, -0.7f, -0.6f, -0.3f)),
                veil, veil, 0.7f);

            // The big end of a chain: the garden of glass. A deep bow with crossed fans, then the widest turn, one fan high.
            row[(int)FormSlot.Finish] = KB.M(
                KB.K(55f, 22f, 14f, 0.18f, 0.05f, 0f, -0.02f, KB.A(-0.7f, -0.2f, 0.5f, 0.6f, 0.5f, -1f, 0.5f), KB.A(0.7f, -0.2f, 0.5f, 0.6f, -0.5f, -1f, 0.5f)),
                KB.K(-45f, -32f, -6f, 0.02f, 0.55f, 0f, -0.02f, KB.A(0f, 0.4f, 1f, 1.08f, 0.7f, -0.7f, -0.2f), KB.A(0f, -0.4f, -1f, 1.0f, -0.7f, -0.4f, -0.5f)),
                KB.K(-65f, -32f, -6f, 0.02f, 0.55f, 0f, -0.02f, KB.A(-0.9f, 0.5f, 0.2f, 1.0f, 0.5f, -0.7f, 0.5f), KB.A(0.9f, -0.5f, -0.3f, 1.0f, -0.6f, -0.5f, -0.6f)),
                0.6f, KB.A(0.95f, 0.2f, 0.4f, 1.05f, 0.7f, -0.6f, -0.5f));

            // Counter after a parry: one fan straight at the throat, the other straight back.
            row[(int)FormSlot.Counter] = KB.M(
                KB.K(25f, 15f, 0f, 0.04f, 0.10f, 0f, -0.03f, KB.A(0.4f, 0.1f, -0.3f, 0.6f, 0.6f, -0.5f, -0.7f), KB.A(-0.4f, -0.1f, 0.9f, 0.9f, -0.6f, -0.7f, 0.2f)),
                KB.K(-35f, -35f, 6f, 0.06f, 0.60f, 0f, -0.03f, KB.A(-0.1f, 0.05f, 1f, 1.08f, 0.7f, -0.7f, -0.2f), KB.A(0.1f, -0.05f, -1f, 1.0f, -0.7f, -0.4f, -0.5f)),
                KB.K(-38f, -38f, 6f, 0.06f, 0.60f, 0f, -0.03f, KB.A(-0.2f, 0f, 1f, 1.0f, 0.7f, -0.7f, -0.2f), KB.A(0.2f, 0f, -1f, 1.0f, -0.7f, -0.4f, -0.5f)),
                0.75f);

            // Out of a roll: he unfolds, from a crouch with crossed fans up into the open line.
            row[(int)FormSlot.Roll] = KB.M(
                KB.K(45f, 20f, 20f, 0.32f, 0.05f, 0.05f, 0f, KB.A(-0.7f, -0.3f, 0.5f, 0.6f, 0.5f, -1f, 0.5f), KB.A(0.7f, -0.3f, 0.5f, 0.6f, -0.5f, -1f, 0.5f)),
                KB.K(-40f, -30f, 2f, 0.08f, 0.45f, 0f, -0.02f, KB.A(-0.1f, 0.2f, 1f, 1.08f, 0.7f, -0.7f, -0.2f), KB.A(0.1f, -0.2f, -1f, 1.0f, -0.7f, -0.4f, -0.5f)),
                KB.K(-60f, -30f, -2f, 0.04f, 0.45f, 0f, -0.02f, KB.A(-0.9f, 0.4f, 0.2f, 1.0f, 0.5f, -0.7f, 0.5f), KB.A(0.9f, -0.4f, -0.3f, 1.0f, -0.6f, -0.5f, -0.6f)),
                0.7f, KB.A(0.9f, 0f, 0.5f, 1.05f, 0.7f, -0.6f, -0.5f));
        }
    }
}
