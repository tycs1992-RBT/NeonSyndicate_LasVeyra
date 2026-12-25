// Made by tools/look/blender/place_rime.py. Do not change it by hand: change the script and run it again.
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The numbers of Rimehollow in its own frame: origin where he arrives at the front edge of the plinth, x across, y up, z goes in, metres.</summary>
    public static partial class PlaceRimePlan
    {
        /// <summary>Numbers kept for each solid box: middle (3), size (3), turn about the upright axis, tilt about its own x axis.</summary>
        public const int SolidStride = 8;
        public const float DoorHalf = 1.7f, ButteTop = 34f, TierRise = 8.5f, FallFront = 59f, HollowRadius = 14f, HollowZ = 76f, HollowTop = 12f, GuardianRadius = 14f, GuardianZ = 133.4f, GuardianTop = 13f;
        public const float GalleryFrom = 62f, GalleryTo = 90f, GalleryHalf = 4.5f, GalleryRoof = 27.3f, TerraceA = 19.5f, TerraceB = 16.9f, TerraceC = 14.3f, HoleHalf = 3.75f, HoleSill = 19.5f, HoleTop = 27f, PorchLip = 55.5f;
        public const float LandingTo = 96f, LaneFrom = 5f, LaneTo = 9f, StairTo = 111.9f, JunctionTo = 116.4f, ShrineFrom = 150.4f, ShrineTo = 156.9f, StepRise = 0.325f;
        public const float JunctionMid = 114.15f, GuardianDais = 7f, WindSeconds = 20f;
        /// <summary>Triangles of the near parts as they were made (doors counted as often as they stand), and of the far shape.</summary>
        public const int NearTriangles = 59959, FarTriangles = 1656;
        public static readonly Vector3 BreachCentre = new Vector3(0f, 0f, 76f);
        public static readonly Vector3 GuardianCentre = new Vector3(0f, 0f, 133.4f);
        public static readonly Vector3 GuardianSpawn = new Vector3(0f, 0.3f, 140.4f);
        public static readonly Vector3 ShrineSpot = new Vector3(0f, 1.15f, 154.2f);
        public static readonly Vector3 ShortCutEnd = new Vector3(0f, 0f, 50f);
        public static readonly Vector3 GateOutside = new Vector3(0f, 0f, 1f);
        public static readonly Vector3 TakeOff = new Vector3(-19f, 34f, 18.4f);
        public static readonly Vector3 PorchSpot = new Vector3(0f, 19.5f, 58.2f);
        public static readonly Vector3 HoleMiddle = new Vector3(0f, 23f, 59f);
        public static readonly Vector3 SourceAt = new Vector3(2.7f, 20.5f, 64.3f);
        public static readonly Vector3 StillAt = new Vector3(-3.2f, 20.5f, 63.6f);
        public static readonly Vector3 WindAt = new Vector3(-4.2f, 18.5f, 78.9f);
        public static readonly Vector3 WindTo = new Vector3(4.2f, 18.5f, 78.9f);
        public static readonly Vector3 FallTop = new Vector3(0f, 49f, 56f);
        public static readonly Vector3 RibbonAt = new Vector3(0f, 68f, 68f);
        public static readonly Vector3 HollowCentre = new Vector3(0f, 0f, 76f);
        public static readonly Vector3 GalleryEnd = new Vector3(0f, 14.3f, 89.4f);
        public static readonly Vector3 JunctionSpot = new Vector3(3.5f, 0f, 114.15f);
        public static readonly Vector3 OculusAt = new Vector3(0f, 13f, 133.4f);
        /// <summary>Every solid box that never moves (300).</summary>
        public static readonly float[] SolidData =
        {
            0f, -11f, 79f, 70f, 22f, 160f, 0f, 0f,   // plinth
            -19f, 4.25f, 13.5f, 12.4f, 8.5f, 21f, 0f, 0f,   // butte
            -19f, 8.5f, 13.875f, 12.4f, 17f, 17.25f, 0f, 0f,   // butte
            -19f, 12.75f, 14.45f, 12.4f, 25.5f, 13.9f, 0f, 0f,   // butte
            -18.9f, 17f, 14.975f, 11.4f, 34f, 10.45f, 0f, 0f,   // butte
            -26.9f, 6.7f, 4.45f, 3.4f, 13.4f, 5.1f, 0f, 0f,   // butte
            -26.6f, 10.6f, 9.5f, 2.8f, 21.2f, 5f, 0f, 0f,   // butte
            -26.4f, 14.8f, 15.7f, 2.4f, 29.6f, 7.4f, 0f, 0f,   // butte
            -30f, 3.4f, 7f, 2.8f, 6.8f, 5.2f, 0f, 0f,   // butte
            -29.5f, 7.8f, 12.7f, 3f, 15.6f, 6.2f, 0f, 0f,   // butte
            -28.9f, 5.1f, 18.9f, 2.6f, 10.2f, 6.2f, 0f, 0f,   // butte
            -26.4f, 9f, 22f, 2.4f, 18f, 5.2f, 0f, 0f,   // butte
            -32.2f, 2f, 11.3f, 2.4f, 4f, 5.4f, 0f, 0f,   // butte
            -31.1f, 2.6f, 18.1f, 1.8f, 5.2f, 4.6f, 0f, 0f,   // butte
            -29.5f, 1.8f, 2.8f, 1.8f, 3.6f, 3.2f, 0f, 0f,   // butte
            -11.3f, 2.8f, 4.05f, 3f, 5.6f, 2.7f, 0f, 0f,   // butte
            -11.5f, 6.6f, 7.5f, 2.6f, 13.2f, 4.2f, 0f, 0f,   // butte
            -11.7f, 11.2f, 12.3f, 2.2f, 22.4f, 5.4f, 0f, 0f,   // butte
            -11.9f, 15.1f, 17.8f, 1.8f, 30.2f, 5.6f, 0f, 0f,   // butte
            -8.7f, 1.6f, 6.3f, 2.2f, 3.2f, 4.6f, 0f, 0f,   // butte
            -9f, 4.8f, 11.3f, 2.4f, 9.6f, 5.4f, 0f, 0f,   // butte
            -9.5f, 8.2f, 16.7f, 2.2f, 16.4f, 5.4f, 0f, 0f,   // butte
            -10.8f, 5.7f, 22.6f, 4f, 11.4f, 4f, 0f, 0f,   // butte
            -7.5f, 2.5f, 17.5f, 1.8f, 5f, 5f, 0f, 0f,   // butte
            -21f, 14.2f, 21.8f, 6f, 28.4f, 3.2f, 0f, 0f,   // butte
            -15.5f, 11.5f, 21.4f, 5f, 23f, 2.4f, 0f, 0f,   // butte
            -18.5f, 7.4f, 24.7f, 7f, 14.8f, 2.6f, 0f, 0f,   // butte
            -24.8f, 3.8f, 25.4f, 5.6f, 7.6f, 2.8f, 0f, 0f,   // butte
            -12.5f, 2.3f, 25.3f, 5f, 4.6f, 2.6f, 0f, 0f,   // butte
            -17.5f, 2.9f, 27f, 4f, 5.8f, 2f, 0f, 0f,   // butte
            -23.6f, 18.6f, 13.1f, 2f, 37.2f, 4.6f, 0f, 0f,   // butte
            -23.8f, 20f, 17.8f, 1.6f, 40f, 4.8f, 0f, 0f,   // butte
            -14f, 18.3f, 12.7f, 1.6f, 36.6f, 3.8f, 0f, 0f,   // butte
            -6.35f, 3f, 57f, 9.3f, 6f, 4f, 0f, 0f,   // fall foot
            6.35f, 3f, 57f, 9.3f, 6f, 4f, 0f, 0f,   // fall foot
            0f, 5.5f, 57f, 3.4f, 1f, 4f, 0f, 0f,   // fall foot
            15.5f, 5.1f, 76f, 4.5362f, 14.2f, 3f, 90f, 0f,   // hollow
            14.9719f, 5.1f, 80.0117f, 4.5362f, 14.2f, 3f, 75f, 0f,   // hollow
            13.4234f, 5.1f, 83.75f, 4.5362f, 14.2f, 3f, 60f, 0f,   // hollow
            10.9602f, 5.1f, 86.9602f, 4.5362f, 14.2f, 3f, 45f, 0f,   // hollow
            7.75f, 5.1f, 89.4234f, 4.5362f, 14.2f, 3f, 30f, 0f,   // hollow
            -7.75f, 5.1f, 89.4234f, 4.5362f, 14.2f, 3f, -30f, 0f,   // hollow
            -10.9602f, 5.1f, 86.9602f, 4.5362f, 14.2f, 3f, -45f, 0f,   // hollow
            -13.4234f, 5.1f, 83.75f, 4.5362f, 14.2f, 3f, -60f, 0f,   // hollow
            -14.9719f, 5.1f, 80.0117f, 4.5362f, 14.2f, 3f, -75f, 0f,   // hollow
            -15.5f, 5.1f, 76f, 4.5362f, 14.2f, 3f, -90f, 0f,   // hollow
            -14.9719f, 5.1f, 71.9883f, 4.5362f, 14.2f, 3f, -105f, 0f,   // hollow
            -13.4234f, 5.1f, 68.25f, 4.5362f, 14.2f, 3f, -120f, 0f,   // hollow
            -10.9602f, 5.1f, 65.0398f, 4.5362f, 14.2f, 3f, -135f, 0f,   // hollow
            -7.75f, 5.1f, 62.5766f, 4.5362f, 14.2f, 3f, -150f, 0f,   // hollow
            7.75f, 5.1f, 62.5766f, 4.5362f, 14.2f, 3f, -210f, 0f,   // hollow
            10.9602f, 5.1f, 65.0398f, 4.5362f, 14.2f, 3f, -225f, 0f,   // hollow
            13.4234f, 5.1f, 68.25f, 4.5362f, 14.2f, 3f, -240f, 0f,   // hollow
            14.9719f, 5.1f, 71.9883f, 4.5362f, 14.2f, 3f, -255f, 0f,   // hollow
            -2.45f, 5.1f, 60.5518f, 1.5f, 14.2f, 3.1036f, 0f, 0f,   // hollow jamb
            -3.95f, 5.1f, 60.6853f, 1.5f, 14.2f, 3.3706f, 0f, 0f,   // hollow jamb
            -5.7305f, 5.1f, 60.9063f, 2.061f, 14.2f, 3.8125f, 0f, 0f,   // hollow jamb
            2.45f, 5.1f, 60.5518f, 1.5f, 14.2f, 3.1036f, 0f, 0f,   // hollow jamb
            3.95f, 5.1f, 60.6853f, 1.5f, 14.2f, 3.3706f, 0f, 0f,   // hollow jamb
            5.7305f, 5.1f, 60.9063f, 2.061f, 14.2f, 3.8125f, 0f, 0f,   // hollow jamb
            0f, 8.6f, 60.575f, 3.4f, 7.2f, 3.15f, 0f, 0f,   // hollow lintel
            -2.45f, 5.1f, 91.4482f, 1.5f, 14.2f, 3.1036f, 0f, 0f,   // hollow jamb
            -3.95f, 5.1f, 91.3147f, 1.5f, 14.2f, 3.3706f, 0f, 0f,   // hollow jamb
            -5.7305f, 5.1f, 91.0937f, 2.061f, 14.2f, 3.8125f, 0f, 0f,   // hollow jamb
            2.45f, 5.1f, 91.4482f, 1.5f, 14.2f, 3.1036f, 0f, 0f,   // hollow jamb
            3.95f, 5.1f, 91.3147f, 1.5f, 14.2f, 3.3706f, 0f, 0f,   // hollow jamb
            5.7305f, 5.1f, 91.0937f, 2.061f, 14.2f, 3.8125f, 0f, 0f,   // hollow jamb
            0f, 8.6f, 91.425f, 3.4f, 7.2f, 3.15f, 0f, 0f,   // hollow lintel
            -17.75f, 6.1f, 76f, 2.5f, 12.2f, 34f, 0f, 0f,   // horn foot
            -14.25f, 6.1f, 62f, 9.5f, 12.2f, 6f, 0f, 0f,   // horn foot
            -14.25f, 6.1f, 90f, 9.5f, 12.2f, 6f, 0f, 0f,   // horn foot
            17.75f, 6.1f, 76f, 2.5f, 12.2f, 34f, 0f, 0f,   // horn foot
            14.25f, 6.1f, 62f, 9.5f, 12.2f, 6f, 0f, 0f,   // horn foot
            14.25f, 6.1f, 90f, 9.5f, 12.2f, 6f, 0f, 0f,   // horn foot
            0f, 13.25f, 76f, 38f, 2.1f, 34f, 0f, 0f,   // cap
            0f, 16.9f, 65.1f, 9f, 5.2f, 12.2f, 0f, 0f,   // terrace
            0f, 17.0625f, 72.8f, 9f, 0.325f, 3.2f, 0f, 0f,   // flight
            0f, 17.225f, 72.6f, 9f, 0.65f, 2.8f, 0f, 0f,   // flight
            0f, 17.3875f, 72.4f, 9f, 0.975f, 2.4f, 0f, 0f,   // flight
            0f, 17.55f, 72.2f, 9f, 1.3f, 2f, 0f, 0f,   // flight
            0f, 17.7125f, 72f, 9f, 1.625f, 1.6f, 0f, 0f,   // flight
            0f, 17.875f, 71.8f, 9f, 1.95f, 1.2f, 0f, 0f,   // flight
            0f, 18.0375f, 71.6f, 9f, 2.275f, 0.8f, 0f, 0f,   // flight
            0f, 18.2f, 71.4f, 9f, 2.6f, 0.4f, 0f, 0f,   // flight
            0f, 15.6f, 76.4f, 9f, 2.6f, 10.4f, 0f, 0f,   // terrace
            0f, 14.4625f, 83.2f, 9f, 0.325f, 3.2f, 0f, 0f,   // flight
            0f, 14.625f, 83f, 9f, 0.65f, 2.8f, 0f, 0f,   // flight
            0f, 14.7875f, 82.8f, 9f, 0.975f, 2.4f, 0f, 0f,   // flight
            0f, 14.95f, 82.6f, 9f, 1.3f, 2f, 0f, 0f,   // flight
            0f, 15.1125f, 82.4f, 9f, 1.625f, 1.6f, 0f, 0f,   // flight
            0f, 15.275f, 82.2f, 9f, 1.95f, 1.2f, 0f, 0f,   // flight
            0f, 15.4375f, 82f, 9f, 2.275f, 0.8f, 0f, 0f,   // flight
            0f, 15.6f, 81.8f, 9f, 2.6f, 0.4f, 0f, 0f,   // flight
            -10.05f, 22.65f, 74.2f, 11.1f, 16.7f, 31.6f, 0f, 0f,   // horn
            -4.125f, 23.4f, 59.45f, 0.75f, 7.8f, 2.1f, 0f, 0f,   // hole jamb
            -3.1f, 23.4f, 70.6f, 2.8f, 7.8f, 1.2f, 0f, 0f,   // ice door wall
            -3.1f, 22.1f, 81f, 2.8f, 10.4f, 1.2f, 0f, 0f,   // ice door wall
            -3.1f, 20.8f, 91.5f, 2.8f, 13f, 3f, 0f, 0f,   // end wall
            10.05f, 22.65f, 74.2f, 11.1f, 16.7f, 31.6f, 0f, 0f,   // horn
            4.125f, 23.4f, 59.45f, 0.75f, 7.8f, 2.1f, 0f, 0f,   // hole jamb
            3.1f, 23.4f, 70.6f, 2.8f, 7.8f, 1.2f, 0f, 0f,   // ice door wall
            3.1f, 22.1f, 81f, 2.8f, 10.4f, 1.2f, 0f, 0f,   // ice door wall
            3.1f, 20.8f, 91.5f, 2.8f, 13f, 3f, 0f, 0f,   // end wall
            0f, 27.15f, 59.05f, 9f, 0.3f, 2.9f, 0f, 0f,   // hole lintel
            0f, 25.9f, 70.6f, 3.4f, 2.8f, 1.2f, 0f, 0f,   // ice door wall
            0f, 24.6f, 81f, 3.4f, 5.4f, 1.2f, 0f, 0f,   // ice door wall
            0f, 23.3f, 91.5f, 3.4f, 8f, 3f, 0f, 0f,   // end wall
            0f, 29.15f, 73.8f, 9f, 3.7f, 32.4f, 0f, 0f,   // horn
            17.4f, 20.9f, 62.05f, 3.6f, 13.2f, 6.9f, 0f, 0f,   // horn
            17.4f, 24.4f, 69.25f, 3.6f, 20.2f, 7.5f, 0f, 0f,   // horn
            17.4f, 22.15f, 76.5f, 3.6f, 15.7f, 7f, 0f, 0f,   // horn
            17.4f, 19.65f, 83.25f, 3.6f, 10.7f, 6.5f, 0f, 0f,   // horn
            17.4f, 16.65f, 89.85f, 3.6f, 4.7f, 6.7f, 0f, 0f,   // horn
            -17.4f, 18.15f, 61.05f, 3.6f, 7.7f, 4.9f, 0f, 0f,   // horn
            -17.4f, 21.65f, 67.25f, 3.6f, 14.7f, 7.5f, 0f, 0f,   // horn
            -17.4f, 25.15f, 74.5f, 3.6f, 21.7f, 7f, 0f, 0f,   // horn
            -17.4f, 20.65f, 81.75f, 3.6f, 12.7f, 7.5f, 0f, 0f,   // horn
            -17.4f, 17.65f, 89.35f, 3.6f, 6.7f, 7.7f, 0f, 0f,   // horn
            -10.05f, 20.15f, 91.6f, 11.1f, 11.7f, 3.2f, 0f, 0f,   // horn
            0f, 29.9f, 91.6f, 9f, 5.2f, 3.2f, 0f, 0f,   // horn
            10.05f, 21.4f, 91.6f, 11.1f, 14.2f, 3.2f, 0f, 0f,   // horn
            -13.3f, 36.25f, 61.1f, 4.6f, 10.5f, 7.8f, 0f, 0f,   // horn
            -13.3f, 38f, 69.25f, 4.6f, 14f, 8.5f, 0f, 0f,   // horn
            -13.3f, 34.5f, 77.75f, 4.6f, 7f, 8.5f, 0f, 0f,   // horn
            -13.3f, 32.75f, 86f, 4.6f, 3.5f, 8f, 0f, 0f,   // horn
            13.3f, 34.5f, 60.35f, 4.6f, 7f, 6.3f, 0f, 0f,   // horn
            13.3f, 37.25f, 67.75f, 4.6f, 12.5f, 8.5f, 0f, 0f,   // horn
            13.3f, 35.5f, 76f, 4.6f, 9f, 8f, 0f, 0f,   // horn
            13.3f, 33.25f, 85f, 4.6f, 4.5f, 10f, 0f, 0f,   // horn
            -7f, 34.5f, 87f, 8f, 7f, 6f, 0f, 0f,   // horn
            0.5f, 36f, 87f, 7f, 10f, 6f, 0f, 0f,   // horn
            7.5f, 34f, 87f, 7f, 6f, 6f, 0f, 0f,   // horn
            -8.25f, 39.25f, 61.6f, 5.5f, 16.5f, 8.8f, 0f, 0f,   // horn
            8.25f, 38f, 61.6f, 5.5f, 14f, 8.8f, 0f, 0f,   // horn
            0f, 40.5f, 63.6f, 11f, 19f, 12.8f, 0f, 0f,   // horn
            -7.5f, 40f, 71f, 7f, 18f, 10f, 0f, 0f,   // horn
            7.5f, 39f, 71f, 7f, 16f, 10f, 0f, 0f,   // horn
            0f, 39.25f, 74f, 8f, 16.5f, 8f, 0f, 0f,   // horn
            -5.5f, 37f, 80f, 11f, 12f, 8f, 0f, 0f,   // horn
            5.5f, 37.75f, 80f, 11f, 13.5f, 8f, 0f, 0f,   // horn
            -3.8f, 50.1f, 57.2f, 3.6f, 7.8f, 7.6f, 0f, 0f,   // horn
            0f, 51.85f, 57.7f, 4f, 11.3f, 8.6f, 0f, 0f,   // horn
            3.8f, 50.6f, 56.7f, 3.6f, 8.8f, 6.6f, 0f, 0f,   // horn
            0f, 50.5f, 65f, 7f, 5f, 6f, 0f, 0f,   // horn
            15.3f, 4.5f, 57.3f, 3.4f, 9f, 2.6f, 0f, 0f,   // horn
            18.1f, 7f, 57.8f, 2.2f, 14f, 1.6f, 0f, 0f,   // horn
            -15.6f, 3.2f, 57.3f, 4f, 6.4f, 2.6f, 0f, 0f,   // horn
            -18.4f, 6f, 57.8f, 1.6f, 12f, 1.6f, 0f, 0f,   // horn
            20.4f, 3.8f, 64.5f, 2.4f, 7.6f, 7f, 0f, 0f,   // horn
            20.6f, 11.7f, 72f, 2.8f, 23.4f, 8f, 0f, 0f,   // horn
            20.1f, 2.5f, 79.5f, 1.8f, 5f, 7f, 0f, 0f,   // horn
            22.9f, 1.8f, 72f, 1.8f, 3.6f, 6f, 0f, 0f,   // horn
            -20.5f, 5.8f, 63f, 2.6f, 11.6f, 6f, 0f, 0f,   // horn
            -20.8f, 2.9f, 69.5f, 3.2f, 5.8f, 7f, 0f, 0f,   // horn
            -20.4f, 12.7f, 77f, 2.4f, 25.4f, 8f, 0f, 0f,   // horn
            -22.8f, 1.5f, 63.5f, 2f, 3f, 5f, 0f, 0f,   // horn
            17.1f, 4.2f, 94.3f, 4.2f, 8.4f, 2.2f, 0f, 0f,   // horn
            -15.6f, 3.1f, 94.4f, 7.2f, 6.2f, 2.4f, 0f, 0f,   // horn
            0f, 18.9f, 57.25f, 9f, 1.2f, 3.5f, 0f, 0f,   // porch
            0f, 19.95f, 67.2f, 0.9f, 0.9f, 0.9f, 0f, 0f,   // brazier
            0f, 17.35f, 76.3f, 0.9f, 0.9f, 0.9f, 0f, 0f,   // brazier
            0f, 17.35f, 78.9f, 0.9f, 0.9f, 0.9f, 0f, 0f,   // brazier
            0f, 14.75f, 86.3f, 0.9f, 0.9f, 0.9f, 0f, 0f,   // brazier
            0f, 14.75f, 88.4f, 0.9f, 0.9f, 0.9f, 0f, 0f,   // brazier
            2.7f, 20f, 64.3f, 1.6f, 1f, 1.6f, 0f, 0f,   // great fire
            -3.2f, 20f, 63.6f, 0.9f, 1f, 0.9f, 0f, 0f,   // cold stone
            -2.6f, 2.5f, 102.45f, 1.8f, 5f, 18.9f, 0f, 0f,   // passage wall
            3.35f, 2.5f, 102.45f, 3.3f, 5f, 18.9f, 0f, 0f,   // passage wall
            0.75f, 9.65f, 94.5f, 8.5f, 9.3f, 3f, 0f, 0f,   // landing
            7f, 7.15f, 94.5f, 4f, 14.3f, 3f, 0f, 0f,   // landing
            -2.75f, 16.8f, 94.5f, 1.5f, 5f, 3f, 0f, 0f,   // landing wall
            3.5f, 20.15f, 94.5f, 14f, 1.7f, 3f, 0f, 0f,   // landing roof
            0.75f, 13f, 103.95f, 8.5f, 16f, 15.9f, 0f, 0f,   // tail
            7f, 0.1625f, 103.95f, 4f, 0.325f, 15.9f, 0f, 0f,   // stair
            7f, 0.325f, 103.7693f, 4f, 0.65f, 15.5386f, 0f, 0f,   // stair
            7f, 0.4875f, 103.5886f, 4f, 0.975f, 15.1773f, 0f, 0f,   // stair
            7f, 0.65f, 103.408f, 4f, 1.3f, 14.8159f, 0f, 0f,   // stair
            7f, 0.8125f, 103.2273f, 4f, 1.625f, 14.4545f, 0f, 0f,   // stair
            7f, 0.975f, 103.0466f, 4f, 1.95f, 14.0932f, 0f, 0f,   // stair
            7f, 1.1375f, 102.8659f, 4f, 2.275f, 13.7318f, 0f, 0f,   // stair
            7f, 1.3f, 102.6852f, 4f, 2.6f, 13.3705f, 0f, 0f,   // stair
            7f, 1.4625f, 102.5045f, 4f, 2.925f, 13.0091f, 0f, 0f,   // stair
            7f, 1.625f, 102.3239f, 4f, 3.25f, 12.6477f, 0f, 0f,   // stair
            7f, 1.7875f, 102.1432f, 4f, 3.575f, 12.2864f, 0f, 0f,   // stair
            7f, 1.95f, 101.9625f, 4f, 3.9f, 11.925f, 0f, 0f,   // stair
            7f, 2.1125f, 101.7818f, 4f, 4.225f, 11.5636f, 0f, 0f,   // stair
            7f, 2.275f, 101.6011f, 4f, 4.55f, 11.2023f, 0f, 0f,   // stair
            7f, 2.4375f, 101.4205f, 4f, 4.875f, 10.8409f, 0f, 0f,   // stair
            7f, 2.6f, 101.2398f, 4f, 5.2f, 10.4795f, 0f, 0f,   // stair
            7f, 2.7625f, 101.0591f, 4f, 5.525f, 10.1182f, 0f, 0f,   // stair
            7f, 2.925f, 100.8784f, 4f, 5.85f, 9.7568f, 0f, 0f,   // stair
            7f, 3.0875f, 100.6977f, 4f, 6.175f, 9.3955f, 0f, 0f,   // stair
            7f, 3.25f, 100.517f, 4f, 6.5f, 9.0341f, 0f, 0f,   // stair
            7f, 3.4125f, 100.3364f, 4f, 6.825f, 8.6727f, 0f, 0f,   // stair
            7f, 3.575f, 100.1557f, 4f, 7.15f, 8.3114f, 0f, 0f,   // stair
            7f, 3.7375f, 99.975f, 4f, 7.475f, 7.95f, 0f, 0f,   // stair
            7f, 3.9f, 99.7943f, 4f, 7.8f, 7.5886f, 0f, 0f,   // stair
            7f, 4.0625f, 99.6136f, 4f, 8.125f, 7.2273f, 0f, 0f,   // stair
            7f, 4.225f, 99.433f, 4f, 8.45f, 6.8659f, 0f, 0f,   // stair
            7f, 4.3875f, 99.2523f, 4f, 8.775f, 6.5045f, 0f, 0f,   // stair
            7f, 4.55f, 99.0716f, 4f, 9.1f, 6.1432f, 0f, 0f,   // stair
            7f, 4.7125f, 98.8909f, 4f, 9.425f, 5.7818f, 0f, 0f,   // stair
            7f, 4.875f, 98.7102f, 4f, 9.75f, 5.4205f, 0f, 0f,   // stair
            7f, 5.0375f, 98.5295f, 4f, 10.075f, 5.0591f, 0f, 0f,   // stair
            7f, 5.2f, 98.3489f, 4f, 10.4f, 4.6977f, 0f, 0f,   // stair
            7f, 5.3625f, 98.1682f, 4f, 10.725f, 4.3364f, 0f, 0f,   // stair
            7f, 5.525f, 97.9875f, 4f, 11.05f, 3.975f, 0f, 0f,   // stair
            7f, 5.6875f, 97.8068f, 4f, 11.375f, 3.6136f, 0f, 0f,   // stair
            7f, 5.85f, 97.6261f, 4f, 11.7f, 3.2523f, 0f, 0f,   // stair
            7f, 6.0125f, 97.4455f, 4f, 12.025f, 2.8909f, 0f, 0f,   // stair
            7f, 6.175f, 97.2648f, 4f, 12.35f, 2.5295f, 0f, 0f,   // stair
            7f, 6.3375f, 97.0841f, 4f, 12.675f, 2.1682f, 0f, 0f,   // stair
            7f, 6.5f, 96.9034f, 4f, 13f, 1.8068f, 0f, 0f,   // stair
            7f, 6.6625f, 96.7227f, 4f, 13.325f, 1.4455f, 0f, 0f,   // stair
            7f, 6.825f, 96.542f, 4f, 13.65f, 1.0841f, 0f, 0f,   // stair
            7f, 6.9875f, 96.3614f, 4f, 13.975f, 0.7227f, 0f, 0f,   // stair
            7f, 7.15f, 96.1807f, 4f, 14.3f, 0.3614f, 0f, 0f,   // stair
            9.75f, 10.5f, 104.7f, 1.5f, 21f, 23.4f, 0f, 0f,   // lane wall
            7f, 20.1125f, 97.9875f, 4f, 1.775f, 3.975f, 0f, 0f,   // stair roof
            7f, 18.325f, 101.9625f, 4f, 5.35f, 3.975f, 0f, 0f,   // stair roof
            7f, 16.5375f, 105.9375f, 4f, 8.925f, 3.975f, 0f, 0f,   // stair roof
            7f, 14.75f, 109.9125f, 4f, 12.5f, 3.975f, 0f, 0f,   // stair roof
            3.5f, 13.25f, 114.15f, 14f, 15.5f, 4.5f, 0f, 0f,   // junction roof
            -2.75f, 2.75f, 114.15f, 1.5f, 5.5f, 4.5f, 0f, 0f,   // junction wall
            -1.85f, 5.25f, 104.7f, 0.3f, 0.5f, 23.4f, 0f, 0f,   // junction wall
            3.35f, 5.25f, 114.15f, 3.3f, 0.5f, 4.5f, 0f, 0f,   // junction wall
            15.5f, 5.6f, 133.4f, 4.5362f, 15.2f, 3f, 90f, 0f,   // guardian
            14.9719f, 5.6f, 137.4117f, 4.5362f, 15.2f, 3f, 75f, 0f,   // guardian
            13.4234f, 5.6f, 141.15f, 4.5362f, 15.2f, 3f, 60f, 0f,   // guardian
            10.9602f, 5.6f, 144.3602f, 4.5362f, 15.2f, 3f, 45f, 0f,   // guardian
            7.75f, 5.6f, 146.8234f, 4.5362f, 15.2f, 3f, 30f, 0f,   // guardian
            -7.75f, 5.6f, 146.8234f, 4.5362f, 15.2f, 3f, -30f, 0f,   // guardian
            -10.9602f, 5.6f, 144.3602f, 4.5362f, 15.2f, 3f, -45f, 0f,   // guardian
            -13.4234f, 5.6f, 141.15f, 4.5362f, 15.2f, 3f, -60f, 0f,   // guardian
            -14.9719f, 5.6f, 137.4117f, 4.5362f, 15.2f, 3f, -75f, 0f,   // guardian
            -15.5f, 5.6f, 133.4f, 4.5362f, 15.2f, 3f, -90f, 0f,   // guardian
            -14.9719f, 5.6f, 129.3883f, 4.5362f, 15.2f, 3f, -105f, 0f,   // guardian
            -13.4234f, 5.6f, 125.65f, 4.5362f, 15.2f, 3f, -120f, 0f,   // guardian
            -10.9602f, 5.6f, 122.4398f, 4.5362f, 15.2f, 3f, -135f, 0f,   // guardian
            -7.75f, 5.6f, 119.9766f, 4.5362f, 15.2f, 3f, -150f, 0f,   // guardian
            7.75f, 5.6f, 119.9766f, 4.5362f, 15.2f, 3f, -210f, 0f,   // guardian
            10.9602f, 5.6f, 122.4398f, 4.5362f, 15.2f, 3f, -225f, 0f,   // guardian
            13.4234f, 5.6f, 125.65f, 4.5362f, 15.2f, 3f, -240f, 0f,   // guardian
            14.9719f, 5.6f, 129.3883f, 4.5362f, 15.2f, 3f, -255f, 0f,   // guardian
            -2.45f, 5.6f, 117.9518f, 1.5f, 15.2f, 3.1036f, 0f, 0f,   // guardian jamb
            -3.95f, 5.6f, 118.0853f, 1.5f, 15.2f, 3.3706f, 0f, 0f,   // guardian jamb
            -5.7305f, 5.6f, 118.3063f, 2.061f, 15.2f, 3.8125f, 0f, 0f,   // guardian jamb
            2.45f, 5.6f, 117.9518f, 1.5f, 15.2f, 3.1036f, 0f, 0f,   // guardian jamb
            3.95f, 5.6f, 118.0853f, 1.5f, 15.2f, 3.3706f, 0f, 0f,   // guardian jamb
            5.7305f, 5.6f, 118.3063f, 2.061f, 15.2f, 3.8125f, 0f, 0f,   // guardian jamb
            0f, 9.1f, 117.975f, 3.4f, 8.2f, 3.15f, 0f, 0f,   // guardian lintel
            -2.45f, 5.6f, 148.8482f, 1.5f, 15.2f, 3.1036f, 0f, 0f,   // guardian jamb
            -3.95f, 5.6f, 148.7147f, 1.5f, 15.2f, 3.3706f, 0f, 0f,   // guardian jamb
            -5.7305f, 5.6f, 148.4937f, 2.061f, 15.2f, 3.8125f, 0f, 0f,   // guardian jamb
            2.45f, 5.6f, 148.8482f, 1.5f, 15.2f, 3.1036f, 0f, 0f,   // guardian jamb
            3.95f, 5.6f, 148.7147f, 1.5f, 15.2f, 3.3706f, 0f, 0f,   // guardian jamb
            5.7305f, 5.6f, 148.4937f, 2.061f, 15.2f, 3.8125f, 0f, 0f,   // guardian jamb
            0f, 9.1f, 148.825f, 3.4f, 8.2f, 3.15f, 0f, 0f,   // guardian lintel
            0f, 13.8f, 133.4f, 9.2375f, 1.2f, 34.4f, 90f, 0f,   // guardian cap
            0f, 13.8f, 133.4f, 9.2375f, 1.2f, 34.4f, 60f, 0f,   // guardian cap
            0f, 13.8f, 133.4f, 9.2375f, 1.2f, 34.4f, 30f, 0f,   // guardian cap
            0f, 13.8f, 133.4f, 9.2375f, 1.2f, 34.4f, 0f, 0f,   // guardian cap
            0f, 13.8f, 133.4f, 9.2375f, 1.2f, 34.4f, -30f, 0f,   // guardian cap
            0f, 13.8f, 133.4f, 9.2375f, 1.2f, 34.4f, -60f, 0f,   // guardian cap
            0f, 15.7f, 133.4f, 7.6298f, 2.6f, 28.4f, 90f, 0f,   // guardian cap
            0f, 15.7f, 133.4f, 7.6298f, 2.6f, 28.4f, 60f, 0f,   // guardian cap
            0f, 15.7f, 133.4f, 7.6298f, 2.6f, 28.4f, 30f, 0f,   // guardian cap
            0f, 15.7f, 133.4f, 7.6298f, 2.6f, 28.4f, 0f, 0f,   // guardian cap
            0f, 15.7f, 133.4f, 7.6298f, 2.6f, 28.4f, -30f, 0f,   // guardian cap
            0f, 15.7f, 133.4f, 7.6298f, 2.6f, 28.4f, -60f, 0f,   // guardian cap
            -0.95f, 23.2f, 96.6f, 5.1f, 4.4f, 6.8f, 0f, 0f,   // ridge
            3.9f, 24.5f, 95.8f, 4.6f, 7f, 5.2f, 0f, 0f,   // ridge
            8.35f, 22.3f, 97.3f, 4.3f, 2.6f, 8.2f, 0f, 0f,   // ridge
            6f, 22.6f, 104.7f, 5.2f, 3.2f, 6.6f, 0f, 0f,   // ridge
            -1.25f, 21.9f, 107f, 4.5f, 1.8f, 6f, 0f, 0f,   // ridge
            -3.5f, 18.3f, 127f, 5f, 2.6f, 6f, 0f, 0f,   // ridge
            5.5f, 18f, 138f, 5f, 2f, 6f, 0f, 0f,   // ridge
            -7.5f, 17.7f, 140f, 5f, 1.4f, 6f, 0f, 0f,   // ridge
            -5.3f, 9.95f, 156.5f, 3.4f, 2.9f, 3.8f, 0f, 0f,   // ridge
            5.5f, 9.25f, 155.5f, 3f, 1.5f, 5.8f, 0f, 0f,   // ridge
            8.35f, 2.75f, 117.4f, 4.3f, 5.5f, 2f, 0f, 0f,   // junction wall
            0f, 0.15f, 140.4f, 1.8956f, 0.3f, 7f, 90f, 0f,   // dais
            0f, 0.15f, 140.4f, 1.8956f, 0.3f, 7f, 60f, 0f,   // dais
            0f, 0.15f, 140.4f, 1.8956f, 0.3f, 7f, 30f, 0f,   // dais
            0f, 0.15f, 140.4f, 1.8956f, 0.3f, 7f, 0f, 0f,   // dais
            0f, 0.15f, 140.4f, 1.8956f, 0.3f, 7f, -30f, 0f,   // dais
            0f, 0.15f, 140.4f, 1.8956f, 0.3f, 7f, -60f, 0f,   // dais
            11.4f, 6.5f, 133.4f, 1.7f, 13f, 1.7f, 0f, 0f,   // pillar
            5.7f, 6.5f, 143.2727f, 1.7f, 13f, 1.7f, 60f, 0f,   // pillar
            -5.7f, 6.5f, 143.2727f, 1.7f, 13f, 1.7f, 120f, 0f,   // pillar
            -11.4f, 6.5f, 133.4f, 1.7f, 13f, 1.7f, 180f, 0f,   // pillar
            -5.7f, 6.5f, 123.5273f, 1.7f, 13f, 1.7f, 240f, 0f,   // pillar
            5.7f, 6.5f, 123.5273f, 1.7f, 13f, 1.7f, 300f, 0f,   // pillar
            -6f, 4.25f, 154.4f, 2f, 8.5f, 8f, 0f, 0f,   // shrine wall
            6f, 4.25f, 154.4f, 2f, 8.5f, 8f, 0f, 0f,   // shrine wall
            0f, 4.25f, 157.65f, 14f, 8.5f, 1.5f, 0f, 0f,   // shrine wall
            -3.2f, 0.4f, 156f, 0.8f, 0.8f, 0.8f, 0f, 0f,   // shrine bowl
            3.2f, 0.4f, 156f, 0.8f, 0.8f, 0.8f, 0f, 0f,   // shrine bowl
            0f, 7.75f, 153.65f, 10f, 1.5f, 6.5f, 0f, 0f,   // shrine roof
            0f, 0.55f, 154.2f, 1.2f, 1.1f, 1.2f, 0f, 0f,   // pedestal
        };
        /// <summary>Five stones that shut a way: 0 the outer ice at the foot of the fall, 1 the end of the gallery, 2 the guardian door, 3 the shrine door, 4 the inner ice of the fall; middle (3) and size (3) when shut. Rows 0 and 4 together are the short cut.</summary>
        public static readonly float[] DoorData =
        {
            0f, 2.5f, 59.5f, 3.4f, 5f, 0.8f,
            0f, 16.8f, 90.45f, 3.4f, 5f, 0.9f,
            0f, 2.5f, 117f, 3.4f, 5f, 0.9f,
            0f, 2.5f, 148f, 3.4f, 5f, 0.9f,
            0f, 2.5f, 61.4f, 3.4f, 5f, 0.8f,
        };
        /// <summary>The two Glass ice doors of the gallery: middle (3) and size (3).</summary>
        public static readonly float[] IceData =
        {
            0f, 22f, 70.6f, 3.4f, 5f, 0.9f,
            0f, 19.4f, 81f, 3.4f, 5f, 0.9f,
        };
        /// <summary>The five cold bowls in the order of the line: the foot of each (3).</summary>
        public static readonly float[] BowlData =
        {
            0f, 19.5f, 67.2f,
            0f, 16.9f, 76.3f,
            0f, 16.9f, 78.9f,
            0f, 14.3f, 86.3f,
            0f, 14.3f, 88.4f,
        };
        /// <summary>Lights: place (3), range, strength, 1 when it throws shadows.</summary>
        public static readonly float[] LightData =
        {
            1.2f, 22.7f, 61.5f, 12f, 1.6f, 0f,
            0f, 21.9f, 79f, 14f, 1.4f, 0f,
            0f, 6.5f, 76f, 20f, 2.2f, 0f,
            3.5f, 3.8f, 114.15f, 12f, 1.6f, 0f,
            0f, 8.5f, 133.4f, 20f, 2.5f, 1f,
            0f, 4.2f, 154.2f, 10f, 1.8f, 0f,
        };
        /// <summary>Painted light: middle (3), half size to the right (3), half size up (3), strength, colour (0 fire, 1 ice blue, 2 daylight), where (0 outside, 1 gallery, 2 hollow and stair, 3 guardian and shrine).</summary>
        public static readonly float[] GlowData =
        {
            0f, 8.6f, 133.4f, 0.55f, 0f, 0f, 0f, 4.4f, 0f, 0.4f, 2f, 3f,
            0f, 8.6f, 133.4f, 0f, 0f, 0.55f, 0f, 4.4f, 0f, 0.4f, 2f, 3f,
        };
        /// <summary>Circles of ground that stay free of grass and stones: x, z, radius.</summary>
        public static readonly float[] BareData =
        {
            0f, 20f, 30f,
            0f, 76f, 36f,
            0f, 122f, 36f,
            0f, 144f, 28f,
        };
        /// <summary>Where he wakes: at the front of the plinth, on the porch inside the hole, inside the guardian door.</summary>
        public static readonly float[] LampData = { 0f, 0f, 1f, 0f, 19.5f, 60.5f, 0f, 0f, 120.6f };
        /// <summary>The way of the plan: place (3) and how he gets there (0 walk, 1 a climb straight up, 4 through a door, 7 the glide).</summary>
        public static readonly float[] RouteData =
        {
            0f, 0f, 1f, 0f,
            -22f, 0f, 2.5f, 0f,
            -22f, 8.5f, 3.7f, 1f,
            -16f, 8.5f, 4.75f, 0f,
            -16f, 17f, 5.95f, 1f,
            -22f, 17f, 7f, 0f,
            -22f, 25.5f, 8.2f, 1f,
            -19f, 25.5f, 9.25f, 0f,
            -19f, 34f, 10.45f, 1f,
            -19f, 34f, 18.4f, 0f,
            0f, 19.5f, 58.2f, 7f,
            0f, 19.5f, 63f, 0f,
            2f, 19.5f, 67.2f, 0f,
            0f, 19.5f, 69.7f, 0f,
            0f, 19.5f, 71.4f, 4f,
            0f, 16.9f, 74.6f, 0f,
            2f, 16.9f, 76.3f, 0f,
            2f, 16.9f, 78.9f, 0f,
            0f, 16.9f, 80.1f, 0f,
            0f, 16.9f, 81.8f, 4f,
            0f, 14.3f, 85f, 0f,
            2f, 14.3f, 86.3f, 0f,
            2f, 14.3f, 88.4f, 0f,
            0f, 14.3f, 89.6f, 0f,
            0f, 14.3f, 93.4f, 4f,
            7f, 14.3f, 94.4f, 0f,
            7f, 14.3f, 95.8f, 0f,
            7f, 0f, 112.4f, 0f,
            0f, 0f, 114.15f, 0f,
            0f, 0f, 93.4f, 4f,
            0f, 0f, 89.6f, 4f,
            4f, 0f, 76f, 0f,
            0f, 0f, 89.6f, 0f,
            0f, 0f, 93.4f, 4f,
            0f, 0f, 114.15f, 4f,
            0f, 0f, 116f, 0f,
            0f, 0f, 119.9f, 4f,
            4.2f, 0f, 133.4f, 0f,
            4.6f, 0f, 140.4f, 0f,
            0f, 0f, 147f, 0f,
            0f, 0f, 151.2f, 4f,
            2.5f, 0f, 154.2f, 0f,
            0f, 0f, 151.2f, 0f,
            0f, 0f, 147f, 4f,
            4.2f, 0f, 133.4f, 0f,
            0f, 0f, 119.9f, 0f,
            0f, 0f, 116f, 4f,
            0f, 0f, 114.15f, 0f,
            0f, 0f, 93.4f, 4f,
            0f, 0f, 89.6f, 4f,
            0f, 0f, 62.4f, 0f,
            0f, 0f, 58.6f, 4f,
            0f, 0f, 54f, 4f,
            0f, 0f, 30f, 0f,
            0f, 0f, 1f, 0f,
        };
        /// <summary>The objects of the place the object system keeps, in the frame of the place; the ids never change.</summary>
        public static ObjSpot[] Objects()
        {
            return new[]
            {
                new ObjSpot { Kind = ObjKind.ColdBrazier, Family = WarFamily.Ember, At = new Vector3(4.5f, 0f, 2.5f), Yaw = 180f, Id = 5001, Link = -1 },
                new ObjSpot { Kind = ObjKind.Stele, Family = WarFamily.Glass, At = new Vector3(-1.6f, 0f, 4.2f), Yaw = 180f, Id = 5002, Link = -1 },
                new ObjSpot { Kind = ObjKind.IcePlug, Family = WarFamily.Ember, At = new Vector3(9.5f, 0f, 30f), Yaw = 200f, Id = 5003, Link = -1 },
                new ObjSpot { Kind = ObjKind.Node, Family = WarFamily.Glass, At = new Vector3(14f, 0f, 46f), Yaw = 30f, Id = 5004, Link = -1 },
                new ObjSpot { Kind = ObjKind.ColdBrazier, Family = WarFamily.Ember, At = new Vector3(-8.2f, 0f, 137.4f), Yaw = 0f, Id = 5005, Link = -1 },
                new ObjSpot { Kind = ObjKind.ColdBrazier, Family = WarFamily.Ember, At = new Vector3(8.2f, 0f, 137.4f), Yaw = 0f, Id = 5006, Link = -1 },
                new ObjSpot { Kind = ObjKind.Breakable, Family = WarFamily.Glass, At = new Vector3(3.2f, 14.3f, 85.4f), Yaw = 0f, Id = 5007, Link = -1 },
                new ObjSpot { Kind = ObjKind.Breakable, Family = WarFamily.Glass, At = new Vector3(-9.2f, 0f, 70f), Yaw = 0f, Id = 5008, Link = -1 },
                new ObjSpot { Kind = ObjKind.Breakable, Family = WarFamily.Glass, At = new Vector3(9.4f, 0f, 82.5f), Yaw = 0f, Id = 5009, Link = -1 },
                new ObjSpot { Kind = ObjKind.Node, Family = WarFamily.Ember, At = new Vector3(-9.4f, 0f, 83f), Yaw = 120f, Id = 5010, Link = -1 },
                new ObjSpot { Kind = ObjKind.EchoChest, Family = WarFamily.Glass, At = new Vector3(-3.6f, 0f, 152.2f), Yaw = 90f, Id = 5011, Link = -1 },
                new ObjSpot { Kind = ObjKind.Breakable, Family = WarFamily.Glass, At = new Vector3(3.6f, 0f, 155.4f), Yaw = 0f, Id = 5012, Link = -1 },
            };
        }
    }
}
