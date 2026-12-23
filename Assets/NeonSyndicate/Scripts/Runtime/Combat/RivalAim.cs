using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// How two crews aim at each other. A shot at Malik always goes where he stood when the wind-up began, so he can step
    /// aside. Two crews that walk while they fire would never hit each other that way, so between rivals most shots lead
    /// the target and the rest go wide. Engine-free.
    /// </summary>
    public static class RivalAim
    {
        /// <summary>The share of shots between rivals that lead their target.</summary>
        public const float LeadShare = 0.6f;

        /// <summary>The longest flight that is led, in seconds: far targets stay hard to hit.</summary>
        public const float LongestLead = 1.1f;

        /// <summary>Where to aim: at the point the target reaches when the bolt gets there, or well beside it.</summary>
        public static Vector3 Point(Vector3 from, Vector3 chest, Vector3 velocity, float speed, float roll, float side)
        {
            velocity.y = 0f;
            float t = Mathf.Min(LongestLead, (chest - from).magnitude / Mathf.Max(1f, speed));
            // Once more with the time the led point needs.
            t = Mathf.Min(LongestLead, (chest + velocity * t - from).magnitude / Mathf.Max(1f, speed));
            Vector3 led = chest + velocity * t;
            if (roll < LeadShare) return led;
            Vector3 flat = led - from;
            flat.y = 0f;
            Vector3 right = flat.sqrMagnitude < 0.01f ? Vector3.right : new Vector3(flat.z, 0f, -flat.x).normalized;
            float wide = Mathf.Lerp(0.9f, 1.9f, Mathf.Abs(side)) * (side < 0f ? -1f : 1f);
            return led + right * wide;
        }
    }
}
