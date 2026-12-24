using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// How often a person's pose is worked out: every frame close by, every second or third frame far away, where the
    /// difference cannot be seen. A full street costs a third less this way.
    /// </summary>
    public static class PoseRate
    {
        /// <summary>Up to here every frame counts (metres at a normal view).</summary>
        public const float Near = 30f;
        /// <summary>Beyond this every third frame is enough.</summary>
        public const float Far = 65f;

        /// <summary>One pose in so many frames. A zoomed view brings far people close, so it counts as less distance.</summary>
        public static int Every(float sqrDistance, float fieldOfView, bool always)
        {
            if (always || float.IsNaN(sqrDistance)) return 1;
            float zoom = Mathf.Min(1f, Mathf.Tan(Mathf.Clamp(fieldOfView, 4f, 120f) * 0.5f * Mathf.Deg2Rad) / 0.5774f);
            float seen = sqrDistance * zoom * zoom;
            return seen < Near * Near ? 1 : seen < Far * Far ? 2 : 3;
        }

        /// <summary>True in the frames that are this person's turn. Neighbours take turns, so the work spreads evenly.</summary>
        public static bool Turn(int frame, int id, int every)
        {
            return every <= 1 || (frame + (id & 1023)) % every == 0;
        }
    }
}
