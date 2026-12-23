using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The stone pieces: statues, wells, shrines, blocks, broken slabs, column drums, and the puddles.</summary>
    public static partial class AvenueMeshes
    {
        /// <summary>A robed figure on a plinth: 0 with a staff, 1 with a sword before it, 2 with a bowl in both hands.</summary>
        private static void Statue(MeshBuilder b, Vector3 at, Quaternion q, int look, float s)
        {
            Box(b, Stone, at, q, V(0f, 0.11f, 0f) * s, V(1.15f, 0.22f, 1.15f) * s);
            Box(b, Stone, at, q, V(0f, 0.62f, 0f) * s, V(0.84f, 0.82f, 0.84f) * s);
            Box(b, Pale, at, q, V(0f, 1.09f, 0f) * s, V(1.0f, 0.13f, 1.0f) * s);
            Box(b, Gilt, at, q, V(0f, 0.68f, 0.43f) * s, V(0.42f, 0.2f, 0.02f) * s);
            Vector3 foot = at + Vector3.up * 1.15f * s;
            // The robe widens to the ground in folds; ten sides read as cloth cut in stone.
            b.Cylinder(Pale, foot, 0.36f * s, 0.27f * s, 0.62f * s, 10, q, false, UVMode.World);
            b.Cylinder(Pale, foot + Vector3.up * 0.62f * s, 0.27f * s, 0.215f * s, 0.42f * s, 10, q, false, UVMode.World);
            b.Cylinder(Pale, foot + Vector3.up * 1.04f * s, 0.215f * s, 0.27f * s, 0.32f * s, 10, q, true, UVMode.World);
            for (int i = 0; i < 5; i++)
            {
                Quaternion t = QMath.AY(-70f + i * 35f);
                Rod(b, Pale, foot, q, t * V(0f, 0f, 0.35f) * s, t * V(0f, 1.0f, 0.215f) * s, 0.045f * s, 0.02f * s, 5);
            }
            b.Sphere(Pale, foot + Vector3.up * 1.36f * s, V(0.3f, 0.12f, 0.2f) * s, 4, 10, q);
            // Hood and face.
            b.Sphere(Pale, foot + (Vector3.up * 1.6f + q * V(0f, 0f, 0.02f)) * s, V(0.12f, 0.15f, 0.13f) * s, 5, 8, q);
            b.Cylinder(Pale, foot + (Vector3.up * 1.5f + q * V(0f, 0f, -0.05f)) * s, 0.17f * s, 0.05f * s, 0.32f * s, 8, q * QMath.AX(-8f), true, UVMode.World);
            Vector3 r0 = V(0.27f, 1.33f, 0f), l0 = V(-0.27f, 1.33f, 0f), r1, l1, r2, l2;
            if (look == 0) { r1 = V(0.36f, 1.08f, 0.1f); r2 = V(0.36f, 1.2f, 0.32f); l1 = V(-0.33f, 1.04f, 0.04f); l2 = V(-0.2f, 0.86f, 0.22f); }
            else if (look == 1) { r1 = V(0.33f, 1.02f, 0.1f); r2 = V(0.05f, 0.98f, 0.33f); l1 = V(-0.33f, 1.02f, 0.1f); l2 = V(-0.05f, 0.95f, 0.33f); }
            else { r1 = V(0.34f, 1.06f, 0.14f); r2 = V(0.15f, 1.14f, 0.4f); l1 = V(-0.34f, 1.06f, 0.14f); l2 = V(-0.15f, 1.14f, 0.4f); }
            Rod(b, Pale, foot, q, r0 * s, r1 * s, 0.085f * s, 0.075f * s, 6);
            Rod(b, Pale, foot, q, r1 * s, r2 * s, 0.085f * s, 0.05f * s, 6);
            Rod(b, Pale, foot, q, l0 * s, l1 * s, 0.085f * s, 0.075f * s, 6);
            Rod(b, Pale, foot, q, l1 * s, l2 * s, 0.085f * s, 0.05f * s, 6);
            if (look == 0)
            {
                Rod(b, Iron, foot, q, V(0.36f, 0f, 0.34f) * s, V(0.36f, 1.86f, 0.34f) * s, 0.022f * s, 0.02f * s, 6);
                b.Cylinder(Violet, foot + (q * V(0.36f, 1.84f, 0.34f)) * s, 0.055f * s, 0.005f, 0.22f * s, 5, q, false);
            }
            else if (look == 1)
            {
                Box(b, Iron, foot, q, V(0f, 0.5f, 0.38f) * s, V(0.09f, 0.98f, 0.025f) * s);
                Box(b, Gilt, foot, q, V(0f, 0.97f, 0.38f) * s, V(0.34f, 0.05f, 0.05f) * s);
            }
            else
            {
                b.Cylinder(Gilt, foot + (q * V(0f, 1.12f, 0.42f)) * s, 0.06f * s, 0.17f * s, 0.11f * s, 9, q, true, UVMode.World);
                b.Sphere(Glow, foot + (q * V(0f, 1.25f, 0.42f)) * s, V(0.09f, 0.06f, 0.09f) * s, 3, 7, q);
            }
        }

        private static void Well(MeshBuilder b, Vector3 at, Quaternion q, GRand r)
        {
            for (int layer = 0; layer < 2; layer++)
                for (int i = 0; i < 10; i++)
                {
                    Quaternion t = QMath.AY(i * 36f + layer * 18f);
                    Box(b, Stone, at, q, t * V(0f, 0.2f + layer * 0.37f, 0.72f), V(0.49f, 0.36f, 0.27f), t * QMath.AY(r.Range(-3f, 3f)));
                }
            for (int i = 0; i < 10; i++) { Quaternion t = QMath.AY(i * 36f + 9f); Box(b, Pale, at, q, t * V(0f, 0.8f, 0.72f), V(0.5f, 0.1f, 0.36f), t); }
            b.Cylinder(Water, at + Vector3.up * 0.3f, 0.62f, 0.62f, 0.05f, 12, q, true, UVMode.World);
            for (int x = -1; x <= 1; x += 2)
            {
                Box(b, Wood, at, q, V(x * 0.78f, 1.42f, 0f), V(0.13f, 1.35f, 0.13f));
                Box(b, Wood, at, q, V(x * 0.78f, 2.1f, 0f), V(0.1f, 0.1f, 1.5f));
            }
            Rod(b, Wood, at, q, V(-0.84f, 1.62f, 0f), V(0.84f, 1.62f, 0f), 0.075f, 0.075f, 8);
            Rod(b, Iron, at, q, V(0.84f, 1.62f, 0f), V(1.02f, 1.62f, 0f), 0.02f, 0.02f, 5);
            Rod(b, Iron, at, q, V(1.0f, 1.62f, 0f), V(1.0f, 1.36f, 0.1f), 0.02f, 0.02f, 5);
            Rod(b, Linen, at, q, V(0.1f, 1.6f, 0.07f), V(0.1f, 1.12f, 0.07f), 0.014f, 0.014f, 4);
            b.Cylinder(Wood, at + q * V(0.1f, 0.86f, 0.07f), 0.11f, 0.14f, 0.26f, 9, q, true, UVMode.World);
            // A small shingled roof.
            for (int side = -1; side <= 1; side += 2)
                for (int k = 0; k < 3; k++)
                    Box(b, k == 1 ? Wood : Wood, at, q, V(0f, 2.66f - k * 0.23f, side * (0.13f + k * 0.29f)), V(2.05f - k * 0.03f, 0.045f, 0.37f), QMath.AX(side * 38f));
            Rod(b, Wood, at, q, V(-1.05f, 2.76f, 0f), V(1.05f, 2.76f, 0f), 0.05f, 0.05f, 6);
        }

        private static void Shrine(MeshBuilder b, Vector3 at, Quaternion q, int look)
        {
            Box(b, Stone, at, q, V(0f, 0.1f, 0.08f), V(1.75f, 0.2f, 1.25f));
            Box(b, Stone, at, q, V(0f, 0.29f, 0f), V(1.45f, 0.18f, 0.95f));
            Box(b, Pale, at, q, V(0f, 0.62f, 0.05f), V(1.12f, 0.48f, 0.66f));
            Box(b, Pale, at, q, V(0f, 0.9f, 0.08f), V(1.28f, 0.08f, 0.8f));
            // The niche: back, two shafts and a pointed gable in steps.
            Box(b, Stone, at, q, V(0f, 1.6f, -0.24f), V(1.05f, 1.35f, 0.14f));
            for (int x = -1; x <= 1; x += 2)
            {
                b.Cylinder(Pale, at + q * V(x * 0.5f, 0.94f, 0.12f), 0.08f, 0.07f, 1.1f, 8, q, true, UVMode.World);
                Box(b, Pale, at, q, V(x * 0.5f, 2.08f, 0.02f), V(0.24f, 0.12f, 0.6f));
                Box(b, Stone, at, q, V(x * 0.29f, 2.4f, -0.02f), V(0.16f, 0.86f, 0.62f), QMath.AZ(x * 42f));
            }
            b.Cylinder(Gilt, at + q * V(0f, 2.68f, 0f), 0.06f, 0.004f, 0.42f, 6, q, true);
            int glow = look == 0 ? Violet : Sea;
            b.Cylinder(glow, at + q * V(0f, 1.0f, -0.02f), 0.05f, 0.15f, 0.2f, 6, q, false);
            b.Cylinder(glow, at + q * V(0f, 1.2f, -0.02f), 0.15f, 0.01f, 0.55f, 6, q, false);
            for (int i = 0; i < 6; i++) Candle(b, at + q * V(-0.5f + i * 0.2f, 0.94f, 0.33f + 0.05f * (i % 2)), 0.1f + 0.05f * ((i * 7) % 3));
        }

        private static void Candle(MeshBuilder b, Vector3 at, float high)
        {
            b.Cylinder(Linen, at, 0.032f, 0.03f, high, 6, QMath.Identity, true);
            b.Cylinder(Glow, at + Vector3.up * (high + 0.012f), 0.017f, 0.002f, 0.07f, 4, QMath.Identity, false);
        }

        private static void Candles(MeshBuilder b, Vector3 at, Quaternion q, int look, GRand r)
        {
            Box(b, Stone, at, q, V(0f, 0.09f, 0f), V(0.7f, 0.18f, 0.4f), QMath.AY(r.Range(-8f, 8f)));
            for (int i = 0; i < 6; i++) Candle(b, at + q * V(-0.25f + (i % 3) * 0.24f + r.Range(-0.03f, 0.03f), i < 4 ? 0.18f : 0f, i < 3 ? -0.08f : i == 3 ? 0.1f : 0.32f), r.Range(0.09f, 0.26f));
        }

        private static void Blocks(MeshBuilder b, Vector3 at, Quaternion q, int look, GRand r)
        {
            for (int i = 0; i < 3; i++) Box(b, Pale, at, q, V(-0.7f + i * 0.7f, 0.24f, r.Range(-0.05f, 0.05f)), V(0.64f, 0.42f, 0.6f), QMath.AY(r.Range(-6f, 6f)));
            Box(b, Wood, at, q, V(0f, 0.02f, 0.2f), V(2.2f, 0.06f, 0.09f));
            Box(b, Wood, at, q, V(0f, 0.02f, -0.2f), V(2.2f, 0.06f, 0.09f));
            Box(b, Pale, at, q, V(-0.36f, 0.66f, 0.02f), V(0.64f, 0.4f, 0.58f), QMath.AY(r.Range(-9f, 9f)));
            if (look == 0) { Box(b, Pale, at, q, V(0.35f, 0.65f, 0f), V(0.6f, 0.38f, 0.56f), QMath.AY(r.Range(-9f, 9f))); return; }
            Box(b, Pale, at, q, V(0.95f, 0.2f, 0.72f), V(0.6f, 0.4f, 0.55f), QMath.Euler(0f, 34f, 0f));
            Box(b, Stone, at, q, V(-0.5f, 1.02f, 0f), V(0.44f, 0.32f, 0.44f), QMath.AY(20f));
        }

        private static void Trestle(MeshBuilder b, Vector3 at, Quaternion q)
        {
            for (int x = -1; x <= 1; x += 2)
            {
                Box(b, Wood, at, q, V(x * 0.62f, 0.62f, 0f), V(0.1f, 0.09f, 0.95f));
                for (int z = -1; z <= 1; z += 2) Box(b, Wood, at, q, V(x * 0.62f, 0.31f, z * 0.34f), V(0.07f, 0.64f, 0.07f), QMath.AX(z * -12f));
            }
            Box(b, Wood, at, q, V(0f, 0.7f, 0f), V(1.75f, 0.07f, 0.8f));
            // The work: a capital, its upper half already carved.
            Box(b, Pale, at, q, V(-0.1f, 0.85f, 0f), V(0.5f, 0.22f, 0.5f));
            b.Cylinder(Pale, at + q * V(-0.1f, 0.96f, 0f), 0.19f, 0.31f, 0.26f, 8, q, true, UVMode.World);
            Box(b, Pale, at, q, V(-0.1f, 1.26f, 0f), V(0.62f, 0.09f, 0.62f), QMath.AY(3f));
            Box(b, Wood, at, q, V(0.55f, 0.78f, 0.12f), V(0.09f, 0.1f, 0.16f));
            Rod(b, Wood, at, q, V(0.55f, 0.77f, 0.12f), V(0.62f, 0.76f, -0.2f), 0.016f, 0.014f, 5);
            Rod(b, Iron, at, q, V(0.36f, 0.75f, -0.25f), V(0.6f, 0.75f, -0.31f), 0.014f, 0.008f, 5);
            for (int i = 0; i < 5; i++) Box(b, Pale, at, q, V(-0.6f + i * 0.33f, 0.04f, 0.62f + 0.1f * (i % 2)), V(0.13f, 0.08f, 0.1f), QMath.Euler(i * 13f, i * 47f, 9f));
        }

        private static void Hoist(MeshBuilder b, Vector3 at, Quaternion q)
        {
            for (int i = 0; i < 3; i++) { Quaternion t = QMath.AY(i * 120f); Rod(b, Wood, at, q, t * V(0f, 0f, 1.0f), t * V(0f, 3.1f, -0.06f), 0.06f, 0.045f, 6); }
            b.Cylinder(Iron, at + Vector3.up * 2.82f, 0.09f, 0.09f, 0.12f, 8, q, true, UVMode.World);
            Rod(b, Linen, at, q, V(0f, 2.85f, 0f), V(0f, 1.32f, 0f), 0.016f, 0.016f, 4);
            Rod(b, Linen, at, q, V(0f, 2.8f, 0f), V(0.52f, 1.1f, 0.16f), 0.012f, 0.012f, 4);
            Box(b, Pale, at, q, V(0f, 0.98f, 0f), V(0.6f, 0.44f, 0.48f), QMath.AY(17f));
            Box(b, Linen, at, q, V(0f, 0.98f, 0f), V(0.62f, 0.46f, 0.05f), QMath.AY(17f));
            Box(b, Pale, at, q, V(0.1f, 0.2f, 0.05f), V(0.7f, 0.4f, 0.6f), QMath.AY(-8f));
        }

        /// <summary>Worn slabs: 0 a flat ring round a well, 1 slabs thrown up by something from below.</summary>
        private static void Slabs(MeshBuilder b, Vector3 at, Quaternion q, int look, float radius, GRand r)
        {
            if (look == 0)
            {
                for (int ring = 0; ring < 2; ring++)
                {
                    int n = ring == 0 ? 9 : 13;
                    float d = ring == 0 ? 1.12f : radius * 0.93f;
                    for (int i = 0; i < n; i++)
                    {
                        if (ring == 1 && r.Chance(0.22f)) continue;
                        Quaternion t = QMath.AY(i * 360f / n + ring * 9f);
                        Box(b, i % 4 == 1 ? Pale : Stone, at, q, t * V(0f, 0.015f + r.Range(0f, 0.012f), d), V(6.2832f * d / n * 0.95f, 0.06f, ring == 0 ? 0.62f : 0.66f), t * QMath.Euler(r.Range(-1.2f, 1.2f), r.Range(-4f, 4f), 0f));
                    }
                }
                return;
            }
            for (int i = 0; i < 9; i++)
            {
                Quaternion t = QMath.AY(i * 40f + r.Range(-9f, 9f));
                float d = radius * r.Range(0.5f, 0.82f), lean = Mathf.Lerp(34f, 8f, (d / radius - 0.5f) / 0.32f);
                Box(b, i % 3 == 0 ? Pale : Stone, at, q, t * V(0f, 0.07f + lean * 0.0045f, d), V(r.Range(0.5f, 0.9f), 0.1f, r.Range(0.45f, 0.75f)), t * QMath.Euler(lean, r.Range(-16f, 16f), r.Range(-6f, 6f)));
            }
        }

        private static void Puddle(MeshBuilder b, Vector3 at, Quaternion q, int look, float size)
        {
            const int n = 14;
            Vector3 middle = at + Vector3.up * 0.022f;
            for (int i = 0; i < n; i++)
            {
                Vector3 c = middle + q * Edge(i, look, size), d = middle + q * Edge(i + 1, look, size);
                b.Triangle(Water, middle, c, d, Vector3.up, new Vector2(middle.x, middle.z) * 0.4f, new Vector2(c.x, c.z) * 0.4f, new Vector2(d.x, d.z) * 0.4f);
            }
        }

        private static Vector3 Edge(int i, int look, float size)
        {
            float a = (i % 14) * 6.2832f / 14f, r = size * (0.8f + 0.17f * Mathf.Sin(a * 2f + look * 1.7f) + 0.09f * Mathf.Sin(a * 3f + look * 0.9f));
            return V(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r * 0.72f);
        }

        /// <summary>Drums of a column: 0 two that lie together, 1 a stump that still stands on its base.</summary>
        private static void Drum(MeshBuilder b, Vector3 at, Quaternion q, int look, GRand r)
        {
            if (look == 1)
            {
                Box(b, Stone, at, q, V(0f, 0.1f, 0f), V(1.05f, 0.2f, 1.05f));
                b.Cylinder(Pale, at + Vector3.up * 0.2f, 0.47f, 0.4f, 0.14f, 12, q, true, UVMode.World);
                b.Cylinder(Stone, at + Vector3.up * 0.34f, 0.37f, 0.355f, 0.8f, 12, q, true, UVMode.World);
                b.Cylinder(Stone, at + Vector3.up * 1.15f, 0.355f, 0.34f, 0.62f + r.Range(0f, 0.5f), 12, q * QMath.Euler(1.4f, 23f, -1.8f), true, UVMode.World);
                return;
            }
            b.Cylinder(Stone, at + q * V(-0.3f, 0f, -0.1f), 0.42f, 0.4f, 0.62f, 12, q, true, UVMode.World);
            b.Cylinder(Stone, at + q * V(0.28f, 0.38f, 0.45f), 0.4f, 0.4f, 0.6f, 12, q * QMath.Euler(86f, 62f, 0f), true, UVMode.World);
        }
    }
}
