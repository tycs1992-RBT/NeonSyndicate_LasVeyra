using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>InteriorFurnish, the chapel (pews, altar, window, carpet) and the crystal cabinets of the arcade.</summary>
    public static partial class InteriorFurnish
    {
        /// <summary>
        /// A pew with carved ends: a panelled back towards the street door, the seat, and the book rest of the plan's tall
        /// board, so that whoever sits here looks at the altar.
        /// </summary>
        private static void Pew(InteriorMesh m, Vector3 foot, float length, Color stain, int n)
        {
            float w = length * 0.5f;
            m.Stand(foot);
            Color tone = new Color(Mathf.Min(1f, stain.r * 1.12f), Mathf.Min(1f, stain.g * 1.08f), Mathf.Min(1f, stain.b * 1.02f));
            m.Tone(tone);
            m.Box(Timber, -w + 0.03f, w - 0.03f, 0.425f, 0.490f, -0.200f, 0.215f, X, 0.014f, InteriorMesh.All);
            // The back (towards the door) and the book rest (towards the altar).
            m.Tone(tone * 0.80f);
            m.Box(Timber, -w + 0.03f, w - 0.03f, 0.10f, 1.06f, 0.185f, 0.212f, X, 0f, InteriorMesh.Front | InteriorMesh.Back);
            m.Box(Timber, -w + 0.03f, w - 0.03f, 0.10f, 1.02f, -0.236f, -0.206f, X, 0f, InteriorMesh.Front | InteriorMesh.Back);
            int panels = Mathf.Max(3, Mathf.RoundToInt(length / 0.75f));
            float step = (length - 0.10f) / panels;
            for (int i = 0; i < panels; i++)
            {
                float a = -w + 0.05f + i * step;
                m.Tone(tone * (0.88f + 0.12f * Rnd(i + n * 3, 81)));
                m.Panel(Timber, a + 0.055f, a + step - 0.055f, 0.24f, 0.90f, 0.212f, 0.018f, 0.045f, Y);
            }
            m.Tone(tone);
            m.Box(Timber, -w + 0.02f, w - 0.02f, 1.035f, 1.115f, 0.170f, 0.250f, X, 0.022f, InteriorMesh.All);
            m.Box(Timber, -w + 0.02f, w - 0.02f, 0.09f, 0.18f, 0.180f, 0.235f, X, 0.010f, OnWall);
            m.Box(Timber, -w + 0.02f, w - 0.02f, 1.010f, 1.055f, -0.270f, -0.130f, X, 0.012f, InteriorMesh.All);
            foreach (int side in new[] { -1, 1 })
            {
                // Pew ends: a board with a pointed head and a carved knob.
                m.Frame(foot + Vector3.right * (side * w), Vector3.back, Vector3.up, Vector3.right * side);
                m.Tone(tone * 0.96f);
                m.Cut(Timber, new[] { new Vector2(-0.275f, 0f), new Vector2(-0.275f, 0.98f), new Vector2(-0.225f, 1.13f), new Vector2(-0.10f, 1.22f), new Vector2(0f, 1.34f), new Vector2(0.10f, 1.22f), new Vector2(0.225f, 1.13f), new Vector2(0.275f, 0.98f), new Vector2(0.275f, 0f) }, -0.055f, 0.012f, Y);
                m.Box(Timber, -0.290f, 0.290f, 0f, 0.11f, -0.060f, 0.022f, X, 0.010f, OnFloor);
                m.Tone(tone * 0.80f);
                m.Arch(Timber, 0f, 0.72f, 0.150f, 0.26f, 0.026f, 0.010f, 0.026f, 6);
                m.Box(Timber, -0.176f, -0.150f, 0.24f, 0.72f, 0.010f, 0.026f, Y, 0.004f, Upright);
                m.Box(Timber, 0.150f, 0.176f, 0.24f, 0.72f, 0.010f, 0.026f, Y, 0.004f, Upright);
                m.Box(Timber, -0.176f, 0.176f, 0.215f, 0.245f, 0.010f, 0.030f, X, 0.004f, OnWall);
                m.Tone(tone);
                m.Lathe(Timber, new Vector3(0f, 1.32f, -0.022f), 8, 0.020f, 0f, 0.034f, 0.025f, 0.018f, 0.045f, 0.040f, 0.085f, 0.026f, 0.125f, 0.002f, 0.165f);
            }
        }

        private static void Step(InteriorMesh m, Vector3 foot, Vector3 size)
        {
            float w = size.x * 0.5f, d = size.z * 0.5f, h = size.y;
            m.Stand(foot);
            m.Tone(new Color(0.90f, 0.88f, 0.85f));
            m.Box(Stone, -w, w, 0f, 0.075f, -d, d, X, 0.012f, OnFloor);
            m.Box(Stone, -w + 0.045f, w - 0.045f, 0.07f, h - 0.060f, -d + 0.045f, d - 0.045f, X, 0f, InteriorMesh.PosX | InteriorMesh.NegX | InteriorMesh.Front | InteriorMesh.Back);
            m.Tone(new Color(1f, 0.98f, 0.95f));
            m.Box(Stone, -w, w, h - 0.065f, h, -d, d, X, 0.018f, InteriorMesh.All);
        }

        /// <summary>The altar: a stone table with a row of blind arches, a cloth with a gold hem and a crystal in its middle.</summary>
        private static void Altar(InteriorMesh m, Vector3 foot, Vector3 size, Color accent)
        {
            float w = size.x * 0.5f, d = size.z * 0.5f, y0 = 0.30f, y1 = 1.30f;
            m.Stand(foot);
            m.Tone(new Color(0.96f, 0.94f, 0.91f));
            m.Box(Stone, -w, w, y0, y0 + 0.12f, -d, d, X, 0.022f, OnFloor);
            m.Box(Stone, -w + 0.10f, w - 0.10f, y0 + 0.11f, y1 - 0.11f, -d + 0.09f, d - 0.09f, X, 0.010f, InteriorMesh.All);
            m.Tone(1f);
            m.Box(Stone, -w, w, y1 - 0.115f, y1, -d, d, X, 0.026f, InteriorMesh.All);
            for (int i = 0; i < 6; i++)
            {
                float c = Mathf.Lerp(-w + 0.29f, w - 0.29f, i / 5f);
                m.Arch(Stone, c, 0.86f, 0.115f, 0.17f, 0.030f, d - 0.095f, d - 0.045f, 5);
                foreach (int side in new[] { -1, 1 }) m.Box(Stone, c + side * 0.130f - 0.015f, c + side * 0.130f + 0.015f, y0 + 0.12f, 0.86f, d - 0.095f, d - 0.045f, Y, 0.006f, Upright);
            }
            Color deep = Color.Lerp(accent, new Color(0.22f, 0.06f, 0.30f), 0.55f);
            m.Tone(deep);
            m.Box(Cloth, -0.52f, 0.52f, y1, y1 + 0.007f, -d - 0.006f, d + 0.006f, X, 0f, OnFloor);
            m.Box(Cloth, -0.52f, 0.52f, 0.74f, y1 + 0.007f, d - 0.02f, d + 0.007f, Y, 0f, OnWall | InteriorMesh.Bottom);
            m.Tone(Gold);
            m.Box(Cloth, -0.52f, 0.52f, 0.72f, 0.785f, d - 0.02f, d + 0.011f, X, 0f, OnWall | InteriorMesh.Bottom);
            foreach (int side in new[] { -1, 1 }) m.Box(Cloth, side * 0.475f - 0.014f, side * 0.475f + 0.014f, 0.78f, y1 + 0.009f, d - 0.02f, d + 0.0095f, Y, 0f, OnWall);
            m.Tone(1f);
            m.Gem(Accent, new Vector3(0f, 1.04f, d + 0.012f), 0.060f, 0.13f, 0.13f, 4);
            m.Lathe(Brass, new Vector3(0f, y1 + 0.007f, 0.02f), 14, 0.10f, 0f, 0.105f, 0.016f, 0.030f, 0.050f, 0.026f, 0.110f, 0.060f, 0.140f, 0.066f, 0.165f);
            m.Gem(Second, new Vector3(0f, y1 + 0.27f, 0.02f), 0.070f, 0.11f, 0.26f, 6);
        }

        /// <summary>The great window behind the altar: two pointed lights and a rose of coloured crystal in stone tracery.</summary>
        private static void Window(InteriorMesh m, Vector3 wall, float y0, Vector3 size)
        {
            m.Face(wall, Vector3.back);
            float half = size.x * 0.5f - 0.05f, top = y0 + size.y, spring = y0 + size.y * 0.50f, rise = top - spring - 0.12f;
            Color pale = new Color(1f, 0.98f, 0.95f);
            m.Tone(new Color(0.60f, 0.58f, 0.56f));
            m.Box(Stone, -half, half, y0, spring, 0f, 0.020f, X, 0f, InteriorMesh.Front);
            m.ArchField(Stone, 0f, spring, half, rise, 0.020f, 10);
            float w = half * 0.42f, up = spring - 0.18f, tip = w * 1.5f;
            foreach (int side in new[] { -1, 1 })
            {
                float c = side * half * 0.49f;
                int glow = side < 0 ? Accent : Second;
                m.Box(glow, c - w, c + w, y0 + 0.10f, up, 0f, 0.034f, Y, 0f, InteriorMesh.Front);
                m.ArchField(glow, c, up, w, tip, 0.034f, 7);
                m.Tone(1f);
                InteriorShell.Leads(m, c, y0 + 0.10f, up, w, tip, 0.042f, 0.24f);
                m.Tone(pale);
                m.Arch(Stone, c, up, w, tip, 0.060f, 0f, 0.085f, 7);
                m.Box(Stone, c - w - 0.060f, c - w, y0 + 0.06f, up, 0f, 0.085f, Y, 0.014f, Upright);
                m.Box(Stone, c + w, c + w + 0.060f, y0 + 0.06f, up, 0f, 0.085f, Y, 0.014f, Upright);
            }
            // The rose.
            float r = half * 0.37f, ry = up + tip + r * 0.72f;
            m.Frame(wall + Vector3.up * ry, Vector3.right, Vector3.back, Vector3.up);
            m.Lathe(Lamp, Vector3.zero, 20, r, 0.036f, 0.002f, 0.036f);
            m.Face(wall + Vector3.up * ry, Vector3.back);
            m.Tone(pale);
            m.Ring(Stone, new Vector3(0f, 0f, 0.045f), r + 0.02f, 0.042f, 24, 7, true);
            for (int i = 0; i < 6; i++)
            {
                float a = Mathf.PI / 3f * i + Mathf.PI / 6f;
                Vector3 e = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                m.Bar(Stone, e * (r * 0.30f) + Vector3.forward * 0.045f, e * r + Vector3.forward * 0.045f, 0.018f, 6);
            }
            m.Ring(Stone, new Vector3(0f, 0f, 0.045f), r * 0.30f, 0.020f, 14, 6, true);
            m.Face(wall, Vector3.back);
            m.Tone(pale);
            m.Arch(Stone, 0f, spring, half, rise, 0.17f, 0f, 0.150f, 10);
            m.Arch(Stone, 0f, spring, half - 0.045f, rise - 0.03f, 0.06f, 0f, 0.105f, 10);
            foreach (int side in new[] { -1, 1 })
            {
                m.Box(Stone, side * half, side * (half + 0.17f), y0 - 0.02f, spring, 0f, 0.150f, Y, 0.022f, Upright);
                m.Lathe(Stone, new Vector3(side * (half + 0.085f), 0f, 0.130f), 10, 0.070f, spring - 0.22f, 0.050f, spring - 0.16f, 0.095f, spring - 0.02f, 0.095f, spring + 0.03f);
            }
            m.Box(Stone, -half - 0.24f, half + 0.24f, y0 - 0.13f, y0, 0f, 0.190f, X, 0.026f, OnWall | InteriorMesh.Bottom);
        }

        /// <summary>The long carpet up the middle, with gold borders and a row of diamonds.</summary>
        private static void Runner(InteriorMesh m, Vector3 foot, Vector3 size, Color tint)
        {
            float w = size.x * 0.5f, d = size.z * 0.5f;
            m.Stand(foot);
            m.Tone(Mute(tint, 0.42f));
            m.Box(Cloth, -w, w, 0f, 0.012f, -d, d, Z, 0f, OnFloor);
            m.Tone(Gold * 0.92f);
            foreach (int side in new[] { -1, 1 })
            {
                m.Box(Cloth, side * (w - 0.10f) - 0.018f, side * (w - 0.10f) + 0.018f, 0f, 0.0145f, -d + 0.08f, d - 0.08f, Z, 0f, InteriorMesh.Top);
                m.Box(Cloth, side * (w - 0.155f) - 0.006f, side * (w - 0.155f) + 0.006f, 0f, 0.0145f, -d + 0.08f, d - 0.08f, Z, 0f, InteriorMesh.Top);
            }
            int n = Mathf.Max(2, Mathf.RoundToInt(d * 2f / 1.1f));
            for (int i = 0; i < n; i++)
            {
                float z = Mathf.Lerp(-d + 0.55f, d - 0.55f, i / (n - 1f)), y = 0.0145f;
                m.Tone(i % 2 == 0 ? Gold * 0.92f : new Color(0.70f, 0.60f, 0.72f));
                Diamond(m, new Vector3(0f, y, z), 0.22f, 0.36f);
                m.Tone(Mute(tint, 0.50f));
                Diamond(m, new Vector3(0f, y + 0.0012f, z), 0.14f, 0.23f);
            }
        }

        private static void Diamond(InteriorMesh m, Vector3 c, float w, float d)
        {
            m.Quad(Cloth, c + Vector3.left * w, c + Vector3.forward * d, c + Vector3.right * w, c + Vector3.back * d, Vector3.up, Z);
        }

        // ------------------------------------------------------------------ arcade

        /// <summary>A crystal cabinet: shaped cheeks with brass edges, a sloping pane of light, a shelf with a crystal in a claw and a lit crest.</summary>
        private static void Cabinet(InteriorMesh m, Vector3 foot, Color stain, int n)
        {
            Vector3 outward = foot.x < 0f ? Vector3.right : Vector3.left;
            const float w = 0.375f;
            int first = n % 3 == 0 ? Second : n % 3 == 1 ? Accent : Lamp, other = first == Accent ? Second : Accent;
            Color tone = n % 2 == 0 ? stain : new Color(stain.r * 0.84f, stain.g * 0.80f, stain.b);
            Vector2[] cheek = { new Vector2(-0.385f, 0f), new Vector2(0.285f, 0f), new Vector2(0.285f, 0.70f), new Vector2(0.390f, 0.80f), new Vector2(0.390f, 0.90f), new Vector2(0.250f, 0.985f), new Vector2(0.110f, 1.46f), new Vector2(0.235f, 1.56f), new Vector2(0.235f, 1.80f), new Vector2(0.060f, 1.895f), new Vector2(-0.385f, 1.895f) };
            m.Face(foot, outward);
            Vector3 right = m.Way(Vector3.right);
            foreach (int side in new[] { -1, 1 })
            {
                m.Frame(foot + right * (side * (w - 0.040f)), outward, Vector3.up, right * side);
                m.Tone(tone * 0.92f);
                m.Cut(Timber, cheek, 0f, 0.040f, Y);
                m.Tone(1f);
                for (int i = 1; i < 9; i++) m.Bar(Brass, InteriorMesh.V(cheek[i], 0.036f), InteriorMesh.V(cheek[i + 1], 0.036f), 0.0085f, 5);
                m.Tone(tone);
                m.Panel(Timber, -0.31f, 0.21f, 0.12f, 0.66f, 0.040f, 0.012f, 0.045f, Y);
            }
            m.Face(foot, outward);
            float x = w - 0.040f;
            m.Tone(tone * 0.80f);
            m.Box(Timber, -x, x, 0.02f, 0.72f, 0.0f, 0.262f, Y, 0f, InteriorMesh.Front);
            m.Quad(Timber, new Vector3(-x, 0.72f, 0.262f), new Vector3(x, 0.72f, 0.262f), new Vector3(x, 0.80f, 0.372f), new Vector3(-x, 0.80f, 0.372f), new Vector3(0f, -1f, 0.6f), X);
            m.Box(Timber, -x, x, 0f, 0.095f, 0.1f, 0.275f, X, 0.010f, OnWall);
            m.Tone(tone);
            m.Panel(Timber, -x + 0.05f, x - 0.05f, 0.15f, 0.64f, 0.262f, 0.018f, 0.045f, Y);
            m.Box(Brass, -0.050f, 0.050f, 0.50f, 0.575f, 0.26f, 0.291f, X, 0.007f, OnWall | InteriorMesh.Bottom);
            m.Box(Iron, -0.006f, 0.006f, 0.518f, 0.557f, 0.28f, 0.2925f, Y, 0f, InteriorMesh.Front);
            // The shelf with the crystal and two brass knobs.
            m.Tone(new Color(0.90f, 0.80f, 0.74f));
            m.Box(Worn, -x, x, 0.800f, 0.872f, 0.10f, 0.386f, X, 0.012f, OnWall);
            m.Tone(1f);
            m.Lathe(Brass, new Vector3(0f, 0.872f, 0.295f), 12, 0.062f, 0f, 0.064f, 0.012f, 0.036f, 0.026f, 0.046f, 0.052f);
            m.Gem(other, new Vector3(0f, 0.955f, 0.295f), 0.044f, 0.055f, 0.075f, 6);
            foreach (int side in new[] { -1, 1 }) { m.Lathe(Brass, new Vector3(side * 0.20f, 0.872f, 0.300f), 10, 0.030f, 0f, 0.030f, 0.008f, 0.010f, 0.014f, 0.010f, 0.034f, 0.022f, 0.044f, 0.018f, 0.062f, 0.002f, 0.070f); }
            // The sloping pane.
            Vector3 a = new Vector3(-x, 0.965f, 0.225f), b = new Vector3(-x, 1.450f, 0.085f), c = new Vector3(x, 1.450f, 0.085f), d = new Vector3(x, 0.965f, 0.225f), up = (b - a).normalized, face = new Vector3(0f, 0.28f, 0.96f);
            m.Tone(0.55f);
            m.Quad(Iron, a, b, c, d, face, X);
            Vector3 rise = up * 0.045f, side0 = Vector3.right * 0.055f, lift = face * 0.006f;
            m.Quad(first, a + rise + side0 + lift, b - rise + side0 + lift, c - rise - side0 + lift, d + rise - side0 + lift, face, X);
            m.Tone(1f);
            Vector3 f = face * 0.010f;
            m.Bar(Brass, a + rise + side0 + f, b - rise + side0 + f, 0.009f, 5);
            m.Bar(Brass, b - rise + side0 + f, c - rise - side0 + f, 0.009f, 5);
            m.Bar(Brass, c - rise - side0 + f, d + rise - side0 + f, 0.009f, 5);
            m.Bar(Brass, d + rise - side0 + f, a + rise + side0 + f, 0.009f, 5);
            // Shapes of cut light in the pane: a mountain of crystal under a star.
            Vector3 o = (a + b + c + d) * 0.25f + face * 0.010f;
            for (int i = 0; i < 5; i++)
            {
                float h = 0.10f + 0.13f * Rnd(n * 7 + i, 91), px = -0.18f + i * 0.09f;
                m.Tri(other, o + Vector3.right * (px - 0.045f) - up * 0.185f, o + Vector3.right * (px + 0.010f) + up * (h - 0.185f), o + Vector3.right * (px + 0.050f) - up * 0.185f, face, X);
            }
            m.Gem(other, o + Vector3.right * 0.12f + up * 0.12f, 0.018f, 0.030f, 0.030f, 4);
            // The crest.
            m.Tone(tone * 0.85f);
            m.Quad(Timber, new Vector3(-x, 1.455f, 0.10f), new Vector3(x, 1.455f, 0.10f), new Vector3(x, 1.56f, 0.215f), new Vector3(-x, 1.56f, 0.215f), new Vector3(0f, -1f, 0.6f), X);
            m.Box(Timber, -x, x, 1.555f, 1.80f, 0.0f, 0.215f, X, 0f, InteriorMesh.Front);
            m.Quad(Timber, new Vector3(-x, 1.80f, 0.225f), new Vector3(-x, 1.893f, 0.055f), new Vector3(x, 1.893f, 0.055f), new Vector3(x, 1.80f, 0.225f), new Vector3(0f, 1f, 0.6f), X);
            m.Box(Timber, -x, x, 1.80f, 1.893f, -0.383f, 0.06f, X, 0f, InteriorMesh.Top);
            m.ArchField(first, 0f, 1.60f, 0.25f, 0.155f, 0.219f, 6);
            m.Tone(1f);
            m.Arch(Brass, 0f, 1.60f, 0.245f, 0.150f, 0.020f, 0.21f, 0.231f, 6);
            m.Bar(Brass, new Vector3(-0.26f, 1.60f, 0.222f), new Vector3(0.26f, 1.60f, 0.222f), 0.009f, 5);
            m.Gem(other, new Vector3(0f, 1.655f, 0.226f), 0.026f, 0.036f, 0.050f, 6);
        }
    }
}
