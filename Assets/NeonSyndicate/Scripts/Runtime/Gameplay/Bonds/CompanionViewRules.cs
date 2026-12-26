using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Keeps a pet out of the player's picture (pure, tested): how high a flying pet hovers while Malik aims or fights, and the
    /// window a body opens that comes between the camera and Malik or the enemy he fights. Only the part of the body that
    /// covers them vanishes, so even a great beast stays whole and nobody is ever hidden behind it.
    /// </summary>
    public static class CompanionViewRules
    {
        /// <summary>The most a grain of the body vanishes: a shimmer of it always stays.</summary>
        public const float Most = 0.94f;
        /// <summary>Where a flying pet hovers in a fight: above the upper edge of the picture.</summary>
        public const float FightHover = 3.6f;
        /// <summary>How wide the window is round Malik and round the enemy he fights, in metres where they stand.</summary>
        public const float HeroWindow = 1.2f, FoeWindow = 0.95f;

        /// <summary>The hover height for now. In a fight, or while Malik aims, a flyer climbs out of the picture.</summary>
        public static float Hover(float usual, bool busy) { return busy ? Mathf.Max(usual, FightHover) : usual; }

        /// <summary>
        /// How much of the body vanishes at this point of it: 0 is solid, Most a shimmer. "Keep" is what has to stay in view. The
        /// shader of the bodies does the same for every grain (LookNear in NeonCharacterURP.shader): change both together.
        /// </summary>
        public static float Gone(Vector3 camera, Vector3 keep, float window, Vector3 at)
        {
            Vector3 to = keep - camera, way = at - camera;
            float far = Mathf.Max(to.magnitude, 0.01f), along = Vector3.Dot(way, to / far);
            float off = (way - to * (along / far)).magnitude, wide = window * Mathf.Clamp01(along / far) + 0.25f;
            float cover = window > 0f ? Mathf.Clamp01((wide * 1.3f - off) / (wide * 0.45f)) * Mathf.Clamp01((far - 0.35f - along) * 1.6f) : 0f;
            // Right before the lens nothing of it is left.
            float lens = Mathf.Clamp01((2.2f - way.magnitude) * 1.2f);
            return Most * Mathf.Max(cover, lens);
        }
    }
}
