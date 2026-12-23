using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The surfaces of the own pieces. The first ten are those of LookLifeProps, so its benches and crates fit in.</summary>
    public enum AvenueMat { Wood, Metal, Rust, Red, Teal, Linen, Stone, Iron, Glow, Coals, Gilt, Violet, Sea, Soil, Water, Pale }

    /// <summary>
    /// Builds the pieces the kit does not have: stalls, carts, wells, statues, shrines, lamps, banners, walls and puddles.
    /// Everything of one square of ground goes into one mesh. Pure maths, so a worker thread can do it and a test can count it.
    /// </summary>
    public static partial class AvenueMeshes
    {
        /// <summary>How many surfaces a builder for own pieces needs (one per AvenueMat).</summary>
        public const int Surfaces = 16;
        private const int Wood = 0, Red = 3, Teal = 4, Linen = 5, Stone = 6, Iron = 7, Glow = 8, Gilt = 10, Violet = 11, Sea = 12, Soil = 13, Water = 14, Pale = 15;

        /// <summary>Adds one own piece at its place.</summary>
        public static void Add(MeshBuilder b, AvenuePiece p)
        {
            Quaternion q = QMath.AY(p.Yaw);
            float s = p.Scale.x;
            GRand r = new GRand(Mathf.RoundToInt(p.At.x * 37f) * 7919 + Mathf.RoundToInt(p.At.z * 41f) + (int)p.Prop * 101);
            switch (p.Prop)
            {
                case AvenueProp.Stall: Stall(b, p.At, q, p.Yaw, p.Look, r); break;
                case AvenueProp.Crates: Crates(b, p.At, q, p.Yaw, p.Look, s, r); break;
                case AvenueProp.Barrels: Barrels(b, p.At, q, r); break;
                case AvenueProp.Sacks: Sacks(b, p.At, q, r); break;
                case AvenueProp.Bench: Bench(b, p.At, q, p.Look); break;
                case AvenueProp.Lamp: StreetLamp(b, p.At, q); break;
                case AvenueProp.CrystalLamp: CrystalLamp(b, p.At, q, p.Look); break;
                case AvenueProp.Wall: Wall(b, p.At, q, p.Look, r); break;
                case AvenueProp.StoneRing: Ring(b, p.At, q, s, 0.26f, 0.24f, r); break;
                case AvenueProp.FlowerBed: Ring(b, p.At, q, s, 0.34f, 0.28f, r); break;
                case AvenueProp.Statue: Statue(b, p.At, q, p.Look, s); break;
                case AvenueProp.Well: Well(b, p.At, q, r); break;
                case AvenueProp.Cart: Cart(b, p.At, q, p.Yaw, p.Look, r); break;
                case AvenueProp.Shrine: Shrine(b, p.At, q, p.Look); break;
                case AvenueProp.Candles: Candles(b, p.At, q, p.Look, r); break;
                case AvenueProp.Blocks: Blocks(b, p.At, q, p.Look, r); break;
                case AvenueProp.Trestle: Trestle(b, p.At, q); break;
                case AvenueProp.Hoist: Hoist(b, p.At, q); break;
                case AvenueProp.Banner: Banner(b, p.At, q, p.Look, r); break;
                case AvenueProp.Slabs: Slabs(b, p.At, q, p.Look, s, r); break;
                case AvenueProp.Puddle: Puddle(b, p.At, q, p.Look, s); break;
                case AvenueProp.Drum: Drum(b, p.At, q, p.Look, r); break;
                case AvenueProp.Sign: Sign(b, p.At, q, p.Look); break;
            }
        }

        private static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }

        /// <summary>A block whose middle is given in the piece's own space.</summary>
        private static void Box(MeshBuilder b, int sub, Vector3 at, Quaternion q, Vector3 middle, Vector3 size) { b.Box(sub, at + q * middle, size, q, UVMode.World); }

        private static void Box(MeshBuilder b, int sub, Vector3 at, Quaternion q, Vector3 middle, Vector3 size, Quaternion own) { b.Box(sub, at + q * middle, size, q * own, UVMode.World); }

        /// <summary>A round rod between two points of the piece's own space.</summary>
        private static void Rod(MeshBuilder b, int sub, Vector3 at, Quaternion q, Vector3 from, Vector3 to, float r0, float r1, int sides)
        {
            Vector3 a = at + q * from, d = q * (to - from);
            float len = d.magnitude;
            if (len < 0.001f) return;
            b.Cylinder(sub, a, r0, r1, len, sides, QMath.FromTo(Vector3.up, d), true, UVMode.World);
        }

        /// <summary>A cloth face seen from both sides.</summary>
        private static void Cloth(MeshBuilder b, int sub, Vector3 a, Vector3 c, Vector3 d, Vector3 e) { LookLifeProps.Both(b, sub, a, c, d, e); }

        // ------------------------------------------------------------------ trade

        private static void Stall(MeshBuilder b, Vector3 at, Quaternion q, float yaw, int look, GRand r)
        {
            int one = look == 0 ? Red : look == 1 ? Teal : Red, two = Linen;
            LookLifeProps.Table(b, at + q * V(0f, 0f, 0.1f), yaw, 2.6f, 0.95f, 0.88f);
            // The cloth that hangs down at the front, and a shelf behind.
            Box(b, one, at, q, V(0f, 0.62f, 0.59f), V(2.56f, 0.46f, 0.02f));
            Box(b, Wood, at, q, V(0f, 0.75f, -1.32f), V(2.3f, 0.05f, 0.34f));
            Box(b, Wood, at, q, V(-1.08f, 0.37f, -1.32f), V(0.06f, 0.74f, 0.3f));
            Box(b, Wood, at, q, V(1.08f, 0.37f, -1.32f), V(0.06f, 0.74f, 0.3f));
            // Goods in flat boxes on the table: fruit, loaves, crystal.
            for (int i = 0; i < 4; i++)
            {
                float x = -0.95f + i * 0.63f;
                Box(b, Wood, at, q, V(x, 0.92f, 0.12f), V(0.52f, 0.09f, 0.6f));
                int goods = i == 3 ? (look == 1 ? Sea : Violet) : i == 0 ? Red : i == 1 ? Linen : Gilt;
                for (int k = 0; k < 5; k++)
                {
                    Vector3 p = at + q * V(x - 0.13f + (k % 2) * 0.24f + (k == 4 ? 0.12f : 0f), 1.0f + (k == 4 ? 0.07f : 0f), -0.06f + (k / 2) * 0.24f);
                    if (goods == Violet || goods == Sea) b.Cylinder(goods, p - Vector3.up * 0.06f, 0.05f, 0.005f, 0.17f + 0.03f * (k % 3), 5, QMath.Euler(k * 7f - 14f, k * 70f, 9f), false);
                    else b.Sphere(goods, p, V(0.085f, i == 1 ? 0.055f : 0.08f, i == 1 ? 0.13f : 0.085f), 3, 6, QMath.AY(k * 40f));
                }
            }
            for (int i = 0; i < 3; i++) b.Cylinder(i == 1 ? Glow : Pale, at + q * V(-0.7f + i * 0.62f, 0.775f, -1.32f), 0.08f, 0.055f, 0.22f, 7, QMath.Identity, true);
            // The roof: striped cloth on four poles, higher at the front.
            const int strips = 8;
            for (int i = 0; i < strips; i++)
            {
                float x0 = -1.65f + 3.3f * i / strips, x1 = -1.65f + 3.3f * (i + 1) / strips;
                int sub = (i & 1) == 0 ? one : two;
                Vector3 f0 = at + q * V(x0, 2.42f, 1.15f), f1 = at + q * V(x1, 2.42f, 1.15f), m0 = at + q * V(x0, 2.16f, -0.1f), m1 = at + q * V(x1, 2.16f, -0.1f), k0 = at + q * V(x0, 2.05f, -1.6f), k1 = at + q * V(x1, 2.05f, -1.6f);
                Cloth(b, sub, f0, f1, m1, m0);
                Cloth(b, sub, m0, m1, k1, k0);
                Vector3 down = Vector3.down * ((i & 1) == 0 ? 0.24f : 0.18f);
                Cloth(b, sub, f0, f1, f1 + down, f0 + down);
            }
            for (int x = -1; x <= 1; x += 2)
            {
                Rod(b, Wood, at, q, V(x * 1.58f, 0f, 1.08f), V(x * 1.58f, 2.46f, 1.08f), 0.045f, 0.04f, 6);
                Rod(b, Wood, at, q, V(x * 1.58f, 0f, -1.36f), V(x * 1.58f, 2.1f, -1.36f), 0.045f, 0.04f, 6);
            }
            Lantern(b, at + q * V(1.2f, 1.95f, 0.9f), 0.2f);
        }

        private static void Crates(MeshBuilder b, Vector3 at, Quaternion q, float yaw, int look, float s, GRand r)
        {
            LookLifeProps.Crate(b, at + q * V(-0.38f, 0f, 0f) * s, yaw + r.Range(-6f, 6f), 0.72f * s);
            LookLifeProps.Crate(b, at + q * V(0.42f, 0f, 0.08f) * s, yaw + r.Range(4f, 18f), 0.62f * s);
            if (look != 1) LookLifeProps.Crate(b, at + (q * V(-0.06f, 0f, 0.04f) + Vector3.up * 0.7f) * s, yaw + r.Range(14f, 34f), 0.58f * s);
            if (look != 2) return;
            // A cloth over the pile, tied down in front.
            Vector3 top = at + Vector3.up * 1.33f * s;
            Vector3[] low = { at + q * V(-0.9f, 0.5f, 0.55f) * s, at + q * V(0.9f, 0.42f, 0.6f) * s, at + q * V(0.9f, 0.5f, -0.55f) * s, at + q * V(-0.9f, 0.44f, -0.55f) * s };
            Vector3[] high = { top + q * V(-0.36f, 0f, 0.34f) * s, top + q * V(0.36f, 0f, 0.36f) * s, top + q * V(0.36f, 0f, -0.32f) * s, top + q * V(-0.36f, 0f, -0.32f) * s };
            for (int i = 0; i < 4; i++) Cloth(b, Teal, low[i], low[(i + 1) % 4], high[(i + 1) % 4], high[i]);
            Cloth(b, Teal, high[0], high[1], high[2], high[3]);
        }

        private static void Barrels(MeshBuilder b, Vector3 at, Quaternion q, GRand r)
        {
            LookLifeProps.Barrel(b, at + q * V(-0.32f, 0f, -0.05f), 0.31f, 0.86f);
            LookLifeProps.Barrel(b, at + q * V(0.36f, 0f, -0.12f), 0.29f, 0.8f);
            if (r.Chance(0.5f)) LookLifeProps.Barrel(b, at + q * V(0.05f, 0f, 0.46f), 0.24f, 0.62f);
        }

        private static void Sacks(MeshBuilder b, Vector3 at, Quaternion q, GRand r)
        {
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = i == 3 ? V(0.02f, 0.42f, 0f) : V(-0.33f + i * 0.33f, 0.17f, i == 1 ? 0.24f : -0.12f);
                b.Sphere(i == 2 ? Wood : Linen, at + q * p, V(0.25f, 0.19f, 0.34f), 5, 8, q * QMath.AY(i * 55f + r.Range(-20f, 20f)));
            }
        }

        private static void Cart(MeshBuilder b, Vector3 at, Quaternion q, float yaw, int look, GRand r)
        {
            Box(b, Wood, at, q, V(0f, 0.72f, 0f), V(1.05f, 0.07f, 1.9f));
            for (int x = -1; x <= 1; x += 2)
            {
                Box(b, Wood, at, q, V(x * 0.53f, 0.93f, 0f), V(0.05f, 0.36f, 1.9f));
                // A spoked wheel with an iron rim.
                Vector3 hub = V(x * 0.66f, 0.56f, -0.1f);
                for (int i = 0; i < 12; i++)
                {
                    float a = i * 30f;
                    Quaternion t = QMath.AX(a);
                    Box(b, Iron, at, q, hub + t * V(0f, 0.53f, 0f), V(0.07f, 0.06f, 0.29f), t);
                    if (i % 2 == 0) Box(b, Wood, at, q, hub + t * V(0f, 0.27f, 0f), V(0.04f, 0.5f, 0.05f), t);
                }
                Rod(b, Wood, at, q, hub - V(x * 0.05f, 0f, 0f), hub + V(x * 0.09f, 0f, 0f), 0.09f, 0.07f, 8);
                Rod(b, Wood, at, q, V(x * 0.42f, 0.72f, 0.9f), V(x * 0.36f, 0.42f, 2.05f), 0.035f, 0.03f, 6);
            }
            Rod(b, Iron, at, q, V(-0.68f, 0.56f, -0.1f), V(0.68f, 0.56f, -0.1f), 0.035f, 0.035f, 6);
            Rod(b, Wood, at, q, V(-0.36f, 0.43f, 2.0f), V(0.36f, 0.43f, 2.0f), 0.03f, 0.03f, 6);
            Box(b, Wood, at, q, V(0f, 0.93f, -0.94f), V(1.05f, 0.36f, 0.05f));
            // A leg keeps it level.
            Box(b, Wood, at, q, V(0f, 0.35f, 0.82f), V(0.08f, 0.7f, 0.08f));
            if (look == 0)
            {
                for (int i = 0; i < 5; i++) b.Sphere(i % 3 == 1 ? Wood : Linen, at + q * V(-0.24f + (i % 2) * 0.46f, 0.93f + (i == 4 ? 0.26f : 0f), -0.6f + (i / 2) * 0.55f), V(0.25f, 0.2f, 0.32f), 5, 8, q * QMath.AY(i * 40f));
            }
            else
            {
                LookLifeProps.Crate(b, at + q * V(-0.18f, 0.755f, -0.5f), yaw + 6f, 0.56f);
                LookLifeProps.Crate(b, at + q * V(0.16f, 0.755f, 0.25f), yaw - 9f, 0.5f);
                b.Sphere(Linen, at + q * V(-0.2f, 0.93f, 0.7f), V(0.24f, 0.2f, 0.2f), 5, 8, q);
            }
        }

        private static void Sign(MeshBuilder b, Vector3 at, Quaternion q, int look)
        {
            Rod(b, Wood, at, q, V(0f, 0f, 0f), V(0f, 2.3f, 0f), 0.06f, 0.05f, 6);
            Box(b, Wood, at, q, V(0.28f, 1.95f, 0.05f), V(0.95f, 0.24f, 0.05f), QMath.AY(look == 0 ? 14f : -20f));
            Box(b, Wood, at, q, V(-0.22f, 1.6f, 0.05f), V(0.85f, 0.22f, 0.05f), QMath.AY(look == 0 ? -28f : 24f));
            Box(b, look == 0 ? Red : Teal, at, q, V(0.28f, 1.95f, 0.085f), V(0.7f, 0.05f, 0.02f), QMath.AY(look == 0 ? 14f : -20f));
            for (int i = 0; i < 3; i++) Box(b, Stone, at, q, QMath.AY(i * 120f) * V(0f, 0.1f, 0.17f), V(0.24f, 0.22f, 0.2f), QMath.AY(i * 120f + 11f));
        }

        // ------------------------------------------------------------------ street furniture

        private static void Bench(MeshBuilder b, Vector3 at, Quaternion q, int look)
        {
            if (look == 1)
            {
                // Stone slab on two carved feet.
                Box(b, Pale, at, q, V(0f, 0.42f, 0f), V(1.75f, 0.11f, 0.48f));
                for (int x = -1; x <= 1; x += 2)
                {
                    Box(b, Stone, at, q, V(x * 0.62f, 0.2f, 0f), V(0.24f, 0.36f, 0.36f));
                    Box(b, Stone, at, q, V(x * 0.62f, 0.04f, 0f), V(0.32f, 0.08f, 0.44f));
                }
                return;
            }
            for (int i = 0; i < 3; i++) Box(b, Wood, at, q, V(0f, 0.45f, -0.16f + i * 0.155f), V(1.85f, 0.045f, 0.13f));
            for (int i = 0; i < 2; i++) Box(b, Wood, at, q, V(0f, 0.68f + i * 0.2f, -0.29f - i * 0.045f), V(1.85f, 0.13f, 0.04f), QMath.AX(-12f));
            for (int x = -1; x <= 1; x += 2)
            {
                Box(b, Iron, at, q, V(x * 0.78f, 0.22f, 0.13f), V(0.055f, 0.44f, 0.055f));
                Box(b, Iron, at, q, V(x * 0.78f, 0.47f, -0.27f), V(0.055f, 0.98f, 0.055f), QMath.AX(-9f));
                Box(b, Iron, at, q, V(x * 0.78f, 0.41f, -0.05f), V(0.055f, 0.045f, 0.46f));
            }
        }

        /// <summary>An iron cage with a glowing heart.</summary>
        private static void Lantern(MeshBuilder b, Vector3 at, float size)
        {
            b.Sphere(Glow, at, V(0.36f, 0.5f, 0.36f) * size, 5, 8, QMath.Identity);
            b.Cylinder(Iron, at + Vector3.up * size * 0.48f, size * 0.5f, size * 0.06f, size * 0.42f, 6, QMath.Identity, true);
            b.Cylinder(Iron, at - Vector3.up * size * 0.62f, size * 0.3f, size * 0.42f, size * 0.12f, 6, QMath.Identity, true);
            for (int i = 0; i < 4; i++) b.Box(Iron, at + QMath.AY(i * 90f + 45f) * V(0f, 0f, size * 0.42f), V(size * 0.06f, size * 1.02f, size * 0.06f), QMath.AY(i * 90f + 45f), UVMode.World);
        }

        private static void StreetLamp(MeshBuilder b, Vector3 at, Quaternion q)
        {
            b.Cylinder(Stone, at, 0.27f, 0.23f, 0.3f, 8, q, true, UVMode.World);
            b.Cylinder(Iron, at + Vector3.up * 0.3f, 0.12f, 0.055f, 0.55f, 8, q, false, UVMode.World);
            b.Cylinder(Iron, at + Vector3.up * 0.85f, 0.055f, 0.045f, 2.55f, 8, q, true, UVMode.World);
            b.Cylinder(Iron, at + Vector3.up * 1.95f, 0.085f, 0.085f, 0.07f, 8, q, true, UVMode.World);
            // A curved arm made of three rods holds the lantern over the way.
            Rod(b, Iron, at, q, V(0f, 3.3f, 0f), V(0f, 3.62f, 0.18f), 0.03f, 0.028f, 6);
            Rod(b, Iron, at, q, V(0f, 3.62f, 0.18f), V(0f, 3.62f, 0.44f), 0.028f, 0.026f, 6);
            Rod(b, Iron, at, q, V(0f, 3.62f, 0.44f), V(0f, 3.42f, 0.52f), 0.026f, 0.02f, 6);
            Lantern(b, at + q * V(0f, 3.17f, 0.52f), 0.36f);
        }

        /// <summary>A cut crystal in an iron claw on a stone foot. Look 1 violet, 2 sea green, 3 only the claw and crystal.</summary>
        private static void CrystalLamp(MeshBuilder b, Vector3 at, Quaternion q, int look)
        {
            float y = 0f;
            if (look != 3)
            {
                Box(b, Stone, at, q, V(0f, 0.09f, 0f), V(0.6f, 0.18f, 0.6f));
                b.Cylinder(Stone, at + Vector3.up * 0.18f, 0.2f, 0.16f, 0.85f, 8, q, false, UVMode.World);
                Box(b, Pale, at, q, V(0f, 1.09f, 0f), V(0.46f, 0.12f, 0.46f));
                y = 1.15f;
            }
            int glow = look == 2 ? Sea : Violet;
            Vector3 low = at + Vector3.up * (y + 0.12f);
            b.Cylinder(glow, low, 0.03f, 0.17f, 0.22f, 6, q, false);
            b.Cylinder(glow, low + Vector3.up * 0.22f, 0.17f, 0.012f, 0.52f, 6, q, false);
            for (int i = 0; i < 4; i++)
            {
                Quaternion t = QMath.AY(i * 90f);
                Rod(b, Iron, at, q, t * V(0f, y, 0.12f), t * V(0f, y + 0.34f, 0.22f), 0.022f, 0.012f, 5);
            }
        }

        private static void Wall(MeshBuilder b, Vector3 at, Quaternion q, int look, GRand r)
        {
            // Rough blocks in two courses; the end that broke away steps down.
            float x = -1.25f;
            for (int i = 0; i < 4; i++)
            {
                float w = 0.62f;
                Box(b, Stone, at, q, V(x + w * 0.5f, 0.19f, r.Range(-0.02f, 0.02f)), V(w - 0.015f, 0.38f, 0.42f), QMath.AY(r.Range(-2f, 2f)));
                if (look == 0 || i > 0) Box(b, Stone, at, q, V(x + w * 0.5f + 0.02f, 0.53f, r.Range(-0.02f, 0.02f)), V(w - 0.02f, 0.29f, 0.38f), QMath.AY(r.Range(-3f, 3f)));
                x += w;
            }
            Box(b, Pale, at, q, V(look == 0 ? 0f : 0.33f, 0.72f, 0f), V(look == 0 ? 2.5f : 1.85f, 0.09f, 0.5f));
            if (look != 0) Box(b, Stone, at, q, V(-1.05f, 0.12f, 0.5f), V(0.5f, 0.26f, 0.36f), QMath.Euler(12f, 34f, 8f));
        }

        private static void Ring(MeshBuilder b, Vector3 at, Quaternion q, float radius, float high, float thick, GRand r)
        {
            int n = Mathf.Max(8, Mathf.RoundToInt(radius * 6.2832f / 0.62f));
            float wide = 6.2832f * radius / n;
            for (int i = 0; i < n; i++)
            {
                Quaternion t = QMath.AY(i * 360f / n);
                Box(b, i % 5 == 2 ? Pale : Stone, at, q, t * V(0f, high * 0.5f - 0.02f + r.Range(-0.015f, 0.015f), radius), V(wide * 0.985f, high + r.Range(-0.02f, 0.03f), thick), t * QMath.AY(r.Range(-3f, 3f)));
            }
            b.Cylinder(Soil, at + Vector3.up * (high * 0.3f), radius * 0.99f, radius * 0.45f, high * 0.5f, 12, q, true, UVMode.World);
        }

        private static void Banner(MeshBuilder b, Vector3 at, Quaternion q, int look, GRand r)
        {
            int cloth = look == 0 ? Red : look == 1 ? Teal : Linen;
            b.Cylinder(Stone, at, 0.3f, 0.22f, 0.34f, 8, q, true, UVMode.World);
            Rod(b, Wood, at, q, V(0f, 0.3f, 0f), V(0f, 4.55f, 0f), 0.055f, 0.04f, 7);
            b.Cylinder(Gilt, at + Vector3.up * 4.55f, 0.07f, 0.005f, 0.3f, 6, q, true);
            Rod(b, Wood, at, q, V(-0.52f, 4.2f, 0.06f), V(0.52f, 4.2f, 0.06f), 0.028f, 0.028f, 6);
            float swing = r.Range(-0.05f, 0.09f);
            const int steps = 5;
            for (int i = 0; i < steps; i++)
            {
                float t0 = i / (float)steps, t1 = (i + 1) / (float)steps, y0 = 4.18f - 2.5f * t0, y1 = 4.18f - 2.5f * t1;
                float z0 = 0.08f + swing * t0 * t0 + 0.05f * Mathf.Sin(t0 * 7f), z1 = 0.08f + swing * t1 * t1 + 0.05f * Mathf.Sin(t1 * 7f), w0 = 0.44f, w1 = 0.44f;
                Cloth(b, cloth, at + q * V(-w0, y0, z0), at + q * V(w0, y0, z0), at + q * V(w1, y1, z1), at + q * V(-w1, y1, z1));
                if (i == 1 || i == 2) Cloth(b, Gilt, at + q * V(-0.1f, y0, z0 + 0.012f), at + q * V(0.1f, y0, z0 + 0.012f), at + q * V(0.1f, y1, z1 + 0.012f), at + q * V(-0.1f, y1, z1 + 0.012f));
            }
            float end = 0.08f + swing + 0.05f * Mathf.Sin(7f);
            for (int x = -1; x <= 1; x += 2)
                Cloth(b, cloth, at + q * V(x * 0.44f, 1.68f, end), at + q * V(0f, 1.68f, end), at + q * V(x * 0.21f, 1.36f, end), at + q * V(x * 0.23f, 1.36f, end));
        }
    }
}
