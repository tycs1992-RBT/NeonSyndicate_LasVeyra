using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// The layout of the crystal power wheel, free of the engine: four quarters (Ember top right, Storm bottom right, Void
    /// bottom left, Glass top left), the powers of each family in their quarter, and which card a direction points at.
    /// Positions count from the middle of the wheel, x to the right and y down, for a screen 1080 high.
    /// </summary>
    public static class PowerWheelRules
    {
        public const float RadiusX = 520f, RadiusY = 346f, CardW = 148f, CardH = 58f;
        /// <summary>How far the mouse or the stick must be from the middle before it chooses (0 to 1).</summary>
        public const float DeadZone = 0.42f;

        private static readonly int[][] Quarters =
        {
            new[] { CrystalPowerRules.Sunbolt, CrystalPowerRules.EmberChain, CrystalPowerRules.ShardGaze, CrystalPowerRules.QuartzWard, CrystalPowerRules.Cinderfall },
            new[] { CrystalPowerRules.StaticLance, CrystalPowerRules.VoltDash, CrystalPowerRules.RocCall, CrystalPowerRules.DriveSigil },
            new[] { CrystalPowerRules.NullDart, CrystalPowerRules.MirageStep, CrystalPowerRules.GravityWell, CrystalPowerRules.GhostFrequency },
            new[] { CrystalPowerRules.GlassNeedles, CrystalPowerRules.CanalMend, CrystalPowerRules.ShardfallGarden, CrystalPowerRules.GlassSight }
        };

        /// <summary>The powers of a family in the order of the wheel, clockwise.</summary>
        public static int[] Quarter(WarFamily f)
        {
            return Quarters[(int)f];
        }

        /// <summary>The middle of a power's card, or zero for an unknown power.</summary>
        public static Vector2 Place(int power)
        {
            for (int q = 0; q < Quarters.Length; q++)
            {
                int[] row = Quarters[q];
                for (int i = 0; i < row.Length; i++)
                {
                    if (row[i] != power) continue;
                    float a = (q + (i + 0.5f) / row.Length) * Mathf.PI * 0.5f;
                    return new Vector2(Mathf.Sin(a) * RadiusX, -Mathf.Cos(a) * RadiusY);
                }
            }
            return Vector2.zero;
        }

        /// <summary>Where a family's name stands, inside the ring.</summary>
        public static Vector2 NamePlace(WarFamily f)
        {
            float a = ((int)f + 0.5f) * Mathf.PI * 0.5f;
            return new Vector2(Mathf.Sign(Mathf.Sin(a)) * 205f, -Mathf.Sign(Mathf.Cos(a)) * 178f);
        }

        /// <summary>
        /// The power a direction points at (x right, y up, length 0 to 1), by the smallest angle to a card. Inside the dead
        /// zone the last choice stays.
        /// </summary>
        public static int Pick(Vector2 direction, int last)
        {
            if (direction.magnitude < DeadZone) return last;
            Vector2 d = new Vector2(direction.x, -direction.y).normalized;
            int best = last;
            float most = -2f;
            for (int p = 0; p < CrystalPowerRules.Count; p++)
            {
                float dot = Vector2.Dot(d, Place(p).normalized);
                if (dot > most)
                {
                    most = dot;
                    best = p;
                }
            }
            return best;
        }
    }
}
