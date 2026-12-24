using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The pictures of the light of the crystal powers (drawn by PowerFlareRules, one for each family).</summary>
    public static partial class Tex
    {
        /// <summary>A flare of cut rays in the colour of a family.</summary>
        public static Texture2D PowerFlare(WarFamily f)
        {
            return Edge(Make("power flare " + f, 160, 160, true, (x, y, u, v) => PowerFlareRules.FlareAt(f, u * 2f - 1f, v * 2f - 1f)));
        }

        /// <summary>The cross section of a bolt in the colour of a family.</summary>
        public static Texture2D PowerLine(WarFamily f)
        {
            return Edge(Make("power line " + f, 4, 32, false, (x, y, u, v) => PowerFlareRules.LineAt(f, v)));
        }
    }
}
