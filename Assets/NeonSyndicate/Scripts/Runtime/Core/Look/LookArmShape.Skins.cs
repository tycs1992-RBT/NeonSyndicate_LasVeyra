using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Look Revamp: the surfaces of the later gauntlet parts and of the Bond Form (quartz, the gem of a core, gold, brass,
    /// copper, kiln brick, glowing coal and the dark iron of the crews), each as lit crystal or worn metal and as a plain fallback.
    /// </summary>
    public sealed partial class LookArmShape
    {
        /// <summary>The lit surface of one of the newer slots, or null for a slot nobody knows.</summary>
        private static Material LitMore(string slot)
        {
            switch (slot)
            {
                case "quartz": return Stone(slot, new Color(0.70f, 0.84f, 0.90f), new Color(0.30f, 0.46f, 0.56f), new Color(0.20f, 0.44f, 0.54f), 0.45f, new Color(0.16f, 0.42f, 0.55f), new Color(0.40f, 0.85f, 1.0f), new Vector4(0.40f, 0.36f, 0.22f, 0.6f));
                case "core": return Stone(slot, new Color(0.86f, 0.80f, 0.95f), new Color(0.36f, 0.28f, 0.52f), new Color(0.60f, 0.44f, 0.95f), 0.10f, new Color(0.70f, 0.50f, 1.1f), new Color(1.5f, 1.3f, 1.9f), new Vector4(0.34f, 0.34f, 0.30f, 1f));
                case "gold": return LookGear.Worn("gild", new Color(0.86f, 0.62f, 0.22f));
                case "brass": return LookGear.Worn("brass", new Color(0.60f, 0.45f, 0.22f));
                case "copper": return LookGear.Worn("gild", new Color(0.66f, 0.33f, 0.17f));
                case "brick": return LookGear.Worn("canvas", new Color(0.27f, 0.125f, 0.085f));
                case "coal": return Mats.Emissive(new Color(1f, 0.42f, 0.08f), 2.6f);
                case "iron": return LookGear.Worn("dark", new Color(0.105f, 0.095f, 0.090f));
                // The small stones and the trim of the gloves when nobody gave them the family and the rarity (LookGlove does).
                case "gem": return Mats.Emissive(new Color(0.20f, 0.62f, 0.95f), 0.9f);
                case "rim": return LookGear.Worn("brass", new Color(0.42f, 0.33f, 0.20f));
                default: return null;
            }
        }

        /// <summary>The plain surface of one of the newer slots, or null for a slot nobody knows.</summary>
        private static Material PlainMore(string slot)
        {
            switch (slot)
            {
                case "quartz": return Mats.Emissive(new Color(0.62f, 0.80f, 0.88f), 0.6f);
                case "core": return Mats.Emissive(new Color(0.80f, 0.66f, 1f), 1.6f);
                case "gold": return Mats.Solid(new Color(0.86f, 0.62f, 0.22f), 0.8f);
                case "brass": return Mats.Solid(new Color(0.60f, 0.45f, 0.22f), 0.7f);
                case "copper": return Mats.Solid(new Color(0.66f, 0.33f, 0.17f), 0.7f);
                case "brick": return Mats.Solid(new Color(0.27f, 0.125f, 0.085f), 0.15f);
                case "coal": return Mats.Emissive(new Color(1f, 0.42f, 0.08f), 2.2f);
                case "iron": return Mats.Solid(new Color(0.105f, 0.095f, 0.090f), 0.5f);
                case "gem": return Mats.Emissive(new Color(0.20f, 0.62f, 0.95f), 0.9f);
                case "rim": return Mats.Solid(new Color(0.42f, 0.33f, 0.20f), 0.7f);
                default: return null;
            }
        }

        /// <summary>The turn of a loose part (drawn along +z) that makes it point along a direction, mirrored for the left arm.</summary>
        private static Quaternion Aimed(Vector3 aim, bool mirror)
        {
            Vector3 up = Vector3.right;
            if (mirror)
            {
                aim.x = -aim.x;
                up.x = -up.x;
            }
            if (Mathf.Abs(Vector3.Dot(aim.normalized, up)) > 0.98f) up = Vector3.up;
            return Quaternion.LookRotation(aim, up);
        }
    }
}
