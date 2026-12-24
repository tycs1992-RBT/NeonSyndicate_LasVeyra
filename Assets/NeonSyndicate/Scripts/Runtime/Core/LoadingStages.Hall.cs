using UnityEngine;

namespace NeonSyndicate
{
    public static partial class LoadingStages
    {
        /// <summary>
        /// The hall: doorways one behind the other with vaults between, seen a little from the side, so the great crystal
        /// stands in the right third. Dark doorpost and family crystals in front, the violet heart in the middle, a rose of
        /// stone before warm light at the far end.
        /// </summary>
        private static void Hall(Transform t)
        {
            // Far layer: the end of the hall, a rose of stone before the warm light.
            Glow(t, 0f, 7f, 38f, 34f, 28f, 1f, 0.52f, 0.22f, 1f);
            P(t, "gable_rose", "dark", 1, 0f, 1.5f, 36.5f, 0f, 9f);
            P(t, "portal_bay", "dark", 2, 0f, 0f, 27f, 0f, 1f);
            P(t, "portal_bay", "dark", 1, 0f, 0f, 18f, 0f, 1f);
            P(t, "portal_bay", "dark", 1, 0f, 0f, 9f, 0f, 1f);
            P3(t, "ribbed_vault", "dark", 1, 0f, 0f, 22.5f, 0f, 1f, 1f, 1.8f);
            P3(t, "ribbed_vault", "dark", 1, 0f, 0f, 13.5f, 0f, 1f, 1f, 1.8f);
            P3(t, "ribbed_vault", "dark", 1, 0f, 0f, 4.5f, 0f, 1f, 1f, 1.8f);
            Floor(t, "stone", "dark", 0f, 0f, 14f, 6f, 8f);
            // The rock the hall is cut into closes the picture on both sides.
            P3(t, "outcrop_1", "dark", 1, -15.5f, -1f, 3f, 20f, 15f, 19f, 22f);
            P3(t, "outcrop_1", "dark", 1, 14.5f, -1f, 6f, 200f, 13f, 19f, 22f);
            // Middle layer: the great crystal with light in the air behind it, and its children of the bright families.
            Glow(t, 0.2f, 4.8f, 14.5f, 15f, 15f, 0.50f, 0.20f, 0.95f, 0.70f);
            P(t, "cluster_9", "violet", 0, 0.4f, 0f, 12f, 24f, 10f);
            P(t, "cluster_3", "storm", 1, -3.4f, 0f, 8.6f, 80f, 2.2f);
            P(t, "cluster_7", "glass", 1, 3.6f, 0f, 8.9f, 200f, 2.5f);
            // Front layer: the nearest doorway, and dark crystals in its shade.
            P(t, "portal_bay", "dark", 0, 0f, 0f, 0f, 0f, 1f);
            P(t, "cluster_2", "void", 1, -7.0f, 0f, -5.4f, 140f, 3.4f);
            P(t, "cluster_1", "ember", 1, -5.0f, 0f, -7.4f, 20f, 1.9f);
            P(t, "cluster_7", "void", 1, 4.6f, 0f, -2.6f, 60f, 3.0f);
            Sun(t, 38f, 28f, 0.62f, 0.70f, 1f, 0.22f, true);
            Lamp(t, 0f, 5.2f, 6.4f, 0.70f, 0.44f, 1f, 110f, 22f);
            Lamp(t, 0f, 6f, 30f, 1f, 0.66f, 0.38f, 110f, 30f);
            Lamp(t, -5.4f, 1.6f, -8.6f, 1f, 0.45f, 0.16f, 2.5f, 6f);
            Lamp(t, 0f, 9f, 3f, 0.50f, 0.36f, 1f, 12f, 16f);
        }
    }
}
