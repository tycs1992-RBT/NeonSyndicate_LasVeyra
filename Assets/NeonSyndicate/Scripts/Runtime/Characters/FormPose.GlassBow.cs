using UnityEngine;

namespace NeonSyndicate
{
    public static partial class FormPoseBook
    {
        /// <summary>
        /// Glass bow: an archer. Tall and side on with the bow foot in front, the bow arm straight out at them, the left hand at
        /// the cheek with the elbow high behind. He stays upright and keeps them at the length of his arm: the hips hardly sink
        /// and the back never bends forward. The push kick of the chain keeps the shared kick (it has no row here).
        /// </summary>
        static partial void GlassBow(FormMove[] row, ref FormStyle s)
        {
            s.Wide = 0f; s.Crouch = 0f; s.Lean = -3f; s.HipTurn = -20f; s.StepScale = 0.7f;
            // The drawing hand at the cheek, elbow high and behind; the same hand let go, flying straight back.
            KB.Aim cheek = KB.A(-0.12f, 0.45f, 0.9f, 0.42f, -0.6f, 0.4f, -1f);
            KB.Aim loosed = KB.A(-0.3f, 0.2f, -1f, 0.95f, -0.5f, 0.3f, -0.5f);
            KB.Aim leftLow = KB.A(-0.4f, -0.5f, -0.7f, 0.85f, -0.8f, -0.2f, -0.6f);
            KB.Aim level = KB.A(0f, 0f, 1f, 1.08f, 0.6f, -1f, -0.1f);

            row[(int)FormSlot.Rest] = KB.Hold(KB.K(-50f, -30f, -2f, 0f, -0.15f, -0.25f, 0f, level, cheek));

            // 1: the limb strike. The long arm comes round level from the right and stays long.
            row[(int)FormSlot.Light1] = KB.M(
                KB.K(-15f, -5f, -2f, 0.02f, -0.15f, -0.25f, 0f, KB.A(0.9f, 0.35f, 0.2f, 1.0f, 0.5f, -0.6f, -0.6f), KB.A(-0.2f, -0.2f, 0.9f, 0.6f, -0.7f, -0.7f, -0.2f)),
                KB.K(-55f, -30f, 2f, 0.03f, -0.15f, -0.65f, 0f, KB.A(-0.1f, -0.08f, 1f, 1.08f, 0.6f, -1f, -0.1f), leftLow),
                KB.K(-65f, -35f, 2f, 0.03f, -0.15f, -0.65f, 0f, KB.A(-0.7f, -0.3f, 0.7f, 1.0f, 0.5f, -0.8f, 0.4f), leftLow),
                0.6f, KB.A(0.6f, 0.15f, 0.9f, 1.05f, 0.6f, -0.8f, -0.4f));

            // 2: the return of the limb, a long backhand.
            row[(int)FormSlot.Light2] = KB.M(
                KB.K(-65f, -35f, 2f, 0.03f, -0.15f, -0.60f, 0f, KB.A(-0.8f, -0.2f, 0.6f, 1.0f, 0.5f, -0.8f, 0.4f), leftLow),
                KB.K(-48f, -28f, 0f, 0.03f, -0.15f, -0.65f, 0f, KB.A(0.1f, 0f, 1f, 1.08f, 0.6f, -1f, -0.1f), KB.A(-0.5f, -0.1f, -0.6f, 0.7f, -0.8f, -0.2f, -0.6f)),
                KB.K(-25f, -10f, -2f, 0.02f, -0.15f, -0.65f, 0f, KB.A(0.8f, 0.2f, 0.6f, 1.0f, 0.5f, -0.6f, -0.6f), KB.A(-0.5f, -0.1f, -0.6f, 0.7f, -0.8f, -0.2f, -0.6f)),
                0.6f, KB.A(-0.4f, -0.1f, 1f, 1.05f, 0.5f, -0.8f, 0.2f));

            // The extra hit of mastery: the point of the limb, drawn back to the hip and put straight in.
            row[(int)FormSlot.More] = KB.M(
                KB.K(-25f, -15f, 0f, 0.02f, -0.15f, -0.25f, 0f, KB.A(0.2f, -0.3f, 0.3f, 0.5f, 0.8f, -0.3f, -0.6f), KB.A(-0.2f, 0f, 1f, 0.8f, -0.7f, -0.7f, -0.2f)),
                KB.K(-60f, -32f, 4f, 0.04f, -0.15f, -0.80f, 0f, level, leftLow),
                KB.K(-60f, -32f, 4f, 0.04f, -0.15f, -0.80f, 0f, KB.A(0f, -0.1f, 1f, 1.0f, 0.6f, -1f, -0.1f), leftLow),
                0.6f);

            // Heavy: the full draw, left elbow high behind; on the hit the string is let go and the left arm flies back.
            row[(int)FormSlot.Heavy] = KB.M(
                KB.K(-55f, -32f, -4f, 0.02f, -0.15f, -0.30f, 0.02f, KB.A(0f, 0.04f, 1f, 1.08f, 0.6f, -1f, -0.1f), cheek),
                KB.K(-58f, -34f, -2f, 0.02f, -0.15f, -0.30f, 0.02f, KB.A(0f, 0.02f, 1f, 1.08f, 0.6f, -1f, -0.1f), loosed),
                KB.K(-55f, -30f, 0f, 0.02f, -0.15f, -0.30f, 0.02f, KB.A(0f, -0.15f, 1f, 1.05f, 0.6f, -1f, -0.1f), KB.A(-0.4f, -0.1f, -1f, 0.9f, -0.5f, 0.3f, -0.5f)),
                0.6f);

            // Charging: the draw is held and the knees give a little under it.
            FormKey drawn = KB.K(-55f, -32f, -4f, 0.10f, -0.15f, -0.35f, 0.04f, KB.A(0f, 0.04f, 1f, 1.08f, 0.6f, -1f, -0.1f), cheek);
            row[(int)FormSlot.Charge] = KB.M(drawn, drawn, drawn, 0.6f);

            // Launcher: the lower limb comes up under the chin, the body as straight as a post.
            row[(int)FormSlot.Launch] = KB.M(
                KB.K(-40f, -20f, 6f, 0.08f, -0.15f, -0.25f, 0f, KB.A(0.2f, -0.8f, 0.5f, 1.0f, 0.6f, -0.4f, -0.7f), KB.A(-0.2f, 0.1f, 0.9f, 0.6f, -0.7f, -0.7f, -0.2f)),
                KB.K(-55f, -30f, -8f, 0f, -0.15f, -0.55f, 0f, KB.A(0f, 0.7f, 0.8f, 1.05f, 0.6f, -1f, -0.1f), leftLow),
                KB.K(-55f, -30f, -10f, -0.01f, -0.15f, -0.55f, 0f, KB.A(0f, 1f, 0.25f, 1.0f, 0.6f, -1f, -0.1f), leftLow),
                0.6f, KB.A(0f, -0.1f, 1f, 1.08f, 0.6f, -1f, -0.1f));

            // Dash: a shot from a slide, low on a long split, the back still upright.
            row[(int)FormSlot.Dash] = KB.M(
                KB.K(-55f, -32f, -2f, 0.14f, -0.15f, -0.50f, 0.02f, KB.A(0f, 0.02f, 1f, 1.08f, 0.6f, -1f, -0.1f), cheek),
                KB.K(-58f, -34f, 0f, 0.24f, -0.35f, -0.90f, 0.02f, level, loosed),
                KB.K(-55f, -30f, 0f, 0.22f, -0.35f, -0.90f, 0.02f, KB.A(0f, -0.1f, 1f, 1.05f, 0.6f, -1f, -0.1f), loosed),
                0.6f);

            // In the air: the bow is turned down at them and loosed.
            row[(int)FormSlot.Air] = KB.M(
                KB.K(-55f, -30f, 4f, 0f, -0.10f, -0.20f, 0f, KB.A(0f, -0.4f, 1f, 1.08f, 0.6f, -1f, -0.1f), cheek),
                KB.K(-58f, -32f, 8f, 0f, -0.10f, -0.20f, 0f, KB.A(0f, -0.5f, 1f, 1.08f, 0.6f, -1f, -0.1f), loosed),
                KB.K(-55f, -30f, 8f, 0f, -0.10f, -0.20f, 0f, KB.A(0f, -0.6f, 1f, 1.05f, 0.6f, -1f, -0.1f), loosed),
                0.6f);

            // The fall out of the air: the bow points straight down between his feet, the string hand high.
            FormKey hail = KB.K(-40f, -20f, 10f, 0.30f, -0.10f, -0.40f, 0.10f, KB.A(0.05f, -1f, 0.35f, 1.05f, 0.7f, -0.3f, -0.6f), KB.A(0f, 0.7f, -0.2f, 0.6f, -0.8f, 0.3f, -0.5f));
            row[(int)FormSlot.Plunge] = KB.M(
                KB.K(-50f, -30f, 4f, 0f, -0.10f, -0.20f, 0f, KB.A(0f, -0.8f, 0.6f, 1.08f, 0.6f, -1f, -0.1f), cheek),
                hail, hail, 0.6f);

            // Far move: the draw is held, the knees bend with the hold, then he lets go.
            row[(int)FormSlot.Far] = KB.M(
                KB.K(-55f, -32f, -2f, 0.04f, -0.15f, -0.30f, 0.02f, KB.A(0f, 0.05f, 1f, 1.08f, 0.6f, -1f, -0.1f), cheek),
                KB.K(-56f, -33f, 0f, 0.16f, -0.15f, -0.35f, 0.04f, KB.A(0f, 0.04f, 1f, 1.08f, 0.6f, -1f, -0.1f), cheek),
                KB.K(-56f, -33f, 0f, 0.14f, -0.15f, -0.35f, 0.04f, KB.A(0f, 0f, 1f, 1.06f, 0.6f, -1f, -0.1f), loosed),
                0.6f);

            // Special: the bow is aimed sixty degrees up and he leans back under it.
            FormKey skyward = KB.K(-52f, -30f, -14f, 0.04f, -0.15f, -0.30f, 0.02f, KB.A(0f, 0.87f, 0.5f, 1.08f, 0.6f, -1f, -0.1f), KB.A(0f, 0.1f, 0.6f, 0.42f, -0.6f, -0.2f, -1f));
            row[(int)FormSlot.Special] = KB.M(
                KB.K(-50f, -30f, -4f, 0.02f, -0.15f, -0.25f, 0f, KB.A(0f, 0.3f, 1f, 1.08f, 0.6f, -1f, -0.1f), cheek),
                skyward,
                KB.K(-52f, -30f, -12f, 0.04f, -0.15f, -0.30f, 0.02f, KB.A(0f, 0.87f, 0.5f, 1.08f, 0.6f, -1f, -0.1f), KB.A(-0.2f, -0.6f, -0.7f, 0.9f, -0.5f, 0.3f, -0.5f)),
                0.6f);

            // The big end of a chain: the ring of shards, the bow arm carried round level while the left arm stays opposite it.
            row[(int)FormSlot.Finish] = KB.M(
                KB.K(40f, 20f, 0f, 0.04f, -0.15f, -0.25f, 0f, KB.A(0.7f, 0f, -0.7f, 1.05f, 0.4f, -0.6f, -0.8f), KB.A(-0.7f, 0f, 0.7f, 0.9f, -0.6f, -0.8f, 0.2f)),
                KB.K(-55f, -30f, 0f, 0.04f, -0.15f, -0.45f, 0f, KB.A(-0.1f, 0f, 1f, 1.08f, 0.6f, -1f, -0.1f), KB.A(0.1f, 0f, -1f, 0.9f, -0.6f, -0.8f, -0.2f)),
                KB.K(-70f, -32f, 0f, 0.04f, -0.15f, -0.45f, 0f, KB.A(-0.9f, 0f, 0.4f, 1.0f, 0.5f, -0.8f, 0.4f), KB.A(0.8f, 0f, -0.6f, 0.9f, -0.6f, -0.8f, -0.2f)),
                0.55f, KB.A(0.9f, 0f, 0.5f, 1.08f, 0.6f, -0.8f, -0.4f));

            // Counter after a parry: a shot at no distance at all, drawn and loosed in one breath.
            row[(int)FormSlot.Counter] = KB.M(
                KB.K(-52f, -30f, -6f, 0.02f, -0.15f, -0.20f, 0f, KB.A(0f, 0.05f, 1f, 0.9f, 0.6f, -1f, -0.1f), cheek),
                KB.K(-58f, -34f, 0f, 0.03f, -0.15f, -0.55f, 0f, level, loosed),
                KB.K(-56f, -32f, 0f, 0.03f, -0.15f, -0.55f, 0f, KB.A(0f, -0.1f, 1f, 1.05f, 0.6f, -1f, -0.1f), loosed),
                0.65f);

            // Out of a roll: the limb sweeps round at knee height as he comes up.
            row[(int)FormSlot.Roll] = KB.M(
                KB.K(-10f, 0f, 4f, 0.24f, -0.15f, -0.25f, 0.04f, KB.A(0.9f, -0.3f, 0.2f, 1.0f, 0.5f, -0.6f, -0.6f), KB.A(-0.2f, -0.2f, 0.9f, 0.6f, -0.7f, -0.7f, -0.2f)),
                KB.K(-52f, -30f, 4f, 0.14f, -0.15f, -0.60f, 0.02f, KB.A(-0.1f, -0.4f, 1f, 1.08f, 0.6f, -1f, -0.1f), leftLow),
                KB.K(-62f, -34f, 2f, 0.08f, -0.15f, -0.60f, 0.02f, KB.A(-0.7f, -0.3f, 0.7f, 1.0f, 0.5f, -0.8f, 0.4f), leftLow),
                0.6f, KB.A(0.6f, -0.4f, 0.9f, 1.05f, 0.6f, -0.8f, -0.4f));
        }
    }
}
