using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The crystals a fight throws up: growths of hits, powers and Fusions, and the stones of a ward.</summary>
    public static partial class LookMats
    {
        private static readonly Material[] Fight = new Material[4];

        private static void ResetFight() { for (int i = 0; i < Fight.Length; i++) Fight[i] = null; }

        /// <summary>
        /// The grown crystal of a family with its own light after dark. The crystals of the world become dark stone at sunset;
        /// a hit at night was a heap of black rocks with them. Null for other styles and without the look.
        /// </summary>
        public static Material FightCrystal(string style)
        {
            int i = style == "ember" ? 0 : style == "storm" ? 1 : style == "void" ? 2 : style == "glass" ? 3 : -1;
            if (i < 0) return null;
            if (Fight[i] != null) return Fight[i];
            Material m = FamilyCrystal(style);
            if (m == null) return null;
            m.name = "Fight crystal " + style;
            if (m.HasProperty("_Kit")) m.SetFloat("_Kit", 1f);
            // Void stays the dark one of the four, but its heart shows.
            if (m.HasProperty("_NightDark")) m.SetFloat("_NightDark", i == 2 ? 0.55f : 0.30f);
            if (m.HasProperty("_NightLook")) m.SetVector("_NightLook", new Vector4(0f, 0f, 1.2f, -1f));
            Fight[i] = m;
            return m;
        }

        /// <summary>The surface of a kit part as a fight shows it: its crystal keeps its light at night, all else is as everywhere.</summary>
        public static Material FightSurface(string part, string slot, string style)
        {
            Material m = slot == "crystal" ? FightCrystal(style) : null;
            return m != null ? m : LookKit.Surface(part, slot, style);
        }
    }
}
