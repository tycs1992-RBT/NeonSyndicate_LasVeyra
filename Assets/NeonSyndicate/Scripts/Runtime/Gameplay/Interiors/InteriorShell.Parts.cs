using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>InteriorShell, the carpentry: panelling, posts, crown, the street door, beams, the chapel's stone and the hanging lamps.</summary>
    public static partial class InteriorShell
    {
        // ------------------------------------------------------------------ walls

        /// <summary>Panelling between two posts: skirting, stiles and rails with raised fields (or upright boards), and the chair rail.</summary>
        private static void Panels(InteriorMesh m, Side s, float x0, float x1, InteriorKind kind, Color stain, Color plaster)
        {
            float w = x1 - x0;
            if (w < 0.08f) return;
            bool painted = kind == InteriorKind.Boutique, boards = kind == InteriorKind.NoodleBar || kind == InteriorKind.Gym || kind == InteriorKind.TeaHouse;
            int slot = painted ? Wall : Timber;
            Color tone = painted ? new Color(0.95f, 0.93f, 0.90f) : stain;
            m.Tone(tone * 0.86f);
            m.Mould(slot, x0, x1, 0.050f, 0f, 0.050f, 0.12f, 0.036f, 0.155f, 0.022f, 0.17f, 0.012f, 0.17f);
            int n = Mathf.Max(1, Mathf.RoundToInt(w / (boards ? 0.17f : 0.62f)));
            float step = w / n;
            if (boards)
            {
                for (int i = 0; i < n; i++)
                {
                    m.Tone(tone * (0.80f + 0.20f * Rnd(i * 31 + (int)(x0 * 100f), 3)));
                    m.Box(slot, x0 + i * step + 0.003f, x0 + (i + 1) * step - 0.003f, 0.16f, 0.98f, 0f, 0.030f, Y, 0.007f, InteriorMesh.PosX | InteriorMesh.NegX | InteriorMesh.Front);
                }
            }
            else
            {
                m.Tone(tone * 0.62f);
                m.Box(slot, x0, x1, 0.16f, 0.98f, 0f, 0.012f, X, 0f, InteriorMesh.Front);
                m.Tone(tone * 0.92f);
                m.Box(slot, x0, x1, 0.165f, 0.255f, 0f, 0.034f, X, 0.007f, InteriorMesh.Front | InteriorMesh.Top);
                m.Box(slot, x0, x1, 0.875f, 0.98f, 0f, 0.034f, X, 0.007f, InteriorMesh.Front | InteriorMesh.Bottom);
                for (int i = 0; i <= n; i++)
                {
                    float c = x0 + i * step, a = i == 0 ? x0 : c - 0.040f, b = i == n ? x1 : c + 0.040f;
                    m.Tone(tone * (0.84f + 0.14f * Rnd(i * 17 + (int)(x0 * 100f), 5)));
                    m.Box(slot, a, b, 0.25f, 0.88f, 0f, 0.034f, Y, 0.007f, InteriorMesh.PosX | InteriorMesh.NegX | InteriorMesh.Front);
                    if (i == n) break;
                    m.Tone(tone * (0.82f + 0.18f * Rnd(i * 29 + (int)(x0 * 100f), 7)));
                    m.Panel(slot, c + 0.052f, c + step - 0.052f, 0.267f, 0.863f, 0.012f, 0.018f, 0.045f, Y);
                }
            }
            m.Tone(painted ? new Color(1f, 1f, 1f) : tone);
            m.Mould(painted ? Brass : slot, x0, x1, 0.030f, 0.965f, 0.052f, 0.985f, 0.066f, 1.005f, 0.066f, 1.030f, 0.050f, 1.048f, 0f, 1.052f);
            if (kind == InteriorKind.TeaHouse) m.Box(Timber, x0, x1, 2.56f, 2.66f, 0f, 0.045f, X, 0.008f, OnWall);
            if (kind == InteriorKind.Boutique && w > 1f)
            {
                // Thin gilt frames on the painted wall.
                float a = x0 + 0.16f, b = x1 - 0.16f, lo = 1.24f, hi = 2.95f;
                if (!Side.Hits(s.Before, a, b, 1.3f, hi))
                {
                    m.Box(Brass, a, b, lo, lo + 0.022f, 0f, 0.016f, X, 0.004f, OnWall);
                    m.Box(Brass, a, b, hi - 0.022f, hi, 0f, 0.016f, X, 0.004f, OnWall);
                    m.Box(Brass, a, a + 0.022f, lo, hi, 0f, 0.016f, Y, 0.004f, OnWall);
                    m.Box(Brass, b - 0.022f, b, lo, hi, 0f, 0.016f, Y, 0.004f, OnWall);
                }
            }
        }

        /// <summary>A post of the frame: foot, shaft and a carved head under the beam.</summary>
        private static void Post(InteriorMesh m, float x, float h, float from, InteriorKind kind, Color stain)
        {
            bool stone = kind == InteriorKind.Gym || kind == InteriorKind.Pawnshop;
            int slot = stone ? Stone : kind == InteriorKind.Boutique ? Wall : Timber;
            Color tone = stone ? new Color(0.94f, 0.92f, 0.90f) : kind == InteriorKind.Boutique ? new Color(0.98f, 0.96f, 0.92f) : stain * 0.92f;
            m.Tone(tone);
            m.Box(slot, x - 0.115f, x + 0.115f, from + 0.20f, h - 0.44f, 0f, 0.092f, Y, 0.016f, InteriorMesh.PosX | InteriorMesh.NegX | InteriorMesh.Front);
            m.Panel(slot, x - 0.062f, x + 0.062f, from + 1.18f, h - 0.62f, 0.0918f, 0.012f, 0.014f, Y);
            m.Tone(tone * 0.94f);
            m.Box(slot, x - 0.150f, x + 0.150f, from, from + 0.21f, 0f, 0.125f, X, 0.014f, OnWall);
            m.Box(slot, x - 0.132f, x + 0.132f, h - 0.50f, h - 0.44f, 0f, 0.110f, X, 0.012f, OnWall);
            m.Box(kind == InteriorKind.Boutique ? Brass : slot, x - 0.160f, x + 0.160f, h - 0.44f, h - 0.25f, 0f, 0.140f, X, 0.022f, OnWall);
        }

        private static void Crown(InteriorMesh m, Side s, float h, InteriorKind kind, Color stain)
        {
            bool stone = kind == InteriorKind.Gym || kind == InteriorKind.Pawnshop;
            m.Tone(stone ? new Color(0.92f, 0.90f, 0.88f) : kind == InteriorKind.Boutique ? new Color(0.98f, 0.96f, 0.92f) : stain);
            m.Mould(stone ? Stone : kind == InteriorKind.Boutique ? Wall : Timber, 0f, s.L, 0f, h - 0.265f, 0.030f, h - 0.255f, 0.030f, h - 0.190f, 0.052f, h - 0.175f, 0.075f, h - 0.120f, 0.125f, h - 0.070f, 0.150f, h - 0.050f, 0.150f, h);
            if (kind == InteriorKind.Boutique) { m.Tone(1f); m.Mould(Brass, 0f, s.L, 0f, h - 0.300f, 0.018f, h - 0.294f, 0.018f, h - 0.276f, 0f, h - 0.270f); }
        }

        // ------------------------------------------------------------------ the street door

        /// <summary>The way out: a double plank door with iron straps and rings in a deep frame, under a lit fan window.</summary>
        private static void Door(InteriorMesh m, float c, InteriorKind kind, Color stain)
        {
            float half = InteriorRooms.DoorWidth * 0.5f, tall = InteriorRooms.DoorHeight, back = -InteriorRooms.Wall + 0.041f;
            bool stone = kind == InteriorKind.Gym || kind == InteriorKind.Pawnshop || kind == InteriorKind.Chapel;
            int frame = stone ? Stone : Timber;
            Color frameTone = stone ? new Color(1f, 0.98f, 0.95f) : stain, leaf = kind == InteriorKind.TeaHouse ? new Color(0.80f, 0.70f, 0.60f) : new Color(0.74f, 0.60f, 0.50f);
            // The cheeks of the opening, its head and the worn doorstep.
            m.Tone(frameTone * 0.80f);
            m.Quad(frame, new Vector3(c - half, 0f, -0.2f), new Vector3(c - half, tall, -0.2f), new Vector3(c - half, tall, 0.01f), new Vector3(c - half, 0f, 0.01f), Vector3.right, Y);
            m.Quad(frame, new Vector3(c + half, 0f, -0.2f), new Vector3(c + half, tall, -0.2f), new Vector3(c + half, tall, 0.01f), new Vector3(c + half, 0f, 0.01f), Vector3.left, Y);
            m.Quad(frame, new Vector3(c - half, tall, -0.2f), new Vector3(c + half, tall, -0.2f), new Vector3(c + half, tall, 0.01f), new Vector3(c - half, tall, 0.01f), Vector3.down, X);
            m.Tone(0.86f);
            m.Quad(Stone, new Vector3(c - half, 0.004f, -0.2f), new Vector3(c + half, 0.004f, -0.2f), new Vector3(c + half, 0.004f, 0.10f), new Vector3(c - half, 0.004f, 0.10f), Vector3.up, X);
            m.Tone(0.30f);
            m.Quad(Timber, new Vector3(c - half, 0f, back + 0.002f), new Vector3(c - half, tall, back + 0.002f), new Vector3(c + half, tall, back + 0.002f), new Vector3(c + half, 0f, back + 0.002f), Vector3.forward, Y);
            for (int side = -1; side <= 1; side += 2)
            {
                float hinge = c + side * (half - 0.01f), mid = c + side * 0.004f, lo = Mathf.Min(hinge, mid), hi = Mathf.Max(hinge, mid), board = (hi - lo) / 5f;
                for (int i = 0; i < 5; i++)
                {
                    m.Tone(leaf * (0.80f + 0.22f * Rnd(i * 13 + side * 5, 11)));
                    m.Box(Timber, lo + i * board + 0.002f, lo + (i + 1) * board - 0.002f, 0.015f, tall - 0.01f, back, back + 0.030f, Y, 0.007f, InteriorMesh.PosX | InteriorMesh.NegX | InteriorMesh.Front);
                }
                float f = back + 0.030f;
                m.Tone(leaf * 0.92f);
                m.Box(Timber, lo + 0.01f, hi - 0.01f, 0.05f, 0.24f, f, f + 0.024f, X, 0.008f, OnWall);
                m.Box(Timber, lo + 0.01f, hi - 0.01f, 1.22f, 1.36f, f, f + 0.024f, X, 0.008f, OnWall);
                m.Box(Timber, lo + 0.01f, hi - 0.01f, tall - 0.22f, tall - 0.05f, f, f + 0.024f, X, 0.008f, OnWall);
                m.Tone(1f);
                foreach (float y in new[] { 0.52f, 1.98f })
                {
                    // Strap hinge: a tapering band that ends in a leaf point, with studs.
                    float end = hinge - side * 0.70f, neck = hinge - side * 0.56f;
                    m.Cut(Iron, new[] { new Vector2(hinge, y - 0.036f), new Vector2(hinge, y + 0.036f), new Vector2(neck, y + 0.020f), new Vector2(neck, y - 0.020f) }, f, f + 0.012f, X, false);
                    m.Cut(Iron, new[] { new Vector2(neck, y + 0.018f), new Vector2(neck - side * 0.055f, y + 0.062f), new Vector2(end - side * 0.06f, y), new Vector2(neck - side * 0.055f, y - 0.062f), new Vector2(neck, y - 0.018f) }, f, f + 0.012f, X, false);
                    for (int k = 0; k < 4; k++) { float x = hinge - side * (0.07f + k * 0.15f); m.Panel(Brass, x - 0.017f, x + 0.017f, y - 0.017f, y + 0.017f, f + 0.012f, 0.013f, 0.014f, X); }
                }
                float ring = c + side * 0.115f;
                m.Cut(Iron, new[] { new Vector2(ring, 1.09f), new Vector2(ring - 0.045f, 1.15f), new Vector2(ring, 1.215f), new Vector2(ring + 0.045f, 1.15f) }, f, f + 0.012f, Y, false);
                m.Ring(Brass, new Vector3(ring, 1.085f, f + 0.024f), 0.070f, 0.010f, 14, 6, true);
                m.Lathe(Brass, new Vector3(ring, 1.143f, f + 0.020f), 8, 0.018f, -0.012f, 0.018f, 0.012f);
                // The frame on the wall and the thin line of light along it.
                float a = c + side * half, b = c + side * (half + 0.185f);
                m.Tone(frameTone);
                m.Box(frame, a, b, 0f, tall + 0.02f, 0f, 0.090f, Y, 0.018f, InteriorMesh.PosX | InteriorMesh.NegX | InteriorMesh.Front);
                m.Box(frame, a - side * 0.0f, b + side * 0.030f, 0f, 0.24f, 0f, 0.118f, X, 0.016f, OnWall);
                m.Box(Accent, a + side * 0.022f, a + side * 0.040f, 0.26f, tall - 0.02f, 0.085f, 0.0945f, Y, 0f, OnWall);
            }
            m.Tone(frameTone);
            m.Box(frame, c - half - 0.235f, c + half + 0.235f, tall, tall + 0.135f, 0f, 0.110f, X, 0.020f, OnWall | InteriorMesh.Bottom);
            m.Box(Accent, c - half - 0.03f, c + half + 0.03f, tall + 0.018f, tall + 0.034f, 0.105f, 0.1145f, X, 0f, OnWall | InteriorMesh.Bottom);
            float foot = tall + 0.135f, rise = 0.56f;
            m.Arch(frame, c, foot, half - 0.06f, rise, 0.125f, 0f, 0.095f, 8);
            m.ArchField(InteriorPalette.Paper, c, foot, half - 0.05f, rise + 0.01f, 0.014f, 8);
            m.Tone(1f);
            Vector2[] line = InteriorMesh.Pointed(c, foot, half - 0.06f, rise, 8), small = InteriorMesh.Pointed(c, foot, 0.30f, 0.24f, 5);
            foreach (int i in new[] { 3, 6, 8, 10, 13 }) m.Bar(Iron, new Vector3(c, foot, 0.022f), InteriorMesh.V(line[i], 0.022f), 0.011f, 4);
            for (int i = 0; i + 1 < small.Length; i++) m.Bar(Iron, InteriorMesh.V(small[i], 0.022f), InteriorMesh.V(small[i + 1], 0.022f), 0.011f, 4);
            m.Gem(Accent, new Vector3(c, foot + rise + 0.055f, 0.105f), 0.045f, 0.075f, 0.075f, 4);
        }

        // ------------------------------------------------------------------ ceilings

        private static void Beams(InteriorMesh m, InteriorPlan plan, InteriorKind kind, Color stain, Color plaster)
        {
            float w = plan.Size.x * 0.5f, h = plan.Size.y, d = plan.Size.z;
            bool planks = kind == InteriorKind.NoodleBar || kind == InteriorKind.TeaHouse || kind == InteriorKind.Gym || kind == InteriorKind.Bookshop;
            m.Frame(new Vector3(0f, h, 0f), Vector3.right, Vector3.forward, Vector3.down);
            m.Tone(planks ? stain * 0.95f : Color.Lerp(plaster, new Color(0.93f, 0.88f, 0.80f), 0.55f));
            m.Field(planks ? InteriorPalette.Worn : Wall, -w, w, 0f, d, 0f, 1f, Y);
            m.Room();
            float[] lines = BeamLines(plan);
            for (int i = 0; i < lines.Length; i++)
            {
                m.Tone(stain * (0.86f + 0.14f * Rnd(i, 23)));
                m.Box(Timber, -w, w, h - 0.25f, h, lines[i] - 0.105f, lines[i] + 0.105f, X, 0.022f, InteriorMesh.Front | InteriorMesh.Back | InteriorMesh.Bottom);
                for (int side = -1; side <= 1; side += 2)
                {
                    // Curved braces carry each beam.
                    Vector3[] path = new Vector3[6];
                    for (int k = 0; k < 6; k++)
                    {
                        float a = Mathf.PI * 0.5f * k / 5f;
                        path[k] = new Vector3(side * (w - 0.05f - 0.62f * (1f - Mathf.Cos(a))), h - 0.94f + 0.68f * Mathf.Sin(a), lines[i]);
                    }
                    m.Rib(Timber, path, Vector3.forward, 0.10f, 0.115f);
                    m.Box(Timber, side * (w - 0.155f), side * w, h - 0.985f, h - 0.900f, lines[i] - 0.085f, lines[i] + 0.085f, X, 0.014f, InteriorMesh.All);
                }
            }
            foreach (float x in w > 5.5f ? new[] { -w * 0.5f, 0f, w * 0.5f } : new[] { -w * 0.42f, w * 0.42f })
            {
                m.Tone(stain * 0.88f);
                m.Box(Timber, x - 0.065f, x + 0.065f, h - 0.13f, h, 0f, d, Z, 0.014f, InteriorMesh.PosX | InteriorMesh.NegX | InteriorMesh.Bottom);
            }
        }

        // ------------------------------------------------------------------ the chapel

        /// <summary>Stone piers with pointed blind arches and, in every second bay, a narrow window of coloured crystal.</summary>
        private static void ChapelWall(InteriorMesh m, Side s, float h, int seed)
        {
            float spring = 3.55f;
            Color pale = new Color(1f, 0.98f, 0.95f);
            m.Tone(pale * 0.92f);
            for (int i = 0; i < s.Bays.Count; i++)
            {
                float a = s.Bays[i].x, b = s.Bays[i].y;
                m.Mould(Stone, a, b, 0.090f, 0f, 0.090f, 0.34f, 0.055f, 0.40f, 0.055f, 0.52f, 0f, 0.56f);
                float mid = (a + b) * 0.5f, half = Mathf.Min(1.05f, (b - a) * 0.5f - 0.16f);
                if (half < 0.5f) continue;
                bool side = !s.Door && s.L > 14f;
                if (!side && Side.Hits(s.Hung, mid - half, mid + half, 2.2f, 4f)) continue;
                m.Arch(Stone, mid, 2.15f, half, half * 1.18f, 0.115f, 0f, 0.075f, 8);
                foreach (float x in new[] { mid - half - 0.057f, mid + half + 0.057f })
                {
                    m.Lathe(Stone, new Vector3(x, 0f, 0.045f), 10, 0.082f, 0.55f, 0.082f, 0.62f, 0.052f, 0.68f, 0.052f, 1.98f, 0.060f, 2.0f, 0.085f, 2.10f, 0.085f, 2.16f);
                }
                if (!side) continue;
                float wh = 0.34f, w0 = 1.45f, w1 = 2.35f;
                int glow = (i + (s.R.z > 0f ? 0 : 1)) % 2 == 0 ? Accent : InteriorPalette.Second;
                m.Box(glow, mid - wh, mid + wh, w0, w1, 0f, 0.012f, Y, 0f, InteriorMesh.Front);
                m.ArchField(glow, mid, w1, wh, 0.62f, 0.012f, 6);
                m.Tone(pale);
                m.Arch(Stone, mid, w1, wh, 0.62f, 0.075f, 0f, 0.050f, 6);
                m.Box(Stone, mid - wh - 0.075f, mid - wh, w0, w1, 0f, 0.050f, Y, 0.010f, InteriorMesh.PosX | InteriorMesh.NegX | InteriorMesh.Front);
                m.Box(Stone, mid + wh, mid + wh + 0.075f, w0, w1, 0f, 0.050f, Y, 0.010f, InteriorMesh.PosX | InteriorMesh.NegX | InteriorMesh.Front);
                m.Box(Stone, mid - wh - 0.13f, mid + wh + 0.13f, w0 - 0.10f, w0, 0f, 0.085f, X, 0.016f, OnWall | InteriorMesh.Bottom);
                m.Tone(1f);
                Leads(m, mid, w0, w1, wh, 0.62f, 0.020f, 0.17f);
                m.Tone(pale * 0.92f);
            }
            foreach (float x in s.Posts)
            {
                // On the two short walls only the corners carry ribs.
                if (s.L < 14f && x > 0.6f && x < s.L - 0.6f)
                {
                    m.Tone(pale * 0.92f);
                    m.Mould(Stone, x - 0.24f, x + 0.24f, 0.090f, 0f, 0.090f, 0.34f, 0.055f, 0.40f, 0.055f, 0.52f, 0f, 0.56f);
                    continue;
                }
                m.Tone(pale);
                m.Box(Stone, x - 0.17f, x + 0.17f, 0.42f, spring, 0f, 0.085f, Y, 0.016f, InteriorMesh.PosX | InteriorMesh.NegX | InteriorMesh.Front);
                m.Box(Stone, x - 0.215f, x + 0.215f, 0f, 0.42f, 0f, 0.150f, X, 0.024f, OnWall);
                m.Lathe(Stone, new Vector3(x, 0f, 0.095f), 12, 0.104f, 0.42f, 0.104f, 0.50f, 0.080f, 0.58f, 0.080f, spring - 0.30f, 0.092f, spring - 0.28f, 0.092f, spring - 0.24f, 0.080f, spring - 0.22f, 0.135f, spring - 0.05f, 0.135f, spring);
                m.Box(Stone, x - 0.21f, x + 0.21f, spring, spring + 0.10f, 0f, 0.235f, X, 0.020f, OnWall | InteriorMesh.Bottom);
            }
        }

        /// <summary>The lead of a pointed window: a diamond net of thin bars, cut to its outline.</summary>
        internal static void Leads(InteriorMesh m, float c, float y0, float y1, float half, float rise, float z, float cell)
        {
            Vector2[] top = InteriorMesh.Pointed(c, y1, half, rise, 10);
            int n = Mathf.CeilToInt((y1 + rise - y0 + half * 2f) / cell);
            for (int way = -1; way <= 1; way += 2)
                for (int i = 0; i <= n; i++)
                {
                    float at = y0 - half * 2f + i * cell;
                    Vector2 from = Vector2.zero, to = Vector2.zero;
                    bool any = false;
                    for (int k = 0; k <= 24; k++)
                    {
                        float x = -half + half * 2f * k / 24f, y = at + (way > 0 ? x + half : half - x) * 1.25f;
                        if (y < y0 || y > Height(top, c + x)) continue;
                        if (!any) from = new Vector2(c + x, y);
                        to = new Vector2(c + x, y);
                        any = true;
                    }
                    if (any && (to - from).sqrMagnitude > 0.004f) m.Bar(Iron, InteriorMesh.V(from, z), InteriorMesh.V(to, z), 0.007f, 3);
                }
        }

        private static float Height(Vector2[] line, float x)
        {
            for (int i = 0; i + 1 < line.Length; i++)
                if (x >= line[i].x && x <= line[i + 1].x) return Mathf.Lerp(line[i].y, line[i + 1].y, Mathf.InverseLerp(line[i].x, line[i + 1].x, x));
            return float.MinValue;
        }

        /// <summary>The stone vault: pointed ribs from pier to pier with plastered fields between them and a ridge rib along the middle.</summary>
        private static void Vault(InteriorMesh m, Vector3 size, Color plaster)
        {
            float w = size.x * 0.5f, spring = 3.60f, rise = size.y - 0.10f - spring;
            int parts = Mathf.Max(1, Mathf.RoundToInt(size.z / 3f));
            Vector2[] web = InteriorMesh.Pointed(0f, spring, w, rise, 9), rib = InteriorMesh.Pointed(0f, spring, w - 0.10f, rise - 0.12f, 9);
            m.Room();
            m.Tone(Color.Lerp(plaster, new Color(0.96f, 0.92f, 0.86f), 0.5f));
            Vector3[] line = new Vector3[web.Length], inward = new Vector3[web.Length];
            for (int i = 0; i < web.Length; i++)
            {
                Vector2 step = web[Mathf.Min(web.Length - 1, i + 1)] - web[Mathf.Max(0, i - 1)];
                line[i] = new Vector3(web[i].x, web[i].y, 0f);
                inward[i] = new Vector3(step.y, -step.x, 0f);
            }
            m.Sheet(Wall, line, inward, Vector3.forward, size.z, parts * 4);
            m.Tone(new Color(1f, 0.98f, 0.95f));
            for (int b = 0; b <= parts; b++)
            {
                float z = Mathf.Clamp(size.z * b / parts, 0.13f, size.z - 0.13f);
                Vector3[] path = new Vector3[rib.Length];
                for (int i = 0; i < rib.Length; i++) path[i] = new Vector3(rib[i].x, rib[i].y, z);
                m.Rib(Stone, path, Vector3.forward, 0.22f, 0.24f);
                for (int i = 0; i < path.Length; i++) path[i] += new Vector3(rib[i].x < 0f ? 0.04f : rib[i].x > 0f ? -0.04f : 0f, -0.13f, 0f);
                m.Rib(Stone, path, Vector3.forward, 0.10f, 0.11f);
            }
            m.Box(Stone, -0.09f, 0.09f, size.y - 0.32f, size.y, 0f, size.z, Z, 0.02f, InteriorMesh.PosX | InteriorMesh.NegX | InteriorMesh.Bottom);
            // Diagonal ribs meet at a carved stone in the middle of each bay.
            for (int b = 0; b < parts; b++)
            {
                float z0 = size.z * b / parts, z1 = size.z * (b + 1) / parts;
                for (int way = 0; way < 2; way++)
                {
                    Vector3[] path = new Vector3[rib.Length];
                    for (int i = 0; i < rib.Length; i++) path[i] = new Vector3(rib[i].x, rib[i].y + 0.06f, Mathf.Lerp(way == 0 ? z0 : z1, way == 0 ? z1 : z0, i / (rib.Length - 1f)));
                    m.Rib(Stone, path, Vector3.forward, 0.12f, 0.13f);
                }
                m.Lathe(Stone, new Vector3(0f, size.y - 0.44f, (z0 + z1) * 0.5f), 10, 0.05f, 0f, 0.17f, 0.05f, 0.19f, 0.12f, 0.12f, 0.20f);
            }
        }

        // ------------------------------------------------------------------ lamps

        /// <summary>The hanging lamps, one for every glowing plate of the plan (and the paper lanterns of the noodle bar).</summary>
        public static InteriorMesh Lamps(InteriorPlan plan, InteriorKind kind)
        {
            InteriorMesh m = new InteriorMesh(InteriorPalette.Count);
            float y = LampHeight(plan), top = plan.Size.y > 6f ? plan.Size.y - 0.35f : plan.Size.y - 0.24f;
            foreach (InteriorPiece p in plan.Pieces)
            {
                if (p.Name == "Lantern") { m.Stand(new Vector3(p.Center.x, 0f, p.Center.z)); PaperLantern(m, p.Center.y, plan.Size.y); continue; }
                if (p.Name != "Ceiling lamp") continue;
                m.Stand(new Vector3(p.Center.x, 0f, p.Center.z));
                m.Tone(1f);
                switch (kind)
                {
                    case InteriorKind.TeaHouse: BoxLantern(m, y, top, 0.20f, 0.42f, Timber, InteriorPalette.Paper); break;
                    case InteriorKind.Pawnshop: BoxLantern(m, y, top, 0.13f, 0.36f, Iron, Lamp); break;
                    case InteriorKind.Boutique: RingLamp(m, y, top, 0.46f, 6, Brass, true); break;
                    case InteriorKind.Bookshop: RingLamp(m, y, top, 0.40f, 5, Brass, false); break;
                    case InteriorKind.Chapel: RingLamp(m, y, top, 0.78f, 10, Iron, false); RingLamp(m, y + 0.42f, top, 0.42f, 6, Iron, false); break;
                    case InteriorKind.Gym: RingLamp(m, y, top, 0.55f, 6, Iron, false); break;
                    case InteriorKind.Arcade: CrystalLamp(m, y, top); break;
                    default: RingLamp(m, y, top, 0.36f, 4, Iron, false); break;
                }
            }
            return m;
        }

        /// <summary>A ring of iron or brass on three rods, with lamp glasses standing on it and, in a fine shop, crystal drops.</summary>
        private static void RingLamp(InteriorMesh m, float y, float top, float radius, int cups, int metal, bool drops)
        {
            m.Tone(1f);
            m.Ring(metal, new Vector3(0f, y, 0f), radius, 0.017f, 24, 6, false);
            m.Ring(metal, new Vector3(0f, y - 0.045f, 0f), radius * 0.96f, 0.008f, 20, 4, false);
            Vector3 hub = new Vector3(0f, y + 0.36f, 0f);
            for (int i = 0; i < 3; i++) { float a = Mathf.PI * 2f * (i + 0.25f) / 3f; m.Bar(metal, new Vector3(Mathf.Cos(a) * radius, y, Mathf.Sin(a) * radius), hub, 0.007f, 5); }
            m.Bar(metal, hub, new Vector3(0f, top, 0f), 0.010f, 6);
            m.Lathe(metal, hub, 10, 0.004f, -0.05f, 0.030f, -0.02f, 0.034f, 0.01f, 0.012f, 0.05f);
            m.Lathe(metal, new Vector3(0f, top - 0.05f, 0f), 10, 0.012f, 0f, 0.055f, 0.025f, 0.060f, 0.05f);
            for (int i = 0; i < cups; i++)
            {
                float a = Mathf.PI * 2f * i / cups;
                Vector3 at = new Vector3(Mathf.Cos(a) * radius, y, Mathf.Sin(a) * radius);
                m.Lathe(metal, at, 8, 0.012f, 0.01f, 0.020f, 0.035f, 0.046f, 0.055f, 0.046f, 0.066f);
                m.Lathe(Lamp, at, 8, 0.024f, 0.060f, 0.038f, 0.095f, 0.036f, 0.135f, 0.018f, 0.180f, 0.004f, 0.205f);
                if (drops) m.Gem(InteriorPalette.Second, at - Vector3.up * 0.085f, 0.016f, 0.050f, 0.022f, 5);
            }
            if (drops) m.Gem(InteriorPalette.Second, hub - Vector3.up * 0.16f, 0.040f, 0.11f, 0.05f, 6);
        }

        /// <summary>A lantern with four posts, a little roof and glass or paper between them.</summary>
        private static void BoxLantern(InteriorMesh m, float y, float top, float half, float tall, int frame, int glass)
        {
            float lo = y - tall * 0.5f, hi = y + tall * 0.5f, bar = frame == Timber ? 0.014f : 0.009f;
            m.Tone(frame == Timber ? new Color(0.80f, 0.70f, 0.60f) : Color.white);
            m.Box(glass, -half + bar, half - bar, lo + 0.02f, hi - 0.02f, -half + bar, half - bar, Y);
            for (int i = 0; i < 4; i++)
            {
                float x = (i & 1) == 0 ? -half : half, z = (i & 2) == 0 ? -half : half;
                m.Box(frame, x - bar, x + bar, lo, hi, z - bar, z + bar, Y, 0.003f);
            }
            m.Box(frame, -half - bar * 1.6f, half + bar * 1.6f, lo - 0.018f, lo + 0.010f, -half - bar * 1.6f, half + bar * 1.6f, X, 0.005f);
            m.Box(frame, -half - bar * 1.6f, half + bar * 1.6f, hi - 0.010f, hi + 0.018f, -half - bar * 1.6f, half + bar * 1.6f, X, 0.005f);
            for (int side = -1; side <= 1; side += 2)
            {
                m.Box(frame, -bar * 0.6f, bar * 0.6f, lo, hi, side * half - bar * 0.7f, side * half + bar * 0.7f, Y);
                m.Box(frame, side * half - bar * 0.7f, side * half + bar * 0.7f, lo, hi, -bar * 0.6f, bar * 0.6f, Y);
                m.Box(frame, -half, half, y - bar * 0.6f, y + bar * 0.6f, side * half - bar * 0.7f, side * half + bar * 0.7f, X);
                m.Box(frame, side * half - bar * 0.7f, side * half + bar * 0.7f, y - bar * 0.6f, y + bar * 0.6f, -half, half, Z);
            }
            m.Lathe(frame, new Vector3(0f, hi + 0.018f, 0f), 12, half * 1.28f, 0f, half * 0.66f, 0.055f, half * 0.24f, 0.10f, 0.018f, 0.13f, 0.018f, 0.16f);
            m.Bar(Iron, new Vector3(0f, hi + 0.16f, 0f), new Vector3(0f, top, 0f), 0.009f, 6);
        }

        /// <summary>A paper lantern with hoops, a wooden cap at both ends and a small tassel.</summary>
        private static void PaperLantern(InteriorMesh m, float middle, float ceiling)
        {
            float lo = Mathf.Max(2.74f, middle - 0.34f), tall = 0.52f, r = 0.19f;
            Vector3 at = new Vector3(0f, lo, 0f);
            m.Tone(1f);
            m.Lathe(InteriorPalette.Paper, at, 16, r * 0.62f, 0f, r * 0.90f, tall * 0.18f, r, tall * 0.42f, r, tall * 0.58f, r * 0.90f, tall * 0.82f, r * 0.62f, tall);
            m.Tone(new Color(0.55f, 0.42f, 0.36f));
            m.Lathe(Timber, at - Vector3.up * 0.035f, 14, 0.02f, -0.004f, r * 0.60f, 0f, r * 0.66f, 0.040f, r * 0.60f, 0.045f);
            m.Lathe(Timber, at + Vector3.up * (tall - 0.006f), 14, r * 0.62f, 0f, r * 0.66f, 0.008f, r * 0.60f, 0.044f, 0.02f, 0.050f);
            for (int i = 1; i < 5; i++)
            {
                float t = i / 5f, bulge = r * (0.62f + 0.385f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * 1.0f)));
                m.Ring(Timber, at + Vector3.up * (tall * t), Mathf.Min(r + 0.004f, bulge + 0.012f), 0.0045f, 16, 3, false);
            }
            m.Bar(Iron, at + Vector3.up * (tall + 0.04f), new Vector3(0f, ceiling, 0f), 0.006f, 5);
            m.Tone(new Color(0.75f, 0.16f, 0.10f));
            m.Lathe(InteriorPalette.Cloth, at - Vector3.up * 0.13f, 8, 0.016f, 0f, 0.010f, 0.06f, 0.014f, 0.075f, 0.004f, 0.095f);
        }

        /// <summary>A crown of hanging crystals in a brass claw around a warm heart.</summary>
        private static void CrystalLamp(InteriorMesh m, float y, float top)
        {
            m.Tone(1f);
            m.Ring(Brass, new Vector3(0f, y + 0.12f, 0f), 0.22f, 0.014f, 20, 6, false);
            m.Lathe(Brass, new Vector3(0f, y + 0.30f, 0f), 12, 0.012f, -0.02f, 0.050f, 0f, 0.055f, 0.04f, 0.014f, 0.08f);
            m.Bar(Brass, new Vector3(0f, y + 0.34f, 0f), new Vector3(0f, top, 0f), 0.011f, 6);
            m.Gem(Lamp, new Vector3(0f, y + 0.10f, 0f), 0.075f, 0.13f, 0.11f, 6);
            for (int i = 0; i < 6; i++)
            {
                float a = Mathf.PI * 2f * i / 6f;
                Vector3 e = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                m.Bar(Brass, new Vector3(0f, y + 0.33f, 0f), e * 0.22f + Vector3.up * (y + 0.12f), 0.007f, 5);
                m.Gem(i % 2 == 0 ? Accent : InteriorPalette.Second, e * 0.22f + Vector3.up * (y + 0.085f), 0.040f, i % 2 == 0 ? 0.24f : 0.17f, 0.06f, 5);
            }
        }

        /// <summary>A fixed random number from 0 to 1 for a piece, so that a room always looks the same.</summary>
        internal static float Rnd(int seed, int k)
        {
            unchecked
            {
                uint h = (uint)(seed * 73856093 ^ k * 19349663);
                h ^= h >> 13; h *= 1274126177u; h ^= h >> 16;
                return (h & 0xffff) / 65535f;
            }
        }
    }
}
