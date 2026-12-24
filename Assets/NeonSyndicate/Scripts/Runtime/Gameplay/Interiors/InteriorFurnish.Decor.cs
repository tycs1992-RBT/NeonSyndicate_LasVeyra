using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// InteriorFurnish, the life on the walls: framed pictures, hangings, scrolls, a clock, hanging herbs and ladles, weapons
    /// and wall lamps, a different choice for every kind of room, each in a free stretch of wall. Shapes and colours only.
    /// </summary>
    public static partial class InteriorFurnish
    {
        private enum Hang { None, Picture, Hanging, Scroll, Clock, Herbs, Ladles, Swords, Shield, Chart }

        private static Hang[] Choice(InteriorKind kind)
        {
            switch (kind)
            {
                case InteriorKind.NoodleBar: return new[] { Hang.Herbs, Hang.Hanging, Hang.Ladles, Hang.Picture, Hang.Clock, Hang.Hanging };
                case InteriorKind.TeaHouse: return new[] { Hang.Scroll, Hang.Picture, Hang.Scroll, Hang.Herbs };
                case InteriorKind.Boutique: return new[] { Hang.Picture, Hang.None, Hang.Hanging, Hang.Picture, Hang.None, Hang.Clock };
                case InteriorKind.Pawnshop: return new[] { Hang.Swords, Hang.Clock, Hang.Shield, Hang.Picture, Hang.Swords };
                case InteriorKind.Gym: return new[] { Hang.Hanging, Hang.Shield, Hang.None, Hang.Swords, Hang.Hanging, Hang.Clock, Hang.None };
                case InteriorKind.Bookshop: return new[] { Hang.Chart, Hang.Picture, Hang.Clock, Hang.Hanging, Hang.Chart };
                default: return new[] { Hang.Hanging, Hang.Chart, Hang.Picture, Hang.Hanging };
            }
        }

        private static void Decorate(InteriorMesh m, InteriorPlan plan, InteriorKind kind, int seed, Color stain)
        {
            Color accent = InteriorShell.AccentOf(plan);
            List<InteriorShell.Side> sides = InteriorShell.Sides(plan, kind);
            if (kind != InteriorKind.Chapel)
            {
                Hang[] list = Choice(kind);
                int next = Mathf.Abs(seed) % list.Length;
                bool clock = false;
                foreach (InteriorShell.Side s in sides)
                    foreach (Vector2 bay in s.Bays)
                    {
                        float w = bay.y - bay.x, c = (bay.x + bay.y) * 0.5f;
                        if (w < 0.95f || InteriorShell.Side.Hits(s.Before, c - 0.62f, c + 0.62f, 1.15f, 2.5f)) continue;
                        s.Use(m);
                        int salt = seed * 7 + next * 13;
                        float half = Mathf.Min(0.62f, w * 0.5f - 0.10f);
                        Hang pick = list[next++ % list.Length];
                        if (pick == Hang.Clock && clock) pick = Hang.Picture;
                        clock |= pick == Hang.Clock;
                        if (pick == Hang.None) continue;
                        switch (pick)
                        {
                            case Hang.Picture: Picture(m, c, half, 1.38f, 1.38f + half * 1.35f, kind == InteriorKind.Boutique ? Brass : Timber, stain, accent, salt); break;
                            case Hang.Hanging: Hanging(m, c, half * 0.80f, 1.22f, Mathf.Min(2.62f, plan.Size.y - 0.75f), accent, salt); break;
                            case Hang.Scroll: Scroll(m, c, Mathf.Min(0.30f, half), stain, salt); break;
                            case Hang.Clock: Clock(m, c, 1.98f, stain); break;
                            case Hang.Herbs: Herbs(m, c, half, salt); break;
                            case Hang.Ladles: Ladles(m, c, half, stain); break;
                            case Hang.Swords: Swords(m, c); break;
                            case Hang.Shield: Shield(m, c, accent); break;
                            default: Chart(m, c, half, stain, salt); break;
                        }
                    }
            }
            foreach (InteriorShell.Side s in sides)
            {
                if (s.Door) continue;
                foreach (float x in LampPosts(s, kind)) { s.Use(m); Sconce(m, x, LampLine(kind), kind == InteriorKind.Chapel ? 0.20f : 0.10f, kind == InteriorKind.Boutique || kind == InteriorKind.Arcade || kind == InteriorKind.Bookshop ? Brass : Iron); }
            }
            Rugs(m, plan, kind, accent);
        }

        private static float LampLine(InteriorKind kind) { return kind == InteriorKind.Chapel ? 2.30f : 1.98f; }

        /// <summary>The posts of a side wall that carry a lamp: free ones, not next to each other.</summary>
        private static List<float> LampPosts(InteriorShell.Side s, InteriorKind kind)
        {
            List<float> posts = new List<float>();
            if (Mathf.Abs(s.R.z) < 0.5f) return posts;
            float last = -10f;
            foreach (float x in s.Posts)
            {
                if (x < 1f || x > s.L - 0.6f || x - last < 3.2f || InteriorShell.Side.Hits(s.Before, x - 0.18f, x + 0.18f, 1.6f, 2.4f)) continue;
                posts.Add(x);
                last = x;
            }
            return posts;
        }

        /// <summary>Where the two small lights of the wall lamps stand (room coordinates), one on each side wall when there is a free post.</summary>
        public static List<Vector3> WallLamps(InteriorPlan plan, InteriorKind kind)
        {
            List<Vector3> lights = new List<Vector3>();
            foreach (InteriorShell.Side s in InteriorShell.Sides(plan, kind))
            {
                if (s.Door || lights.Count >= 2) continue;
                List<float> posts = LampPosts(s, kind);
                if (posts.Count == 0) continue;
                lights.Add(s.O + s.R * posts[posts.Count / 2] + Vector3.up * (LampLine(kind) + 0.16f) + s.Out * 0.42f);
            }
            return lights;
        }

        /// <summary>A lamp glass on a curled bracket.</summary>
        private static void Sconce(InteriorMesh m, float x, float y, float off, int metal)
        {
            m.Tone(1f);
            m.Cut(metal, new[] { new Vector2(x, y - 0.19f), new Vector2(x - 0.040f, y - 0.10f), new Vector2(x - 0.036f, y + 0.02f), new Vector2(x, y + 0.09f), new Vector2(x + 0.036f, y + 0.02f), new Vector2(x + 0.040f, y - 0.10f) }, off - 0.015f, off + 0.008f, Y, false);
            m.Tube(metal, new[] { new Vector3(x, y - 0.11f, off), new Vector3(x, y - 0.135f, off + 0.05f), new Vector3(x, y - 0.115f, off + 0.095f), new Vector3(x, y - 0.050f, off + 0.110f), new Vector3(x, y, off + 0.110f) }, 0.009f, 6);
            Vector3 at = new Vector3(x, y, off + 0.110f);
            m.Lathe(metal, at, 10, 0.010f, -0.012f, 0.040f, 0.008f, 0.050f, 0.022f, 0.050f, 0.030f);
            m.Lathe(Lamp, at, 10, 0.030f, 0.026f, 0.046f, 0.070f, 0.044f, 0.120f, 0.024f, 0.165f, 0.010f, 0.185f);
            m.Lathe(metal, at, 8, 0.014f, 0.180f, 0.016f, 0.192f, 0.002f, 0.212f);
        }

        private static void Frame(InteriorMesh m, float c, float half, float y0, float y1, int slot, Color stain, float wide)
        {
            m.Tone(slot == Timber ? stain * 0.86f : Color.white);
            m.Box(slot, c - half, c - half + wide, y0, y1, 0f, 0.042f, Y, 0.010f, OnWall | InteriorMesh.Bottom);
            m.Box(slot, c + half - wide, c + half, y0, y1, 0f, 0.042f, Y, 0.010f, OnWall | InteriorMesh.Bottom);
            m.Box(slot, c - half + wide * 0.8f, c + half - wide * 0.8f, y0, y0 + wide, 0f, 0.040f, X, 0.010f, OnWall | InteriorMesh.Bottom);
            m.Box(slot, c - half + wide * 0.8f, c + half - wide * 0.8f, y1 - wide, y1, 0f, 0.040f, X, 0.010f, OnWall | InteriorMesh.Bottom);
        }

        private static void Patch(InteriorMesh m, Color tone, float x0, float x1, float y0, float y1, float z)
        {
            m.Tone(tone);
            m.Quad(Cloth, new Vector3(x0, y0, z), new Vector3(x0, y1, z), new Vector3(x1, y1, z), new Vector3(x1, y0, z), Vector3.forward, X);
        }

        /// <summary>A landscape in flat colours: a sky in three bands, a moon, two ranges of peaks and a crystal spire.</summary>
        private static void Picture(InteriorMesh m, float c, float half, float y0, float y1, int slot, Color stain, Color accent, int seed)
        {
            Frame(m, c, half, y0, y1, slot, stain, 0.062f);
            float a = c - half + 0.05f, b = c + half - 0.05f, lo = y0 + 0.05f, hi = y1 - 0.05f, h = hi - lo;
            if (Rnd(seed, 30) < 0.45f) { Still(m, a, b, lo, hi, accent, seed); return; }
            bool dusk = Rnd(seed, 31) < 0.5f;
            Color high = dusk ? new Color(0.30f, 0.28f, 0.50f) : new Color(0.38f, 0.54f, 0.66f), low = dusk ? new Color(0.90f, 0.58f, 0.40f) : new Color(0.86f, 0.84f, 0.70f);
            for (int i = 0; i < 4; i++) Patch(m, Color.Lerp(low, high, i / 3f), a, b, lo + h * (0.28f + i * 0.18f), lo + h * (0.46f + i * 0.18f), 0.014f);
            float mx = Mathf.Lerp(a + 0.14f, b - 0.14f, Rnd(seed, 32)), my = lo + h * 0.78f;
            m.Tone(new Color(0.98f, 0.93f, 0.78f));
            for (int i = 0; i < 10; i++) { float t = Mathf.PI * 0.2f * i, u = Mathf.PI * 0.2f * (i + 1); m.Tri(Cloth, new Vector3(mx, my, 0.016f), new Vector3(mx + Mathf.Cos(t) * 0.055f, my + Mathf.Sin(t) * 0.055f, 0.016f), new Vector3(mx + Mathf.Cos(u) * 0.055f, my + Mathf.Sin(u) * 0.055f, 0.016f), Vector3.forward, X); }
            for (int row = 0; row < 2; row++)
            {
                int n = row == 0 ? 4 : 3;
                for (int i = 0; i < n; i++)
                {
                    float w = (b - a) / n, x = a + (i + 0.5f) * w, reach = w * 0.85f, tall = h * (row == 0 ? 0.34f + 0.26f * Rnd(seed + i, 33) : 0.18f + 0.18f * Rnd(seed + i, 34)), z = 0.018f + row * 0.003f + i * 0.0004f;
                    m.Tone(row == 0 ? Color.Lerp(high, new Color(0.36f, 0.30f, 0.40f), 0.6f) : new Color(0.22f, 0.26f, 0.24f));
                    m.Tri(Cloth, new Vector3(Mathf.Max(a, x - reach), lo + h * 0.26f, z), new Vector3(x + w * (Rnd(seed + i, 35) - 0.5f) * 0.4f, lo + h * 0.26f + tall, z), new Vector3(Mathf.Min(b, x + reach), lo + h * 0.26f, z), Vector3.forward, X);
                }
            }
            Patch(m, new Color(0.26f, 0.30f, 0.24f), a, b, lo, lo + h * 0.29f, 0.024f);
            float sx = Mathf.Lerp(a + 0.12f, b - 0.12f, Rnd(seed, 36));
            m.Tone(Color.Lerp(accent, Color.white, 0.35f));
            m.Tri(Cloth, new Vector3(sx - 0.035f, lo + h * 0.10f, 0.026f), new Vector3(sx + 0.008f, lo + h * 0.62f, 0.026f), new Vector3(sx + 0.012f, lo + h * 0.08f, 0.026f), Vector3.forward, Y);
            m.Tone(Color.Lerp(accent, new Color(0.2f, 0.16f, 0.3f), 0.35f));
            m.Tri(Cloth, new Vector3(sx + 0.012f, lo + h * 0.08f, 0.026f), new Vector3(sx + 0.008f, lo + h * 0.62f, 0.026f), new Vector3(sx + 0.045f, lo + h * 0.12f, 0.026f), Vector3.forward, Y);
        }

        /// <summary>The other kind of picture: a cluster of crystals on a dark table before a pale round halo.</summary>
        private static void Still(InteriorMesh m, float a, float b, float lo, float hi, Color accent, int seed)
        {
            float h = hi - lo, c = (a + b) * 0.5f, r = Mathf.Min(h, b - a) * 0.40f, table = lo + h * 0.26f;
            bool warm = Rnd(seed, 38) < 0.5f;
            Color ground = warm ? new Color(0.34f, 0.20f, 0.17f) : new Color(0.17f, 0.24f, 0.27f), glow = Color.Lerp(accent, Color.white, 0.25f);
            Patch(m, ground, a, b, table, hi, 0.014f);
            Patch(m, ground * 0.62f, a, b, lo, table + 0.004f, 0.0145f);
            Vector3 mid = new Vector3(c, lo + h * 0.52f, 0.0155f);
            for (int ring = 0; ring < 2; ring++)
            {
                float size = ring == 0 ? r : r * 0.80f;
                m.Tone(ring == 0 ? Gold : Color.Lerp(ground, new Color(0.92f, 0.84f, 0.66f), 0.62f));
                for (int i = 0; i < 20; i++) { float t = Mathf.PI * 0.1f * i, u = Mathf.PI * 0.1f * (i + 1); m.Tri(Cloth, mid, mid + new Vector3(Mathf.Cos(t), Mathf.Sin(t), 0f) * size, mid + new Vector3(Mathf.Cos(u), Mathf.Sin(u), 0f) * size, Vector3.forward, X); }
                mid.z += 0.0006f;
            }
            for (int i = 0; i < 5; i++)
            {
                // Every crystal has a light and a dark side.
                float lean = (i - 2) * 0.24f + (Rnd(seed + i, 39) - 0.5f) * 0.10f, tall = r * (i == 2 ? 1.55f : 0.80f + 0.45f * Rnd(seed + i, 37)), wide = r * 0.17f, z = 0.0172f + (i == 2 ? 0.0024f : i * 0.0005f);
                Vector3 foot = new Vector3(c + (i - 2) * r * 0.20f, table - h * 0.03f, z), tip = foot + new Vector3(lean * tall, tall, 0f), shoulder = foot + new Vector3(lean * tall, tall, 0f) * 0.74f, side = Vector3.right * wide;
                m.Tone(Color.Lerp(glow, Color.white, 0.30f));
                m.Quad(Cloth, foot - side * 0.7f, shoulder - side, tip, foot, Vector3.forward, Y);
                m.Tone(Color.Lerp(glow, new Color(0.14f, 0.10f, 0.22f), 0.42f));
                m.Quad(Cloth, foot, tip, shoulder + side, foot + side * 0.7f, Vector3.forward, Y);
            }
        }

        /// <summary>A woven hanging on a pole: a border, a star of eight points and a hem cut into points.</summary>
        private static void Hanging(InteriorMesh m, float c, float half, float y0, float y1, Color accent, int seed)
        {
            Color main = Rnd(seed, 21) < 0.5f ? Color.Lerp(accent, new Color(0.40f, 0.10f, 0.12f), 0.55f) : Color.Lerp(accent, new Color(0.10f, 0.18f, 0.34f), 0.55f);
            float mid = y0 + 0.16f;
            m.Tone(main);
            m.Box(Cloth, c - half, c + half, mid, y1, 0.004f, 0.022f, Y, 0f, OnWall);
            for (int i = 0; i < 4; i++)
            {
                float w = half * 0.5f, x = c - half + (i + 0.5f) * w;
                m.Tone(main);
                m.Tri(Cloth, new Vector3(x - w * 0.5f, mid, 0.022f), new Vector3(x, y0, 0.022f), new Vector3(x + w * 0.5f, mid, 0.022f), Vector3.forward, Y);
                m.Tone(Gold);
                m.Lathe(Cloth, new Vector3(x, y0 - 0.035f, 0.022f), 6, 0.012f, 0f, 0.007f, 0.025f, 0.010f, 0.035f, 0.002f, 0.045f);
            }
            m.Tone(Gold);
            Patch(m, Gold, c - half + 0.035f, c - half + 0.060f, mid + 0.03f, y1 - 0.05f, 0.0235f);
            Patch(m, Gold, c + half - 0.060f, c + half - 0.035f, mid + 0.03f, y1 - 0.05f, 0.0235f);
            Patch(m, Gold, c - half + 0.035f, c + half - 0.035f, mid + 0.03f, mid + 0.055f, 0.0236f);
            Patch(m, Gold, c - half + 0.035f, c + half - 0.035f, y1 - 0.075f, y1 - 0.05f, 0.0236f);
            Vector3 o = new Vector3(c, (mid + y1) * 0.5f, 0.0245f);
            float big = half * 0.62f;
            for (int i = 0; i < 8; i++)
            {
                float a = Mathf.PI * 0.25f * i, reach = i % 2 == 0 ? big * (i % 4 == 0 ? 0.80f : 1.25f) : big * 0.52f;
                Vector3 tip = new Vector3(Mathf.Cos(a) * reach, Mathf.Sin(a) * reach, 0f), l = new Vector3(Mathf.Cos(a - 0.39f), Mathf.Sin(a - 0.39f), 0f) * (big * 0.30f), r = new Vector3(Mathf.Cos(a + 0.39f), Mathf.Sin(a + 0.39f), 0f) * (big * 0.30f);
                m.Tone(Cream);
                m.Tri(Cloth, o, o + l, o + tip, Vector3.forward, X);
                m.Tone(Gold);
                m.Tri(Cloth, o, o + tip, o + r, Vector3.forward, X);
            }
            m.Tone(1f);
            m.Bar(Brass, new Vector3(c - half - 0.07f, y1 + 0.004f, 0.028f), new Vector3(c + half + 0.07f, y1 + 0.004f, 0.028f), 0.013f, 7);
            foreach (int side in new[] { -1, 1 }) m.Gem(Brass, new Vector3(c + side * (half + 0.085f), y1 + 0.004f, 0.030f), 0.022f, 0.030f, 0.030f, 6);
        }

        /// <summary>A long scroll between two rods: a branch with leaves over a pale moon.</summary>
        private static void Scroll(InteriorMesh m, float c, float half, Color stain, int seed)
        {
            float y0 = 1.24f, y1 = 2.46f;
            Patch(m, new Color(0.40f, 0.46f, 0.36f), c - half, c + half, y0, y1, 0.012f);
            Patch(m, new Color(0.93f, 0.89f, 0.78f), c - half + 0.035f, c + half - 0.035f, y0 + 0.11f, y1 - 0.13f, 0.014f);
            m.Tone(new Color(0.86f, 0.58f, 0.42f));
            for (int i = 0; i < 12; i++) { float t = Mathf.PI / 6f * i, u = Mathf.PI / 6f * (i + 1), r = half * 0.42f; m.Tri(Cloth, new Vector3(c + half * 0.12f, y1 - 0.42f, 0.0155f), new Vector3(c + half * 0.12f + Mathf.Cos(t) * r, y1 - 0.42f + Mathf.Sin(t) * r, 0.0155f), new Vector3(c + half * 0.12f + Mathf.Cos(u) * r, y1 - 0.42f + Mathf.Sin(u) * r, 0.0155f), Vector3.forward, X); }
            m.Tone(new Color(0.30f, 0.24f, 0.22f));
            Vector3[] branch = { new Vector3(c - half * 0.62f, y0 + 0.20f, 0.018f), new Vector3(c - half * 0.35f, y0 + 0.48f, 0.018f), new Vector3(c - half * 0.40f, y0 + 0.72f, 0.018f), new Vector3(c + half * 0.10f, y0 + 0.92f, 0.018f), new Vector3(c + half * 0.45f, y0 + 0.98f, 0.018f) };
            m.Tube(Timber, branch, 0.006f, 4);
            for (int i = 0; i < 9; i++)
            {
                float t = i / 8f * (branch.Length - 1.001f);
                int k = (int)t;
                Vector3 p = Vector3.Lerp(branch[k], branch[k + 1], t - k) + new Vector3((Rnd(seed + i, 11) - 0.5f) * 0.09f, (Rnd(seed + i, 12) - 0.5f) * 0.09f, 0.002f);
                m.Tone(i % 3 == 0 ? new Color(0.76f, 0.28f, 0.24f) : new Color(0.34f, 0.46f, 0.32f));
                m.Quad(Cloth, p + new Vector3(-0.026f, 0f, 0f), p + new Vector3(0f, 0.014f, 0f), p + new Vector3(0.026f, 0.004f, 0f), p + new Vector3(0f, -0.014f, 0f), Vector3.forward, X);
            }
            m.Tone(stain * 0.75f);
            foreach (float y in new[] { y0, y1 }) m.Bar(Timber, new Vector3(c - half - 0.045f, y, 0.022f), new Vector3(c + half + 0.045f, y, 0.022f), 0.015f, 8);
        }

        /// <summary>A wall clock in a pointed case: a cream face, twelve marks, two hands and a pendulum weight.</summary>
        private static void Clock(InteriorMesh m, float c, float y, Color stain)
        {
            m.Tone(stain * 0.90f);
            m.Cut(Timber, new[] { new Vector2(c - 0.16f, y - 0.52f), new Vector2(c - 0.13f, y - 0.24f), new Vector2(c - 0.24f, y - 0.20f), new Vector2(c - 0.24f, y + 0.14f), new Vector2(c - 0.14f, y + 0.26f), new Vector2(c, y + 0.44f), new Vector2(c + 0.14f, y + 0.26f), new Vector2(c + 0.24f, y + 0.14f), new Vector2(c + 0.24f, y - 0.20f), new Vector2(c + 0.13f, y - 0.24f), new Vector2(c + 0.16f, y - 0.52f) }, 0f, 0.075f, Y, false);
            m.Tone(new Color(0.94f, 0.90f, 0.78f));
            for (int i = 0; i < 20; i++) { float t = Mathf.PI * 0.1f * i, u = Mathf.PI * 0.1f * (i + 1); m.Tri(Cloth, new Vector3(c, y, 0.079f), new Vector3(c + Mathf.Cos(t) * 0.17f, y + Mathf.Sin(t) * 0.17f, 0.079f), new Vector3(c + Mathf.Cos(u) * 0.17f, y + Mathf.Sin(u) * 0.17f, 0.079f), Vector3.forward, X); }
            m.Tone(1f);
            m.Ring(Brass, new Vector3(c, y, 0.080f), 0.175f, 0.014f, 24, 6, true);
            for (int i = 0; i < 12; i++) { float t = Mathf.PI / 6f * i; m.Bar(Iron, new Vector3(c + Mathf.Cos(t) * 0.128f, y + Mathf.Sin(t) * 0.128f, 0.081f), new Vector3(c + Mathf.Cos(t) * 0.150f, y + Mathf.Sin(t) * 0.150f, 0.081f), i % 3 == 0 ? 0.0055f : 0.003f, 4); }
            m.Bar(Iron, new Vector3(c, y, 0.084f), new Vector3(c - 0.060f, y + 0.060f, 0.084f), 0.0055f, 4);
            m.Bar(Iron, new Vector3(c, y, 0.086f), new Vector3(c + 0.045f, y + 0.118f, 0.086f), 0.004f, 4);
            m.Gem(Brass, new Vector3(c, y, 0.086f), 0.012f, 0.012f, 0.012f, 6);
            m.Bar(Brass, new Vector3(c, y - 0.24f, 0.082f), new Vector3(c, y - 0.42f, 0.082f), 0.004f, 4);
            m.Ring(Brass, new Vector3(c, y - 0.445f, 0.082f), 0.020f, 0.012f, 12, 5, true);
        }

        /// <summary>A rail with bundles of drying herbs, garlic and peppers.</summary>
        private static void Herbs(InteriorMesh m, float c, float half, int seed)
        {
            float y = 2.36f;
            m.Tone(1f);
            m.Bar(Iron, new Vector3(c - half, y, 0.085f), new Vector3(c + half, y, 0.085f), 0.010f, 6);
            foreach (int side in new[] { -1, 1 }) m.Bar(Iron, new Vector3(c + side * (half - 0.05f), y, 0.085f), new Vector3(c + side * (half - 0.05f), y + 0.03f, 0f), 0.009f, 5);
            int n = Mathf.Max(4, Mathf.RoundToInt(half * 2f / 0.17f));
            for (int i = 0; i < n; i++)
            {
                float x = Mathf.Lerp(c - half + 0.10f, c + half - 0.10f, i / (n - 1f)), drop = 0.26f + 0.20f * Rnd(seed + i, 14);
                int type = (int)(Rnd(seed + i, 15) * 2.99f);
                Vector3 at = new Vector3(x, y - drop, 0.085f);
                m.Tone(new Color(0.72f, 0.60f, 0.40f));
                m.Bar(Cloth, new Vector3(x, y, 0.085f), at + Vector3.up * (drop * 0.55f), 0.004f, 4);
                if (type == 0)
                {
                    m.Tone(new Color(0.42f + 0.12f * Rnd(seed + i, 16), 0.54f, 0.30f));
                    m.Oval(Cloth, at, 7, 1f, 0.62f, new[] { 0.030f, 0f, 0.085f, drop * 0.14f, 0.070f, drop * 0.36f, 0.018f, drop * 0.58f, 0.026f, drop * 0.66f });
                }
                else if (type == 1)
                    for (int k = 0; k < 5; k++)
                    {
                        m.Tone(new Color(0.92f, 0.88f, 0.80f));
                        m.Lathe(Cloth, new Vector3(x + (k % 2 == 0 ? -0.022f : 0.022f), at.y + k * 0.050f, 0.085f), 7, 0.006f, 0f, 0.028f, 0.012f, 0.026f, 0.030f, 0.005f, 0.052f);
                    }
                else
                    for (int k = 0; k < 6; k++)
                    {
                        float a = k * 2.4f;
                        m.Tone(new Color(0.78f, 0.20f + 0.10f * Rnd(seed + k, 17), 0.12f));
                        Vector3 top = new Vector3(x, at.y + 0.10f + k * 0.022f, 0.085f);
                        m.Tube(Cloth, new[] { top, top + new Vector3(Mathf.Cos(a) * 0.035f, -0.045f, Mathf.Sin(a) * 0.025f), top + new Vector3(Mathf.Cos(a) * 0.045f, -0.105f, Mathf.Sin(a) * 0.030f) }, 0.010f, 5);
                    }
            }
        }

        /// <summary>Ladles, a sieve and two pans on hooks under a small shelf with jars.</summary>
        private static void Ladles(InteriorMesh m, float c, float half, Color stain)
        {
            float y = 2.02f;
            m.Tone(new Color(0.90f, 0.80f, 0.70f));
            m.Box(Worn, c - half, c + half, y + 0.10f, y + 0.135f, 0f, 0.155f, X, 0.008f, OnWall | InteriorMesh.Bottom);
            m.Tone(stain);
            foreach (int side in new[] { -1, 1 }) m.Rib(Timber, new[] { new Vector3(c + side * (half - 0.08f), y - 0.03f, 0.018f), new Vector3(c + side * (half - 0.08f), y + 0.05f, 0.050f), new Vector3(c + side * (half - 0.08f), y + 0.10f, 0.120f) }, Vector3.right, 0.030f, 0.026f);
            for (int i = 0; i < 5; i++)
            {
                float x = Mathf.Lerp(c - half + 0.10f, c + half - 0.10f, i / 4f), r = 0.045f + 0.014f * Rnd(i, 18), h = 0.13f + 0.07f * Rnd(i, 19);
                m.Tone(i % 2 == 0 ? new Color(0.72f, 0.42f, 0.28f) : new Color(0.40f, 0.52f, 0.50f));
                m.Lathe(Stone, new Vector3(x, y + 0.135f, 0.078f), 10, r * 0.70f, 0f, r, h * 0.30f, r, h * 0.62f, r * 0.62f, h * 0.84f, r * 0.72f, h);
            }
            m.Tone(1f);
            m.Bar(Iron, new Vector3(c - half + 0.04f, y, 0.040f), new Vector3(c + half - 0.04f, y, 0.040f), 0.008f, 5);
            for (int i = 0; i < 5; i++)
            {
                float x = Mathf.Lerp(c - half + 0.14f, c + half - 0.14f, i / 4f), len = 0.30f + 0.05f * (i % 3);
                int slot = i % 2 == 0 ? Brass : Iron;
                m.Bar(slot, new Vector3(x, y, 0.045f), new Vector3(x, y - len, 0.045f), 0.0065f, 5);
                if (i == 1 || i == 3)
                {
                    // A pan seen from its open side.
                    m.Keep();
                    m.Frame(m.World(new Vector3(x, y - len - 0.085f, 0.030f)), m.Way(Vector3.right), m.Way(Vector3.forward), m.Way(Vector3.down));
                    m.Lathe(slot, Vector3.zero, 14, 0.070f, 0f, 0.092f, 0.026f, 0.086f, 0.026f, 0.064f, 0.004f, 0.002f, 0.004f);
                    m.Return();
                }
                else m.Lathe(slot, new Vector3(x, y - len - 0.045f, 0.060f), 10, 0.004f, 0f, 0.030f, 0.010f, 0.045f, 0.040f, 0.040f, 0.040f, 0.026f, 0.014f, 0.002f, 0.008f);
            }
        }

        private static void Blade(InteriorMesh m, Vector3 from, Vector3 way, float length)
        {
            Vector3 side = new Vector3(way.y, -way.x, 0f), up = Vector3.forward;
            m.Tone(1f);
            Vector3 g = from + way * 0.16f, tip = from + way * length, w = side * 0.026f, r = up * 0.010f;
            m.Quad(Mirror, g - w, g + r, tip - way * 0.10f + r, tip - way * 0.10f - w * 0.8f, up * 1f - side * 0.35f, Y);
            m.Quad(Mirror, g + r, g + w, tip - way * 0.10f + w * 0.8f, tip - way * 0.10f + r, up * 1f + side * 0.35f, Y);
            m.Tri(Mirror, tip - way * 0.10f - w * 0.8f, tip - way * 0.10f + r, tip, up - side * 0.35f, Y);
            m.Tri(Mirror, tip - way * 0.10f + r, tip - way * 0.10f + w * 0.8f, tip, up + side * 0.35f, Y);
            m.Bar(Brass, g - side * 0.105f, g + side * 0.105f, 0.013f, 6);
            m.Tone(new Color(0.50f, 0.26f, 0.20f));
            m.Bar(Leather, from + way * 0.02f, g, 0.014f, 7);
            m.Tone(1f);
            m.Gem(Brass, from, 0.022f, 0.026f, 0.026f, 6);
        }

        /// <summary>Two crossed blades behind a small round shield.</summary>
        private static void Swords(InteriorMesh m, float c)
        {
            float y = 1.92f;
            foreach (int side in new[] { -1, 1 })
            {
                Vector3 way = new Vector3(side * 0.62f, 0.785f, 0f).normalized;
                Blade(m, new Vector3(c, y, side < 0 ? 0.030f : 0.048f) - way * 0.52f, way, 1.08f);
            }
            Boss(m, new Vector3(c, y - 0.02f, 0.045f), 0.20f, new Color(0.42f, 0.26f, 0.18f), Iron);
        }

        /// <summary>A round shield seen from the front: a cloth or leather face, a metal rim, a boss and studs.</summary>
        private static void Boss(InteriorMesh m, Vector3 at, float r, Color tone, int metal)
        {
            m.Tone(tone);
            int n = 18;
            for (int i = 0; i < n; i++)
            {
                float t = Mathf.PI * 2f * i / n, u = Mathf.PI * 2f * (i + 1) / n;
                m.Tri(Leather, at + Vector3.forward * 0.040f, at + new Vector3(Mathf.Cos(t) * r, Mathf.Sin(t) * r, 0.012f), at + new Vector3(Mathf.Cos(u) * r, Mathf.Sin(u) * r, 0.012f), Vector3.forward, X);
            }
            m.Tone(1f);
            m.Ring(metal, at + Vector3.forward * 0.012f, r, 0.015f, n, 6, true);
            m.Ring(metal, at + Vector3.forward * 0.032f, r * 0.34f, 0.010f, 14, 5, true);
            m.Gem(Brass, at + Vector3.forward * 0.045f, r * 0.24f, r * 0.24f, r * 0.24f, 8);
            for (int i = 0; i < 8; i++) { float t = Mathf.PI * 0.25f * i; m.Gem(Brass, at + new Vector3(Mathf.Cos(t) * r * 0.76f, Mathf.Sin(t) * r * 0.76f, 0.022f), 0.012f, 0.012f, 0.012f, 5); }
        }

        /// <summary>A pointed shield in two colours with a crystal, over a spear.</summary>
        private static void Shield(InteriorMesh m, float c, Color accent)
        {
            float y = 1.90f;
            m.Tone(new Color(0.80f, 0.66f, 0.54f));
            m.Bar(Timber, new Vector3(c - 0.56f, y - 0.40f, 0.028f), new Vector3(c + 0.50f, y + 0.38f, 0.028f), 0.014f, 7);
            m.Tone(1f);
            Vector3 way = new Vector3(1.06f, 0.78f, 0f).normalized, p = new Vector3(c + 0.50f, y + 0.38f, 0.028f), q = new Vector3(way.y, -way.x, 0f);
            m.Quad(Mirror, p, p + way * 0.07f + q * 0.034f, p + way * 0.20f, p + way * 0.07f - q * 0.034f, Vector3.forward, X);
            Vector2[] line = { new Vector2(0f, 0.27f), new Vector2(0.10f, 0.245f), new Vector2(0.215f, 0.26f), new Vector2(0.205f, 0.02f), new Vector2(0.13f, -0.18f), new Vector2(0f, -0.33f) };
            Color main = Color.Lerp(accent, new Color(0.22f, 0.12f, 0.16f), 0.35f);
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i + 1 < line.Length; i++)
                {
                    Vector3 a = new Vector3(c + side * line[i].x, y + line[i].y, 0.050f - line[i].x * 0.10f), b = new Vector3(c + side * line[i + 1].x, y + line[i + 1].y, 0.050f - line[i + 1].x * 0.10f);
                    m.Tone(side < 0 ? main : Cream);
                    m.Tri(Leather, new Vector3(c, y - 0.02f, 0.074f), a, b, Vector3.forward, Y);
                    m.Tone(1f);
                    m.Bar(Iron, a, b, 0.013f, 5);
                }
            m.Gem(Accent, new Vector3(c, y - 0.02f, 0.080f), 0.040f, 0.075f, 0.075f, 6);
        }

        /// <summary>A framed chart: coast lines, a compass star and a dotted road on old paper.</summary>
        private static void Chart(InteriorMesh m, float c, float half, Color stain, int seed)
        {
            float y0 = 1.36f, y1 = 1.36f + half * 1.45f;
            Frame(m, c, half, y0, y1, Timber, stain, 0.045f);
            float a = c - half + 0.035f, b = c + half - 0.035f, lo = y0 + 0.035f, hi = y1 - 0.035f;
            Patch(m, new Color(0.88f, 0.78f, 0.58f), a, b, lo, hi, 0.014f);
            for (int k = 0; k < 3; k++)
            {
                Vector3 o = new Vector3(Mathf.Lerp(a + 0.16f, b - 0.16f, Rnd(seed + k, 41)), Mathf.Lerp(lo + 0.14f, hi - 0.14f, Rnd(seed + k, 42)), 0.0150f + 0.0006f * k);
                m.Tone(k == 0 ? new Color(0.58f, 0.62f, 0.42f) : k == 1 ? new Color(0.74f, 0.54f, 0.34f) : new Color(0.52f, 0.60f, 0.62f));
                int n = 11;
                for (int i = 0; i < n; i++)
                {
                    float t = Mathf.PI * 2f * i / n, u = Mathf.PI * 2f * (i + 1) / n, r0 = 0.055f + 0.085f * Rnd(seed + k * 20 + i, 43), r1 = 0.055f + 0.085f * Rnd(seed + k * 20 + (i + 1) % n, 43);
                    m.Tri(Cloth, o, o + new Vector3(Mathf.Cos(t) * r0 * 1.3f, Mathf.Sin(t) * r0, 0f), o + new Vector3(Mathf.Cos(u) * r1 * 1.3f, Mathf.Sin(u) * r1, 0f), Vector3.forward, X);
                }
            }
            Vector3 star = new Vector3(b - 0.12f, lo + 0.12f, 0.0180f);
            for (int i = 0; i < 8; i++)
            {
                float t = Mathf.PI * 0.25f * i, r = i % 2 == 0 ? 0.085f : 0.045f;
                m.Tone(i % 2 == 0 ? new Color(0.52f, 0.20f, 0.16f) : new Color(0.34f, 0.28f, 0.22f));
                m.Tri(Cloth, star + new Vector3(Mathf.Cos(t - 0.5f), Mathf.Sin(t - 0.5f), 0f) * 0.018f, star + new Vector3(Mathf.Cos(t), Mathf.Sin(t), 0f) * r, star + new Vector3(Mathf.Cos(t + 0.5f), Mathf.Sin(t + 0.5f), 0f) * 0.018f, Vector3.forward, X);
            }
            for (int i = 0; i < 10; i++) { float t = i / 9f, x = Mathf.Lerp(a + 0.08f, b - 0.16f, t), y = Mathf.Lerp(lo + 0.10f, hi - 0.10f, t) + Mathf.Sin(t * 7f) * 0.05f; Patch(m, new Color(0.46f, 0.16f, 0.14f), x - 0.012f, x + 0.012f, y - 0.005f, y + 0.005f, 0.0186f); }
        }

        /// <summary>Mats and carpets: straw mats under the tea tables, a round carpet in the boutique, a long one between the books.</summary>
        private static void Rugs(InteriorMesh m, InteriorPlan plan, InteriorKind kind, Color accent)
        {
            float w = plan.Size.x, d = plan.Size.z;
            if (kind == InteriorKind.TeaHouse)
            {
                foreach (InteriorPiece p in plan.Pieces)
                {
                    if (p.Name != "Table top") continue;
                    m.Stand(new Vector3(p.Center.x, 0f, p.Center.z));
                    m.Tone(new Color(0.30f, 0.38f, 0.28f));
                    m.Box(Cloth, -1.24f, 1.24f, 0f, 0.008f, -1.24f, 1.24f, X, 0f, OnFloor);
                    for (int i = 0; i < 2; i++) { m.Tone(i == 0 ? new Color(0.84f, 0.76f, 0.52f) : new Color(0.79f, 0.71f, 0.48f)); m.Box(Cloth, i == 0 ? -1.18f : 0.008f, i == 0 ? -0.008f : 1.18f, 0f, 0.0105f, -1.18f, 1.18f, X, 0f, InteriorMesh.Top); }
                }
            }
            else if (kind == InteriorKind.Boutique || kind == InteriorKind.Arcade)
            {
                m.Stand(new Vector3(0f, 0f, kind == InteriorKind.Arcade ? d * 0.52f : d * 0.52f));
                Color main = Color.Lerp(accent, new Color(0.34f, 0.14f, 0.30f), 0.50f);
                float r = kind == InteriorKind.Arcade ? 1.02f : 1.12f;
                float[] rings = { r, r * 0.92f, r * 0.88f, r * 0.56f, r * 0.52f, 0.002f };
                for (int i = 0; i + 1 < rings.Length; i++) { m.Tone(i == 0 || i == 2 || i == 4 ? main : Gold); m.Lathe(Cloth, new Vector3(0f, 0.009f + i * 0.0002f, 0f), 36, rings[i], 0f, rings[i + 1], 0f); }
                m.Tone(main * 0.8f);
                m.Lathe(Cloth, Vector3.zero, 36, r, 0f, r, 0.009f);
                for (int i = 0; i < 8; i++)
                {
                    float a = Mathf.PI * 0.25f * i;
                    Vector3 e = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), t = new Vector3(-e.z, 0f, e.x), o = e * (r * 0.72f) + Vector3.up * 0.0112f;
                    m.Tone(i % 2 == 0 ? Cream : Gold);
                    m.Quad(Cloth, o - e * 0.13f, o + t * 0.07f, o + e * 0.13f, o - t * 0.07f, Vector3.up, X);
                }
            }
            else if (kind == InteriorKind.Bookshop)
            {
                m.Stand(new Vector3(0f, 0f, d * 0.60f));
                Carpet(m, 0.56f, 3.2f, new Color(0.46f, 0.15f, 0.14f), new Color(0.16f, 0.22f, 0.34f));
            }
            else if (kind == InteriorKind.Pawnshop)
            {
                m.Stand(new Vector3(0f, 0f, d * 0.45f));
                Carpet(m, 0.92f, 1.55f, new Color(0.34f, 0.18f, 0.14f), new Color(0.22f, 0.26f, 0.20f));
            }
        }

        private static void Carpet(InteriorMesh m, float w, float d, Color main, Color border)
        {
            m.Tone(border);
            m.Box(Cloth, -w, w, 0f, 0.009f, -d, d, Z, 0f, OnFloor);
            m.Tone(Gold);
            m.Box(Cloth, -w + 0.10f, w - 0.10f, 0f, 0.0102f, -d + 0.10f, d - 0.10f, Z, 0f, InteriorMesh.Top);
            m.Tone(main);
            m.Box(Cloth, -w + 0.125f, w - 0.125f, 0f, 0.0114f, -d + 0.125f, d - 0.125f, Z, 0f, InteriorMesh.Top);
            int n = Mathf.Max(2, Mathf.RoundToInt(d * 2f / 0.9f));
            for (int i = 0; i < n; i++)
            {
                float z = Mathf.Lerp(-d + 0.55f, d - 0.55f, i / (n - 1f));
                m.Tone(i % 2 == 0 ? Gold : Cream);
                Diamond(m, new Vector3(0f, 0.0126f, z), w * 0.42f, 0.30f);
                m.Tone(border);
                Diamond(m, new Vector3(0f, 0.0138f, z), w * 0.28f, 0.20f);
            }
        }
    }
}
