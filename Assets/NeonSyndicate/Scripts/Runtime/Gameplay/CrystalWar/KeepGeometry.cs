using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>A solid box of a keep in its own frame (the gate faces local -z), for a World-layer collider.</summary>
    public struct KeepSolid
    {
        public Vector3 Center;
        public Vector3 Size;
        public string Label;

        public KeepSolid(Vector3 center, Vector3 size, string label)
        {
            Center = center;
            Size = size;
            Label = label;
        }
    }

    /// <summary>A Citadel kit piece placed in a keep: its model, its surface role, where, which way and how big.</summary>
    public struct KeepKitPart
    {
        public string Model;
        public string Role;
        public Vector3 Position;
        public float Yaw;
        public Vector3 Scale;
    }

    /// <summary>Everything a keep is made of, in its own frame: solids, kit pieces and the points the siege uses.</summary>
    public sealed class KeepPlan
    {
        public readonly List<KeepSolid> Solids = new List<KeepSolid>();
        public readonly List<KeepKitPart> Kit = new List<KeepKitPart>();
        /// <summary>Banner kit pieces (index into Kit), recoloured when the keep changes hands.</summary>
        public readonly List<int> Banners = new List<int>();
        public readonly List<Vector3> Pylons = new List<Vector3>();
        public readonly List<Vector3> TurretMounts = new List<Vector3>();
        /// <summary>Where the garrison stands (inside the walls, facing the gate).</summary>
        public readonly List<Vector3> Posts = new List<Vector3>();
        /// <summary>Where waves come in: the gate and the four corners (as if over the walls).</summary>
        public readonly List<Vector3> Doors = new List<Vector3>();
        public Vector3 Gate;
        public Vector3 Captain;
    }

    /// <summary>
    /// The shape of a Heartshard keep, built in code like the rest of the game: a crenellated curtain wall with four corner
    /// towers and a gate between two taller gate towers, a flagstone court, the Heartshard on its plinth inside a ward
    /// dome fed by three or four pylons, and the shard ring where the siphon happens. Engine-free: the plan and the meshes
    /// (MeshBuilder) are made from numbers only, so their triangle and collider counts are tested offline. The keep's own
    /// frame has the gate at local -z; KeepView turns it to face the city.
    /// </summary>
    public static partial class KeepGeometry
    {
        // Shell submeshes.
        public const int Stone = 0, Trim = 1, Floor = 2, Dark = 3, ShellMats = 4;

        /// <summary>Half the side of the curtain wall (its centre line) and the wall's height and thickness (metres).</summary>
        public const float Half = 20f;
        public const float WallHeight = 4.6f;
        public const float WallThick = 1.2f;
        public const float TowerSize = 4f;
        public const float TowerHeight = 7.2f;
        public const float GateHalfWidth = 3.2f;
        public const float GateTowerSize = 3.2f;
        public const float GateTowerHeight = 8.4f;
        public const float FloorTop = 0.16f;
        /// <summary>The ward dome over the Heartshard, the shard ring inside it, and the circle the pylons stand on.</summary>
        public const float DomeRadius = 8.5f;
        public const float RingRadius = 5.4f;
        public const float PylonRadius = 13.5f;
        public const float PylonHeight = 4.4f;
        /// <summary>Height of the glowing weak point on a pylon, and how close a hit must land to count as a weak hit.</summary>
        public const float WeakPointHeight = 2.7f;
        public const float WeakPointRadius = 0.55f;
        public const float HeartTop = 4.8f;
        public const float CoreHeight = 5.8f;

        /// <summary>The keep's plan: its solids, kit pieces, pylons (3 or 4), turret mounts, posts and doors.</summary>
        public static KeepPlan Plan(int pylons, int turrets)
        {
            KeepPlan p = new KeepPlan();
            float h = Half, t = WallThick, wh = WallHeight;
            // Curtain wall: back and sides whole, the front split by the gate.
            p.Solids.Add(new KeepSolid(new Vector3(0f, wh * 0.5f, h), new Vector3(2f * h + t, wh, t), "back wall"));
            p.Solids.Add(new KeepSolid(new Vector3(-h, wh * 0.5f, 0f), new Vector3(t, wh, 2f * h + t), "west wall"));
            p.Solids.Add(new KeepSolid(new Vector3(h, wh * 0.5f, 0f), new Vector3(t, wh, 2f * h + t), "east wall"));
            float frontLen = h - GateHalfWidth - GateTowerSize;
            for (int s = -1; s <= 1; s += 2)
                p.Solids.Add(new KeepSolid(new Vector3(s * (h - frontLen * 0.5f), wh * 0.5f, -h), new Vector3(frontLen + t, wh, t), "front wall"));
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                    p.Solids.Add(new KeepSolid(new Vector3(x * h, TowerHeight * 0.5f, z * h), new Vector3(TowerSize, TowerHeight, TowerSize), "corner tower"));
            float gx = GateHalfWidth + GateTowerSize * 0.5f;
            for (int s = -1; s <= 1; s += 2)
                p.Solids.Add(new KeepSolid(new Vector3(s * gx, GateTowerHeight * 0.5f, -h), new Vector3(GateTowerSize, GateTowerHeight, GateTowerSize), "gate tower"));
            // The lintel over the gate (the opening below stays clear).
            p.Solids.Add(new KeepSolid(new Vector3(0f, wh + 0.6f, -h), new Vector3(2f * GateHalfWidth, 1.2f, t), "gate lintel"));
            p.Solids.Add(new KeepSolid(new Vector3(0f, FloorTop * 0.5f - 0.04f, 0f), new Vector3(2f * h - t, FloorTop + 0.08f, 2f * h - t), "court floor"));
            p.Solids.Add(new KeepSolid(new Vector3(0f, 0.45f, 0f), new Vector3(3.6f, 0.9f, 3.6f), "Heartshard plinth"));

            // Citadel kit pieces: the gate arch, buttress fins on the outer walls, lancets on the gate towers, banners.
            Add(p, "arch", "trim", new Vector3(0f, FloorTop, -h - 0.05f), 0f, new Vector3(GateHalfWidth, 1.8f, 0.9f));
            for (int s = -1; s <= 1; s += 2)
            {
                Add(p, "lancet", "trim", new Vector3(s * gx, 5.2f, -h - GateTowerSize * 0.5f - 0.04f), 0f, new Vector3(0.9f, 1.1f, 1f));
                Add(p, "fin", "stone", new Vector3(s * (h + t * 0.5f), 0f, -7f), s * 90f, new Vector3(1.1f, 1.2f, 1.1f));
                Add(p, "fin", "stone", new Vector3(s * (h + t * 0.5f), 0f, 7f), s * 90f, new Vector3(1.1f, 1.2f, 1.1f));
                Add(p, "fin", "stone", new Vector3(s * 7f, 0f, h + t * 0.5f), 0f, new Vector3(1.1f, 1.2f, 1.1f));
            }
            Add(p, "plinth", "stone", new Vector3(0f, 0.9f, 0f), 0f, new Vector3(1.7f, 1.2f, 1.7f));
            for (int s = -1; s <= 1; s += 2)
                Banner(p, new Vector3(s * gx, GateTowerHeight - 0.8f, -h - GateTowerSize * 0.5f - 0.1f), 0f, 1.3f);
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                    Banner(p, new Vector3(x * (h + TowerSize * 0.5f + 0.1f), TowerHeight - 0.9f, z * h), x * 90f, 1f);

            // The ward: pylons on a circle around the dome, the first one nearest the gate.
            int n = pylons < 3 ? 3 : (pylons > 4 ? 4 : pylons);
            for (int i = 0; i < n; i++)
            {
                float a = (180f + 180f / n + i * 360f / n) * Mathf.Deg2Rad;
                p.Pylons.Add(new Vector3(Mathf.Sin(a) * PylonRadius, FloorTop, Mathf.Cos(a) * PylonRadius));
            }
            // Turrets on the corner towers (front ones first), then on the gate towers.
            Vector3[] mounts = { new Vector3(-h, TowerHeight, -h), new Vector3(h, TowerHeight, -h), new Vector3(-h, TowerHeight, h), new Vector3(h, TowerHeight, h) };
            for (int i = 0; i < turrets && i < mounts.Length; i++) p.TurretMounts.Add(mounts[i]);
            // The garrison holds the court in two lines; the captain stands before the dome.
            for (int i = 0; i < 12; i++)
            {
                float x = -12f + (i % 6) * 4.8f;
                float z = i < 6 ? -10f : 11f;
                p.Posts.Add(new Vector3(x, FloorTop, z));
            }
            p.Captain = new Vector3(0f, FloorTop, -DomeRadius - 2.5f);
            p.Gate = new Vector3(0f, FloorTop, -h + 2.5f);
            p.Doors.Add(p.Gate);
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                    p.Doors.Add(new Vector3(x * (h - 3.5f), FloorTop, z * (h - 3.5f)));
            return p;
        }

        /// <summary>The walls, towers, crenellations and flagstones (submeshes Stone, Trim, Floor, Dark).</summary>
        public static void BuildShell(MeshBuilder m)
        {
            float h = Half, t = WallThick, wh = WallHeight;
            Quaternion id = QMath.Identity;
            float frontLen = h - GateHalfWidth - GateTowerSize;
            // Walls, with a trim course along the top of both faces.
            WallRun(m, new Vector3(-h, 0f, h), new Vector3(h, 0f, h), true);
            WallRun(m, new Vector3(-h, 0f, -h), new Vector3(-h, 0f, h), false);
            WallRun(m, new Vector3(h, 0f, -h), new Vector3(h, 0f, h), false);
            WallRun(m, new Vector3(-h, 0f, -h), new Vector3(-h + frontLen, 0f, -h), true);
            WallRun(m, new Vector3(h - frontLen, 0f, -h), new Vector3(h, 0f, -h), true);
            // Corner and gate towers with a projecting crown course and merlons.
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                    Tower(m, new Vector3(x * h, 0f, z * h), TowerSize, TowerHeight);
            float gx = GateHalfWidth + GateTowerSize * 0.5f;
            for (int s = -1; s <= 1; s += 2) Tower(m, new Vector3(s * gx, 0f, -h), GateTowerSize, GateTowerHeight);
            // Lintel over the gate.
            m.Box(Stone, new Vector3(0f, wh + 0.6f, -h), new Vector3(2f * GateHalfWidth, 1.2f, t), id, UVMode.World);
            m.Box(Trim, new Vector3(0f, wh + 1.25f, -h), new Vector3(2f * GateHalfWidth + 0.3f, 0.12f, t + 0.3f), id, UVMode.World);
            // Flagstones: a grid of slightly uneven slabs with narrow joints; the same stone lies under them, so a joint is shade and not a black line.
            m.Box(Floor, new Vector3(0f, 0.05f, 0f), new Vector3(2f * h - t, 0.1f, 2f * h - t), id, UVMode.World, 4);
            const int slabs = 12;
            float cell = (2f * h - t) / slabs;
            for (int i = 0; i < slabs; i++)
                for (int j = 0; j < slabs; j++)
                {
                    float x = -h + t * 0.5f + cell * (i + 0.5f), z = -h + t * 0.5f + cell * (j + 0.5f);
                    float lift = 0.01f * ((i * 7 + j * 13) % 5);
                    m.Box(Floor, new Vector3(x, 0.11f + lift * 0.5f, z), new Vector3(cell - 0.03f, 0.1f + lift, cell - 0.03f), id, UVMode.World, 4 | 1 | 2 | 16 | 32);
                }
            // The Heartshard plinth (stone drum with a trim lip) under the kit plinth.
            m.Cylinder(Stone, new Vector3(0f, 0f, 0f), 2.1f, 1.9f, 0.9f, 16, id, true, UVMode.World);
            m.Cylinder(Trim, new Vector3(0f, 0.86f, 0f), 2.2f, 2.2f, 0.08f, 16, id, true, UVMode.World);
        }

        /// <summary>The Heartshard: a tall central shard ringed by smaller ones, shaped by family (submesh 0).</summary>
        public static void BuildHeartshard(MeshBuilder m, WarFamily family, int seed)
        {
            WarRandom r = new WarRandom(seed);
            float baseY = 1.0f;
            float tall = family == WarFamily.Storm ? 3.9f : (family == WarFamily.Void ? 3.1f : 3.5f);
            float thick = family == WarFamily.Storm ? 0.42f : (family == WarFamily.Void ? 0.7f : 0.55f);
            Shard(m, new Vector3(0f, baseY, 0f), thick, tall, 0f, 0f, 8);
            // Two layers round the heart: a close ring of tall shards, then a wider ring of short ones leaning out.
            int ring = family == WarFamily.Storm ? 9 : (family == WarFamily.Void ? 5 : 7);
            int outer = family == WarFamily.Storm ? 12 : (family == WarFamily.Void ? 7 : 10);
            for (int layer = 0; layer < 2; layer++)
            {
                int count = layer == 0 ? ring : outer;
                for (int i = 0; i < count; i++)
                {
                    float a = (i + (layer == 0 ? 0f : 0.5f) + r.Range(0f, 0.4f)) * 360f / count;
                    float d = layer == 0 ? (family == WarFamily.Void ? 1.1f : 0.85f) : (family == WarFamily.Void ? 1.75f : 1.55f);
                    float rad = a * Mathf.Deg2Rad;
                    Vector3 at = new Vector3(Mathf.Sin(rad) * d, baseY, Mathf.Cos(rad) * d);
                    float lean = family == WarFamily.Storm ? r.Range(6f, 14f) + layer * 10f : r.Range(14f, 30f) + layer * 14f;
                    float size = layer == 0 ? r.Range(0.35f, 0.62f) : r.Range(0.18f, 0.32f);
                    Shard(m, at, thick * (layer == 0 ? r.Range(0.45f, 0.7f) : r.Range(0.3f, 0.45f)), tall * size, a, lean, family == WarFamily.Void ? 4 : 6);
                }
            }
        }

        /// <summary>The floating core above the Heartshard (it turns slowly at run time).</summary>
        public static void BuildCore(MeshBuilder m, WarFamily family)
        {
            float s = family == WarFamily.Void ? 0.95f : 0.75f;
            // An octahedron: six points, eight faces.
            Vector3 top = new Vector3(0f, s * 1.4f, 0f), bottom = new Vector3(0f, -s * 1.4f, 0f);
            Vector3[] eq = { new Vector3(s, 0f, 0f), new Vector3(0f, 0f, s), new Vector3(-s, 0f, 0f), new Vector3(0f, 0f, -s) };
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = eq[i], b = eq[(i + 1) % 4];
                Facet(m, 0, top, b, a);
                Facet(m, 0, bottom, a, b);
            }
        }

        /// <summary>A ward pylon: a stone base and a tapering crystal obelisk (submesh 0 stone, 1 crystal).</summary>
        public static void BuildPylon(MeshBuilder m)
        {
            Quaternion id = QMath.Identity;
            m.Box(0, new Vector3(0f, 0.35f, 0f), new Vector3(1.6f, 0.7f, 1.6f), id, UVMode.World);
            m.Box(0, new Vector3(0f, 0.76f, 0f), new Vector3(1.2f, 0.12f, 1.2f), id, UVMode.World);
            m.Cylinder(1, new Vector3(0f, 0.82f, 0f), 0.48f, 0.12f, PylonHeight - 0.82f, 4, QMath.AY(45f), true, UVMode.World);
        }

        /// <summary>The glowing weak point on a pylon (on its outer face, where the player comes from).</summary>
        public static void BuildWeakPoint(MeshBuilder m)
        {
            m.Sphere(0, Vector3.zero, new Vector3(0.36f, 0.36f, 0.36f), 6, 10, QMath.Identity);
        }

        /// <summary>The ward dome (a sphere whose lower half is under the court).</summary>
        public static void BuildDome(MeshBuilder m)
        {
            m.Sphere(0, Vector3.zero, new Vector3(DomeRadius, DomeRadius, DomeRadius), 12, 28, QMath.Identity);
        }

        /// <summary>The shard ring: a thin glowing band on the court around the Heartshard.</summary>
        public static void BuildRing(MeshBuilder m)
        {
            const int n = 48;
            float r0 = RingRadius - 0.22f, r1 = RingRadius + 0.22f, y = FloorTop + 0.03f;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n, b = (i + 1) * Mathf.PI * 2f / n;
                Vector3 p0 = new Vector3(Mathf.Sin(a) * r0, y, Mathf.Cos(a) * r0), p1 = new Vector3(Mathf.Sin(a) * r1, y, Mathf.Cos(a) * r1);
                Vector3 q0 = new Vector3(Mathf.Sin(b) * r0, y, Mathf.Cos(b) * r0), q1 = new Vector3(Mathf.Sin(b) * r1, y, Mathf.Cos(b) * r1);
                Facet(m, 0, p0, p1, q1);
                Facet(m, 0, p0, q1, q0);
            }
        }

        /// <summary>A claimed keep's beacon: a tall thin column of light.</summary>
        public static void BuildBeacon(MeshBuilder m, float height)
        {
            m.Cylinder(0, Vector3.zero, 0.32f, 0.18f, height, 8, QMath.Identity, false, UVMode.Unit);
        }

        /// <summary>A rebuilding keep's scaffold around the Heartshard plinth (submesh 0).</summary>
        public static void BuildScaffold(MeshBuilder m)
        {
            Quaternion id = QMath.Identity;
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                    m.Box(0, new Vector3(x * 2.6f, 2.2f, z * 2.6f), new Vector3(0.18f, 4.4f, 0.18f), id, UVMode.World);
            for (int level = 1; level <= 2; level++)
            {
                float y = level * 1.9f;
                m.Box(0, new Vector3(0f, y, 2.6f), new Vector3(5.4f, 0.14f, 0.5f), id, UVMode.World);
                m.Box(0, new Vector3(0f, y, -2.6f), new Vector3(5.4f, 0.14f, 0.5f), id, UVMode.World);
                m.Box(0, new Vector3(2.6f, y, 0f), new Vector3(0.5f, 0.14f, 5.4f), id, UVMode.World);
                m.Box(0, new Vector3(-2.6f, y, 0f), new Vector3(0.5f, 0.14f, 5.4f), id, UVMode.World);
            }
        }

        /// <summary>Broken shard pieces lying on the plinth and the court after a Shatter.</summary>
        public static void BuildRubble(MeshBuilder m, int seed)
        {
            WarRandom r = new WarRandom(seed);
            for (int i = 0; i < 9; i++)
            {
                float a = r.Range(0f, 360f), d = r.Range(0.6f, 4.2f), rad = a * Mathf.Deg2Rad;
                Vector3 at = new Vector3(Mathf.Sin(rad) * d, i < 3 ? 1.0f : FloorTop, Mathf.Cos(rad) * d);
                Shard(m, at, r.Range(0.12f, 0.3f), r.Range(0.4f, 1.1f), a, r.Range(55f, 85f), 4);
            }
        }

        // ================================================================== helpers

        private static void Add(KeepPlan p, string model, string role, Vector3 at, float yaw, Vector3 scale)
        {
            p.Kit.Add(new KeepKitPart { Model = model, Role = role, Position = at, Yaw = yaw, Scale = scale });
        }

        private static void Banner(KeepPlan p, Vector3 at, float yaw, float scale)
        {
            p.Banners.Add(p.Kit.Count);
            Add(p, "banner", "cloth", at, yaw, new Vector3(scale, scale, scale));
        }

        /// <summary>One straight wall from a to b (both on the centre line), crenellated along the top.</summary>
        private static void WallRun(MeshBuilder m, Vector3 a, Vector3 b, bool alongX)
        {
            Quaternion id = QMath.Identity;
            float len = alongX ? Mathf.Abs(b.x - a.x) : Mathf.Abs(b.z - a.z);
            Vector3 mid = (a + b) * 0.5f;
            float t = WallThick, wh = WallHeight;
            Vector3 size = alongX ? new Vector3(len, wh, t) : new Vector3(t, wh, len);
            m.Box(Stone, mid + new Vector3(0f, wh * 0.5f, 0f), size, id, UVMode.World);
            Vector3 plinth = alongX ? new Vector3(len, 0.5f, t + 0.3f) : new Vector3(t + 0.3f, 0.5f, len);
            m.Box(Trim, mid + new Vector3(0f, 0.25f, 0f), plinth, id, UVMode.World);
            Vector3 course = alongX ? new Vector3(len, 0.16f, t + 0.24f) : new Vector3(t + 0.24f, 0.16f, len);
            m.Box(Trim, mid + new Vector3(0f, wh - 0.08f, 0f), course, id, UVMode.World);
            int merlons = Mathf.Max(1, Mathf.FloorToInt(len / 1.8f));
            float step = len / merlons;
            for (int i = 0; i < merlons; i++)
            {
                float u = -len * 0.5f + step * (i + 0.5f);
                Vector3 at = mid + (alongX ? new Vector3(u, wh + 0.42f, 0f) : new Vector3(0f, wh + 0.42f, u));
                Vector3 ms = alongX ? new Vector3(step * 0.55f, 0.84f, t) : new Vector3(t, 0.84f, step * 0.55f);
                int from = m.VertexCount;
                m.Box(Stone, at, ms, id, UVMode.World);
                MerlonLook(m, from, new Vector3(at.x, wh, at.z), ms);
            }
            WallLook(m, mid, len, alongX);
        }

        private static void Tower(MeshBuilder m, Vector3 at, float size, float height)
        {
            Quaternion id = QMath.Identity;
            m.Box(Stone, at + new Vector3(0f, height * 0.5f, 0f), new Vector3(size, height, size), id, UVMode.World);
            m.Box(Trim, at + new Vector3(0f, 0.3f, 0f), new Vector3(size + 0.4f, 0.6f, size + 0.4f), id, UVMode.World);
            m.Box(Trim, at + new Vector3(0f, height - 0.1f, 0f), new Vector3(size + 0.5f, 0.2f, size + 0.5f), id, UVMode.World);
            m.Box(Dark, at + new Vector3(0f, height * 0.62f, 0f), new Vector3(size + 0.02f, 0.9f, size * 0.22f), id, UVMode.World, 1 | 2);
            float ms = size / 4f;
            for (int i = 0; i < 4; i++)
                for (int side = 0; side < 4; side++)
                {
                    float u = -size * 0.5f + ms * (i + 0.5f);
                    if (i % 2 == 1) continue;
                    Vector3 off = side == 0 ? new Vector3(u, 0f, size * 0.5f) : side == 1 ? new Vector3(u, 0f, -size * 0.5f) : side == 2 ? new Vector3(size * 0.5f, 0f, u) : new Vector3(-size * 0.5f, 0f, u);
                    int from = m.VertexCount;
                    m.Box(Stone, at + off + new Vector3(0f, height + 0.4f, 0f), new Vector3(ms * 0.9f, 0.8f, ms * 0.9f), id, UVMode.World);
                    MerlonLook(m, from, at + off + new Vector3(0f, height, 0f), new Vector3(ms * 0.9f, 0.8f, ms * 0.9f));
                }
            TowerLook(m, at, size, height);
        }

        /// <summary>A closed crystal shard: a prism of the given sides with a pointed tip and a base, leaning out from the centre.</summary>
        private static void Shard(MeshBuilder m, Vector3 at, float radius, float height, float yaw, float lean, int sides)
        {
            Quaternion q = QMath.AY(yaw) * QMath.AX(lean);
            Vector3 up = q * Vector3.up;
            float body = height * 0.78f;
            Vector3 tip = at + up * height;
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * 360f / sides, a1 = (i + 1) * 360f / sides;
                Vector3 d0 = q * new Vector3(Mathf.Sin(a0 * Mathf.Deg2Rad), 0f, Mathf.Cos(a0 * Mathf.Deg2Rad));
                Vector3 d1 = q * new Vector3(Mathf.Sin(a1 * Mathf.Deg2Rad), 0f, Mathf.Cos(a1 * Mathf.Deg2Rad));
                Vector3 b0 = at + d0 * radius, b1 = at + d1 * radius;
                Vector3 t0 = at + up * body + d0 * radius * 0.86f, t1 = at + up * body + d1 * radius * 0.86f;
                Facet(m, 0, b0, b1, t1);
                Facet(m, 0, b0, t1, t0);
                Facet(m, 0, t0, t1, tip);
                Facet(m, 0, at, b1, b0);
            }
        }

        /// <summary>One flat triangle facing out (front faces follow MeshBuilder's winding: cross(b - a, c - a) is the normal).</summary>
        private static void Facet(MeshBuilder m, int sub, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-12f) return;
            n = n.normalized;
            m.Triangle(sub, a, b, c, n, Vector2.zero, new Vector2(1f, 0f), new Vector2(0.5f, 1f));
        }
    }
}
