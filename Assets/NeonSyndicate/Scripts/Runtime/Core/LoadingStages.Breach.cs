using UnityEngine;

namespace NeonSyndicate
{
    public static partial class LoadingStages
    {
        /// <summary>
        /// A breach at night: a wound of violet light standing in a ruined doorway, the stone a dark outline before its
        /// glow, the broken apse and dead trees to the left under a small moon, and a dark rock close to the eye.
        /// </summary>
        private static void Breach(Transform t)
        {
            // Far layer: the moon, a pale edge of sky, and the ruin beyond the doorway.
            Glow(t, -40f, 36f, 150f, 70f, 70f, 0.45f, 0.58f, 1f, 0.55f);
            Glow(t, -40f, 36f, 149f, 8f, 8f, 0.92f, 0.94f, 1f, 1f);
            Glow(t, 0f, 2f, 151f, 520f, 70f, 0.22f, 0.16f, 0.52f, 0.85f);
            P(t, "broken_apse", "dark", 1, -15f, 0f, 9f, 25f, 1.3f);
            P(t, "dead_1", "dark", 1, -21f, 0f, 3f, 0f, 13f);
            Floor(t, "rock", "dark", 0f, 0f, 0f, 9f, 9f);
            // Middle layer: the light in the air, the tear in front of it, the doorway around it.
            Glow(t, 0f, 5.2f, 1.3f, 14f, 16f, 0.55f, 0.12f, 0.95f, 0.85f);
            T(t, "stage_tear", "void", 0, 0f, 0.1f, 0.3f, 0f, 0f, 0f, 2.25f);
            T(t, "portal_bay", "dark", 0, 0f, -0.2f, 0f, 0f, 0f, 1.6f, 1f);
            P(t, "rock_1", "dark", 0, -4.9f, 0f, -3f, 0f, 2.2f);
            P(t, "rock_3", "dark", 0, 4.6f, 0f, -2f, 80f, 1.6f);
            P(t, "dead_1", "dark", 0, -9.5f, 0f, -5f, 200f, 9f);
            // Front layer: a rock and a dark crystal close to the eye.
            P3(t, "outcrop_1", "dark", 0, -7.0f, 0f, -14f, 0f, 6f, 2.4f, 4f);
            P(t, "cluster_7", "void", 0, 1.9f, 0f, -14.6f, 100f, 2.2f);
            Sun(t, 32f, 150f, 0.45f, 0.55f, 0.95f, 0.80f, true);
            Lamp(t, 0f, 4.5f, -1.8f, 0.70f, 0.25f, 1f, 70f, 22f);
            Lamp(t, 0f, 5f, 2.6f, 0.75f, 0.20f, 1f, 90f, 26f);
            Lamp(t, 1.6f, 1.8f, -13.4f, 0.60f, 0.30f, 1f, 2.5f, 5f);
        }
    }
}
