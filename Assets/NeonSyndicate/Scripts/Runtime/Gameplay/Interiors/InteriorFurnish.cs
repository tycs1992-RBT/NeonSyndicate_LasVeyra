using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The furniture of the rooms, drawn in place of the plan's plain boxes: panelled counters with a foot rail, turned
    /// stools and tables, tailor's dummies, iron cages, a boxing ring, carved pews, crystal cabinets. Every thing stays
    /// inside the solid box it belongs to. One mesh for the whole room, no engine calls.
    /// </summary>
    public static partial class InteriorFurnish
    {
        private const int Timber = InteriorPalette.Timber, Worn = InteriorPalette.Worn, Wall = InteriorPalette.Wall, Stone = InteriorPalette.Stone, Iron = InteriorPalette.Iron, Brass = InteriorPalette.Brass, Cloth = InteriorPalette.Cloth,
            Leather = InteriorPalette.Leather, Lamp = InteriorPalette.Lamp, Accent = InteriorPalette.Accent, Paper = InteriorPalette.Paper, Second = InteriorPalette.Second, Mirror = InteriorPalette.Mirror;
        private const int X = InteriorMesh.GrainX, Y = InteriorMesh.GrainY, Z = InteriorMesh.GrainZ, OnWall = InteriorMesh.OnWall, OnFloor = InteriorMesh.OnFloor;
        private const int Upright = InteriorMesh.PosX | InteriorMesh.NegX | InteriorMesh.Front;

        private static readonly HashSet<string> Names = new HashSet<string>(StringComparer.Ordinal)
        {
            "Counter", "Counter top", "Counter light", "Stool leg", "Stool seat", "Table top", "Table leg", "Steam pot", "Lantern", "Cushion", "Paper screen", "Plant",
            "Rack bar", "Rack leg", "Garment", "Mannequin", "Mannequin head", "Plinth", "Mirror", "Display case", "Case glass", "Trinket", "Cage",
            "Ring floor", "Ring post", "Rope", "Bag chain", "Punching bag", "Bench", "Barbell", "Mirror wall", "Reading lamp",
            "Pew seat", "Pew back", "Altar step", "Altar", "Window", "Candle", "Runner", "Cabinet", "Cabinet screen", "Cabinet marquee", "Floor strip"
        };

        private static readonly Color Gold = new Color(0.80f, 0.62f, 0.30f), Cream = new Color(0.90f, 0.84f, 0.72f);

        /// <summary>True for a piece of furniture that is drawn here (the shelves keep their box and only get a frame).</summary>
        public static bool Redraws(InteriorPiece piece) { return Names.Contains(piece.Name); }

        private static float Rnd(int seed, int k) { return InteriorShell.Rnd(seed, k); }

        private static Color Mute(Color c, float dark) { return Color.Lerp(c, new Color(0.20f, 0.16f, 0.14f), dark); }

        /// <summary>All furniture and wall life of a room as one mesh.</summary>
        public static InteriorMesh Build(InteriorPlan plan, InteriorKind kind, int seed)
        {
            InteriorMesh m = new InteriorMesh(InteriorPalette.Count);
            Color stain = InteriorPalette.Stain(kind);
            int n = 0;
            foreach (InteriorPiece p in plan.Pieces)
            {
                n++;
                Vector3 foot = new Vector3(p.Center.x, 0f, p.Center.z);
                m.Tone(1f);
                switch (p.Name)
                {
                    case "Counter": Counter(m, p, plan, kind, stain); break;
                    case "Stool seat": Stool(m, foot, p.Tint, stain); break;
                    case "Table top": Table(m, p, kind, stain, n); break;
                    case "Steam pot": SteamPot(m, foot); break;
                    case "Cushion": Cushion(m, foot, p.Tint, n); break;
                    case "Paper screen": Screen(m, plan, p, stain); break;
                    case "Plant": Plant(m, foot); break;
                    case "Rack bar": m.Stand(foot); m.Bar(Brass, new Vector3(-1.12f, 1.5f, 0f), new Vector3(1.12f, 1.5f, 0f), 0.017f, 8); break;
                    case "Rack leg": RackLeg(m, foot); break;
                    case "Garment": Garment(m, foot, p.Tint, n); break;
                    case "Mannequin": Dummy(m, foot, p.Tint, stain, n); break;
                    case "Plinth": Plinth(m, foot, p.Size); break;
                    case "Mirror": GiltMirror(m, plan, p); break;
                    case "Mirror wall": MirrorWall(m, plan, p, stain); break;
                    case "Display case": Case(m, foot, p.Size, stain); break;
                    case "Trinket": Trinket(m, foot, n); break;
                    case "Cage": Cage(m, foot, p.Size.x); break;
                    case "Ring floor": Ring(m, foot, p.Size, p.Tint, stain); break;
                    case "Ring post": RingPost(m, foot, n); break;
                    case "Rope": Rope(m, p, n); break;
                    case "Punching bag": Bag(m, foot, plan.Size.y); break;
                    case "Bench": Bench(m, foot, p.Size, stain); break;
                    case "Barbell": Barbell(m, p.Center); break;
                    case "Reading lamp": ReadingLamp(m, foot); break;
                    case "Pew seat": Pew(m, foot, p.Size.x, stain, n); break;
                    case "Altar step": Step(m, foot, p.Size); break;
                    case "Altar": Altar(m, foot, p.Size, InteriorShell.AccentOf(plan)); break;
                    case "Window": Window(m, new Vector3(p.Center.x, 0f, plan.Size.z), p.Center.y - p.Size.y * 0.5f, p.Size); break;
                    case "Candle": Candle(m, new Vector3(p.Center.x, 1.30f, p.Center.z), p.Size.y * 1.7f); break;
                    case "Runner": Runner(m, foot, p.Size, p.Tint); break;
                    case "Cabinet": Cabinet(m, foot, stain, n); break;
                    case "Floor strip": m.Stand(foot); m.Box(Brass, -0.045f, 0.045f, -0.01f, 0.007f, -p.Size.z * 0.5f, p.Size.z * 0.5f, Z, 0f, InteriorMesh.Top); m.Box(Accent, -0.014f, 0.014f, -0.01f, 0.010f, -p.Size.z * 0.5f, p.Size.z * 0.5f, Z, 0f, InteriorMesh.Top); break;
                    case "Shelf back": ShelfFrame(m, foot, p, stain); break;
                }
            }
            Decorate(m, plan, kind, seed, stain);
            return m;
        }

        // ------------------------------------------------------------------ counters, stools, tables, shelves

        /// <summary>A shop counter: plinth, panelled front, thick worn top with a soft edge, a line of light under it and a brass foot rail.</summary>
        private static void Counter(InteriorMesh m, InteriorPiece p, InteriorPlan plan, InteriorKind kind, Color stain)
        {
            bool alongX = p.Size.x > p.Size.z;
            float half = (alongX ? p.Size.x : p.Size.z) * 0.5f, front = 0.215f;
            Vector3 foot = new Vector3(p.Center.x, 0f, p.Center.z), outward = alongX ? Vector3.back : Vector3.left;
            m.Face(foot, outward);
            m.Tone(stain * 0.80f);
            m.Box(Timber, -half + 0.02f, half - 0.02f, 0f, 0.115f, -0.33f, front + 0.022f, X, 0.010f, OnFloor);
            m.Tone(stain * 0.70f);
            m.Box(Timber, -half + 0.03f, half - 0.03f, 0.10f, 1.02f, -0.34f, front, X, 0f, InteriorMesh.PosX | InteriorMesh.NegX | InteriorMesh.Front | InteriorMesh.Back);
            int n = Mathf.Max(1, Mathf.RoundToInt(half * 2f / 0.72f));
            float step = (half * 2f - 0.06f) / n;
            for (int i = 0; i <= n; i++)
            {
                float c = -half + 0.03f + i * step, a = Mathf.Max(-half + 0.012f, c - 0.055f), b = Mathf.Min(half - 0.012f, c + 0.055f);
                m.Tone(stain * (0.88f + 0.12f * Rnd(i, 41)));
                m.Box(Timber, a, b, 0.115f, 0.94f, front - 0.01f, front + 0.030f, Y, 0.009f, Upright);
                // Little brackets under the overhanging top.
                m.Box(Timber, a + 0.018f, b - 0.018f, 0.80f, 1.025f, front + 0.02f, front + 0.095f, Y, 0.020f, OnWall | InteriorMesh.Bottom);
                if (i == n) break;
                m.Tone(stain * (0.90f + 0.10f * Rnd(i, 43)));
                m.Box(Timber, c, c + step, 0.115f, 0.215f, front, front + 0.022f, X, 0.007f, InteriorMesh.Front | InteriorMesh.Top);
                m.Box(Timber, c, c + step, 0.85f, 0.94f, front, front + 0.022f, X, 0.007f, InteriorMesh.Front | InteriorMesh.Bottom);
                m.Panel(Timber, c + 0.075f, c + step - 0.075f, 0.235f, 0.83f, front, 0.018f, 0.045f, Y);
            }
            foreach (int side in new[] { -1, 1 })
            {
                m.Face(foot + (alongX ? Vector3.right : Vector3.back) * (side * (half - 0.03f)), (alongX ? Vector3.right : Vector3.back) * side);
                m.Tone(stain * 0.92f);
                float shift = side * (alongX ? -0.06f : -0.06f);
                m.Panel(Timber, shift - 0.20f, shift + 0.20f, 0.22f, 0.90f, 0f, 0.020f, 0.05f, Y);
            }
            m.Face(foot, outward);
            m.Tone(stain);
            m.Mould(Timber, -half + 0.01f, half - 0.01f, front, 0.935f, front + 0.040f, 0.955f, front + 0.055f, 0.985f, front + 0.100f, 1.022f);
            InteriorSurface top = InteriorSurface.Wood;
            foreach (InteriorPiece q in plan.Pieces) if (q.Name == "Counter top") { top = q.Surface; break; }
            int slab = top == InteriorSurface.Stone ? Stone : Worn;
            m.Tone(slab == Stone ? new Color(0.96f, 0.94f, 0.92f) : new Color(0.92f, 0.84f, 0.76f));
            m.Box(slab, -half - 0.04f, half + 0.04f, 1.022f, 1.095f, -0.385f, 0.375f, X, 0.018f);
            m.Box(Accent, -half + 0.06f, half - 0.06f, 1.006f, 1.018f, front + 0.05f, front + 0.106f, X, 0f, InteriorMesh.Front | InteriorMesh.Bottom);
            m.Tone(1f);
            m.Bar(Brass, new Vector3(-half + 0.05f, 0.20f, 0.310f), new Vector3(half - 0.05f, 0.20f, 0.310f), 0.019f, 8);
            int feet = Mathf.Max(2, Mathf.RoundToInt(half * 2f / 1.1f) + 1);
            for (int i = 0; i < feet; i++)
            {
                float x = Mathf.Lerp(-half + 0.12f, half - 0.12f, i / (feet - 1f));
                m.Bar(Brass, new Vector3(x, 0.20f, 0.310f), new Vector3(x, 0.17f, front), 0.012f, 6);
                m.Lathe(Brass, new Vector3(x - 0.0f, 0.20f, 0.310f), 8, 0.004f, -0.030f, 0.026f, -0.018f, 0.026f, 0.018f, 0.004f, 0.030f);
            }
            CounterThings(m, half, kind);
        }

        /// <summary>What stands on a counter: bowls, a teapot, folded silk, scales, towels, books or crystals, near its ends.</summary>
        private static void CounterThings(InteriorMesh m, float half, InteriorKind kind)
        {
            const float top = 1.095f;
            float left = -half + 0.28f, right = half - 0.28f;
            switch (kind)
            {
                case InteriorKind.NoodleBar:
                    for (int i = 0; i < 3; i++) Bowls(m, new Vector3(left + i * 0.26f, top, 0.02f + 0.08f * (i % 2)), 2 + i % 3);
                    m.Tone(new Color(0.30f, 0.36f, 0.34f));
                    m.Lathe(Stone, new Vector3(left + 0.95f, top, -0.10f), 10, 0.045f, 0f, 0.050f, 0.10f, 0.042f, 0.11f);
                    m.Tone(new Color(0.95f, 0.85f, 0.70f));
                    for (int i = 0; i < 6; i++) m.Bar(Timber, new Vector3(left + 0.95f + (Rnd(i, 3) - 0.5f) * 0.04f, top + 0.02f, -0.10f + (Rnd(i, 4) - 0.5f) * 0.04f), new Vector3(left + 0.95f + (Rnd(i, 5) - 0.5f) * 0.12f, top + 0.25f, -0.10f + (Rnd(i, 6) - 0.5f) * 0.10f), 0.004f, 4);
                    break;
                case InteriorKind.TeaHouse: TeaSet(m, new Vector3(left + 0.15f, top, 0.02f), 3); TeaSet(m, new Vector3(right - 0.2f, top, 0.04f), 2); break;
                case InteriorKind.Boutique:
                    for (int i = 0; i < 4; i++) { m.Tone(i == 0 ? new Color(0.62f, 0.24f, 0.36f) : i == 1 ? Cream : i == 2 ? new Color(0.30f, 0.34f, 0.52f) : new Color(0.72f, 0.52f, 0.26f)); m.Box(Cloth, left - 0.13f, left + 0.17f, top + i * 0.036f, top + 0.034f + i * 0.036f, -0.16f, 0.12f, X, 0.013f, OnFloor); }
                    m.Tone(1f);
                    m.Lathe(Brass, new Vector3(right, top, 0f), 12, 0.075f, 0f, 0.078f, 0.012f, 0.012f, 0.035f, 0.010f, 0.20f, 0.018f, 0.21f, 0.004f, 0.235f);
                    break;
                case InteriorKind.Pawnshop:
                    m.Lathe(Brass, new Vector3(right - 0.1f, top, 0.06f), 12, 0.09f, 0f, 0.09f, 0.015f, 0.02f, 0.04f, 0.014f, 0.32f, 0.024f, 0.34f, 0.004f, 0.38f);
                    m.Bar(Brass, new Vector3(right - 0.29f, top + 0.31f, 0.06f), new Vector3(right + 0.09f, top + 0.33f, 0.06f), 0.007f, 6);
                    foreach (float x in new[] { right - 0.29f, right + 0.09f })
                    {
                        float y = top + (x < right - 0.1f ? 0.31f : 0.33f);
                        for (int k = 0; k < 3; k++) { float a = Mathf.PI * 2f * k / 3f; m.Bar(Brass, new Vector3(x, y, 0.06f), new Vector3(x + Mathf.Cos(a) * 0.065f, y - 0.20f, 0.06f + Mathf.Sin(a) * 0.065f), 0.0025f, 3); }
                        m.Lathe(Brass, new Vector3(x, y - 0.225f, 0.06f), 12, 0.01f, 0f, 0.05f, 0.008f, 0.075f, 0.026f);
                    }
                    Books(m, new Vector3(left + 0.1f, top, 0f), 2, 5);
                    break;
                case InteriorKind.Gym:
                    for (int i = 0; i < 3; i++) { m.Tone(i == 1 ? new Color(0.36f, 0.48f, 0.62f) : Cream); m.Box(Cloth, left - 0.12f, left + 0.18f, top + i * 0.05f, top + 0.048f + i * 0.05f, -0.15f, 0.10f, X, 0.020f, OnFloor); }
                    m.Tone(1f);
                    m.Lathe(Brass, new Vector3(right, top, 0f), 12, 0.05f, 0f, 0.085f, 0.02f, 0.088f, 0.10f, 0.070f, 0.13f, 0.012f, 0.15f, 0.018f, 0.17f, 0.004f, 0.19f);
                    break;
                case InteriorKind.Bookshop: Books(m, new Vector3(left + 0.12f, top, 0f), 4, 3); Books(m, new Vector3(right - 0.1f, top, 0.04f), 2, 9); Candle(m, m.World(new Vector3(right - 0.42f, top, -0.05f)), 0.16f); break;
                case InteriorKind.Arcade:
                    for (int i = 0; i < 2; i++)
                    {
                        float x = i == 0 ? left + 0.1f : right - 0.1f;
                        m.Tone(1f);
                        m.Lathe(Brass, new Vector3(x, top, 0f), 12, 0.085f, 0f, 0.090f, 0.02f, 0.050f, 0.045f, 0.058f, 0.075f);
                        m.Gem(i == 0 ? Accent : Second, new Vector3(x, top + 0.14f, 0f), 0.055f, 0.08f, 0.13f, 6);
                    }
                    for (int i = 0; i < 5; i++) m.Lathe(Brass, new Vector3(left + 0.45f + 0.07f * i, top, 0.10f * Rnd(i, 8)), 10, 0.024f, 0f, 0.024f, 0.012f + 0.03f * Rnd(i, 9), 0.004f, 0.0125f + 0.03f * Rnd(i, 9));
                    break;
            }
        }

        private static void Bowls(InteriorMesh m, Vector3 at, int n)
        {
            for (int i = 0; i < n; i++)
            {
                m.Tone(i % 2 == 0 ? new Color(0.92f, 0.88f, 0.82f) : new Color(0.55f, 0.24f, 0.18f));
                m.Lathe(Stone, at + Vector3.up * (i * 0.030f), 12, 0.040f, 0f, 0.042f, 0.012f, 0.070f, 0.030f, 0.092f, 0.066f, 0.084f, 0.066f, 0.040f, 0.026f, 0.002f, 0.022f);
            }
        }

        private static void TeaSet(InteriorMesh m, Vector3 at, int cups)
        {
            m.Tone(new Color(0.34f, 0.46f, 0.40f));
            m.Lathe(Stone, at, 14, 0.050f, 0f, 0.085f, 0.03f, 0.092f, 0.065f, 0.070f, 0.105f, 0.040f, 0.118f, 0.044f, 0.124f, 0.014f, 0.138f, 0.018f, 0.150f, 0.004f, 0.162f);
            m.Tube(Stone, new[] { at + new Vector3(0.080f, 0.05f, 0f), at + new Vector3(0.115f, 0.07f, 0f), at + new Vector3(0.135f, 0.11f, 0f) }, 0.011f, 6);
            m.Tube(Brass, new[] { at + new Vector3(-0.055f, 0.11f, 0f), at + new Vector3(-0.04f, 0.18f, 0f), at + new Vector3(0f, 0.205f, 0f), at + new Vector3(0.04f, 0.18f, 0f), at + new Vector3(0.055f, 0.11f, 0f) }, 0.005f, 5);
            m.Tone(new Color(0.88f, 0.90f, 0.84f));
            for (int i = 0; i < cups; i++)
            {
                float a = 2.4f + i * 1.05f;
                m.Lathe(Stone, at + new Vector3(Mathf.Cos(a) * 0.19f, 0f, Mathf.Sin(a) * 0.17f), 10, 0.020f, 0f, 0.030f, 0.012f, 0.036f, 0.048f, 0.031f, 0.048f, 0.022f, 0.016f, 0.002f, 0.014f);
            }
        }

        private static void Books(InteriorMesh m, Vector3 at, int n, int seed)
        {
            float y = 0f;
            for (int i = 0; i < n; i++)
            {
                float thick = 0.030f + 0.022f * Rnd(seed + i, 1), w = 0.125f - 0.018f * Rnd(seed + i, 2), d = 0.095f - 0.012f * Rnd(seed + i, 3), dx = (Rnd(seed + i, 4) - 0.5f) * 0.04f;
                float pick = Rnd(seed + i, 5);
                Vector3 c = at + new Vector3(dx, y, 0f);
                m.Tone(pick < 0.33f ? new Color(0.58f, 0.22f, 0.18f) : pick < 0.66f ? new Color(0.24f, 0.36f, 0.34f) : new Color(0.62f, 0.44f, 0.26f));
                m.Box(Leather, c.x - w, c.x + w, c.y, c.y + 0.005f, c.z - d, c.z + d, X);
                m.Box(Leather, c.x - w, c.x + w, c.y + thick - 0.005f, c.y + thick, c.z - d, c.z + d, X);
                m.Box(Leather, c.x - w, c.x + w, c.y, c.y + thick, c.z + d - 0.006f, c.z + d, X, 0.002f);
                m.Tone(Cream);
                m.Box(Cloth, c.x - w + 0.008f, c.x + w - 0.008f, c.y + 0.005f, c.y + thick - 0.005f, c.z - d + 0.008f, c.z + d - 0.006f, X, 0f, InteriorMesh.PosX | InteriorMesh.NegX | InteriorMesh.Back);
                y += thick;
            }
        }

        private static void Stool(InteriorMesh m, Vector3 foot, Color tint, Color stain)
        {
            m.Stand(foot);
            m.Tone(1f);
            m.Lathe(Iron, Vector3.zero, 14, 0.165f, 0f, 0.165f, 0.018f, 0.060f, 0.045f, 0.036f, 0.075f);
            m.Tone(stain);
            m.Lathe(Timber, Vector3.zero, 10, 0.034f, 0.07f, 0.030f, 0.26f, 0.052f, 0.31f, 0.052f, 0.35f, 0.030f, 0.40f, 0.034f, 0.60f, 0.075f, 0.675f, 0.150f, 0.690f);
            m.Tone(1f);
            m.Ring(Brass, new Vector3(0f, 0.24f, 0f), 0.135f, 0.009f, 14, 5, false);
            for (int i = 0; i < 4; i++) { float a = Mathf.PI * 0.5f * i; m.Bar(Brass, new Vector3(0f, 0.24f, 0f), new Vector3(Mathf.Cos(a) * 0.135f, 0.24f, Mathf.Sin(a) * 0.135f), 0.006f, 4); }
            m.Lathe(Brass, Vector3.zero, 16, 0.168f, 0.684f, 0.186f, 0.690f, 0.186f, 0.706f, 0.176f, 0.710f);
            m.Tone(Mute(tint, 0.42f));
            m.Lathe(Leather, Vector3.zero, 16, 0.176f, 0.704f, 0.190f, 0.722f, 0.184f, 0.745f, 0.140f, 0.762f, 0.030f, 0.760f, 0.002f, 0.752f);
        }

        private static void Table(InteriorMesh m, InteriorPiece p, InteriorKind kind, Color stain, int seed)
        {
            float s = p.Size.x * 0.5f, h = p.Center.y;
            m.Stand(new Vector3(p.Center.x, 0f, p.Center.z));
            m.Tone(new Color(0.88f, 0.78f, 0.68f));
            for (int i = 0; i < 4; i++) m.Box(Worn, -s, s, h - 0.035f, h + 0.026f, -s + i * s * 0.5f + 0.0015f, -s + (i + 1) * s * 0.5f - 0.0015f, X, 0.009f);
            m.Tone(stain * 0.90f);
            float a = s - 0.075f;
            m.Box(Timber, -a, a, h - 0.125f, h - 0.034f, -a, a, X, 0.008f, InteriorMesh.PosX | InteriorMesh.NegX | InteriorMesh.Front | InteriorMesh.Back | InteriorMesh.Bottom);
            if (h < 0.5f)
            {
                for (int i = 0; i < 4; i++)
                {
                    float x = (i & 1) == 0 ? -a + 0.03f : a - 0.03f, z = (i & 2) == 0 ? -a + 0.03f : a - 0.03f;
                    m.Lathe(Timber, new Vector3(x, 0f, z), 8, 0.026f, 0f, 0.040f, 0.03f, 0.034f, 0.10f, 0.046f, 0.20f, 0.040f, h - 0.12f);
                }
                TeaSet(m, new Vector3(0.02f, h + 0.026f, -0.02f), 4);
                return;
            }
            m.Lathe(Timber, Vector3.zero, 12, 0.090f, 0.10f, 0.105f, 0.16f, 0.060f, 0.22f, 0.050f, 0.32f, 0.085f, 0.40f, 0.085f, 0.45f, 0.050f, 0.52f, 0.062f, h - 0.16f, 0.120f, h - 0.12f);
            float leg = Mathf.Min(0.40f, s - 0.08f);
            for (int i = 0; i < 4; i++)
            {
                float t = Mathf.PI * (0.25f + 0.5f * i);
                Vector3 d = new Vector3(Mathf.Cos(t), 0f, Mathf.Sin(t));
                m.Rib(Timber, new[] { d * 0.05f + Vector3.up * 0.20f, d * (leg * 0.55f) + Vector3.up * 0.125f, d * (leg * 0.85f) + Vector3.up * 0.050f, d * leg + Vector3.up * 0.030f }, Vector3.Cross(d, Vector3.up), 0.055f, 0.060f);
            }
            if (kind == InteriorKind.NoodleBar)
            {
                Bowls(m, new Vector3(-0.22f, h + 0.026f, 0.10f), 1);
                Bowls(m, new Vector3(0.24f, h + 0.026f, -0.08f), 1);
                Candle(m, m.World(new Vector3(0f, h + 0.026f, 0.02f)), 0.10f);
            }
            else if (kind == InteriorKind.Bookshop)
            {
                Books(m, new Vector3(-0.42f, h + 0.026f, 0.30f), 3, seed);
                m.Tone(new Color(0.94f, 0.88f, 0.76f));
                m.Quad(Cloth, new Vector3(0.18f, h + 0.036f, 0.12f), new Vector3(0.18f, h + 0.036f, 0.42f), new Vector3(0.39f, h + 0.050f, 0.42f), new Vector3(0.39f, h + 0.050f, 0.12f), Vector3.up, X);
                m.Quad(Cloth, new Vector3(0.39f, h + 0.050f, 0.12f), new Vector3(0.39f, h + 0.050f, 0.42f), new Vector3(0.60f, h + 0.036f, 0.42f), new Vector3(0.60f, h + 0.036f, 0.12f), Vector3.up, X);
                m.Tone(new Color(0.45f, 0.20f, 0.16f));
                m.Box(Leather, 0.165f, 0.615f, h + 0.026f, h + 0.034f, 0.105f, 0.435f, X, 0.003f);
            }
        }

        /// <summary>A frame round the plan's shelves: cheeks, plinth, a moulded cornice and a pointed crest.</summary>
        private static void ShelfFrame(InteriorMesh m, Vector3 foot, InteriorPiece p, Color stain)
        {
            bool alongX = p.Size.x > p.Size.z;
            Vector3 front = alongX ? Vector3.back : new Vector3(p.Center.x > 0f ? -1f : 1f, 0f, 0f);
            float half = (alongX ? p.Size.x : p.Size.z) * 0.5f, h = p.Size.y;
            m.Face(foot, front);
            m.Tone(stain * 0.94f);
            foreach (int side in new[] { -1, 1 })
            {
                float x = side * (half + 0.018f);
                m.Box(Timber, x - 0.020f, x + 0.020f, 0f, h + 0.02f, -0.205f, 0.505f, Y, 0.006f, OnFloor);
                m.Lathe(Timber, new Vector3(x, h + 0.10f, 0.45f), 8, 0.030f, 0f, 0.034f, 0.02f, 0.016f, 0.035f, 0.032f, 0.07f, 0.020f, 0.11f, 0.002f, 0.15f);
            }
            m.Box(Timber, -half, half, 0f, 0.085f, 0.40f, 0.505f, X, 0.008f, InteriorMesh.Front | InteriorMesh.Top);
            m.Box(Timber, -half - 0.045f, half + 0.045f, h + 0.02f, h + 0.055f, -0.21f, 0.515f, X, 0.008f, OnFloor | InteriorMesh.Bottom);
            m.Box(Timber, -half - 0.070f, half + 0.070f, h + 0.055f, h + 0.105f, -0.21f, 0.540f, X, 0.018f, OnFloor | InteriorMesh.Bottom);
            m.Cut(Timber, new[] { new Vector2(-0.34f, h + 0.10f), new Vector2(-0.20f, h + 0.17f), new Vector2(-0.08f, h + 0.20f), new Vector2(0f, h + 0.30f), new Vector2(0.08f, h + 0.20f), new Vector2(0.20f, h + 0.17f), new Vector2(0.34f, h + 0.10f) }, 0.46f, 0.50f, X);
        }

        private static void SteamPot(InteriorMesh m, Vector3 foot)
        {
            m.Stand(foot + Vector3.up * 1.095f);
            m.Tone(1f);
            m.Ring(Iron, new Vector3(0f, 0.035f, 0f), 0.17f, 0.012f, 14, 5, false);
            for (int i = 0; i < 3; i++) { float a = Mathf.PI * 2f * i / 3f; m.Bar(Iron, new Vector3(Mathf.Cos(a) * 0.17f, 0.04f, Mathf.Sin(a) * 0.17f), new Vector3(Mathf.Cos(a) * 0.20f, 0f, Mathf.Sin(a) * 0.20f), 0.010f, 5); }
            m.Tone(new Color(1f, 0.80f, 0.68f));
            m.Lathe(Brass, new Vector3(0f, 0.05f, 0f), 18, 0.13f, 0f, 0.21f, 0.045f, 0.235f, 0.12f, 0.225f, 0.25f, 0.240f, 0.265f, 0.240f, 0.285f, 0.220f, 0.290f, 0.140f, 0.335f, 0.040f, 0.352f, 0.030f, 0.360f, 0.036f, 0.385f, 0.004f, 0.400f);
            m.Tone(1f);
            foreach (int side in new[] { -1, 1 }) m.Ring(Iron, new Vector3(side * 0.245f, 0.22f, 0f), 0.040f, 0.008f, 10, 4, true);
        }

        private static void ReadingLamp(InteriorMesh m, Vector3 foot)
        {
            m.Stand(foot + Vector3.up * 0.806f);
            m.Tone(1f);
            m.Lathe(Brass, Vector3.zero, 14, 0.095f, 0f, 0.098f, 0.014f, 0.040f, 0.035f, 0.016f, 0.060f, 0.013f, 0.200f, 0.030f, 0.215f, 0.034f, 0.235f);
            m.Lathe(Lamp, Vector3.zero, 16, 0.034f, 0.232f, 0.092f, 0.270f, 0.120f, 0.330f, 0.105f, 0.395f, 0.050f, 0.445f);
            m.Lathe(Brass, Vector3.zero, 12, 0.052f, 0.440f, 0.054f, 0.455f, 0.018f, 0.470f, 0.020f, 0.488f, 0.003f, 0.505f);
        }

        /// <summary>A candle on a small dish with a drop of flame, standing at a point of the room.</summary>
        private static void Candle(InteriorMesh m, Vector3 at, float tall)
        {
            m.Stand(at);
            m.Tone(1f);
            m.Lathe(Brass, Vector3.zero, 10, 0.020f, 0f, 0.046f, 0.006f, 0.050f, 0.014f, 0.024f, 0.010f);
            m.Tone(new Color(1f, 0.94f, 0.82f));
            m.Lathe(Cloth, Vector3.zero, 8, 0.021f, 0.008f, 0.020f, tall, 0.004f, tall + 0.004f);
            m.Lathe(Lamp, new Vector3(0f, tall + 0.006f, 0f), 7, 0.003f, 0f, 0.0105f, 0.014f, 0.008f, 0.032f, 0.001f, 0.056f);
        }
    }
}
