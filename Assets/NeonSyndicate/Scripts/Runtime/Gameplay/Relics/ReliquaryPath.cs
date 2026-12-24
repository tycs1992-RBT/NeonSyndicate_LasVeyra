using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The paved way from the home to the door of the Reliquary: worn slabs with sand between them and a small crystal of
    /// each family in turn at its edge. One mesh of stone and at most eight crystals, nothing solid, nothing that ticks.
    /// </summary>
    internal static class ReliquaryPath
    {
        private const float Step = 1.32f, HalfWidth = 1.45f, Lift = 0.05f, NearHome = 13f;

        /// <summary>Lays the way from the door to the first thing that stands before the home.</summary>
        internal static void Lay(Transform hall, Vector3 home)
        {
            Vector3 door = hall.TransformPoint(new Vector3(0f, 0f, ReliquaryLayout.DoorZ - 2.1f));
            Vector3 way = home - door;
            way.y = 0f;
            float length = way.magnitude - NearHome;
            if (length < 3f) return;
            way.Normalize();
            Vector3 side = new Vector3(way.z, 0f, -way.x);
            float turn = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
            System.Random rnd = new System.Random(77);
            GameObject holder = new GameObject("Way to the Reliquary");
            holder.transform.SetParent(hall, true);
            holder.transform.SetPositionAndRotation(door, Quaternion.identity);
            MeshBuilder stones = new MeshBuilder(1);
            stones.Tile = 2.4f;
            int crystals = 0;
            for (int n = 0; n * Step < length; n++)
            {
                Vector3 p = door + way * (n * Step);
                if (Physics.CheckBox(p + Vector3.up * 1.6f, new Vector3(1.2f, 0.9f, 1.2f), Quaternion.identity, Layers.WorldMask, QueryTriggerInteraction.Ignore)) break;
                float split = Between(rnd, -0.35f, 0.35f);
                Slab(stones, door, p, side, turn, -HalfWidth + Between(rnd, -0.12f, 0.1f), split - 0.05f, rnd);
                Slab(stones, door, p, side, turn, split + 0.05f, HalfWidth + Between(rnd, -0.1f, 0.12f), rnd);
                if (n % 4 == 1 && crystals < 8)
                {
                    float s = crystals % 2 == 0 ? 1f : -1f;
                    Crystal(holder.transform, p + side * (s * (HalfWidth + 0.45f)), crystals % 4, Between(rnd, 0f, 360f));
                    crystals++;
                }
            }
            if (stones.VertexCount == 0) return;
            Mesh mesh = OwnedMeshes.Track(holder, stones.ToMesh("Way to the Reliquary"));
            Material stone = LookKit.Surface("relic_hall", "stone", "pale");
            GameObject go = Shapes.MeshObject("Slabs", mesh, new[] { stone != null ? stone : Mats.Concrete }, holder.transform, false);
            go.transform.localPosition = Vector3.zero;
        }

        private static float Between(System.Random rnd, float a, float b) { return a + (float)rnd.NextDouble() * (b - a); }

        private static void Slab(MeshBuilder m, Vector3 origin, Vector3 p, Vector3 side, float turn, float from, float to, System.Random rnd)
        {
            if (rnd.NextDouble() < 0.07) return;
            Vector3 at = p + side * ((from + to) * 0.5f);
            RaycastHit hit;
            if (!Physics.Raycast(at + Vector3.up * 3f, Vector3.down, out hit, 6f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return;
            Quaternion lie = Quaternion.Euler(Between(rnd, -1.2f, 1.2f), turn + Between(rnd, -2.5f, 2.5f), Between(rnd, -1.2f, 1.2f));
            Vector3 size = new Vector3(to - from, 0.18f, Step - Between(rnd, 0.07f, 0.16f));
            m.Box(0, hit.point - origin + Vector3.up * (Lift - 0.09f + Between(rnd, -0.012f, 0.012f)), size, lie, UVMode.World, 63, origin.y);
        }

        private static void Crystal(Transform parent, Vector3 at, int family, float yaw)
        {
            LookPart part = LookKit.Get("cluster_" + (family * 2 + 1));
            if (part == null || part.Levels.Length == 0) return;
            RaycastHit hit;
            if (!Physics.Raycast(at + Vector3.up * 3f, Vector3.down, out hit, 6f, Layers.WorldMask, QueryTriggerInteraction.Ignore)) return;
            int level = Mathf.Min(1, part.Levels.Length - 1);
            Material crystal = ArtifactLook.Crystal(family);
            Material[] mats = new Material[part.Slots[level].Length];
            for (int i = 0; i < mats.Length; i++) mats[i] = crystal != null ? crystal : Mats.Concrete;
            GameObject go = Shapes.MeshObject("Way crystal", part.Levels[level], mats, parent, false);
            go.transform.SetPositionAndRotation(hit.point - Vector3.up * 0.03f, Quaternion.Euler(0f, yaw, 0f));
            go.transform.localScale = Vector3.one * 0.42f;
        }
    }
}
