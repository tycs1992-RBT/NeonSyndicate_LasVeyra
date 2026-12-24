using UnityEngine;

namespace NeonSyndicate
{
    public static partial class LoadingStages
    {
        /// <summary>
        /// A crystal gauntlet standing on an anvil: the fire of the forge behind it on the right, a brazier on the left, a cold
        /// shaft of light from above, and a dark crystal on a rock close to the eye.
        /// </summary>
        private static void Forge(Transform t)
        {
            // Far layer: the forge bay, its fire behind the gauntlet.
            P(t, "forge_bay", "dark", 1, -0.4f, 0f, 7.2f, 0f, 1f);
            Glow(t, -0.4f, 1.7f, 5.0f, 4.2f, 4.0f, 1f, 0.34f, 0.05f, 0.90f);
            Floor(t, "stone", "dark", 0f, 0f, 3f, 2f, 2f);
            // Middle layer: the anvil and the gauntlet on it, the hearth and a brazier behind.
            P(t, "prop_hearth", "dark", 0, 2.3f, 0f, 4.2f, 200f, 1.3f);
            P(t, "prop_brazier", "dark", 0, -1.6f, 0f, 3.0f, 0f, 1.2f);
            Glow(t, -0.10f, 1.50f, 0.9f, 1.3f, 1.6f, 1f, 0.46f, 0.10f, 0.30f);
            P(t, "prop_anvil", "dark", 0, 0f, 0f, 0f, 90f, 1f);
            B(t, "stage_gauntlet", "violet", 0, -0.10f, 0.90f, 0.02f, 0f, 16f, 5f, 1.0f, 1f, 1f, 1f);
            // Front layer: a rock with a crystal on it, out of the light.
            P(t, "rock_3", "dark", 0, 0.78f, 0f, -0.92f, 30f, 0.66f);
            P(t, "cluster_1", "ember", 0, 0.74f, 0.55f, -0.90f, 70f, 0.50f);
            Sun(t, 55f, -35f, 0.55f, 0.62f, 1f, 0.30f, true);
            Lamp(t, -0.4f, 1.3f, 5.6f, 1f, 0.45f, 0.12f, 14f, 14f);
            Lamp(t, -1.5f, 2.1f, -1.5f, 0.38f, 0.48f, 0.95f, 4.5f, 6f);
            Lamp(t, -0.10f, 1.36f, -0.40f, 0.70f, 0.35f, 1f, 0.35f, 1.4f);
            Lamp(t, 1.3f, 1.9f, 1.2f, 1f, 0.48f, 0.14f, 2.5f, 5f);
        }
    }
}
