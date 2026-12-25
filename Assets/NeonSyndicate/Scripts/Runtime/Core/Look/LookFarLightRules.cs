using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Which lights of the city are seen from far away, how big they are and in what colour (pure, tested offline). The lamps
    /// near the eye are drawn by their own code; this decides about the small stars that stand for them further out, and about
    /// the crystal that hangs in the crown of every tower.
    /// </summary>
    public static class LookFarLightRules
    {
        /// <summary>A star begins to show at Near metres from the eye and is full at Full: nearer, the real lamp is seen.</summary>
        public const float Near = 55f, Full = 110f;
        /// <summary>The share of tower storeys and of round gable windows with a light in them.</summary>
        public const float StoreyShare = 0.6f, GableShare = 0.7f;
        /// <summary>How big a street lamp is as a star, in metres.</summary>
        public const float LampSize = 0.42f;
        /// <summary>Three towers in five carry the crystal of their land, the others one of the other families.</summary>
        public const float LandShare = 0.6f;

        /// <summary>The same number from 0 to 1 for the same place on every machine.</summary>
        public static float Roll(Vector3 at, int salt)
        {
            unchecked
            {
                int h = Mathf.RoundToInt(at.x * 2f) * 73856093 ^ Mathf.RoundToInt(at.y * 2f) * 19349663 ^ Mathf.RoundToInt(at.z * 2f) * 83492791 ^ (salt + 11) * 1640531527;
                h ^= h >> 13;
                h *= 1274126177;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777216f;
            }
        }

        /// <summary>The full light colour of a family: deep enough that it never burns to white when the eye is open at night.</summary>
        public static Color Of(WarFamily f)
        {
            switch (f)
            {
                case WarFamily.Ember: return new Color(1f, 0.33f, 0.06f);
                case WarFamily.Storm: return new Color(0.07f, 0.66f, 0.60f);
                case WarFamily.Void: return new Color(0.52f, 0.20f, 1f);
                default: return new Color(0.26f, 0.56f, 1f);
            }
        }

        /// <summary>The warm gold of lamps and lit windows, a little different from place to place.</summary>
        public static Color Warm(Vector3 at)
        {
            float t = Roll(at, 5);
            return new Color(1f, Mathf.Lerp(0.50f, 0.68f, t), Mathf.Lerp(0.16f, 0.34f, t));
        }

        /// <summary>The light of a storey: mostly warm, every fifth in the family of the land.</summary>
        public static Color Storey(Vector3 at, WarFamily land) { return Roll(at, 7) < 0.2f ? Of(land) : Warm(at); }

        /// <summary>The family of the crystal in a tower's crown.</summary>
        public static WarFamily Crown(Vector3 foot, WarFamily land)
        {
            float t = Roll(foot, 9);
            if (t < LandShare) return land;
            int other = Mathf.Min(2, Mathf.FloorToInt((t - LandShare) / (1f - LandShare) * 3f));
            return (WarFamily)(((int)land + 1 + other) & 3);
        }

        /// <summary>How tall the crystal of a crown is, for the width and the height of the crown: it never touches the ribs.</summary>
        public static float CrownTall(float wide, float high) { return Mathf.Clamp(Mathf.Min(high * 0.60f, wide * 0.72f), 2.5f, 9f); }

        /// <summary>
        /// The lowest of n open storeys that the vein of a tower reaches (0 is the first above the street). In two towers of
        /// five it runs through all of them, in the others it ends higher up; at least the top storey always has it.
        /// </summary>
        public static int VeinEnd(Vector3 foot, int n)
        {
            if (n <= 1) return 0;
            float t = Roll(foot, 21);
            return t < 0.4f ? 0 : Mathf.Min(n - 1, Mathf.FloorToInt((t - 0.4f) / 0.6f * 0.7f * n));
        }

        /// <summary>How strong the stars are for the share of night (0 to 1): they come up at dusk, one after the other.</summary>
        public static float Amount(float night) { return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 0.6f, night)); }
    }
}
