using UnityEngine;

namespace NeonSyndicate
{
    public static partial class FormPoseBook
    {
        /// <summary>
        /// Void hook: an anchor on a chain. He stands side on and leans to his left as a counterweight, the anchor arm straight
        /// down with the anchor near the ground, the left hand low in front on the chain. The arm never bends in a swing: the
        /// body rocks like a bell, forward when the weight is behind him and back when it flies out in front.
        /// </summary>
        static partial void VoidHook(FormMove[] row, ref FormStyle s)
        {
            s.Wide = 0.08f; s.Crouch = 0.08f; s.Lean = -4f; s.HipTurn = 16f; s.StepScale = 0.8f;
            // The left hand: low in front on the chain, or thrown back when the anchor flies forward.
            KB.Aim onChain = KB.A(-0.1f, -0.95f, 1f, 0.85f, -0.7f, -0.6f, -0.3f);
            KB.Aim leftBack = KB.A(-0.4f, -0.5f, -0.7f, 0.9f, -0.8f, -0.2f, -0.6f);
            KB.Aim straightOut = KB.A(0f, -0.35f, 1f, 1.1f, 0.8f, -0.5f, -0.2f);

            row[(int)FormSlot.Rest] = KB.Hold(
                KB.K(55f, -45f, -18f, 0.14f, 0.10f, 0.10f, 0.10f, KB.A(0.15f, -1f, -0.1f, 1.0f, 0.4f, -0.2f, -1f), onChain));

            // 1: the underarm pendulum. The weight goes far back and he bows after it, then it swings through the bottom and he leans back.
            row[(int)FormSlot.Light1] = KB.M(
                KB.K(55f, 15f, 22f, 0.16f, 0f, 0.10f, 0.10f, KB.A(0.2f, -0.5f, -1f, 1.05f, 0.3f, 0.3f, -1f), KB.A(-0.1f, -0.2f, 1f, 0.9f, -0.7f, -0.6f, -0.3f)),
                KB.K(-20f, -15f, -14f, 0.10f, 0.50f, 0.10f, 0.10f, straightOut, leftBack),
                KB.K(-30f, -20f, -22f, 0.06f, 0.50f, 0.10f, 0.10f, KB.A(-0.1f, 0.5f, 1f, 1.05f, 0.8f, -0.5f, -0.2f), leftBack),
                0.58f, KB.A(0.12f, -1f, 0.3f, 1.05f, 0.5f, -0.2f, -1f));

            // 2: the pendulum comes back down from high in front, through them, and on to behind him. He bows with it.
            row[(int)FormSlot.Light2] = KB.M(
                KB.K(-30f, -20f, -20f, 0.06f, 0.50f, 0.10f, 0.10f, KB.A(-0.3f, 0.6f, 0.9f, 1.05f, 0.8f, -0.5f, -0.2f), leftBack),
                KB.K(15f, 10f, 12f, 0.14f, 0.50f, 0.10f, 0.10f, KB.A(0.1f, -0.45f, 1f, 1.1f, 0.8f, -0.5f, -0.2f), onChain),
                KB.K(55f, 15f, 22f, 0.16f, 0.50f, 0.10f, 0.10f, KB.A(0.25f, -0.6f, -0.9f, 1.05f, 0.3f, 0.3f, -1f), KB.A(-0.1f, -0.2f, 1f, 0.9f, -0.7f, -0.6f, -0.3f)),
                0.58f, KB.A(-0.1f, 0.15f, 1f, 1.1f, 0.8f, -0.5f, -0.2f));

            // 3: overhead, then both hands drag it down and back toward him.
            row[(int)FormSlot.Light3] = KB.M(
                KB.K(20f, 10f, -16f, 0.02f, 0.10f, 0.05f, 0.10f, KB.A(0.15f, 1f, -0.35f, 1.05f, 1f, 0.2f, -0.2f), KB.A(-0.1f, -0.3f, 1f, 0.8f, -0.7f, -0.6f, -0.3f)),
                KB.K(-10f, -10f, 30f, 0.20f, 0.55f, 0.10f, 0.10f, KB.A(0f, -0.45f, 1f, 1.1f, 0.8f, -0.5f, -0.2f), KB.A(-0.1f, -0.6f, 0.8f, 0.7f, -0.7f, -0.6f, -0.3f)),
                KB.K(-6f, -6f, 22f, 0.28f, 0.30f, 0.20f, 0.10f, KB.A(0f, -0.9f, 0.4f, 0.8f, 0.7f, -0.3f, -0.7f), KB.A(-0.1f, -0.9f, 0.45f, 0.75f, -0.7f, -0.3f, -0.7f)),
                0.58f, KB.A(0.05f, 0.75f, 0.75f, 1.1f, 1f, 0.3f, -0.2f));

            // The extra hit of mastery: the chain goes round him level, and he leans out against it.
            row[(int)FormSlot.More] = KB.M(
                KB.K(60f, 25f, -6f, 0.12f, 0f, 0.05f, 0.10f, KB.A(0.7f, -0.1f, -0.7f, 1.05f, 0.3f, -0.3f, -1f), KB.A(-0.5f, -0.1f, 0.7f, 0.9f, -0.7f, -0.6f, -0.3f)),
                KB.K(-40f, -30f, -10f, 0.12f, 0.30f, 0.05f, 0.10f, KB.A(-0.2f, -0.12f, 1f, 1.1f, 0.8f, -0.5f, -0.2f), leftBack),
                KB.K(-60f, -30f, -8f, 0.12f, 0.30f, 0.05f, 0.10f, KB.A(-1f, -0.15f, 0f, 1.05f, 0.4f, -0.4f, 0.8f), leftBack),
                0.58f, KB.A(1f, -0.1f, 0.4f, 1.1f, 0.5f, -0.4f, -0.8f));

            // Heavy: the anchor is up and behind him at the top of its circle, then it is dropped on them with all his weight.
            row[(int)FormSlot.Heavy] = KB.M(
                KB.K(25f, 15f, -20f, 0f, 0f, 0.05f, 0.12f, KB.A(0.3f, 1f, -0.5f, 1.05f, 1f, 0.2f, -0.2f), KB.A(-0.4f, 0.1f, 0.8f, 0.8f, -0.7f, -0.6f, -0.3f)),
                KB.K(-8f, -8f, 38f, 0.30f, 0.50f, 0.15f, 0.12f, KB.A(0f, -0.6f, 1f, 1.1f, 0.8f, -0.5f, -0.2f), KB.A(-0.1f, -0.65f, 0.85f, 0.8f, -0.7f, -0.6f, -0.3f)),
                KB.K(-8f, -8f, 34f, 0.32f, 0.50f, 0.15f, 0.12f, KB.A(0f, -0.8f, 0.7f, 1.0f, 0.8f, -0.5f, -0.2f), KB.A(-0.1f, -0.8f, 0.7f, 0.8f, -0.7f, -0.6f, -0.3f)),
                0.55f, KB.A(0.1f, 0.8f, 0.6f, 1.1f, 1f, 0.3f, -0.2f));

            // Charging: the anchor hangs behind the shoulder at the top of the swing and he leans away under it.
            FormKey high = KB.K(40f, 15f, -16f, 0.12f, 0.05f, 0.10f, 0.12f, KB.A(0.6f, 0.8f, -0.6f, 1.05f, 1f, 0.2f, -0.2f), KB.A(-0.2f, 0f, 1f, 0.95f, -0.7f, -0.6f, -0.3f));
            row[(int)FormSlot.Charge] = KB.M(high, high, high, 0.5f);

            // Launcher: the hoist. The fluke goes under them and the whole back straightens.
            row[(int)FormSlot.Launch] = KB.M(
                KB.K(30f, 15f, 26f, 0.26f, 0.05f, 0.10f, 0.10f, KB.A(0.2f, -0.9f, 0.4f, 1.05f, 0.5f, -0.2f, -1f), onChain),
                KB.K(-15f, -20f, -16f, 0f, 0.30f, 0.05f, 0.10f, KB.A(0f, 0.6f, 0.9f, 1.05f, 0.8f, -0.6f, -0.1f), leftBack),
                KB.K(-10f, -15f, -24f, 0f, 0.30f, 0.05f, 0.10f, KB.A(0.1f, 1f, -0.1f, 1.0f, 0.8f, -0.4f, 0.4f), leftBack),
                0.58f, KB.A(0f, -0.4f, 1f, 1.1f, 0.7f, -0.6f, -0.2f));

            // Dash: the anchor is slung round from the side at a run.
            row[(int)FormSlot.Dash] = KB.M(
                KB.K(50f, 25f, 10f, 0.14f, 0.20f, 0.05f, 0.08f, KB.A(1f, -0.2f, -0.5f, 1.05f, 0.3f, -0.3f, -1f), KB.A(-0.2f, -0.2f, 1f, 0.9f, -0.7f, -0.6f, -0.3f)),
                KB.K(-30f, -35f, 10f, 0.16f, 0.85f, 0.15f, 0.08f, KB.A(-0.3f, -0.2f, 1f, 1.1f, 0.8f, -0.5f, -0.2f), leftBack),
                KB.K(-45f, -45f, 8f, 0.16f, 0.85f, 0.15f, 0.08f, KB.A(-1f, -0.3f, 0.2f, 0.9f, 0.4f, -0.4f, 0.8f), leftBack),
                0.5f, KB.A(0.9f, -0.2f, 0.6f, 1.1f, 0.5f, -0.4f, -0.8f));

            // In the air: the anchor is let fall from above the head.
            row[(int)FormSlot.Air] = KB.M(
                KB.K(15f, 10f, -12f, 0f, 0f, 0f, 0.06f, KB.A(0.2f, 1f, -0.2f, 1.05f, 1f, 0.2f, -0.2f), onChain),
                KB.K(-10f, -10f, 30f, 0.05f, 0.20f, 0.15f, 0.06f, KB.A(0f, -0.65f, 0.9f, 1.1f, 0.8f, -0.5f, -0.2f), leftBack),
                KB.K(-10f, -10f, 34f, 0.08f, 0.20f, 0.15f, 0.06f, KB.A(0f, -0.9f, 0.5f, 1.0f, 0.8f, -0.5f, -0.2f), leftBack),
                0.5f, KB.A(0.1f, 0.5f, 0.9f, 1.1f, 1f, 0.3f, -0.2f));

            // The fall out of the air: he comes down on top of the anchor, both hands on it.
            FormKey seaBed = KB.K(0f, 0f, 44f, 0.40f, 0.40f, 0.30f, 0.14f, KB.A(0.05f, -0.9f, 0.5f, 1.05f, 0.8f, -0.4f, -0.3f), KB.A(-0.05f, -0.85f, 0.5f, 0.9f, -0.8f, -0.4f, -0.3f));
            row[(int)FormSlot.Plunge] = KB.M(
                KB.K(10f, 5f, -12f, 0f, 0f, 0f, 0.08f, KB.A(0.15f, 1f, -0.1f, 1.05f, 1f, 0.2f, -0.2f), KB.A(-0.15f, 0.9f, 0f, 0.9f, -1f, 0.2f, -0.2f)),
                seaBed, seaBed, 0.5f);

            // Far move: a throw from the hip, then both hands haul on the chain and he leans back against the catch.
            row[(int)FormSlot.Far] = KB.M(
                KB.K(40f, 20f, 6f, 0.12f, 0f, 0.05f, 0.10f, KB.A(0.3f, -0.7f, -0.5f, 0.7f, 0.3f, 0.2f, -1f), KB.A(-0.1f, -0.2f, 1f, 0.9f, -0.7f, -0.6f, -0.3f)),
                KB.K(-35f, -30f, 16f, 0.12f, 0.50f, 0.05f, 0.10f, KB.A(-0.05f, -0.1f, 1f, 1.1f, 0.8f, -0.5f, -0.2f), leftBack),
                KB.K(15f, 5f, -20f, 0.20f, 0.20f, 0.20f, 0.12f, KB.A(0.1f, -0.5f, 0.9f, 0.6f, 0.7f, -0.6f, -0.4f), KB.A(-0.1f, -0.45f, 1f, 0.85f, -0.7f, -0.6f, -0.3f)),
                0.5f);

            // Special: the anchor is hoisted over the shoulder, elbow forward, back arched under the weight.
            row[(int)FormSlot.Special] = KB.M(
                KB.K(10f, 5f, 16f, 0.16f, 0.05f, 0.05f, 0.10f, KB.A(0.1f, -0.8f, 0.6f, 1.0f, 0.5f, -0.3f, -0.8f), onChain),
                KB.K(15f, 10f, -14f, 0.04f, 0.05f, 0.05f, 0.10f, KB.A(0.25f, 0.7f, -0.5f, 0.6f, 0.4f, 0.2f, 1f), onChain),
                KB.K(15f, 10f, -10f, 0.06f, 0.05f, 0.05f, 0.10f, KB.A(0.25f, 0.6f, -0.5f, 0.6f, 0.4f, 0.2f, 1f), onChain),
                0.5f);

            // The big end of a chain: the whirlpool, low and wide, sitting deep against the pull.
            row[(int)FormSlot.Finish] = KB.M(
                KB.K(65f, 25f, -4f, 0.22f, 0f, 0.10f, 0.14f, KB.A(0.6f, -0.3f, -0.8f, 1.05f, 0.3f, -0.3f, -1f), KB.A(-0.5f, -0.1f, 0.7f, 0.9f, -0.7f, -0.6f, -0.3f)),
                KB.K(-45f, -30f, -12f, 0.22f, 0.40f, 0.10f, 0.14f, KB.A(-0.2f, -0.3f, 1f, 1.1f, 0.8f, -0.5f, -0.2f), leftBack),
                KB.K(-65f, -30f, -10f, 0.22f, 0.40f, 0.10f, 0.14f, KB.A(-1f, -0.3f, -0.1f, 1.05f, 0.4f, -0.4f, 0.8f), leftBack),
                0.55f, KB.A(1f, -0.3f, 0.4f, 1.1f, 0.5f, -0.4f, -0.8f));

            // Counter after a parry: the pendulum again, from a deeper bow.
            row[(int)FormSlot.Counter] = KB.M(
                KB.K(50f, 15f, 28f, 0.20f, 0f, 0.10f, 0.10f, KB.A(0.2f, -0.4f, -1f, 1.05f, 0.3f, 0.3f, -1f), KB.A(-0.1f, -0.3f, 1f, 0.9f, -0.7f, -0.6f, -0.3f)),
                KB.K(-20f, -15f, -12f, 0.12f, 0.60f, 0.10f, 0.10f, KB.A(0f, -0.2f, 1f, 1.1f, 0.8f, -0.5f, -0.2f), leftBack),
                KB.K(-30f, -20f, -22f, 0.08f, 0.60f, 0.10f, 0.10f, KB.A(-0.1f, 0.6f, 0.9f, 1.05f, 0.8f, -0.5f, -0.2f), leftBack),
                0.5f, KB.A(0.12f, -1f, 0.3f, 1.05f, 0.5f, -0.2f, -1f));

            // Out of a roll: the fluke rakes up from the floor on the left.
            row[(int)FormSlot.Roll] = KB.M(
                KB.K(-30f, -20f, 24f, 0.34f, 0.10f, 0.10f, 0.10f, KB.A(-0.5f, -0.9f, 0.3f, 1.05f, 0.4f, -0.4f, 0.8f), leftBack),
                KB.K(15f, 10f, 0f, 0.14f, 0.45f, 0.05f, 0.10f, KB.A(0.1f, -0.25f, 1f, 1.1f, 0.8f, -0.5f, -0.2f), leftBack),
                KB.K(30f, 20f, -12f, 0.10f, 0.45f, 0.05f, 0.10f, KB.A(0.5f, 0.6f, 0.6f, 1.05f, 0.8f, -0.3f, -0.5f), leftBack),
                0.5f, KB.A(-0.2f, -0.8f, 0.9f, 1.1f, 0.6f, -0.6f, 0.2f));
        }
    }
}
