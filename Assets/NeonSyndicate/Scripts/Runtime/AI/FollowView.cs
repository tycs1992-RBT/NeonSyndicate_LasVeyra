using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Keeps the picture free: tells a friend who follows the player that they stand between the camera and him, and where to
    /// step. Plain maths on the ground plane, no engine calls.
    /// </summary>
    public static class FollowView
    {
        /// <summary>How far from the line of sight a body has to be, in metres.</summary>
        public const float Clear = 1.25f;
        /// <summary>How far beside the player the free place is, in metres.</summary>
        public const float Beside = 2f;

        /// <summary>True when "me" hides the player from the camera; aside is the place next to him on the nearer side.</summary>
        public static bool InTheWay(Vector3 camera, Vector3 player, Vector3 me, out Vector3 aside)
        {
            aside = me;
            float ax = player.x - camera.x, az = player.z - camera.z;
            float length = Mathf.Sqrt(ax * ax + az * az);
            // First person, and the wide shots of scenes, need nobody to move.
            if (length < 1.2f || length > 10f) return false;
            ax /= length;
            az /= length;
            float mx = me.x - camera.x, mz = me.z - camera.z;
            float along = mx * ax + mz * az;
            if (along < -0.5f || along > length - 0.35f) return false;
            float side = mx * az - mz * ax;
            if (Mathf.Abs(side) > Clear) return false;
            float way = side >= 0f ? Beside : -Beside;
            aside = new Vector3(player.x + az * way, me.y, player.z - ax * way);
            return true;
        }
    }
}
