using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The short light a body gives back when it is struck. One number carries both how strong it is (the part after the last even
    /// number, 0 to 1) and which crystal struck (0 none, 1 Ember, 2 Storm, 3 Void, 4 Glass), so every body shader reads it alike.
    /// </summary>
    public static class HitTint
    {
        /// <summary>Strength and crystal as the one number the shaders read.</summary>
        public static float Pack(float strength, int crystal)
        {
            return strength < 0.005f ? 0f : Mathf.Clamp01(strength) + 2f * Mathf.Clamp(crystal, 0, 4);
        }

        /// <summary>The crystal inside a packed number (0 none).</summary>
        public static int Crystal(float packed)
        {
            return packed < 1.999f ? 0 : Mathf.Clamp((int)(packed * 0.5f + 0.0005f), 0, 4);
        }

        /// <summary>The strength inside a packed number.</summary>
        public static float Strength(float packed)
        {
            return Mathf.Clamp01(packed - 2f * Crystal(packed));
        }

        /// <summary>The colour of the light (the same numbers stand in the body shaders).</summary>
        public static Color Light(int crystal)
        {
            switch (crystal)
            {
                case 1: return new Color(1.35f, 0.42f, 0.06f, 0f);
                case 2: return new Color(0.06f, 1.15f, 0.95f, 0f);
                case 3: return new Color(0.80f, 0.20f, 1.45f, 0f);
                case 4: return new Color(0.62f, 1.05f, 1.35f, 0f);
                default: return new Color(1f, 0.72f, 0.48f, 0f);
            }
        }
    }
}
