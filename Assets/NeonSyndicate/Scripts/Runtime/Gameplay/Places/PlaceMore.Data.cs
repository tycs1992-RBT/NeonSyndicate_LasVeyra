// Written by tools/look/blender/place_two.py. Do not edit by hand: change the script and run it again.
namespace NeonSyndicate
{
    /// <summary>The solid boxes of the second dressing (centre x y z, size x y z, turn) and the way he walks (x z), in the frame of each place.</summary>
    public static class PlaceMoreData
    {
        public static readonly float[] RimeSolids =
        {
            10.589f, 3.5f, 83.693f, 1.2f, 7f, 1.2f, 0f,   // hollow pillar
            -13.088f, 3.5f, 76f, 1.2f, 7f, 1.2f, 0f,   // hollow pillar
            10.589f, 3.5f, 68.307f, 1.2f, 7f, 1.2f, 0f,   // hollow pillar
            13.51f, 1.3f, 76f, 1.3f, 2.6f, 3.8f, 0f,   // frozen fall
            -3.2f, 1.7f, 156.1f, 2.2f, 3.4f, 1.6f, 0f,   // shrine hearth
            3.2f, 1.7f, 156.1f, 2.2f, 3.4f, 1.6f, 0f,   // shrine hearth
        };
        public static readonly float[] RimePath = { 0f, 0f, 0f, 55.5f, 0f, 62f, 0f, 90f, 0f, 119.4f, 0f, 147.4f, 0f, 150.4f, 0f, 154.2f };
        public static readonly float[] WellSolids =
        {
            13.404f, 2.4f, -9.596f, 1.5f, 4.8f, 1.5f, 0f,   // family stone ember
            8.596f, 2.4f, -9.596f, 1.5f, 4.8f, 1.5f, 0f,   // family stone storm
            8.596f, 2.4f, -14.404f, 1.5f, 4.8f, 1.5f, 0f,   // family stone glass
            13.404f, 2.4f, -14.404f, 1.5f, 4.8f, 1.5f, 0f,   // family stone void
            11f, 0.45f, -12f, 4.4f, 0.9f, 4.4f, 0f,   // well mouth
        };
        public static readonly float[] WellPath = { -9.3f, -33.5f, 0f, -11.5f, 0f, -1f, 0f, 45.75f, 0f, 75f, 0f, 108.5f, 0f, 114f, 12f, 114f };
    }
}
