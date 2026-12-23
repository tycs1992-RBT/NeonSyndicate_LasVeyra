using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The older city kits (ward, court and reach) in the same scanned stone, slate, metal and leaves as the rest.</summary>
    public static partial class LookMats
    {
        /// <summary>The material of one role in one ward's own quiet colours, or null when the look is off.</summary>
        public static Material City(CrystalCityStyle style, string role)
        {
            if (!On) return null;
            bool dawn = style == CrystalCityStyle.DawnstoneCourt, reach = style == CrystalCityStyle.VerdantReach;
            switch (role)
            {
                case "stone": case "wall": case "sandstone": return BankTo("g_stone", dawn ? C(0.63f, 0.575f, 0.485f) : reach ? C(0.47f, 0.495f, 0.45f) : C(0.53f, 0.51f, 0.535f));
                case "basalt": return BankTo("h2_basalt", dawn ? C(0.50f, 0.46f, 0.40f) : reach ? C(0.34f, 0.375f, 0.345f) : C(0.36f, 0.35f, 0.385f));
                case "roof": case "ceramic": return BankTo("a_roof", dawn ? C(0.45f, 0.355f, 0.28f) : reach ? C(0.29f, 0.35f, 0.32f) : C(0.33f, 0.32f, 0.37f));
                case "paving": return BankTo("a_paving", C(0.50f, 0.495f, 0.485f));
                case "bark": return Bank("a_bark", null);
                case "leaf": case "foliage": return Bank("a_leaf", null);
                case "gilt": return Bank("a_gilt", null);
                case "bronze": case "trim": return BankTo("a_metal", C(0.44f, 0.36f, 0.26f));
                case "cloth": case "fabric": return BankTo("a_cloth", dawn ? C(0.56f, 0.38f, 0.17f) : reach ? C(0.17f, 0.35f, 0.28f) : C(0.33f, 0.21f, 0.43f));
                case "pane": case "glass":
                    if (dawn) return Crystal("Look amber window", C(0.62f, 0.42f, 0.20f), C(0.22f, 0.12f, 0.05f), C(0.55f, 0.32f, 0.10f), 0.35f);
                    if (reach) return Crystal("Look green window", C(0.26f, 0.52f, 0.42f), C(0.05f, 0.16f, 0.13f), C(0.10f, 0.38f, 0.28f), 0.35f);
                    return Crystal("Look violet window", C(0.42f, 0.34f, 0.60f), C(0.11f, 0.07f, 0.22f), C(0.28f, 0.14f, 0.48f), 0.35f);
                default: return null;
            }
        }

        /// <summary>
        /// Keeps a building's name inside its arch: a name wider than the opening breaks into two lines, then shrinks until it
        /// fits. Widths come from the font itself, so this works before the first frame is drawn.
        /// </summary>
        public static void Fit(TextMesh text, float width)
        {
            if (!On || text == null || text.font == null || string.IsNullOrEmpty(text.text)) return;
            float wide = Widest(text);
            if (wide <= width) return;
            int mid = text.text.IndexOf(' ');
            if (mid > 0 && text.text.IndexOf('\n') < 0)
            {
                text.text = text.text.Substring(0, mid) + "\n" + text.text.Substring(mid + 1);
                text.lineSpacing = 0.84f;
                wide = Widest(text);
                width *= 0.80f;
            }
            if (wide > width) text.characterSize *= width / wide;
        }

        private static float Widest(TextMesh text)
        {
            float best = 0f, line = 0f;
            text.font.RequestCharactersInTexture(text.text, text.fontSize, text.fontStyle);
            foreach (char ch in text.text)
            {
                CharacterInfo info;
                if (ch == '\n') { line = 0f; continue; }
                if (text.font.GetCharacterInfo(ch, out info, text.fontSize, text.fontStyle)) line += info.advance;
                best = Mathf.Max(best, line);
            }
            return best * 0.1f * text.characterSize;
        }
    }
}
