using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Look Revamp, sprint F2: what the rules of the twelve named gauntlets look like when they fire, and how the crystal of
    /// each one lives. Everything is drawn from an age and a seed onto a NamedPen, with plain maths only, so the same
    /// drawing runs in the game and in the offline pictures. Light is saturated and always has something dark beside it;
    /// nothing here is a ring or a line on the floor that could be read as the sign of an enemy.
    /// </summary>
    public static class LookArmNamedFx
    {
        private static readonly Vector3 Up = Vector3.up;

        private static Color C(float r, float g, float b, float a) { return new Color(r, g, b, a); }
        private static float Out(float f) { f = Mathf.Clamp01(f); return 1f - (1f - f) * (1f - f); }
        private static float Frac(float f) { return f - Mathf.Floor(f); }
        private static float H(int a, int b) { return LookArmNamedRules.Hash(a, b); }
        private static float S(int a, int b) { return LookArmNamedRules.Signed(a, b); }

        private static Vector3 Turn(Vector3 way, Vector3 side, float degrees)
        {
            float r = degrees * Mathf.Deg2Rad;
            return way * Mathf.Cos(r) + side * Mathf.Sin(r);
        }

        private static void Disc(NamedPen pen, bool dark, Vector3 p, float r, Color mid, Color rim)
        {
            Vector3 last = p + pen.Right * r;
            for (int i = 1; i <= 10; i++)
            {
                float a = i * 0.62832f;
                Vector3 q = p + (pen.Right * Mathf.Cos(a) + pen.Up * Mathf.Sin(a)) * r;
                pen.Tri(dark, p, last, q, mid, rim, rim);
                last = q;
            }
        }

        /// <summary>
        /// Draws the light of a rule at an age. At is where it starts (the hand for a flash, the floor for the wall and the
        /// pool, the middle for the well), way the direction on the floor, size its reach in metres.
        /// </summary>
        public static void Rule(NamedPen pen, int named, Vector3 at, Vector3 way, float size, float age, float seconds, int seed)
        {
            if (pen == null || !LookArmNamedRules.Valid(named) || seconds <= 0f || age < 0f || age > seconds) return;
            way.y = 0f;
            if (way.sqrMagnitude < 1e-6f) way = Vector3.forward;
            way.Normalize();
            Vector3 side = Vector3.Cross(Up, way);
            float f = age / seconds, s = Mathf.Max(0.2f, size);
            switch (named)
            {
                case 0: FireWave(pen, at, way, side, s, f, seed); break;
                case 1: Bolts(pen, at, way, side, s, f, seed); break;
                case 2: Well(pen, at, s, age, seconds, seed); break;
                case 3: Panes(pen, at, way, side, s, f); break;
                case 4: Pounce(pen, at, way, side, s, f, seed); break;
                case 5: Lash(pen, at, way, side, s, f, seed); break;
                case 6: Crescent(pen, at, way, side, s, f); break;
                case 7: IceWall(pen, at, way, side, s, age, seconds, seed); break;
                case 8: LavaPool(pen, at, s, age, seconds, seed); break;
                case 9: SkyBolt(pen, at, s, f, seed); break;
                case 10: Chains(pen, at, way, side, s, f); break;
                default: Fans(pen, at, side, s, age, seconds); break;
            }
        }

        // 0 Dawnsplitter: a wave of standing flames that runs out in an arc, soot behind every tongue.
        private static void FireWave(NamedPen pen, Vector3 at, Vector3 way, Vector3 side, float s, float f, int seed)
        {
            float r = s * (0.2f + 0.8f * Out(f)), fade = 1f - f * f;
            for (int i = 0; i < 13; i++)
            {
                float a = -58f + i * 9.67f;
                Vector3 d = Turn(way, side, a), tan = Turn(way, side, a + 90f);
                float h = s * (0.20f + 0.16f * H(seed, i)) * (0.6f + 0.4f * fade), w = s * 0.085f;
                Vector3 p = at + d * (r - s * 0.05f * H(seed + 3, i)) - Up * (h * 0.3f);
                Color soot = C(0.06f, 0.02f, 0.01f, 0.6f * fade), red = C(1f, 0.26f, 0.03f, 0.95f * fade), gold = C(1f, 0.72f, 0.16f, fade);
                pen.Tri(true, p - d * (s * 0.07f) - tan * (w * 1.3f), p - d * (s * 0.07f) + tan * (w * 1.3f), p - d * (s * 0.14f) + Up * (h * 1.3f), soot, soot, C(0.06f, 0.02f, 0.01f, 0f));
                pen.Tri(false, p - tan * w, p + tan * w, p + Up * h + d * (s * 0.05f), red, red, C(1f, 0.5f, 0.05f, 0.1f * fade));
                pen.Tri(false, p - tan * (w * 0.45f), p + tan * (w * 0.45f), p + Up * (h * 0.55f), gold, gold, C(1f, 0.72f, 0.16f, 0f));
            }
        }

        // 1 Thunderhead: three jagged bolts side by side, each in a dark sheath.
        private static void Bolts(NamedPen pen, Vector3 at, Vector3 way, Vector3 side, float s, float f, int seed)
        {
            float head = Mathf.Clamp01(f * 4f), fade = 1f - f;
            for (int k = 0; k < 3; k++)
            {
                Vector3 b = at + Turn(way, side, (k - 1) * 13f) * (s * head);
                pen.Bolt(true, at, b, s * 0.060f, s * 0.07f, seed + k * 31, 7, C(0.02f, 0.04f, 0.14f, 0.75f * fade), C(0.02f, 0.04f, 0.14f, 0.55f * fade));
                pen.Bolt(false, at, b, s * 0.024f, s * 0.07f, seed + k * 31, 7, C(0.12f, 0.55f, 1f, fade), C(0.08f, 0.38f, 1f, fade));
                pen.Dot(false, b, s * 0.04f * fade, C(0.5f, 0.9f, 1f, fade));
            }
        }

        // 2 Null Anvil: a black ball that hangs in the air and drinks streaks of violet for as long as the well lasts.
        private static void Well(NamedPen pen, Vector3 at, float s, float age, float seconds, int seed)
        {
            float k = Mathf.Clamp01(age / 0.18f) * Mathf.Clamp01((seconds - age) / 0.25f), r = s * 0.27f * k * (1f + 0.06f * Mathf.Sin(age * 9f));
            Disc(pen, true, at, r, C(0.01f, 0f, 0.03f, 0.97f * k), C(0.04f, 0f, 0.10f, 0.92f * k));
            Vector3 last = at + pen.Right * (r * 1.04f);
            for (int i = 1; i <= 10; i++)
            {
                float a = i * 0.62832f;
                Vector3 q = at + (pen.Right * Mathf.Cos(a) + pen.Up * Mathf.Sin(a)) * (r * 1.04f);
                if ((i + Mathf.FloorToInt(age * 3f)) % 3 != 0) pen.Line(false, last, q, s * 0.012f, s * 0.012f, C(0.36f, 0.10f, 1f, 0.85f * k), C(0.36f, 0.10f, 1f, 0.85f * k));
                last = q;
            }
            for (int i = 0; i < 22; i++)
            {
                float u = Frac(age * 1.3f + H(seed, i)), an = H(seed + 1, i) * 6.2832f, el = S(seed + 2, i) * 0.7f;
                Vector3 d = (Vector3.right * Mathf.Cos(an) + Vector3.forward * Mathf.Sin(an)) * Mathf.Cos(el) + Up * Mathf.Sin(el);
                float r0 = s * (1f - u * 0.85f), r1 = Mathf.Max(r, r0 - s * 0.24f);
                pen.Line(true, at + d * r0, at + d * r1, s * 0.010f, s * 0.050f, C(0.02f, 0f, 0.06f, 0f), C(0.02f, 0f, 0.06f, 0.7f * k * u));
                pen.Line(false, at + d * r0, at + d * r1, s * 0.006f, s * 0.026f, C(0.36f, 0.10f, 1f, 0.15f * k), C(0.42f, 0.14f, 1f, k * (0.35f + 0.65f * u)));
            }
        }

        // 3 Pale Aegis: eight tall panes of ice that fly apart from him.
        private static void Panes(NamedPen pen, Vector3 at, Vector3 way, Vector3 side, float s, float f)
        {
            float r = s * (0.15f + 0.85f * Out(f)), fade = 1f - f * f, w = s * 0.13f, h = s * 0.30f;
            for (int i = 0; i < 8; i++)
            {
                Vector3 d = Turn(way, side, i * 45f + 22.5f), tan = Turn(way, side, i * 45f + 112.5f), p = at + d * r;
                Vector3 a = p - tan * w - Up * (h * 0.5f), b = p + tan * w - Up * (h * 0.5f), c = p + tan * (w * 0.8f) + Up * (h * 0.5f), e = p - tan * (w * 0.8f) + Up * (h * 0.5f), top = p + Up * (h * 0.85f);
                Color deep = C(0.03f, 0.13f, 0.24f, 0.62f * fade), low = C(0.30f, 0.78f, 1f, 0.26f * fade), high = C(0.55f, 0.95f, 1f, 0.55f * fade), edge = C(0.70f, 1f, 1f, 0.9f * fade);
                pen.Quad(true, a, b, c, e, deep, deep, deep, deep);
                pen.Tri(true, e, c, top, deep, deep, deep);
                pen.Quad(false, a, b, c, e, low, low, high, high);
                pen.Tri(false, e, c, top, high, high, edge);
                pen.Line(false, a, e, s * 0.012f, s * 0.012f, edge, edge);
                pen.Line(false, b, c, s * 0.012f, s * 0.012f, edge, edge);
                pen.Line(false, e, top, s * 0.012f, s * 0.006f, edge, edge);
                pen.Line(false, c, top, s * 0.012f, s * 0.006f, edge, edge);
            }
        }

        // 4 Cinder Kin: three red claw marks torn through the air, embers thrown off them.
        private static void Pounce(NamedPen pen, Vector3 at, Vector3 way, Vector3 side, float s, float f, int seed)
        {
            float head = Mathf.Clamp01(f * 3f), fade = 1f - f;
            for (int k = 0; k < 3; k++)
            {
                Vector3 o = side * ((k - 1) * s * 0.11f);
                Vector3 a = at - way * (s * 0.45f) + Up * (s * 0.30f) + o, m = at + Up * (s * 0.08f) + o * 1.4f, b = at + way * (s * 0.45f) - Up * (s * 0.22f) + o, last = a;
                float wl = 0f;
                for (int j = 1; j <= 8; j++)
                {
                    float u = j / 8f * head, v = 1f - u, w = s * 0.06f * Mathf.Sin(3.1416f * j / 8f);
                    Vector3 p = a * (v * v) + m * (2f * v * u) + b * (u * u);
                    pen.Line(true, last, p, wl * 2.2f, w * 2.2f, C(0.06f, 0.02f, 0.01f, 0.55f * fade), C(0.06f, 0.02f, 0.01f, 0.55f * fade));
                    pen.Line(false, last, p, wl, w, C(1f, 0.28f, 0.03f, fade), C(1f, 0.28f, 0.03f, fade));
                    pen.Line(false, last, p, wl * 0.35f, w * 0.35f, C(1f, 0.78f, 0.2f, fade), C(1f, 0.78f, 0.2f, fade));
                    last = p;
                    wl = w;
                }
            }
            for (int i = 0; i < 10; i++)
            {
                Vector3 d = (way * S(seed, i) + side * S(seed + 1, i) + Up * (0.2f + H(seed + 2, i))).normalized;
                pen.Dot(false, at + d * (s * 0.55f * Out(f)) - Up * (s * 0.25f * f * f), s * 0.022f * fade, C(1f, 0.5f, 0.08f, fade));
            }
        }

        // 5 Skein's Tongue: two braided strands that part into a fork.
        private static void Lash(NamedPen pen, Vector3 at, Vector3 way, Vector3 side, float s, float f, int seed)
        {
            float head = Mathf.Clamp01(f * 3.5f), fade = 1f - f, split = 0.58f;
            Color dark = C(0.01f, 0.07f, 0.09f, 0.7f * fade), teal = C(0.04f, 0.80f, 0.70f, fade);
            for (int st = 0; st < 2; st++)
            {
                Vector3 last = at;
                float sg = st == 0 ? 1f : -1f;
                for (int j = 1; j <= 12; j++)
                {
                    float u = j / 12f * Mathf.Min(head, split), ph = u * 24f;
                    Vector3 p = at + way * (s * u) + (side * Mathf.Sin(ph) + Up * Mathf.Cos(ph)) * (sg * s * 0.028f * Mathf.Min(1f, u * 8f));
                    pen.Line(true, last, p, s * 0.040f, s * 0.040f, dark, dark);
                    pen.Line(false, last, p, s * 0.018f, s * 0.018f, teal, teal);
                    last = p;
                }
            }
            if (head <= split) return;
            Vector3 knot = at + way * (s * split);
            float reach = (head - split) / (1f - split);
            pen.Dot(false, knot, s * 0.035f, C(0.6f, 1f, 0.95f, fade));
            for (int k = 0; k < 2; k++)
            {
                Vector3 tip = knot + (Turn(way, side, k == 0 ? 20f : -20f) * (s * (1f - split) * reach));
                pen.Bolt(true, knot, tip, s * 0.040f, s * 0.035f, seed + k * 17, 5, dark, dark);
                pen.Bolt(false, knot, tip, s * 0.018f, s * 0.035f, seed + k * 17, 5, teal, C(0.5f, 1f, 0.95f, fade));
            }
        }

        // 6 Harrow: a thin violet sickle with a black cutting edge that flies along the way (called again, turned, for the return).
        private static void Crescent(NamedPen pen, Vector3 at, Vector3 way, Vector3 side, float s, float f)
        {
            float k = Mathf.Clamp01(f / 0.1f) * Mathf.Clamp01((1f - f) / 0.15f), big = Mathf.Clamp(s * 0.24f, 0.7f, 1.4f);
            Vector3 mid = at + way * (s * f), lp = mid, lo = mid;
            float lt = 0f;
            for (int i = 0; i <= 12; i++)
            {
                float a = -72f + i * 12f, t = big * 0.24f * Mathf.Cos(a * 1.25f * Mathf.Deg2Rad);
                Vector3 d = Turn(way, side, a), p = mid + (d - way * 0.55f) * big + Up * (Mathf.Sin(a * Mathf.Deg2Rad) * big * 0.55f);
                if (i > 0)
                {
                    Color v = C(0.36f, 0.08f, 1f, 0.9f * k), v0 = C(0.22f, 0.04f, 0.7f, 0.25f * k), black = C(0.01f, 0f, 0.03f, 0.96f * k);
                    pen.Quad(false, lp - lo * lt, lp, p, p - d * t, v0, v, v, v0);
                    pen.Quad(false, lp - Up * (lt * 1.5f), lp, p, p - Up * (t * 1.5f), v0, v, v, v0);
                    pen.Quad(true, lp, lp + lo * (lt * 0.45f), p + d * (t * 0.45f), p, black, black, black, black);
                    pen.Quad(true, lp, lp + Up * (lt * 0.6f), p + Up * (t * 0.6f), p, black, black, black, black);
                }
                lp = p; lo = d; lt = t;
            }
        }

        // 7 Long Winter: slabs of ice that shoot up along the path, stand, and sink at the end.
        private static void IceWall(NamedPen pen, Vector3 at, Vector3 way, Vector3 side, float s, float age, float seconds, int seed)
        {
            int n = Mathf.Clamp(Mathf.RoundToInt(s / 0.55f), 3, 14);
            float sink = Mathf.Clamp01((seconds - age) / 0.45f);
            for (int i = 0; i < n; i++)
            {
                float u = (i + 0.5f) / n, k = Out((age - u * 0.25f) / 0.22f) * sink;
                if (k <= 0.001f) continue;
                Vector3 b = at + way * (s * u) + side * (S(seed, i) * 0.10f);
                float h = (1.25f + 0.75f * H(seed + 1, i)) * k, w = 0.30f + 0.16f * H(seed + 2, i);
                Vector3 lean = (way * (S(seed + 3, i) * 0.18f) + side * (S(seed + 4, i) * 0.12f)) * h, top = b + Up * h + lean, sh = b + Up * (h * 0.62f) + lean * 0.6f;
                Color d0 = C(0.04f, 0.17f, 0.30f, 0.84f), d1 = C(0.09f, 0.33f, 0.50f, 0.72f), g0 = C(0.30f, 0.75f, 1f, 0.16f), g1 = C(0.55f, 0.93f, 1f, 0.42f), edge = C(0.75f, 1f, 1f, 0.85f);
                for (int c = 0; c < 2; c++)
                {
                    Vector3 ax = c == 0 ? way : side, l = b - ax * w, r = b + ax * w, sl = sh - ax * (w * 0.55f), sr = sh + ax * (w * 0.55f);
                    pen.Quad(true, l, r, sr, sl, d0, d0, d1, d1);
                    pen.Tri(true, sl, sr, top, d1, d1, d1);
                    pen.Quad(false, l, r, sr, sl, g0, g0, g1, g1);
                    pen.Tri(false, sl, sr, top, g1, g1, edge);
                    pen.Line(false, l, sl, 0.014f, 0.012f, edge, edge);
                    pen.Line(false, r, sr, 0.014f, 0.012f, edge, edge);
                    pen.Line(false, sl, top, 0.012f, 0.005f, edge, edge);
                    pen.Line(false, sr, top, 0.012f, 0.005f, edge, edge);
                }
            }
        }

        // 8 Kiln Heart: the floor breaks open in crooked glowing cracks under a dark crust, and sparks climb out of them.
        private static void LavaPool(NamedPen pen, Vector3 at, float s, float age, float seconds, int seed)
        {
            float inn = Mathf.Clamp01(age / 0.3f), k = inn * Mathf.Clamp01((seconds - age) / 0.6f), pulse = 0.8f + 0.2f * Mathf.Sin(age * 5f);
            Vector3 g = at + Up * 0.04f;
            Color crust = C(0.05f, 0.02f, 0.01f, 0.82f * k), red = C(1f, 0.30f, 0.02f, 0.95f * k * pulse), gold = C(1f, 0.82f, 0.25f, k);
            for (int i = 0; i < 7; i++)
            {
                float an = (i + S(seed, i) * 0.35f) * 0.8976f, len = s * (0.55f + 0.45f * H(seed + 1, i)) * inn;
                Vector3 d = new Vector3(Mathf.Cos(an), 0f, Mathf.Sin(an)), perp = new Vector3(-d.z, 0f, d.x), last = g + d * (s * 0.06f);
                float wl = s * 0.075f;
                for (int j = 1; j <= 5; j++)
                {
                    float fr = j / 5f, w = s * 0.095f * (1f - fr) + 0.02f;
                    Vector3 p = g + d * (len * fr) + perp * (S(seed + i * 7, j) * s * 0.13f * fr);
                    pen.Flat(true, last, p, wl * 2.8f, w * 2.8f, crust, crust);
                    pen.Flat(false, last, p, wl, w, red, red);
                    pen.Flat(false, last, p, wl * 0.35f, w * 0.35f, gold, gold);
                    if (j == 3)
                    {
                        Vector3 q = p + (perp * (S(seed + 9, i) > 0f ? 1f : -1f) + d * 0.5f) * (len * 0.28f);
                        pen.Flat(true, p, q, w * 2.4f, 0.03f, crust, crust);
                        pen.Flat(false, p, q, w * 0.8f, 0.008f, red, red);
                    }
                    last = p;
                    wl = w;
                }
            }
            for (int i = 0; i < 18; i++)
            {
                float u = Frac(age * 0.7f + H(seed + 50, i)), an = H(seed + 51, i) * 6.2832f, rad = s * 0.8f * Mathf.Sqrt(H(seed + 52, i));
                Vector3 p = g + new Vector3(Mathf.Cos(an) * rad, u * 1.6f, Mathf.Sin(an) * rad) + pen.Right * (Mathf.Sin(age * 3f + i) * 0.06f * u);
                if (i % 3 == 0) pen.Dot(true, p + Up * 0.25f, 0.06f + 0.05f * u, C(0.05f, 0.03f, 0.02f, 0.35f * (1f - u) * k));
                else pen.Dot(false, p, 0.055f * (1f - u * 0.7f), C(1f, 0.58f, 0.08f, (1f - u) * k));
            }
        }

        // 9 Rod of Nine: one bolt that is called down out of the sky onto the point.
        private static void SkyBolt(NamedPen pen, Vector3 at, float s, float f, int seed)
        {
            float fade = 1f - f;
            Vector3 top = at + Up * 10f + new Vector3(S(seed, 1), 0f, S(seed, 2)) * 0.8f;
            pen.Bolt(true, top, at, 0.30f, 0.55f, seed, 10, C(0.02f, 0.04f, 0.14f, 0.6f * fade), C(0.02f, 0.04f, 0.14f, 0.75f * fade));
            pen.Bolt(false, top, at, 0.15f, 0.55f, seed, 10, C(0.08f, 0.36f, 1f, fade), C(0.12f, 0.50f, 1f, fade));
            pen.Bolt(false, top, at, 0.05f, 0.55f, seed, 10, C(0.75f, 0.95f, 1f, fade), C(0.75f, 0.95f, 1f, fade));
            for (int i = 0; i < 6; i++)
            {
                float an = i * 1.047f + H(seed, i + 5);
                Vector3 d = new Vector3(Mathf.Cos(an) * 0.6f, 0.75f, Mathf.Sin(an) * 0.6f) * (s * 0.6f * Out(f));
                pen.Bolt(false, at + d * 0.15f, at + d, 0.03f, 0.08f, seed + i, 3, C(0.35f, 0.8f, 1f, fade), C(0.35f, 0.8f, 1f, 0f));
            }
        }

        // 10 Undertow: three black chains that haul back to him, a violet glint on every other link.
        private static void Chains(NamedPen pen, Vector3 at, Vector3 way, Vector3 side, float s, float f)
        {
            float fade = Mathf.Min(1f, (1f - f) * 4f), reach = s * (1f - Out(f) * 0.92f);
            for (int k = 0; k < 3; k++)
            {
                Vector3 far = at + Turn(way, side, (k - 1) * 38f) * reach - Up * (0.15f * Mathf.Sin(f * 3.1416f));
                int links = Mathf.Clamp(Mathf.RoundToInt(reach / 0.16f), 2, 12);
                for (int j = 0; j < links; j++)
                {
                    Vector3 a = Vector3.Lerp(at, far, j / (float)links), b = Vector3.Lerp(at, far, (j + 0.82f) / links);
                    float w = j % 2 == 0 ? 0.12f : 0.055f;
                    pen.Line(true, a, b, w, w, C(0.03f, 0.02f, 0.07f, 0.96f * fade), C(0.03f, 0.02f, 0.07f, 0.96f * fade));
                    if (j % 2 == 0) pen.Line(false, a, b, 0.022f, 0.022f, C(0.40f, 0.12f, 1f, 0.9f * fade), C(0.40f, 0.12f, 1f, 0.9f * fade));
                }
                pen.Dot(true, far, 0.16f, C(0.02f, 0.01f, 0.05f, 0.96f * fade));
                pen.Dot(false, far, 0.06f, C(0.42f, 0.14f, 1f, fade));
            }
        }

        // 11 Mirage Wings: a fan of mirror feathers to each side of him, a colour of the rainbow running along every edge.
        private static void Fans(NamedPen pen, Vector3 at, Vector3 side, float s, float age, float seconds)
        {
            float k = Mathf.Clamp01(age / 0.2f) * Mathf.Clamp01((seconds - age) / 0.3f);
            for (int g = 0; g < 2; g++)
            {
                float sg = g == 0 ? 1f : -1f;
                Vector3 hub = at + side * (sg * s * 0.55f);
                for (int i = 0; i < 7; i++)
                {
                    float an = (-60f + i * 20f + sg * 22f) * Mathf.Deg2Rad, len = s * (0.62f - 0.035f * Mathf.Abs(i - 3)) * (0.6f + 0.4f * k);
                    Vector3 d = Up * Mathf.Cos(an) + side * Mathf.Sin(an), perp = (side * Mathf.Cos(an) - Up * Mathf.Sin(an)) * (len * 0.115f), tip = hub + d * len, mid = hub + d * (len * 0.72f);
                    Color back = C(0.02f, 0.07f, 0.18f, 0.66f * k), low = C(0.10f, 0.50f, 0.85f, 0.10f * k), high = C(0.20f, 0.70f, 1f, 0.30f * k);
                    Color e = LookArmNamedRules.Rainbow(i / 7f + age * 0.25f + g * 0.5f, 0.9f * k);
                    pen.Quad(true, hub, mid - perp, tip, mid + perp, back, back, back, back);
                    pen.Quad(false, hub, mid - perp, tip, mid + perp, low, high, high, high);
                    pen.Line(false, mid - perp, tip, s * 0.020f, s * 0.010f, e, e);
                    pen.Line(false, mid + perp, tip, s * 0.020f, s * 0.010f, e, e);
                    pen.Line(false, hub, mid - perp, s * 0.004f, s * 0.010f, C(e.r, e.g, e.b, 0f), e);
                    pen.Dot(false, mid, len * 0.055f, LookArmNamedRules.Rainbow(i / 7f + age * 0.25f + g * 0.5f + 0.33f, k));
                }
            }
        }

        private static readonly Color[] LiveColor =
        {
            new Color(1f, 0.55f, 0.10f), new Color(0.30f, 0.85f, 1f), new Color(0.10f, 0.03f, 0.18f), new Color(0.60f, 0.95f, 1f),
            new Color(1f, 0.35f, 0.05f), new Color(0.30f, 1f, 0.90f), new Color(0.02f, 0f, 0.05f), new Color(0.70f, 0.95f, 1f),
            new Color(1f, 0.60f, 0.12f), new Color(0.45f, 0.80f, 1f), new Color(0.03f, 0.02f, 0.08f), new Color(1f, 1f, 1f)
        };

        /// <summary>
        /// Draws the one slow thing that moves on a named gauntlet at a time t. Points are its live points in the world
        /// (count of them), unit the size of the body (1 for a normal one).
        /// </summary>
        public static void Live(NamedPen pen, int named, Vector3[] points, int count, float t, float unit)
        {
            if (pen == null || points == null || count < 1 || !LookArmNamedRules.Valid(named)) return;
            Color c = LiveColor[named];
            bool dark = named == 2 || named == 6 || named == 10;
            switch (LookArmNamedRules.Life(named))
            {
                case NamedLife.Rise:
                case NamedLife.Sink:
                    float dir = LookArmNamedRules.Life(named) == NamedLife.Sink ? -1f : 1f;
                    for (int i = 0; i < count; i++)
                        for (int k = 0; k < 2; k++)
                        {
                            float ph = Frac(t * (0.22f + 0.08f * H(i, k + named)) + H(i * 3 + k, named));
                            Vector3 p = points[i] + Up * (dir * ph * 0.22f * unit) + pen.Right * (Mathf.Sin(t * 1.3f + i * 2.1f + k) * 0.015f * unit * ph);
                            c.a = Mathf.Sin(ph * 3.1416f) * (dark ? 0.9f : 1f);
                            pen.Dot(dark, p, unit * (0.007f + 0.004f * H(i, k)) * (1.2f - ph), c);
                        }
                    break;
                case NamedLife.Eat:
                    for (int i = 0; i < count; i++)
                        for (int k = 0; k < 2; k++)
                        {
                            float ph = Frac(t * 0.35f + H(i * 5 + k, 61));
                            Vector3 d = new Vector3(S(i, k + 3), S(i, k + 5), S(i, k + 7)).normalized;
                            c.a = 0.92f * Mathf.Sin(ph * 3.1416f);
                            pen.Dot(true, points[i] + d * (0.12f * unit * (1f - ph)), unit * 0.009f * (1f - ph * 0.6f), c);
                        }
                    break;
                case NamedLife.Arc:
                    for (int j = 0; j < 3 && count > 1; j++)
                    {
                        float clock = t * 0.9f + j * 0.37f;
                        int step = Mathf.FloorToInt(clock), a = (int)(H(step, j + named) * count) % count, b = (a + 1 + (int)(H(step + 9, j) * (count - 1))) % count;
                        c.a = Mathf.Sin((clock - step) * 3.1416f);
                        pen.Bolt(false, points[a], points[b], unit * 0.0045f, unit * 0.022f, step * 7 + j + Mathf.FloorToInt(t * 5f), 5, c, c);
                    }
                    break;
                case NamedLife.Grow:
                    for (int k = 0; k + 1 < count; k += 2)
                    {
                        float ph = Frac(t * 0.16f + H(k, named)), grow = Mathf.Clamp01(ph / 0.55f);
                        c.a = ph < 0.7f ? 1f : 1f - (ph - 0.7f) / 0.3f;
                        Vector3 end = Vector3.Lerp(points[k], points[k + 1], grow);
                        pen.Line(false, points[k], end, unit * 0.005f, unit * 0.0025f, c, c);
                        pen.Dot(false, end, unit * 0.006f, c);
                    }
                    break;
                default:
                    float pos = Frac(t * 0.18f) * count;
                    for (int i = 0; i < count; i++)
                    {
                        float d = Mathf.Abs(i - pos), b = Mathf.Max(0f, 1f - Mathf.Min(d, count - d) / 1.6f);
                        if (b <= 0f) continue;
                        Color w = named == 11 ? LookArmNamedRules.Rainbow(i / (float)count + t * 0.07f, b) : new Color(c.r, c.g, c.b, b);
                        pen.Dot(false, points[i], unit * (0.012f + 0.008f * b), w);
                    }
                    break;
            }
        }
    }
}
