using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Which of the four crystal lights the danger sign of a creature wears. A creature with a crystal vein shows its own
    /// family, as the crews do; any other sign takes the family nearest to its colour. Pure, no engine calls.
    /// </summary>
    public static class CreatureSigns
    {
        /// <summary>The family of a species, or the one nearest to its tell colour when it carries no crystal.</summary>
        public static WarFamily Of(CreatureSpecies species, Color tell)
        {
            CreatureCrystals.Vein vein;
            return species != null && CreatureCrystals.Find(species.Id, out vein) ? vein.Family : Of(tell);
        }

        /// <summary>The family nearest to a colour: reds and yellows Ember, greens and teals Storm, pale ones and blues Glass, violets and pinks Void.</summary>
        public static WarFamily Of(Color c)
        {
            float max = Mathf.Max(c.r, Mathf.Max(c.g, c.b)), min = Mathf.Min(c.r, Mathf.Min(c.g, c.b)), span = max - min;
            if (max < 1e-4f || span / max < 0.28f) return WarFamily.Glass;
            float hue;
            if (max == c.r) hue = (c.g - c.b) / span;
            else if (max == c.g) hue = 2f + (c.b - c.r) / span;
            else hue = 4f + (c.r - c.g) / span;
            hue = (hue * 60f + 360f) % 360f;
            if (hue < 62f || hue >= 338f) return WarFamily.Ember;
            if (hue < 186f) return WarFamily.Storm;
            return hue < 236f ? WarFamily.Glass : WarFamily.Void;
        }
    }
}
