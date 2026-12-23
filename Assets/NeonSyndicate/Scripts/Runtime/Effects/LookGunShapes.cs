using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The small meshes of the gun effects as plain geometry: the muzzle star, the glow around a shot, a burnt out crystal
    /// chip and the chunks of a broken plate. Built once and shared. No engine calls until ToMesh.
    /// </summary>
    public static class LookGunShapes
    {
        /// <summary>Different chunk shapes.</summary>
        public const int ChunkKinds = 3;

        /// <summary>
        /// The muzzle star, one metre across: a star card facing along the barrel and two long blades of light in front of
        /// it. The left half of the picture is the star, the right half the blade.
        /// </summary>
        public static MeshBuilder Star()
        {
            MeshBuilder b = new MeshBuilder(1);
            Card(b, new Vector3(-0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), Vector3.back,
                new Vector2(0.01f, 0f), new Vector2(0.01f, 1f), new Vector2(0.49f, 1f), new Vector2(0.49f, 0f));
            const float w = 0.17f, z0 = -0.06f, z1 = 0.95f;
            Vector2 u0 = new Vector2(0.51f, 0.01f), u1 = new Vector2(0.99f, 0.01f), u2 = new Vector2(0.99f, 0.99f), u3 = new Vector2(0.51f, 0.99f);
            Card(b, new Vector3(-w, 0f, z0), new Vector3(w, 0f, z0), new Vector3(w, 0f, z1), new Vector3(-w, 0f, z1), Vector3.up, u0, u1, u2, u3);
            Card(b, new Vector3(0f, -w, z0), new Vector3(0f, w, z0), new Vector3(0f, w, z1), new Vector3(0f, -w, z1), Vector3.right, u0, u1, u2, u3);
            return b;
        }

        /// <summary>The glow around the head of a shot: three crossed cards, so it reads from every side without turning.</summary>
        public static MeshBuilder Glow()
        {
            MeshBuilder b = new MeshBuilder(1);
            Vector2 a = new Vector2(0f, 0f), c = new Vector2(0f, 1f), d = new Vector2(1f, 1f), e = new Vector2(1f, 0f);
            Card(b, new Vector3(-0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), Vector3.back, a, c, d, e);
            Card(b, new Vector3(-0.5f, 0f, -0.5f), new Vector3(-0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, -0.5f), Vector3.up, a, c, d, e);
            Card(b, new Vector3(0f, -0.5f, -0.5f), new Vector3(0f, 0.5f, -0.5f), new Vector3(0f, 0.5f, 0.5f), new Vector3(0f, -0.5f, 0.5f), Vector3.right, a, c, d, e);
            return b;
        }

        /// <summary>One burnt out chip: a thin splinter of crystal with eight faces, one metre long.</summary>
        public static MeshBuilder Chip()
        {
            MeshBuilder b = new MeshBuilder(1);
            Vector3 top = new Vector3(0.03f, 0.5f, 0f), low = new Vector3(-0.05f, -0.42f, 0.03f);
            Vector3[] ring = { new Vector3(0.20f, 0.06f, 0.02f), new Vector3(0.02f, -0.04f, 0.15f), new Vector3(-0.17f, 0.10f, 0.01f), new Vector3(-0.01f, 0.02f, -0.14f) };
            for (int i = 0; i < ring.Length; i++)
            {
                Vector3 p = ring[i], q = ring[(i + 1) % ring.Length];
                Face(b, top, p, q, Vector3.zero);
                Face(b, low, p, q, Vector3.zero);
            }
            return b;
        }

        /// <summary>One chunk of a broken plate: a thick slab with a torn outline, about one metre across.</summary>
        public static MeshBuilder Chunk(int kind)
        {
            Vector2[] outline;
            switch (Mathf.Abs(kind) % ChunkKinds)
            {
                case 0: outline = new[] { new Vector2(-0.46f, -0.20f), new Vector2(-0.30f, 0.34f), new Vector2(0.08f, 0.24f), new Vector2(0.44f, 0.40f), new Vector2(0.34f, -0.16f), new Vector2(0.02f, -0.36f) }; break;
                case 1: outline = new[] { new Vector2(-0.40f, -0.34f), new Vector2(-0.44f, 0.12f), new Vector2(-0.04f, 0.46f), new Vector2(0.28f, 0.12f), new Vector2(0.46f, -0.28f) }; break;
                default: outline = new[] { new Vector2(-0.48f, 0.02f), new Vector2(-0.14f, 0.38f), new Vector2(0.36f, 0.30f), new Vector2(0.20f, 0.02f), new Vector2(0.42f, -0.34f), new Vector2(-0.22f, -0.30f) }; break;
            }
            MeshBuilder b = new MeshBuilder(1);
            const float half = 0.09f;
            Vector3 front = new Vector3(0f, 0f, half * 1.5f), back = new Vector3(0f, 0f, -half * 1.2f);
            for (int i = 0; i < outline.Length; i++)
            {
                Vector2 p = outline[i], q = outline[(i + 1) % outline.Length];
                Vector3 pf = new Vector3(p.x, p.y, half), qf = new Vector3(q.x, q.y, half);
                Vector3 pb = new Vector3(p.x * 0.9f, p.y * 0.9f, -half), qb = new Vector3(q.x * 0.9f, q.y * 0.9f, -half);
                Face(b, front, pf, qf, Vector3.zero);
                Face(b, back, pb, qb, Vector3.zero);
                Face(b, pf, qf, pb, Vector3.zero);
                Face(b, qf, qb, pb, Vector3.zero);
            }
            return b;
        }

        /// <summary>A card seen from both sides.</summary>
        private static void Card(MeshBuilder b, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 n, Vector2 u0, Vector2 u1, Vector2 u2, Vector2 u3)
        {
            b.Quad(0, p0, p1, p2, p3, n, u0, u1, u2, u3);
            b.Quad(0, p0, p3, p2, p1, -n, u0, u3, u2, u1);
        }

        /// <summary>A flat triangle that always faces away from the inner point.</summary>
        private static void Face(MeshBuilder b, Vector3 p, Vector3 q, Vector3 r, Vector3 inside)
        {
            Vector3 n = Vector3.Cross(q - p, r - p).normalized;
            Vector3 mid = (p + q + r) / 3f;
            if (Vector3.Dot(n, mid - inside) < 0f)
            {
                Vector3 t = q;
                q = r;
                r = t;
                n = -n;
            }
            b.Triangle(0, p, q, r, n, new Vector2(p.x + 0.5f, p.y + 0.5f), new Vector2(q.x + 0.5f, q.y + 0.5f), new Vector2(r.x + 0.5f, r.y + 0.5f));
        }
    }
}
