using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The plain rules of the carriage parts on hover cars (no engine calls): lacquer colours and part sizes.</summary>
    public static class LookCarPartsRules
    {
        /// <summary>The seven skiff bodies in the order the debug row stands them, smallest first.</summary>
        public static readonly BodyStyle[] RowStyles = { BodyStyle.Hatch, BodyStyle.Sedan, BodyStyle.Coupe, BodyStyle.Wedge, BodyStyle.SUV, BodyStyle.Pickup, BodyStyle.Van };

        /// <summary>How deep the crystal keel hangs under a hull with this clearance, so it never touches the road.</summary>
        public static float KeelDepth(float clearance) { return Mathf.Clamp(clearance * 0.55f, 0.05f, 0.14f); }

        /// <summary>True for the rides whose colours say who they are (wardens, healers, wayfarers): their paint and crystal stay.</summary>
        public static bool KeepsLivery(VehicleClass c)
        {
            return c == VehicleClass.Police || c == VehicleClass.PoliceSUV || c == VehicleClass.Enforcer || c == VehicleClass.Armored
                || c == VehicleClass.Ambulance || c == VehicleClass.Taxi;
        }

        /// <summary>
        /// A car's paint as lacquer of this world: the hue stays, so two cars still differ, but it is pulled deep and earthy
        /// (no bright toy colour): saturation at most 0.62, brightness between 0.16 and 0.46.
        /// </summary>
        public static Color Lacquer(Color paint)
        {
            float max = Mathf.Max(paint.r, Mathf.Max(paint.g, paint.b)), min = Mathf.Min(paint.r, Mathf.Min(paint.g, paint.b));
            float sat = max > 1e-4f ? (max - min) / max : 0f;
            float value = Mathf.Clamp(max * 0.62f, 0.16f, 0.46f);
            float keep = Mathf.Min(sat, 0.62f);
            if (max < 1e-4f) return new Color(value, value * 0.94f, value * 0.86f, paint.a);
            // The colour at full brightness, then pulled to the kept saturation and warmed a little.
            float r = paint.r / max, g = paint.g / max, b = paint.b / max;
            float k = sat > 1e-4f ? keep / sat : 0f;
            r = 1f - (1f - r) * k; g = 1f - (1f - g) * k; b = 1f - (1f - b) * k;
            return new Color(value * r, value * g * 0.96f, value * b * 0.88f, paint.a);
        }
    }
}
