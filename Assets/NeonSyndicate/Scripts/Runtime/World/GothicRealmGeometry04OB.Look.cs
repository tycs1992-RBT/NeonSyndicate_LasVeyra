using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The Blender parts that stand in for the plain shapes of the gothic city (see LookStandIn).</summary>
    public static partial class GothicRealmGeometry04OB
    {
        private static void Part(MeshBuilder m, int from, string part, string style, Vector3 origin, float yaw, Vector3 local, Vector3 scale, float turn = 0f)
        {
            m.StandIn(from, part, style, LookStandIn.Frame(At(origin, yaw, local), yaw + turn, scale));
        }

        private static void ArchLook(MeshBuilder m, int from, Vector3 origin, float yaw, float width, float spring, float rise, float rib, float depth)
        {
            float k = rib / Mathf.Max(0.1f, width * .5f);
            Part(m, from, k < .15f ? "arch_thin" : k < .33f ? "arch_mid" : "arch_thick", null, origin, yaw, new Vector3(0f, spring, 0f), new Vector3(width * .5f, rise, depth));
            for (int side = -1; side <= 1; side += 2)
                Part(m, -1, "arch_leg", null, origin, yaw, new Vector3(side * (width * .5f + rib * .5f), 0f, depth * .5f), new Vector3(Mathf.Min(rib + .3f, rib * 2f), spring, depth + .12f));
        }

        /// <summary>A leaded window with its moulding in a wall bay. face -1: the outside is the near face, +1: the far one.</summary>
        private static void WindowLook(MeshBuilder m, int from, Vector3 origin, float yaw, float aperture, float spring, float rise, float depth, int face)
        {
            Vector3 scale = new Vector3(aperture / 1.8f, (spring + rise) / 3.95f, depth / .8f);
            Part(m, from, "hall_window", null, origin, yaw, new Vector3(0f, 0f, face > 0 ? depth : 0f), scale, face > 0 ? 180f : 0f);
        }

        /// <summary>Foot, head and corner stones along a wall. The face looks along the local minus z of the given yaw.</summary>
        internal static void WallTrim(MeshBuilder m, Vector3 origin, float yaw, float length, float height, bool corners)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(length / 2f));
            float k = length / n / 2f;
            for (int i = 0; i < n; i++)
            {
                float x = -length * .5f + (i + .5f) * length / n;
                Vector3 world = At(origin, yaw, new Vector3(x, 0f, 0f));
                int h = (Mathf.RoundToInt(world.x * 5.1f) * 73856093 ^ Mathf.RoundToInt(world.z * 5.3f) * 19349663) & 0x7fffffff;
                if (h % 5 == 0) Part(m, -1, "ivywall", null, origin, yaw, new Vector3(x, .4f, -.02f), Vector3.one * (.9f + (h >> 5) % 6 * .16f));
                if (h % 7 == 1 && height > 4f) Part(m, -1, "ivyhang", null, origin, yaw, new Vector3(x, height - .1f, -.24f), Vector3.one * (.9f + (h >> 4) % 5 * .15f));
                Part(m, -1, "plinth", null, origin, yaw, new Vector3(x, 0f, 0f), new Vector3(k, 1f, 1f));
                Part(m, -1, "cornice", null, origin, yaw, new Vector3(x, height - .64f, 0f), new Vector3(k, 1f, 1f));
            }
            if (!corners) return;
            int up = Mathf.Max(1, Mathf.RoundToInt((height - .6f) / 3f));
            float sy = (height - .6f) / (up * 3f);
            for (int i = 0; i < up; i++)
            {
                // The left corner has its walls along +x and +z; the right one is the same stone turned a quarter.
                Part(m, -1, "quoin", null, origin, yaw, new Vector3(-length * .5f, i * 3f * sy, 0f), new Vector3(1f, sy, 1f));
                Part(m, -1, "quoin", null, origin, yaw, new Vector3(length * .5f, i * 3f * sy, 0f), new Vector3(1f, sy, 1f), -90f);
            }
        }

        /// <summary>Slates, open tracery gables, wall stones, pilasters and an entrance arch around a finished hall.</summary>
        private static void HallLook(MeshBuilder m, Vector3 origin, float yaw, float width, float depth, float spring, float rise, bool roof)
        {
            WallTrim(m, At(origin, yaw, new Vector3(-width * .5f, 0f, depth * .5f)), yaw + 90f, depth, spring, false);
            WallTrim(m, At(origin, yaw, new Vector3(width * .5f, 0f, depth * .5f)), yaw - 90f, depth, spring, false);
            WallTrim(m, At(origin, yaw, new Vector3(0f, 0f, depth)), yaw + 180f, width, spring, true);
            float door = Mathf.Min(5f, width * .4f), wing = (width - door) * .5f;
            for (int side = -1; side <= 1; side += 2)
            {
                int n = Mathf.Max(1, Mathf.RoundToInt(wing / 2f));
                for (int i = 0; i < n; i++)
                {
                    float x = side * (door * .5f + (i + .5f) * wing / n);
                    Part(m, -1, "plinth", null, origin, yaw, new Vector3(x, 0f, 0f), new Vector3(wing / n / 2f, 1f, 1f));
                    Part(m, -1, "cornice", null, origin, yaw, new Vector3(x, spring - .64f, 0f), new Vector3(wing / n / 2f, 1f, 1f));
                }
                int up = Mathf.Max(1, Mathf.RoundToInt((spring - .6f) / 3f));
                float sy = (spring - .6f) / (up * 3f);
                for (int i = 0; i < up; i++) Part(m, -1, "quoin", null, origin, yaw, new Vector3(side * width * .5f, i * 3f * sy, 0f), new Vector3(1f, sy, 1f), side > 0 ? -90f : 0f);
                for (int rib = 0; rib < 5; rib++)
                    Part(m, -1, "hall_pier", null, origin, yaw, new Vector3(side * (width * .5f + .02f), 0f, Mathf.Clamp(depth * rib / 4f, .75f, depth - .75f)), new Vector3(.62f, spring - .55f, .62f));
            }
            // The doorway gets a pointed portal inside its old square opening.
            float r = Mathf.Min(door * .55f, spring * .34f), s = spring - r * 1.16f - .1f, half = door * .5f - .3f;
            Part(m, -1, "arch_mid", null, origin, yaw, new Vector3(0f, s, -.12f), new Vector3(half, r, 1.44f));
            for (int side = -1; side <= 1; side += 2)
                Part(m, -1, "arch_leg", null, origin, yaw, new Vector3(side * (half + .16f), 0f, .6f), new Vector3(.42f, s, 1.4f));
            if (!roof) return;
            int bays = Mathf.Max(1, Mathf.RoundToInt((depth + .5f) / 4f));
            float bay = (depth + .5f) / bays;
            for (int i = 0; i < bays; i++)
                Part(m, -1, "keel_roof", null, origin, yaw, new Vector3(0f, spring + .02f, -.25f + i * bay), new Vector3(width + .75f, rise + .62f, bay));
            Part(m, -1, "gable_rose", null, origin, yaw, new Vector3(0f, spring, .35f), new Vector3(width, rise, 2.2f));
            Part(m, -1, "gable_rose", null, origin, yaw, new Vector3(0f, spring, depth - .35f), new Vector3(width, rise, 2.2f));
        }

        /// <summary>Pointed blind arches on slim shafts along a wall face (its outside looks along the local minus z).</summary>
        internal static void Arcade(MeshBuilder m, Vector3 origin, float yaw, float length, float height, float step = 3.3f)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(length / step));
            float bay = length / n, half = bay * .5f - .30f, rise = Mathf.Min(half * 1.15f, height * .34f), spring = height * .80f - rise;
            for (int i = 0; i <= n; i++)
            {
                float x = -length * .5f + i * bay;
                Part(m, -1, "arch_leg", null, origin, yaw, new Vector3(x, 0f, -.02f), new Vector3(.40f, spring, .42f));
                if (i < n) Part(m, -1, "arch_mid", null, origin, yaw, new Vector3(x + bay * .5f, spring, -.20f), new Vector3(half, rise, .34f));
            }
        }

        /// <summary>Today's tower for when the new tops are missing: arched storeys in the place of four bare legs, crowned with flying ribs over the old landing.</summary>
        private static void TowerLookPlain(MeshBuilder stone, int s, MeshBuilder trim, int t, MeshBuilder mineral, int c, Vector3 root, float width, float depth, float height)
        {
            float w = Mathf.Min(width, depth), crown = Mathf.Clamp(w * .62f, 7f, 15f);
            int n = Mathf.Max(1, Mathf.RoundToInt((height - .5f) / (w * 1.08f)));
            float storey = (height - crown * .066f) / n;
            for (int i = 0; i < n; i++)
                Part(stone, i == 0 ? s : -1, i == 0 && LookKit.Has("spire_base") ? "spire_base" : "spire_bay", null, root, 0f, new Vector3(0f, i * storey, 0f), new Vector3(width, storey, depth));
            Part(stone, -1, "spire_top", null, root, 0f, new Vector3(0f, height, 0f), new Vector3(width, crown, depth));
            trim.StandIn(t, "drop", null, Matrix4x4.identity);
            mineral.StandIn(c, "drop", null, Matrix4x4.identity);
        }

        private static void CrystalLook(MeshBuilder m, int from, Vector3 root, Vector3 size, float lean, int seed)
        {
            float k = 1.12f;
            // Broad low growths are a cluster of shards, slim ones a single leaning spire.
            if (Mathf.Max(size.x, size.z) > size.y * .42f)
            {
                float turn = seed * 47 % 360 * Mathf.Deg2Rad, sin = Mathf.Sin(turn), cos = Mathf.Cos(turn);
                bool square = Mathf.Abs(size.x - size.z) < .3f * Mathf.Max(size.x, size.z);
                Vector3 ax = square ? new Vector3(cos, 0f, -sin) * size.x : new Vector3(size.x, 0f, 0f), az = square ? new Vector3(sin, 0f, cos) * size.z : new Vector3(0f, 0f, size.z);
                m.StandIn(from, "cluster", null, LookStandIn.Axes(root, ax * 1.1f, new Vector3(lean * size.y * .5f, size.y * 1.04f, 0f), az * 1.1f));
                return;
            }
            Vector3 up = new Vector3(lean * size.y * .9f, size.y, size.z * .08f);
            if (Mathf.Abs(size.x - size.z) < .3f * Mathf.Max(size.x, size.z))
            {
                float a = (seed * 47 % 360) * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a), w = (size.x + size.z) * .5f * k;
                m.StandIn(from, "solo", null, LookStandIn.Axes(root, new Vector3(c, 0f, -s) * w, up, new Vector3(s, 0f, c) * w));
            }
            else m.StandIn(from, "solo", null, LookStandIn.Axes(root, new Vector3(size.x * k, 0f, 0f), up, new Vector3(0f, 0f, size.z * k)));
        }

        private static void RockLook(MeshBuilder m, int from, Vector3 root, Vector3 size, int seed)
        {
            float side = (seed & 1) == 0 ? 1f : -1f, wide = Mathf.Max(size.x, size.z);
            string part = wide < 4.6f ? "rock" : size.y > wide * .8f ? "cliff" : "outcrop";
            m.StandIn(from, part, null, LookStandIn.Axes(root - Vector3.up * size.y * .03f, new Vector3(size.x * side, 0f, 0f), new Vector3(0f, size.y * 1.02f, 0f), new Vector3(0f, 0f, size.z * side)));
        }

        private static void RailingLook(MeshBuilder m, int from, Vector3 a, Vector3 b, float height)
        {
            Vector3 d = b - a, flat = new Vector3(d.x, 0f, d.z);
            if (flat.magnitude < .3f) return;
            int spans = Mathf.Max(1, Mathf.RoundToInt(d.magnitude / 1.4f));
            Vector3 step = d / spans, side = Vector3.Cross(flat.normalized, Vector3.up);
            for (int i = 0; i < spans; i++)
                m.StandIn(i == 0 ? from : -1, "rail_post", null, LookStandIn.Axes(a + step * (i + .5f), step / 1.4f, Vector3.up * (height / 1.05f), side));
        }

        private static void TreeLook(MeshBuilder wood, int trunk, MeshBuilder leaves, int crown, Vector3 at, float height, int seed)
        {
            wood.StandIn(trunk, "tree", "wild", LookStandIn.Frame(at - Vector3.up * .05f, seed * 67 % 360, Vector3.one * height));
            leaves.StandIn(crown, "-", null, Matrix4x4.identity);
        }
    }
}
