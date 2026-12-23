using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The materials of the small props of daily life, in the order of the mesh parts.</summary>
    public enum LifeMat { Wood, Metal, Rust, Red, Teal, Linen, Stone, Iron, Glow, Coals }

    /// <summary>
    /// Builds the small props of daily life (stalls, benches, crates, lamps, tents, signs) in the look's own materials, and the
    /// tools people hold. Every prop of a place goes into one mesh, so a whole stop costs a handful of draw calls.
    /// </summary>
    public static class LookLifeProps
    {
        private const int Mats10 = 10;
        private static Material[] _mats;
        private static readonly Dictionary<LookTool, KeyValuePair<Mesh, Material[]>> ToolMeshes = new Dictionary<LookTool, KeyValuePair<Mesh, Material[]>>();

        public static void ResetStatics()
        {
            _mats = null;
            ToolMeshes.Clear();
        }

        public static MeshBuilder Builder() { return new MeshBuilder(Mats10); }

        /// <summary>The shared materials, made once.</summary>
        public static Material[] Materials
        {
            get
            {
                if (_mats != null && _mats[0] != null) return _mats;
                _mats = new Material[Mats10];
                _mats[(int)LifeMat.Wood] = LookMats.For("g_timber");
                _mats[(int)LifeMat.Metal] = LookMats.For("lw_metal");
                _mats[(int)LifeMat.Rust] = LookMats.For("w_rust");
                _mats[(int)LifeMat.Red] = Cloth("red", new Color(0.36f, 0.085f, 0.06f));
                _mats[(int)LifeMat.Teal] = Cloth("teal", new Color(0.07f, 0.22f, 0.24f));
                _mats[(int)LifeMat.Linen] = LookMats.For("r_linen");
                _mats[(int)LifeMat.Stone] = LookMats.For("a_stone");
                _mats[(int)LifeMat.Iron] = LookMats.For("h2_iron");
                _mats[(int)LifeMat.Glow] = LookMats.GearGlow(new Color(1f, 0.60f, 0.26f), 1.5f);
                _mats[(int)LifeMat.Coals] = LookMats.Coals(new Color(1f, 0.42f, 0.1f), 2.2f);
                for (int i = 0; i < _mats.Length; i++) if (_mats[i] == null) _mats[i] = Mats.DarkMetal;
                return _mats;
            }
        }

        private static Material Cloth(string name, Color target)
        {
            LookRow row = LookMats.Row("w_cloth");
            return row != null ? LookMats.Make("Look life cloth " + name, row, LookMats.TintTo(row, target)) : null;
        }

        /// <summary>Turns what was built into one object with only the materials it uses.</summary>
        public static GameObject Finish(MeshBuilder b, Transform root, string name, bool shared = false)
        {
            if (b.VertexCount == 0) return null;
            List<Material> used = new List<Material>();
            List<IReadOnlyList<int>> parts = new List<IReadOnlyList<int>>();
            for (int i = 0; i < b.SubmeshCount; i++)
            {
                if (!b.HasGeometry(i)) continue;
                used.Add(Materials[i]);
                parts.Add(b.Triangles(i));
            }
            Mesh mesh = new Mesh { name = name };
            if (b.VertexCount > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(b.Vertices);
            mesh.SetNormals(b.Normals);
            mesh.SetUVs(0, b.UVs);
            mesh.subMeshCount = parts.Count;
            for (int i = 0; i < parts.Count; i++) mesh.SetTriangles(new List<int>(parts[i]), i, false);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            GameObject go = Shapes.MeshObject(name, mesh, used.ToArray(), root, true);
            if (!shared) OwnedMeshes.Track(go, mesh);
            return go;
        }

        /// <summary>A plain solid block people and cars cannot walk through (no picture, only collision).</summary>
        public static void Solid(Transform root, Vector3 center, Vector3 size, float yaw = 0f)
        {
            GameObject go = new GameObject("Solid");
            go.layer = Layers.World;
            go.transform.SetParent(root, false);
            go.transform.localPosition = center;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.AddComponent<BoxCollider>().size = size;
        }

        /// <summary>A warm lamp light (the look lifts every point light at night by itself).</summary>
        public static Light Lamp(Transform root, Vector3 at, Color c, float range, float power)
        {
            GameObject go = new GameObject("Lamp light");
            go.transform.SetParent(root, false);
            go.transform.localPosition = at;
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            l.range = range;
            l.intensity = power;
            l.shadows = LightShadows.None;
            return l;
        }

        /// <summary>Places a Blender kit part by its wanted height; it leaves together with its owner.</summary>
        public static bool Kit(string part, string style, Transform owner, Vector3 local, float yaw, float height, float sink = 0.03f)
        {
            LookPart p = LookKit.On ? LookKit.Get(part) : null;
            if (p == null || p.Bounds.size.y < 0.01f) return false;
            float s = height / p.Bounds.size.y;
            Vector3 at = owner.TransformPoint(local) - Vector3.up * (p.Bounds.min.y * s + height * sink);
            return LookField.Add(part, style, Matrix4x4.TRS(at, Quaternion.Euler(0f, owner.eulerAngles.y + yaw, 0f), Vector3.one * s), owner);
        }

        // ------------------------------------------------------------------ pieces (positions in the place's own space)

        private static Quaternion Yaw(float yaw) { return QMath.AY(yaw); }

        /// <summary>A bench with a 0.45 m seat.</summary>
        public static void Bench(MeshBuilder b, Vector3 at, float yaw, float length)
        {
            Quaternion q = Yaw(yaw);
            b.Box((int)LifeMat.Wood, at + Vector3.up * 0.42f, new Vector3(length, 0.07f, 0.40f), q, UVMode.World);
            for (int i = -1; i <= 1; i += 2)
                b.Box((int)LifeMat.Wood, at + q * new Vector3(i * (length * 0.5f - 0.2f), 0.2f, 0f), new Vector3(0.09f, 0.4f, 0.34f), q, UVMode.World);
        }

        public static void Table(MeshBuilder b, Vector3 at, float yaw, float width, float depth, float height)
        {
            Quaternion q = Yaw(yaw);
            b.Box((int)LifeMat.Wood, at + Vector3.up * (height - 0.03f), new Vector3(width, 0.06f, depth), q, UVMode.World);
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                    b.Box((int)LifeMat.Wood, at + q * new Vector3(x * (width * 0.5f - 0.08f), height * 0.5f - 0.03f, z * (depth * 0.5f - 0.08f)), new Vector3(0.07f, height - 0.06f, 0.07f), q, UVMode.World);
        }

        /// <summary>A wooden crate with iron corners.</summary>
        public static void Crate(MeshBuilder b, Vector3 at, float yaw, float size)
        {
            Quaternion q = Yaw(yaw);
            b.Box((int)LifeMat.Wood, at + Vector3.up * size * 0.5f, new Vector3(size * 0.96f, size * 0.96f, size * 0.96f), q, UVMode.World);
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                    b.Box((int)LifeMat.Iron, at + q * new Vector3(x * size * 0.47f, size * 0.5f, z * size * 0.47f), new Vector3(size * 0.09f, size, size * 0.09f), q, UVMode.World);
        }

        /// <summary>A barrel with two iron hoops.</summary>
        public static void Barrel(MeshBuilder b, Vector3 at, float radius, float height)
        {
            b.Cylinder((int)LifeMat.Wood, at, radius * 0.86f, radius, height * 0.5f, 12, Quaternion.identity, false);
            b.Cylinder((int)LifeMat.Wood, at + Vector3.up * height * 0.5f, radius, radius * 0.86f, height * 0.5f, 12, Quaternion.identity, true);
            b.Cylinder((int)LifeMat.Iron, at + Vector3.up * height * 0.22f, radius * 0.97f, radius * 0.99f, 0.05f, 12, Quaternion.identity, true);
            b.Cylinder((int)LifeMat.Iron, at + Vector3.up * height * 0.74f, radius * 0.99f, radius * 0.97f, 0.05f, 12, Quaternion.identity, true);
        }

        /// <summary>A lamp: iron cage with a glowing heart, hanging or standing at a point.</summary>
        public static void Lantern(MeshBuilder b, Vector3 at, float size)
        {
            b.Sphere((int)LifeMat.Glow, at, new Vector3(0.36f, 0.48f, 0.36f) * size, 6, 8, Quaternion.identity);
            b.Cylinder((int)LifeMat.Iron, at + Vector3.up * size * 0.45f, size * 0.42f, size * 0.08f, size * 0.28f, 8, Quaternion.identity, true);
            b.Cylinder((int)LifeMat.Iron, at - Vector3.up * size * 0.56f, size * 0.34f, size * 0.34f, size * 0.1f, 8, Quaternion.identity, true);
            for (int i = 0; i < 4; i++)
            {
                Vector3 side = Yaw(i * 90f + 45f) * Vector3.forward * size * 0.38f;
                b.Limb((int)LifeMat.Iron, at + side - Vector3.up * size * 0.5f, at + side + Vector3.up * size * 0.5f, size * 0.035f, 4);
            }
        }

        /// <summary>A post with a hanging lamp; returns where the light belongs.</summary>
        public static Vector3 LampPost(MeshBuilder b, Vector3 at, float yaw, float height)
        {
            Quaternion q = Yaw(yaw);
            b.Limb((int)LifeMat.Wood, at, at + Vector3.up * height, 0.06f, 6);
            Vector3 arm = at + Vector3.up * (height - 0.15f) + q * Vector3.forward * 0.7f;
            b.Limb((int)LifeMat.Wood, at + Vector3.up * (height - 0.15f), arm, 0.04f, 5);
            b.Limb((int)LifeMat.Iron, arm, arm - Vector3.up * 0.28f, 0.012f, 4);
            Vector3 lamp = arm - Vector3.up * 0.42f;
            Lantern(b, lamp, 0.26f);
            return lamp;
        }

        /// <summary>A cloth roof in stripes that sags between its poles, with a short hanging edge at the front and the back.</summary>
        public static void Canopy(MeshBuilder b, Vector3 at, float yaw, float width, float depth, float front, float back, LifeMat one, LifeMat two)
        {
            Quaternion q = Yaw(yaw);
            const int strips = 8, steps = 5;
            for (int s = 0; s < strips; s++)
            {
                int sub = (int)((s & 1) == 0 ? one : two);
                float x0 = (s / (float)strips - 0.5f) * width, x1 = ((s + 1) / (float)strips - 0.5f) * width;
                for (int i = 0; i < steps; i++)
                {
                    float t0 = i / (float)steps, t1 = (i + 1) / (float)steps;
                    Vector3 a = at + q * Sag(x0, t0, width, depth, front, back), c = at + q * Sag(x1, t0, width, depth, front, back);
                    Vector3 d = at + q * Sag(x1, t1, width, depth, front, back), e = at + q * Sag(x0, t1, width, depth, front, back);
                    Both(b, sub, a, c, d, e);
                }
                for (int side = 0; side < 2; side++)
                {
                    Vector3 a = at + q * Sag(x0, side, width, depth, front, back), c = at + q * Sag(x1, side, width, depth, front, back);
                    Vector3 down = Vector3.down * ((s & 1) == 0 ? 0.26f : 0.20f);
                    Both(b, sub, a, c, c + down, a + down);
                }
            }
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                    b.Limb((int)LifeMat.Wood, at + q * new Vector3(x * (width * 0.5f - 0.06f), 0f, z * (depth * 0.5f - 0.06f)), at + q * new Vector3(x * (width * 0.5f - 0.06f), (z > 0 ? front : back) + 0.05f, z * (depth * 0.5f - 0.06f)), 0.045f, 6);
        }

        private static Vector3 Sag(float x, float t, float width, float depth, float front, float back)
        {
            float u = x / width + 0.5f, sag = 0.16f * Mathf.Sin(u * Mathf.PI) * (0.4f + 0.6f * Mathf.Sin(t * Mathf.PI));
            return new Vector3(x, Mathf.Lerp(front, back, t) - sag, (0.5f - t) * depth);
        }

        /// <summary>A cloth face that is seen from both sides.</summary>
        public static void Both(MeshBuilder b, int sub, Vector3 a, Vector3 c, Vector3 d, Vector3 e)
        {
            Vector3 n = Vector3.Cross(c - a, e - a).normalized;
            Vector2 ua = new Vector2(0f, 0f), uc = new Vector2((c - a).magnitude, 0f), ud = new Vector2((c - a).magnitude, (d - c).magnitude), ue = new Vector2(0f, (e - a).magnitude);
            b.Quad(sub, a, c, d, e, n, ua, uc, ud, ue);
            b.Quad(sub, a, e, d, c, -n, ua, ue, ud, uc);
        }

        /// <summary>A ridge tent, open at the front (forward).</summary>
        public static void Tent(MeshBuilder b, Vector3 at, float yaw, float width, float length, float height, LifeMat cloth)
        {
            Quaternion q = Yaw(yaw);
            float hx = width * 0.5f, hz = length * 0.5f;
            Vector3 r0 = at + q * new Vector3(0f, height, hz + 0.1f), r1 = at + q * new Vector3(0f, height * 0.94f, -hz);
            for (int side = -1; side <= 1; side += 2)
            {
                // Two faces per side: the wall leans in, so the cloth looks stretched by its ropes.
                Vector3 g0 = at + q * new Vector3(side * hx, 0f, hz), g1 = at + q * new Vector3(side * hx, 0f, -hz);
                Vector3 m0 = Vector3.Lerp(g0, r0, 0.45f) + q * new Vector3(-side * 0.12f, 0f, 0f), m1 = Vector3.Lerp(g1, r1, 0.45f) + q * new Vector3(-side * 0.12f, 0f, 0f);
                Both(b, (int)cloth, g0, g1, m1, m0);
                Both(b, (int)cloth, m0, m1, r1, r0);
                b.Limb((int)LifeMat.Linen, m0, at + q * new Vector3(side * (hx + 0.7f), 0f, hz * 0.8f), 0.012f, 3);
                b.Limb((int)LifeMat.Linen, m1, at + q * new Vector3(side * (hx + 0.7f), 0f, -hz * 0.8f), 0.012f, 3);
            }
            Vector3 l = at + q * new Vector3(-hx, 0f, -hz), r = at + q * new Vector3(hx, 0f, -hz);
            Vector3 n = q * Vector3.back;
            b.Triangle((int)cloth, l, r1, r, n, Vector2.zero, new Vector2(hx, height), new Vector2(width, 0f));
            b.Triangle((int)cloth, l, r, r1, -n, Vector2.zero, new Vector2(width, 0f), new Vector2(hx, height));
            b.Limb((int)LifeMat.Wood, at + q * new Vector3(0f, 0f, hz), r0 + Vector3.up * 0.2f, 0.04f, 5);
            b.Limb((int)LifeMat.Wood, at + q * new Vector3(0f, 0f, -hz), r1 + Vector3.up * 0.1f, 0.04f, 5);
            b.Box((int)LifeMat.Linen, at + q * new Vector3(0f, 0.09f, 0f), new Vector3(width * 0.5f, 0.12f, length * 0.8f), q, UVMode.World);
        }

        // ------------------------------------------------------------------ tools in the hand

        /// <summary>The object for a tool, or null for empty hands.</summary>
        public static Transform Tool(LookTool tool, Transform person)
        {
            if (tool == LookTool.None || !LookMats.On) return null;
            KeyValuePair<Mesh, Material[]> known;
            if (ToolMeshes.TryGetValue(tool, out known) && known.Key != null)
            {
                GameObject copy = Shapes.MeshObject("Tool " + tool, known.Key, known.Value, person, true);
                copy.layer = person.gameObject.layer;
                return copy.transform;
            }
            MeshBuilder b = Builder();
            switch (tool)
            {
                case LookTool.Broom:
                    b.Limb((int)LifeMat.Wood, Vector3.zero, Vector3.up * 1.42f, 0.017f, 6);
                    b.Cylinder((int)LifeMat.Linen, new Vector3(0f, -0.02f, 0f), 0.17f, 0.045f, 0.30f, 10, Quaternion.identity, true);
                    break;
                case LookTool.Lute:
                    b.Sphere((int)LifeMat.Wood, Vector3.zero, new Vector3(0.17f, 0.21f, 0.075f), 8, 14, Quaternion.identity);
                    b.Box((int)LifeMat.Iron, new Vector3(0f, 0.38f, 0.045f), new Vector3(0.045f, 0.46f, 0.03f), UVMode.World);
                    b.Box((int)LifeMat.Wood, new Vector3(0f, 0.64f, 0.03f), new Vector3(0.075f, 0.12f, 0.03f), UVMode.World);
                    b.Sphere((int)LifeMat.Glow, new Vector3(0f, 0.02f, 0.068f), new Vector3(0.045f, 0.045f, 0.016f), 4, 8, Quaternion.identity);
                    break;
                case LookTool.Wrench:
                    b.Box((int)LifeMat.Metal, new Vector3(0f, -0.10f, 0f), new Vector3(0.03f, 0.26f, 0.018f), UVMode.World);
                    b.Box((int)LifeMat.Metal, new Vector3(0f, -0.25f, 0f), new Vector3(0.075f, 0.07f, 0.024f), UVMode.World);
                    break;
                case LookTool.Ladle:
                    b.Limb((int)LifeMat.Metal, Vector3.zero, new Vector3(0f, -0.34f, 0.10f), 0.010f, 5);
                    b.Sphere((int)LifeMat.Metal, new Vector3(0f, -0.37f, 0.12f), new Vector3(0.05f, 0.03f, 0.05f), 4, 8, Quaternion.identity);
                    break;
                case LookTool.Staff:
                    b.Limb((int)LifeMat.Wood, Vector3.zero, Vector3.up * 1.75f, 0.022f, 6);
                    b.Sphere((int)LifeMat.Glow, Vector3.up * 1.83f, new Vector3(0.05f, 0.10f, 0.05f), 4, 6, Quaternion.identity);
                    break;
            }
            GameObject go = Finish(b, person, "Tool " + tool, true);
            if (go == null) return null;
            ToolMeshes[tool] = new KeyValuePair<Mesh, Material[]>(go.GetComponent<MeshFilter>().sharedMesh, go.GetComponent<MeshRenderer>().sharedMaterials);
            go.layer = person.gameObject.layer;
            return go.transform;
        }

        /// <summary>Puts a tool where the hands are now.</summary>
        public static void Hold(LookTool kind, Transform tool, HumanoidRig rig, Transform person)
        {
            if (tool == null || rig == null || rig.HandR == null) return;
            Vector3 hand = rig.HandR.position;
            switch (kind)
            {
                case LookTool.Broom:
                {
                    // The brush stays on the ground in front; the stick goes through the upper hand.
                    Vector3 side = person.right * (Vector3.Dot(hand - person.position, person.right) * 1.9f);
                    Vector3 foot = person.position + person.forward * 0.95f + side + Vector3.up * 0.03f;
                    tool.SetPositionAndRotation(foot, Quaternion.FromToRotation(Vector3.up, (hand - foot).normalized));
                    break;
                }
                case LookTool.Lute:
                    tool.SetPositionAndRotation(rig.Chest.TransformPoint(new Vector3(0.06f, -0.13f, 0.21f) * rig.Scale), rig.Chest.rotation * Quaternion.Euler(0f, 0f, 58f));
                    break;
                case LookTool.Staff:
                    tool.SetPositionAndRotation(new Vector3(hand.x, person.position.y, hand.z), Quaternion.Euler(0f, person.eulerAngles.y, 0f));
                    break;
                default:
                    tool.SetPositionAndRotation(rig.HandR.TransformPoint(new Vector3(0f, -0.07f, 0.02f)), rig.HandR.rotation * Quaternion.Euler(-70f, 0f, 0f));
                    break;
            }
        }
    }
}
