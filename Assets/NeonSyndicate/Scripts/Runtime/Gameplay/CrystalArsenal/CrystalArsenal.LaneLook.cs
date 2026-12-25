using UnityEngine;

namespace NeonSyndicate
{
    public sealed partial class CrystalArsenal
    {
        /// <summary>
        /// The practice wall in the new look: weathered masonry on a plinth, a coping, two end piers and a storm crystal on
        /// each. Only drawn; the box that stops shots and people is the one BuildLane made (false: draw that box).
        /// </summary>
        private bool LaneWallLook(Vector3 middle, Quaternion turn, Vector3 size)
        {
            Material stone = LookMats.Masonry();
            if (stone == null) return false;
            MeshBuilder m = new MeshBuilder(2);
            float foot = -size.y * 0.5f, top = size.y * 0.5f, x = size.x * 0.5f;
            m.Box(0, Vector3.zero, size, UVMode.World);
            m.Box(0, new Vector3(0f, foot + 0.48f, 0f), new Vector3(size.x + 0.10f, 0.96f, size.z + 0.26f), UVMode.World);
            m.Box(0, new Vector3(0f, top + 0.08f, 0f), new Vector3(size.x + 0.14f, 0.20f, size.z + 0.24f), UVMode.World);
            for (int s = -1; s <= 1; s += 2)
            {
                m.Box(0, new Vector3(s * x, 0.16f, 0f), new Vector3(0.78f, size.y + 0.32f, size.z + 0.48f), UVMode.World);
                m.Box(0, new Vector3(s * x, top + 0.40f, 0f), new Vector3(0.98f, 0.18f, size.z + 0.68f), UVMode.World);
            }
            // The line to aim along: a thin inlay of storm crystal instead of a tube of light.
            m.Box(1, new Vector3(0f, size.y * 0.18f, -size.z * 0.5f - 0.012f), new Vector3(size.x - 0.9f, 0.07f, 0.03f), UVMode.World);
            GameObject go = new GameObject("Backstop masonry");
            go.transform.SetParent(_laneRoot.transform, false);
            go.transform.SetPositionAndRotation(middle, turn);
            Shapes.MeshObject("Backstop stones", OwnedMeshes.Track(go, m.ToMesh("Backstop stones")), new[] { stone, Mats.Solid(new Color(0.16f, 0.62f, 0.58f), 0.55f) }, go.transform, true);
            for (int s = -1; s <= 1; s += 2)
                LookBuild.Crystal(s < 0 ? "solo_1" : "solo_2", "teal", middle + turn * new Vector3(s * x, top + 0.47f, 0f), 0.95f, 40f * s);
            return true;
        }
    }
}
