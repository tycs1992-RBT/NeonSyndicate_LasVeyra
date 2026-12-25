using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// One wall of the ruined hall: its part, where its middle stands from the middle of the court, which way it looks, how deep
    /// it is sunk into the ground and how far it is stretched along the wall.
    /// </summary>
    public struct ManorPiece
    {
        public string Part;
        public float X, Z, Yaw, Sunk, Wide;

        public ManorPiece(string part, float x, float z, float yaw, float sunk = 0f, float wide = 1f) { Part = part; X = x; Z = z; Yaw = yaw; Sunk = sunk; Wide = wide; }
    }

    /// <summary>
    /// The ruins of the Crystal Manor, where a new game begins and the story ends: a roofless hall that opens to the south. The
    /// great front with the rose window stands before the long north wall of the old plan, the arcades before its side walls
    /// (whole in the west, falling in the east), the stair tower on their corner, and two bays of the lost front stand alone in
    /// the south. The low walls themselves (6, 4.5 and 3.2 m high, 5 m thick, still there and still solid) vanish inside side
    /// aisles full of fallen stone. Pure numbers; the parts are those of tools/look/blender/kit_manor.py, change both together.
    /// </summary>
    public static class ManorRules
    {
        /// <summary>Style names begin with this ("manor_glass"): pale stone with crystal of that family.</summary>
        public const string Style = "manor_";

        public static readonly string[] Parts = { "manor_door", "manor_rose", "manor_wing", "manor_wing_low", "manor_bay", "manor_bay_worn", "manor_bay_low", "manor_tower", "manor_aisle" };

        /// <summary>The size of the low walls of the old plan inside an aisle: half their thickness, and the height of an aisle that is not sunk.</summary>
        public const float WallHalf = 2.5f, AisleHigh = 6f;

        /// <summary>The whole ruin. A part looks to the south at yaw 0.</summary>
        public static readonly ManorPiece[] Hall =
        {
            new ManorPiece("manor_door", 0f, 14.2f, 0f), new ManorPiece("manor_rose", 0f, 14.2f, 0f), new ManorPiece("manor_wing", -11.25f, 14.2f, 0f), new ManorPiece("manor_wing_low", 11.25f, 14.2f, 0f),
            new ManorPiece("manor_tower", -17.5f, 17.5f, 0f),
            new ManorPiece("manor_bay", -14.4f, 9.2f, 270f), new ManorPiece("manor_bay", -14.4f, 1.2f, 270f), new ManorPiece("manor_bay", -14.4f, -6.8f, 270f), new ManorPiece("manor_bay_low", -14.4f, -14.8f, 90f),
            new ManorPiece("manor_bay_worn", 14.4f, 9.2f, 90f), new ManorPiece("manor_bay_worn", 14.4f, 1.2f, 90f), new ManorPiece("manor_bay_low", 14.4f, -6.8f, 90f),
            new ManorPiece("manor_bay_worn", -12.5f, -25.5f, 180f), new ManorPiece("manor_bay_low", 10f, -25.5f, 180f),
            new ManorPiece("manor_aisle", -15f, 17.5f, 0f, 0f, 10f / 9f), new ManorPiece("manor_aisle", -5f, 17.5f, 0f, 0f, 10f / 9f), new ManorPiece("manor_aisle", 5f, 17.5f, 0f, 0f, 10f / 9f), new ManorPiece("manor_aisle", 15f, 17.5f, 0f, 0f, 10f / 9f),
            new ManorPiece("manor_aisle", -17.5f, -15.625f, 270f, 1.5f, 8.75f / 9f), new ManorPiece("manor_aisle", -17.5f, -6.875f, 270f, 1.5f, 8.75f / 9f), new ManorPiece("manor_aisle", -17.5f, 1.875f, 270f, 1.5f, 8.75f / 9f), new ManorPiece("manor_aisle", -17.5f, 10.625f, 270f, 1.5f, 8.75f / 9f),
            new ManorPiece("manor_aisle", 17.5f, -7.5f, 90f, 2.8f), new ManorPiece("manor_aisle", 17.5f, 1.5f, 90f, 2.8f), new ManorPiece("manor_aisle", 17.5f, 10.5f, 90f, 2.8f)
        };

        /// <summary>The ground a part covers in its own axes: half its width, how far it reaches to the front and to the back.</summary>
        public static Vector3 Reach(string part)
        {
            switch (part)
            {
                case "manor_door": case "manor_rose": return new Vector3(7.5f, 2.6f, 2.1f);
                case "manor_wing": case "manor_wing_low": return new Vector3(3.8f, 1.4f, 1.4f);
                case "manor_bay": return new Vector3(4f, 1.1f, 5.6f);
                case "manor_tower": return new Vector3(3.2f, 3.2f, 3.2f);
                case "manor_aisle": return new Vector3(4.5f, 2.7f, 3.9f);
                default: return new Vector3(4f, 1.1f, 1.1f);
            }
        }

        /// <summary>How far a point (from the middle of the court, x east, z north) lies outside a piece, 0 inside it.</summary>
        public static float Distance(ManorPiece p, float x, float z)
        {
            float a = p.Yaw * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a), dx = x - p.X, dz = z - p.Z;
            // Into the piece's own axes (a turn by yaw is clockwise seen from above); its front is its own -z.
            float u = dx * c - dz * s, v = dx * s + dz * c;
            Vector3 r = Reach(p.Part);
            float ox = Mathf.Max(0f, Mathf.Abs(u) - r.x * p.Wide), oz = Mathf.Max(0f, v < 0f ? -v - r.y : v - r.z);
            return Mathf.Sqrt(ox * ox + oz * oz);
        }

        /// <summary>The nearest wall to a point of the court.</summary>
        public static float Clear(float x, float z)
        {
            float best = float.MaxValue;
            for (int i = 0; i < Hall.Length; i++) best = Mathf.Min(best, Distance(Hall[i], x, z));
            return best;
        }
    }
}
