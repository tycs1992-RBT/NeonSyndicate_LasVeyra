using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The kinds of woven cloth the cloth shader can draw. The numbers are the ones the shader reads in _Weave.</summary>
    public enum ClothWeave { Plain = 0, Linen = 1, Wool = 2, Canvas = 3, Felt = 4, Silk = 5, Straw = 6 }

    /// <summary>One dye with its name, as a picture colour (sRGB, 0 to 1).</summary>
    public readonly struct ClothDye
    {
        public readonly string Name;
        public readonly Vector3 Rgb;
        public ClothDye(string name, float r, float g, float b) { Name = name; Rgb = new Vector3(r, g, b); }
    }

    /// <summary>
    /// The plain rules of what townspeople wear: the dye table (earth, ochre, moss, madder, slate, indigo, bone), which cloth
    /// every piece of every outfit is made of, how worn it is, and at which distance the thinner clothes come. No engine calls,
    /// so it is tested offline (LookWardrobeClothTests).
    /// </summary>
    public static class LookClothRules
    {
        /// <summary>Beyond Far the thin clothes are drawn, they come back at Near; beyond Farther the lightest ones, back at Nearer.</summary>
        public const float Far = 22f, Near = 20f, Farther = 40f, Nearer = 37f;
        /// <summary>The most triangles the clothes of one person may have at each of the three levels.</summary>
        public const int NearTriangles = 9000, ThinTriangles = 1600, FarTriangles = 1000;

        /// <summary>
        /// True for an outfit whose head cloth was sewn round the old cap of hair (the smith's). Round one of the new heads it
        /// would hang in the air like a ring, so it stays off and the head shows all its own hair.
        /// </summary>
        public static bool BareHeaded(string outfit) { return outfit != null && outfit.EndsWith("artisan", System.StringComparison.Ordinal); }

        /// <summary>Big pieces: tunics, vests, robes, dresses.</summary>
        public static readonly ClothDye[] Mains =
        {
            new ClothDye("umber", 0.33f, 0.26f, 0.19f), new ClothDye("moss", 0.31f, 0.32f, 0.23f), new ClothDye("indigo", 0.19f, 0.22f, 0.31f), new ClothDye("peat", 0.23f, 0.21f, 0.19f),
            new ClothDye("madder", 0.36f, 0.18f, 0.12f), new ClothDye("ochre", 0.53f, 0.42f, 0.25f), new ClothDye("slate", 0.31f, 0.33f, 0.36f), new ClothDye("bone", 0.60f, 0.55f, 0.45f),
            new ClothDye("rust", 0.41f, 0.29f, 0.21f), new ClothDye("olive", 0.40f, 0.37f, 0.24f), new ClothDye("walnut", 0.27f, 0.20f, 0.15f), new ClothDye("clay", 0.48f, 0.38f, 0.29f),
        };
        /// <summary>Small pieces that may speak a little louder: scarves, shawls, sashes.</summary>
        public static readonly ClothDye[] Brights =
        {
            new ClothDye("madder", 0.39f, 0.19f, 0.13f), new ClothDye("indigo", 0.20f, 0.25f, 0.37f), new ClothDye("ochre", 0.56f, 0.45f, 0.27f),
            new ClothDye("moss", 0.34f, 0.35f, 0.25f), new ClothDye("rust", 0.44f, 0.31f, 0.22f), new ClothDye("bone", 0.62f, 0.57f, 0.47f),
        };
        /// <summary>Shirts and aprons of undyed linen.</summary>
        public static readonly ClothDye[] Linens = { new ClothDye("bone", 0.60f, 0.55f, 0.45f), new ClothDye("oat", 0.54f, 0.48f, 0.39f), new ClothDye("ash", 0.46f, 0.45f, 0.41f) };
        /// <summary>Trousers of waxed canvas.</summary>
        public static readonly ClothDye[] Trousers = { new ClothDye("peat", 0.25f, 0.23f, 0.21f), new ClothDye("umber", 0.33f, 0.27f, 0.20f), new ClothDye("slate", 0.25f, 0.27f, 0.30f), new ClothDye("olive", 0.31f, 0.29f, 0.21f) };
        /// <summary>Coats.</summary>
        public static readonly ClothDye[] Coats = { new ClothDye("walnut", 0.30f, 0.24f, 0.18f), new ClothDye("indigo", 0.20f, 0.23f, 0.31f), new ClothDye("umber", 0.35f, 0.28f, 0.20f), new ClothDye("slate", 0.27f, 0.28f, 0.30f) };
        /// <summary>The long gown of an old house: the darkest dyes.</summary>
        public static readonly ClothDye[] Gowns = { new ClothDye("mulberry", 0.22f, 0.16f, 0.19f), new ClothDye("indigo", 0.17f, 0.19f, 0.28f), new ClothDye("peat", 0.20f, 0.18f, 0.17f), new ClothDye("madder", 0.33f, 0.16f, 0.12f) };
        /// <summary>Leather.</summary>
        public static readonly ClothDye[] Leathers = { new ClothDye("tan hide", 0.36f, 0.24f, 0.15f), new ClothDye("dark hide", 0.27f, 0.19f, 0.13f), new ClothDye("saddle", 0.42f, 0.29f, 0.18f) };
        public static readonly ClothDye DarkHide = new ClothDye("black hide", 0.21f, 0.15f, 0.11f), Straw = new ClothDye("straw", 0.60f, 0.52f, 0.34f);
        public static readonly ClothDye Brass = new ClothDye("brass", 0.66f, 0.55f, 0.36f), Steel = new ClothDye("steel", 0.60f, 0.62f, 0.66f), Amber = new ClothDye("amber crystal", 1.00f, 0.62f, 0.26f);

        private static readonly string[] Outfits = { "worker", "trader", "artisan", "traveler", "robe", "guard", "raider", "dress", "gown", "gardener" };
        private static readonly string[] Trades = { "rigger", "carrier", "smith", "courier", "scholar", "warden", "raider", "herb seller", "lady", "gardener" };
        private static readonly float[] Wear = { 0.80f, 0.45f, 0.90f, 0.70f, 0.30f, 0.25f, 0.90f, 0.60f, 0.10f, 0.80f };
        private static readonly string[][] Told =
        {
            new[] { "tool", "scarf" }, new[] { "hat", "bag" }, new[] { "apron", "tool" }, new[] { "bag", "tool" }, new[] { "mantle", "hood", "bag", "sash" },
            new[] { "sash", "cape", "pads", "hood" }, new[] { "hood" }, new[] { "apron", "mantle", "hood" }, new[] { "hood", "sash" }, new[] { "hat", "apron", "tool" },
        };

        /// <summary>Every outfit of the crowd.</summary>
        public static string[] AllOutfits { get { return (string[])Outfits.Clone(); } }

        /// <summary>The trade an outfit shows, in plain words.</summary>
        public static string Trade(string outfit) { int i = Array.IndexOf(Outfits, outfit); return i < 0 ? "townsperson" : Trades[i]; }

        /// <summary>How worn the clothes of a trade are, 0 kept for good days to 1 worked in every day.</summary>
        public static float Worn(string outfit) { int i = Array.IndexOf(Outfits, outfit); return i < 0 ? 0.6f : Wear[i]; }

        /// <summary>The pieces that tell the trade from far away and must stay in the thin clothes.</summary>
        public static string[] Tells(string outfit) { int i = Array.IndexOf(Outfits, outfit); return i < 0 ? new string[0] : (string[])Told[i].Clone(); }

        /// <summary>Every dye of every table.</summary>
        public static IEnumerable<ClothDye> AllDyes()
        {
            ClothDye[][] tables = { Mains, Brights, Linens, Trousers, Coats, Gowns, Leathers };
            for (int t = 0; t < tables.Length; t++) for (int i = 0; i < tables[t].Length; i++) yield return tables[t][i];
            yield return DarkHide;
            yield return Straw;
        }

        /// <summary>Which level of the clothes is drawn: 0 near, 1 thin, 2 far. It comes back a little closer than it left, so it never flickers.</summary>
        public static int Level(int now, float away)
        {
            if (now <= 0) return away > Farther ? 2 : away > Far ? 1 : 0;
            if (now == 1) return away < Near ? 0 : away > Farther ? 2 : 1;
            return away < Near ? 0 : away < Nearer ? 1 : 2;
        }

        /// <summary>What a piece of an outfit is woven of. Leather, metal and hair are not woven and give Plain.</summary>
        public static ClothWeave Weave(string outfit, string slot)
        {
            switch (slot)
            {
                case "linen": return ClothWeave.Linen;
                case "denim": return ClothWeave.Canvas;
                case "straw": return ClothWeave.Straw;
                case "coat": return outfit == "traveler" ? ClothWeave.Canvas : ClothWeave.Wool;
                case "vest": return outfit == "raider" ? ClothWeave.Canvas : ClothWeave.Wool;
                case "cloth": return outfit == "gown" ? ClothWeave.Silk : outfit == "dress" ? ClothWeave.Linen : outfit == "gardener" ? ClothWeave.Canvas : ClothWeave.Wool;
                case "cloth2": return outfit == "dress" ? ClothWeave.Wool : ClothWeave.Felt;
                case "cape": return ClothWeave.Felt;
                case "scarf": return outfit == "gown" || outfit == "robe" || outfit == "guard" ? ClothWeave.Silk : outfit == "worker" || outfit == "artisan" || outfit == "gardener" || outfit == "raider" ? ClothWeave.Linen : ClothWeave.Wool;
                default: return ClothWeave.Plain;
            }
        }

        /// <summary>How smooth a weave is, 0 to 1.</summary>
        public static float Smooth(ClothWeave weave)
        {
            switch (weave)
            {
                case ClothWeave.Linen: return 0.14f;
                case ClothWeave.Wool: return 0.08f;
                case ClothWeave.Canvas: return 0.34f;
                case ClothWeave.Felt: return 0.05f;
                case ClothWeave.Silk: return 0.52f;
                case ClothWeave.Straw: return 0.30f;
                default: return 0.15f;
            }
        }

        /// <summary>Which scanned cloth lies under a weave and how large it is laid. Always the linen scan: the twill scan carries the double seams of work trousers.</summary>
        public static void Scan(ClothWeave weave, out int layer, out float tile)
        {
            layer = 2;
            tile = weave == ClothWeave.Wool ? 0.30f : weave == ClothWeave.Canvas ? 0.42f : weave == ClothWeave.Silk ? 0.20f : 0.28f;
        }

        /// <summary>Where a piece gathers in folds and rubs thin: 0 nowhere, 1 at the knees, 2 at elbows and waist.</summary>
        public static int Folds(string slot)
        {
            switch (slot)
            {
                case "denim": return 1;
                case "linen":
                case "coat":
                case "vest":
                case "cloth": return 2;
                default: return 0;
            }
        }

        /// <summary>How likely a piece carries sewn patches and mended tears, 0 to 1. Scarves, hats and fine cloth carry none.</summary>
        public static float Patches(string outfit, string slot)
        {
            ClothWeave weave = Weave(outfit, slot);
            if (slot == "scarf" || slot == "cloth2" || weave == ClothWeave.Plain || weave == ClothWeave.Silk || weave == ClothWeave.Straw || weave == ClothWeave.Felt) return 0f;
            return Mathf.Clamp01(Worn(outfit) * 1.1f - 0.1f);
        }

        /// <summary>The dye of one piece of a townsperson, or false for hair and crystal, which the caller colours.</summary>
        public static bool Dye(string outfit, string slot, int seed, out Vector3 rgb)
        {
            if (seed < 0) seed = -(seed + 1);
            switch (slot)
            {
                case "cloth": rgb = outfit == "gown" ? Gowns[seed % Gowns.Length].Rgb : outfit == "gardener" ? Linens[(seed / 5) % Linens.Length].Rgb * 0.82f : Mains[seed % Mains.Length].Rgb; return true;
                case "cloth2": rgb = Mains[(seed + 5 + seed / 12 % 3) % Mains.Length].Rgb; return true;
                case "vest": rgb = Mains[(seed + 3) % Mains.Length].Rgb; return true;
                case "scarf": rgb = Brights[(seed / 2) % Brights.Length].Rgb; return true;
                case "linen": rgb = Linens[seed % Linens.Length].Rgb; return true;
                case "denim": rgb = Trousers[(seed / 3) % Trousers.Length].Rgb; return true;
                case "coat": rgb = Coats[(seed / 2) % Coats.Length].Rgb; return true;
                case "leather": rgb = Leathers[seed % Leathers.Length].Rgb; return true;
                case "leather2": rgb = DarkHide.Rgb; return true;
                case "straw": rgb = Straw.Rgb; return true;
                case "metal": rgb = Brass.Rgb; return true;
                case "steel": rgb = Steel.Rgb; return true;
                default: rgb = new Vector3(0.4f, 0.4f, 0.4f); return false;
            }
        }

        /// <summary>
        /// A dye as it goes into the cloth: a quarter calmer, and woven cloth a step lighter so it stays readable in the shade,
        /// but never so light that a shirt in the sun turns white.
        /// </summary>
        public static Vector3 Dip(Vector3 rgb, bool woven)
        {
            float grey = rgb.x * 0.30f + rgb.y * 0.59f + rgb.z * 0.11f;
            Vector3 c = Vector3.Lerp(rgb, new Vector3(grey, grey, grey), 0.24f) * (woven ? 1.2f : 1f);
            float top = Mathf.Max(c.x, Mathf.Max(c.y, c.z));
            return top > 0.74f ? c * (0.74f / top) : c;
        }

        /// <summary>The colour of the small crystal a townsperson wears: the family light of the district, calmed so it is a stone and not a lamp.</summary>
        public static Vector3 Pin(Vector3 family)
        {
            float grey = family.x * 0.30f + family.y * 0.59f + family.z * 0.11f;
            return Vector3.Lerp(family, new Vector3(grey, grey, grey), 0.22f) * 0.92f;
        }

        /// <summary>Hue in degrees, saturation and value of a picture colour.</summary>
        public static void Hsv(Vector3 c, out float hue, out float saturation, out float value)
        {
            float max = Mathf.Max(c.x, Mathf.Max(c.y, c.z)), min = Mathf.Min(c.x, Mathf.Min(c.y, c.z)), d = max - min;
            value = max;
            saturation = max > 1e-5f ? d / max : 0f;
            if (d < 1e-5f) { hue = 0f; return; }
            float h = max == c.x ? (c.y - c.z) / d : max == c.y ? (c.z - c.x) / d + 2f : (c.x - c.y) / d + 4f;
            hue = (h * 60f + 360f) % 360f;
        }

        /// <summary>
        /// True when a colour lies in the range of the townspeople picture (measured from it: nine tenths of its cloth is earth
        /// between red and yellow, the strongest colour has saturation times value 0.30, the lightest value is 0.78). Blue is only
        /// dark indigo or grey slate, green only dull moss, and violet only the near-black of an old gown: no pink, no white.
        /// </summary>
        public static bool InRange(Vector3 c, out string why)
        {
            float h, s, v;
            Hsv(c, out h, out s, out v);
            float chroma = s * v;
            why = null;
            if (v > 0.78f) why = "too light (white)";
            else if (v < 0.10f) why = "too dark (black)";
            else if (s > 0.68f || chroma > 0.30f) why = "too strong";
            else if (s < 0.06f) why = null;
            else if (h >= 75f && h < 170f && chroma > 0.20f) why = "green too strong";
            else if (h >= 170f && h < 270f && (chroma > 0.20f || v > 0.45f)) why = "blue too strong or too light";
            else if (h >= 270f && h < 345f && (v > 0.27f || s > 0.40f)) why = "pink or violet";
            return why == null;
        }
    }
}
