using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The painted shapes of the showpieces: the glass plates of the dome with their hot rims and cracks, the running beast of
    /// light in two positions of the legs, the claw marks of the pack, the great claw and the ring where the lances land.
    /// </summary>
    public static partial class PetFx
    {
        /// <summary>
        /// The half dome, one in radius: 18 plates with 5, 6, 4 or 3 sides by heart. As glass it is the clear body in the colour
        /// of the family (for the covering paint); otherwise the hot rims, a faint haze on each plate and a few cracks.
        /// </summary>
        private static void DrawDome(WarFamily f, bool glass)
        {
            int sides = f == WarFamily.Ember ? 5 : f == WarFamily.Storm ? 6 : f == WarFamily.Void ? 4 : 3;
            float wide = f == WarFamily.Glass ? 1.3f : 1f;
            Color tint = BattleFx.Tint(f);
            Color mid = new Color(tint.r, tint.g, tint.b, 0.15f), rim = new Color(tint.r, tint.g, tint.b, 0.30f);
            int[] count = { 8, 6, 4 };
            float[] rise = { 22f, 47f, 70f }, radius = { 0.23f, 0.25f, 0.24f };
            for (int row = 0; row < 3; row++)
                for (int k = 0; k < count[row]; k++)
                {
                    float e = rise[row] * Mathf.Deg2Rad, turn = H(k, 100 + row) * 6.28f, r = radius[row] * wide;
                    Vector3 n = Polar(k * 360f / count[row] + row * 23f, Mathf.Cos(e), Mathf.Sin(e));
                    Vector3 u = Vector3.Cross(n, Vector3.up).normalized, v = Vector3.Cross(n, u);
                    for (int j = 0; j < sides; j++)
                    {
                        float a = turn + j * Mathf.PI * 2f / sides, b = turn + (j + 1) * Mathf.PI * 2f / sides;
                        Vector3 ca = n + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * r, cb = n + (u * Mathf.Cos(b) + v * Mathf.Sin(b)) * r;
                        if (glass)
                        {
                            int i = _lp.Count;
                            _lp.Add(n * 1.03f); _lp.Add(ca); _lp.Add(cb);
                            _lc.Add(mid); _lc.Add(rim); _lc.Add(rim);
                            _lx.Add(i); _lx.Add(i + 1); _lx.Add(i + 2);
                            continue;
                        }
                        Vector3 ia = n + (ca - n) * 0.86f, ib = n + (cb - n) * 0.86f;
                        LQuad(ca, cb, ib, ia, 1f, 1f, 0.3f, 0.3f);
                        LTri(n * 1.03f, ia, ib, 0.03f, 0.13f, 0.13f);
                    }
                    if (glass || H(k, 120 + row) < 0.3f) continue;
                    // A crack from one corner past the middle to the far side, with one twig.
                    float c0 = turn, c1 = turn + Mathf.PI * (0.8f + 0.4f * H(k, 130 + row)), w = r * 0.035f;
                    Vector3 from = n + (u * Mathf.Cos(c0) + v * Mathf.Sin(c0)) * r, to = n + (u * Mathf.Cos(c1) + v * Mathf.Sin(c1)) * (r * 0.8f);
                    Vector3 bend = n * 1.03f + (u * Sg(k, 140 + row) + v * Sg(k, 150 + row)) * (r * 0.25f), side = Vector3.Cross(n, (to - from).normalized) * w;
                    LTri(from, bend - side, bend + side, 0.3f, 1f, 1f);
                    LTri(bend - side, bend + side, to, 1f, 1f, 0.2f);
                    LTri(bend - side, bend + side, bend + (v * Sg(k, 160 + row) + u * 0.5f).normalized * (r * 0.5f), 0.9f, 0.9f, 0.1f);
                }
        }

        private static Vector3 Hide(float z, float y, float side) { return new Vector3(side * (0.05f + 0.14f * (1f - y)), y, z); }

        /// <summary>
        /// A running jackal of light, one high at the ears, nose along +z: two sides that lean apart toward the feet and a
        /// bright back, so it has a body from every side. Stretched legs, or gathered under the belly.
        /// </summary>
        private static void DrawBeast(bool gathered)
        {
            for (int k = 0; k < 2; k++)
            {
                float s = k == 0 ? 1f : -1f;
                Vector3 hipTop = Hide(-0.45f, 0.74f, s), hipLow = Hide(-0.42f, 0.52f, s), belly = Hide(0f, 0.50f, s), chestLow = Hide(0.38f, 0.48f, s), chestTop = Hide(0.42f, 0.80f, s), withers = Hide(0.20f, 0.84f, s);
                LTri(hipTop, hipLow, belly, 1f, 0.5f, 0.45f);
                LTri(hipTop, belly, withers, 1f, 0.45f, 1f);
                LTri(withers, belly, chestLow, 1f, 0.45f, 0.5f);
                LTri(withers, chestLow, chestTop, 1f, 0.5f, 1f);
                // Neck, head, ear, snout.
                LTri(chestTop, Hide(0.50f, 0.70f, s), Hide(0.62f, 0.96f, s), 1f, 0.6f, 1f);
                LTri(Hide(0.56f, 0.96f, s), Hide(0.62f, 0.76f, s), Hide(0.96f, 0.78f, s), 1f, 0.7f, 1f);
                LTri(Hide(0.52f, 0.90f, s), Hide(0.64f, 0.94f, s), Hide(0.54f, 1.0f, s), 0.9f, 0.9f, 1f);
                // Tail streaming behind.
                LTri(hipTop, Hide(-0.46f, 0.62f, s), Hide(-1.0f, 0.82f, s), 1f, 0.7f, 0f);
                if (gathered)
                {
                    LTri(Hide(0.38f, 0.52f, s), Hide(0.22f, 0.50f, s), Hide(0.10f, 0.02f, s), 0.9f, 0.9f, 0.35f);
                    LTri(Hide(-0.42f, 0.55f, s), Hide(-0.26f, 0.50f, s), Hide(-0.04f, 0.02f, s), 0.9f, 0.9f, 0.35f);
                }
                else
                {
                    LTri(Hide(0.38f, 0.52f, s), Hide(0.22f, 0.50f, s), Hide(0.80f, 0.10f, s), 0.9f, 0.9f, 0.35f);
                    LTri(Hide(-0.42f, 0.56f, s), Hide(-0.26f, 0.50f, s), Hide(-0.90f, 0.12f, s), 0.9f, 0.9f, 0.35f);
                }
            }
            // The back: a bright ridge from the tail root to the nose.
            float[] z = { -0.45f, 0.20f, 0.42f, 0.60f, 0.96f }, y = { 0.74f, 0.84f, 0.80f, 0.97f, 0.78f };
            for (int i = 0; i + 1 < z.Length; i++)
                LQuad(Hide(z[i], y[i], -1f), Hide(z[i], y[i], 1f), Hide(z[i + 1], y[i + 1], 1f), Hide(z[i + 1], y[i + 1], -1f), 1f, 1f, 1f, 1f);
        }

        /// <summary>The ground of the pack run, one wide and one long (+z): six lanes of faint light, each with four sets of three claw scratches.</summary>
        private static void DrawPack()
        {
            for (int lane = 0; lane < 6; lane++)
            {
                float x = (lane - 2.5f) / 5f;
                FQuad(new Vector3(x - 0.012f, 0f, 0f), new Vector3(x + 0.012f, 0f, 0f), new Vector3(x + 0.012f, 0f, 0.5f), new Vector3(x - 0.012f, 0f, 0.5f), 0f, 0f, 0.4f, 0.4f);
                FQuad(new Vector3(x - 0.012f, 0f, 0.5f), new Vector3(x + 0.012f, 0f, 0.5f), new Vector3(x + 0.004f, 0f, 1f), new Vector3(x - 0.004f, 0f, 1f), 0.4f, 0.4f, 0f, 0f);
                for (int m = 0; m < 4; m++)
                {
                    float z = 0.14f + m * 0.2f + 0.06f * H(lane * 4 + m, 41), lean = Sg(lane * 4 + m, 42) * 0.02f;
                    for (int c = -1; c <= 1; c++)
                    {
                        Vector3 a = new Vector3(x + c * 0.022f - lean, 0f, z), b = new Vector3(x + c * 0.022f + lean, 0f, z + 0.055f);
                        FTri(a + new Vector3(-0.006f, 0f, 0.012f), a + new Vector3(0.006f, 0f, 0.012f), a, 1f, 1f, 0.4f);
                        FQuad(a + new Vector3(-0.006f, 0f, 0.012f), a + new Vector3(0.006f, 0f, 0.012f), b, b, 1f, 1f, 0.3f, 0.3f);
                    }
                }
            }
        }

        /// <summary>
        /// A great claw, one high and one in radius, hanging from a palm at the top: three talons in front and a thumb behind,
        /// each a curved blade with a crossing sheet, bright toward the hooked tip.
        /// </summary>
        private static void DrawGreatClaw()
        {
            float[] turn = { 20f, 90f, 160f, 270f };
            for (int t = 0; t < 4; t++)
            {
                Vector3 outw = Polar(turn[t], 1f, 0f), across = Vector3.Cross(Vector3.up, outw);
                for (int k = 0; k < 8; k++)
                {
                    float a = k / 8f, b = (k + 1) / 8f;
                    Vector3 pa = Talon(a, outw), pb = Talon(b, outw);
                    float wa = 0.17f * (1f - a) + 0.015f, wb = 0.17f * (1f - b) + 0.015f, ka = 0.45f + 0.55f * a, kb = 0.45f + 0.55f * b;
                    LQuad(pa - across * wa, pa + across * wa, pb + across * wb, pb - across * wb, ka * 0.5f, ka, kb, kb * 0.5f);
                    LQuad(pa, pa + outw * (wa * 0.7f), pb + outw * (wb * 0.7f), pb, ka, 0.2f, 0.2f, kb);
                }
            }
            // The palm.
            for (int k = 0; k < 4; k++) LTri(new Vector3(0f, 1.08f, 0f), Polar(k * 90f + 45f, 0.26f, 0.98f), Polar(k * 90f + 135f, 0.26f, 0.98f), 1f, 0.5f, 0.5f);
        }

        private static Vector3 Talon(float t, Vector3 outw)
        {
            float r = 0.16f + 0.84f * Mathf.Sin(Mathf.PI * t * 0.9f);
            return outw * r + Vector3.up * (1f - t);
        }

        /// <summary>
        /// The ring where the lances land, one in radius: a broad band that is bright at its outer edge, teeth pointing out
        /// and a small star under each of the five lances.
        /// </summary>
        private static void DrawLandRing()
        {
            for (int k = 0; k < 60; k++)
            {
                float a = k * 6f, b = a + 6f;
                FQuad(Polar(a, 0.80f, 0f), Polar(b, 0.80f, 0f), Polar(b, 0.97f, 0f), Polar(a, 0.97f, 0f), 0f, 0f, 0.55f, 0.55f);
                FQuad(Polar(a, 0.97f, 0f), Polar(b, 0.97f, 0f), Polar(b, 1.02f, 0f), Polar(a, 1.02f, 0f), 1f, 1f, 1f, 1f);
                if (k % 3 == 0) FTri(Polar(a - 2f, 1.02f, 0f), Polar(a + 2f, 1.02f, 0f), Polar(a + 3f, (k % 12 == 0) ? 1.28f : 1.14f, 0f), 1f, 1f, 0f);
            }
            for (int k = 0; k < 5; k++)
            {
                Vector3 mid = Polar(k * 72f, 1f, 0f);
                for (int j = 0; j < 6; j++)
                    FTri(mid + Polar(j * 60f - 16f, 0.04f, 0f), mid + Polar(j * 60f + 16f, 0.04f, 0f), mid + Polar(j * 60f, (j & 1) == 0 ? 0.24f : 0.15f, 0f), 1f, 1f, 0f);
            }
        }
    }
}
