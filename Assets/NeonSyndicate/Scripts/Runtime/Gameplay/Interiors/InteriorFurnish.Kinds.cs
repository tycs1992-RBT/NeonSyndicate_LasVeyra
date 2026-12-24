using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>InteriorFurnish, the things that make a kind of room: tea house, boutique, pawnshop, gym, chapel and arcade.</summary>
    public static partial class InteriorFurnish
    {
        // ------------------------------------------------------------------ tea house

        private static void Cushion(InteriorMesh m, Vector3 foot, Color tint, int n)
        {
            m.Stand(foot);
            Color c = n % 2 == 0 ? Mute(tint, 0.45f) : new Color(0.78f, 0.66f, 0.46f);
            m.Tone(c);
            m.Lathe(Cloth, Vector3.zero, 18, 0.235f, 0f, 0.285f, 0.030f, 0.298f, 0.070f, 0.275f, 0.115f, 0.190f, 0.142f, 0.050f, 0.140f, 0.018f, 0.128f, 0.001f, 0.126f);
            m.Tone(n % 2 == 0 ? Gold : Mute(tint, 0.5f));
            m.Ring(Cloth, new Vector3(0f, 0.070f, 0f), 0.298f, 0.009f, 20, 5, false);
            m.Lathe(Cloth, new Vector3(0f, 0.126f, 0f), 8, 0.026f, 0f, 0.022f, 0.010f, 0.002f, 0.014f);
        }

        /// <summary>A paper screen in a timber lattice, with soft light behind the paper.</summary>
        private static void Screen(InteriorMesh m, InteriorPlan plan, InteriorPiece p, Color stain)
        {
            m.Face(new Vector3(-plan.Size.x * 0.5f, 0f, p.Center.z), Vector3.right);
            float w = p.Size.z * 0.5f, y0 = p.Center.y - p.Size.y * 0.5f, y1 = p.Center.y + p.Size.y * 0.5f;
            m.Box(Paper, -w + 0.03f, w - 0.03f, y0 + 0.42f, y1 - 0.03f, 0.02f, 0.070f, X, 0f, InteriorMesh.Front);
            m.Tone(stain * 0.72f);
            m.Box(Timber, -w, -w + 0.055f, y0, y1, 0f, 0.115f, Y, 0.008f, OnWall);
            m.Box(Timber, w - 0.055f, w, y0, y1, 0f, 0.115f, Y, 0.008f, OnWall);
            m.Box(Timber, -w + 0.05f, w - 0.05f, y1 - 0.060f, y1, 0f, 0.112f, X, 0.008f, OnWall | InteriorMesh.Bottom);
            m.Box(Timber, -w + 0.05f, w - 0.05f, y0, y0 + 0.060f, 0f, 0.112f, X, 0.008f, OnWall);
            m.Box(Timber, -w + 0.05f, w - 0.05f, y0 + 0.40f, y0 + 0.450f, 0f, 0.108f, X, 0.007f, OnWall | InteriorMesh.Bottom);
            m.Box(Timber, -w + 0.05f, w - 0.05f, y0 + 0.05f, y0 + 0.41f, 0f, 0.070f, X, 0f, InteriorMesh.Front);
            for (int i = 0; i < 2; i++) m.Panel(Timber, (i == 0 ? -w + 0.09f : 0.03f), (i == 0 ? -0.03f : w - 0.09f), y0 + 0.095f, y0 + 0.365f, 0.070f, 0.016f, 0.035f, X);
            m.Box(Timber, -0.020f, 0.020f, y0 + 0.44f, y1 - 0.05f, 0.066f, 0.104f, Y, 0.005f, Upright);
            foreach (float x in new[] { -w * 0.66f, -w * 0.33f, w * 0.33f, w * 0.66f }) m.Box(Timber, x - 0.008f, x + 0.008f, y0 + 0.44f, y1 - 0.05f, 0.066f, 0.090f, Y, 0f, Upright);
            for (int i = 1; i < 6; i++) { float y = Mathf.Lerp(y0 + 0.44f, y1 - 0.05f, i / 6f); m.Box(Timber, -w + 0.05f, w - 0.05f, y - 0.008f, y + 0.008f, 0.066f, 0.088f, X, 0f, InteriorMesh.Top | InteriorMesh.Bottom | InteriorMesh.Front); }
        }

        /// <summary>A small bent tree with clouds of leaves in a glazed pot.</summary>
        private static void Plant(InteriorMesh m, Vector3 foot)
        {
            m.Stand(foot);
            m.Tone(new Color(0.42f, 0.56f, 0.60f));
            m.Lathe(Stone, Vector3.zero, 16, 0.16f, 0f, 0.17f, 0.03f, 0.23f, 0.12f, 0.255f, 0.26f, 0.235f, 0.34f, 0.265f, 0.36f, 0.265f, 0.39f, 0.235f, 0.39f, 0.225f, 0.35f);
            m.Tone(new Color(0.32f, 0.24f, 0.18f));
            m.Lathe(Cloth, Vector3.zero, 14, 0.232f, 0.355f, 0.10f, 0.375f, 0.002f, 0.380f);
            m.Tone(new Color(0.62f, 0.52f, 0.44f));
            m.Tube(Timber, new[] { new Vector3(0.02f, 0.36f, 0f), new Vector3(0.06f, 0.52f, 0.02f), new Vector3(-0.02f, 0.68f, 0.03f), new Vector3(-0.06f, 0.82f, 0f), new Vector3(0f, 0.98f, -0.02f) }, 0.028f, 7);
            m.Tube(Timber, new[] { new Vector3(0.05f, 0.56f, 0.02f), new Vector3(0.14f, 0.66f, 0.05f), new Vector3(0.19f, 0.72f, 0.06f) }, 0.015f, 6);
            m.Tube(Timber, new[] { new Vector3(-0.03f, 0.70f, 0.03f), new Vector3(-0.13f, 0.78f, -0.03f), new Vector3(-0.19f, 0.82f, -0.05f) }, 0.014f, 6);
            Vector4[] clouds = { new Vector4(0f, 1.06f, -0.02f, 0.17f), new Vector4(0.18f, 0.77f, 0.06f, 0.125f), new Vector4(-0.18f, 0.87f, -0.05f, 0.13f), new Vector4(0.08f, 0.93f, 0.10f, 0.115f), new Vector4(-0.05f, 0.98f, -0.13f, 0.11f) };
            for (int i = 0; i < clouds.Length; i++)
            {
                float r = clouds[i].w;
                m.Tone(new Color(0.36f + 0.10f * Rnd(i, 61), 0.56f + 0.10f * Rnd(i, 62), 0.28f));
                m.Lathe(Cloth, new Vector3(clouds[i].x, clouds[i].y, clouds[i].z), 9, r * 0.45f, -r * 0.36f, r * 0.92f, -r * 0.16f, r, r * 0.06f, r * 0.80f, r * 0.34f, r * 0.42f, r * 0.55f, 0.001f, r * 0.62f);
            }
        }

        // ------------------------------------------------------------------ boutique

        private static void RackLeg(InteriorMesh m, Vector3 foot)
        {
            m.Stand(foot);
            m.Tone(1f);
            m.Lathe(Brass, Vector3.zero, 10, 0.030f, 0.028f, 0.018f, 0.070f, 0.018f, 1.46f, 0.030f, 1.475f, 0.030f, 1.525f, 0.014f, 1.545f, 0.026f, 1.575f, 0.020f, 1.605f, 0.002f, 1.62f);
            m.Box(Iron, -0.022f, 0.022f, 0f, 0.030f, -0.24f, 0.24f, Z, 0.008f, OnFloor);
        }

        /// <summary>A robe on a hanger: shoulders, sleeves and a hem of its own length.</summary>
        private static void Garment(InteriorMesh m, Vector3 foot, Color tint, int n)
        {
            m.Face(foot, Vector3.right);
            float hem = 0.58f + 0.34f * Rnd(n, 71), flare = 0.17f + 0.06f * Rnd(n, 72);
            float grey = tint.r * 0.35f + tint.g * 0.5f + tint.b * 0.15f;
            // The plan's strong colours, dyed the way old cloth is: deeper and a little warm.
            Color c = Color.Lerp(tint, new Color(grey * 1.10f, grey * 0.95f, grey * 0.84f), 0.42f) * 0.92f;
            m.Tone(c);
            m.Cut(Cloth, new[] { new Vector2(-0.045f, 1.455f), new Vector2(0.045f, 1.455f), new Vector2(0.185f, 1.405f), new Vector2(0.245f, 1.10f), new Vector2(0.180f, 1.075f), new Vector2(0.150f, 1.02f), new Vector2(flare, hem), new Vector2(-flare, hem), new Vector2(-0.150f, 1.02f), new Vector2(-0.180f, 1.075f), new Vector2(-0.245f, 1.10f), new Vector2(-0.185f, 1.405f) }, -0.026f, 0.026f, Y);
            m.Tone(Color.Lerp(c, Rnd(n, 73) < 0.5f ? Gold : Cream, 0.75f));
            m.Box(Cloth, -flare * 0.99f, flare * 0.99f, hem + 0.002f, hem + 0.030f, -0.030f, 0.030f, X, 0f, All4);
            m.Box(Cloth, -0.150f, 0.150f, 1.06f, 1.095f, -0.030f, 0.030f, X, 0f, All4);
            m.Tone(1f);
            m.Bar(Iron, new Vector3(0f, 1.45f, 0f), new Vector3(0f, 1.50f, 0f), 0.005f, 4);
        }

        private const int All4 = InteriorMesh.PosX | InteriorMesh.NegX | InteriorMesh.Front | InteriorMesh.Back | InteriorMesh.Top;

        /// <summary>A tailor's dummy on a brass foot in a long gown, with a turned wooden knob for a head.</summary>
        private static void Dummy(InteriorMesh m, Vector3 foot, Color tint, Color stain, int n)
        {
            m.Stand(foot + Vector3.up * 0.24f);
            m.Tone(1f);
            m.Lathe(Brass, Vector3.zero, 14, 0.165f, 0f, 0.165f, 0.018f, 0.050f, 0.045f, 0.018f, 0.075f, 0.018f, 0.30f);
            Color cloth = new Color(Mathf.Min(0.92f, tint.r * 1.35f), Mathf.Min(0.92f, tint.g * 1.35f), Mathf.Min(0.92f, tint.b * 1.35f));
            m.Tone(cloth * 0.90f);
            // The skirt falls in folds: two turned shapes with a different number of sides over one another.
            m.Oval(Cloth, Vector3.zero, 9, 1f, 0.80f, new[] { 0.262f, 0.115f, 0.225f, 0.42f, 0.172f, 0.72f, 0.128f, 0.87f });
            m.Tone(cloth);
            m.Oval(Cloth, Vector3.zero, 20, 1f, 0.78f, new[] { 0.250f, 0.100f, 0.215f, 0.42f, 0.170f, 0.70f, 0.134f, 0.86f, 0.132f, 0.90f });
            m.Oval(Cloth, Vector3.zero, 18, 1.08f, 0.72f, new[] { 0.126f, 0.88f, 0.148f, 0.99f, 0.168f, 1.09f, 0.165f, 1.17f, 0.140f, 1.245f, 0.085f, 1.285f, 0.052f, 1.305f });
            m.Tone(Gold);
            m.Oval(Cloth, Vector3.zero, 18, 1.02f, 0.78f, new[] { 0.139f, 0.855f, 0.143f, 0.885f, 0.136f, 0.915f });
            m.Oval(Cloth, Vector3.zero, 18, 1f, 0.79f, new[] { 0.263f, 0.108f, 0.258f, 0.150f });
            m.Oval(Cloth, Vector3.zero, 14, 1.05f, 0.80f, new[] { 0.088f, 1.280f, 0.066f, 1.318f, 0.056f, 1.322f });
            m.Gem(Accent, new Vector3(0f, 1.225f, 0.112f), 0.020f, 0.030f, 0.024f, 6);
            m.Tone(stain);
            m.Lathe(Timber, Vector3.zero, 12, 0.044f, 1.300f, 0.042f, 1.345f, 0.056f, 1.352f, 0.056f, 1.366f, 0.030f, 1.385f, 0.052f, 1.430f, 0.062f, 1.485f, 0.050f, 1.545f, 0.022f, 1.585f, 0.002f, 1.600f);
            // Every second dummy carries a long scarf in a second colour.
            if (n % 2 != 0) return;
            m.Tone(Cream);
            float[] body = { 1.262f, 0.098f, 1.225f, 0.110f, 1.17f, 0.122f, 1.09f, 0.124f, 0.99f, 0.113f, 0.90f, 0.112f, 0.84f, 0.116f, 0.72f, 0.140f, 0.62f, 0.152f };
            foreach (int side in new[] { -1, 1 })
            {
                // It lies on the chest and falls down the front of the skirt, one end longer than the other.
                Vector3[] fall = new Vector3[side > 0 ? 9 : 8];
                for (int i = 0; i < fall.Length; i++) fall[i] = new Vector3(side * (0.050f + 0.012f * Mathf.Clamp01(i / 4f)), body[i * 2], body[i * 2 + 1] - 0.004f);
                m.Rib(Cloth, fall, Vector3.right, 0.052f, 0.016f);
            }
        }

        private static void Plinth(InteriorMesh m, Vector3 foot, Vector3 size)
        {
            float w = size.x * 0.5f, h = size.y;
            m.Stand(foot);
            m.Tone(new Color(0.96f, 0.94f, 0.92f));
            m.Box(Stone, -w, w, 0f, 0.055f, -w, w, X, 0.010f, OnFloor);
            m.Box(Stone, -w + 0.035f, w - 0.035f, 0.05f, h - 0.055f, -w + 0.035f, w - 0.035f, X, 0f, InteriorMesh.PosX | InteriorMesh.NegX | InteriorMesh.Front | InteriorMesh.Back);
            m.Box(Stone, -w, w, h - 0.060f, h, -w, w, X, 0.016f, InteriorMesh.All);
        }

        /// <summary>A tall looking glass in a gilded frame with a pointed head and a crystal at its tip.</summary>
        private static void GiltMirror(InteriorMesh m, InteriorPlan plan, InteriorPiece p)
        {
            m.Face(new Vector3(p.Center.x < 0f ? -plan.Size.x * 0.5f : plan.Size.x * 0.5f, 0f, p.Center.z), p.Center.x < 0f ? Vector3.right : Vector3.left);
            float w = p.Size.z * 0.5f - 0.09f, lo = p.Center.y - p.Size.y * 0.5f + 0.08f, mid = p.Center.y + 0.32f, rise = w * 1.15f;
            m.Tone(1f);
            m.Box(Mirror, -w, w, lo, mid, 0f, 0.078f, X, 0f, InteriorMesh.Front);
            m.ArchField(Mirror, 0f, mid, w, rise, 0.078f, 8);
            m.Arch(Brass, 0f, mid, w - 0.012f, rise, 0.085f, 0f, 0.115f, 8);
            m.Arch(Brass, 0f, mid, w - 0.030f, rise - 0.02f, 0.022f, 0.07f, 0.095f, 8);
            foreach (int side in new[] { -1, 1 })
            {
                m.Box(Brass, side * (w - 0.012f), side * (w + 0.073f), lo - 0.02f, mid, 0f, 0.115f, Y, 0.016f, Upright);
                m.Lathe(Brass, new Vector3(side * (w + 0.030f), mid, 0.100f), 8, 0.030f, -0.05f, 0.044f, -0.02f, 0.044f, 0.02f, 0.020f, 0.05f, 0.028f, 0.09f, 0.002f, 0.15f);
            }
            m.Box(Brass, -w - 0.10f, w + 0.10f, lo - 0.085f, lo + 0.015f, 0f, 0.135f, X, 0.018f, OnWall | InteriorMesh.Bottom);
            m.Gem(Accent, new Vector3(0f, mid + rise + 0.10f, 0.095f), 0.040f, 0.06f, 0.09f, 5);
        }

        // ------------------------------------------------------------------ pawnshop

        /// <summary>A show case: panelled base, a red cloth bed and brass bars where the glass is held.</summary>
        private static void Case(InteriorMesh m, Vector3 foot, Vector3 size, Color stain)
        {
            m.Face(foot, foot.x < 0f ? Vector3.right : Vector3.left);
            float l = size.z * 0.5f, d = size.x * 0.5f;
            m.Tone(stain * 0.78f);
            m.Box(Timber, -l + 0.05f, l - 0.05f, 0f, 0.10f, -d + 0.05f, d - 0.05f, X, 0f, OnFloor);
            m.Tone(stain * 0.86f);
            m.Box(Timber, -l + 0.02f, l - 0.02f, 0.09f, 0.80f, -d + 0.03f, d - 0.03f, X, 0.010f, InteriorMesh.All);
            m.Tone(stain);
            m.Box(Timber, -l, l, 0.80f, 0.875f, -d, d, X, 0.014f, InteriorMesh.All);
            for (int side = 0; side < 2; side++)
            {
                m.Face(foot, (foot.x < 0f ? Vector3.right : Vector3.left) * (side == 0 ? 1f : -1f));
                for (int i = 0; i < 4; i++) { float a = -l + 0.06f + i * (l * 2f - 0.12f) / 4f; m.Tone(stain * (0.92f + 0.08f * Rnd(i, 47))); m.Panel(Timber, a + 0.03f, a + (l * 2f - 0.12f) / 4f - 0.03f, 0.17f, 0.74f, d - 0.03f, 0.020f, 0.05f, X); }
            }
            foreach (Vector3 end in new[] { Vector3.forward, Vector3.back }) { m.Face(foot, end); m.Tone(stain); m.Panel(Timber, -d + 0.10f, d - 0.10f, 0.17f, 0.74f, l - 0.02f, 0.018f, 0.05f, X); }
            m.Stand(foot);
            m.Tone(new Color(0.52f, 0.12f, 0.13f));
            m.Box(Cloth, -d + 0.04f, d - 0.04f, 0.86f, 0.884f, -l + 0.04f, l - 0.04f, Z, 0.006f, OnFloor);
            m.Tone(1f);
            const float r = 0.011f, y0 = 0.875f, y1 = 1.19f;
            for (int i = 0; i < 4; i++)
                foreach (int side in new[] { -1, 1 })
                {
                    float z = Mathf.Lerp(-l + 0.02f, l - 0.02f, i / 3f), x = side * (d - 0.02f);
                    m.Box(Brass, x - r, x + r, y0, y1, z - r, z + r, Y, 0.002f, InteriorMesh.PosX | InteriorMesh.NegX | InteriorMesh.Front | InteriorMesh.Back);
                }
            foreach (float y in new[] { y0 + 0.012f, y1 })
            {
                foreach (int side in new[] { -1, 1 })
                {
                    m.Box(Brass, side * (d - 0.02f) - r, side * (d - 0.02f) + r, y - r, y + r, -l + 0.01f, l - 0.01f, Z, 0.003f);
                    m.Box(Brass, -d + 0.01f, d - 0.01f, y - r, y + r, side * (l - 0.02f) - r, side * (l - 0.02f) + r, X, 0.003f);
                }
            }
            for (int i = 1; i < 3; i++) { float z = Mathf.Lerp(-l + 0.02f, l - 0.02f, i / 3f); m.Box(Brass, -d + 0.02f, d - 0.02f, y1 - r, y1 + r, z - r, z + r, X, 0.003f); }
        }

        /// <summary>Something of value on the cloth of a show case.</summary>
        private static void Trinket(InteriorMesh m, Vector3 at, int n)
        {
            m.Stand(at + Vector3.up * 0.884f);
            m.Tone(1f);
            switch (n % 5)
            {
                case 0:
                    m.Lathe(Brass, Vector3.zero, 12, 0.036f, 0f, 0.040f, 0.008f, 0.012f, 0.022f, 0.010f, 0.060f, 0.034f, 0.078f, 0.046f, 0.130f, 0.042f, 0.130f, 0.028f, 0.084f, 0.002f, 0.078f);
                    break;
                case 1:
                    m.Box(Iron, -0.012f, 0.012f, 0.010f, 0.018f, -0.02f, 0.17f, Z, 0.003f);
                    m.Box(Brass, -0.045f, 0.045f, 0.006f, 0.022f, -0.030f, -0.016f, X, 0.004f);
                    m.Tone(new Color(0.5f, 0.2f, 0.16f));
                    m.Box(Leather, -0.010f, 0.010f, 0.006f, 0.024f, -0.115f, -0.03f, Z, 0.004f);
                    m.Tone(1f);
                    m.Gem(Accent, new Vector3(0f, 0.015f, -0.128f), 0.014f, 0.016f, 0.016f, 6);
                    break;
                case 2:
                    m.Lathe(Brass, Vector3.zero, 10, 0.038f, 0f, 0.040f, 0.010f, 0.020f, 0.026f, 0.024f, 0.040f);
                    m.Gem(Second, new Vector3(0f, 0.085f, 0f), 0.030f, 0.046f, 0.070f, 6);
                    break;
                case 3:
                    m.Tone(new Color(0.24f, 0.22f, 0.36f));
                    m.Box(Cloth, -0.055f, 0.055f, 0f, 0.030f, -0.05f, 0.05f, X, 0.012f, OnFloor);
                    m.Tone(1f);
                    m.Ring(Brass, new Vector3(0f, 0.052f, 0f), 0.024f, 0.004f, 14, 5, true);
                    m.Gem(Accent, new Vector3(0f, 0.082f, 0f), 0.011f, 0.010f, 0.010f, 6);
                    break;
                default:
                    for (int i = 0; i < 4; i++) m.Lathe(Brass, new Vector3(-0.045f + 0.032f * i, 0f, 0.03f * (i % 2)), 10, 0.017f, 0f, 0.017f, 0.012f + 0.010f * ((i * 3 + n) % 4), 0.002f, 0.0125f + 0.010f * ((i * 3 + n) % 4));
                    break;
            }
        }

        /// <summary>The cage over the pawnbroker's counter: thin upright bars, two cross rails, small points on top and a hatch to trade through.</summary>
        private static void Cage(InteriorMesh m, Vector3 foot, float length)
        {
            m.Stand(foot);
            m.Tone(1f);
            float half = length * 0.5f, y0 = 1.09f, y1 = 2.70f, hatch = 0.46f, over = 1.62f;
            m.Box(Iron, -half, half, y1 - 0.045f, y1 + 0.010f, -0.026f, 0.026f, X, 0.007f);
            m.Box(Iron, -half, -hatch, y0, y0 + 0.030f, -0.022f, 0.022f, X, 0.005f);
            m.Box(Iron, hatch, half, y0, y0 + 0.030f, -0.022f, 0.022f, X, 0.005f);
            foreach (float y in new[] { over, 2.22f }) m.Box(Iron, -half, half, y - 0.012f, y + 0.012f, -0.013f, 0.013f, X, 0.003f);
            int n = Mathf.RoundToInt(length / 0.105f);
            for (int i = 0; i <= n; i++)
            {
                float x = Mathf.Lerp(-half + 0.02f, half - 0.02f, i / (float)n), from = Mathf.Abs(x) < hatch ? over : y0;
                bool post = i % 12 == 0 || i == n;
                float r = post ? 0.020f : 0.0065f;
                m.Box(Iron, x - r, x + r, from, y1, -r, r, Y, 0f, InteriorMesh.PosX | InteriorMesh.NegX | InteriorMesh.Front | InteriorMesh.Back);
                if (i % 2 == 0) m.Gem(post ? Brass : Iron, new Vector3(x, y1 + (post ? 0.05f : 0.035f), 0f), post ? 0.026f : 0.012f, post ? 0.045f : 0.03f, post ? 0.10f : 0.075f, 4);
            }
            foreach (int side in new[] { -1, 1 }) m.Box(Brass, side * hatch - 0.016f, side * hatch + 0.016f, y0, over, -0.020f, 0.020f, Y, 0.004f);
            m.Arch(Iron, 0f, over - 0.36f, hatch - 0.03f, 0.30f, 0.018f, -0.010f, 0.010f, 6);
        }

        // ------------------------------------------------------------------ gym

        private static void Ring(InteriorMesh m, Vector3 foot, Vector3 size, Color tint, Color stain)
        {
            float w = size.x * 0.5f, h = size.y;
            Color strong = Color.Lerp(tint, new Color(0.16f, 0.34f, 0.62f), 0.55f);
            m.Stand(foot);
            m.Tone(new Color(0.86f, 0.80f, 0.68f));
            m.Box(Cloth, -w, w, h - 0.045f, h, -w, w, X, 0.016f, InteriorMesh.All);
            m.Tone(strong);
            m.Lathe(Cloth, new Vector3(0f, h + 0.002f, 0f), 40, 1.02f, 0f, 0.92f, 0f);
            for (int i = 0; i < 8; i++)
            {
                // An eight pointed star: long and short points in turn.
                float a = Mathf.PI * 0.25f * i, reach = i % 2 == 0 ? 0.80f : 0.46f;
                Vector3 tip = new Vector3(Mathf.Cos(a) * reach, h + 0.003f, Mathf.Sin(a) * reach), l = new Vector3(Mathf.Cos(a - 0.39f) * 0.26f, h + 0.003f, Mathf.Sin(a - 0.39f) * 0.26f), r = new Vector3(Mathf.Cos(a + 0.39f) * 0.26f, h + 0.003f, Mathf.Sin(a + 0.39f) * 0.26f), mid = new Vector3(0f, h + 0.003f, 0f);
                m.Tone(i % 2 == 0 ? strong : new Color(0.62f, 0.20f, 0.16f));
                m.Tri(Cloth, mid, l, tip, Vector3.up, X);
                m.Tri(Cloth, mid, tip, r, Vector3.up, X);
            }
            for (int i = 0; i < 4; i++)
            {
                float x = (i & 1) == 0 ? -1f : 1f, z = (i & 2) == 0 ? -1f : 1f, y = h + 0.002f;
                m.Tone(i == 0 || i == 3 ? strong : new Color(0.62f, 0.20f, 0.16f));
                m.Tri(Cloth, new Vector3(x * (w - 0.03f), y, z * (w - 0.03f)), new Vector3(x * (w - 0.75f), y, z * (w - 0.03f)), new Vector3(x * (w - 0.03f), y, z * (w - 0.75f)), Vector3.up, X);
            }
            foreach (Vector3 side in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
            {
                m.Face(foot, side);
                m.Tone(stain * 0.35f);
                m.Box(Timber, -w + 0.05f, w - 0.05f, 0f, h - 0.05f, 0f, w - 0.088f, X, 0f, InteriorMesh.Front);
                int n = Mathf.RoundToInt(w * 2f / 0.24f);
                float step = (w * 2f - 0.08f) / n;
                for (int i = 0; i < n; i++) { m.Tone(stain * (0.80f + 0.20f * Rnd(i + (int)(side.x * 40f + side.z * 90f), 51))); m.Box(Timber, -w + 0.04f + i * step + 0.003f, -w + 0.04f + (i + 1) * step - 0.003f, 0f, h - 0.10f, w - 0.09f, w - 0.045f, Y, 0.007f, Upright); }
                m.Tone(stain * 0.95f);
                m.Box(Timber, -w + 0.005f, w - 0.005f, h - 0.130f, h - 0.044f, w - 0.10f, w - 0.006f, X, 0.012f, OnWall | InteriorMesh.Bottom);
                m.Box(Timber, -w + 0.015f, w - 0.015f, 0f, 0.085f, w - 0.10f, w - 0.018f, X, 0.012f, OnWall);
                m.Tone(1f);
                for (int i = 0; i <= 8; i++) { float x = Mathf.Lerp(-w + 0.10f, w - 0.10f, i / 8f); m.Panel(Brass, x - 0.018f, x + 0.018f, h - 0.105f, h - 0.069f, w - 0.006f, 0.012f, 0.014f, X); }
            }
        }

        /// <summary>A corner post of the ring: iron, a thick laced pad and a small crystal on top.</summary>
        private static void RingPost(InteriorMesh m, Vector3 foot, int n)
        {
            m.Stand(foot);
            m.Tone(1f);
            m.Lathe(Iron, Vector3.zero, 12, 0.105f, 0.60f, 0.105f, 0.625f, 0.046f, 0.650f, 0.046f, 2.02f, 0.062f, 2.03f, 0.062f, 2.07f, 0.034f, 2.09f);
            m.Gem(Accent, new Vector3(0f, 2.135f, 0f), 0.040f, 0.05f, 0.095f, 6);
            m.Tone(n % 2 == 0 ? new Color(0.30f, 0.44f, 0.66f) : new Color(0.62f, 0.22f, 0.18f));
            m.Lathe(Leather, Vector3.zero, 14, 0.060f, 0.92f, 0.092f, 0.94f, 0.100f, 0.98f, 0.100f, 1.78f, 0.092f, 1.82f, 0.060f, 1.84f);
            m.Tone(Cream);
            foreach (float y in new[] { 1.04f, 1.38f, 1.72f }) m.Lathe(Leather, Vector3.zero, 14, 0.101f, y - 0.018f, 0.105f, y - 0.010f, 0.105f, y + 0.010f, 0.101f, y + 0.018f);
        }

        private static void Rope(InteriorMesh m, InteriorPiece p, int n)
        {
            bool alongX = p.Size.x > p.Size.z;
            float half = (alongX ? p.Size.x : p.Size.z) * 0.5f;
            m.Face(p.Center, alongX ? Vector3.back : Vector3.right);
            int level = Mathf.RoundToInt((p.Center.y - 1f) / 0.35f);
            m.Tone(level == 1 ? Cream : level == 0 ? new Color(0.30f, 0.44f, 0.66f) : new Color(0.62f, 0.22f, 0.18f));
            Vector3[] line = new Vector3[7];
            for (int i = 0; i < 7; i++) { float t = i / 6f * 2f - 1f; line[i] = new Vector3(t * half, -0.030f * (1f - t * t), 0f); }
            m.Tube(Leather, line, 0.019f, 7);
            m.Tone(1f);
            foreach (int side in new[] { -1, 1 }) m.Bar(Brass, new Vector3(side * half, 0f, 0f), new Vector3(side * (half - 0.16f), -0.004f, 0f), 0.024f, 8);
        }

        /// <summary>A leather bag with stitched bands, hanging on four straps and a chain from the ceiling.</summary>
        private static void Bag(InteriorMesh m, Vector3 foot, float ceiling)
        {
            m.Stand(foot);
            m.Tone(new Color(0.60f, 0.25f, 0.18f));
            m.Lathe(Leather, Vector3.zero, 18, 0.004f, 0.850f, 0.130f, 0.855f, 0.200f, 0.885f, 0.222f, 0.940f, 0.226f, 1.40f, 0.222f, 1.960f, 0.200f, 2.015f, 0.130f, 2.045f, 0.004f, 2.050f);
            m.Tone(new Color(0.30f, 0.22f, 0.18f));
            foreach (float y in new[] { 1.02f, 1.45f, 1.88f }) m.Lathe(Leather, Vector3.zero, 18, 0.224f, y - 0.032f, 0.232f, y - 0.024f, 0.232f, y + 0.024f, 0.224f, y + 0.032f);
            for (int i = 0; i < 4; i++) { float a = Mathf.PI * 0.5f * i; m.Bar(Leather, new Vector3(Mathf.Cos(a) * 0.19f, 2.02f, Mathf.Sin(a) * 0.19f), new Vector3(0f, 2.40f, 0f), 0.012f, 5); }
            m.Tone(1f);
            m.Ring(Iron, new Vector3(0f, 2.43f, 0f), 0.040f, 0.009f, 10, 5, true);
            int links = Mathf.CeilToInt((ceiling - 2.46f) / 0.085f);
            for (int i = 0; i < links; i++)
            {
                float y = 2.46f + i * 0.085f;
                if (i % 2 == 0) m.Box(Iron, -0.018f, 0.018f, y - 0.012f, y + 0.095f, -0.005f, 0.005f, Y, 0f, InteriorMesh.PosX | InteriorMesh.NegX | InteriorMesh.Front | InteriorMesh.Back);
                else m.Box(Iron, -0.005f, 0.005f, y - 0.012f, y + 0.095f, -0.018f, 0.018f, Y, 0f, InteriorMesh.PosX | InteriorMesh.NegX | InteriorMesh.Front | InteriorMesh.Back);
            }
        }

        private static void Bench(InteriorMesh m, Vector3 foot, Vector3 size, Color stain)
        {
            float w = size.x * 0.5f, d = size.z * 0.5f;
            m.Stand(foot);
            m.Tone(new Color(0.42f, 0.26f, 0.20f));
            m.Box(Leather, -w, w, 0.425f, 0.510f, -d, d, X, 0.030f, InteriorMesh.All);
            m.Tone(stain * 0.90f);
            m.Box(Timber, -w + 0.03f, w - 0.03f, 0.375f, 0.428f, -d + 0.03f, d - 0.03f, X, 0.008f, InteriorMesh.All);
            m.Tone(1f);
            foreach (int side in new[] { -1, 1 })
            {
                float x = side * (w - 0.22f);
                foreach (int s in new[] { -1, 1 }) m.Rib(Timber, new[] { new Vector3(x, 0f, s * (d - 0.02f)), new Vector3(x, 0.19f, s * (d - 0.10f)), new Vector3(x, 0.38f, s * (d - 0.08f)) }, Vector3.right, 0.060f, 0.055f);
                m.Bar(Iron, new Vector3(x, 0.17f, -d + 0.10f), new Vector3(x, 0.17f, d - 0.10f), 0.012f, 6);
                // The uprights that hold the bar.
                float u = side * 0.52f;
                m.Box(Iron, u - 0.020f, u + 0.020f, 0.40f, 1.045f, -0.022f, 0.022f, Y, 0.004f, InteriorMesh.PosX | InteriorMesh.NegX | InteriorMesh.Front | InteriorMesh.Back);
                m.Box(Iron, u - 0.024f, u + 0.024f, 1.010f, 1.030f, -0.060f, 0.060f, Z, 0.004f);
                m.Box(Iron, u - 0.024f, u + 0.024f, 1.015f, 1.085f, 0.044f, 0.060f, Y, 0.004f);
                m.Box(Iron, u - 0.024f, u + 0.024f, 1.015f, 1.085f, -0.060f, -0.044f, Y, 0.004f);
            }
        }

        private static void Barbell(InteriorMesh m, Vector3 center)
        {
            m.Frame(center, Vector3.up, Vector3.right, Vector3.forward);
            m.Tone(1f);
            m.Lathe(Iron, Vector3.zero, 8, 0.004f, -0.86f, 0.015f, -0.855f, 0.015f, 0.855f, 0.004f, 0.86f);
            foreach (int side in new[] { -1, 1 })
            {
                m.Lathe(Iron, new Vector3(0f, side * 0.690f, 0f), 18, 0.015f, -0.026f, 0.165f, -0.026f, 0.178f, -0.016f, 0.178f, 0.016f, 0.165f, 0.026f, 0.015f, 0.026f);
                m.Lathe(Iron, new Vector3(0f, side * 0.742f, 0f), 16, 0.015f, -0.018f, 0.110f, -0.018f, 0.120f, -0.010f, 0.120f, 0.010f, 0.110f, 0.018f, 0.015f, 0.018f);
                m.Lathe(Brass, new Vector3(0f, side * 0.785f, 0f), 10, 0.015f, -0.018f, 0.030f, -0.016f, 0.030f, 0.016f, 0.015f, 0.018f);
                m.Lathe(Brass, new Vector3(0f, side * 0.690f, 0f), 12, 0.058f, -0.028f, 0.052f, -0.030f, 0.046f, -0.028f);
            }
        }

        /// <summary>The long mirror of the gym in tall panes between dark timber.</summary>
        private static void MirrorWall(InteriorMesh m, InteriorPlan plan, InteriorPiece p, Color stain)
        {
            m.Face(new Vector3(plan.Size.x * 0.5f, 0f, p.Center.z), Vector3.left);
            float w = p.Size.z * 0.5f, y0 = p.Center.y - p.Size.y * 0.5f, y1 = p.Center.y + p.Size.y * 0.5f;
            m.Tone(1f);
            m.Box(Mirror, -w + 0.04f, w - 0.04f, y0 + 0.04f, y1 - 0.04f, 0f, 0.072f, X, 0f, InteriorMesh.Front);
            m.Tone(stain * 0.95f);
            int n = Mathf.Max(2, Mathf.RoundToInt(w * 2f / 1.35f));
            for (int i = 0; i <= n; i++) { float x = Mathf.Lerp(-w + 0.045f, w - 0.045f, i / (float)n), r = i == 0 || i == n ? 0.055f : 0.032f; m.Box(Timber, x - r, x + r, y0, y1, 0f, i == 0 || i == n ? 0.115f : 0.098f, Y, 0.010f, OnWall); }
            m.Box(Timber, -w, w, y1 - 0.055f, y1 + 0.055f, 0f, 0.125f, X, 0.014f, OnWall | InteriorMesh.Bottom);
            m.Box(Timber, -w, w, y0 - 0.055f, y0 + 0.055f, 0f, 0.125f, X, 0.014f, OnWall | InteriorMesh.Bottom);
        }
    }
}
