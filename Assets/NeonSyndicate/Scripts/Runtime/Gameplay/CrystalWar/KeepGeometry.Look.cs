using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The Blender stones a keep wears over its plain walls: merlons, foot and head courses, blind arches, corners.</summary>
    public static partial class KeepGeometry
    {
        private static void MerlonLook(MeshBuilder m, int from, Vector3 foot, Vector3 size)
        {
            m.StandIn(from, "merlon", null, LookStandIn.Frame(foot, 0f, new Vector3(size.x * 0.96f, size.y, size.z * 0.96f)));
        }

        /// <summary>Both faces of a wall run: courses and an arcade of blind arches.</summary>
        private static void WallLook(MeshBuilder m, Vector3 mid, float length, bool alongX)
        {
            float run = length - TowerSize;
            for (int side = -1; side <= 1; side += 2)
            {
                float yaw = alongX ? (side < 0 ? 0f : 180f) : (side < 0 ? 90f : -90f);
                Vector3 face = mid + (alongX ? new Vector3(0f, 0f, side * WallThick * 0.5f) : new Vector3(side * WallThick * 0.5f, 0f, 0f));
                GothicRealmGeometry04OB.WallTrim(m, face, yaw, run, WallHeight, false);
                GothicRealmGeometry04OB.Arcade(m, face, yaw, run, WallHeight);
            }
        }

        /// <summary>The four faces of a tower: courses, corner stones and one tall blind arch each.</summary>
        private static void TowerLook(MeshBuilder m, Vector3 at, float size, float height)
        {
            for (int i = 0; i < 4; i++)
            {
                float yaw = i * 90f;
                Vector3 face = at + QMath.AY(yaw) * new Vector3(0f, 0f, -size * 0.5f);
                GothicRealmGeometry04OB.WallTrim(m, face, yaw, size, height, i % 2 == 0);
                GothicRealmGeometry04OB.Arcade(m, face, yaw, size - 0.9f, height, size);
            }
        }
    }
}
