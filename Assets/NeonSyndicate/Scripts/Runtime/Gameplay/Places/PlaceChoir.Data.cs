// Made by tools/look/blender/place_choir.py. Do not change it by hand: change the script and run it again.
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The numbers of the Hanging Choir in its own frame: origin at the gate sill on the rim, x across, y up, z goes in, metres.</summary>
    public static partial class PlaceChoirPlan
    {
        /// <summary>Numbers kept for each solid box: middle (3), size (3), turn about the upright axis, tilt about its own x axis.</summary>
        public const int SolidStride = 8;
        public const float CentreZ = 30f, TopRadius = 30f, WalkRadius = 22f, ScreenRadius = 19.5f, DoorHalf = 1.7f, HallRadius = 14f, HallFloor = -12f, HallTop = -2f, ShrineTop = -6f;
        public const float BellRadius = 40f, BellLow = -7f, BellHigh = 7f, ChimeRadius = 23.75f, HaloRadius = 48f, HaloHeight = 12f, HaloTilt = 12f, Lip = -3f;
        public const float StairRadius = 16.5f, StairFrom = 90f, StairTo = 10f, StairRise = 0.3f; public const int StairSteps = 40;
        public const float StoneTop = 11f, StoneStep = 6f, StoneCentreZ = -42f, StoneRadius = 15f, StoneShift = -4.5f, StoneSize = 4f, StoneDeep = 8f;
        public const float RibbonCentreZ = 73f, RibbonRadius = 16f, RibbonStartZ = 57f, RibbonOut = 19.5f, RibbonWide = 3.2f, RibbonPiece = 4.2f, Nominal = 95f;
        /// <summary>Where the six bells hang, in degrees from +x towards +z, and the family each one shows.</summary>
        public static readonly float[] BellAngle = { 0f, 60f, 120f, 180f, 240f, 300f };
        public static readonly WarFamily[] BellShows = { WarFamily.Storm, WarFamily.Ember, WarFamily.Void, WarFamily.Glass, WarFamily.Storm, WarFamily.Void };
        public const int FirstBellId = 2003;
        /// <summary>Triangles of each part as it was made: rock, works, hall, bell, stone, ribbon piece, door, far shape.</summary>
        public static readonly int[] Triangles = { 7224, 7644, 5154, 1580, 604, 64, 154, 2522 };
        public static readonly Vector3 Centre = new Vector3(0f, 0f, 30f);
        public static readonly Vector3 BreachCentre = new Vector3(0f, 0f, 30f);
        public static readonly Vector3 GuardianCentre = new Vector3(0f, -12f, 30f);
        public static readonly Vector3 GuardianSpawn = new Vector3(0f, -12f, 40.5f);
        public static readonly Vector3 ShrineSpot = new Vector3(0f, -10.55f, 48f);
        public static readonly Vector3 PrismTip = new Vector3(0f, 7f, 30f);
        public static readonly Vector3 GateOutside = new Vector3(0f, 0f, -1.5f);
        public static readonly Vector3 Balcony = new Vector3(-1f, -12f, 56f);
        /// <summary>Every solid box of the rock (417). The stones and the ribbon are worked out by Stones and Ribbon.</summary>
        public static readonly float[] SolidData =
        {
            0f, -1f, 30f, 8.1657f, 2f, 30.4f, 90f, 0f,   // top
            0f, -1f, 30f, 8.1657f, 2f, 30.4f, 60f, 0f,   // top
            0f, -1f, 30f, 8.1657f, 2f, 30.4f, 30f, 0f,   // top
            0f, -1f, 30f, 8.1657f, 2f, 30.4f, 0f, 0f,   // top
            0f, -1f, 30f, 8.1657f, 2f, 30.4f, -30f, 0f,   // top
            0f, -1f, 30f, 8.1657f, 2f, 30.4f, -60f, 0f,   // top
            16.5f, -1f, 30f, 1.6318f, 2f, 3f, 90f, 0f,   // top
            16.4372f, -1f, 31.4381f, 1.6318f, 2f, 3f, 85f, 0f,   // top
            16.2493f, -1f, 32.8652f, 1.6318f, 2f, 3f, 80f, 0f,   // top
            15.9378f, -1f, 34.2705f, 1.6318f, 2f, 3f, 75f, 0f,   // top
            15.5049f, -1f, 35.6433f, 1.6318f, 2f, 3f, 70f, 0f,   // top
            14.9541f, -1f, 36.9732f, 1.6318f, 2f, 3f, 65f, 0f,   // top
            14.2894f, -1f, 38.25f, 1.6318f, 2f, 3f, 60f, 0f,   // top
            13.516f, -1f, 39.464f, 1.6318f, 2f, 3f, 55f, 0f,   // top
            12.6397f, -1f, 40.606f, 1.6318f, 2f, 3f, 50f, 0f,   // top
            11.6673f, -1f, 41.6673f, 1.6318f, 2f, 3f, 45f, 0f,   // top
            10.606f, -1f, 42.6397f, 1.6318f, 2f, 3f, 40f, 0f,   // top
            -1.4381f, -1f, 46.4372f, 1.6318f, 2f, 3f, -5f, 0f,   // top
            -2.8652f, -1f, 46.2493f, 1.6318f, 2f, 3f, -10f, 0f,   // top
            -4.2705f, -1f, 45.9378f, 1.6318f, 2f, 3f, -15f, 0f,   // top
            -5.6433f, -1f, 45.5049f, 1.6318f, 2f, 3f, -20f, 0f,   // top
            -6.9732f, -1f, 44.9541f, 1.6318f, 2f, 3f, -25f, 0f,   // top
            -8.25f, -1f, 44.2894f, 1.6318f, 2f, 3f, -30f, 0f,   // top
            -9.464f, -1f, 43.516f, 1.6318f, 2f, 3f, -35f, 0f,   // top
            -10.606f, -1f, 42.6397f, 1.6318f, 2f, 3f, -40f, 0f,   // top
            -11.6673f, -1f, 41.6673f, 1.6318f, 2f, 3f, -45f, 0f,   // top
            -12.6397f, -1f, 40.606f, 1.6318f, 2f, 3f, -50f, 0f,   // top
            -13.516f, -1f, 39.464f, 1.6318f, 2f, 3f, -55f, 0f,   // top
            -14.2894f, -1f, 38.25f, 1.6318f, 2f, 3f, -60f, 0f,   // top
            -14.9541f, -1f, 36.9732f, 1.6318f, 2f, 3f, -65f, 0f,   // top
            -15.5049f, -1f, 35.6433f, 1.6318f, 2f, 3f, -70f, 0f,   // top
            -15.9378f, -1f, 34.2705f, 1.6318f, 2f, 3f, -75f, 0f,   // top
            -16.2493f, -1f, 32.8652f, 1.6318f, 2f, 3f, -80f, 0f,   // top
            -16.4372f, -1f, 31.4381f, 1.6318f, 2f, 3f, -85f, 0f,   // top
            -16.5f, -1f, 30f, 1.6318f, 2f, 3f, -90f, 0f,   // top
            -16.4372f, -1f, 28.5619f, 1.6318f, 2f, 3f, -95f, 0f,   // top
            -16.2493f, -1f, 27.1348f, 1.6318f, 2f, 3f, -100f, 0f,   // top
            -15.9378f, -1f, 25.7295f, 1.6318f, 2f, 3f, -105f, 0f,   // top
            -15.5049f, -1f, 24.3567f, 1.6318f, 2f, 3f, -110f, 0f,   // top
            -14.9541f, -1f, 23.0268f, 1.6318f, 2f, 3f, -115f, 0f,   // top
            -14.2894f, -1f, 21.75f, 1.6318f, 2f, 3f, -120f, 0f,   // top
            -13.516f, -1f, 20.536f, 1.6318f, 2f, 3f, -125f, 0f,   // top
            -12.6397f, -1f, 19.394f, 1.6318f, 2f, 3f, -130f, 0f,   // top
            -11.6673f, -1f, 18.3327f, 1.6318f, 2f, 3f, -135f, 0f,   // top
            -10.606f, -1f, 17.3603f, 1.6318f, 2f, 3f, -140f, 0f,   // top
            -9.464f, -1f, 16.484f, 1.6318f, 2f, 3f, -145f, 0f,   // top
            -8.25f, -1f, 15.7106f, 1.6318f, 2f, 3f, -150f, 0f,   // top
            -6.9732f, -1f, 15.0459f, 1.6318f, 2f, 3f, -155f, 0f,   // top
            -5.6433f, -1f, 14.4951f, 1.6318f, 2f, 3f, -160f, 0f,   // top
            -4.2705f, -1f, 14.0622f, 1.6318f, 2f, 3f, -165f, 0f,   // top
            -2.8652f, -1f, 13.7507f, 1.6318f, 2f, 3f, -170f, 0f,   // top
            -1.4381f, -1f, 13.5628f, 1.6318f, 2f, 3f, -175f, 0f,   // top
            -0f, -1f, 13.5f, 1.6318f, 2f, 3f, -180f, 0f,   // top
            1.4381f, -1f, 13.5628f, 1.6318f, 2f, 3f, -185f, 0f,   // top
            2.8652f, -1f, 13.7507f, 1.6318f, 2f, 3f, -190f, 0f,   // top
            4.2705f, -1f, 14.0622f, 1.6318f, 2f, 3f, -195f, 0f,   // top
            5.6433f, -1f, 14.4951f, 1.6318f, 2f, 3f, -200f, 0f,   // top
            6.9732f, -1f, 15.0459f, 1.6318f, 2f, 3f, -205f, 0f,   // top
            8.25f, -1f, 15.7106f, 1.6318f, 2f, 3f, -210f, 0f,   // top
            9.464f, -1f, 16.484f, 1.6318f, 2f, 3f, -215f, 0f,   // top
            10.606f, -1f, 17.3603f, 1.6318f, 2f, 3f, -220f, 0f,   // top
            11.6673f, -1f, 18.3327f, 1.6318f, 2f, 3f, -225f, 0f,   // top
            12.6397f, -1f, 19.394f, 1.6318f, 2f, 3f, -230f, 0f,   // top
            13.516f, -1f, 20.536f, 1.6318f, 2f, 3f, -235f, 0f,   // top
            14.2894f, -1f, 21.75f, 1.6318f, 2f, 3f, -240f, 0f,   // top
            14.9541f, -1f, 23.0268f, 1.6318f, 2f, 3f, -245f, 0f,   // top
            15.5049f, -1f, 24.3567f, 1.6318f, 2f, 3f, -250f, 0f,   // top
            15.9378f, -1f, 25.7295f, 1.6318f, 2f, 3f, -255f, 0f,   // top
            16.2493f, -1f, 27.1348f, 1.6318f, 2f, 3f, -260f, 0f,   // top
            16.4372f, -1f, 28.5619f, 1.6318f, 2f, 3f, -265f, 0f,   // top
            -0.3599f, -1f, 46.4961f, 0.8455f, 2f, 3f, -1.25f, 0f,   // top
            24.25f, -1f, 30f, 8.0908f, 2f, 12.5f, 90f, 0f,   // top
            23.4237f, -1f, 36.2764f, 8.0908f, 2f, 12.5f, 75f, 0f,   // top
            21.0011f, -1f, 42.125f, 8.0908f, 2f, 12.5f, 60f, 0f,   // top
            17.1473f, -1f, 47.1473f, 8.0908f, 2f, 12.5f, 45f, 0f,   // top
            12.125f, -1f, 51.0011f, 8.0908f, 2f, 12.5f, 30f, 0f,   // top
            6.2764f, -1f, 53.4237f, 8.0908f, 2f, 12.5f, 15f, 0f,   // top
            0f, -1f, 54.25f, 8.0908f, 2f, 12.5f, 0f, 0f,   // top
            -6.2764f, -1f, 53.4237f, 8.0908f, 2f, 12.5f, -15f, 0f,   // top
            -12.125f, -1f, 51.0011f, 8.0908f, 2f, 12.5f, -30f, 0f,   // top
            -17.1473f, -1f, 47.1473f, 8.0908f, 2f, 12.5f, -45f, 0f,   // top
            -21.0011f, -1f, 42.125f, 8.0908f, 2f, 12.5f, -60f, 0f,   // top
            -23.4237f, -1f, 36.2764f, 8.0908f, 2f, 12.5f, -75f, 0f,   // top
            -24.25f, -1f, 30f, 8.0908f, 2f, 12.5f, -90f, 0f,   // top
            -23.4237f, -1f, 23.7236f, 8.0908f, 2f, 12.5f, -105f, 0f,   // top
            -21.0011f, -1f, 17.875f, 8.0908f, 2f, 12.5f, -120f, 0f,   // top
            -17.1473f, -1f, 12.8527f, 8.0908f, 2f, 12.5f, -135f, 0f,   // top
            -12.125f, -1f, 8.9989f, 8.0908f, 2f, 12.5f, -150f, 0f,   // top
            -6.2764f, -1f, 6.5763f, 8.0908f, 2f, 12.5f, -165f, 0f,   // top
            -0f, -1f, 5.75f, 8.0908f, 2f, 12.5f, -180f, 0f,   // top
            6.2764f, -1f, 6.5763f, 8.0908f, 2f, 12.5f, -195f, 0f,   // top
            12.125f, -1f, 8.9989f, 8.0908f, 2f, 12.5f, -210f, 0f,   // top
            17.1473f, -1f, 12.8527f, 8.0908f, 2f, 12.5f, -225f, 0f,   // top
            21.0011f, -1f, 17.875f, 8.0908f, 2f, 12.5f, -240f, 0f,   // top
            23.4237f, -1f, 23.7236f, 8.0908f, 2f, 12.5f, -255f, 0f,   // top
            0f, -0.5f, -1f, 5f, 1f, 4f, 0f, 0f,   // porch
            24.5f, 0.6f, 30f, 3.2913f, 1.2f, 0.3f, 90f, 0f,   // rail
            24.2904f, 0.6f, 33.1979f, 3.2913f, 1.2f, 0.3f, 82.5f, 0f,   // rail
            23.6652f, 0.6f, 36.3411f, 3.2913f, 1.2f, 0.3f, 75f, 0f,   // rail
            22.635f, 0.6f, 39.3757f, 3.2913f, 1.2f, 0.3f, 67.5f, 0f,   // rail
            21.2176f, 0.6f, 42.25f, 3.2913f, 1.2f, 0.3f, 60f, 0f,   // rail
            19.4372f, 0.6f, 44.9147f, 3.2913f, 1.2f, 0.3f, 52.5f, 0f,   // rail
            17.3241f, 0.6f, 47.3241f, 3.2913f, 1.2f, 0.3f, 45f, 0f,   // rail
            14.9147f, 0.6f, 49.4372f, 3.2913f, 1.2f, 0.3f, 37.5f, 0f,   // rail
            12.25f, 0.6f, 51.2176f, 3.2913f, 1.2f, 0.3f, 30f, 0f,   // rail
            9.3757f, 0.6f, 52.635f, 3.2913f, 1.2f, 0.3f, 22.5f, 0f,   // rail
            6.3411f, 0.6f, 53.6652f, 3.2913f, 1.2f, 0.3f, 15f, 0f,   // rail
            3.1979f, 0.6f, 54.2904f, 3.2913f, 1.2f, 0.3f, 7.5f, 0f,   // rail
            0f, 0.6f, 54.5f, 3.2913f, 1.2f, 0.3f, 0f, 0f,   // rail
            -3.1979f, 0.6f, 54.2904f, 3.2913f, 1.2f, 0.3f, -7.5f, 0f,   // rail
            -6.3411f, 0.6f, 53.6652f, 3.2913f, 1.2f, 0.3f, -15f, 0f,   // rail
            -9.3757f, 0.6f, 52.635f, 3.2913f, 1.2f, 0.3f, -22.5f, 0f,   // rail
            -12.25f, 0.6f, 51.2176f, 3.2913f, 1.2f, 0.3f, -30f, 0f,   // rail
            -14.9147f, 0.6f, 49.4372f, 3.2913f, 1.2f, 0.3f, -37.5f, 0f,   // rail
            -17.3241f, 0.6f, 47.3241f, 3.2913f, 1.2f, 0.3f, -45f, 0f,   // rail
            -19.4372f, 0.6f, 44.9147f, 3.2913f, 1.2f, 0.3f, -52.5f, 0f,   // rail
            -21.2176f, 0.6f, 42.25f, 3.2913f, 1.2f, 0.3f, -60f, 0f,   // rail
            -22.635f, 0.6f, 39.3757f, 3.2913f, 1.2f, 0.3f, -67.5f, 0f,   // rail
            -23.6652f, 0.6f, 36.3411f, 3.2913f, 1.2f, 0.3f, -75f, 0f,   // rail
            -24.2904f, 0.6f, 33.1979f, 3.2913f, 1.2f, 0.3f, -82.5f, 0f,   // rail
            -24.5f, 0.6f, 30f, 3.2913f, 1.2f, 0.3f, -90f, 0f,   // rail
            -24.2904f, 0.6f, 26.8021f, 3.2913f, 1.2f, 0.3f, -97.5f, 0f,   // rail
            -23.6652f, 0.6f, 23.6589f, 3.2913f, 1.2f, 0.3f, -105f, 0f,   // rail
            -22.635f, 0.6f, 20.6243f, 3.2913f, 1.2f, 0.3f, -112.5f, 0f,   // rail
            -21.2176f, 0.6f, 17.75f, 3.2913f, 1.2f, 0.3f, -120f, 0f,   // rail
            -19.4372f, 0.6f, 15.0853f, 3.2913f, 1.2f, 0.3f, -127.5f, 0f,   // rail
            -17.3241f, 0.6f, 12.6759f, 3.2913f, 1.2f, 0.3f, -135f, 0f,   // rail
            -14.9147f, 0.6f, 10.5628f, 3.2913f, 1.2f, 0.3f, -142.5f, 0f,   // rail
            -12.25f, 0.6f, 8.7824f, 3.2913f, 1.2f, 0.3f, -150f, 0f,   // rail
            -9.3757f, 0.6f, 7.365f, 3.2913f, 1.2f, 0.3f, -157.5f, 0f,   // rail
            -6.3411f, 0.6f, 6.3348f, 3.2913f, 1.2f, 0.3f, -165f, 0f,   // rail
            6.3411f, 0.6f, 6.3348f, 3.2913f, 1.2f, 0.3f, -195f, 0f,   // rail
            9.3757f, 0.6f, 7.365f, 3.2913f, 1.2f, 0.3f, -202.5f, 0f,   // rail
            12.25f, 0.6f, 8.7824f, 3.2913f, 1.2f, 0.3f, -210f, 0f,   // rail
            14.9147f, 0.6f, 10.5628f, 3.2913f, 1.2f, 0.3f, -217.5f, 0f,   // rail
            17.3241f, 0.6f, 12.6759f, 3.2913f, 1.2f, 0.3f, -225f, 0f,   // rail
            19.4372f, 0.6f, 15.0853f, 3.2913f, 1.2f, 0.3f, -232.5f, 0f,   // rail
            21.2176f, 0.6f, 17.75f, 3.2913f, 1.2f, 0.3f, -240f, 0f,   // rail
            22.635f, 0.6f, 20.6243f, 3.2913f, 1.2f, 0.3f, -247.5f, 0f,   // rail
            23.6652f, 0.6f, 23.6589f, 3.2913f, 1.2f, 0.3f, -255f, 0f,   // rail
            24.2904f, 0.6f, 26.8021f, 3.2913f, 1.2f, 0.3f, -262.5f, 0f,   // rail
            -4.5f, 0.6f, 5.65f, 1f, 1.2f, 0.9f, 0f, 0f,   // rail
            4.5f, 0.6f, 5.65f, 1f, 1.2f, 0.9f, 0f, 0f,   // rail
            -3.3f, 3.75f, 4.5f, 1.5f, 7.5f, 1.5f, 0f, 0f,   // pylon
            3.3f, 3.75f, 4.5f, 1.5f, 7.5f, 1.5f, 0f, 0f,   // pylon
            0f, 5.1f, 4.5f, 5.1f, 0.8f, 0.8f, 0f, 0f,   // gate lintel
            19.5f, 2.6f, 30f, 3.5246f, 5.2f, 0.6f, 90f, 0f,   // screen
            19.2038f, 2.6f, 33.3861f, 3.5246f, 5.2f, 0.6f, 80f, 0f,   // screen
            18.324f, 2.6f, 36.6694f, 3.5246f, 5.2f, 0.6f, 70f, 0f,   // screen
            16.8875f, 2.6f, 39.75f, 3.5246f, 5.2f, 0.6f, 60f, 0f,   // screen
            14.9379f, 2.6f, 42.5344f, 3.5246f, 5.2f, 0.6f, 50f, 0f,   // screen
            12.5344f, 2.6f, 44.9379f, 3.5246f, 5.2f, 0.6f, 40f, 0f,   // screen
            9.75f, 2.6f, 46.8875f, 3.5246f, 5.2f, 0.6f, 30f, 0f,   // screen
            6.6694f, 2.6f, 48.324f, 3.5246f, 5.2f, 0.6f, 20f, 0f,   // screen
            3.3861f, 2.6f, 49.2038f, 3.5246f, 5.2f, 0.6f, 10f, 0f,   // screen
            0f, 2.6f, 49.5f, 3.5246f, 5.2f, 0.6f, 0f, 0f,   // screen
            -3.3861f, 2.6f, 49.2038f, 3.5246f, 5.2f, 0.6f, -10f, 0f,   // screen
            -6.6694f, 2.6f, 48.324f, 3.5246f, 5.2f, 0.6f, -20f, 0f,   // screen
            -9.75f, 2.6f, 46.8875f, 3.5246f, 5.2f, 0.6f, -30f, 0f,   // screen
            -12.5344f, 2.6f, 44.9379f, 3.5246f, 5.2f, 0.6f, -40f, 0f,   // screen
            -14.9379f, 2.6f, 42.5344f, 3.5246f, 5.2f, 0.6f, -50f, 0f,   // screen
            -16.8875f, 2.6f, 39.75f, 3.5246f, 5.2f, 0.6f, -60f, 0f,   // screen
            -18.324f, 2.6f, 36.6694f, 3.5246f, 5.2f, 0.6f, -70f, 0f,   // screen
            -19.2038f, 2.6f, 33.3861f, 3.5246f, 5.2f, 0.6f, -80f, 0f,   // screen
            -19.5f, 2.6f, 30f, 3.5246f, 5.2f, 0.6f, -90f, 0f,   // screen
            -19.2038f, 2.6f, 26.6139f, 3.5246f, 5.2f, 0.6f, -100f, 0f,   // screen
            -18.324f, 2.6f, 23.3306f, 3.5246f, 5.2f, 0.6f, -110f, 0f,   // screen
            -16.8875f, 2.6f, 20.25f, 3.5246f, 5.2f, 0.6f, -120f, 0f,   // screen
            -14.9379f, 2.6f, 17.4656f, 3.5246f, 5.2f, 0.6f, -130f, 0f,   // screen
            -12.5344f, 2.6f, 15.0621f, 3.5246f, 5.2f, 0.6f, -140f, 0f,   // screen
            -9.75f, 2.6f, 13.1125f, 3.5246f, 5.2f, 0.6f, -150f, 0f,   // screen
            -6.6694f, 2.6f, 11.676f, 3.5246f, 5.2f, 0.6f, -160f, 0f,   // screen
            -3.3861f, 2.6f, 10.7962f, 3.5246f, 5.2f, 0.6f, -170f, 0f,   // screen
            3.3861f, 2.6f, 10.7962f, 3.5246f, 5.2f, 0.6f, -190f, 0f,   // screen
            6.6694f, 2.6f, 11.676f, 3.5246f, 5.2f, 0.6f, -200f, 0f,   // screen
            9.75f, 2.6f, 13.1125f, 3.5246f, 5.2f, 0.6f, -210f, 0f,   // screen
            12.5344f, 2.6f, 15.0621f, 3.5246f, 5.2f, 0.6f, -220f, 0f,   // screen
            14.9379f, 2.6f, 17.4656f, 3.5246f, 5.2f, 0.6f, -230f, 0f,   // screen
            16.8875f, 2.6f, 20.25f, 3.5246f, 5.2f, 0.6f, -240f, 0f,   // screen
            18.324f, 2.6f, 23.3306f, 3.5246f, 5.2f, 0.6f, -250f, 0f,   // screen
            19.2038f, 2.6f, 26.6139f, 3.5246f, 5.2f, 0.6f, -260f, 0f,   // screen
            -0f, 4.85f, 10.5f, 3.5246f, 0.7f, 0.6f, -180f, 0f,   // screen
            10.0446f, -0.15f, 43.0903f, 1.658f, 0.3f, 3.6f, 37.5f, 0f,   // hood roof
            8.8654f, 0.25f, 43.916f, 1.658f, 0.3f, 3.6f, 32.5f, 0f,   // hood roof
            7.9789f, 0.2f, 42.5244f, 1.3698f, 0.4f, 0.3f, 32.5f, 0f,   // hood
            9.752f, 0.2f, 45.3076f, 1.658f, 0.4f, 0.3f, 32.5f, 0f,   // hood
            7.6189f, 1f, 44.6357f, 1.658f, 0.3f, 3.6f, 27.5f, 0f,   // hood roof
            6.857f, 0.575f, 43.1721f, 1.3698f, 1.15f, 0.3f, 27.5f, 0f,   // hood
            8.3807f, 0.575f, 46.0992f, 1.658f, 1.15f, 0.3f, 27.5f, 0f,   // hood
            6.3143f, 1.75f, 45.244f, 1.658f, 0.3f, 3.6f, 22.5f, 0f,   // hood roof
            5.6828f, 0.95f, 43.7196f, 1.3698f, 1.9f, 0.3f, 22.5f, 0f,   // hood
            6.9457f, 0.95f, 46.7684f, 1.658f, 1.9f, 0.3f, 22.5f, 0f,   // hood
            4.9616f, 2.5f, 45.7363f, 1.658f, 0.3f, 3.6f, 17.5f, 0f,   // hood roof
            4.4655f, 1.325f, 44.1627f, 1.3698f, 2.65f, 0.3f, 17.5f, 0f,   // hood
            5.4578f, 1.325f, 47.31f, 1.658f, 2.65f, 0.3f, 17.5f, 0f,   // hood
            3.5713f, 3.25f, 46.1089f, 1.658f, 0.3f, 3.6f, 12.5f, 0f,   // hood roof
            3.2141f, 1.7f, 44.498f, 1.3698f, 3.4f, 0.3f, 12.5f, 0f,   // hood
            3.9284f, 1.7f, 47.7198f, 1.658f, 3.4f, 0.3f, 12.5f, 0f,   // hood
            2.1537f, 4f, 46.3588f, 1.658f, 0.3f, 3.6f, 7.5f, 0f,   // hood roof
            1.9383f, 2.075f, 44.723f, 1.3698f, 4.15f, 0.3f, 7.5f, 0f,   // hood
            2.3691f, 2.075f, 47.9947f, 1.658f, 4.15f, 0.3f, 7.5f, 0f,   // hood
            0.7197f, 4.75f, 46.4843f, 1.658f, 0.3f, 3.6f, 2.5f, 0f,   // hood roof
            0.6477f, 2.45f, 44.8359f, 1.3698f, 4.9f, 0.3f, 2.5f, 0f,   // hood
            0.7917f, 2.45f, 48.1327f, 1.658f, 4.9f, 0.3f, 2.5f, 0f,   // hood
            -0.2592f, 2.45f, 44.8477f, 0.5837f, 4.9f, 0.3f, -1f, 0f,   // hood
            -0.3168f, 2.45f, 48.1472f, 0.6989f, 4.9f, 0.3f, -1f, 0f,   // hood
            -0.288f, 4.7f, 46.4975f, 0.6989f, 0.4f, 3.6f, -1f, 0f,   // hood roof
            23.75f, 0.6f, 30f, 0.7f, 1.2f, 0.7f, 90f, 0f,   // chime
            28.4f, 2.5f, 30f, 2.4f, 5f, 2.6f, 90f, 0f,   // arm
            40f, 0f, 30f, 8.2f, 14f, 8.2f, 90f, 0f,   // bell
            40f, 0f, 30f, 8.2f, 14f, 8.2f, 45f, 0f,   // bell
            11.875f, 0.6f, 50.5681f, 0.7f, 1.2f, 0.7f, 30f, 0f,   // chime
            14.2f, 2.5f, 54.5951f, 2.4f, 5f, 2.6f, 30f, 0f,   // arm
            20f, 0f, 64.641f, 8.2f, 14f, 8.2f, 30f, 0f,   // bell
            20f, 0f, 64.641f, 8.2f, 14f, 8.2f, -15f, 0f,   // bell
            -11.875f, 0.6f, 50.5681f, 0.7f, 1.2f, 0.7f, -30f, 0f,   // chime
            -14.2f, 2.5f, 54.5951f, 2.4f, 5f, 2.6f, -30f, 0f,   // arm
            -20f, 0f, 64.641f, 8.2f, 14f, 8.2f, -30f, 0f,   // bell
            -20f, 0f, 64.641f, 8.2f, 14f, 8.2f, -75f, 0f,   // bell
            -23.75f, 0.6f, 30f, 0.7f, 1.2f, 0.7f, -90f, 0f,   // chime
            -28.4f, 2.5f, 30f, 2.4f, 5f, 2.6f, -90f, 0f,   // arm
            -40f, 0f, 30f, 8.2f, 14f, 8.2f, -90f, 0f,   // bell
            -40f, 0f, 30f, 8.2f, 14f, 8.2f, -135f, 0f,   // bell
            -11.875f, 0.6f, 9.4319f, 0.7f, 1.2f, 0.7f, -150f, 0f,   // chime
            -14.2f, 2.5f, 5.4049f, 2.4f, 5f, 2.6f, -150f, 0f,   // arm
            -20f, 0f, -4.641f, 8.2f, 14f, 8.2f, -150f, 0f,   // bell
            -20f, 0f, -4.641f, 8.2f, 14f, 8.2f, -195f, 0f,   // bell
            11.875f, 0.6f, 9.4319f, 0.7f, 1.2f, 0.7f, -210f, 0f,   // chime
            14.2f, 2.5f, 5.4049f, 2.4f, 5f, 2.6f, -210f, 0f,   // arm
            20f, 0f, -4.641f, 8.2f, 14f, 8.2f, -210f, 0f,   // bell
            20f, 0f, -4.641f, 8.2f, 14f, 8.2f, -255f, 0f,   // bell
            23.9023f, 1.7f, 43.8f, 1.3f, 3.4f, 1.3f, 60f, 0f,   // rim crystal
            -2.3706f, 1.3f, 57.0965f, 1.1f, 2.6f, 1.1f, -5f, 0f,   // rim crystal
            -23.5757f, 1.9f, 44.7318f, 1.4f, 3.8f, 1.4f, -58f, 0f,   // rim crystal
            -23.2365f, 1.4f, 15.4802f, 1.2f, 2.8f, 1.2f, -122f, 0f,   // rim crystal
            20.5108f, 1.6f, 11.532f, 1.2f, 3.2f, 1.2f, -228f, 0f,   // rim crystal
            26.6873f, 1f, 39.7134f, 0.9f, 2f, 0.9f, 70f, 0f,   // rim crystal
            -26.9678f, 1.1f, 38.2449f, 0.9f, 2.2f, 0.9f, -73f, 0f,   // rim crystal
            25.4359f, 1.2f, 17.5941f, 1f, 2.4f, 1f, -244f, 0f,   // rim crystal
            8.356f, 0.55f, 33.6038f, 1.1788f, 1.1f, 1f, 66.67f, 0f,   // stall
            7.8808f, 0.55f, 34.55f, 1.1788f, 1.1f, 1f, 60f, 0f,   // stall
            7.299f, 0.55f, 35.4346f, 1.1788f, 1.1f, 1f, 53.33f, 0f,   // stall
            1.057f, 0.55f, 39.0384f, 1.1788f, 1.1f, 1f, 6.67f, 0f,   // stall
            0f, 0.55f, 39.1f, 1.1788f, 1.1f, 1f, 0f, 0f,   // stall
            -1.057f, 0.55f, 39.0384f, 1.1788f, 1.1f, 1f, -6.67f, 0f,   // stall
            -7.299f, 0.55f, 35.4346f, 1.1788f, 1.1f, 1f, -53.33f, 0f,   // stall
            -7.8808f, 0.55f, 34.55f, 1.1788f, 1.1f, 1f, -60f, 0f,   // stall
            -8.356f, 0.55f, 33.6038f, 1.1788f, 1.1f, 1f, -66.67f, 0f,   // stall
            -8.356f, 0.55f, 26.3962f, 1.1788f, 1.1f, 1f, -113.33f, 0f,   // stall
            -7.8808f, 0.55f, 25.45f, 1.1788f, 1.1f, 1f, -120f, 0f,   // stall
            -7.299f, 0.55f, 24.5654f, 1.1788f, 1.1f, 1f, -126.67f, 0f,   // stall
            7.299f, 0.55f, 24.5654f, 1.1788f, 1.1f, 1f, -233.33f, 0f,   // stall
            7.8808f, 0.55f, 25.45f, 1.1788f, 1.1f, 1f, -240f, 0f,   // stall
            8.356f, 0.55f, 26.3962f, 1.1788f, 1.1f, 1f, -246.67f, 0f,   // stall
            0f, 0.6f, 30f, 2.6f, 1.2f, 2.6f, 0f, 0f,   // prism
            0f, 4.1f, 30f, 1.4f, 5.8f, 1.4f, 0f, 0f,   // prism
            0f, -12.75f, 30f, 10.3628f, 1.5f, 38.6f, 90f, 0f,   // floor
            0f, -12.75f, 30f, 10.3628f, 1.5f, 38.6f, 60f, 0f,   // floor
            0f, -12.75f, 30f, 10.3628f, 1.5f, 38.6f, 30f, 0f,   // floor
            0f, -12.75f, 30f, 10.3628f, 1.5f, 38.6f, 0f, 0f,   // floor
            0f, -12.75f, 30f, 10.3628f, 1.5f, 38.6f, -30f, 0f,   // floor
            0f, -12.75f, 30f, 10.3628f, 1.5f, 38.6f, -60f, 0f,   // floor
            0f, -12.75f, 48.25f, 10f, 1.5f, 8.5f, 0f, 0f,   // floor
            14.0059f, -7f, 33.7529f, 4.0096f, 10f, 1f, 75f, 0f,   // hall wall
            12.5574f, -7f, 37.25f, 4.0096f, 10f, 1f, 60f, 0f,   // hall wall
            10.253f, -7f, 40.253f, 4.0096f, 10f, 1f, 45f, 0f,   // hall wall
            7.25f, -7f, 42.5574f, 4.0096f, 10f, 1f, 30f, 0f,   // hall wall
            3.7529f, -7f, 44.0059f, 4.0096f, 10f, 1f, 15f, 0f,   // hall wall
            -3.7529f, -7f, 44.0059f, 4.0096f, 10f, 1f, -15f, 0f,   // hall wall
            -7.25f, -7f, 42.5574f, 4.0096f, 10f, 1f, -30f, 0f,   // hall wall
            -10.253f, -7f, 40.253f, 4.0096f, 10f, 1f, -45f, 0f,   // hall wall
            -12.5574f, -7f, 37.25f, 4.0096f, 10f, 1f, -60f, 0f,   // hall wall
            -14.0059f, -7f, 33.7529f, 4.0096f, 10f, 1f, -75f, 0f,   // hall wall
            -14.5f, -7f, 30f, 4.0096f, 10f, 1f, -90f, 0f,   // hall wall
            -14.0059f, -7f, 26.2471f, 4.0096f, 10f, 1f, -105f, 0f,   // hall wall
            -12.5574f, -7f, 22.75f, 4.0096f, 10f, 1f, -120f, 0f,   // hall wall
            -10.253f, -7f, 19.747f, 4.0096f, 10f, 1f, -135f, 0f,   // hall wall
            -7.25f, -7f, 17.4426f, 4.0096f, 10f, 1f, -150f, 0f,   // hall wall
            -3.7529f, -7f, 15.9941f, 4.0096f, 10f, 1f, -165f, 0f,   // hall wall
            -0f, -7f, 15.5f, 4.0096f, 10f, 1f, -180f, 0f,   // hall wall
            3.7529f, -7f, 15.9941f, 4.0096f, 10f, 1f, -195f, 0f,   // hall wall
            7.25f, -7f, 17.4426f, 4.0096f, 10f, 1f, -210f, 0f,   // hall wall
            10.253f, -7f, 19.747f, 4.0096f, 10f, 1f, -225f, 0f,   // hall wall
            12.5574f, -7f, 22.75f, 4.0096f, 10f, 1f, -240f, 0f,   // hall wall
            14.0059f, -7f, 26.2471f, 4.0096f, 10f, 1f, -255f, 0f,   // hall wall
            14.5f, -4.75f, 30f, 4.0096f, 5.5f, 1f, 90f, 0f,   // hall wall
            0f, -4.75f, 44.5f, 4.0096f, 5.5f, 1f, 0f, 0f,   // hall wall
            0.288f, -1.05f, 46.4975f, 0.7484f, 1.5f, 3f, 1f, 0f,   // stair
            0.8635f, -1.35f, 46.4774f, 0.7484f, 1.5f, 3f, 3f, 0f,   // stair
            1.4381f, -1.65f, 46.4372f, 0.7484f, 1.5f, 3f, 5f, 0f,   // stair
            2.0108f, -1.95f, 46.377f, 0.7484f, 1.5f, 3f, 7f, 0f,   // stair
            2.5812f, -2.25f, 46.2969f, 0.7484f, 1.5f, 3f, 9f, 0f,   // stair
            3.1483f, -2.55f, 46.1968f, 0.7484f, 1.5f, 3f, 11f, 0f,   // stair
            3.7117f, -2.85f, 46.0771f, 0.7484f, 1.5f, 3f, 13f, 0f,   // stair
            4.2705f, -3.15f, 45.9378f, 0.7484f, 1.5f, 3f, 15f, 0f,   // stair
            4.8241f, -3.45f, 45.779f, 0.7484f, 1.5f, 3f, 17f, 0f,   // stair
            5.3719f, -3.75f, 45.6011f, 0.7484f, 1.5f, 3f, 19f, 0f,   // stair
            5.9131f, -4.05f, 45.4041f, 0.7484f, 1.5f, 3f, 21f, 0f,   // stair
            6.4471f, -4.35f, 45.1883f, 0.7484f, 1.5f, 3f, 23f, 0f,   // stair
            6.9732f, -4.65f, 44.9541f, 0.7484f, 1.5f, 3f, 25f, 0f,   // stair
            7.4908f, -4.95f, 44.7016f, 0.7484f, 1.5f, 3f, 27f, 0f,   // stair
            7.9994f, -5.25f, 44.4312f, 0.7484f, 1.5f, 3f, 29f, 0f,   // stair
            8.4981f, -5.55f, 44.1433f, 0.7484f, 1.5f, 3f, 31f, 0f,   // stair
            8.9865f, -5.85f, 43.8381f, 0.7484f, 1.5f, 3f, 33f, 0f,   // stair
            9.464f, -6.15f, 43.516f, 0.7484f, 1.5f, 3f, 35f, 0f,   // stair
            9.9299f, -6.45f, 43.1775f, 0.7484f, 1.5f, 3f, 37f, 0f,   // stair
            10.3838f, -6.75f, 42.8229f, 0.7484f, 1.5f, 3f, 39f, 0f,   // stair
            10.825f, -7.05f, 42.4527f, 0.7484f, 1.5f, 3f, 41f, 0f,   // stair
            11.253f, -7.35f, 42.0673f, 0.7484f, 1.5f, 3f, 43f, 0f,   // stair
            11.6673f, -7.65f, 41.6673f, 0.7484f, 1.5f, 3f, 45f, 0f,   // stair
            12.0673f, -7.95f, 41.253f, 0.7484f, 1.5f, 3f, 47f, 0f,   // stair
            12.4527f, -8.25f, 40.825f, 0.7484f, 1.5f, 3f, 49f, 0f,   // stair
            12.8229f, -8.55f, 40.3838f, 0.7484f, 1.5f, 3f, 51f, 0f,   // stair
            13.1775f, -8.85f, 39.9299f, 0.7484f, 1.5f, 3f, 53f, 0f,   // stair
            13.516f, -9.15f, 39.464f, 0.7484f, 1.5f, 3f, 55f, 0f,   // stair
            13.8381f, -9.45f, 38.9865f, 0.7484f, 1.5f, 3f, 57f, 0f,   // stair
            14.1433f, -9.75f, 38.4981f, 0.7484f, 1.5f, 3f, 59f, 0f,   // stair
            14.4312f, -10.05f, 37.9994f, 0.7484f, 1.5f, 3f, 61f, 0f,   // stair
            14.7016f, -10.35f, 37.4908f, 0.7484f, 1.5f, 3f, 63f, 0f,   // stair
            14.9541f, -10.65f, 36.9732f, 0.7484f, 1.5f, 3f, 65f, 0f,   // stair
            15.1883f, -10.95f, 36.4471f, 0.7484f, 1.5f, 3f, 67f, 0f,   // stair
            15.4041f, -11.25f, 35.9131f, 0.7484f, 1.5f, 3f, 69f, 0f,   // stair
            15.6011f, -11.55f, 35.3719f, 0.7484f, 1.5f, 3f, 71f, 0f,   // stair
            15.779f, -11.85f, 34.8241f, 0.7484f, 1.5f, 3f, 73f, 0f,   // stair
            15.9378f, -12.15f, 34.2705f, 0.7484f, 1.5f, 3f, 75f, 0f,   // stair
            16.0771f, -12.45f, 33.7117f, 0.7484f, 1.5f, 3f, 77f, 0f,   // stair
            16.1968f, -12.75f, 33.1483f, 0.7484f, 1.5f, 3f, 79f, 0f,   // stair
            18.5f, -6f, 30f, 1.7191f, 12f, 1f, 90f, 0f,   // stair wall
            18.4296f, -6f, 31.6124f, 1.7191f, 12f, 1f, 85f, 0f,   // stair wall
            18.2189f, -6f, 33.2125f, 1.7191f, 12f, 1f, 80f, 0f,   // stair wall
            17.8696f, -6f, 34.7882f, 1.7191f, 12f, 1f, 75f, 0f,   // stair wall
            17.3843f, -6f, 36.3274f, 1.7191f, 12f, 1f, 70f, 0f,   // stair wall
            16.7667f, -6f, 37.8184f, 1.7191f, 12f, 1f, 65f, 0f,   // stair wall
            16.0215f, -6f, 39.25f, 1.7191f, 12f, 1f, 60f, 0f,   // stair wall
            15.1543f, -6f, 40.6112f, 1.7191f, 12f, 1f, 55f, 0f,   // stair wall
            14.1718f, -6f, 41.8916f, 1.7191f, 12f, 1f, 50f, 0f,   // stair wall
            13.0815f, -6f, 43.0815f, 1.7191f, 12f, 1f, 45f, 0f,   // stair wall
            11.8916f, -6f, 44.1718f, 1.7191f, 12f, 1f, 40f, 0f,   // stair wall
            10.6112f, -6f, 45.1543f, 1.7191f, 12f, 1f, 35f, 0f,   // stair wall
            9.25f, -6f, 46.0215f, 1.7191f, 12f, 1f, 30f, 0f,   // stair wall
            18.2189f, -6f, 26.7875f, 1.7191f, 12f, 1f, -260f, 0f,   // stair wall
            18.4296f, -6f, 28.3876f, 1.7191f, 12f, 1f, -265f, 0f,   // stair wall
            7.8184f, -3f, 46.7667f, 1.7191f, 6f, 1f, 25f, 0f,   // stair wall
            6.3274f, -3f, 47.3843f, 1.7191f, 6f, 1f, 20f, 0f,   // stair wall
            4.7882f, -3f, 47.8696f, 1.7191f, 6f, 1f, 15f, 0f,   // stair wall
            3.2125f, -3f, 48.2189f, 1.7191f, 6f, 1f, 10f, 0f,   // stair wall
            1.6124f, -3f, 48.4296f, 1.7191f, 6f, 1f, 5f, 0f,   // stair wall
            0f, -3f, 48.5f, 1.7191f, 6f, 1f, 0f, 0f,   // stair wall
            16.0099f, -7f, 26.0083f, 0.6f, 10f, 3.2f, 104f, 0f,   // stair wall
            7.3057f, -8.5f, 40.9338f, 1.8952f, 7f, 1.7f, 33.75f, 0f,   // pipes
            5.8161f, -8.5f, 41.7939f, 1.8952f, 7f, 1.7f, 26.25f, 0f,   // pipes
            4.2269f, -8.5f, 42.4521f, 1.8952f, 7f, 1.7f, 18.75f, 0f,   // pipes
            2.5654f, -8.5f, 42.8973f, 1.8952f, 7f, 1.7f, 11.25f, 0f,   // pipes
            -2.5654f, -8.5f, 42.8973f, 1.8952f, 7f, 1.7f, -11.25f, 0f,   // pipes
            -4.2269f, -8.5f, 42.4521f, 1.8952f, 7f, 1.7f, -18.75f, 0f,   // pipes
            -5.8161f, -8.5f, 41.7939f, 1.8952f, 7f, 1.7f, -26.25f, 0f,   // pipes
            -7.3057f, -8.5f, 40.9338f, 1.8952f, 7f, 1.7f, -33.75f, 0f,   // pipes
            23f, -8f, 30f, 7.1692f, 12f, 8f, 90f, 0f,   // rock
            22.2163f, -8f, 35.9528f, 7.1692f, 12f, 8f, 75f, 0f,   // rock
            19.9186f, -8f, 41.5f, 7.1692f, 12f, 8f, 60f, 0f,   // rock
            16.2635f, -8f, 46.2635f, 7.1692f, 12f, 8f, 45f, 0f,   // rock
            11.5f, -8f, 49.9186f, 7.1692f, 12f, 8f, 30f, 0f,   // rock
            -11.5f, -8f, 49.9186f, 7.1692f, 12f, 8f, -30f, 0f,   // rock
            -16.2635f, -8f, 46.2635f, 7.1692f, 12f, 8f, -45f, 0f,   // rock
            -19.9186f, -8f, 41.5f, 7.1692f, 12f, 8f, -60f, 0f,   // rock
            -22.2163f, -8f, 35.9528f, 7.1692f, 12f, 8f, -75f, 0f,   // rock
            -23f, -8f, 30f, 7.1692f, 12f, 8f, -90f, 0f,   // rock
            -22.2163f, -8f, 24.0472f, 7.1692f, 12f, 8f, -105f, 0f,   // rock
            -19.9186f, -8f, 18.5f, 7.1692f, 12f, 8f, -120f, 0f,   // rock
            -16.2635f, -8f, 13.7365f, 7.1692f, 12f, 8f, -135f, 0f,   // rock
            -11.5f, -8f, 10.0814f, 7.1692f, 12f, 8f, -150f, 0f,   // rock
            -5.9528f, -8f, 7.7837f, 7.1692f, 12f, 8f, -165f, 0f,   // rock
            -0f, -8f, 7f, 7.1692f, 12f, 8f, -180f, 0f,   // rock
            5.9528f, -8f, 7.7837f, 7.1692f, 12f, 8f, -195f, 0f,   // rock
            11.5f, -8f, 10.0814f, 7.1692f, 12f, 8f, -210f, 0f,   // rock
            16.2635f, -8f, 13.7365f, 7.1692f, 12f, 8f, -225f, 0f,   // rock
            19.9186f, -8f, 18.5f, 7.1692f, 12f, 8f, -240f, 0f,   // rock
            22.2163f, -8f, 24.0472f, 7.1692f, 12f, 8f, -255f, 0f,   // rock
            -6.5f, -8f, 49.25f, 5f, 12f, 9.5f, 0f, 0f,   // shrine wall
            -2.85f, -9f, 51.5f, 2.3f, 6f, 1f, 0f, 0f,   // shrine wall
            6.5f, -10f, 49.25f, 5f, 8f, 9.5f, 0f, 0f,   // shrine wall
            2.85f, -9f, 51.5f, 2.3f, 6f, 1f, 0f, 0f,   // shrine wall
            0f, -6.75f, 51.5f, 3.4f, 1.5f, 1f, 0f, 0f,   // shrine wall
            -0.5f, -4.25f, 48.25f, 9f, 3.5f, 7.5f, 0f, 0f,   // shrine roof
            6.5f, -4f, 51.8f, 5f, 4f, 4.4f, 0f, 0f,   // shrine wall
            0f, -3.75f, 53.5f, 8f, 3.5f, 3f, 0f, 0f,   // shrine roof
            0f, -11.45f, 48f, 1.2f, 1.1f, 1.2f, 0f, 0f,   // pedestal
            0f, -12.4f, 53.75f, 5.4f, 0.8f, 3.5f, 0f, 0f,   // balcony
            -1.2f, -12.4f, 57.05f, 3f, 0.8f, 3.1f, 0f, 0f,   // balcony
            -2.825f, -11.5f, 55.3f, 0.25f, 1f, 6.6f, 0f, 0f,   // kerb
            -1.2f, -11.5f, 58.725f, 3f, 1f, 0.25f, 0f, 0f,   // kerb
            2.825f, -11.5f, 53.75f, 0.25f, 1f, 3.5f, 0f, 0f,   // kerb
            1.725f, -11.5f, 55.375f, 2.45f, 1f, 0.25f, 0f, 0f,   // kerb
            0f, -17.75f, 30f, 12.8816f, 8.5f, 48f, 90f, 0f,   // rock
            0f, -17.75f, 30f, 12.8816f, 8.5f, 48f, 60f, 0f,   // rock
            0f, -17.75f, 30f, 12.8816f, 8.5f, 48f, 30f, 0f,   // rock
            0f, -17.75f, 30f, 12.8816f, 8.5f, 48f, 0f, 0f,   // rock
            0f, -17.75f, 30f, 12.8816f, 8.5f, 48f, -30f, 0f,   // rock
            0f, -17.75f, 30f, 12.8816f, 8.5f, 48f, -60f, 0f,   // rock
            0f, -26.5f, 30f, 9.9341f, 9f, 37f, 90f, 0f,   // rock
            0f, -26.5f, 30f, 9.9341f, 9f, 37f, 60f, 0f,   // rock
            0f, -26.5f, 30f, 9.9341f, 9f, 37f, 30f, 0f,   // rock
            0f, -26.5f, 30f, 9.9341f, 9f, 37f, 0f, 0f,   // rock
            0f, -26.5f, 30f, 9.9341f, 9f, 37f, -30f, 0f,   // rock
            0f, -26.5f, 30f, 9.9341f, 9f, 37f, -60f, 0f,   // rock
            0f, -35.5f, 30f, 6.7187f, 9f, 25f, 90f, 0f,   // rock
            0f, -35.5f, 30f, 6.7187f, 9f, 25f, 60f, 0f,   // rock
            0f, -35.5f, 30f, 6.7187f, 9f, 25f, 30f, 0f,   // rock
            0f, -35.5f, 30f, 6.7187f, 9f, 25f, 0f, 0f,   // rock
            0f, -35.5f, 30f, 6.7187f, 9f, 25f, -30f, 0f,   // rock
            0f, -35.5f, 30f, 6.7187f, 9f, 25f, -60f, 0f,   // rock
            0f, -44.5f, 30f, 3.5033f, 9f, 13f, 90f, 0f,   // rock
            0f, -44.5f, 30f, 3.5033f, 9f, 13f, 60f, 0f,   // rock
            0f, -44.5f, 30f, 3.5033f, 9f, 13f, 30f, 0f,   // rock
            0f, -44.5f, 30f, 3.5033f, 9f, 13f, 0f, 0f,   // rock
            0f, -44.5f, 30f, 3.5033f, 9f, 13f, -30f, 0f,   // rock
            0f, -44.5f, 30f, 3.5033f, 9f, 13f, -60f, 0f,   // rock
        };
        /// <summary>The five doors (gate, wheel, breach, guardian, shrine): foot (3), turn, width, height.</summary>
        public static readonly float[] DoorData =
        {
            0f, 0f, 4.5f, 0f, 3.4f, 4.5f,
            0f, 0f, 10.5f, 0f, 3.4f, 4.5f,
            -0.288f, 0f, 46.4975f, 90f, 3f, 4.5f,
            0f, -12f, 44.5f, 0f, 3.4f, 4.5f,
            0f, -12f, 51.5f, 0f, 3.4f, 4.5f,
        };
        /// <summary>The two real lights: place (3), range, strength.</summary>
        public static readonly float[] LightData = { 0f, -4.2f, 30f, 24f, 2.4f, 0f, -8.2f, 48f, 10f, 2f };
        /// <summary>Where he wakes: on the porch, inside the wheel door, at the foot of the stair.</summary>
        public static readonly float[] LampData = { 0f, 0f, 1.5f, 0f, 0f, 13.5f, 16.5f, -12f, 30f };
        /// <summary>The walking way on top, from the lip of the porch to the mouth of the stair: place (3).</summary>
        public static readonly float[] RouteTop = { 0f, 0f, -2.7f, 0f, 0f, 8f, 0f, 0f, 8f, -0f, 0f, 8f, 2.2996f, 0f, 8.1205f, 4.5741f, 0f, 8.4808f, 6.7984f, 0f, 9.0768f, 8.9482f, 0f, 9.902f, 11f, 0f, 10.9474f, 12.9313f, 0f, 12.2016f, 14.7209f, 0f, 13.6508f, 16.3492f, 0f, 15.2791f, 17.7984f, 0f, 17.0687f, 19.0526f, 0f, 19f, 20.098f, 0f, 21.0518f, 20.9232f, 0f, 23.2016f, 21.5192f, 0f, 25.4259f, 21.8795f, 0f, 27.7004f, 22f, 0f, 30f, 21.8795f, 0f, 32.2996f, 21.5192f, 0f, 34.5741f, 20.9232f, 0f, 36.7984f, 20.098f, 0f, 38.9482f, 19.0526f, 0f, 41f, 17.7984f, 0f, 42.9313f, 16.3492f, 0f, 44.7209f, 14.7209f, 0f, 46.3492f, 12.9313f, 0f, 47.7984f, 11f, 0f, 49.0526f, 8.9482f, 0f, 50.098f, 6.7984f, 0f, 50.9232f, 4.5741f, 0f, 51.5192f, 2.2996f, 0f, 51.8795f, 0f, 0f, 52f, -2.2996f, 0f, 51.8795f, -4.5741f, 0f, 51.5192f, -6.7984f, 0f, 50.9232f, -8.9482f, 0f, 50.098f, -11f, 0f, 49.0526f, -12.9313f, 0f, 47.7984f, -14.7209f, 0f, 46.3492f, -16.3492f, 0f, 44.7209f, -17.7984f, 0f, 42.9313f, -19.0526f, 0f, 41f, -20.098f, 0f, 38.9482f, -20.9232f, 0f, 36.7984f, -21.5192f, 0f, 34.5741f, -21.8795f, 0f, 32.2996f, -22f, 0f, 30f, -21.8795f, 0f, 27.7004f, -21.5192f, 0f, 25.4259f, -20.9232f, 0f, 23.2016f, -20.098f, 0f, 21.0518f, -19.0526f, 0f, 19f, -17.7984f, 0f, 17.0687f, -16.3492f, 0f, 15.2791f, -14.7209f, 0f, 13.6508f, -12.9313f, 0f, 12.2016f, -11f, 0f, 10.9474f, -8.9482f, 0f, 9.902f, -6.7984f, 0f, 9.0768f, -4.5741f, 0f, 8.4808f, -2.2996f, 0f, 8.1205f, -0f, 0f, 8f, 0f, 0f, 8f, 0f, 0f, 14f, -0f, 0f, 18f, -5.6382f, 0f, 27.9479f, -6.25f, 0f, 40.8253f, -3.4305f, 0f, 46.1394f, -0.288f, 0f, 46.4975f };
        /// <summary>The walking way below, from the foot of the stair to the start of the ribbon: place (3).</summary>
        public static readonly float[] RouteBelow = { 16.2493f, -12f, 32.8652f, 16.5f, -12f, 30f, 12f, -12f, 30f, 4f, -12f, 30f, 0f, -12f, 38f, 0f, -12f, 46f, 2.6f, -12f, 47f, 2.6f, -12f, 49.5f, 0f, -12f, 50.4f, 0f, -12f, 53.5f, -1.2f, -12f, 57f, 0f, -12f, 57f };
        /// <summary>The objects of the place in its own frame; the ids never change. The first two stand on the quay by the first stone.</summary>
        public static ObjSpot[] Objects()
        {
            return new[]
            {
                new ObjSpot { Kind = ObjKind.BridgeSeed, Family = WarFamily.Glass, At = new Vector3(-19.5f, -95f, -37f), Yaw = 90f, Id = 2001, Link = -1 },
                new ObjSpot { Kind = ObjKind.Stele, Family = WarFamily.Glass, At = new Vector3(-19.5f, -95f, -47f), Yaw = 90f, Id = 2002, Link = -1 },
                new ObjSpot { Kind = ObjKind.WheelLock, Family = WarFamily.Storm, At = new Vector3(22.8f, 0f, 30f), Yaw = 270f, Id = 2003, Link = -1 },
                new ObjSpot { Kind = ObjKind.WheelLock, Family = WarFamily.Ember, At = new Vector3(11.4f, 0f, 49.745f), Yaw = 210f, Id = 2004, Link = -1 },
                new ObjSpot { Kind = ObjKind.WheelLock, Family = WarFamily.Void, At = new Vector3(-11.4f, 0f, 49.745f), Yaw = 150f, Id = 2005, Link = -1 },
                new ObjSpot { Kind = ObjKind.WheelLock, Family = WarFamily.Glass, At = new Vector3(-22.8f, 0f, 30f), Yaw = 90f, Id = 2006, Link = -1 },
                new ObjSpot { Kind = ObjKind.WheelLock, Family = WarFamily.Storm, At = new Vector3(-11.4f, 0f, 10.255f), Yaw = 30f, Id = 2007, Link = -1 },
                new ObjSpot { Kind = ObjKind.WheelLock, Family = WarFamily.Void, At = new Vector3(11.4f, 0f, 10.255f), Yaw = 330f, Id = 2008, Link = -1 },
                new ObjSpot { Kind = ObjKind.Prism, Family = WarFamily.Glass, At = new Vector3(9f, -12f, 22f), Yaw = 315f, Id = 2009, Link = -1 },
                new ObjSpot { Kind = ObjKind.EchoChest, Family = WarFamily.Glass, At = new Vector3(7.066f, 0f, 56.37f), Yaw = 195f, Id = 2010, Link = -1 },
                new ObjSpot { Kind = ObjKind.LightCage, Family = WarFamily.Glass, At = new Vector3(7.066f, 0f, 56.37f), Yaw = 195f, Id = 2011, Link = 2010 },
                new ObjSpot { Kind = ObjKind.Node, Family = WarFamily.Glass, At = new Vector3(-26.466f, 0f, 22.908f), Yaw = 0f, Id = 2012, Link = -1 },
                new ObjSpot { Kind = ObjKind.Breakable, Family = WarFamily.Glass, At = new Vector3(-11.5f, 0f, 24f), Yaw = 0f, Id = 2013, Link = -1 },
                new ObjSpot { Kind = ObjKind.Breakable, Family = WarFamily.Glass, At = new Vector3(-9.5f, -12f, 36.5f), Yaw = 0f, Id = 2014, Link = -1 },
                new ObjSpot { Kind = ObjKind.Breakable, Family = WarFamily.Glass, At = new Vector3(3.1f, -12f, 50.2f), Yaw = 0f, Id = 2015, Link = -1 },
            };
        }
    }
}
