// Made by tools/look/blender/place_kiln.py. Do not change it by hand: change the script and run it again.
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The numbers of the Cinderthroat Kiln in its own frame: origin at the gate sill, x across, y up, z goes in, metres.</summary>
    public static partial class PlaceKilnPlan
    {
        /// <summary>Numbers kept for each solid box: middle (3), size (3), turn about the upright axis, tilt about its own x axis.</summary>
        public const int SolidStride = 8;
        public const float DoorHalf = 1.7f, ThroatHigh = 5f, HallHigh = 9f, BreachRadius = 13f, BreachHigh = 12f, GuardianRadius = 15f, GuardianHigh = 16f, ShrineFloor = 3f, MouthHigh = 46f, RightLedge = 41f;
        public const float BellowsTilt = 20f;
        public static readonly float[] Ledges = { 9f, 18f, 30f, 42f };
        public static readonly float[] TierFace = { -7.2f, -5.4f, -3.6f, -1.8f };
        public static readonly float[] GateWalls = { 21f, 29f, 37f };
        /// <summary>Triangles of the near parts as they were made, and of the far shape; what the near place draws (one for each surface of each mesh and each kind of particle).</summary>
        public const int NearTriangles = 59547, FarTriangles = 1918, NearDraws = 23;
        public static readonly Vector3 BreachCentre = new Vector3(0f, 0f, 60f);
        public static readonly Vector3 GuardianCentre = new Vector3(0f, 0f, 92f);
        public static readonly Vector3 GuardianSpawn = new Vector3(0f, 0f, 99.5f);
        public static readonly Vector3 ShrineSpot = new Vector3(0f, 4.15f, 113.5f);
        public static readonly Vector3 ShortCutEnd = new Vector3(18f, 0f, 112.7f);
        public static readonly Vector3 BellowsAt = new Vector3(0f, 10.2f, 106.7f);
        public static readonly Vector3 HearthAt = new Vector3(0f, 0.15f, 92f);
        public static readonly Vector3 SparksAt = new Vector3(0f, 47f, 8f);
        public static readonly Vector3 GateOutside = new Vector3(0f, 0f, -5f);
        public static readonly Vector3 FireAt = new Vector3(0f, -0.7f, 92f);
        public static readonly Vector3 SheafAt = new Vector3(0f, 9.85f, 113.5f);
        public static readonly Vector3 SmokeAt = new Vector3(1.5f, 54f, 8f);
        /// <summary>Every solid box of the place (223).</summary>
        public static readonly float[] SolidData =
        {
            0f, -5f, -0.5f, 48f, 10f, 33f, 0f, 0f,   // plinth
            0f, -5f, 64f, 44f, 10f, 96f, 0f, 0f,   // plinth
            8f, -5f, 114.5f, 36f, 10f, 13f, 0f, 0f,   // plinth
            0f, -6.5566f, -26.1419f, 12f, 4f, 22.1416f, 180f, 25.4077f,   // ramp
            34.0665f, -6.5188f, 112.7f, 6.8f, 4f, 20.3531f, 90f, 27.8241f,   // ramp
            -7.35f, 23f, 1f, 11.3f, 46f, 2f, 0f, 0f,   // core front
            -7.35f, 23f, 13.5f, 11.3f, 46f, 1f, 0f, 0f,   // core back
            -9.5f, 23f, 7.5f, 7f, 46f, 11f, 0f, 0f,   // core side
            -5f, 2.5f, 7.5f, 2f, 5f, 11f, 0f, 0f,   // shelf
            -2.85f, 2.5f, 12.5f, 2.3f, 5f, 1f, 0f, 0f,   // shelf
            -4f, 44.5f, 7.5f, 4f, 3f, 11f, 0f, 0f,   // neck
            7.35f, 23f, 1f, 11.3f, 46f, 2f, 0f, 0f,   // core front
            7.35f, 23f, 13.5f, 11.3f, 46f, 1f, 0f, 0f,   // core back
            9.5f, 23f, 7.5f, 7f, 46f, 11f, 0f, 0f,   // core side
            5f, 2.5f, 7.5f, 2f, 5f, 11f, 0f, 0f,   // shelf
            2.85f, 2.5f, 12.5f, 2.3f, 5f, 1f, 0f, 0f,   // shelf
            4f, 44.5f, 7.5f, 4f, 3f, 11f, 0f, 0f,   // neck
            0f, 25.25f, 1f, 3.4f, 41.5f, 2f, 0f, 0f,   // core front
            0f, 25.25f, 13.5f, 3.4f, 41.5f, 1f, 0f, 0f,   // core back
            0f, 4.75f, 12.5f, 3.4f, 0.5f, 1f, 0f, 0f,   // shelf
            0f, 44.5f, 3.5f, 4f, 3f, 3f, 0f, 0f,   // neck
            0f, 44.5f, 12f, 4f, 3f, 2f, 0f, 0f,   // neck
            -3.9556f, 2.5f, 2.0444f, 2.8f, 5f, 1.2f, -135f, 0f,   // throat corner
            -3.9556f, 2.5f, 11.9556f, 2.8f, 5f, 1.2f, -45f, 0f,   // throat corner
            3.9556f, 2.5f, 2.0444f, 2.8f, 5f, 1.2f, 135f, 0f,   // throat corner
            3.9556f, 2.5f, 11.9556f, 2.8f, 5f, 1.2f, 45f, 0f,   // throat corner
            0f, 37.85f, 8f, 6f, 0.3f, 8f, 0f, 0f,   // grate
            -3.5f, 30.85f, 7.5f, 5f, 0.3f, 11f, 0f, 0f,   // grate
            1.75f, 23.85f, 7.5f, 8.5f, 0.3f, 11f, 0f, 0f,   // grate
            -3.75f, 16.85f, 7.5f, 4.5f, 0.3f, 11f, 0f, 0f,   // grate
            1.5f, 9.85f, 7.5f, 9f, 0.3f, 11f, 0f, 0f,   // grate
            -9.75f, 4.5f, -3.6f, 12.5f, 9f, 7.2f, 0f, 0f,   // tier
            9.75f, 4.5f, -3.6f, 12.5f, 9f, 7.2f, 0f, 0f,   // tier
            -9.5f, 9f, -2.7f, 12f, 18f, 5.4f, 0f, 0f,   // tier
            9.5f, 9f, -2.7f, 12f, 18f, 5.4f, 0f, 0f,   // tier
            -9.25f, 15f, -1.8f, 11.5f, 30f, 3.6f, 0f, 0f,   // tier
            9.25f, 15f, -1.8f, 11.5f, 30f, 3.6f, 0f, 0f,   // tier
            -9f, 21f, -0.9f, 11f, 42f, 1.8f, 0f, 0f,   // tier
            9f, 20.5f, -0.9f, 11f, 41f, 1.8f, 0f, 0f,   // tier
            0f, 28.75f, -2f, 7f, 2.5f, 3.4f, 0f, 0f,   // chock
            0f, 17f, -4.05f, 7f, 2f, 2.9f, 0f, 0f,   // chock
            9.402f, 49.5f, 9.9228f, 5.3128f, 7f, 8.2456f, 0f, 0f,   // cone
            -8.002f, 49.5f, 9.9228f, 5.3128f, 7f, 8.2456f, 0f, 0f,   // cone
            0.7f, 49.5f, 13.038f, 12.0912f, 7f, 2.0152f, 0f, 0f,   // cone
            -4.5956f, 49.5f, 11.4804f, 2.9312f, 7f, 1.5f, -45f, 0f,   // cone
            5.9956f, 49.5f, 11.4804f, 2.9312f, 7f, 1.5f, 45f, 0f,   // cone
            9.206f, 56.5f, 9.3684f, 4.3384f, 7f, 7.1368f, 0f, 0f,   // cone
            -5.006f, 56.5f, 9.3684f, 4.3384f, 7f, 7.1368f, 0f, 0f,   // cone
            2.1f, 55.5f, 12.114f, 9.8736f, 5f, 1.6456f, 0f, 0f,   // cone
            -2.0868f, 56.5f, 10.7412f, 2.3936f, 7f, 1.5f, -45f, 0f,   // cone
            6.2868f, 56.5f, 10.7412f, 2.3936f, 7f, 1.5f, 45f, 0f,   // cone
            -2.01f, 63.5f, 8.814f, 3.364f, 7f, 6.028f, 0f, 0f,   // cone
            3.5f, 62.5f, 11.19f, 7.656f, 5f, 1.276f, 0f, 0f,   // cone
            0.422f, 63.5f, 10.002f, 1.856f, 7f, 1.5f, -45f, 0f,   // cone
            0.986f, 70.5f, 8.2596f, 2.3896f, 7f, 4.9192f, 0f, 0f,   // cone
            2.9308f, 70.5f, 9.2628f, 1.3184f, 7f, 1.5f, -45f, 0f,   // cone
            12.7f, 46.55f, 2.9f, 0.6f, 1.1f, 5.8f, 0f, 0f,   // parapet
            -12.7f, 46.55f, 2.9f, 0.6f, 1.1f, 5.8f, 0f, 0f,   // parapet
            -11f, 6.5f, 30.5f, 4f, 13f, 33f, 0f, 0f,   // hall side
            11f, 6.5f, 30.5f, 4f, 13f, 33f, 0f, 0f,   // hall side
            0f, 11f, 30.5f, 18f, 4f, 33f, 0f, 0f,   // hall roof
            -5.35f, 4.5f, 21f, 7.3f, 9f, 1.2f, 0f, 0f,   // gate wall
            5.35f, 4.5f, 21f, 7.3f, 9f, 1.2f, 0f, 0f,   // gate wall
            0f, 7f, 21f, 3.4f, 4f, 1.2f, 0f, 0f,   // gate wall
            -5.35f, 4.5f, 29f, 7.3f, 9f, 1.2f, 0f, 0f,   // gate wall
            5.35f, 4.5f, 29f, 7.3f, 9f, 1.2f, 0f, 0f,   // gate wall
            0f, 7f, 29f, 3.4f, 4f, 1.2f, 0f, 0f,   // gate wall
            -5.35f, 4.5f, 37f, 7.3f, 9f, 1.2f, 0f, 0f,   // gate wall
            5.35f, 4.5f, 37f, 7.3f, 9f, 1.2f, 0f, 0f,   // gate wall
            0f, 7f, 37f, 3.4f, 4f, 1.2f, 0f, 0f,   // gate wall
            -5.35f, 4.5f, 45.5f, 7.3f, 9f, 3f, 0f, 0f,   // hall back
            5.35f, 4.5f, 45.5f, 7.3f, 9f, 3f, 0f, 0f,   // hall back
            0f, 10.5f, 45.5f, 3.4f, 11f, 3f, 0f, 0f,   // hall back
            15f, 6f, 60f, 4.5362f, 12f, 4f, 90f, 0f,   // breach wall
            14.4889f, 6f, 63.8823f, 4.5362f, 12f, 4f, 75f, 0f,   // breach wall
            12.9904f, 6f, 67.5f, 4.5362f, 12f, 4f, 60f, 0f,   // breach wall
            10.6066f, 6f, 70.6066f, 4.5362f, 12f, 4f, 45f, 0f,   // breach wall
            7.5f, 6f, 72.9904f, 4.5362f, 12f, 4f, 30f, 0f,   // breach wall
            -7.5f, 6f, 72.9904f, 4.5362f, 12f, 4f, -30f, 0f,   // breach wall
            -10.6066f, 6f, 70.6066f, 4.5362f, 12f, 4f, -45f, 0f,   // breach wall
            -12.9904f, 6f, 67.5f, 4.5362f, 12f, 4f, -60f, 0f,   // breach wall
            -14.4889f, 6f, 63.8823f, 4.5362f, 12f, 4f, -75f, 0f,   // breach wall
            -15f, 6f, 60f, 4.5362f, 12f, 4f, -90f, 0f,   // breach wall
            -14.4889f, 6f, 56.1177f, 4.5362f, 12f, 4f, -105f, 0f,   // breach wall
            -12.9904f, 6f, 52.5f, 4.5362f, 12f, 4f, -120f, 0f,   // breach wall
            -10.6066f, 6f, 49.3934f, 4.5362f, 12f, 4f, -135f, 0f,   // breach wall
            -7.5f, 6f, 47.0096f, 4.5362f, 12f, 4f, -150f, 0f,   // breach wall
            7.5f, 6f, 47.0096f, 4.5362f, 12f, 4f, -210f, 0f,   // breach wall
            10.6066f, 6f, 49.3934f, 4.5362f, 12f, 4f, -225f, 0f,   // breach wall
            12.9904f, 6f, 52.5f, 4.5362f, 12f, 4f, -240f, 0f,   // breach wall
            14.4889f, 6f, 56.1177f, 4.5362f, 12f, 4f, -255f, 0f,   // breach wall
            11.5f, 10.5f, 60f, 7.2946f, 3f, 4f, 90f, 0f,   // breach haunch
            9.9593f, 10.5f, 65.75f, 7.2946f, 3f, 4f, 60f, 0f,   // breach haunch
            5.75f, 10.5f, 69.9593f, 7.2946f, 3f, 4f, 30f, 0f,   // breach haunch
            0f, 10.5f, 71.5f, 7.2946f, 3f, 4f, 0f, 0f,   // breach haunch
            -5.75f, 10.5f, 69.9593f, 7.2946f, 3f, 4f, -30f, 0f,   // breach haunch
            -9.9593f, 10.5f, 65.75f, 7.2946f, 3f, 4f, -60f, 0f,   // breach haunch
            -11.5f, 10.5f, 60f, 7.2946f, 3f, 4f, -90f, 0f,   // breach haunch
            -9.9593f, 10.5f, 54.25f, 7.2946f, 3f, 4f, -120f, 0f,   // breach haunch
            -5.75f, 10.5f, 50.0407f, 7.2946f, 3f, 4f, -150f, 0f,   // breach haunch
            -0f, 10.5f, 48.5f, 7.2946f, 3f, 4f, -180f, 0f,   // breach haunch
            5.75f, 10.5f, 50.0407f, 7.2946f, 3f, 4f, -210f, 0f,   // breach haunch
            9.9593f, 10.5f, 54.25f, 7.2946f, 3f, 4f, -240f, 0f,   // breach haunch
            -2.45f, 6f, 46.6f, 1.5f, 12f, 1.2f, 0f, 0f,   // breach jamb
            -2.45f, 6f, 73.4f, 1.5f, 12f, 1.2f, 0f, 0f,   // breach jamb
            -4f, 6f, 46.75f, 1.6f, 12f, 1.5f, 0f, 0f,   // breach jamb
            -4f, 6f, 73.25f, 1.6f, 12f, 1.5f, 0f, 0f,   // breach jamb
            2.45f, 6f, 46.6f, 1.5f, 12f, 1.2f, 0f, 0f,   // breach jamb
            2.45f, 6f, 73.4f, 1.5f, 12f, 1.2f, 0f, 0f,   // breach jamb
            4f, 6f, 46.75f, 1.6f, 12f, 1.5f, 0f, 0f,   // breach jamb
            4f, 6f, 73.25f, 1.6f, 12f, 1.5f, 0f, 0f,   // breach jamb
            0f, 13.25f, 60f, 7.6833f, 2.5f, 28.6f, 90f, 0f,   // breach roof
            0f, 13.25f, 60f, 7.6833f, 2.5f, 28.6f, 60f, 0f,   // breach roof
            0f, 13.25f, 60f, 7.6833f, 2.5f, 28.6f, 30f, 0f,   // breach roof
            0f, 13.25f, 60f, 7.6833f, 2.5f, 28.6f, 0f, 0f,   // breach roof
            0f, 13.25f, 60f, 7.6833f, 2.5f, 28.6f, -30f, 0f,   // breach roof
            0f, 13.25f, 60f, 7.6833f, 2.5f, 28.6f, -60f, 0f,   // breach roof
            0f, 15.75f, 60f, 5.9149f, 2.5f, 22f, 90f, 0f,   // breach roof
            0f, 15.75f, 60f, 5.9149f, 2.5f, 22f, 60f, 0f,   // breach roof
            0f, 15.75f, 60f, 5.9149f, 2.5f, 22f, 30f, 0f,   // breach roof
            0f, 15.75f, 60f, 5.9149f, 2.5f, 22f, 0f, 0f,   // breach roof
            0f, 15.75f, 60f, 5.9149f, 2.5f, 22f, -30f, 0f,   // breach roof
            0f, 15.75f, 60f, 5.9149f, 2.5f, 22f, -60f, 0f,   // breach roof
            -3.85f, 8f, 75f, 4.3f, 16f, 4.2f, 0f, 0f,   // way
            3.85f, 8f, 75f, 4.3f, 16f, 4.2f, 0f, 0f,   // way
            0f, 10.5f, 75f, 3.4f, 11f, 4.2f, 0f, 0f,   // way
            17.25f, 8f, 92f, 5.1944f, 16f, 4.5f, 90f, 0f,   // guard wall
            16.6622f, 8f, 96.4646f, 5.1944f, 16f, 4.5f, 75f, 0f,   // guard wall
            14.9389f, 8f, 100.625f, 5.1944f, 16f, 4.5f, 60f, 0f,   // guard wall
            12.1976f, 8f, 104.1976f, 5.1944f, 16f, 4.5f, 45f, 0f,   // guard wall
            8.625f, 8f, 106.9389f, 5.1944f, 16f, 4.5f, 30f, 0f,   // guard wall
            -8.625f, 8f, 106.9389f, 5.1944f, 16f, 4.5f, -30f, 0f,   // guard wall
            -12.1976f, 8f, 104.1976f, 5.1944f, 16f, 4.5f, -45f, 0f,   // guard wall
            -14.9389f, 8f, 100.625f, 5.1944f, 16f, 4.5f, -60f, 0f,   // guard wall
            -16.6622f, 8f, 96.4646f, 5.1944f, 16f, 4.5f, -75f, 0f,   // guard wall
            -17.25f, 8f, 92f, 5.1944f, 16f, 4.5f, -90f, 0f,   // guard wall
            -16.6622f, 8f, 87.5354f, 5.1944f, 16f, 4.5f, -105f, 0f,   // guard wall
            -14.9389f, 8f, 83.375f, 5.1944f, 16f, 4.5f, -120f, 0f,   // guard wall
            -12.1976f, 8f, 79.8024f, 5.1944f, 16f, 4.5f, -135f, 0f,   // guard wall
            -8.625f, 8f, 77.0611f, 5.1944f, 16f, 4.5f, -150f, 0f,   // guard wall
            8.625f, 8f, 77.0611f, 5.1944f, 16f, 4.5f, -210f, 0f,   // guard wall
            12.1976f, 8f, 79.8024f, 5.1944f, 16f, 4.5f, -225f, 0f,   // guard wall
            14.9389f, 8f, 83.375f, 5.1944f, 16f, 4.5f, -240f, 0f,   // guard wall
            16.6622f, 8f, 87.5354f, 5.1944f, 16f, 4.5f, -255f, 0f,   // guard wall
            13.25f, 13.75f, 92f, 8.3664f, 4.5f, 4.5f, 90f, 0f,   // guard haunch
            11.4748f, 13.75f, 98.625f, 8.3664f, 4.5f, 4.5f, 60f, 0f,   // guard haunch
            6.625f, 13.75f, 103.4748f, 8.3664f, 4.5f, 4.5f, 30f, 0f,   // guard haunch
            0f, 13.75f, 105.25f, 8.3664f, 4.5f, 4.5f, 0f, 0f,   // guard haunch
            -6.625f, 13.75f, 103.4748f, 8.3664f, 4.5f, 4.5f, -30f, 0f,   // guard haunch
            -11.4748f, 13.75f, 98.625f, 8.3664f, 4.5f, 4.5f, -60f, 0f,   // guard haunch
            -13.25f, 13.75f, 92f, 8.3664f, 4.5f, 4.5f, -90f, 0f,   // guard haunch
            -11.4748f, 13.75f, 85.375f, 8.3664f, 4.5f, 4.5f, -120f, 0f,   // guard haunch
            -6.625f, 13.75f, 80.5252f, 8.3664f, 4.5f, 4.5f, -150f, 0f,   // guard haunch
            -0f, 13.75f, 78.75f, 8.3664f, 4.5f, 4.5f, -180f, 0f,   // guard haunch
            6.625f, 13.75f, 80.5252f, 8.3664f, 4.5f, 4.5f, -210f, 0f,   // guard haunch
            11.4748f, 13.75f, 85.375f, 8.3664f, 4.5f, 4.5f, -240f, 0f,   // guard haunch
            -2.55f, 8f, 76.625f, 1.7f, 16f, 1.25f, 0f, 0f,   // guard jamb
            -4.4f, 8f, 76.85f, 2f, 16f, 1.7f, 0f, 0f,   // guard jamb
            2.55f, 8f, 76.625f, 1.7f, 16f, 1.25f, 0f, 0f,   // guard jamb
            4.4f, 8f, 76.85f, 2f, 16f, 1.7f, 0f, 0f,   // guard jamb
            0f, 17.5f, 92f, 8.7016f, 3f, 32.4f, 90f, 0f,   // guard roof
            0f, 17.5f, 92f, 8.7016f, 3f, 32.4f, 60f, 0f,   // guard roof
            0f, 17.5f, 92f, 8.7016f, 3f, 32.4f, 30f, 0f,   // guard roof
            0f, 17.5f, 92f, 8.7016f, 3f, 32.4f, 0f, 0f,   // guard roof
            0f, 17.5f, 92f, 8.7016f, 3f, 32.4f, -30f, 0f,   // guard roof
            0f, 17.5f, 92f, 8.7016f, 3f, 32.4f, -60f, 0f,   // guard roof
            0f, 20.5f, 92f, 6.4508f, 3f, 24f, 90f, 0f,   // guard roof
            0f, 20.5f, 92f, 6.4508f, 3f, 24f, 60f, 0f,   // guard roof
            0f, 20.5f, 92f, 6.4508f, 3f, 24f, 30f, 0f,   // guard roof
            0f, 20.5f, 92f, 6.4508f, 3f, 24f, 0f, 0f,   // guard roof
            0f, 20.5f, 92f, 6.4508f, 3f, 24f, -30f, 0f,   // guard roof
            0f, 20.5f, 92f, 6.4508f, 3f, 24f, -60f, 0f,   // guard roof
            -4.65f, 10.5f, 107.5f, 5.9f, 21f, 1f, 0f, 0f,   // guard back
            4.65f, 10.5f, 107.5f, 5.9f, 21f, 1f, 0f, 0f,   // guard back
            0f, 14.25f, 107.5f, 3.4f, 13.5f, 1f, 0f, 0f,   // guard back
            0f, 1.5f, 107.5f, 3.4f, 3f, 1f, 0f, 0f,   // guard back
            0f, 0.15f, 104.25f, 6f, 0.3f, 5.5f, 0f, 0f,   // stair
            0f, 0.3f, 104.525f, 6f, 0.6f, 4.95f, 0f, 0f,   // stair
            0f, 0.45f, 104.8f, 6f, 0.9f, 4.4f, 0f, 0f,   // stair
            0f, 0.6f, 105.075f, 6f, 1.2f, 3.85f, 0f, 0f,   // stair
            0f, 0.75f, 105.35f, 6f, 1.5f, 3.3f, 0f, 0f,   // stair
            0f, 0.9f, 105.625f, 6f, 1.8f, 2.75f, 0f, 0f,   // stair
            0f, 1.05f, 105.9f, 6f, 2.1f, 2.2f, 0f, 0f,   // stair
            0f, 1.2f, 106.175f, 6f, 2.4f, 1.65f, 0f, 0f,   // stair
            0f, 1.35f, 106.45f, 6f, 2.7f, 1.1f, 0f, 0f,   // stair
            0f, 1.5f, 106.725f, 6f, 3f, 0.55f, 0f, 0f,   // stair
            1.75f, 1.5f, 113.25f, 17.5f, 3f, 10.5f, 0f, 0f,   // shrine foot
            -6f, 8f, 113.25f, 2f, 10f, 10.5f, 0f, 0f,   // shrine wall
            0f, 8f, 117.25f, 10f, 10f, 2.5f, 0f, 0f,   // shrine wall
            6f, 8f, 109.5f, 2f, 10f, 3f, 0f, 0f,   // shrine wall
            6f, 8f, 116.45f, 2f, 10f, 4.1f, 0f, 0f,   // shrine wall
            6f, 10f, 112.7f, 2f, 6f, 3.4f, 0f, 0f,   // shrine wall
            0f, 11.5f, 112f, 10f, 3f, 8f, 0f, 0f,   // shrine roof
            0f, 3.55f, 113.5f, 1.2f, 1.1f, 1.2f, 0f, 0f,   // pedestal
            2.05f, 3.8f, 113.5f, 1.4107f, 1.6f, 0.5f, 90f, 0f,   // crown
            1.7246f, 3.8f, 114.6083f, 1.4107f, 1.6f, 0.5f, 57.2727f, 0f,   // crown
            0.8516f, 3.8f, 115.3647f, 1.4107f, 1.6f, 0.5f, 24.5455f, 0f,   // crown
            -0.2917f, 3.8f, 115.5291f, 1.4107f, 1.6f, 0.5f, -8.1818f, 0f,   // crown
            -1.3425f, 3.8f, 115.0493f, 1.4107f, 1.6f, 0.5f, -40.9091f, 0f,   // crown
            -1.967f, 3.8f, 114.0776f, 1.4107f, 1.6f, 0.5f, -73.6364f, 0f,   // crown
            -1.967f, 3.8f, 112.9224f, 1.4107f, 1.6f, 0.5f, -106.3636f, 0f,   // crown
            1.7246f, 3.8f, 112.3917f, 1.4107f, 1.6f, 0.5f, -237.2727f, 0f,   // crown
            13.5f, 0.15f, 112.7f, 6f, 0.3f, 3.4f, 0f, 0f,   // slag stair
            13.2f, 0.3f, 112.7f, 5.4f, 0.6f, 3.4f, 0f, 0f,   // slag stair
            12.9f, 0.45f, 112.7f, 4.8f, 0.9f, 3.4f, 0f, 0f,   // slag stair
            12.6f, 0.6f, 112.7f, 4.2f, 1.2f, 3.4f, 0f, 0f,   // slag stair
            12.3f, 0.75f, 112.7f, 3.6f, 1.5f, 3.4f, 0f, 0f,   // slag stair
            12f, 0.9f, 112.7f, 3f, 1.8f, 3.4f, 0f, 0f,   // slag stair
            11.7f, 1.05f, 112.7f, 2.4f, 2.1f, 3.4f, 0f, 0f,   // slag stair
            11.4f, 1.2f, 112.7f, 1.8f, 2.4f, 3.4f, 0f, 0f,   // slag stair
            11.1f, 1.35f, 112.7f, 1.2f, 2.7f, 3.4f, 0f, 0f,   // slag stair
            10.8f, 1.5f, 112.7f, 0.6f, 3f, 3.4f, 0f, 0f,   // slag stair
            -19.5f, 0.616f, -11.5f, 2.75f, 1.232f, 2.75f, 20f, 0f,   // boulder
            18.5f, 0.504f, -12.5f, 2.25f, 1.008f, 2.25f, 50f, 0f,   // boulder
            -20.5f, 0.672f, 6f, 3f, 1.344f, 3f, 10f, 0f,   // boulder
            19.5f, 0.56f, 9f, 2.5f, 1.12f, 2.5f, 70f, 0f,   // boulder
            9.5f, 0.42f, -11.8f, 1.875f, 0.84f, 1.875f, 35f, 0f,   // boulder
            -12f, 0.392f, -13.5f, 1.75f, 0.784f, 1.75f, 80f, 0f,   // boulder
            -18.5f, 0.588f, 30f, 2.625f, 1.176f, 2.625f, 15f, 0f,   // boulder
            18.5f, 0.476f, 34f, 2.125f, 0.952f, 2.125f, 60f, 0f,   // boulder
            -19f, 0.616f, 108f, 2.75f, 1.232f, 2.75f, 30f, 0f,   // boulder
            20f, 0.448f, 103f, 2f, 0.896f, 2f, 5f, 0f,   // boulder
            3f, 0.392f, 119.8f, 1.75f, 0.784f, 1.75f, 45f, 0f,   // boulder
        };
        /// <summary>The five doors (gate, wheel, breach, guardian, shrine): middle (3) and size (3) when shut.</summary>
        public static readonly float[] DoorData =
        {
            0f, 2.25f, 0.85f, 3.4f, 4.5f, 0.9f,
            0f, 2.5f, 45.5f, 3.4f, 5f, 0.9f,
            0f, 2.5f, 75f, 3.4f, 5f, 0.9f,
            0f, 5.25f, 107.5f, 3.4f, 4.5f, 0.9f,
            6f, 5f, 112.7f, 0.9f, 4f, 3.4f,
        };
        /// <summary>Lights: place (3), range, strength, 1 when it throws shadows.</summary>
        public static readonly float[] LightData =
        {
            0f, 7f, -2.6f, 22f, 10f, 0f,
            0f, 2.6f, 7f, 16f, 16f, 0f,
            0f, 7.6f, 25f, 30f, 40f, 0f,
            0f, 5.6f, 60f, 28f, 70f, 0f,
            0f, 3.4f, 92f, 36f, 120f, 1f,
            0f, 6.4f, 113.5f, 13f, 14f, 0f,
        };
        /// <summary>Where he wakes: before the gate, at the end of the wheel hall, before the guardian door.</summary>
        public static readonly float[] LampData = { 0f, 0f, -4.5f, 0f, 0f, 41.5f, 0f, 0f, 75f };
        /// <summary>The way of the plan: place (3) and how he gets there (0 walk, 1 climb, 2 wall run, 3 drop, 4 through a door).</summary>
        public static readonly float[] RouteData =
        {
            0f, 0f, -16f, 0f,
            -8f, 0f, -7.75f, 0f,
            -8f, 9f, -6.3f, 1f,
            -11f, 9f, -5.95f, 0f,
            -11f, 18f, -4.5f, 1f,
            -6f, 18f, -4.15f, 0f,
            -6f, 30f, -2.7f, 1f,
            -10f, 30f, -2.35f, 0f,
            -10f, 42f, -0.9f, 1f,
            -4.2f, 42f, -0.6f, 0f,
            4.1f, 41f, -0.6f, 2f,
            8f, 41f, -0.55f, 0f,
            8f, 46f, 0.9f, 1f,
            8f, 46f, 2.6f, 0f,
            0f, 46f, 3.4f, 0f,
            0f, 46f, 4.4f, 0f,
            0f, 38f, 8f, 3f,
            -2.8f, 38f, 8f, 0f,
            -3.6f, 31f, 8f, 3f,
            -1.2f, 31f, 8f, 0f,
            -0.4f, 24f, 8f, 3f,
            -2.3f, 24f, 8f, 0f,
            -3.1f, 17f, 8f, 3f,
            -1.7f, 17f, 8f, 0f,
            -0.9f, 10f, 8f, 3f,
            -2.8f, 10f, 8f, 0f,
            -3.6f, 0f, 8f, 3f,
            0f, 0f, 9f, 0f,
            0f, 0f, 15.5f, 4f,
            0f, 0f, 19f, 0f,
            0f, 0f, 23f, 4f,
            0f, 0f, 31f, 4f,
            0f, 0f, 39.5f, 4f,
            0f, 0f, 49f, 4f,
            0f, 0f, 60f, 0f,
            0f, 0f, 71f, 0f,
            0f, 0f, 79f, 4f,
            0f, 0f, 92f, 0f,
            0f, 0f, 100.5f, 0f,
            0f, 3f, 107.2f, 0f,
            0f, 3f, 109.5f, 4f,
            0f, 3f, 112.2f, 0f,
            0f, 3f, 110.6f, 0f,
            3.6f, 3f, 110.6f, 0f,
            3.6f, 3f, 112.7f, 0f,
            8.6f, 3f, 112.7f, 4f,
            17.2f, 0f, 112.7f, 0f,
            19f, 0f, 112.7f, 0f,
        };
        /// <summary>The objects of the place in its own frame; the ids never change.</summary>
        public static ObjSpot[] Objects()
        {
            return new[]
            {
                new ObjSpot { Kind = ObjKind.ColdBrazier, Family = WarFamily.Ember, At = new Vector3(3.2f, 0f, -9.4f), Yaw = 180f, Id = 1001, Link = -1 },
                new ObjSpot { Kind = ObjKind.Stele, Family = WarFamily.Ember, At = new Vector3(-4.6f, 0f, -10.2f), Yaw = 180f, Id = 1002, Link = -1 },
                new ObjSpot { Kind = ObjKind.GlassDoor, Family = WarFamily.Ember, At = new Vector3(0f, 0f, 21f), Yaw = 0f, Id = 1003, Link = -1 },
                new ObjSpot { Kind = ObjKind.GlassDoor, Family = WarFamily.Ember, At = new Vector3(0f, 0f, 29f), Yaw = 0f, Id = 1004, Link = -1 },
                new ObjSpot { Kind = ObjKind.GlassDoor, Family = WarFamily.Ember, At = new Vector3(0f, 0f, 37f), Yaw = 0f, Id = 1005, Link = -1 },
                new ObjSpot { Kind = ObjKind.WheelLock, Family = WarFamily.Void, At = new Vector3(3.6f, 0f, 26.9f), Yaw = 180f, Id = 1006, Link = 1004 },
                new ObjSpot { Kind = ObjKind.ColdBrazier, Family = WarFamily.Ember, At = new Vector3(8.1f, 0f, 100.1f), Yaw = 225f, Id = 1007, Link = -1 },
                new ObjSpot { Kind = ObjKind.ColdBrazier, Family = WarFamily.Ember, At = new Vector3(-8.1f, 0f, 100.1f), Yaw = 135f, Id = 1008, Link = -1 },
                new ObjSpot { Kind = ObjKind.ColdBrazier, Family = WarFamily.Ember, At = new Vector3(-8.1f, 0f, 83.9f), Yaw = 45f, Id = 1009, Link = -1 },
                new ObjSpot { Kind = ObjKind.ColdBrazier, Family = WarFamily.Ember, At = new Vector3(8.1f, 0f, 83.9f), Yaw = 315f, Id = 1010, Link = -1 },
                new ObjSpot { Kind = ObjKind.Node, Family = WarFamily.Ember, At = new Vector3(7.2f, 0f, 16.6f), Yaw = -40f, Id = 1011, Link = -1 },
                new ObjSpot { Kind = ObjKind.EchoChest, Family = WarFamily.Ember, At = new Vector3(-5f, 5f, 9.6f), Yaw = 90f, Id = 1012, Link = -1 },
                new ObjSpot { Kind = ObjKind.WheelLock, Family = WarFamily.Glass, At = new Vector3(-5f, 5f, 5.4f), Yaw = 90f, Id = 1013, Link = 1012 },
                new ObjSpot { Kind = ObjKind.Breakable, Family = WarFamily.Ember, At = new Vector3(3f, 0f, 10.6f), Yaw = 0f, Id = 1014, Link = -1 },
                new ObjSpot { Kind = ObjKind.Breakable, Family = WarFamily.Ember, At = new Vector3(6.8f, 0f, 23.6f), Yaw = 0f, Id = 1015, Link = -1 },
                new ObjSpot { Kind = ObjKind.Breakable, Family = WarFamily.Ember, At = new Vector3(7.2f, 0f, 34.6f), Yaw = 0f, Id = 1016, Link = -1 },
                new ObjSpot { Kind = ObjKind.Breakable, Family = WarFamily.Ember, At = new Vector3(9.4f, 0f, 52.6f), Yaw = 0f, Id = 1017, Link = -1 },
                new ObjSpot { Kind = ObjKind.Breakable, Family = WarFamily.Ember, At = new Vector3(3.9f, 3f, 115f), Yaw = 0f, Id = 1018, Link = -1 },
                new ObjSpot { Kind = ObjKind.Breakable, Family = WarFamily.Ember, At = new Vector3(-9.6f, 0f, 66.2f), Yaw = 0f, Id = 1019, Link = -1 },
            };
        }
    }
}
