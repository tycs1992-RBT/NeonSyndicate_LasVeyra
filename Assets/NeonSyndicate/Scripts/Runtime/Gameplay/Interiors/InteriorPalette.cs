using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// What the rooms are made of: dark timber, worn boards, plaster or stone walls, dressed stone, iron, brass, cloth,
    /// leather, lamp glass and crystal. The scanned surfaces are shared by all rooms; each room colours them corner by corner.
    /// </summary>
    public static class InteriorPalette
    {
        public const int Timber = 0, Worn = 1, Wall = 2, Stone = 3, Iron = 4, Brass = 5, Cloth = 6, Leather = 7, Lamp = 8, Accent = 9, Floor = 10, Paper = 11, Second = 12, Mirror = 13, Count = 14;

        private static readonly Dictionary<string, Material> Made = new Dictionary<string, Material>(StringComparer.Ordinal);

        public static void ResetStatics() { Made.Clear(); }

        /// <summary>True for a surface that gives light and takes no tone.</summary>
        public static bool Glows(int slot) { return slot == Lamp || slot == Accent || slot == Paper || slot == Second; }

        /// <summary>The materials of one kind of room, or null when the look is off.</summary>
        public static Material[] For(InteriorKind kind, Color accent)
        {
            if (!LookMats.On) return null;
            Material[] m = new Material[Count];
            m[Timber] = Get("timber", "WoodDark", 1.15f, new Color(0.60f, 0.42f, 0.28f), 0.45f, 0.75f, 0f, 0.04f, true);
            m[Worn] = Get("worn", "WoodPlanks", 1.3f, new Color(0.70f, 0.53f, 0.36f), 0.45f, 0.95f, 0f, 0.08f, true);
            switch (kind)
            {
                case InteriorKind.Chapel: m[Wall] = Get("ashlar", "StoneAshlar", 2.6f, new Color(0.90f, 0.90f, 0.90f), 0.75f, 0.7f, 0f, 0f, false); break;
                case InteriorKind.Gym: m[Wall] = Get("brick", "BrickOld", 2.1f, new Color(0.80f, 0.80f, 0.80f), 0.80f, 0.6f, 0f, 0f, false); break;
                default: m[Wall] = Get("plaster", "PlasterOld", 2.8f, new Color(0.92f, 0.92f, 0.92f), 1f, 0.55f, 0f, 0f, false); break;
            }
            m[Stone] = Get("stone", "StoneTrim", 1.5f, new Color(0.80f, 0.77f, 0.72f), 0.75f, 0.7f, 0f, 0.02f, false);
            m[Iron] = Get("iron", "MetalPlate2", 0.9f, new Color(0.27f, 0.27f, 0.29f), 1f, 0.9f, 0.55f, 0.08f, false);
            m[Brass] = Get("brass", "MetalPlate2", 0.7f, new Color(0.80f, 0.60f, 0.31f), 1f, 1f, 0.85f, 0.14f, false);
            m[Cloth] = Get("cloth", "Linen", 0.45f, new Color(0.92f, 0.92f, 0.92f), 1f, 0.35f, 0f, 0f, false);
            m[Leather] = Get("leather", "Leather", 0.55f, new Color(0.85f, 0.85f, 0.85f), 1f, 0.9f, 0f, 0.06f, false);
            m[Mirror] = Get("mirror", "Plaster", 2f, new Color(0.62f, 0.68f, 0.72f), 1f, 0.2f, 0.92f, 0.80f, false);
            switch (kind)
            {
                case InteriorKind.NoodleBar: m[Floor] = Get("floor tiles", "FloorTiles", 1.8f, new Color(0.56f, 0.45f, 0.36f), 0.35f, 1f, 0f, 0.10f, false); break;
                case InteriorKind.Arcade: m[Floor] = Get("floor dark tiles", "FloorTiles", 2.2f, new Color(0.40f, 0.36f, 0.46f), 0.55f, 1.1f, 0f, 0.16f, false); break;
                case InteriorKind.Chapel: m[Floor] = Get("floor flags", "MarbleFloor", 2.8f, new Color(0.58f, 0.55f, 0.52f), 0.7f, 1f, 0f, 0.06f, false); break;
                case InteriorKind.Gym: case InteriorKind.Pawnshop: m[Floor] = Get("floor old boards", "WoodPlanks", 1.8f, new Color(0.44f, 0.33f, 0.24f), 0.2f, 0.75f, 0f, 0.02f, false); break;
                case InteriorKind.Bookshop: m[Floor] = Get("floor red boards", "WoodFloor", 1.7f, new Color(0.46f, 0.29f, 0.18f), 0.2f, 1f, 0f, 0.10f, false); break;
                default: m[Floor] = Get("floor pale boards", "WoodFloor", 1.7f, new Color(0.62f, 0.45f, 0.29f), 0.2f, 1f, 0f, 0.10f, false); break;
            }
            m[Lamp] = Mats.Emissive(new Color(1f, 0.70f, 0.36f), 2.1f);
            m[Paper] = Mats.Emissive(new Color(0.96f, 0.84f, 0.62f), kind == InteriorKind.NoodleBar ? 0.9f : 0.5f);
            m[Accent] = LookMats.GearGlow(accent, 1.3f);
            m[Second] = LookMats.GearGlow(SecondLight(kind, accent), 1.2f);
            for (int i = 0; i < Count; i++) if (m[i] == null) return null;
            return m;
        }

        /// <summary>The second coloured light of a room: it answers the accent (blue beside violet, rose beside teal).</summary>
        public static Color SecondLight(InteriorKind kind, Color accent)
        {
            switch (kind)
            {
                case InteriorKind.Chapel: return new Color(0.28f, 0.50f, 1f);
                case InteriorKind.Arcade: return new Color(0.92f, 0.34f, 0.85f);
                case InteriorKind.NoodleBar: return new Color(1f, 0.42f, 0.16f);
                default: return Color.Lerp(accent, new Color(1f, 0.86f, 0.62f), 0.5f);
            }
        }

        /// <summary>The colour of the plaster or stone above the panelling: the kind's own colour, bright enough to carry the lamplight.</summary>
        public static Color Plaster(InteriorKind kind, Color wall)
        {
            float up = kind == InteriorKind.Arcade ? 2.1f : kind == InteriorKind.Boutique || kind == InteriorKind.Chapel ? 1.05f : 1.38f;
            Color c = Color.Lerp(new Color(wall.r * up, wall.g * up, wall.b * up), new Color(0.93f, 0.87f, 0.78f), 0.16f);
            return new Color(Mathf.Clamp01(c.r), Mathf.Clamp01(c.g), Mathf.Clamp01(c.b));
        }

        /// <summary>The stain on the timber of a kind.</summary>
        public static Color Stain(InteriorKind kind)
        {
            switch (kind)
            {
                case InteriorKind.TeaHouse: return new Color(0.96f, 0.92f, 0.84f);
                case InteriorKind.Bookshop: return new Color(0.84f, 0.66f, 0.54f);
                case InteriorKind.NoodleBar: return new Color(0.68f, 0.54f, 0.48f);
                case InteriorKind.Boutique: return new Color(0.70f, 0.60f, 0.58f);
                case InteriorKind.Arcade: return new Color(0.62f, 0.54f, 0.62f);
                default: return new Color(0.66f, 0.59f, 0.55f);
            }
        }

        private static Material Get(string name, string map, float tile, Color colour, float grey, float smooth, float metal, float add, bool grain)
        {
            Material m;
            if (Made.TryGetValue(name, out m) && m != null) return m;
            LookRow row = new LookRow { Map = map, Tile = tile, Desat = grey, Bump = 1f, Smooth = smooth, SmoothAdd = add, Metal = metal, Grime = 0.22f, Macro = 0.6f, Moss = 0f, Dust = 0f, Snow = 0f, Wet = 0f };
            if (grain) { row.Uv = true; row.UvScale = new Vector2(1f / tile, 1f / tile); }
            m = LookMats.Make("Look room " + name, row, LookMats.TintTo(row, colour));
            if (m != null) m.SetFloat("_VColor", 1f);
            Made[name] = m;
            return m;
        }
    }
}
