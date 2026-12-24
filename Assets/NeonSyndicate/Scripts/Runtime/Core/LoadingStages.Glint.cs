using UnityEngine;

namespace NeonSyndicate
{
    public static partial class LoadingStages
    {
        /// <summary>
        /// Glint asleep, curled on a cut crystal in a den of rock: cold light through the gap behind him, the light of his
        /// own heart in the hollow of the curl, a little warmth from the front. In the bright picture his flank has risen.
        /// </summary>
        private static void Glint(Transform t)
        {
            // Far layer: the gap between the rocks with the light of the night behind it.
            Glow(t, 0.55f, 1.0f, 8.5f, 9f, 5.5f, 0.22f, 0.50f, 0.95f, 0.90f);
            P3(t, "outcrop_1", "dark", 0, -3.6f, 0f, 4.6f, 30f, 4.6f, 3.8f, 3.0f);
            P3(t, "outcrop_1", "dark", 1, 4.6f, 0f, 4.2f, 200f, 4.0f, 3.4f, 3.0f);
            P(t, "cluster_7", "violet", 0, 2.0f, 0f, 5.2f, 40f, 1.7f);
            Floor(t, "rock", "dark", 0f, 0f, 6f, 3f, 3f);
            // Middle layer: the bed of crystal and the sleeper.
            P(t, "stage_bed", "amethyst", 0, 0f, 0.44f, 0f, 20f, 1f);
            B(t, "stage_glint", "quartz", 0, 0f, 0.44f, 0f, 0f, -14f, 0f, 1f, 1.012f, 1.05f, 1.012f);
            // Front layer: two dark stones at the lower corners.
            P(t, "rock_3", "dark", 0, -1.30f, 0f, -1.25f, 40f, 0.62f);
            P(t, "rock_5", "dark", 0, 1.50f, 0f, -1.05f, 0f, 0.5f);
            Sun(t, 52f, -30f, 0.70f, 0.78f, 1f, 0.55f, true);
            Lamp(t, 0.7f, 1.2f, 2.2f, 0.35f, 0.62f, 1f, 5f, 7f);
            Lamp(t, -0.06f, 0.64f, -0.30f, 0.35f, 0.85f, 1f, 0.22f, 1.6f);
            Lamp(t, -1.2f, 2.3f, -2.4f, 1f, 0.72f, 0.50f, 1.6f, 6f);
        }
    }
}
