using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The plain maths of the old ward round the map: which wall is near, how far the ward has grown there and how much of it
    /// shows. It wakes earlier for someone who comes fast, so a driver sees it in time to brake.
    /// </summary>
    public static class EdgeWardRules
    {
        /// <summary>Metres before the wall where it begins to grow and where it stands whole.</summary>
        public const float Reach = 30f, Full = 6f;
        /// <summary>Seconds of the way ahead that count as already gone.</summary>
        public const float Ahead = 1.1f;
        /// <summary>Metres round the nearest point that show, from the first scale to the whole ward.</summary>
        public const float Small = 4f, Wide = 15f;
        /// <summary>The walls end this high: above the height where flight stops climbing, so nobody leaves the map over them.</summary>
        public const float Top = TravelMath.SoftCeiling + 40f;
        /// <summary>Metres of land that are drawn behind the border (whole ground tiles of 160 m).</summary>
        public const float Apron = 480f;
        /// <summary>Above and below this the player is in a room of another layer (interiors, the Underheart).</summary>
        public const float Highest = 700f, Lowest = -6f;

        /// <summary>The nearest point of the west or east wall (side 0) or of the south or north wall (side 1), and how far it is.</summary>
        public static Vector3 Nearest(Vector3 p, float half, int side, out float distance)
        {
            float v = side == 0 ? p.x : p.z, wall = v < 0f ? -half : half;
            distance = Mathf.Max(0f, half - Mathf.Abs(v));
            float other = Mathf.Clamp(side == 0 ? p.z : p.x, -half, half);
            return side == 0 ? new Vector3(wall, p.y, other) : new Vector3(other, p.y, wall);
        }

        /// <summary>Metres per second towards that wall (0 when it moves away or along it).</summary>
        public static float Towards(Vector3 p, Vector3 speed, int side)
        {
            float v = side == 0 ? p.x : p.z, s = side == 0 ? speed.x : speed.z;
            return Mathf.Max(0f, v < 0f ? -s : s);
        }

        /// <summary>How far the ward has grown: 0 not at all, 1 whole.</summary>
        public static float Show(float distance, float towards)
        {
            float t = Mathf.Clamp01((Reach - (distance - Mathf.Max(0f, towards) * Ahead)) / (Reach - Full));
            return t * t * (3f - 2f * t);
        }

        public static float Radius(float show) { return Mathf.Lerp(Small, Wide, Mathf.Clamp01(show)); }
    }
}
