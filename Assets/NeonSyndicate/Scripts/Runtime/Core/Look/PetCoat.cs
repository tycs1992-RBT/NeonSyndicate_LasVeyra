using System;

namespace NeonSyndicate
{
    /// <summary>
    /// The young coat of a baby pet. The grown Ashshell, Neon Jackal and Violet Wyvern are nearly black; as a baby that is a dark
    /// lump on any ground, so a young one wears a light coat and darkens as it grows up, as many animals do. The numbers are the
    /// natural hide colours of the creature shader (LookTint in NeonCharacterURP.shader, TINT in tools/look/blender/clay.py).
    /// Plain data, read once when a body is loaded (LookBeast.Load).
    /// </summary>
    public static class PetCoat
    {
        /// <summary>Numbers of the hide colours used here.</summary>
        public const int Cream = 3, Sand = 4, Dust = 7, Lilac = 14, Snow = 17, Violet = 18, Storm = 19, Count = 20;
        /// <summary>The parts of a body file (LookBeast): hide and belly.</summary>
        private const int Hide = 0, Belly = 1;
        /// <summary>The surfaces of a body file that are skin, fur, scale or stone; everything above is crystal, eye or light.</summary>
        private const int Stone = 4, LastHide = 6;

        /// <summary>The hide colour of one point of a body: its own, or the young coat for the babies that have one.</summary>
        public static int Tint(string body, int part, int surface, int own)
        {
            if (own != 0 || string.IsNullOrEmpty(body) || !body.EndsWith("_s0", StringComparison.Ordinal)) return own;
            surface %= 32;
            if (surface < 1 || surface > LastHide || (part != Hide && part != Belly)) return own;
            switch (body)
            {
                case "pet_ash_warden_s0": return part == Belly ? Cream : surface == Stone ? Sand : Dust;
                case "pet_neon_jackal_s0": return part == Belly ? Snow : Storm;
                case "pet_violet_wyvern_s0": return part == Belly ? Lilac : Violet;
                default: return own;
            }
        }
    }
}
