using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What of the standing world need not be drawn from where the eye is (pure, tested offline): small things far away, flat
    /// ground seen edge on, rooms under the ground while the eye is above it, and the shadows of small things at a distance.
    /// Everything it leaves out covers only a few points of light on the screen, so nobody misses it, and the time goes to
    /// the fighters.
    /// </summary>
    public static class LookThriftRules
    {
        public enum Kind { Big, Small, Flat }

        /// <summary>Up to this height a thing is flat (roads, kerbs, paving) or small (signals, benches, weeds), in metres.</summary>
        public const float FlatHeight = 0.6f, SmallHeight = 2.7f;
        /// <summary>From this distance on small things go, and flat ones that are seen edge on.</summary>
        public const float SmallReach = 420f, FlatReach = 420f;
        /// <summary>A room whose ceiling is this deep is under the ground; it is kept this far round the eye (stairs, holes).</summary>
        public const float DeepTop = -1.2f, DeepKept = 70f;

        public static Kind KindOf(Vector3 size)
        {
            return size.y <= FlatHeight ? Kind.Flat : size.y <= SmallHeight ? Kind.Small : Kind.Big;
        }

        /// <summary>How far all this reaches at a quality level: farther with a strong chip.</summary>
        public static float Share(GraphicsPreset preset)
        {
            return preset == GraphicsPreset.Low ? 0.55f : preset == GraphicsPreset.Medium ? 0.75f : preset == GraphicsPreset.High ? 1f : 1.7f;
        }

        /// <summary>
        /// How far a kind is drawn. Flat ground is hidden only while the eye is near its own level: from 30 m up a road is a
        /// line one follows to the horizon.
        /// </summary>
        public static float Reach(Kind kind, float eyeAbove, float share)
        {
            if (kind == Kind.Big) return float.MaxValue;
            if (kind == Kind.Small) return SmallReach * share;
            return (FlatReach + 32f * Mathf.Max(0f, eyeAbove - 4f)) * share;
        }

        /// <summary>
        /// Whether a thing is drawn now. A thing that is drawn stays a little longer than one that is not comes back, so
        /// nothing flickers at the edge.
        /// </summary>
        public static bool Drawn(Kind kind, float distance, float eyeAbove, float top, float eyeHeight, float share, bool drawn)
        {
            if (top < DeepTop && eyeHeight > 0.4f) return distance < (drawn ? DeepKept * 1.08f : DeepKept);
            float reach = Reach(kind, eyeAbove, share);
            return distance < (drawn ? reach * 1.05f : reach);
        }

        /// <summary>How far a thing casts a shadow: a satchel only near by, a bench down the street, a house always.</summary>
        public static float ShadowReach(Vector3 size)
        {
            float most = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
            return most < 0.7f ? 35f : most < 1.6f ? 70f : most < 3.2f ? 120f : float.MaxValue;
        }

        /// <summary>The distance from a point to a box, 0 inside it.</summary>
        public static float Distance(Vector3 p, Vector3 min, Vector3 max)
        {
            float x = Mathf.Max(0f, Mathf.Max(min.x - p.x, p.x - max.x)), y = Mathf.Max(0f, Mathf.Max(min.y - p.y, p.y - max.y)), z = Mathf.Max(0f, Mathf.Max(min.z - p.z, p.z - max.z));
            return Mathf.Sqrt(x * x + y * y + z * z);
        }
    }
}
