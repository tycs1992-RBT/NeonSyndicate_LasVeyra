using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The later keeps' own shapes: five more ways to cut a Heartshard and five more ward pylons. Every shard stands on the
    /// plinth under the floating core, every pylon keeps the height, the footprint and the free front of the first one, so
    /// the weak point stays in sight and the siege plays the same. Engine-free, tested offline.
    /// </summary>
    public static partial class KeepGeometry
    {
        private const float ShardBase = 1f;

        /// <summary>A Heartshard in the given cut (submesh 0).</summary>
        public static void BuildHeartshard(MeshBuilder m, ShardCut cut, WarFamily family, int seed)
        {
            WarRandom r = new WarRandom(seed);
            Vector3 mid = new Vector3(0f, ShardBase, 0f);
            switch (cut)
            {
                case ShardCut.Pane:
                    // Tall panes stand in a ring and look at the one in the middle, like a court.
                    Crystal(m, 0, mid, 0.95f, 0.17f, 3.6f, 0f, 0f, 4, 45f, 0.84f, 1f);
                    Crystal(m, 0, mid, 0.62f, 0.15f, 2.9f, 90f, 0f, 4, 45f, 0.84f, 1f);
                    for (int i = 0; i < 7; i++) Crystal(m, 0, Ring(i * 360f / 7f + 25.7f, 1.3f), 0.46f, 0.1f, r.Range(1.6f, 2.3f), i * 360f / 7f + 25.7f, r.Range(3f, 9f), 4, 45f, 0.84f, 1f);
                    for (int i = 0; i < 11; i++) Crystal(m, 0, Ring(i * 360f / 11f, 1.78f), 0.2f, 0.06f, r.Range(0.5f, 1f), i * 360f / 11f + r.Range(-14f, 14f), r.Range(10f, 24f), 4, 45f, 0.8f, 1f);
                    break;
                case ShardCut.Column:
                    // Thick blunt columns climb toward the back: a throne of quartz.
                    Crystal(m, 0, mid, 0.5f, 0.5f, 3.5f, 0f, 0f, 6, 0f, 0.93f, 1f);
                    for (int i = 0; i < 6; i++)
                    {
                        float back = 0.5f + 0.5f * Mathf.Cos(i * 60f * Mathf.Deg2Rad);
                        Crystal(m, 0, Ring(i * 60f, 0.88f), 0.44f, 0.44f, 1.3f + 1.75f * back, i * 60f, 1.5f, 6, 0f, 0.92f, 1f);
                    }
                    for (int i = 0; i < 10; i++)
                    {
                        float back = 0.5f + 0.5f * Mathf.Cos(i * 36f * Mathf.Deg2Rad);
                        Crystal(m, 0, Ring(i * 36f, 1.62f), r.Range(0.26f, 0.34f), 0.3f, 0.5f + 1.1f * back + r.Range(0f, 0.25f), i * 36f, r.Range(2f, 7f), 6, 0f, 0.88f, 1f);
                    }
                    break;
                case ShardCut.Talon:
                    // Five claws close over a needle.
                    Crystal(m, 0, mid, 0.3f, 0.3f, 3.6f, 0f, 0f, 6, 0f, 0.5f, 0.8f);
                    for (int i = 0; i < 5; i++) Claw(m, i * 72f + 36f, 1.72f, 3.5f, 0.34f);
                    for (int i = 0; i < 10; i++) Crystal(m, 0, Ring(i * 36f + r.Range(-8f, 8f), r.Range(0.75f, 1.2f)), 0.13f, 0.13f, r.Range(0.7f, 1.5f), i * 36f, r.Range(4f, 16f), 4, 0f, 0.6f, 0.9f);
                    break;
                case ShardCut.Petal:
                    // Three rings of petals open around a bud.
                    Crystal(m, 0, mid, 0.34f, 0.34f, 3.3f, 0f, 0f, 8, 0f, 0.45f, 1.25f);
                    Petals(m, 5, 0f, 0.42f, 0.46f, 2.9f, 9f);
                    Petals(m, 7, 25f, 0.75f, 0.5f, 2.5f, 29f);
                    Petals(m, 9, 10f, 1.05f, 0.5f, 1.9f, 52f);
                    break;
                case ShardCut.Reed:
                    // Slim pipes stand like an organ, tall at the back and low toward the gate.
                    Crystal(m, 0, mid, 0.3f, 0.3f, 3.6f, 0f, 0f, 8, 0f, 0.95f, 1f);
                    for (int i = 0; i < 8; i++) Pipe(m, i * 45f + 22.5f, 0.74f, 0.21f, 1.9f, 1.5f);
                    for (int i = 0; i < 15; i++) Pipe(m, i * 24f, 1.4f, 0.17f, 0.8f, 1.9f);
                    for (int i = 0; i < 12; i++) Crystal(m, 0, Ring(i * 30f + 15f, 1.84f), 0.1f, 0.1f, r.Range(0.3f, 0.7f), i * 30f, r.Range(5f, 20f), 6, 0f, 0.8f, 1f);
                    break;
                default:
                    BuildHeartshard(m, family, seed);
                    break;
            }
        }

        /// <summary>A ward pylon in the given shape, as tall as the plain one: submesh 0 the base that stays when it breaks, 1 crystal, 2 the frame above the base.</summary>
        public static void BuildPylon(MeshBuilder m, PylonShape shape)
        {
            if (shape == PylonShape.Obelisk) { BuildPylon(m); return; }
            Quaternion id = QMath.Identity;
            float top = PylonHeight;
            const float foot = 0.82f;
            m.Box(0, new Vector3(0f, 0.35f, 0f), new Vector3(1.6f, 0.7f, 1.6f), id, UVMode.World);
            m.Box(0, new Vector3(0f, 0.76f, 0f), new Vector3(1.3f, 0.12f, 1.3f), id, UVMode.World);
            switch (shape)
            {
                case PylonShape.Mirror:
                    // A standing mirror: a flat pane between two posts.
                    Crystal(m, 1, new Vector3(0f, foot, 0f), 0.68f, 0.1f, top - foot, 0f, 0f, 4, 45f, 0.86f, 1f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        m.Box(2, new Vector3(s * 0.62f, foot + 1.35f, 0f), new Vector3(0.2f, 2.7f, 0.34f), id, UVMode.World);
                        m.Box(2, new Vector3(s * 0.62f, foot + 2.78f, 0f), new Vector3(0.32f, 0.16f, 0.46f), id, UVMode.World);
                    }
                    break;
                case PylonShape.Geode:
                    // A split boulder with quartz columns bursting out of it.
                    m.Cylinder(2, new Vector3(0f, foot, 0f), 0.78f, 0.52f, 0.75f, 7, id, true, UVMode.World);
                    Crystal(m, 1, new Vector3(0f, foot, 0f), 0.34f, 0.3f, top - foot, 0f, 0f, 6, 0f, 0.9f, 1f);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = 30f + i * 60f, back = 0.5f - 0.5f * Mathf.Cos(a * Mathf.Deg2Rad);
                        float rad = a * Mathf.Deg2Rad;
                        Crystal(m, 1, new Vector3(Mathf.Sin(rad) * 0.42f, foot + 0.3f, Mathf.Cos(rad) * 0.42f), 0.19f, 0.19f, 0.8f + 1.3f * back, a, 22f, 6, 0f, 0.88f, 1f);
                    }
                    break;
                case PylonShape.Fork:
                    // A roof gate: two posts, two beams with raised ends, a needle of storm between them.
                    Crystal(m, 1, new Vector3(0f, foot, 0f), 0.22f, 0.22f, top - foot, 0f, 0f, 4, 0f, 0.6f, 0.8f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        m.Box(2, new Vector3(s * 0.56f, foot + 1.45f, 0f), new Vector3(0.22f, 2.9f, 0.26f), id, UVMode.World);
                        m.Box(2, new Vector3(s * 0.98f, foot + 3.02f, 0f), new Vector3(0.5f, 0.17f, 0.34f), QMath.AZ(s * 20f), UVMode.World);
                    }
                    m.Box(2, new Vector3(0f, foot + 2.94f, 0f), new Vector3(1.6f, 0.18f, 0.36f), id, UVMode.World);
                    m.Box(2, new Vector3(0f, foot + 2.42f, -0.02f), new Vector3(1.3f, 0.13f, 0.2f), id, UVMode.World);
                    break;
                case PylonShape.Bud:
                    // A lotus bud whose front petal is missing, so its heart can be seen.
                    Crystal(m, 1, new Vector3(0f, foot, 0f), 0.24f, 0.24f, top - foot, 0f, 0f, 8, 0f, 0.6f, 1f);
                    for (int i = 1; i < 6; i++)
                    {
                        float a = i * 60f, rad = a * Mathf.Deg2Rad;
                        Crystal(m, 1, new Vector3(Mathf.Sin(rad) * 0.34f, foot, Mathf.Cos(rad) * 0.34f), 0.32f, 0.07f, 2.9f, a, 2f, 6, 0f, 0.5f, 1.35f);
                    }
                    m.Cylinder(2, new Vector3(0f, foot, 0f), 0.62f, 0.44f, 0.26f, 10, id, true, UVMode.World);
                    break;
                default:
                    // Five organ pipes in a row, held by a stone band.
                    for (int i = -2; i <= 2; i++)
                    {
                        float tall = top - foot - Mathf.Abs(i) * 0.5f;
                        Crystal(m, 1, new Vector3(i * 0.29f, foot, 0f), 0.135f, 0.135f, tall, 0f, 0f, 8, 0f, 0.96f, 1f);
                    }
                    m.Box(2, new Vector3(0f, foot + 0.95f, 0f), new Vector3(1.56f, 0.2f, 0.36f), id, UVMode.World);
                    break;
            }
        }

        /// <summary>A splinter pointed at both ends along the y axis, for a thrown shard (submesh 0).</summary>
        public static void Splinter(MeshBuilder m, float radius, float front, float back, int sides)
        {
            Vector3 tip = Vector3.up * front, tail = Vector3.down * back;
            for (int i = 0; i < sides; i++)
            {
                Vector3 a = Ring(i * 360f / sides, radius, 0f), b = Ring((i + 1) * 360f / sides, radius, 0f);
                Facet(m, 0, a, b, tip);
                Facet(m, 0, b, a, tail);
            }
        }

        /// <summary>A low ring wall of radius 1 and height 1 seen from both sides, for a wave that runs out over the ground (submesh 0).</summary>
        public static void TideRing(MeshBuilder m, int sides)
        {
            for (int i = 0; i < sides; i++)
            {
                Vector3 a = Ring(i * 360f / sides, 1f, 0f), b = Ring((i + 1) * 360f / sides, 1f, 0f);
                Vector3 c = a * 0.93f + Vector3.up * 0.5f, d = b * 0.93f + Vector3.up * 0.5f;
                Facet(m, 0, a, b, d);
                Facet(m, 0, a, d, c);
                Facet(m, 0, b, a, c);
                Facet(m, 0, b, c, d);
            }
        }

        // ================================================================== helpers

        private static Vector3 Ring(float degrees, float radius, float y = ShardBase)
        {
            float rad = degrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(rad) * radius, y, Mathf.Cos(rad) * radius);
        }

        private static void Petals(MeshBuilder m, int count, float turn, float radius, float width, float height, float lean)
        {
            for (int i = 0; i < count; i++)
            {
                float a = turn + i * 360f / count;
                Crystal(m, 0, Ring(a, radius), width * 0.72f, 0.07f, height, a, lean, 6, 0f, 0.52f, 1.4f);
            }
        }

        private static void Pipe(MeshBuilder m, float degrees, float radius, float thick, float low, float more)
        {
            float back = 0.5f + 0.5f * Mathf.Cos(degrees * Mathf.Deg2Rad);
            Crystal(m, 0, Ring(degrees, radius), thick, thick, low + more * back, degrees, 0f, 8, 0f, 0.95f, 1f);
        }

        /// <summary>
        /// One closed crystal: a prism with its own width and depth, a shoulder ring (taper) and a pointed tip, turned by
        /// yaw and leaning away from the centre. turn rotates the corners (45 with four sides gives a flat pane).
        /// </summary>
        private static void Crystal(MeshBuilder m, int sub, Vector3 at, float rx, float rz, float height, float yaw, float lean, int sides, float turn, float shoulder, float taper)
        {
            Quaternion q = QMath.AY(yaw) * QMath.AX(lean);
            Vector3 up = q * Vector3.up, tip = at + up * height;
            for (int i = 0; i < sides; i++)
            {
                float a0 = (turn + i * 360f / sides) * Mathf.Deg2Rad, a1 = (turn + (i + 1) * 360f / sides) * Mathf.Deg2Rad;
                Vector3 d0 = q * new Vector3(Mathf.Sin(a0) * rx, 0f, Mathf.Cos(a0) * rz), d1 = q * new Vector3(Mathf.Sin(a1) * rx, 0f, Mathf.Cos(a1) * rz);
                Vector3 b0 = at + d0, b1 = at + d1, t0 = at + up * (height * shoulder) + d0 * taper, t1 = at + up * (height * shoulder) + d1 * taper;
                Facet(m, sub, b0, b1, t1);
                Facet(m, sub, b0, t1, t0);
                Facet(m, sub, t0, t1, tip);
                Facet(m, sub, at, b1, b0);
            }
        }

        /// <summary>A claw that rises from the edge of the plinth, bows out and closes over the middle (submesh 0).</summary>
        private static void Claw(MeshBuilder m, float degrees, float radius, float height, float thick)
        {
            const int rings = 7, sides = 5;
            Vector3 outward = Ring(degrees, 1f, 0f), side = Ring(degrees + 90f, 1f, 0f);
            Vector3[] old = null;
            for (int k = 0; k < rings; k++)
            {
                float t = k / (float)(rings - 1), size = thick * (1f - t) + 0.012f;
                Vector3 mid = outward * (radius + 0.42f * Mathf.Sin(t * Mathf.PI) - (radius - 0.42f) * t * t) + Vector3.up * (ShardBase + height * Mathf.Pow(t, 0.9f));
                Vector3[] now = new Vector3[sides];
                for (int i = 0; i < sides; i++)
                {
                    float a = i * Mathf.PI * 2f / sides;
                    now[i] = mid + side * (Mathf.Sin(a) * size * 0.75f) + outward * (Mathf.Cos(a) * size);
                }
                for (int i = 0; i < sides; i++)
                {
                    int j = (i + 1) % sides;
                    if (old == null) Facet(m, 0, mid, now[j], now[i]);
                    else
                    {
                        Facet(m, 0, old[i], old[j], now[j]);
                        Facet(m, 0, old[i], now[j], now[i]);
                    }
                    if (k == rings - 1) Facet(m, 0, mid, now[i], now[j]);
                }
                old = now;
            }
        }
    }
}
