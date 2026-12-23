using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The materials of the props in the outer lands, in the order of the mesh parts.</summary>
    public enum OutMat { Wood, Metal, Rust, Red, Linen, Stone, Iron, Glow, Coals, Snow, Ice, Rock }

    /// <summary>A solid block of a shape: collision without a picture.</summary>
    public struct OutBox
    {
        public Vector3 Center, Size;
        public Quaternion Turn;

        public OutBox(Vector3 center, Vector3 size, Quaternion turn)
        {
            Center = center;
            Size = size;
            Turn = turn;
        }
    }

    /// <summary>
    /// Builds what stands in the outer lands: props from simple shapes in the look's materials (or the older ones when the
    /// look is off), crystals and rocks from the parts of the wilds, rings of light, lamps and plain collision. A whole
    /// place goes into a few meshes; everything leaves together with its root object.
    /// </summary>
    public static class OutlandLook
    {
        private const int Count = 12;
        private static Material[] _mats;
        private static Mesh _ring;
        private static readonly int[] FirstShape = { 8, 4, 1, 6 };

        /// <summary>Forgets the shared materials and meshes.</summary>
        public static void ResetStatics()
        {
            _mats = null;
            _ring = null;
        }

        /// <summary>True when effects should be calm (an accessibility setting).</summary>
        public static bool Calm { get { return Game.CrystalCombat != null && Game.CrystalCombat.ReducedEffects; } }

        // ------------------------------------------------------------------ colours and materials

        /// <summary>The word the look uses for a crystal family.</summary>
        public static string Word(WarFamily f) { return f == WarFamily.Ember ? "ember" : f == WarFamily.Storm ? "storm" : f == WarFamily.Void ? "void" : "glass"; }

        public static Color Tone(WarFamily f) { return LookPower.Light(Word(f)); }

        /// <summary>A bright material in a family's colour.</summary>
        public static Material Shine(WarFamily f, float power = 1.6f)
        {
            Material m = LookMats.GearGlow(Tone(f), power);
            return m != null ? m : Mats.Emissive(Tone(f), power + 0.6f);
        }

        /// <summary>The shared materials, made once.</summary>
        public static Material[] Materials
        {
            get
            {
                if (_mats != null && _mats[0] != null) return _mats;
                Material[] m = new Material[Count];
                m[(int)OutMat.Wood] = Or(LookMats.For("g_timber"), WildMat.Wood);
                m[(int)OutMat.Metal] = Or(LookMats.For("lw_metal"), WildMat.Metal);
                m[(int)OutMat.Rust] = Or(LookMats.For("w_rust"), WildMat.Rust);
                LookRow cloth = LookMats.On ? LookMats.Row("w_cloth") : null;
                m[(int)OutMat.Red] = Or(cloth != null ? LookMats.Make("Outland cloth", cloth, LookMats.TintTo(cloth, new Color(0.34f, 0.09f, 0.06f))) : null, WildMat.ClothRed);
                m[(int)OutMat.Linen] = Or(LookMats.For("r_linen"), WildMat.Cloth);
                m[(int)OutMat.Stone] = Or(LookMats.For("a_stone"), WildMat.Stone);
                m[(int)OutMat.Iron] = Or(LookMats.For("h2_iron"), WildMat.Metal);
                Material glow = LookMats.GearGlow(new Color(1f, 0.60f, 0.26f), 1.5f), coals = LookMats.Coals(new Color(1f, 0.42f, 0.1f), 2.2f);
                m[(int)OutMat.Glow] = glow != null ? glow : Mats.Emissive(new Color(1f, 0.66f, 0.32f), 2f);
                m[(int)OutMat.Coals] = coals != null ? coals : Mats.Emissive(new Color(1f, 0.36f, 0.08f), 1.6f);
                m[(int)OutMat.Snow] = WildsMaterials.Get(WildMat.Snow);
                m[(int)OutMat.Ice] = WildsMaterials.Get(WildMat.Ice);
                m[(int)OutMat.Rock] = WildsMaterials.Get(WildMat.FrostRock);
                _mats = m;
                return m;
            }
        }

        private static Material Or(Material look, WildMat other) { return look != null ? look : WildsMaterials.Get(other); }

        // ------------------------------------------------------------------ meshes

        public static MeshBuilder Builder() { return new MeshBuilder(Count); }

        /// <summary>Turns what was built (in the space of root) into one object with only the materials it uses.</summary>
        public static GameObject Finish(MeshBuilder b, Transform root, string name)
        {
            if (b.VertexCount == 0) return null;
            List<Material> used = new List<Material>();
            Mesh mesh = new Mesh { name = name };
            if (b.VertexCount > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(b.Vertices);
            mesh.SetNormals(b.Normals);
            mesh.SetUVs(0, b.UVs);
            List<int> parts = new List<int>();
            for (int i = 0; i < b.SubmeshCount; i++) if (b.HasGeometry(i)) parts.Add(i);
            mesh.subMeshCount = parts.Count;
            for (int i = 0; i < parts.Count; i++)
            {
                used.Add(Materials[parts[i]]);
                mesh.SetTriangles(new List<int>(b.Triangles(parts[i])), i, false);
            }
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            GameObject go = Shapes.MeshObject(name, mesh, used.ToArray(), root, true);
            OwnedMeshes.Track(go, mesh);
            return go;
        }

        /// <summary>One piece from the shapes of the wilds, at a point of the world.</summary>
        public static WildPiece Piece(WildPieceKind kind, Vector3 at, float yaw, Vector3 size, int seed, bool solid = true)
        {
            return new WildPiece { Kind = kind, Position = at, Yaw = yaw, Size = size, Seed = seed, Solid = solid, Site = 0, Biome = WildsLayout.BiomeAt(at.x, at.z) };
        }

        /// <summary>Builds pieces of the wilds (rocks, crystals, tents, a hull) with their collision under a root that stands at the origin.</summary>
        public static void Pieces(Transform root, List<WildPiece> pieces)
        {
            WildsPlan plan = new WildsPlan();
            List<int> all = new List<int>();
            for (int i = 0; i < pieces.Count; i++) { plan.Pieces.Add(pieces[i]); all.Add(i); }
            Transform t = new GameObject("Pieces").transform;
            t.SetParent(root, false);
            WildsBuilder.RenderChunk(plan, all, new HashSet<int>(), t, new WildsBuilder.Result());
            foreach (MeshFilter f in t.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null) OwnedMeshes.Track(f.gameObject, f.sharedMesh);
            foreach (MeshCollider c in t.GetComponentsInChildren<MeshCollider>(true)) if (c.sharedMesh != null) OwnedMeshes.Track(c.gameObject, c.sharedMesh);
        }

        /// <summary>A crystal of a family as tall as asked, growing out of the ground (world point). It leaves with its owner.</summary>
        public static void Crystal(Transform owner, Vector3 at, float height, float yaw, WarFamily f, int shape = 0, bool cluster = false)
        {
            int first = FirstShape[(int)f];
            string part = (cluster ? "cluster_" : "solo_") + (first + Mathf.Abs(shape) % (f == WarFamily.Void ? 3 : 2));
            LookPart p = LookKit.On ? LookKit.Get(part) : null;
            if (p != null && p.Bounds.size.y > 0.01f)
            {
                float s = height / p.Bounds.size.y;
                Vector3 foot = at - Vector3.up * (p.Bounds.min.y * s + height * 0.05f);
                if (LookField.Add(part, Word(f), Matrix4x4.TRS(foot, Quaternion.Euler(0f, yaw, 0f), Vector3.one * s), owner)) return;
            }
            MeshBuilder b = new MeshBuilder(1);
            int n = cluster ? 4 : 1;
            for (int i = 0; i < n; i++)
            {
                float h = height * (i == 0 ? 1f : 0.45f + 0.1f * i), r = h * 0.13f;
                Quaternion q = QMath.AY(yaw + i * 118f) * QMath.AX(i == 0 ? 4f : 24f);
                b.Cylinder(0, at - Vector3.up * 0.1f, r, r * 1.12f, h * 0.7f, 6, q, false);
                b.Cylinder(0, at - Vector3.up * 0.1f + q * Vector3.up * (h * 0.7f), r * 1.12f, 0.01f, h * 0.34f, 6, q, false);
            }
            Mesh mesh = b.ToMesh("Outland crystal");
            GameObject go = Shapes.MeshObject("Crystal", mesh, new[] { Mats.Emissive(Tone(f), 1.1f) }, owner, true);
            // The mesh was made in world points, so it must not turn with its owner.
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            OwnedMeshes.Track(go, mesh);
        }

        /// <summary>A part of the look kit by its wanted height (world point). False when the parts are not installed.</summary>
        public static bool Kit(string part, string style, Transform owner, Vector3 at, float yaw, float height, float sink = 0.04f)
        {
            LookPart p = LookKit.On ? LookKit.Get(part) : null;
            if (p == null || p.Bounds.size.y < 0.01f) return false;
            float s = height / p.Bounds.size.y;
            return LookField.Add(part, style, Matrix4x4.TRS(at - Vector3.up * (p.Bounds.min.y * s + height * sink), Quaternion.Euler(0f, yaw, 0f), Vector3.one * s), owner);
        }

        /// <summary>Stops drawing an object once it is smaller on the screen than a share of its height.</summary>
        public static void Cull(GameObject go, float share)
        {
            if (go == null) return;
            LODGroup g = go.AddComponent<LODGroup>();
            g.SetLODs(new[] { new LOD(share, go.GetComponentsInChildren<Renderer>()) });
            g.RecalculateBounds();
        }

        /// <summary>A plain solid block (no picture, only collision) in the space of root.</summary>
        public static void Solid(Transform root, Vector3 center, Vector3 size, Quaternion turn)
        {
            GameObject go = new GameObject("Solid");
            go.layer = Layers.World;
            go.transform.SetParent(root, false);
            go.transform.localPosition = center;
            go.transform.localRotation = turn;
            go.AddComponent<BoxCollider>().size = size;
        }

        /// <summary>The collision of a whole shape.</summary>
        public static void Solids(Transform root, List<OutBox> boxes) { for (int i = 0; i < boxes.Count; i++) Solid(root, boxes[i].Center, boxes[i].Size, boxes[i].Turn); }

        /// <summary>A soft point light without shadows in the space of root.</summary>
        public static Light Lamp(Transform root, Vector3 at, Color c, float range, float power)
        {
            GameObject go = new GameObject("Light");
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

        /// <summary>A ring of light with radius 1, standing upright (its hole looks forward).</summary>
        public static Mesh RingMesh
        {
            get
            {
                if (_ring != null) return _ring;
                const int around = 40, sides = 6;
                const float thick = 0.045f;
                Vector3[] v = new Vector3[around * sides], n = new Vector3[around * sides];
                Vector2[] uv = new Vector2[around * sides];
                int[] t = new int[around * sides * 6];
                for (int i = 0; i < around; i++)
                {
                    float a = i / (float)around * Mathf.PI * 2f;
                    Vector3 way = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                    for (int k = 0; k < sides; k++)
                    {
                        float b = k / (float)sides * Mathf.PI * 2f;
                        int at = i * sides + k;
                        n[at] = way * Mathf.Cos(b) + Vector3.forward * Mathf.Sin(b);
                        v[at] = way + n[at] * thick;
                        uv[at] = new Vector2(i * 0.5f, k / (float)sides);
                        int i1 = (i + 1) % around * sides, k1 = (k + 1) % sides, q = at * 6;
                        t[q] = at; t[q + 1] = i1 + k; t[q + 2] = i1 + k1;
                        t[q + 3] = at; t[q + 4] = i1 + k1; t[q + 5] = i * sides + k1;
                    }
                }
                _ring = new Mesh { name = "Outland ring", vertices = v, normals = n, uv = uv, triangles = t };
                _ring.RecalculateBounds();
                _ring.RecalculateTangents();
                return _ring;
            }
        }

        /// <summary>A ring object with a radius; flat on the ground, or upright for a trail.</summary>
        public static Transform Ring(Transform root, Vector3 at, float radius, Material m, bool flat)
        {
            GameObject go = Shapes.MeshObject("Ring", RingMesh, new[] { m }, root, false);
            go.transform.localPosition = at;
            go.transform.localRotation = Quaternion.Euler(flat ? 90f : 0f, 0f, 0f);
            go.transform.localScale = Vector3.one * radius;
            return go.transform;
        }

        // ------------------------------------------------------------------ props (in the space of the builder)

        /// <summary>A round rod between two points.</summary>
        public static void Rod(MeshBuilder b, OutMat mat, Vector3 from, Vector3 to, float radius, int sides)
        {
            Vector3 way = to - from;
            float length = way.magnitude;
            if (length < 0.001f) return;
            b.Cylinder((int)mat, from, radius, radius, length, sides, QMath.FromTo(Vector3.up, way / length), true);
        }

        /// <summary>A bench with a 0.45 m seat.</summary>
        public static void Bench(MeshBuilder b, Vector3 at, float yaw, float length)
        {
            Quaternion q = QMath.AY(yaw);
            b.Box((int)OutMat.Wood, at + Vector3.up * 0.42f, new Vector3(length, 0.08f, 0.42f), q, UVMode.World);
            for (int i = -1; i <= 1; i += 2) b.Box((int)OutMat.Wood, at + q * new Vector3(i * (length * 0.5f - 0.25f), 0.19f, 0f), new Vector3(0.14f, 0.38f, 0.36f), q, UVMode.World);
        }

        /// <summary>A wooden crate with iron corners.</summary>
        public static void Crate(MeshBuilder b, Vector3 at, float yaw, float size)
        {
            Quaternion q = QMath.AY(yaw);
            b.Box((int)OutMat.Wood, at + Vector3.up * size * 0.5f, Vector3.one * size * 0.96f, q, UVMode.World);
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                    b.Box((int)OutMat.Iron, at + q * new Vector3(x * size * 0.47f, size * 0.5f, z * size * 0.47f), new Vector3(size * 0.09f, size, size * 0.09f), q, UVMode.World);
        }

        /// <summary>A lamp: an iron cage with a glowing heart.</summary>
        public static void Lantern(MeshBuilder b, Vector3 at, float size)
        {
            b.Sphere((int)OutMat.Glow, at, new Vector3(0.36f, 0.48f, 0.36f) * size, 6, 8, Quaternion.identity);
            b.Cylinder((int)OutMat.Iron, at + Vector3.up * size * 0.45f, size * 0.42f, size * 0.08f, size * 0.28f, 8, Quaternion.identity, true);
            b.Cylinder((int)OutMat.Iron, at - Vector3.up * size * 0.56f, size * 0.34f, size * 0.34f, size * 0.1f, 8, Quaternion.identity, true);
            for (int i = 0; i < 4; i++)
            {
                Vector3 side = QMath.AY(i * 90f + 45f) * Vector3.forward * size * 0.38f;
                Rod(b, OutMat.Iron, at + side - Vector3.up * size * 0.5f, at + side + Vector3.up * size * 0.5f, size * 0.035f, 4);
            }
        }

        /// <summary>A post with a hanging lamp; returns where the light belongs.</summary>
        public static Vector3 LampPost(MeshBuilder b, Vector3 at, float yaw, float height)
        {
            Vector3 top = at + Vector3.up * (height - 0.15f), arm = top + QMath.AY(yaw) * Vector3.forward * 0.7f;
            Rod(b, OutMat.Wood, at, at + Vector3.up * height, 0.065f, 6);
            Rod(b, OutMat.Wood, top, arm, 0.04f, 5);
            Rod(b, OutMat.Iron, arm, arm - Vector3.up * 0.28f, 0.012f, 4);
            Lantern(b, arm - Vector3.up * 0.42f, 0.27f);
            return arm - Vector3.up * 0.42f;
        }

        /// <summary>A chest with a rounded lid and iron bands.</summary>
        public static void Chest(MeshBuilder b, Vector3 at, float yaw, float size)
        {
            Quaternion q = QMath.AY(yaw);
            b.Box((int)OutMat.Wood, at + Vector3.up * 0.25f * size, new Vector3(1f, 0.5f, 0.6f) * size, q, UVMode.World);
            b.Cylinder((int)OutMat.Wood, at + q * new Vector3(-0.5f, 0.5f, 0f) * size, 0.29f * size, 0.29f * size, size, 12, q * QMath.AZ(-90f), true);
            for (int i = -1; i <= 1; i++) b.Cylinder((int)OutMat.Iron, at + q * new Vector3(i * 0.4f - 0.04f, 0.5f, 0f) * size, 0.305f * size, 0.305f * size, 0.08f * size, 12, q * QMath.AZ(-90f), true);
            for (int i = -1; i <= 1; i++) b.Box((int)OutMat.Iron, at + q * new Vector3(i * 0.4f, 0.25f, 0f) * size, new Vector3(0.08f, 0.51f, 0.62f) * size, q, UVMode.World);
            b.Box((int)OutMat.Glow, at + q * new Vector3(0f, 0.46f, 0.31f) * size, new Vector3(0.12f, 0.16f, 0.05f) * size, q, UVMode.World);
        }

        /// <summary>Stones in a ring with coals and crossed logs: a fire place.</summary>
        public static void FirePlace(MeshBuilder b, Vector3 at, float radius)
        {
            for (int i = 0; i < 9; i++)
            {
                Quaternion q = QMath.AY(i * 40f);
                b.Sphere((int)OutMat.Stone, at + q * Vector3.forward * radius + Vector3.up * 0.09f, new Vector3(0.21f, 0.15f, 0.17f), 5, 7, q);
            }
            b.Sphere((int)OutMat.Coals, at + Vector3.up * 0.03f, new Vector3(radius * 0.82f, 0.10f, radius * 0.82f), 5, 12, Quaternion.identity);
            for (int i = 0; i < 4; i++)
            {
                Vector3 way = QMath.AY(i * 90f + 20f) * Vector3.forward;
                Rod(b, OutMat.Wood, at + way * radius * 0.85f + Vector3.up * 0.06f, at - way * radius * 0.12f + Vector3.up * 0.42f, 0.055f, 6);
            }
        }

        /// <summary>A cloth face that is seen from both sides.</summary>
        public static void Both(MeshBuilder b, OutMat sub, Vector3 a, Vector3 c, Vector3 d, Vector3 e)
        {
            Vector3 n = Vector3.Cross(c - a, e - a).normalized;
            Vector2 ua = Vector2.zero, uc = new Vector2((c - a).magnitude, 0f), ud = new Vector2((c - a).magnitude, (d - c).magnitude), ue = new Vector2(0f, (e - a).magnitude);
            b.Quad((int)sub, a, c, d, e, n, ua, uc, ud, ue);
            b.Quad((int)sub, a, e, d, c, -n, ua, ue, ud, uc);
        }

        /// <summary>A covered wagon: bed, canvas over hoops and four wheels. A broken one leans on a missing wheel.</summary>
        public static void Wagon(MeshBuilder b, Vector3 at, Quaternion q, OutMat canvas, bool broken)
        {
            b.Box((int)OutMat.Wood, at + q * new Vector3(0f, 0.86f, 0f), new Vector3(1.9f, 0.12f, 3.9f), q, UVMode.World);
            for (int i = -1; i <= 1; i += 2)
            {
                b.Box((int)OutMat.Wood, at + q * new Vector3(i * 0.95f, 1.16f, 0f), new Vector3(0.08f, 0.55f, 3.9f), q, UVMode.World);
                b.Box((int)OutMat.Wood, at + q * new Vector3(0f, 1.16f, i * 1.95f), new Vector3(1.9f, 0.55f, 0.08f), q, UVMode.World);
                Rod(b, OutMat.Iron, at + q * new Vector3(-1.1f, 0.62f, i * 1.25f), at + q * new Vector3(1.1f, 0.62f, i * 1.25f), 0.05f, 6);
                for (int k = -1; k <= 1; k += 2)
                {
                    if (broken && i > 0 && k > 0) continue;
                    Vector3 hub = at + q * new Vector3(k * 1.08f, 0.62f, i * 1.25f);
                    for (int s = 0; s < 12; s++)
                    {
                        Vector3 p0 = hub + q * (QMath.AX(s * 30f) * new Vector3(0f, 0.6f, 0f)), p1 = hub + q * (QMath.AX(s * 30f + 30f) * new Vector3(0f, 0.6f, 0f));
                        Rod(b, OutMat.Wood, p0, p1, 0.055f, 5);
                        if ((s & 1) == 0) Rod(b, OutMat.Wood, hub, p0, 0.03f, 4);
                    }
                }
            }
            const int steps = 8;
            for (int s = 0; s < steps; s++)
            {
                float a0 = s / (float)steps * Mathf.PI, a1 = (s + 1) / (float)steps * Mathf.PI;
                for (int k = 0; k < 3; k++)
                {
                    float z0 = -1.95f + k * 1.3f, z1 = z0 + 1.3f, sag0 = k == 0 ? 0f : 0.07f, sag1 = k == 2 ? 0f : 0.07f;
                    Both(b, canvas, at + q * Hoop(a0, z0, sag0), at + q * Hoop(a0, z1, sag1), at + q * Hoop(a1, z1, sag1), at + q * Hoop(a1, z0, sag0));
                }
                for (int k = 0; k < 4; k++) Rod(b, OutMat.Wood, at + q * Hoop(a0, -1.95f + k * 1.3f, 0.05f), at + q * Hoop(a1, -1.95f + k * 1.3f, 0.05f), 0.025f, 4);
            }
            Rod(b, OutMat.Wood, at + q * new Vector3(0f, 0.7f, 1.95f), at + q * new Vector3(0f, broken ? 0.12f : 0.4f, 4.1f), 0.05f, 6);
        }

        private static Vector3 Hoop(float a, float z, float sag) { return new Vector3(Mathf.Cos(a) * (0.98f - sag), 1.42f + Mathf.Sin(a) * (1.02f - sag), z); }
    }
}
