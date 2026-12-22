using System;
using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The average colour of every scanned surface (measured when the maps were packed, see CREDITS_surfaces.txt), so a
    /// bank can ask for "this stone, but in that colour" and get the right tint for it.
    /// </summary>
    public static partial class LookMats
    {
        private static readonly Dictionary<string, Color> Means = new Dictionary<string, Color>(StringComparer.Ordinal)
        {
            { "Asphalt", new Color(0.355f, 0.352f, 0.331f) },
            { "Bark", new Color(0.372f, 0.337f, 0.250f) },
            { "BarkPalm", new Color(0.612f, 0.565f, 0.506f) },
            { "BrickDark", new Color(0.529f, 0.425f, 0.338f) },
            { "BrickOld", new Color(0.393f, 0.291f, 0.235f) },
            { "BrickRed", new Color(0.417f, 0.327f, 0.295f) },
            { "Cobbles", new Color(0.572f, 0.547f, 0.501f) },
            { "CobblesLarge", new Color(0.573f, 0.496f, 0.385f) },
            { "Concrete", new Color(0.807f, 0.722f, 0.616f) },
            { "ConcreteWorn", new Color(0.337f, 0.340f, 0.330f) },
            { "Denim", new Color(0.305f, 0.444f, 0.556f) },
            { "Dirt", new Color(0.388f, 0.323f, 0.244f) },
            { "FloorTiles", new Color(0.476f, 0.437f, 0.420f) },
            { "ForestFloor", new Color(0.416f, 0.352f, 0.265f) },
            { "Grass", new Color(0.592f, 0.515f, 0.350f) },
            { "GrassSparse", new Color(0.311f, 0.241f, 0.083f) },
            { "Leather", new Color(0.318f, 0.178f, 0.063f) },
            { "Linen", new Color(0.570f, 0.671f, 0.806f) },
            { "MarbleFloor", new Color(0.696f, 0.615f, 0.477f) },
            { "MetalCorrugated", new Color(0.347f, 0.345f, 0.318f) },
            { "MetalPainted", new Color(0.247f, 0.301f, 0.203f) },
            { "MetalPlate", new Color(0.241f, 0.196f, 0.110f) },
            { "MetalPlate2", new Color(0.161f, 0.244f, 0.300f) },
            { "MetalRust", new Color(0.673f, 0.563f, 0.354f) },
            { "PavingLarge", new Color(0.517f, 0.496f, 0.450f) },
            { "PavingSlabs", new Color(0.480f, 0.478f, 0.449f) },
            { "Plaster", new Color(0.618f, 0.549f, 0.471f) },
            { "PlasterOld", new Color(0.670f, 0.639f, 0.626f) },
            { "RedEarth", new Color(0.396f, 0.244f, 0.182f) },
            { "RiverBed", new Color(0.500f, 0.460f, 0.412f) },
            { "RockCliff", new Color(0.513f, 0.412f, 0.315f) },
            { "RockDry", new Color(0.658f, 0.609f, 0.550f) },
            { "RockMossy", new Color(0.425f, 0.418f, 0.340f) },
            { "RoofClay", new Color(0.570f, 0.313f, 0.169f) },
            { "RoofGravel", new Color(0.353f, 0.351f, 0.324f) },
            { "RoofSlate", new Color(0.442f, 0.433f, 0.407f) },
            { "Sand", new Color(0.648f, 0.586f, 0.436f) },
            { "SandGravel", new Color(0.572f, 0.434f, 0.299f) },
            { "Snow", new Color(0.648f, 0.648f, 0.655f) },
            { "Soil", new Color(0.395f, 0.329f, 0.201f) },
            { "StoneAshlar", new Color(0.574f, 0.522f, 0.409f) },
            { "StoneCastle", new Color(0.465f, 0.416f, 0.344f) },
            { "StoneMossy", new Color(0.451f, 0.391f, 0.278f) },
            { "StoneOld", new Color(0.388f, 0.337f, 0.271f) },
            { "StoneRough", new Color(0.509f, 0.465f, 0.376f) },
            { "StoneTrim", new Color(0.660f, 0.559f, 0.413f) },
            { "WoodDark", new Color(0.365f, 0.167f, 0.093f) },
            { "WoodFloor", new Color(0.501f, 0.375f, 0.259f) },
            { "WoodPlanks", new Color(0.376f, 0.295f, 0.224f) },
        };

        /// <summary>White leaning towards a colour's hue (amount 0 to 1); brightness is left to the scan.</summary>
        public static Color Lean(Color c, float amount)
        {
            float max = Mathf.Max(0.05f, c.maxColorComponent);
            return Color.Lerp(Color.white, new Color(c.r / max, c.g / max, c.b / max), amount);
        }

        /// <summary>An art bank role whose average colour becomes the target (the scan keeps its detail), or null.</summary>
        public static Material BankTo(string key, Color target)
        {
            if (!On) return null;
            LookRow row = Row(key);
            if (row == null) return Bank(key, null);
            return Make("Look " + key, row, TintTo(row, target));
        }

        /// <summary>The tint that makes a row's average colour the target.</summary>
        public static Color TintTo(LookRow row, Color target)
        {
            Color mean;
            if (!Means.TryGetValue(row.Map, out mean)) mean = new Color(0.5f, 0.5f, 0.5f);
            float grey = mean.r * 0.3f + mean.g * 0.6f + mean.b * 0.1f;
            Color flat = Color.Lerp(mean, new Color(grey, grey, grey), row.Desat);
            return new Color(
                Mathf.Clamp(target.r / Mathf.Max(0.04f, flat.r * row.Tint.r), 0.05f, 4f),
                Mathf.Clamp(target.g / Mathf.Max(0.04f, flat.g * row.Tint.g), 0.05f, 4f),
                Mathf.Clamp(target.b / Mathf.Max(0.04f, flat.b * row.Tint.b), 0.05f, 4f));
        }
    }
}
