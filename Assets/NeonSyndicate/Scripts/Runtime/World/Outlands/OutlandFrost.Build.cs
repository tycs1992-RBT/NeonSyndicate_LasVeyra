using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The shapes of the small Frostline places, built from boxes, limbs, facets and the rocks and ice of the wilds.</summary>
    public sealed partial class OutlandFrost
    {
        /// <summary>A root at the origin of the world for pieces of the wilds, below the place.</summary>
        private Transform AtWorld(string name)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(Shell, false);
            t.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            return t;
        }

        private WildPiece Bit(WildPieceKind kind, float x, float z, float yaw, Vector3 size, int seed, bool solid = true)
        {
            return OutlandLook.Piece(kind, OutlandSystem.Surface(World(x, 0f, z)), Yaw + yaw, size, seed, solid);
        }

        private delegate void Shape(MeshBuilder b, List<OutBox> boxes, out Vector3 lamp, out Vector3 find);

        /// <summary>Builds a shape with its collision and remembers where its light and its find are.</summary>
        private void Stand(string name, float share, Shape shape)
        {
            MeshBuilder b = OutlandLook.Builder();
            List<OutBox> boxes = new List<OutBox>();
            shape(b, boxes, out _lamp, out _find);
            OutlandLook.Cull(OutlandLook.Finish(b, Shell, name), share);
            OutlandLook.Solids(Shell, boxes);
        }

        /// <summary>One flat face turned to a side, with its picture laid on it in metres.</summary>
        private static void Face(MeshBuilder b, OutMat mat, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 outward)
        {
            Vector3 n = Vector3.Cross(p2 - p0, p3 - p1);
            if (n.sqrMagnitude < 1e-7f) n = Vector3.Cross(p1 - p0, p2 - p0);
            if (n.sqrMagnitude < 1e-7f) return;
            n.Normalize();
            if (Vector3.Dot(n, outward) < 0f)
            {
                n = -n;
                Vector3 keep = p1;
                p1 = p3;
                p3 = keep;
            }
            Vector3 u = Vector3.Cross(Mathf.Abs(n.y) > 0.8f ? Vector3.forward : Vector3.up, n).normalized, v = Vector3.Cross(n, u);
            b.Quad((int)mat, p0, p1, p2, p3, n, Uv(p0, u, v), Uv(p1, u, v), Uv(p2, u, v), Uv(p3, u, v));
        }

        /// <summary>A facet of rock, or of snow when it lies flat enough to hold it.</summary>
        private static void Crag(MeshBuilder b, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 outward)
        {
            Vector3 n = Vector3.Cross(p2 - p0, p3 - p1).normalized;
            Face(b, Mathf.Abs(n.y) > 0.58f && outward.y > -0.1f ? OutMat.Snow : OutMat.Rock, p0, p1, p2, p3, outward);
        }

        /// <summary>A point of the cave's front between the opening (k 0) and the outer edge (k 4).</summary>
        private static Vector3 Front(Vector3 near, Vector3 far, int j, int k)
        {
            Vector3 p = Vector3.Lerp(near, far, k / 4f);
            if (k == 0 || k == 4) return p;
            float rough = MathUtil.Hash01(j * 7 + k, 53), out_ = (k == 1 ? 0.55f : k == 2 ? 0.95f : 0.45f) * (0.35f + 1.1f * rough);
            return new Vector3(p.x * (0.95f + 0.1f * MathUtil.Hash01(j + k * 19, 57)), p.y * (0.94f + 0.13f * MathUtil.Hash01(j + k * 23, 59)), p.z + out_);
        }

        private static Vector2 Uv(Vector3 p, Vector3 u, Vector3 v) { return new Vector2(Vector3.Dot(p, u), Vector3.Dot(p, v)) * 0.5f; }

        private static void Drift(MeshBuilder b, Vector3 at, float yaw, Vector3 radii) { b.Sphere((int)OutMat.Snow, at - Vector3.up * radii.y * 0.25f, radii, 7, 14, QMath.AY(yaw)); }

        // ------------------------------------------------------------------ the frozen caravan

        public static void CaravanShape(MeshBuilder b, List<OutBox> boxes, out Vector3 lamp, out Vector3 find)
        {
            Vector3[] at = { new Vector3(-5.6f, -0.08f, -1.2f), new Vector3(0.2f, -0.15f, -4.4f), new Vector3(5.8f, -0.05f, -1f) };
            float[] turn = { 68f, 96f, 124f };
            for (int i = 0; i < 3; i++)
            {
                Quaternion q = QMath.AY(turn[i]), lean = q * QMath.AX(i == 1 ? 4f : -1f) * QMath.AZ(i == 1 ? -7f : 2f);
                OutlandLook.Wagon(b, at[i], lean, i == 1 ? OutMat.Red : OutMat.Linen, i == 1);
                b.Sphere((int)OutMat.Snow, at[i] + lean * new Vector3(0f, 2.36f, 0f), new Vector3(0.82f, 0.24f, 1.85f), 7, 14, lean);
                Drift(b, at[i] + q * new Vector3(-1.7f, 0f, 0.3f), turn[i], new Vector3(1.3f, 0.75f, 2.5f));
                Drift(b, at[i] + q * new Vector3(0.6f, 0f, -2.8f), turn[i] + 80f, new Vector3(1f, 0.5f, 1.6f));
                boxes.Add(new OutBox(at[i] + Vector3.up * 1.25f, new Vector3(2.1f, 2.4f, 4.1f), q));
            }
            OutlandLook.Crate(b, new Vector3(2.6f, -0.05f, -2.3f), 20f, 0.8f);
            OutlandLook.Crate(b, new Vector3(3.3f, -0.12f, -1.6f), 64f, 0.6f);
            OutlandLook.Crate(b, new Vector3(-2.4f, -0.1f, 0.9f), 34f, 0.66f);
            find = new Vector3(0.3f, 0f, -1.7f);
            OutlandLook.Chest(b, find, 8f, 1f);
            lamp = OutlandLook.LampPost(b, new Vector3(1.9f, 0f, 0.7f), 200f, 2.9f);
            // A mast with a torn red banner: seen from the road.
            Vector3 mast = new Vector3(-1.6f, 0f, -3f);
            OutlandLook.Rod(b, OutMat.Wood, mast - Vector3.up * 0.3f, mast + new Vector3(0.35f, 7.6f, 0f), 0.09f, 7);
            OutlandLook.Both(b, OutMat.Red, mast + new Vector3(0.36f, 7.4f, 0f), mast + new Vector3(2.7f, 7f, 0.35f), mast + new Vector3(2.2f, 6.1f, 0.3f), mast + new Vector3(0.3f, 6f, 0f));
            boxes.Add(new OutBox(new Vector3(2.9f, 0.4f, -2f), new Vector3(1.5f, 0.8f, 1.2f), QMath.AY(40f)));
            boxes.Add(new OutBox(find + Vector3.up * 0.35f, new Vector3(1f, 0.7f, 0.6f), QMath.AY(8f)));
        }

        private void Caravan()
        {
            Stand("Caravan", 0.012f, CaravanShape);
            OutlandLook.Pieces(AtWorld("Ice"), new List<WildPiece>
            {
                Bit(WildPieceKind.IceSpire, -8.6f, -4.8f, 0f, new Vector3(1.6f, 6.4f, 1.6f), 5),
                Bit(WildPieceKind.IceSpire, 3.6f, -8.2f, 40f, new Vector3(1.4f, 4.9f, 1.4f), 9),
                Bit(WildPieceKind.SnowBoulder, 8.9f, 2.6f, 80f, new Vector3(2.3f, 1.3f, 1.9f), 13),
                Bit(WildPieceKind.SnowBoulder, -8.2f, 2.8f, 20f, new Vector3(1.9f, 1.1f, 1.6f), 17)
            });
        }

        // ------------------------------------------------------------------ the lantern cave

        /// <summary>The mound with the tunnel through it. Mouth takes the points of the opening's edge.</summary>
        public static void CaveShape(MeshBuilder b, List<Vector3> mouth)
        {
            const int N = 11, M = 15;
            Vector3[,] outer = new Vector3[N + 1, M + 1], inner = new Vector3[N + 1, M + 1];
            for (int i = 0; i <= N; i++)
            {
                float t = i / (float)N, k = Mathf.Sqrt(Mathf.Max(0.0004f, 1f - t * t * 0.998f)), room = Mathf.Sin(Mathf.Clamp01(t * 1.25f) * Mathf.PI * 0.62f);
                float shut = Mathf.Sqrt(Mathf.Max(0.0004f, 1f - Mathf.Pow(Mathf.Clamp01(t), 7f) * 0.999f));
                for (int j = 0; j <= M; j++)
                {
                    float a = j / (float)M * Mathf.PI, c = Mathf.Cos(a), s = Mathf.Sin(a);
                    float rough = i == 0 ? 0.95f + 0.1f * MathUtil.Hash01(j, 71) : 0.87f + 0.26f * MathUtil.Hash01(i * 31 + j, 71), fine = 0.94f + 0.12f * MathUtil.Hash01(i * 17 + j, 29);
                    float zo = 5.2f - 13.4f * t + (i == 0 ? 0.9f * s : 0f), zi = 5.2f - 10.2f * t + (i == 0 ? 0.9f * s : 0f);
                    outer[i, j] = new Vector3(c * 6.4f * k * rough, s * 6f * k * rough - 0.35f, zo);
                    inner[i, j] = new Vector3(c * (2.05f + 1.45f * room) * shut * fine, s * (3f + 0.9f * room) * shut * fine - 0.35f, zi);
                }
            }
            for (int i = 0; i < N; i++)
                for (int j = 0; j < M; j++)
                {
                    float a = (j + 0.5f) / M * Mathf.PI;
                    Vector3 way = new Vector3(Mathf.Cos(a), Mathf.Sin(a), i >= N - 2 ? -1f : 0f);
                    Crag(b, outer[i, j], outer[i + 1, j], outer[i + 1, j + 1], outer[i, j + 1], way);
                    Face(b, OutMat.Ice, inner[i, j], inner[i + 1, j], inner[i + 1, j + 1], inner[i, j + 1], new Vector3(-way.x, -way.y, i >= N - 2 ? 1f : 0f));
                    if (i > 0) continue;
                    // The front: broken rock that bulges out over the opening.
                    for (int k = 0; k < 4; k++) Crag(b, Front(inner[0, j], outer[0, j], j, k), Front(inner[0, j + 1], outer[0, j + 1], j + 1, k), Front(inner[0, j + 1], outer[0, j + 1], j + 1, k + 1), Front(inner[0, j], outer[0, j], j, k + 1), Vector3.forward);
                }
            for (int j = 2; j < M - 1; j++) mouth.Add(inner[0, j]);
        }

        /// <summary>What lies in the cave: icicles at the mouth, a fire, a bed, a bench and a chest.</summary>
        public static void CaveThings(MeshBuilder p, List<Vector3> mouth, List<OutBox> boxes, out Vector3 lamp, out Vector3 find)
        {
            for (int j = 0; j < mouth.Count; j++)
            {
                Vector3 top = mouth[j] + Vector3.forward * -0.15f;
                float l = 0.3f + 0.8f * MathUtil.Hash01(j, 91) * Mathf.Sin((j + 1f) / (mouth.Count + 1f) * Mathf.PI);
                p.Cylinder((int)OutMat.Ice, top - Vector3.up * l, 0.008f, 0.085f, l + 0.1f, 6, Quaternion.identity, false);
            }
            lamp = new Vector3(-0.5f, 0.9f, -1.2f);
            OutlandLook.FirePlace(p, new Vector3(-0.5f, 0f, -1.2f), 0.5f);
            OutlandLook.Bench(p, new Vector3(1.35f, 0f, -0.9f), 74f, 1.5f);
            p.Box((int)OutMat.Red, new Vector3(-1.5f, 0.08f, -3f), new Vector3(0.85f, 0.16f, 1.9f), QMath.AY(22f), UVMode.World);
            p.Cylinder((int)OutMat.Linen, new Vector3(-2.1f, 0.24f, -3.6f), 0.13f, 0.13f, 0.75f, 9, QMath.AY(22f) * QMath.AZ(-90f), true);
            OutlandLook.Crate(p, new Vector3(1.9f, 0f, -2.6f), 20f, 0.6f);
            find = new Vector3(0.7f, 0f, -3.6f);
            OutlandLook.Chest(p, find, -10f, 1f);
            OutlandLook.LampPost(p, new Vector3(2.9f, 0f, 7.1f), 300f, 2.7f);
            boxes.Add(new OutBox(find + Vector3.up * 0.35f, new Vector3(1f, 0.7f, 0.6f), QMath.AY(-10f)));
            boxes.Add(new OutBox(new Vector3(1.35f, 0.23f, -0.9f), new Vector3(1.5f, 0.46f, 0.42f), QMath.AY(74f)));
        }

        private void Cave()
        {
            MeshBuilder b = OutlandLook.Builder(), p = OutlandLook.Builder();
            List<Vector3> mouth = new List<Vector3>();
            CaveShape(b, mouth);
            GameObject cave = OutlandLook.Finish(b, Shell, "Cave");
            cave.layer = Layers.World;
            cave.AddComponent<MeshCollider>().sharedMesh = cave.GetComponent<MeshFilter>().sharedMesh;
            OutlandLook.Cull(cave, 0.01f);
            List<OutBox> boxes = new List<OutBox>();
            CaveThings(p, mouth, boxes, out _lamp, out _find);
            OutlandLook.Cull(OutlandLook.Finish(p, Shell, "Cave things"), 0.02f);
            OutlandLook.Solids(Shell, boxes);
            OutlandLook.Crystal(Shell, World(-3.6f, 0f, 6.3f), 1.7f, Yaw, WarFamily.Glass, 1, true);
            OutlandLook.Pieces(AtWorld("Ice"), new List<WildPiece>
            {
                Bit(WildPieceKind.IceSpire, -6.9f, 4.6f, 0f, new Vector3(1.8f, 7.6f, 1.8f), 5),
                Bit(WildPieceKind.IceSpire, 7f, 3.8f, 50f, new Vector3(1.6f, 5.8f, 1.6f), 8),
                Bit(WildPieceKind.IceSpire, 5.6f, -8.4f, 90f, new Vector3(1.9f, 8.6f, 1.9f), 12),
                Bit(WildPieceKind.SnowBoulder, -5f, 7.6f, 30f, new Vector3(2.6f, 1.6f, 2.2f), 19),
                Bit(WildPieceKind.SnowBoulder, 5.4f, 7.6f, 110f, new Vector3(2.1f, 1.2f, 1.8f), 23)
            });
        }

        // ------------------------------------------------------------------ the Rimewatch

        private const float Side = 3.2f, Gap = 2.45f, Rise = 3f;

        private void Tower() { Stand("Tower", 0.008f, TowerShape); }

        public static void TowerShape(MeshBuilder b, List<OutBox> boxes, out Vector3 lamp, out Vector3 find)
        {
            const float top = Rise * 4f;
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                {
                    OutlandLook.Rod(b, OutMat.Wood, new Vector3(x * 2.25f, -0.5f, z * 2.25f), new Vector3(x * 2.2f, top - 0.1f, z * 2.2f), 0.19f, 8);
                    boxes.Add(new OutBox(new Vector3(x * 2.2f, top * 0.5f, z * 2.2f), new Vector3(0.36f, top, 0.36f), Quaternion.identity));
                }
            // Braces and a light inner wall of slats, so the tower reads as solid from afar.
            for (int s = 0; s < 4; s++)
            {
                Quaternion q = QMath.AY(s * 90f);
                for (int l = 0; l < 4; l++)
                {
                    float y = l * Rise;
                    OutlandLook.Rod(b, OutMat.Wood, q * new Vector3(-2.2f, y + 0.2f, 2.2f), q * new Vector3(2.2f, y + Rise - 0.2f, 2.2f), 0.07f, 5);
                    OutlandLook.Rod(b, OutMat.Wood, q * new Vector3(2.2f, y + 0.2f, 2.2f), q * new Vector3(-2.2f, y + Rise - 0.2f, 2.2f), 0.07f, 5);
                    b.Box((int)OutMat.Wood, q * new Vector3(0f, y + Rise - 0.12f, 2.2f), new Vector3(4.6f, 0.16f, 0.16f), q, UVMode.World);
                    for (int k = -3; k <= 3; k++) b.Box((int)OutMat.Wood, q * new Vector3(k * 0.58f, y + 1.35f, 2.02f), new Vector3(0.42f, 2.3f + 0.3f * MathUtil.Hash01(k + l * 9, s), 0.05f), q, UVMode.World);
                }
                boxes.Add(new OutBox(q * new Vector3(0f, top * 0.5f, 2.05f), new Vector3(4.4f, top, 0.12f), q));
                Flight(b, boxes, s);
            }
            // The floor on top leaves the last flight open to the sky.
            const float wide = Side + 0.75f + Gap, mid = (Side + 0.75f - Gap) * 0.5f;
            b.Box((int)OutMat.Wood, new Vector3(mid, top - 0.1f, 0f), new Vector3(wide, 0.2f, (Side + 0.75f) * 2f), Quaternion.identity, UVMode.World);
            boxes.Add(new OutBox(new Vector3(mid, top - 0.1f, 0f), new Vector3(wide, 0.2f, (Side + 0.75f) * 2f), Quaternion.identity));
            float e = Side + 0.72f;
            Rail(b, boxes, new Vector3(-Gap, top, -e), new Vector3(e, top, -e));
            Rail(b, boxes, new Vector3(e, top, -e), new Vector3(e, top, e));
            Rail(b, boxes, new Vector3(e, top, e), new Vector3(-Gap, top, e));
            Rail(b, boxes, new Vector3(-Gap, top, -e), new Vector3(-Gap, top, Gap - 0.05f));
            // The roof, with snow on it and the watch light above.
            Vector3 peak = new Vector3(mid, top + 4.9f, 0f);
            Vector3[] eave = { new Vector3(-Gap - 0.4f, top + 2.9f, -4.4f), new Vector3(4.4f, top + 2.9f, -4.4f), new Vector3(4.4f, top + 2.9f, 4.4f), new Vector3(-Gap - 0.4f, top + 2.9f, 4.4f) };
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = eave[i], q = eave[(i + 1) % 4], way = (p + q) * 0.5f - peak;
                way.y = 0f;
                Face(b, OutMat.Snow, p, q, peak, peak, way.normalized + Vector3.up);
                Face(b, OutMat.Wood, p - Vector3.up * 0.12f, q - Vector3.up * 0.12f, peak - Vector3.up * 0.12f, peak - Vector3.up * 0.12f, -way.normalized - Vector3.up);
                Face(b, OutMat.Snow, p, q, q - Vector3.up * 0.12f, p - Vector3.up * 0.12f, way);
                OutlandLook.Rod(b, OutMat.Wood, new Vector3(i == 0 || i == 3 ? -Gap + 0.1f : 3.8f, top, i < 2 ? -3.8f : 3.8f), new Vector3(i == 0 || i == 3 ? -Gap + 0.1f : 3.8f, top + 3.15f, i < 2 ? -3.8f : 3.8f), 0.1f, 6);
            }
            OutlandLook.Rod(b, OutMat.Iron, peak - Vector3.up * 0.2f, peak + Vector3.up * 0.6f, 0.06f, 6);
            OutlandLook.Lantern(b, peak + Vector3.up * 1.2f, 1.1f);
            OutlandLook.Lantern(b, new Vector3(mid, top + 2.5f, 0f), 0.4f);
            lamp = new Vector3(mid, top + 2.2f, 0f);
            find = new Vector3(2.7f, top, -2.7f);
            OutlandLook.Chest(b, find, -45f, 1f);
            OutlandLook.Bench(b, new Vector3(1f, top, 2.9f), 0f, 2.2f);
            // A spyglass on a stand, turned to the city.
            Vector3 glass = new Vector3(3.1f, top, 1.2f);
            OutlandLook.Rod(b, OutMat.Iron, glass, glass + Vector3.up * 1.2f, 0.04f, 6);
            OutlandLook.Rod(b, OutMat.Iron, glass + new Vector3(-0.35f, 1.2f, 0f), glass + new Vector3(0.45f, 1.36f, 0f), 0.07f, 8);
            Drift(b, new Vector3(3.8f, 0f, -4.6f), 20f, new Vector3(2.4f, 0.7f, 1.6f));
            Drift(b, new Vector3(-4.8f, 0f, -2.2f), 80f, new Vector3(2.6f, 0.8f, 1.5f));
            boxes.Add(new OutBox(find + Vector3.up * 0.35f, new Vector3(1f, 0.7f, 0.6f), QMath.AY(-45f)));
        }

        /// <summary>One outside flight of stairs and the landing at its end; four of them lead once around the tower.</summary>
        private static void Flight(MeshBuilder b, List<OutBox> boxes, int s)
        {
            Quaternion q = QMath.AY(s * 90f);
            float y = s * Rise, slope = Mathf.Atan2(Rise, Gap * 2f) * Mathf.Rad2Deg, long_ = Mathf.Sqrt(Rise * Rise + Gap * Gap * 4f);
            const int steps = 12;
            for (int i = 0; i < steps; i++)
                b.Box((int)OutMat.Wood, q * new Vector3(-Gap + (i + 0.5f) * Gap * 2f / steps, y + (i + 1) * Rise / steps - 0.05f, Side), new Vector3(0.46f, 0.1f, 1.4f), q, UVMode.World);
            for (int k = -1; k <= 1; k += 2) OutlandLook.Rod(b, OutMat.Wood, q * new Vector3(-Gap, y - 0.05f, Side + k * 0.62f), q * new Vector3(Gap, y + Rise - 0.15f, Side + k * 0.62f), 0.09f, 6);
            Quaternion tilt = q * QMath.AZ(slope);
            // The ramp under the steps: its top runs from the foot of the first step to the landing.
            Vector3 ramp = q * new Vector3(0f, y + Rise * 0.5f, Side) - tilt * Vector3.up * 0.1f;
            boxes.Add(new OutBox(ramp, new Vector3(long_ + 0.1f, 0.2f, 1.5f), tilt));
            boxes.Add(new OutBox(q * new Vector3(0f, y + Rise * 0.5f + 0.5f, Side + 0.74f), new Vector3(long_, 1f, 0.06f), tilt));
            Vector3 land = q * new Vector3(Side, y + Rise - 0.1f, Side);
            b.Box((int)OutMat.Wood, land, new Vector3(1.5f, 0.2f, 1.5f), q, UVMode.World);
            boxes.Add(new OutBox(land, new Vector3(1.5f, 0.2f, 1.5f), q));
            OutlandLook.Rod(b, OutMat.Wood, q * new Vector3(Side + 0.55f, -0.4f, Side + 0.55f), q * new Vector3(Side + 0.55f, y + Rise + 1f, Side + 0.55f), 0.1f, 6);
            Rail(b, boxes, q * new Vector3(-Gap, y, Side + 0.72f), q * new Vector3(Gap, y + Rise, Side + 0.72f), false);
            Rail(b, boxes, q * new Vector3(Gap, y + Rise, Side + 0.72f), q * new Vector3(Side + 0.72f, y + Rise, Side + 0.72f));
            Rail(b, boxes, q * new Vector3(Side + 0.72f, y + Rise, Side + 0.72f), q * new Vector3(Side + 0.72f, y + Rise, Gap));
        }

        /// <summary>A rail with posts; solid ones stop a step over the edge.</summary>
        private static void Rail(MeshBuilder b, List<OutBox> boxes, Vector3 from, Vector3 to, bool solid = true)
        {
            Vector3 way = to - from;
            int n = Mathf.Max(1, Mathf.RoundToInt(way.magnitude / 1.5f));
            for (int i = 0; i <= n; i++) OutlandLook.Rod(b, OutMat.Wood, from + way * (i / (float)n), from + way * (i / (float)n) + Vector3.up * 1.02f, 0.045f, 5);
            OutlandLook.Rod(b, OutMat.Wood, from + Vector3.up, to + Vector3.up, 0.05f, 5);
            OutlandLook.Rod(b, OutMat.Wood, from + Vector3.up * 0.52f, to + Vector3.up * 0.52f, 0.035f, 5);
            if (!solid) return;
            boxes.Add(new OutBox((from + to) * 0.5f + Vector3.up * 0.5f, new Vector3(0.06f, 1f, way.magnitude), QMath.AY(MathUtil.YawOf(way))));
        }

        // ------------------------------------------------------------------ the warm well

        public static void SpringShape(MeshBuilder b, List<OutBox> boxes, out Vector3 lamp, out Vector3 find)
        {
            lamp = new Vector3(0f, 0.7f, 0f);
            for (int i = 0; i < 15; i++)
            {
                Quaternion q = QMath.AY(i * 24f);
                float h = 0.34f + 0.3f * MathUtil.Hash01(i, 41);
                if (i == 0 || i == 1) continue;
                b.Sphere((int)OutMat.Stone, q * new Vector3(0f, 0.02f, 4.7f), new Vector3(0.95f, h, 0.62f), 6, 10, q);
                b.Sphere((int)OutMat.Snow, q * new Vector3(0f, h * 0.72f, 4.75f), new Vector3(0.72f, h * 0.4f, 0.44f), 5, 9, q);
            }
            for (int i = 0; i < 3; i++) b.Box((int)OutMat.Wood, new Vector3(1.05f, 0.1f, 5.3f + i * 0.42f), new Vector3(2.2f, 0.09f, 0.36f), QMath.AY(12f), UVMode.World);
            OutlandLook.Bench(b, new Vector3(-3.3f, 0f, 6.2f), -28f, 2f);
            // The find of the well is its post lamp: there is nothing to take here.
            find = OutlandLook.LampPost(b, new Vector3(3.5f, 0f, 6f), 210f, 2.8f);
            // A rack with two warm towels.
            Vector3 rack = new Vector3(-5.6f, 0f, 4.4f);
            for (int i = -1; i <= 1; i += 2) OutlandLook.Rod(b, OutMat.Wood, rack + new Vector3(i * 0.7f, 0f, 0f), rack + new Vector3(i * 0.7f, 1.5f, 0f), 0.05f, 6);
            OutlandLook.Rod(b, OutMat.Wood, rack + new Vector3(-0.8f, 1.45f, 0f), rack + new Vector3(0.8f, 1.45f, 0f), 0.04f, 6);
            for (int i = 0; i < 2; i++) OutlandLook.Both(b, i == 0 ? OutMat.Red : OutMat.Linen, rack + new Vector3(-0.6f + i * 0.65f, 1.46f, 0.03f), rack + new Vector3(-0.1f + i * 0.65f, 1.46f, 0.03f), rack + new Vector3(-0.1f + i * 0.65f, 0.6f, 0.12f), rack + new Vector3(-0.6f + i * 0.65f, 0.62f, 0.12f));
            boxes.Add(new OutBox(new Vector3(-3.3f, 0.23f, 6.2f), new Vector3(2f, 0.46f, 0.42f), QMath.AY(-28f)));
        }

        private void Spring()
        {
            Stand("Warm well", 0.015f, SpringShape);
            OutlandLook.Crystal(Shell, World(-3.9f, 0f, -4.6f), 2.6f, Yaw + 60f, WarFamily.Glass, 0, true);
            OutlandLook.Crystal(Shell, World(4.4f, 0f, -4.2f), 1.8f, Yaw + 160f, WarFamily.Glass, 1, true);
            OutlandLook.Pieces(AtWorld("Water"), new List<WildPiece>
            {
                Bit(WildPieceKind.Pond, 0f, 0f, 0f, new Vector3(8.4f, 0.1f, 8.4f), 3, false),
                Bit(WildPieceKind.SnowBoulder, 0.4f, -7.4f, 15f, new Vector3(3.6f, 2.6f, 2.6f), 31),
                Bit(WildPieceKind.SnowBoulder, -7f, -3.2f, 95f, new Vector3(2.7f, 1.8f, 2.2f), 37),
                Bit(WildPieceKind.IceSpire, 7.2f, -4f, 15f, new Vector3(1.6f, 6.8f, 1.6f), 43)
            });
        }

        // ------------------------------------------------------------------ the fallen courier

        private void Wreck()
        {
            List<WildPiece> bits = new List<WildPiece>
            {
                Bit(WildPieceKind.WreckHull, 0f, -1f, 74f, new Vector3(5.4f, 4.7f, 17f), 21),
                Bit(WildPieceKind.WreckFin, -4.6f, 5.4f, 20f, new Vector3(0.6f, 5.2f, 6.4f), 25),
                Bit(WildPieceKind.WreckFin, 8.6f, 3.6f, -50f, new Vector3(0.5f, 2.6f, 4.6f), 27),
                Bit(WildPieceKind.IceSpire, -9.2f, -4.4f, 0f, new Vector3(1.5f, 5.6f, 1.5f), 33),
                Bit(WildPieceKind.SnowBoulder, 6.4f, -6.4f, 60f, new Vector3(2.8f, 1.6f, 2.2f), 39),
                Bit(WildPieceKind.SnowBoulder, -5.4f, -7f, 130f, new Vector3(2.2f, 1.3f, 1.9f), 45)
            };
            OutlandLook.Pieces(AtWorld("Hull"), bits);
            Stand("Courier", 0.015f, WreckShape);
            OutlandLook.Crystal(Shell, World(-6.6f, 0f, 1.6f), 2.3f, Yaw, WarFamily.Storm, 0, true);
        }

        public static void WreckShape(MeshBuilder b, List<OutBox> boxes, out Vector3 lamp, out Vector3 find)
        {
            Drift(b, new Vector3(-3.4f, 0f, 2.2f), 70f, new Vector3(1.6f, 0.8f, 3.4f));
            Drift(b, new Vector3(5.2f, 0f, -3.6f), 60f, new Vector3(1.8f, 0.9f, 3f));
            find = new Vector3(2.1f, 0f, 3.2f);
            Quaternion q = QMath.AY(12f);
            // The hold: an iron box torn half out of the hull.
            b.Box((int)OutMat.Rust, find + new Vector3(0f, 0.75f, -0.75f), new Vector3(2f, 1.5f, 1.6f), q, UVMode.World);
            b.Box((int)OutMat.Iron, find + q * new Vector3(0f, 0.75f, 0.09f) - Vector3.forward * 0.02f, new Vector3(1.7f, 1.2f, 0.08f), q, UVMode.World);
            b.Box((int)OutMat.Glow, find + q * new Vector3(0.55f, 0.95f, 0.15f), new Vector3(0.2f, 0.3f, 0.06f), q, UVMode.World);
            for (int i = 0; i < 4; i++) OutlandLook.Rod(b, OutMat.Iron, find + q * new Vector3(-0.8f + i * 0.53f, 0.2f, 0.16f), find + q * new Vector3(-0.8f + i * 0.53f, 1.3f, 0.16f), 0.03f, 5);
            OutlandLook.Crate(b, new Vector3(-0.8f, -0.05f, 5.2f), 24f, 0.72f);
            OutlandLook.Crate(b, new Vector3(4.9f, -0.1f, 4.6f), 70f, 0.6f);
            OutlandLook.Crate(b, new Vector3(0.6f, -0.2f, 7f), 48f, 0.66f);
            lamp = new Vector3(3.1f, 1.7f, 3.4f);
            OutlandLook.Lantern(b, lamp, 0.34f);
            OutlandLook.Rod(b, OutMat.Iron, new Vector3(3.1f, 0f, 3.4f), new Vector3(3.1f, 1.5f, 3.4f), 0.035f, 5);
            boxes.Add(new OutBox(find + new Vector3(0f, 0.75f, -0.75f), new Vector3(2f, 1.5f, 1.6f), q));
        }
    }
}
