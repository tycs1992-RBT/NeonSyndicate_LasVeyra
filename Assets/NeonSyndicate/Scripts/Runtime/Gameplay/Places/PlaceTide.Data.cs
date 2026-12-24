// Made by tools/look/blender/place_tide.py. Do not change it by hand: change the script and run it again.
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The numbers of the Tidegrave in its own frame: origin at the head of the jetty on the rim of the pit, x across, y up, z goes in, metres.</summary>
    public static partial class PlaceTidePlan
    {
        /// <summary>Numbers kept for each solid box: middle (3), size (3), turn about the upright axis, tilt about its own x axis.</summary>
        public const int SolidStride = 8;
        public const float DoorHalf = 1.7f, PitRadius = 30f, PitFloor = -14f, PitZ = 30f, SlabTop = -2f, SlabSide = 5f, SlabThick = 0.6f;
        public const float WheelRadius = 12f, WheelFloor = -11f, WheelZ = 62f, BreachRadius = 13f, BreachFloor = -12.2f, GuardianRadius = 16f, GuardianFloor = -16f, StoneRadius = 8.5f, LiftSide = 3.3f;
        public const float RingTurn = 25f, RingOuter = 30f, RingInner = 22f, RingDepth = 5f, NaveFrom = 33f, NaveTo = 48f;
        /// <summary>Triangles of the near parts as they were made (the slabs and doors counted as often as they stand), and of the far shape.</summary>
        public const int NearTriangles = 52778, FarTriangles = 964;
        public static readonly Vector3 BreachCentre = new Vector3(0f, -12.2f, 90f);
        public static readonly Vector3 GuardianCentre = new Vector3(0f, -16f, 124f);
        public static readonly Vector3 GuardianSpawn = new Vector3(0f, -15.7f, 133f);
        public static readonly Vector3 ShrineSpot = new Vector3(0f, -14.85f, 145.5f);
        public static readonly Vector3 ShortCutEnd = new Vector3(12.5f, 0f, 145.5f);
        public static readonly Vector3 JettySpot = new Vector3(0f, -2f, -0.5f);
        public static readonly Vector3 GateOutside = new Vector3(0f, 0f, -8f);
        public static readonly Vector3 WellAt = new Vector3(0f, -10.6f, 62f);
        public static readonly Vector3 OculusAt = new Vector3(0f, 0.3f, 62f);
        public static readonly Vector3 BreakAt = new Vector3(14.3833f, 36.8435f, 23.293f);
        public static readonly Vector3 RingMiddle = new Vector3(0f, 15f, 30f);
        public static readonly Vector3 StillAt = new Vector3(3.6f, -10f, 52.8f);
        public static readonly Vector3 StonesFoot = new Vector3(13.8506f, 0f, 23.5414f);
        public static readonly Vector3 LiftFoot = new Vector3(7.3f, -15.7f, 145.5f);
        public static readonly Vector3 LiftHead = new Vector3(7.3f, 0f, 145.5f);
        public static readonly Vector3 LiftCall = new Vector3(3.6f, -16f, 145.5f);
        public static readonly Vector3 WallAt = new Vector3(2.2f, -2.7f, 21.5f);
        public static readonly Vector3 WheelCentre = new Vector3(0f, -11f, 62f);
        /// <summary>Every solid box that never moves (293).</summary>
        public static readonly float[] SolidData =
        {
            0f, -11f, -8.5f, 70f, 22f, 7f, 0f, 0f,   // apron
            -18.5f, -11f, -2.5f, 33f, 22f, 5f, 0f, 0f,   // apron
            18.5f, -11f, -2.5f, 33f, 22f, 5f, 0f, 0f,   // apron
            0f, -12f, -2.5f, 4f, 20f, 5f, 0f, 0f,   // jetty
            0f, -1.875f, -3f, 4f, 0.25f, 4f, 0f, 0f,   // jetty stair
            0f, -1.75f, -3.25f, 4f, 0.5f, 3.5f, 0f, 0f,   // jetty stair
            0f, -1.625f, -3.5f, 4f, 0.75f, 3f, 0f, 0f,   // jetty stair
            0f, -1.5f, -3.75f, 4f, 1f, 2.5f, 0f, 0f,   // jetty stair
            0f, -1.375f, -4f, 4f, 1.25f, 2f, 0f, 0f,   // jetty stair
            0f, -1.25f, -4.25f, 4f, 1.5f, 1.5f, 0f, 0f,   // jetty stair
            0f, -1.125f, -4.5f, 4f, 1.75f, 1f, 0f, 0f,   // jetty stair
            0f, -1f, -4.75f, 4f, 2f, 0.5f, 0f, 0f,   // jetty stair
            0f, -6.5566f, -21.1419f, 12f, 4f, 22.1416f, 180f, 25.4077f,   // ramp
            -25.1325f, -11f, 2f, 19.7349f, 22f, 4f, 0f, 0f,   // land
            25.1325f, -11f, 2f, 19.7349f, 22f, 4f, 0f, 0f,   // land
            -27.808f, -11f, 6f, 14.3839f, 22f, 4f, 0f, 0f,   // land
            27.808f, -11f, 6f, 14.3839f, 22f, 4f, 0f, 0f,   // land
            -29.5936f, -11f, 10f, 10.8128f, 22f, 4f, 0f, 0f,   // land
            29.5936f, -11f, 10f, 10.8128f, 22f, 4f, 0f, 0f,   // land
            -30.8512f, -11f, 14f, 8.2975f, 22f, 4f, 0f, 0f,   // land
            30.8512f, -11f, 14f, 8.2975f, 22f, 4f, 0f, 0f,   // land
            -31.7217f, -11f, 18f, 6.5567f, 22f, 4f, 0f, 0f,   // land
            31.7217f, -11f, 18f, 6.5567f, 22f, 4f, 0f, 0f,   // land
            -32.2735f, -11f, 22f, 5.453f, 22f, 4f, 0f, 0f,   // land
            32.2735f, -11f, 22f, 5.453f, 22f, 4f, 0f, 0f,   // land
            -32.5418f, -11f, 26f, 4.9164f, 22f, 4f, 0f, 0f,   // land
            32.5418f, -11f, 26f, 4.9164f, 22f, 4f, 0f, 0f,   // land
            -32.575f, -11f, 30f, 4.85f, 22f, 4f, 0f, 0f,   // land
            32.575f, -11f, 30f, 4.85f, 22f, 4f, 0f, 0f,   // land
            -32.5418f, -11f, 34f, 4.9164f, 22f, 4f, 0f, 0f,   // land
            32.5418f, -11f, 34f, 4.9164f, 22f, 4f, 0f, 0f,   // land
            -32.2735f, -11f, 38f, 5.453f, 22f, 4f, 0f, 0f,   // land
            32.2735f, -11f, 38f, 5.453f, 22f, 4f, 0f, 0f,   // land
            -31.7217f, -11f, 42f, 6.5567f, 22f, 4f, 0f, 0f,   // land
            31.7217f, -11f, 42f, 6.5567f, 22f, 4f, 0f, 0f,   // land
            -30.8512f, -11f, 46f, 8.2975f, 22f, 4f, 0f, 0f,   // land
            30.8512f, -11f, 46f, 8.2975f, 22f, 4f, 0f, 0f,   // land
            -29.5936f, -11f, 50f, 10.8128f, 22f, 4f, 0f, 0f,   // land
            29.5936f, -11f, 50f, 10.8128f, 22f, 4f, 0f, 0f,   // land
            -27.808f, -11f, 54f, 14.3839f, 22f, 4f, 0f, 0f,   // land
            27.808f, -11f, 54f, 14.3839f, 22f, 4f, 0f, 0f,   // land
            -25.1325f, -11f, 58f, 19.7349f, 22f, 4f, 0f, 0f,   // land
            25.1325f, -11f, 58f, 19.7349f, 22f, 4f, 0f, 0f,   // land
            32.5f, -11f, 30f, 6.9544f, 22f, 5f, 90f, 0f,   // pit wall
            31.8755f, -11f, 36.3404f, 6.9544f, 22f, 5f, 78.75f, 0f,   // pit wall
            30.0261f, -11f, 42.4372f, 6.9544f, 22f, 5f, 67.5f, 0f,   // pit wall
            27.0228f, -11f, 48.056f, 6.9544f, 22f, 5f, 56.25f, 0f,   // pit wall
            22.981f, -11f, 52.981f, 6.9544f, 22f, 5f, 45f, 0f,   // pit wall
            18.056f, -11f, 57.0228f, 6.9544f, 22f, 5f, 33.75f, 0f,   // pit wall
            -18.056f, -11f, 57.0228f, 6.9544f, 22f, 5f, -33.75f, 0f,   // pit wall
            -22.981f, -11f, 52.981f, 6.9544f, 22f, 5f, -45f, 0f,   // pit wall
            -27.0228f, -11f, 48.056f, 6.9544f, 22f, 5f, -56.25f, 0f,   // pit wall
            -30.0261f, -11f, 42.4372f, 6.9544f, 22f, 5f, -67.5f, 0f,   // pit wall
            -31.8755f, -11f, 36.3404f, 6.9544f, 22f, 5f, -78.75f, 0f,   // pit wall
            -32.5f, -11f, 30f, 6.9544f, 22f, 5f, -90f, 0f,   // pit wall
            -31.8755f, -11f, 23.6596f, 6.9544f, 22f, 5f, -101.25f, 0f,   // pit wall
            -30.0261f, -11f, 17.5628f, 6.9544f, 22f, 5f, -112.5f, 0f,   // pit wall
            -27.0228f, -11f, 11.944f, 6.9544f, 22f, 5f, -123.75f, 0f,   // pit wall
            -22.981f, -11f, 7.019f, 6.9544f, 22f, 5f, -135f, 0f,   // pit wall
            -18.056f, -11f, 2.9772f, 6.9544f, 22f, 5f, -146.25f, 0f,   // pit wall
            -12.4372f, -11f, -0.0261f, 6.9544f, 22f, 5f, -157.5f, 0f,   // pit wall
            -6.3404f, -11f, -1.8755f, 6.9544f, 22f, 5f, -168.75f, 0f,   // pit wall
            6.3404f, -11f, -1.8755f, 6.9544f, 22f, 5f, -191.25f, 0f,   // pit wall
            12.4372f, -11f, -0.0261f, 6.9544f, 22f, 5f, -202.5f, 0f,   // pit wall
            18.056f, -11f, 2.9772f, 6.9544f, 22f, 5f, -213.75f, 0f,   // pit wall
            22.981f, -11f, 7.019f, 6.9544f, 22f, 5f, -225f, 0f,   // pit wall
            27.0228f, -11f, 11.944f, 6.9544f, 22f, 5f, -236.25f, 0f,   // pit wall
            30.0261f, -11f, 17.5628f, 6.9544f, 22f, 5f, -247.5f, 0f,   // pit wall
            31.8755f, -11f, 23.6596f, 6.9544f, 22f, 5f, -258.75f, 0f,   // pit wall
            0f, -15.5f, 30f, 62f, 3f, 62f, 0f, 0f,   // pit floor
            0f, -12f, 32.1f, 10f, 20f, 2.2f, 0f, 0f,   // island
            0f, -12f, 33.75f, 9f, 20f, 1.5f, 0f, 0f,   // nave foot
            0f, -16.5f, 40.5f, 9f, 11f, 15f, 0f, 0f,   // nave foot
            -3.1f, 0.5f, 33.5f, 2.8f, 5f, 1f, 0f, 0f,   // gate wall
            3.1f, 0.5f, 33.5f, 2.8f, 5f, 1f, 0f, 0f,   // gate wall
            0f, 2.75f, 33.5f, 3.4f, 0.5f, 1f, 0f, 0f,   // gate wall
            -3.25f, -6.5f, 41f, 2.5f, 19f, 14f, 0f, 0f,   // nave wall
            3.25f, -6.5f, 41f, 2.5f, 19f, 14f, 0f, 0f,   // nave wall
            0f, -10.85f, 41.25f, 4f, 0.3f, 13.5f, 0f, 0f,   // stair
            0f, -10.7f, 41.025f, 4f, 0.6f, 13.05f, 0f, 0f,   // stair
            0f, -10.55f, 40.8f, 4f, 0.9f, 12.6f, 0f, 0f,   // stair
            0f, -10.4f, 40.575f, 4f, 1.2f, 12.15f, 0f, 0f,   // stair
            0f, -10.25f, 40.35f, 4f, 1.5f, 11.7f, 0f, 0f,   // stair
            0f, -10.1f, 40.125f, 4f, 1.8f, 11.25f, 0f, 0f,   // stair
            0f, -9.95f, 39.9f, 4f, 2.1f, 10.8f, 0f, 0f,   // stair
            0f, -9.8f, 39.675f, 4f, 2.4f, 10.35f, 0f, 0f,   // stair
            0f, -9.65f, 39.45f, 4f, 2.7f, 9.9f, 0f, 0f,   // stair
            0f, -9.5f, 39.225f, 4f, 3f, 9.45f, 0f, 0f,   // stair
            0f, -9.35f, 39f, 4f, 3.3f, 9f, 0f, 0f,   // stair
            0f, -9.2f, 38.775f, 4f, 3.6f, 8.55f, 0f, 0f,   // stair
            0f, -9.05f, 38.55f, 4f, 3.9f, 8.1f, 0f, 0f,   // stair
            0f, -8.9f, 38.325f, 4f, 4.2f, 7.65f, 0f, 0f,   // stair
            0f, -8.75f, 38.1f, 4f, 4.5f, 7.2f, 0f, 0f,   // stair
            0f, -8.6f, 37.875f, 4f, 4.8f, 6.75f, 0f, 0f,   // stair
            0f, -8.45f, 37.65f, 4f, 5.1f, 6.3f, 0f, 0f,   // stair
            0f, -8.3f, 37.425f, 4f, 5.4f, 5.85f, 0f, 0f,   // stair
            0f, -8.15f, 37.2f, 4f, 5.7f, 5.4f, 0f, 0f,   // stair
            0f, -8f, 36.975f, 4f, 6f, 4.95f, 0f, 0f,   // stair
            0f, -7.85f, 36.75f, 4f, 6.3f, 4.5f, 0f, 0f,   // stair
            0f, -7.7f, 36.525f, 4f, 6.6f, 4.05f, 0f, 0f,   // stair
            0f, -7.55f, 36.3f, 4f, 6.9f, 3.6f, 0f, 0f,   // stair
            0f, -7.4f, 36.075f, 4f, 7.2f, 3.15f, 0f, 0f,   // stair
            0f, -7.25f, 35.85f, 4f, 7.5f, 2.7f, 0f, 0f,   // stair
            0f, -7.1f, 35.625f, 4f, 7.8f, 2.25f, 0f, 0f,   // stair
            0f, -6.95f, 35.4f, 4f, 8.1f, 1.8f, 0f, 0f,   // stair
            0f, -6.8f, 35.175f, 4f, 8.4f, 1.35f, 0f, 0f,   // stair
            0f, -6.65f, 34.95f, 4f, 8.7f, 0.9f, 0f, 0f,   // stair
            0f, -6.5f, 34.725f, 4f, 9f, 0.45f, 0f, 0f,   // stair
            0f, 2.65f, 35.6f, 4f, 0.7f, 3.2f, 0f, 0f,   // nave roof
            0f, 1.65f, 39f, 4f, 2.7f, 3.6f, 0f, 0f,   // nave roof
            0f, 0.45f, 42.6f, 4f, 5.1f, 3.6f, 0f, 0f,   // nave roof
            0f, -0.75f, 46.2f, 4f, 7.5f, 3.6f, 0f, 0f,   // nave roof
            2.2f, -12.35f, 21.5f, 1.7f, 19.3f, 6.4f, 0f, 0f,   // pier
            13.5f, -8f, 62f, 4.0096f, 16f, 3f, 90f, 0f,   // wheel
            13.04f, -8f, 65.4941f, 4.0096f, 16f, 3f, 75f, 0f,   // wheel
            11.6913f, -8f, 68.75f, 4.0096f, 16f, 3f, 60f, 0f,   // wheel
            9.5459f, -8f, 71.5459f, 4.0096f, 16f, 3f, 45f, 0f,   // wheel
            6.75f, -8f, 73.6913f, 4.0096f, 16f, 3f, 30f, 0f,   // wheel
            -6.75f, -8f, 73.6913f, 4.0096f, 16f, 3f, -30f, 0f,   // wheel
            -9.5459f, -8f, 71.5459f, 4.0096f, 16f, 3f, -45f, 0f,   // wheel
            -11.6913f, -8f, 68.75f, 4.0096f, 16f, 3f, -60f, 0f,   // wheel
            -13.04f, -8f, 65.4941f, 4.0096f, 16f, 3f, -75f, 0f,   // wheel
            -13.5f, -8f, 62f, 4.0096f, 16f, 3f, -90f, 0f,   // wheel
            -13.04f, -8f, 58.5059f, 4.0096f, 16f, 3f, -105f, 0f,   // wheel
            -11.6913f, -8f, 55.25f, 4.0096f, 16f, 3f, -120f, 0f,   // wheel
            -9.5459f, -8f, 52.4541f, 4.0096f, 16f, 3f, -135f, 0f,   // wheel
            -6.75f, -8f, 50.3087f, 4.0096f, 16f, 3f, -150f, 0f,   // wheel
            6.75f, -8f, 50.3087f, 4.0096f, 16f, 3f, -210f, 0f,   // wheel
            9.5459f, -8f, 52.4541f, 4.0096f, 16f, 3f, -225f, 0f,   // wheel
            11.6913f, -8f, 55.25f, 4.0096f, 16f, 3f, -240f, 0f,   // wheel
            13.04f, -8f, 58.5059f, 4.0096f, 16f, 3f, -255f, 0f,   // wheel
            -2.45f, -8f, 49.0605f, 1.5f, 16f, 2.121f, 0f, 0f,   // wheel jamb
            -3.95f, -8f, 49.2173f, 1.5f, 16f, 2.4345f, 0f, 0f,   // wheel jamb
            -5.3475f, -8f, 49.4794f, 1.295f, 16f, 2.9587f, 0f, 0f,   // wheel jamb
            2.45f, -8f, 49.0605f, 1.5f, 16f, 2.121f, 0f, 0f,   // wheel jamb
            3.95f, -8f, 49.2173f, 1.5f, 16f, 2.4345f, 0f, 0f,   // wheel jamb
            5.3475f, -8f, 49.4794f, 1.295f, 16f, 2.9587f, 0f, 0f,   // wheel jamb
            0f, -3f, 49.075f, 3.4f, 6f, 2.15f, 0f, 0f,   // wheel lintel
            -2.45f, -8f, 74.6895f, 1.5f, 16f, 1.621f, 0f, 0f,   // wheel jamb
            -3.95f, -8f, 74.5327f, 1.5f, 16f, 1.9345f, 0f, 0f,   // wheel jamb
            -5.3475f, -8f, 74.2706f, 1.295f, 16f, 2.4587f, 0f, 0f,   // wheel jamb
            2.45f, -8f, 74.6895f, 1.5f, 16f, 1.621f, 0f, 0f,   // wheel jamb
            3.95f, -8f, 74.5327f, 1.5f, 16f, 1.9345f, 0f, 0f,   // wheel jamb
            5.3475f, -8f, 74.2706f, 1.295f, 16f, 2.4587f, 0f, 0f,   // wheel jamb
            0f, -3f, 74.675f, 3.4f, 6f, 1.65f, 0f, 0f,   // wheel lintel
            0f, -13.5f, 60.75f, 30f, 5f, 27.5f, 0f, 0f,   // wheel floor
            0f, -1f, 62f, 8.1657f, 2f, 30.4f, 90f, 0f,   // drum cap
            0f, -1f, 62f, 8.1657f, 2f, 30.4f, 60f, 0f,   // drum cap
            0f, -1f, 62f, 8.1657f, 2f, 30.4f, 30f, 0f,   // drum cap
            0f, -1f, 62f, 8.1657f, 2f, 30.4f, 0f, 0f,   // drum cap
            0f, -1f, 62f, 8.1657f, 2f, 30.4f, -30f, 0f,   // drum cap
            0f, -1f, 62f, 8.1657f, 2f, 30.4f, -60f, 0f,   // drum cap
            0f, -10.825f, 62f, 1.4133f, 0.35f, 5.2f, 90f, 0f,   // basin
            0f, -10.825f, 62f, 1.4133f, 0.35f, 5.2f, 60f, 0f,   // basin
            0f, -10.825f, 62f, 1.4133f, 0.35f, 5.2f, 30f, 0f,   // basin
            0f, -10.825f, 62f, 1.4133f, 0.35f, 5.2f, 0f, 0f,   // basin
            0f, -10.825f, 62f, 1.4133f, 0.35f, 5.2f, -30f, 0f,   // basin
            0f, -10.825f, 62f, 1.4133f, 0.35f, 5.2f, -60f, 0f,   // basin
            -6.0104f, -9.5f, 55.9896f, 1.3f, 3f, 1.3f, 45f, 0f,   // tide stone
            6.0104f, -9.5f, 55.9896f, 1.3f, 3f, 1.3f, 45f, 0f,   // tide stone
            6.0104f, -9.5f, 68.0104f, 1.3f, 3f, 1.3f, 45f, 0f,   // tide stone
            -6.0104f, -9.5f, 68.0104f, 1.3f, 3f, 1.3f, 45f, 0f,   // tide stone
            3.6f, -10.5f, 52.8f, 0.9f, 1f, 0.9f, 0f, 0f,   // still stone
            0f, -12.05f, 75.5f, 3.4f, 0.3f, 2f, 0f, 0f,   // steps
            0f, -11.9f, 75.25f, 3.4f, 0.6f, 1.5f, 0f, 0f,   // steps
            0f, -11.75f, 75f, 3.4f, 0.9f, 1f, 0f, 0f,   // steps
            0f, -11.6f, 74.75f, 3.4f, 1.2f, 0.5f, 0f, 0f,   // steps
            14.5f, -8.1f, 90f, 4.2729f, 12.2f, 3f, 90f, 0f,   // breach
            14.0059f, -8.1f, 93.7529f, 4.2729f, 12.2f, 3f, 75f, 0f,   // breach
            12.5574f, -8.1f, 97.25f, 4.2729f, 12.2f, 3f, 60f, 0f,   // breach
            10.253f, -8.1f, 100.253f, 4.2729f, 12.2f, 3f, 45f, 0f,   // breach
            7.25f, -8.1f, 102.5574f, 4.2729f, 12.2f, 3f, 30f, 0f,   // breach
            -7.25f, -8.1f, 102.5574f, 4.2729f, 12.2f, 3f, -30f, 0f,   // breach
            -10.253f, -8.1f, 100.253f, 4.2729f, 12.2f, 3f, -45f, 0f,   // breach
            -12.5574f, -8.1f, 97.25f, 4.2729f, 12.2f, 3f, -60f, 0f,   // breach
            -14.0059f, -8.1f, 93.7529f, 4.2729f, 12.2f, 3f, -75f, 0f,   // breach
            -14.5f, -8.1f, 90f, 4.2729f, 12.2f, 3f, -90f, 0f,   // breach
            -14.0059f, -8.1f, 86.2471f, 4.2729f, 12.2f, 3f, -105f, 0f,   // breach
            -12.5574f, -8.1f, 82.75f, 4.2729f, 12.2f, 3f, -120f, 0f,   // breach
            -10.253f, -8.1f, 79.747f, 4.2729f, 12.2f, 3f, -135f, 0f,   // breach
            -7.25f, -8.1f, 77.4426f, 4.2729f, 12.2f, 3f, -150f, 0f,   // breach
            7.25f, -8.1f, 77.4426f, 4.2729f, 12.2f, 3f, -210f, 0f,   // breach
            10.253f, -8.1f, 79.747f, 4.2729f, 12.2f, 3f, -225f, 0f,   // breach
            12.5574f, -8.1f, 82.75f, 4.2729f, 12.2f, 3f, -240f, 0f,   // breach
            14.0059f, -8.1f, 86.2471f, 4.2729f, 12.2f, 3f, -255f, 0f,   // breach
            -2.45f, -8.1f, 76.3058f, 1.5f, 12.2f, 1.6116f, 0f, 0f,   // breach jamb
            -3.95f, -8.1f, 76.45f, 1.5f, 12.2f, 1.9f, 0f, 0f,   // breach jamb
            -5.539f, -8.1f, 76.6897f, 1.678f, 12.2f, 2.3794f, 0f, 0f,   // breach jamb
            2.45f, -8.1f, 76.3058f, 1.5f, 12.2f, 1.6116f, 0f, 0f,   // breach jamb
            3.95f, -8.1f, 76.45f, 1.5f, 12.2f, 1.9f, 0f, 0f,   // breach jamb
            5.539f, -8.1f, 76.6897f, 1.678f, 12.2f, 2.3794f, 0f, 0f,   // breach jamb
            0f, -4f, 76.325f, 3.4f, 4f, 1.65f, 0f, 0f,   // breach lintel
            -2.45f, -8.1f, 104.1942f, 1.5f, 12.2f, 2.6116f, 0f, 0f,   // breach jamb
            -3.95f, -8.1f, 104.05f, 1.5f, 12.2f, 2.9f, 0f, 0f,   // breach jamb
            -5.539f, -8.1f, 103.8103f, 1.678f, 12.2f, 3.3794f, 0f, 0f,   // breach jamb
            2.45f, -8.1f, 104.1942f, 1.5f, 12.2f, 2.6116f, 0f, 0f,   // breach jamb
            3.95f, -8.1f, 104.05f, 1.5f, 12.2f, 2.9f, 0f, 0f,   // breach jamb
            5.539f, -8.1f, 103.8103f, 1.678f, 12.2f, 3.3794f, 0f, 0f,   // breach jamb
            0f, -4.6f, 104.175f, 3.4f, 5.2f, 2.65f, 0f, 0f,   // breach lintel
            0f, -14.1f, 89.35f, 33f, 3.8f, 29.7f, 0f, 0f,   // breach floor
            0f, -15.8538f, 106.8f, 3.4f, 0.2923f, 5.2f, 0f, 0f,   // guardian stair
            0f, -15.7077f, 106.6f, 3.4f, 0.5846f, 4.8f, 0f, 0f,   // guardian stair
            0f, -15.5615f, 106.4f, 3.4f, 0.8769f, 4.4f, 0f, 0f,   // guardian stair
            0f, -15.4154f, 106.2f, 3.4f, 1.1692f, 4f, 0f, 0f,   // guardian stair
            0f, -15.2692f, 106f, 3.4f, 1.4615f, 3.6f, 0f, 0f,   // guardian stair
            0f, -15.1231f, 105.8f, 3.4f, 1.7538f, 3.2f, 0f, 0f,   // guardian stair
            0f, -14.9769f, 105.6f, 3.4f, 2.0462f, 2.8f, 0f, 0f,   // guardian stair
            0f, -14.8308f, 105.4f, 3.4f, 2.3385f, 2.4f, 0f, 0f,   // guardian stair
            0f, -14.6846f, 105.2f, 3.4f, 2.6308f, 2f, 0f, 0f,   // guardian stair
            0f, -14.5385f, 105f, 3.4f, 2.9231f, 1.6f, 0f, 0f,   // guardian stair
            0f, -14.3923f, 104.8f, 3.4f, 3.2154f, 1.2f, 0f, 0f,   // guardian stair
            0f, -14.2462f, 104.6f, 3.4f, 3.5077f, 0.8f, 0f, 0f,   // guardian stair
            0f, -14.1f, 104.4f, 3.4f, 3.8f, 0.4f, 0f, 0f,   // guardian stair
            17.75f, -9f, 124f, 5.1944f, 14f, 3.5f, 90f, 0f,   // guardian
            17.1452f, -9f, 128.594f, 5.1944f, 14f, 3.5f, 75f, 0f,   // guardian
            15.372f, -9f, 132.875f, 5.1944f, 14f, 3.5f, 60f, 0f,   // guardian
            12.5511f, -9f, 136.5511f, 5.1944f, 14f, 3.5f, 45f, 0f,   // guardian
            8.875f, -9f, 139.372f, 5.1944f, 14f, 3.5f, 30f, 0f,   // guardian
            -8.875f, -9f, 139.372f, 5.1944f, 14f, 3.5f, -30f, 0f,   // guardian
            -12.5511f, -9f, 136.5511f, 5.1944f, 14f, 3.5f, -45f, 0f,   // guardian
            -15.372f, -9f, 132.875f, 5.1944f, 14f, 3.5f, -60f, 0f,   // guardian
            -17.1452f, -9f, 128.594f, 5.1944f, 14f, 3.5f, -75f, 0f,   // guardian
            -17.75f, -9f, 124f, 5.1944f, 14f, 3.5f, -90f, 0f,   // guardian
            -17.1452f, -9f, 119.406f, 5.1944f, 14f, 3.5f, -105f, 0f,   // guardian
            -15.372f, -9f, 115.125f, 5.1944f, 14f, 3.5f, -120f, 0f,   // guardian
            -12.5511f, -9f, 111.4489f, 5.1944f, 14f, 3.5f, -135f, 0f,   // guardian
            -8.875f, -9f, 108.628f, 5.1944f, 14f, 3.5f, -150f, 0f,   // guardian
            8.875f, -9f, 108.628f, 5.1944f, 14f, 3.5f, -210f, 0f,   // guardian
            12.5511f, -9f, 111.4489f, 5.1944f, 14f, 3.5f, -225f, 0f,   // guardian
            15.372f, -9f, 115.125f, 5.1944f, 14f, 3.5f, -240f, 0f,   // guardian
            17.1452f, -9f, 119.406f, 5.1944f, 14f, 3.5f, -255f, 0f,   // guardian
            -2.45f, -9f, 106.7953f, 1.5f, 14f, 2.5906f, 0f, 0f,   // guardian jamb
            -3.95f, -9f, 106.9116f, 1.5f, 14f, 2.8233f, 0f, 0f,   // guardian jamb
            -6.2093f, -9f, 107.1029f, 3.0185f, 14f, 3.2059f, 0f, 0f,   // guardian jamb
            2.45f, -9f, 106.7953f, 1.5f, 14f, 2.5906f, 0f, 0f,   // guardian jamb
            3.95f, -9f, 106.9116f, 1.5f, 14f, 2.8233f, 0f, 0f,   // guardian jamb
            6.2093f, -9f, 107.1029f, 3.0185f, 14f, 3.2059f, 0f, 0f,   // guardian jamb
            0f, -4.6f, 106.825f, 3.4f, 5.2f, 2.65f, 0f, 0f,   // guardian lintel
            -2.45f, -9f, 140.7047f, 1.5f, 14f, 1.5906f, 0f, 0f,   // guardian jamb
            -3.95f, -9f, 140.5884f, 1.5f, 14f, 1.8233f, 0f, 0f,   // guardian jamb
            -6.2093f, -9f, 140.3971f, 3.0185f, 14f, 2.2059f, 0f, 0f,   // guardian jamb
            2.45f, -9f, 140.7047f, 1.5f, 14f, 1.5906f, 0f, 0f,   // guardian jamb
            3.95f, -9f, 140.5884f, 1.5f, 14f, 1.8233f, 0f, 0f,   // guardian jamb
            6.2093f, -9f, 140.3971f, 3.0185f, 14f, 2.2059f, 0f, 0f,   // guardian jamb
            0f, -6.5f, 140.675f, 3.4f, 9f, 1.65f, 0f, 0f,   // guardian lintel
            0f, -17f, 128.6f, 39f, 2f, 48.8f, 0f, 0f,   // guardian floor
            0f, -15.85f, 133f, 1.8956f, 0.3f, 7f, 90f, 0f,   // dais
            0f, -15.85f, 133f, 1.8956f, 0.3f, 7f, 60f, 0f,   // dais
            0f, -15.85f, 133f, 1.8956f, 0.3f, 7f, 30f, 0f,   // dais
            0f, -15.85f, 133f, 1.8956f, 0.3f, 7f, 0f, 0f,   // dais
            0f, -15.85f, 133f, 1.8956f, 0.3f, 7f, -30f, 0f,   // dais
            0f, -15.85f, 133f, 1.8956f, 0.3f, 7f, -60f, 0f,   // dais
            13.2f, -9f, 124f, 1.7f, 14f, 1.7f, 0f, 0f,   // pillar
            6.6f, -9f, 135.4315f, 1.7f, 14f, 1.7f, 60f, 0f,   // pillar
            -6.6f, -9f, 135.4315f, 1.7f, 14f, 1.7f, 120f, 0f,   // pillar
            -13.2f, -9f, 124f, 1.7f, 14f, 1.7f, 180f, 0f,   // pillar
            -6.6f, -9f, 112.5685f, 1.7f, 14f, 1.7f, 240f, 0f,   // pillar
            6.6f, -9f, 112.5685f, 1.7f, 14f, 1.7f, 300f, 0f,   // pillar
            -6f, -9f, 146.5f, 2f, 14f, 10f, 0f, 0f,   // shrine wall
            6f, -9f, 142.65f, 2f, 14f, 2.3f, 0f, 0f,   // shrine wall
            6f, -9f, 149.35f, 2f, 14f, 4.3f, 0f, 0f,   // shrine wall
            5.3f, -7f, 145.5f, 0.6f, 10f, 3.4f, 0f, 0f,   // shrine wall
            0f, -9f, 150.5f, 14f, 14f, 2f, 0f, 0f,   // shrine wall
            0f, -5.5f, 145.5f, 10f, 7f, 8f, 0f, 0f,   // shrine roof
            0f, -15.45f, 145.5f, 1.2f, 1.1f, 1.2f, 0f, 0f,   // pedestal
            10f, -8f, 145.5f, 2f, 16f, 5f, 0f, 0f,   // shaft
            7.3f, -8f, 143.4f, 3.4f, 16f, 0.8f, 0f, 0f,   // shaft
            7.3f, -8f, 147.6f, 3.4f, 16f, 0.8f, 0f, 0f,   // shaft
            0f, -1f, 101.9f, 70f, 2f, 83.8f, 0f, 0f,   // cap
            0f, -1f, 150.1f, 70f, 2f, 5.8f, 0f, 0f,   // cap
            -14.7f, -1f, 145.5f, 40.6f, 2f, 3.4f, 0f, 0f,   // cap
            22f, -1f, 145.5f, 26f, 2f, 3.4f, 0f, 0f,   // cap
            -27.5f, -12f, 106.5f, 15f, 20f, 93f, 0f, 0f,   // side
            27.5f, -12f, 106.5f, 15f, 20f, 93f, 0f, 0f,   // side
            0f, -12f, 152.25f, 40f, 20f, 1.5f, 0f, 0f,   // side
            23.2739f, 19.0673f, 19.1472f, 5f, 8f, 8.436f, 115f, -99f,   // ring
            20.9957f, 26.8038f, 20.2096f, 5f, 8f, 8.436f, 115f, -117f,   // ring
            3.6862f, 40.6799f, 28.2811f, 5f, 8f, 8.436f, 115f, -171f,   // ring
            -3.6862f, 40.6799f, 31.7189f, 5f, 8f, 8.436f, 115f, 171f,   // ring
            -10.6978f, 38.1662f, 34.9885f, 5f, 8f, 8.436f, 115f, 153f,   // ring
            -16.6623f, 33.3848f, 37.7697f, 5f, 8f, 8.436f, 115f, 135f,   // ring
            -20.9957f, 26.8038f, 39.7904f, 5f, 8f, 8.436f, 115f, 117f,   // ring
            -23.2739f, 19.0673f, 40.8528f, 5f, 8f, 8.436f, 115f, 99f,   // ring
            -23.2739f, 10.9327f, 40.8528f, 5f, 8f, 8.436f, 115f, 81f,   // ring
            -20.9957f, 3.1962f, 39.7904f, 5f, 8f, 8.436f, 115f, 63f,   // ring
            -16.6623f, -3.3848f, 37.7697f, 5f, 8f, 8.436f, 115f, 45f,   // ring
            -10.6978f, -8.1662f, 34.9885f, 5f, 8f, 8.436f, 115f, 27f,   // ring
            -3.6862f, -10.6799f, 31.7189f, 5f, 8f, 8.436f, 115f, 9f,   // ring
            3.6862f, -10.6799f, 28.2811f, 5f, 8f, 8.436f, 115f, -9f,   // ring
            10.6978f, -8.1662f, 25.0115f, 5f, 8f, 8.436f, 115f, -27f,   // ring
            16.6623f, -3.3848f, 22.2303f, 5f, 8f, 8.436f, 115f, -45f,   // ring
            20.9957f, 3.1962f, 20.2096f, 5f, 8f, 8.436f, 115f, -63f,   // ring
            23.2739f, 10.9327f, 19.1472f, 5f, 8f, 8.436f, 115f, -81f,   // ring
        };
        /// <summary>The five doors (gate, wheel exit, breach exit, shrine door, lift grille): middle (3) and size (3) when shut.</summary>
        public static readonly float[] DoorData =
        {
            0f, 0.25f, 33.5f, 3.4f, 4.5f, 0.9f,
            0f, -8.5f, 73.4f, 4f, 5f, 1.6f,
            0f, -9.7f, 103.6f, 3.4f, 5f, 0.9f,
            0f, -13.5f, 140.75f, 3.4f, 5f, 0.9f,
            5.3f, -14f, 145.5f, 0.6f, 4f, 3.4f,
        };
        /// <summary>Lights: place (3), range, strength, 1 when it throws shadows.</summary>
        public static readonly float[] LightData =
        {
            0f, 1.4f, 31.6f, 13f, 1.8f, 0f,
            0f, -3.6f, 42f, 12f, 1.6f, 0f,
            0f, -4.4f, 62f, 20f, 2.3f, 0f,
            0f, -5.6f, 90f, 20f, 2.2f, 0f,
            0f, -7f, 124f, 20f, 2.5f, 1f,
            0f, -11.4f, 145.5f, 10f, 1.6f, 0f,
        };
        /// <summary>Soft glows: middle (3), half size to the right (3), half size up (3), strength, colour (0 violet, 1 pale, 2 sand), 1 when it is inside.</summary>
        public static readonly float[] GlowData =
        {
            13.8506f, 60.0344f, 23.5414f, 1.8126f, 0f, -0.8452f, 0f, 30f, 0f, 0.35f, 0f, 0f,
            0f, 0.3f, 33.2f, 1.2f, 0f, 0f, 0f, 2.4f, 0f, 0.5f, 0f, 0f,
            0f, 0.25f, 62f, 2.3f, 0f, 0f, 0f, 0f, 2.3f, 0.7f, 1f, 0f,
            0f, -6.5f, 62f, 2.1f, 0f, 0f, 0f, 4.5f, 0f, 0.5f, 1f, 1f,
            0f, -6.5f, 62f, 0f, 0f, 2.1f, 0f, 4.5f, 0f, 0.5f, 1f, 1f,
            0f, -10.58f, 62f, 2.5f, 0f, 0f, 0f, 0f, 2.5f, 0.8f, 1f, 1f,
            0f, -2.12f, 62f, 2f, 0f, 0f, 0f, 0f, 2f, 1f, 1f, 1f,
            0f, -12.14f, 90f, 3.2f, 0f, 0f, 0f, 0f, 3.2f, 0.7f, 0f, 1f,
            0f, -6.2f, 90f, 1.5f, 0f, 0f, 0f, 1.5f, 0f, 0.7f, 1f, 1f,
            0f, -6.2f, 90f, 0f, 0f, 1.5f, 0f, 1.5f, 0f, 0.7f, 1f, 1f,
            0f, -15.94f, 124f, 6f, 0f, 0f, 0f, 0f, 6f, 0.5f, 1f, 1f,
            0f, -7f, 124f, 1.8f, 0f, 0f, 0f, 1.8f, 0f, 0.8f, 1f, 1f,
            0f, -7f, 124f, 0f, 0f, 1.8f, 0f, 1.8f, 0f, 0.8f, 1f, 1f,
            0f, -13.4f, 145.5f, 1.3f, 0f, 0f, 0f, 2.6f, 0f, 0.6f, 0f, 1f,
            0f, -13.4f, 145.5f, 0f, 0f, 1.3f, 0f, 2.6f, 0f, 0.6f, 0f, 1f,
            7.3f, -8f, 145.5f, 1.5f, 0f, 0f, 0f, 8f, 0f, 0.3f, 1f, 1f,
        };
        /// <summary>The five pull slabs: where the middle of the top ends up (3), where it waits (3).</summary>
        public static readonly float[] SlabData =
        {
            0f, -2f, 3.5f, 9f, -2f, 9.5f,
            -2f, -2f, 9.5f, -13f, -2f, 14f,
            1.5f, -2f, 15.5f, 1.5f, -13f, 15.5f,
            -1.5f, -2f, 21.5f, 14f, -2f, 21.5f,
            0f, -2f, 27.5f, 0f, 12f, 27.5f,
        };
        /// <summary>The knot of each slab: one strikes it and the slab comes.</summary>
        public static readonly float[] KnotData =
        {
            0.9f, 0.3f, 1.2f,
            -1.1f, 0.3f, 7.2f,
            0.6f, 0.3f, 13.2f,
            -0.6f, 0.3f, 19.2f,
            -0.9f, 0.3f, 25.2f,
        };
        /// <summary>The cracked wall before the fourth slab: middle of its foot (3), size (3).</summary>
        public static readonly float[] WallData =
        {
            2.2f, -2.7f, 21.5f, 0.7f, 5.2f, 5.8f,
        };
        /// <summary>The four tide stones in the order of the wheel (Ember, Glass, Storm, Void): place of the foot (3).</summary>
        public static readonly float[] StoneData =
        {
            -6.0104f, -11f, 55.9896f,
            6.0104f, -11f, 55.9896f,
            6.0104f, -11f, 68.0104f,
            -6.0104f, -11f, 68.0104f,
        };
        /// <summary>Stones adrift over the break of the ring: place (3), size.</summary>
        public static readonly float[] DriftData =
        {
            17.6281f, 38.1415f, 21.7799f, 2.6f,
            12.9673f, 45.3973f, 23.9533f, 2.2f,
            9.2157f, 50.8386f, 25.7026f, 1.9f,
            17.2973f, 54.4283f, 21.9341f, 1.5f,
            13.1816f, 62.2386f, 23.8533f, 1.7f,
            8.3693f, 66.3717f, 26.0973f, 1.2f,
            16.7244f, 73.3582f, 22.2013f, 1.4f,
            12.3163f, 79.8626f, 24.2568f, 1.1f,
            15.4072f, 88.4449f, 22.8155f, 1.2f,
            11.2038f, 95.5971f, 24.7756f, 0.9f,
            14.8124f, 104.0762f, 23.0929f, 1f,
            13.6393f, 112.8012f, 23.6399f, 0.8f,
        };
        /// <summary>Where he wakes: on the jetty, at the foot of the stair, inside the guardian door.</summary>
        public static readonly float[] LampData = { 0f, -2f, -0.5f, 0f, -11f, 51.5f, 0f, -16f, 111f };
        /// <summary>The way of the plan: place (3) and how he gets there (0 walk, 4 through a door, 5 a leap, 6 the lift stone).</summary>
        public static readonly float[] RouteData =
        {
            0f, 0f, -11f, 0f,
            0f, 0f, -5.3f, 0f,
            0f, -2f, -0.4f, 0f,
            0f, -2f, 1.5f, 5f,
            -0.8f, -2f, 5.6f, 0f,
            -1.2f, -2f, 7.5f, 5f,
            0f, -2f, 11.6f, 0f,
            0.5f, -2f, 13.5f, 5f,
            0f, -2f, 17.6f, 0f,
            -0.5f, -2f, 19.5f, 5f,
            -0.5f, -2f, 23.6f, 0f,
            0f, -2f, 25.5f, 5f,
            0f, -2f, 29.6f, 0f,
            0f, -2f, 31.5f, 5f,
            0f, -2f, 32.6f, 0f,
            0f, -2f, 34.3f, 4f,
            0f, -11f, 48.2f, 0f,
            0f, -11f, 51f, 4f,
            4f, -11f, 57f, 0f,
            4f, -11f, 67f, 0f,
            0f, -11f, 72.4f, 0f,
            0f, -11f, 74.4f, 4f,
            0f, -12.2f, 76.8f, 0f,
            0f, -12.2f, 78.5f, 4f,
            0f, -12.2f, 101.5f, 0f,
            0f, -12.2f, 104f, 4f,
            0f, -16f, 109.8f, 0f,
            4.2f, -16f, 124f, 0f,
            4.6f, -16f, 134f, 0f,
            0f, -16f, 138.6f, 0f,
            0f, -16f, 142.2f, 4f,
            0f, -16f, 143.6f, 0f,
            3.4f, -16f, 145.5f, 0f,
            5.3f, -16f, 145.5f, 4f,
            7.3f, -15.7f, 145.5f, 0f,
            7.3f, 0f, 145.5f, 6f,
            12.5f, 0f, 145.5f, 0f,
            32.5f, 0f, 140f, 0f,
            32.5f, 0f, 0f, 0f,
            20f, 0f, -8.5f, 0f,
            0f, 0f, -11f, 0f,
        };
        /// <summary>The objects of the place the object system keeps, in the frame of the place; the ids never change.</summary>
        public static ObjSpot[] Objects()
        {
            return new[]
            {
                new ObjSpot { Kind = ObjKind.Stele, Family = WarFamily.Void, At = new Vector3(-5.2f, 0f, -8.2f), Yaw = 180f, Id = 3001, Link = -1 },
                new ObjSpot { Kind = ObjKind.HollowBoulder, Family = WarFamily.Void, At = new Vector3(9.5f, 0f, -7.6f), Yaw = 200f, Id = 3002, Link = -1 },
                new ObjSpot { Kind = ObjKind.Node, Family = WarFamily.Void, At = new Vector3(-14f, 0f, -6.5f), Yaw = 30f, Id = 3003, Link = -1 },
                new ObjSpot { Kind = ObjKind.PullSlab, Family = WarFamily.Void, At = new Vector3(-7.8f, -15.4f, 128.5f), Yaw = 0f, Id = 3004, Link = -1 },
                new ObjSpot { Kind = ObjKind.PullSlab, Family = WarFamily.Void, At = new Vector3(7.8f, -15.4f, 128.5f), Yaw = 0f, Id = 3005, Link = -1 },
                new ObjSpot { Kind = ObjKind.Breakable, Family = WarFamily.Void, At = new Vector3(8.6f, -11f, 56f), Yaw = 0f, Id = 3006, Link = -1 },
                new ObjSpot { Kind = ObjKind.Breakable, Family = WarFamily.Void, At = new Vector3(-9.4f, -12.2f, 84f), Yaw = 0f, Id = 3007, Link = -1 },
                new ObjSpot { Kind = ObjKind.Breakable, Family = WarFamily.Void, At = new Vector3(9.8f, -12.2f, 97f), Yaw = 0f, Id = 3008, Link = -1 },
                new ObjSpot { Kind = ObjKind.Breakable, Family = WarFamily.Void, At = new Vector3(-3.9f, -16f, 148.6f), Yaw = 0f, Id = 3009, Link = -1 },
                new ObjSpot { Kind = ObjKind.Node, Family = WarFamily.Void, At = new Vector3(-9.6f, -12.2f, 96.2f), Yaw = 120f, Id = 3010, Link = -1 },
                new ObjSpot { Kind = ObjKind.EchoChest, Family = WarFamily.Void, At = new Vector3(-3.8f, -16f, 143f), Yaw = 90f, Id = 3011, Link = -1 },
            };
        }
    }
}
