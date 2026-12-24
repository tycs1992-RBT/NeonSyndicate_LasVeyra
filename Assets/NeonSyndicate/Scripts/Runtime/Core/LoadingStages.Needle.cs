using UnityEngine;

namespace NeonSyndicate
{
    public static partial class LoadingStages
    {
        /// <summary>
        /// The Dawnneedle over the roofs at dawn: the white giant in the right third before the rising light, a sea of
        /// gables and pinnacles under it, and one dark roof and pinnacle close to the eye.
        /// </summary>
        private static void Needle(Transform t)
        {
            // Far layer: the light of the morning, the hills, the needle and the crystals at its foot.
            Glow(t, -90f, 170f, 430f, 900f, 420f, 0.62f, 0.24f, 0.52f, 0.60f);
            Glow(t, 40f, 20f, 425f, 1000f, 230f, 1f, 0.44f, 0.20f, 1f);
            Glow(t, 47f, 46f, 420f, 230f, 300f, 1f, 0.76f, 0.40f, 0.85f);
            P3(t, "outcrop_1", "dark", 1, -130f, -10f, 310f, 30f, 150f, 44f, 70f);
            P3(t, "outcrop_1", "dark", 1, 170f, -10f, 330f, 200f, 170f, 38f, 70f);
            P3(t, "landmark_dawnneedle", "dawn", 0, 47f, -6f, 260f, 20f, 250f, 108f, 250f);
            P(t, "cluster_5", "dawn", 1, 16f, -4f, 246f, 60f, 34f);
            P(t, "cluster_7", "dawn", 1, 80f, -4f, 250f, 130f, 26f);
            // Middle layer: the gables and pinnacles of the town, their ridges just under the eye.
            P(t, "open_roof", "dark", 1, -34f, -4f, 64f, 0f, 3.2f);
            P(t, "open_roof", "dark", 1, 44f, -6f, 70f, 0f, 3.4f);
            P(t, "open_roof", "dark", 1, 6f, -7f, 56f, 0f, 3.2f);
            P(t, "open_roof", "dark", 1, -64f, -6f, 80f, 90f, 3.4f);
            P(t, "flying_buttress", "dark", 1, 26f, 0f, 44f, 0f, 2.8f);
            P(t, "flying_buttress", "dark", 1, -16f, 0f, 40f, 180f, 3.1f);
            P(t, "flying_buttress", "dark", 1, 62f, 0f, 76f, 0f, 3.4f);
            P(t, "flying_buttress", "dark", 1, -50f, 0f, 60f, 180f, 3.0f);
            P(t, "open_roof", "dark", 0, -20f, 1f, 6f, 0f, 2.2f);
            P(t, "open_roof", "dark", 0, 2f, -3f, 14f, 0f, 2.6f);
            P(t, "open_roof", "dark", 0, 23f, -1f, 2f, 0f, 2.3f);
            P(t, "flying_buttress", "dark", 1, 12.5f, 0f, 8f, 0f, 2.2f);
            // Front layer: a gable and a pinnacle close by, in the shade.
            P(t, "open_roof", "dark", 0, 13f, 6f, -34f, 0f, 1.7f);
            P(t, "open_roof", "dark", 0, -13f, 7f, -36f, 0f, 1.6f);
            P(t, "flying_buttress", "dark", 0, -4.5f, 6f, -36f, 0f, 2f);
            Sun(t, 7f, 190f, 1f, 0.66f, 0.40f, 1.25f, true);
            Sun(t, 35f, 20f, 0.50f, 0.55f, 0.85f, 0.30f, false);
            Lamp(t, -5.5f, 15f, -39f, 1f, 0.62f, 0.30f, 22f, 14f);
            Lamp(t, 47f, 30f, 232f, 1f, 0.82f, 0.62f, 700f, 120f);
        }
    }
}
