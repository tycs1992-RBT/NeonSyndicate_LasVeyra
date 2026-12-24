using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Keeps a pet out of the player's picture (pure, tested): how high a flying pet hovers while Malik aims or fights, and how
    /// far a body dissolves that still hangs between the camera and what the player looks at.
    /// </summary>
    public static class CompanionViewRules
    {
        /// <summary>The most a body dissolves: a shimmer of it always stays.</summary>
        public const float Most = 0.88f;
        /// <summary>Where a flying pet hovers in a fight: above the upper edge of the picture.</summary>
        public const float FightHover = 3.6f;

        /// <summary>The hover height for now. In a fight, or while Malik aims, a flyer climbs out of the picture.</summary>
        public static float Hover(float usual, bool busy) { return busy ? Mathf.Max(usual, FightHover) : usual; }

        /// <summary>How far the body reaches sideways: wings for a flyer, the shoulders for a walker.</summary>
        public static float Span(float bodyRadius, bool wings) { return wings ? Mathf.Max(1.1f, bodyRadius * 2.6f) : Mathf.Max(0.3f, bodyRadius); }

        /// <summary>0 = solid, Most = a shimmer. A body dissolves when it is nearer than the player (or the fight) and covers the middle of the picture.</summary>
        public static float Fade(Vector3 camera, Vector3 look, Vector3 player, Vector3 body, float span, bool busy)
        {
            Vector3 to = body - camera;
            float far = to.magnitude;
            if (far < 0.05f) return Most;
            float ahead = Vector3.Dot(to, look.normalized);
            if (ahead < -span) return 0f;
            float reach = Vector3.Distance(camera, player) + (busy ? 2.2f : 0.3f);
            if (far > reach + span) return 0f;
            if (far < span * 0.8f) return Most;
            float middle = Mathf.Acos(Mathf.Clamp(ahead / far, -1f, 1f)) * Mathf.Rad2Deg, half = Mathf.Atan2(span, far) * Mathf.Rad2Deg;
            float cone = busy ? 18f : 6f;
            float over = Mathf.InverseLerp(cone + 9f, cone, middle - half), near = Mathf.InverseLerp(reach + span, reach, far);
            return Most * over * near;
        }
    }
}
