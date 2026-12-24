// Made by tools/look/blender/place_cage.py. Do not change it by hand: change the script and run it again.
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>The numbers of the Stormcage Spire in its own frame: origin on the sand before the lift gate, x across, y up, z goes in, metres.</summary>
    public static partial class PlaceCagePlan
    {
        /// <summary>Numbers kept for each solid box: middle (3), size (3), turn about the upright axis, tilt about its own x axis.</summary>
        public const int SolidStride = 8;
        /// <summary>Numbers kept for each piece: part, place (3), yaw, pitch, scale (3), family (-1 the surface of the part itself).</summary>
        public const int PieceStride = 10;
        public const float CoreHalf = 4f, LiftHalf = 1.6f, HoistX = 15.8f, HoistZ = 22f, HoopRadius = 20.5f, HoopTilt = 18f, PlinthRadius = 26.3995f;
        public static readonly float[] Floors = { 20f, 40f, 60f, 78f };
        public static readonly float[] Radii = { 12f, 12f, 13f, 14f };
        public static readonly float[] HoistStops = { 40f, 60f, 78f };
        /// <summary>Triangles of everything near as it stands (pieces, movers, doors, the hoop), and of the far shape.</summary>
        public const int NearTriangles = 50240, FarTriangles = 1980;
        public static readonly Vector3 BreachCentre = new Vector3(0f, 40f, 22f);
        public static readonly Vector3 GuardianCentre = new Vector3(0f, 78f, 22f);
        public static readonly Vector3 GuardianSpawn = new Vector3(0f, 78f, 31f);
        public static readonly Vector3 ShrineSpot = new Vector3(0f, 79.15f, 40.5f);
        public static readonly Vector3 ShortCutEnd = new Vector3(0f, 0f, 139.5f);
        public static readonly Vector3 Axis = new Vector3(0f, 0f, 22f);
        public static readonly Vector3 CrownTip = new Vector3(0f, 105.4f, 22f);
        public static readonly Vector3 SocketAt = new Vector3(2.9f, 1.45f, 2.6f);
        public static readonly Vector3 BreakerAt = new Vector3(-5.85f, 61.4f, 11.8675f);
        public static readonly Vector3 LiftFoot = new Vector3(0f, 0.3f, 5.6f);
        public static readonly Vector3 LiftHead = new Vector3(0f, 20f, 5.6f);
        public static readonly Vector3 SledHead = new Vector3(0f, 78f, 47.3f);
        public static readonly Vector3 SledFoot = new Vector3(0f, 0.3f, 134f);
        public static readonly Vector3 HoopAt = new Vector3(0f, 89f, 22f);
        public static readonly Vector3 CoilA = new Vector3(-9.0933f, 78f, 27.25f);
        public static readonly Vector3 CoilB = new Vector3(-9.0933f, 78f, 16.75f);
        /// <summary>Every solid box of the place (189).</summary>
        public static readonly float[] SolidData =
        {
            0f, -4f, 22f, 13.6854f, 8f, 51f, 90f, 0f,   // plinth
            0f, -4f, 22f, 13.6854f, 8f, 51f, 60f, 0f,   // plinth
            0f, -4f, 22f, 13.6854f, 8f, 51f, 30f, 0f,   // plinth
            0f, -4f, 22f, 13.6854f, 8f, 51f, 0f, 0f,   // plinth
            0f, -4f, 22f, 13.6854f, 8f, 51f, -30f, 0f,   // plinth
            0f, -4f, 22f, 13.6854f, 8f, 51f, -60f, 0f,   // plinth
            0f, -4f, 136f, 8f, 8f, 12f, 0f, 0f,   // pad
            0f, 1.5f, 22f, 12f, 3f, 12f, 0f, 0f,   // base
            0f, 4.5f, 22f, 10f, 3f, 10f, 0f, 0f,   // base
            0f, 23f, 22f, 8f, 34f, 8f, 0f, 0f,   // core
            0f, 62.75f, 22f, 8f, 29.5f, 8f, 0f, 0f,   // core
            -3.4f, 44f, 18.6f, 1.2f, 8f, 1.2f, 0f, 0f,   // post
            -3.4f, 44f, 25.4f, 1.2f, 8f, 1.2f, 0f, 0f,   // post
            3.4f, 44f, 18.6f, 1.2f, 8f, 1.2f, 0f, 0f,   // post
            3.4f, 44f, 25.4f, 1.2f, 8f, 1.2f, 0f, 0f,   // post
            0f, 19.75f, 22f, 6.6919f, 0.5f, 24.9f, 90f, 0f,   // deck
            0f, 19.75f, 22f, 6.6919f, 0.5f, 24.9f, 60f, 0f,   // deck
            0f, 19.75f, 22f, 6.6919f, 0.5f, 24.9f, 30f, 0f,   // deck
            0f, 19.75f, 22f, 6.6919f, 0.5f, 24.9f, 0f, 0f,   // deck
            0f, 19.75f, 22f, 6.6919f, 0.5f, 24.9f, -30f, 0f,   // deck
            0f, 19.75f, 22f, 6.6919f, 0.5f, 24.9f, -60f, 0f,   // deck
            0f, 28.2f, 22f, 6.6919f, 0.4f, 24.9f, 90f, 0f,   // roof
            0f, 28.2f, 22f, 6.6919f, 0.4f, 24.9f, 60f, 0f,   // roof
            0f, 28.2f, 22f, 6.6919f, 0.4f, 24.9f, 30f, 0f,   // roof
            0f, 28.2f, 22f, 6.6919f, 0.4f, 24.9f, 0f, 0f,   // roof
            0f, 28.2f, 22f, 6.6919f, 0.4f, 24.9f, -30f, 0f,   // roof
            0f, 28.2f, 22f, 6.6919f, 0.4f, 24.9f, -60f, 0f,   // roof
            12.25f, 24.2f, 22f, 3.3513f, 8.4f, 0.5f, 90f, 0f,   // cage wall
            11.8326f, 24.2f, 25.1705f, 3.3513f, 8.4f, 0.5f, 75f, 0f,   // cage wall
            10.6088f, 24.2f, 28.125f, 3.3513f, 8.4f, 0.5f, 60f, 0f,   // cage wall
            8.6621f, 24.2f, 30.6621f, 3.3513f, 8.4f, 0.5f, 45f, 0f,   // cage wall
            6.125f, 24.2f, 32.6088f, 3.3513f, 8.4f, 0.5f, 30f, 0f,   // cage wall
            3.1705f, 24.2f, 33.8326f, 3.3513f, 8.4f, 0.5f, 15f, 0f,   // cage wall
            0f, 24.2f, 34.25f, 3.3513f, 8.4f, 0.5f, 0f, 0f,   // cage wall
            -3.1705f, 24.2f, 33.8326f, 3.3513f, 8.4f, 0.5f, -15f, 0f,   // cage wall
            -6.125f, 24.2f, 32.6088f, 3.3513f, 8.4f, 0.5f, -30f, 0f,   // cage wall
            -8.6621f, 24.2f, 30.6621f, 3.3513f, 8.4f, 0.5f, -45f, 0f,   // cage wall
            -10.6088f, 24.2f, 28.125f, 3.3513f, 8.4f, 0.5f, -60f, 0f,   // cage wall
            -11.8326f, 24.2f, 25.1705f, 3.3513f, 8.4f, 0.5f, -75f, 0f,   // cage wall
            -12.25f, 24.2f, 22f, 3.3513f, 8.4f, 0.5f, -90f, 0f,   // cage wall
            -11.8326f, 24.2f, 18.8295f, 3.3513f, 8.4f, 0.5f, -105f, 0f,   // cage wall
            -10.6088f, 24.2f, 15.875f, 3.3513f, 8.4f, 0.5f, -120f, 0f,   // cage wall
            -8.6621f, 24.2f, 13.3379f, 3.3513f, 8.4f, 0.5f, -135f, 0f,   // cage wall
            -6.125f, 24.2f, 11.3912f, 3.3513f, 8.4f, 0.5f, -150f, 0f,   // cage wall
            -3.1705f, 24.2f, 10.1674f, 3.3513f, 8.4f, 0.5f, -165f, 0f,   // cage wall
            -0f, 24.2f, 9.75f, 3.3513f, 8.4f, 0.5f, -180f, 0f,   // cage wall
            3.1705f, 24.2f, 10.1674f, 3.3513f, 8.4f, 0.5f, -195f, 0f,   // cage wall
            6.125f, 24.2f, 11.3912f, 3.3513f, 8.4f, 0.5f, -210f, 0f,   // cage wall
            8.6621f, 24.2f, 13.3379f, 3.3513f, 8.4f, 0.5f, -225f, 0f,   // cage wall
            10.6088f, 24.2f, 15.875f, 3.3513f, 8.4f, 0.5f, -240f, 0f,   // cage wall
            11.8326f, 24.2f, 18.8295f, 3.3513f, 8.4f, 0.5f, -255f, 0f,   // cage wall
            0f, 39.75f, 22f, 6.6919f, 0.5f, 24.9f, 90f, 0f,   // deck
            0f, 39.75f, 22f, 6.6919f, 0.5f, 24.9f, 60f, 0f,   // deck
            0f, 39.75f, 22f, 6.6919f, 0.5f, 24.9f, 30f, 0f,   // deck
            0f, 39.75f, 22f, 6.6919f, 0.5f, 24.9f, 0f, 0f,   // deck
            0f, 39.75f, 22f, 6.6919f, 0.5f, 24.9f, -30f, 0f,   // deck
            0f, 39.75f, 22f, 6.6919f, 0.5f, 24.9f, -60f, 0f,   // deck
            0f, 48.2f, 22f, 6.6919f, 0.4f, 24.9f, 90f, 0f,   // roof
            0f, 48.2f, 22f, 6.6919f, 0.4f, 24.9f, 60f, 0f,   // roof
            0f, 48.2f, 22f, 6.6919f, 0.4f, 24.9f, 30f, 0f,   // roof
            0f, 48.2f, 22f, 6.6919f, 0.4f, 24.9f, 0f, 0f,   // roof
            0f, 48.2f, 22f, 6.6919f, 0.4f, 24.9f, -30f, 0f,   // roof
            0f, 48.2f, 22f, 6.6919f, 0.4f, 24.9f, -60f, 0f,   // roof
            11.8326f, 44.2f, 25.1705f, 3.3513f, 8.4f, 0.5f, 75f, 0f,   // cage wall
            10.6088f, 44.2f, 28.125f, 3.3513f, 8.4f, 0.5f, 60f, 0f,   // cage wall
            8.6621f, 44.2f, 30.6621f, 3.3513f, 8.4f, 0.5f, 45f, 0f,   // cage wall
            6.125f, 44.2f, 32.6088f, 3.3513f, 8.4f, 0.5f, 30f, 0f,   // cage wall
            3.1705f, 44.2f, 33.8326f, 3.3513f, 8.4f, 0.5f, 15f, 0f,   // cage wall
            0f, 44.2f, 34.25f, 3.3513f, 8.4f, 0.5f, 0f, 0f,   // cage wall
            -3.1705f, 44.2f, 33.8326f, 3.3513f, 8.4f, 0.5f, -15f, 0f,   // cage wall
            -6.125f, 44.2f, 32.6088f, 3.3513f, 8.4f, 0.5f, -30f, 0f,   // cage wall
            -8.6621f, 44.2f, 30.6621f, 3.3513f, 8.4f, 0.5f, -45f, 0f,   // cage wall
            -10.6088f, 44.2f, 28.125f, 3.3513f, 8.4f, 0.5f, -60f, 0f,   // cage wall
            -11.8326f, 44.2f, 25.1705f, 3.3513f, 8.4f, 0.5f, -75f, 0f,   // cage wall
            -12.25f, 44.2f, 22f, 3.3513f, 8.4f, 0.5f, -90f, 0f,   // cage wall
            -11.8326f, 44.2f, 18.8295f, 3.3513f, 8.4f, 0.5f, -105f, 0f,   // cage wall
            -10.6088f, 44.2f, 15.875f, 3.3513f, 8.4f, 0.5f, -120f, 0f,   // cage wall
            -8.6621f, 44.2f, 13.3379f, 3.3513f, 8.4f, 0.5f, -135f, 0f,   // cage wall
            -6.125f, 44.2f, 11.3912f, 3.3513f, 8.4f, 0.5f, -150f, 0f,   // cage wall
            -3.1705f, 44.2f, 10.1674f, 3.3513f, 8.4f, 0.5f, -165f, 0f,   // cage wall
            -0f, 44.2f, 9.75f, 3.3513f, 8.4f, 0.5f, -180f, 0f,   // cage wall
            3.1705f, 44.2f, 10.1674f, 3.3513f, 8.4f, 0.5f, -195f, 0f,   // cage wall
            6.125f, 44.2f, 11.3912f, 3.3513f, 8.4f, 0.5f, -210f, 0f,   // cage wall
            8.6621f, 44.2f, 13.3379f, 3.3513f, 8.4f, 0.5f, -225f, 0f,   // cage wall
            10.6088f, 44.2f, 15.875f, 3.3513f, 8.4f, 0.5f, -240f, 0f,   // cage wall
            11.8326f, 44.2f, 18.8295f, 3.3513f, 8.4f, 0.5f, -255f, 0f,   // cage wall
            0f, 59.75f, 22f, 7.2278f, 0.5f, 26.9f, 90f, 0f,   // deck
            0f, 59.75f, 22f, 7.2278f, 0.5f, 26.9f, 60f, 0f,   // deck
            0f, 59.75f, 22f, 7.2278f, 0.5f, 26.9f, 30f, 0f,   // deck
            0f, 59.75f, 22f, 7.2278f, 0.5f, 26.9f, 0f, 0f,   // deck
            0f, 59.75f, 22f, 7.2278f, 0.5f, 26.9f, -30f, 0f,   // deck
            0f, 59.75f, 22f, 7.2278f, 0.5f, 26.9f, -60f, 0f,   // deck
            0f, 68.2f, 22f, 7.2278f, 0.4f, 26.9f, 90f, 0f,   // roof
            0f, 68.2f, 22f, 7.2278f, 0.4f, 26.9f, 60f, 0f,   // roof
            0f, 68.2f, 22f, 7.2278f, 0.4f, 26.9f, 30f, 0f,   // roof
            0f, 68.2f, 22f, 7.2278f, 0.4f, 26.9f, 0f, 0f,   // roof
            0f, 68.2f, 22f, 7.2278f, 0.4f, 26.9f, -30f, 0f,   // roof
            0f, 68.2f, 22f, 7.2278f, 0.4f, 26.9f, -60f, 0f,   // roof
            12.7985f, 64.2f, 25.4294f, 3.6146f, 8.4f, 0.5f, 75f, 0f,   // cage wall
            11.4748f, 64.2f, 28.625f, 3.6146f, 8.4f, 0.5f, 60f, 0f,   // cage wall
            9.3692f, 64.2f, 31.3692f, 3.6146f, 8.4f, 0.5f, 45f, 0f,   // cage wall
            6.625f, 64.2f, 33.4748f, 3.6146f, 8.4f, 0.5f, 30f, 0f,   // cage wall
            3.4294f, 64.2f, 34.7985f, 3.6146f, 8.4f, 0.5f, 15f, 0f,   // cage wall
            0f, 64.2f, 35.25f, 3.6146f, 8.4f, 0.5f, 0f, 0f,   // cage wall
            -3.4294f, 64.2f, 34.7985f, 3.6146f, 8.4f, 0.5f, -15f, 0f,   // cage wall
            -6.625f, 64.2f, 33.4748f, 3.6146f, 8.4f, 0.5f, -30f, 0f,   // cage wall
            -9.3692f, 64.2f, 31.3692f, 3.6146f, 8.4f, 0.5f, -45f, 0f,   // cage wall
            -11.4748f, 64.2f, 28.625f, 3.6146f, 8.4f, 0.5f, -60f, 0f,   // cage wall
            -12.7985f, 64.2f, 25.4294f, 3.6146f, 8.4f, 0.5f, -75f, 0f,   // cage wall
            -13.25f, 64.2f, 22f, 3.6146f, 8.4f, 0.5f, -90f, 0f,   // cage wall
            -12.7985f, 64.2f, 18.5706f, 3.6146f, 8.4f, 0.5f, -105f, 0f,   // cage wall
            -11.4748f, 64.2f, 15.375f, 3.6146f, 8.4f, 0.5f, -120f, 0f,   // cage wall
            -6.625f, 64.2f, 10.5252f, 3.6146f, 8.4f, 0.5f, -150f, 0f,   // cage wall
            -3.4294f, 64.2f, 9.2015f, 3.6146f, 8.4f, 0.5f, -165f, 0f,   // cage wall
            -0f, 64.2f, 8.75f, 3.6146f, 8.4f, 0.5f, -180f, 0f,   // cage wall
            3.4294f, 64.2f, 9.2015f, 3.6146f, 8.4f, 0.5f, -195f, 0f,   // cage wall
            6.625f, 64.2f, 10.5252f, 3.6146f, 8.4f, 0.5f, -210f, 0f,   // cage wall
            9.3692f, 64.2f, 12.6308f, 3.6146f, 8.4f, 0.5f, -225f, 0f,   // cage wall
            11.4748f, 64.2f, 15.375f, 3.6146f, 8.4f, 0.5f, -240f, 0f,   // cage wall
            12.7985f, 64.2f, 18.5706f, 3.6146f, 8.4f, 0.5f, -255f, 0f,   // cage wall
            0f, 77.75f, 22f, 7.7637f, 0.5f, 28.9f, 90f, 0f,   // deck
            0f, 77.75f, 22f, 7.7637f, 0.5f, 28.9f, 60f, 0f,   // deck
            0f, 77.75f, 22f, 7.7637f, 0.5f, 28.9f, 30f, 0f,   // deck
            0f, 77.75f, 22f, 7.7637f, 0.5f, 28.9f, 0f, 0f,   // deck
            0f, 77.75f, 22f, 7.7637f, 0.5f, 28.9f, -30f, 0f,   // deck
            0f, 77.75f, 22f, 7.7637f, 0.5f, 28.9f, -60f, 0f,   // deck
            13.7644f, 79.7f, 25.6882f, 3.8779f, 3.4f, 0.5f, 75f, 0f,   // cage wall
            12.3409f, 79.7f, 29.125f, 3.8779f, 3.4f, 0.5f, 60f, 0f,   // cage wall
            10.0763f, 79.7f, 32.0763f, 3.8779f, 3.4f, 0.5f, 45f, 0f,   // cage wall
            7.125f, 79.7f, 34.3409f, 3.8779f, 3.4f, 0.5f, 30f, 0f,   // cage wall
            3.6882f, 79.7f, 35.7644f, 3.8779f, 3.4f, 0.5f, 15f, 0f,   // cage wall
            -3.6882f, 79.7f, 35.7644f, 3.8779f, 3.4f, 0.5f, -15f, 0f,   // cage wall
            -7.125f, 79.7f, 34.3409f, 3.8779f, 3.4f, 0.5f, -30f, 0f,   // cage wall
            -10.0763f, 79.7f, 32.0763f, 3.8779f, 3.4f, 0.5f, -45f, 0f,   // cage wall
            -12.3409f, 79.7f, 29.125f, 3.8779f, 3.4f, 0.5f, -60f, 0f,   // cage wall
            -13.7644f, 79.7f, 25.6882f, 3.8779f, 3.4f, 0.5f, -75f, 0f,   // cage wall
            -14.25f, 79.7f, 22f, 3.8779f, 3.4f, 0.5f, -90f, 0f,   // cage wall
            -13.7644f, 79.7f, 18.3118f, 3.8779f, 3.4f, 0.5f, -105f, 0f,   // cage wall
            -12.3409f, 79.7f, 14.875f, 3.8779f, 3.4f, 0.5f, -120f, 0f,   // cage wall
            -10.0763f, 79.7f, 11.9237f, 3.8779f, 3.4f, 0.5f, -135f, 0f,   // cage wall
            -7.125f, 79.7f, 9.6591f, 3.8779f, 3.4f, 0.5f, -150f, 0f,   // cage wall
            -3.6882f, 79.7f, 8.2356f, 3.8779f, 3.4f, 0.5f, -165f, 0f,   // cage wall
            -0f, 79.7f, 7.75f, 3.8779f, 3.4f, 0.5f, -180f, 0f,   // cage wall
            3.6882f, 79.7f, 8.2356f, 3.8779f, 3.4f, 0.5f, -195f, 0f,   // cage wall
            7.125f, 79.7f, 9.6591f, 3.8779f, 3.4f, 0.5f, -210f, 0f,   // cage wall
            10.0763f, 79.7f, 11.9237f, 3.8779f, 3.4f, 0.5f, -225f, 0f,   // cage wall
            12.3409f, 79.7f, 14.875f, 3.8779f, 3.4f, 0.5f, -240f, 0f,   // cage wall
            13.7644f, 79.7f, 18.3118f, 3.8779f, 3.4f, 0.5f, -255f, 0f,   // cage wall
            0f, 30.7f, 22f, 12f, 4.6f, 12f, 0f, 0f,   // collar
            0f, 35f, 22f, 10f, 4f, 10f, 0f, 0f,   // collar
            0f, 50.7f, 22f, 12f, 4.6f, 12f, 0f, 0f,   // collar
            0f, 55f, 22f, 10f, 4f, 10f, 0f, 0f,   // collar
            0f, 19.75f, 9.1f, 12f, 0.5f, 3.8f, 0f, 0f,   // porch
            -3.2999f, 24.2f, 9.6844f, 1.5f, 8.4f, 0.5f, -165f, 0f,   // ladder
            9.0156f, 44.2f, 12.9844f, 1.5f, 8.4f, 0.5f, -225f, 0f,   // ladder
            10.253f, 39.75f, 11.747f, 4.4f, 0.5f, 4f, -225f, 0f,   // porch
            -10.9602f, 59.75f, 11.0398f, 4.4f, 0.5f, 4f, -135f, 0f,   // porch
            -2.1f, 10.75f, 7.5f, 0.4f, 21.5f, 0.4f, 0f, 0f,   // lift mast
            -2f, 1.8f, 3.7f, 0.3f, 3.6f, 0.3f, 0f, 0f,   // gate post
            2.1f, 10.75f, 7.5f, 0.4f, 21.5f, 0.4f, 0f, 0f,   // lift mast
            2f, 1.8f, 3.7f, 0.3f, 3.6f, 0.3f, 0f, 0f,   // gate post
            0f, 3.6f, 3.7f, 4.3f, 0.4f, 0.3f, 0f, 0f,   // gate head
            13.1f, 39.75f, 22f, 2.2f, 0.5f, 3.6f, 0f, 0f,   // bridge
            13.6f, 59.75f, 22f, 1.2f, 0.5f, 3.6f, 0f, 0f,   // bridge
            13.9f, 77.75f, 22f, 0.6f, 0.5f, 3.6f, 0f, 0f,   // bridge
            17.55f, 59.75f, 22f, 0.3f, 43.5f, 3.2f, 0f, 0f,   // hoist guard
            15.8f, 59.75f, 20.2f, 0.4f, 43.5f, 0.4f, 0f, 0f,   // hoist mast
            15.8f, 59.75f, 23.8f, 0.4f, 43.5f, 0.4f, 0f, 0f,   // hoist mast
            13.25f, 66.45f, 22f, 0.5f, 3.9f, 3.6f, 0f, 0f,   // lintel
            0f, 61.6f, 17.2f, 3f, 3.2f, 1.6f, 180f, 0f,   // engine
            -4.8f, 61.6f, 22f, 3f, 3.2f, 1.6f, 270f, 0f,   // engine
            0f, 61.6f, 26.8f, 3f, 3.2f, 1.6f, 0f, 0f,   // engine
            -5.85f, 60.75f, 11.8675f, 0.7f, 1.5f, 0.7f, 0f, 0f,   // breaker
            2.9f, 0.75f, 2.6f, 0.7f, 1.5f, 0.7f, 0f, 0f,   // socket
            -9.0933f, 79.1f, 27.25f, 1f, 2.2f, 1f, 0f, 0f,   // coil
            -9.0933f, 79.1f, 16.75f, 1f, 2.2f, 1f, 0f, 0f,   // coil
            0f, 77.75f, 40.61f, 10f, 0.5f, 10.22f, 0f, 0f,   // bay
            -4.8f, 79.7f, 40.85f, 0.4f, 3.4f, 9.3f, 0f, 0f,   // bay wall
            4.8f, 79.7f, 40.85f, 0.4f, 3.4f, 9.3f, 0f, 0f,   // bay wall
            -3.4f, 79.7f, 45.3f, 3.2f, 3.4f, 0.4f, 0f, 0f,   // bay wall
            3.4f, 79.7f, 45.3f, 3.2f, 3.4f, 0.4f, 0f, 0f,   // bay wall
            0f, 81.4f, 45.3f, 3.6f, 0.4f, 0.4f, 0f, 0f,   // bay head
            0f, 78.55f, 40.5f, 1.2f, 1.1f, 1.2f, 0f, 0f,   // pedestal
            0f, 25.5396f, 76f, 1.4f, 51.0792f, 1.4f, 0f, 0f,   // pylon
            0f, 12.5448f, 105f, 1.4f, 25.0896f, 1.4f, 0f, 0f,   // pylon
            20.7846f, 0.8f, 34f, 1.6f, 1.6f, 1.6f, 60f, 0f,   // anchor
            -20.7846f, 0.8f, 34f, 1.6f, 1.6f, 1.6f, -60f, 0f,   // anchor
            -20.7846f, 0.8f, 10f, 1.6f, 1.6f, 1.6f, -120f, 0f,   // anchor
            20.7846f, 0.8f, 10f, 1.6f, 1.6f, 1.6f, -240f, 0f,   // anchor
        };
        /// <summary>The parts of the kit the pieces are made of.</summary>
        public static readonly string[] PieceNames = { "place_cage_breaker", "place_cage_coil", "place_cage_collar", "place_cage_crown", "place_cage_deck", "place_cage_engine", "place_cage_foot", "place_cage_gem", "place_cage_hang", "place_cage_insul", "place_cage_ladder", "place_cage_panel", "place_cage_porch", "place_cage_shaft", "place_cage_works" };
        /// <summary>Every piece that never moves (149).</summary>
        public static readonly float[] PieceData =
        {
            6, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, -1,   14, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, -1,   3, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, -1,
            13, 0f, 6f, 22f, 0f, 0f, 1f, 1.1667f, 1f, -1,   13, 0f, 20f, 22f, 0f, 0f, 1f, 0.6667f, 1f, -1,   13, 0f, 28.4f, 22f, 0f, 0f, 1f, 0.9667f, 1f, -1,
            13, 0f, 48.4f, 22f, 0f, 0f, 1f, 0.9667f, 1f, -1,   13, 0f, 60f, 22f, 0f, 0f, 1f, 0.6667f, 1f, -1,   13, 0f, 68.4f, 22f, 0f, 0f, 1f, 0.7583f, 1f, -1,
            2, 0f, 28.4f, 22f, 0f, 0f, 1f, 1f, 1f, -1,   2, 0f, 48.4f, 22f, 0f, 0f, 1f, 1f, 1f, -1,   1, 0f, 6.6f, 22f, 0f, 0f, 1f, 1.4222f, 1f, -1,
            1, 0f, 20.3f, 22f, 0f, 0f, 1f, 0.8222f, 1f, -1,   1, 0f, 68.8f, 22f, 0f, 0f, 1f, 0.9333f, 1f, -1,   4, 0f, 20f, 22f, 0f, 0f, 1f, 1f, 1f, -1,
            4, 0f, 28.4f, 22f, 19f, 0f, 1f, 0.8f, 1f, -1,   11, 0f, 20f, 22f, 90f, 0f, 1f, 1f, 1f, -1,   11, 0f, 20f, 22f, 75f, 0f, 1f, 1f, 1f, -1,
            11, 0f, 20f, 22f, 60f, 0f, 1f, 1f, 1f, -1,   11, 0f, 20f, 22f, 45f, 0f, 1f, 1f, 1f, -1,   11, 0f, 20f, 22f, 30f, 0f, 1f, 1f, 1f, -1,
            11, 0f, 20f, 22f, 15f, 0f, 1f, 1f, 1f, -1,   11, 0f, 20f, 22f, 0f, 0f, 1f, 1f, 1f, -1,   11, 0f, 20f, 22f, -15f, 0f, 1f, 1f, 1f, -1,
            11, 0f, 20f, 22f, -30f, 0f, 1f, 1f, 1f, -1,   11, 0f, 20f, 22f, -45f, 0f, 1f, 1f, 1f, -1,   11, 0f, 20f, 22f, -60f, 0f, 1f, 1f, 1f, -1,
            11, 0f, 20f, 22f, -75f, 0f, 1f, 1f, 1f, -1,   11, 0f, 20f, 22f, -90f, 0f, 1f, 1f, 1f, -1,   11, 0f, 20f, 22f, -105f, 0f, 1f, 1f, 1f, -1,
            11, 0f, 20f, 22f, -120f, 0f, 1f, 1f, 1f, -1,   11, 0f, 20f, 22f, -135f, 0f, 1f, 1f, 1f, -1,   11, 0f, 20f, 22f, -150f, 0f, 1f, 1f, 1f, -1,
            11, 0f, 20f, 22f, -165f, 0f, 1f, 1f, 1f, -1,   11, 0f, 20f, 22f, -180f, 0f, 1f, 1f, 1f, -1,   11, 0f, 20f, 22f, -195f, 0f, 1f, 1f, 1f, -1,
            11, 0f, 20f, 22f, -210f, 0f, 1f, 1f, 1f, -1,   11, 0f, 20f, 22f, -225f, 0f, 1f, 1f, 1f, -1,   11, 0f, 20f, 22f, -240f, 0f, 1f, 1f, 1f, -1,
            11, 0f, 20f, 22f, -255f, 0f, 1f, 1f, 1f, -1,   4, 0f, 40f, 22f, 37f, 0f, 1f, 1f, 1f, -1,   4, 0f, 48.4f, 22f, 56f, 0f, 1f, 0.8f, 1f, -1,
            11, 0f, 40f, 22f, 75f, 0f, 1f, 1f, 1f, -1,   11, 0f, 40f, 22f, 60f, 0f, 1f, 1f, 1f, -1,   11, 0f, 40f, 22f, 45f, 0f, 1f, 1f, 1f, -1,
            11, 0f, 40f, 22f, 30f, 0f, 1f, 1f, 1f, -1,   11, 0f, 40f, 22f, 15f, 0f, 1f, 1f, 1f, -1,   11, 0f, 40f, 22f, 0f, 0f, 1f, 1f, 1f, -1,
            11, 0f, 40f, 22f, -15f, 0f, 1f, 1f, 1f, -1,   11, 0f, 40f, 22f, -30f, 0f, 1f, 1f, 1f, -1,   11, 0f, 40f, 22f, -45f, 0f, 1f, 1f, 1f, -1,
            11, 0f, 40f, 22f, -60f, 0f, 1f, 1f, 1f, -1,   11, 0f, 40f, 22f, -75f, 0f, 1f, 1f, 1f, -1,   11, 0f, 40f, 22f, -90f, 0f, 1f, 1f, 1f, -1,
            11, 0f, 40f, 22f, -105f, 0f, 1f, 1f, 1f, -1,   11, 0f, 40f, 22f, -120f, 0f, 1f, 1f, 1f, -1,   11, 0f, 40f, 22f, -135f, 0f, 1f, 1f, 1f, -1,
            11, 0f, 40f, 22f, -150f, 0f, 1f, 1f, 1f, -1,   11, 0f, 40f, 22f, -165f, 0f, 1f, 1f, 1f, -1,   11, 0f, 40f, 22f, -180f, 0f, 1f, 1f, 1f, -1,
            11, 0f, 40f, 22f, -195f, 0f, 1f, 1f, 1f, -1,   11, 0f, 40f, 22f, -210f, 0f, 1f, 1f, 1f, -1,   11, 0f, 40f, 22f, -225f, 0f, 1f, 1f, 1f, -1,
            11, 0f, 40f, 22f, -240f, 0f, 1f, 1f, 1f, -1,   11, 0f, 40f, 22f, -255f, 0f, 1f, 1f, 1f, -1,   4, 0f, 60f, 22f, 74f, 0f, 1.0833f, 1f, 1.0833f, -1,
            4, 0f, 68.4f, 22f, 93f, 0f, 1.0833f, 0.8f, 1.0833f, -1,   11, 0f, 60f, 22f, 75f, 0f, 1.0833f, 1f, 1.0833f, -1,   11, 0f, 60f, 22f, 60f, 0f, 1.0833f, 1f, 1.0833f, -1,
            11, 0f, 60f, 22f, 45f, 0f, 1.0833f, 1f, 1.0833f, -1,   11, 0f, 60f, 22f, 30f, 0f, 1.0833f, 1f, 1.0833f, -1,   11, 0f, 60f, 22f, 15f, 0f, 1.0833f, 1f, 1.0833f, -1,
            11, 0f, 60f, 22f, 0f, 0f, 1.0833f, 1f, 1.0833f, -1,   11, 0f, 60f, 22f, -15f, 0f, 1.0833f, 1f, 1.0833f, -1,   11, 0f, 60f, 22f, -30f, 0f, 1.0833f, 1f, 1.0833f, -1,
            11, 0f, 60f, 22f, -45f, 0f, 1.0833f, 1f, 1.0833f, -1,   11, 0f, 60f, 22f, -60f, 0f, 1.0833f, 1f, 1.0833f, -1,   11, 0f, 60f, 22f, -75f, 0f, 1.0833f, 1f, 1.0833f, -1,
            11, 0f, 60f, 22f, -90f, 0f, 1.0833f, 1f, 1.0833f, -1,   11, 0f, 60f, 22f, -105f, 0f, 1.0833f, 1f, 1.0833f, -1,   11, 0f, 60f, 22f, -120f, 0f, 1.0833f, 1f, 1.0833f, -1,
            11, 0f, 60f, 22f, -150f, 0f, 1.0833f, 1f, 1.0833f, -1,   11, 0f, 60f, 22f, -165f, 0f, 1.0833f, 1f, 1.0833f, -1,   11, 0f, 60f, 22f, -180f, 0f, 1.0833f, 1f, 1.0833f, -1,
            11, 0f, 60f, 22f, -195f, 0f, 1.0833f, 1f, 1.0833f, -1,   11, 0f, 60f, 22f, -210f, 0f, 1.0833f, 1f, 1.0833f, -1,   11, 0f, 60f, 22f, -225f, 0f, 1.0833f, 1f, 1.0833f, -1,
            11, 0f, 60f, 22f, -240f, 0f, 1.0833f, 1f, 1.0833f, -1,   11, 0f, 60f, 22f, -255f, 0f, 1.0833f, 1f, 1.0833f, -1,   4, 0f, 78f, 22f, 111f, 0f, 1.1667f, 1f, 1.1667f, -1,
            11, 0f, 78f, 22f, 75f, 0f, 1.1667f, 0.4048f, 1.1667f, -1,   11, 0f, 78f, 22f, 60f, 0f, 1.1667f, 0.4048f, 1.1667f, -1,   11, 0f, 78f, 22f, 45f, 0f, 1.1667f, 0.4048f, 1.1667f, -1,
            11, 0f, 78f, 22f, 30f, 0f, 1.1667f, 0.4048f, 1.1667f, -1,   11, 0f, 78f, 22f, 15f, 0f, 1.1667f, 0.4048f, 1.1667f, -1,   11, 0f, 78f, 22f, -15f, 0f, 1.1667f, 0.4048f, 1.1667f, -1,
            11, 0f, 78f, 22f, -30f, 0f, 1.1667f, 0.4048f, 1.1667f, -1,   11, 0f, 78f, 22f, -45f, 0f, 1.1667f, 0.4048f, 1.1667f, -1,   11, 0f, 78f, 22f, -60f, 0f, 1.1667f, 0.4048f, 1.1667f, -1,
            11, 0f, 78f, 22f, -75f, 0f, 1.1667f, 0.4048f, 1.1667f, -1,   11, 0f, 78f, 22f, -90f, 0f, 1.1667f, 0.4048f, 1.1667f, -1,   11, 0f, 78f, 22f, -105f, 0f, 1.1667f, 0.4048f, 1.1667f, -1,
            11, 0f, 78f, 22f, -120f, 0f, 1.1667f, 0.4048f, 1.1667f, -1,   11, 0f, 78f, 22f, -135f, 0f, 1.1667f, 0.4048f, 1.1667f, -1,   11, 0f, 78f, 22f, -150f, 0f, 1.1667f, 0.4048f, 1.1667f, -1,
            11, 0f, 78f, 22f, -165f, 0f, 1.1667f, 0.4048f, 1.1667f, -1,   11, 0f, 78f, 22f, -180f, 0f, 1.1667f, 0.4048f, 1.1667f, -1,   11, 0f, 78f, 22f, -195f, 0f, 1.1667f, 0.4048f, 1.1667f, -1,
            11, 0f, 78f, 22f, -210f, 0f, 1.1667f, 0.4048f, 1.1667f, -1,   11, 0f, 78f, 22f, -225f, 0f, 1.1667f, 0.4048f, 1.1667f, -1,   11, 0f, 78f, 22f, -240f, 0f, 1.1667f, 0.4048f, 1.1667f, -1,
            11, 0f, 78f, 22f, -255f, 0f, 1.1667f, 0.4048f, 1.1667f, -1,   8, 0f, 28.4f, 22f, 0f, 0f, 1f, 1f, 1f, -1,   8, 0f, 48.4f, 22f, 0f, 0f, 1f, 1f, 1f, -1,
            8, 0f, 68.4f, 22f, 0f, 0f, 1.0833f, 0.8182f, 1.0833f, -1,   10, 0f, 20f, 22f, -165f, 0f, 1f, 1f, 1f, -1,   10, 0f, 40f, 22f, -225f, 0f, 1f, 1f, 1f, -1,
            12, 8.8388f, 40f, 13.1612f, -225f, 0f, 1f, 1f, 1f, -1,   12, -9.5459f, 60f, 12.4541f, -135f, 0f, 1f, 1f, 1f, -1,   5, 0f, 60f, 18f, 180f, 0f, 1f, 1f, 1f, -1,
            7, 0f, 62.25f, 17.35f, 180f, 0f, 1.5f, 1.5f, 1.5f, 2,   7, 0f, 61.2f, 16.48f, 180f, 90f, 0.55f, 0.55f, 0.55f, 1,   5, -4f, 60f, 22f, 270f, 0f, 1f, 1f, 1f, -1,
            7, -4.65f, 62.25f, 22f, 310f, 0f, 1.5f, 1.5f, 1.5f, 3,   7, -5.52f, 61.2f, 22f, 270f, 90f, 0.55f, 0.55f, 0.55f, 0,   5, 0f, 60f, 26f, 0f, 0f, 1f, 1f, 1f, -1,
            7, 0f, 62.25f, 26.65f, 80f, 0f, 1.5f, 1.5f, 1.5f, 2,   7, 0f, 61.2f, 27.52f, 0f, 90f, 0.55f, 0.55f, 0.55f, 1,   0, -5.85f, 60f, 11.8675f, 40f, 0f, 1f, 1f, 1f, -1,
            0, 2.9f, 0f, 2.6f, 200f, 0f, 1f, 1f, 1f, -1,   0, -9.0933f, 78f, 27.25f, 90f, 0f, 1.45f, 1.45f, 1.45f, -1,   0, -9.0933f, 78f, 16.75f, 90f, 0f, 1.45f, 1.45f, 1.45f, -1,
            9, 14.9043f, 52.512f, 30.605f, 30f, 0f, 1f, 1f, 1f, -1,   9, 17.5924f, 28.0371f, 32.157f, 30f, 0f, 1f, 1f, 1f, -1,   9, -14.9043f, 52.512f, 30.605f, 150f, 0f, 1f, 1f, 1f, -1,
            9, -17.5924f, 28.0371f, 32.157f, 150f, 0f, 1f, 1f, 1f, -1,   9, -14.9043f, 52.512f, 13.395f, 210f, 0f, 1f, 1f, 1f, -1,   9, -17.5924f, 28.0371f, 11.843f, 210f, 0f, 1f, 1f, 1f, -1,
            9, 14.9043f, 52.512f, 13.395f, 330f, 0f, 1f, 1f, 1f, -1,   9, 17.5924f, 28.0371f, 11.843f, 330f, 0f, 1f, 1f, 1f, -1,   9, 10.1487f, 17.7f, 25.6938f, 0f, 0f, 1f, 1f, 1f, -1,
            9, -8.2733f, 17.7f, 28.9421f, 70f, 0f, 1f, 1f, 1f, -1,   9, -1.8754f, 17.7f, 11.3641f, 140f, 0f, 1f, 1f, 1f, -1,   9, 3.6938f, 37.7f, 32.1487f, 0f, 0f, 1f, 1f, 1f, -1,
            9, -10.6359f, 37.7f, 20.1246f, 70f, 0f, 1f, 1f, 1f, -1,   9, 6.9421f, 37.7f, 13.7267f, 140f, 0f, 1f, 1f, 1f, -1,   9, -5.9f, 57.7f, 32.2191f, 0f, 0f, 1f, 1f, 1f, -1,
            9, -5.9f, 57.7f, 11.7809f, 70f, 0f, 1f, 1f, 1f, -1,   9, 11.8f, 57.7f, 22f, 140f, 0f, 1f, 1f, 1f, -1,
        };
        /// <summary>The five doors (lift gate, wheel door, top dock, shrine door, sled gate): middle (3) and size (3) when shut.</summary>
        public static readonly float[] DoorData =
        {
            0f, 1.7f, 3.7f, 3.7f, 3.4f, 0.4f,
            13.25f, 62.25f, 22f, 0.5f, 4.5f, 3.5f,
            14.2f, 79.6f, 22f, 0.5f, 3.2f, 3.7f,
            0f, 79.6f, 36.2f, 3.7f, 3.2f, 0.5f,
            0f, 79.6f, 45.3f, 3.6f, 3.2f, 0.5f,
        };
        /// <summary>Lights: place (3), range, strength, 1 when it throws shadows.</summary>
        public static readonly float[] LightData =
        {
            1.6f, 2.6f, 2f, 12f, 2f, 0f,
            -2f, 22.6f, 8.4f, 12f, 1.8f, 0f,
            -7.5f, 65.2f, 15f, 20f, 2.5f, 1f,
            0f, 43.2f, 22f, 20f, 2.2f, 0f,
            0f, 83.5f, 22f, 20f, 2.2f, 0f,
            0f, 80.7f, 40.5f, 9f, 2f, 0f,
        };
        /// <summary>Painted light: middle (3), half across (3), half along (3), strength, colour (0 storm, 1 pale), kind (1 a line, 0 a round light).</summary>
        public static readonly float[] GlowData =
        {
            0f, 32.88f, 15.8f, 0f, -0.09f, 0f, 6f, 0f, 0f, 0.9f, 0f, 1f,
            -6.2f, 32.88f, 20.2f, 0f, 0.09f, 0f, 0f, 0f, 4.2f, 0.7f, 0f, 1f,
            6.2f, 32.88f, 20.2f, 0f, 0.09f, 0f, 0f, 0f, 4.2f, 0.7f, 0f, 1f,
            0f, 36.88f, 16.8f, 0f, -0.09f, 0f, 5f, 0f, 0f, 0.9f, 0f, 1f,
            -5.2f, 36.88f, 20.5f, 0f, 0.09f, 0f, 0f, 0f, 3.5f, 0.7f, 0f, 1f,
            5.2f, 36.88f, 20.5f, 0f, 0.09f, 0f, 0f, 0f, 3.5f, 0.7f, 0f, 1f,
            0f, 52.88f, 15.8f, 0f, -0.09f, 0f, 6f, 0f, 0f, 0.9f, 0f, 1f,
            -6.2f, 52.88f, 20.2f, 0f, 0.09f, 0f, 0f, 0f, 4.2f, 0.7f, 0f, 1f,
            6.2f, 52.88f, 20.2f, 0f, 0.09f, 0f, 0f, 0f, 4.2f, 0.7f, 0f, 1f,
            0f, 56.88f, 16.8f, 0f, -0.09f, 0f, 5f, 0f, 0f, 0.9f, 0f, 1f,
            -5.2f, 56.88f, 20.5f, 0f, 0.09f, 0f, 0f, 0f, 3.5f, 0.7f, 0f, 1f,
            5.2f, 56.88f, 20.5f, 0f, 0.09f, 0f, 0f, 0f, 3.5f, 0.7f, 0f, 1f,
            -4.2129f, 24.25f, 9.5537f, -0.0676f, 0f, 0.0181f, 0f, 4.05f, 0f, 0.85f, 0f, 1f,
            -2.5747f, 24.25f, 9.1147f, -0.0676f, 0f, 0.0181f, 0f, 4.05f, 0f, 0.85f, 0f, 1f,
            8.6724f, 44.25f, 12.1284f, -0.0495f, 0f, -0.0495f, 0f, 4.05f, 0f, 0.85f, 0f, 1f,
            9.8716f, 44.25f, 13.3276f, -0.0495f, 0f, -0.0495f, 0f, 4.05f, 0f, 0.85f, 0f, 1f,
            0f, 20.03f, 7.32f, 0f, 0f, 0.08f, 6f, 0f, 0f, 0.8f, 0f, 1f,
            0f, 19.75f, 7.17f, 0f, -0.1f, 0f, 6f, 0f, 0f, 0.8f, 0f, 1f,
            11.7097f, 39.75f, 10.2903f, -0f, 0.1f, 0f, 1.5556f, 0f, 1.5556f, 0.9f, 0f, 1f,
            11.7097f, 40.03f, 10.2903f, -0.0495f, 0f, 0.0495f, 1.5556f, 0f, 1.5556f, 0.7f, 0f, 1f,
            -12.4168f, 59.75f, 9.5832f, 0f, 0.1f, 0f, 1.5556f, 0f, -1.5556f, 0.9f, 0f, 1f,
            -12.4168f, 60.03f, 9.5832f, 0.0495f, -0f, 0.0495f, 1.5556f, 0f, -1.5556f, 0.7f, 0f, 1f,
            -2.1f, 10.95f, 7.26f, 0.06f, 0f, 0f, 0f, 10.35f, 0f, 0.55f, 0f, 1f,
            2.1f, 10.95f, 7.26f, 0.06f, 0f, 0f, 0f, 10.35f, 0f, 0.55f, 0f, 1f,
            15.56f, 60.75f, 20.2f, 0f, 0f, -0.06f, 0f, 20.25f, 0f, 0.5f, 0f, 1f,
            15.56f, 60.75f, 23.8f, 0f, 0f, -0.06f, 0f, 20.25f, 0f, 0.5f, 0f, 1f,
            -4.07f, 43.95f, 18.6f, 0f, 0f, -0.07f, 0f, 3.65f, 0f, 0.7f, 0f, 1f,
            -3.4f, 43.95f, 17.93f, 0.07f, 0f, 0f, 0f, 3.65f, 0f, 0.7f, 0f, 1f,
            -4.07f, 43.95f, 25.4f, 0f, 0f, -0.07f, 0f, 3.65f, 0f, 0.7f, 0f, 1f,
            -3.4f, 43.95f, 26.07f, 0.07f, 0f, 0f, 0f, 3.65f, 0f, 0.7f, 0f, 1f,
            4.07f, 43.95f, 18.6f, 0f, 0f, -0.07f, 0f, 3.65f, 0f, 0.7f, 0f, 1f,
            3.4f, 43.95f, 17.93f, 0.07f, 0f, 0f, 0f, 3.65f, 0f, 0.7f, 0f, 1f,
            4.07f, 43.95f, 25.4f, 0f, 0f, -0.07f, 0f, 3.65f, 0f, 0.7f, 0f, 1f,
            3.4f, 43.95f, 26.07f, 0.07f, 0f, 0f, 0f, 3.65f, 0f, 0.7f, 0f, 1f,
            6.3748f, 78.14f, 24.6405f, -0.0268f, 0f, 0.0647f, 4.1575f, 0f, 1.7221f, 0.5f, 0f, 1f,
            2.6405f, 78.14f, 28.3748f, -0.0647f, 0f, 0.0268f, 1.7221f, 0f, 4.1575f, 0.5f, 0f, 1f,
            -2.6405f, 78.14f, 28.3748f, -0.0647f, 0f, -0.0268f, -1.7221f, 0f, 4.1575f, 0.5f, 0f, 1f,
            -6.3748f, 78.14f, 24.6405f, -0.0268f, 0f, -0.0647f, -4.1575f, 0f, 1.7221f, 0.5f, 0f, 1f,
            -6.3748f, 78.14f, 19.3595f, 0.0268f, 0f, -0.0647f, -4.1575f, 0f, -1.7221f, 0.5f, 0f, 1f,
            -2.6405f, 78.14f, 15.6252f, 0.0647f, 0f, -0.0268f, -1.7221f, 0f, -4.1575f, 0.5f, 0f, 1f,
            2.6405f, 78.14f, 15.6252f, 0.0647f, -0f, 0.0268f, 1.7221f, 0f, -4.1575f, 0.5f, 0f, 1f,
            6.3748f, 78.14f, 19.3595f, 0.0268f, -0f, 0.0647f, 4.1575f, 0f, -1.7221f, 0.5f, 0f, 1f,
            -1.05f, 71.213f, 55.75f, -0.06f, 0f, 0f, 0f, -6.587f, 6.25f, 0.5f, 0f, 1f,
            1.05f, 71.213f, 55.75f, -0.06f, 0f, 0f, 0f, -6.587f, 6.25f, 0.5f, 0f, 1f,
            0.735f, 78.26f, 40.9244f, -0.0433f, 0f, -0.025f, -0.245f, 0f, 0.4244f, 0.9f, 1f, 1f,
            0f, 78.26f, 41.3487f, 0f, 0f, -0.05f, -0.49f, 0f, 0f, 0.9f, 1f, 1f,
            -0.735f, 78.26f, 40.9244f, 0.0433f, 0f, -0.025f, -0.245f, 0f, -0.4244f, 0.9f, 1f, 1f,
            -0.735f, 78.26f, 40.0756f, 0.0433f, -0f, 0.025f, 0.245f, 0f, -0.4244f, 0.9f, 1f, 1f,
            -0f, 78.26f, 39.6513f, 0f, 0f, 0.05f, 0.49f, 0f, 0f, 0.9f, 1f, 1f,
            0.735f, 78.26f, 40.0756f, -0.0433f, 0f, 0.025f, 0.245f, 0f, 0.4244f, 0.9f, 1f, 1f,
        };
        /// <summary>Where he wakes: before the gate, on the porch of the lift, in the wheel room, on the top ring.</summary>
        public static readonly float[] LampData = { 0f, 0f, -1.5f, 2.5f, 20f, 8.6f, -6.7175f, 60f, 15.2825f, 10.5f, 78f, 22f };
        /// <summary>The two anchor rings: where he stands (3), out under the porch (3), up past its lip (3), down on it (3), the ring (3).</summary>
        public static readonly float[] RingData =
        {
            4.5f, 37f, 17.5f, 12.3037f, 37f, 9.6963f, 12.3037f, 40.4f, 9.6963f, 10.748f, 40.05f, 11.252f, 12.3037f, 38.5f, 9.6963f,
            -4.5f, 57f, 17.5f, -13.0108f, 57f, 8.9892f, -13.0108f, 60.4f, 8.9892f, -11.4551f, 60.05f, 10.5449f, -13.0108f, 58.5f, 8.9892f,
        };
        /// <summary>The three engines of the wheel: foot on the shaft (x, z), yaw, the family it shows, the family it wants (Ember 0, Storm 1, Void 2, Glass 3).</summary>
        public static readonly float[] EngineData =
        {
            0f, 18f, 180f, 2, 1,
            -4f, 22f, 270f, 3, 0,
            0f, 26f, 0f, 2, 1,
        };
        /// <summary>The way of the plan: place (3) and how he gets there (0 walk, 1 climb, 2 ride, 3 the pull of a ring, 4 through a door).</summary>
        public static readonly float[] RouteData =
        {
            0f, 0f, -2f, 0f,
            0f, 0f, 3f, 0f,
            0f, 0.3f, 5.6f, 4f,
            0f, 20f, 5.6f, 2f,
            0f, 20f, 8.4f, 0f,
            -3.4941f, 20f, 8.96f, 0f,
            -3.0799f, 28.4f, 10.5055f, 1f,
            -3f, 28.4f, 15.5f, 0f,
            -3f, 33f, 16.5f, 1f,
            -3f, 37f, 17.5f, 1f,
            4.5f, 37f, 17.5f, 0f,
            10.748f, 40.05f, 11.252f, 3f,
            9.5459f, 40f, 12.4541f, 0f,
            8.4146f, 48.4f, 13.5854f, 1f,
            3f, 48.4f, 15.5f, 0f,
            3f, 53f, 16.5f, 1f,
            3f, 57f, 17.5f, 1f,
            -4.5f, 57f, 17.5f, 0f,
            -11.4551f, 60.05f, 10.5449f, 3f,
            -7.3539f, 60f, 14.6461f, 0f,
            -1.3361f, 60f, 12.4934f, 0f,
            6.7882f, 60f, 15.2118f, 0f,
            11.5f, 60f, 22f, 0f,
            15.8f, 60f, 22f, 4f,
            15.8f, 40f, 22f, 2f,
            10.5f, 40f, 22f, 0f,
            0f, 40f, 22f, 0f,
            10.5f, 40f, 22f, 0f,
            15.8f, 40f, 22f, 0f,
            15.8f, 78f, 22f, 2f,
            11.5f, 78f, 22f, 4f,
            0f, 78f, 22f, 0f,
            0f, 78f, 34.6f, 0f,
            0f, 78f, 37.6f, 4f,
            0f, 78f, 39.2f, 0f,
            2.4f, 78f, 39.2f, 0f,
            2.4f, 78f, 43.4f, 0f,
            0f, 78f, 44.2f, 0f,
            0f, 78f, 47.3f, 4f,
            0f, 0.3f, 134f, 2f,
            0f, 0f, 139.5f, 0f,
        };
        /// <summary>The objects of the place in its own frame; the ids never change.</summary>
        public static ObjSpot[] Objects()
        {
            return new[]
            {
                new ObjSpot { Kind = ObjKind.DeadLift, Family = WarFamily.Storm, At = new Vector3(2.9f, 0f, 2.6f), Yaw = 180f, Id = 4001, Link = -1 },
                new ObjSpot { Kind = ObjKind.AnchorRing, Family = WarFamily.Void, At = new Vector3(12.3037f, 38.5f, 9.6963f), Yaw = -225f, Id = 4002, Link = -1 },
                new ObjSpot { Kind = ObjKind.AnchorRing, Family = WarFamily.Void, At = new Vector3(-13.0108f, 58.5f, 8.9892f), Yaw = -135f, Id = 4003, Link = -1 },
                new ObjSpot { Kind = ObjKind.WheelLock, Family = WarFamily.Void, At = new Vector3(0f, 60f, 16.4f), Yaw = 180f, Id = 4004, Link = -1 },
                new ObjSpot { Kind = ObjKind.WheelLock, Family = WarFamily.Glass, At = new Vector3(-5.6f, 60f, 22f), Yaw = 270f, Id = 4005, Link = -1 },
                new ObjSpot { Kind = ObjKind.WheelLock, Family = WarFamily.Void, At = new Vector3(0f, 60f, 27.6f), Yaw = 0f, Id = 4006, Link = -1 },
                new ObjSpot { Kind = ObjKind.Node, Family = WarFamily.Storm, At = new Vector3(-5.85f, 60f, 11.8675f), Yaw = 0f, Id = 4007, Link = -1 },
                new ObjSpot { Kind = ObjKind.DeadBeacon, Family = WarFamily.Storm, At = new Vector3(-9.0933f, 78f, 27.25f), Yaw = 0f, Id = 4008, Link = -1 },
                new ObjSpot { Kind = ObjKind.DeadBeacon, Family = WarFamily.Storm, At = new Vector3(-9.0933f, 78f, 16.75f), Yaw = 0f, Id = 4009, Link = -1 },
                new ObjSpot { Kind = ObjKind.Stele, Family = WarFamily.Storm, At = new Vector3(-3.2f, 0f, 1.2f), Yaw = 180f, Id = 4010, Link = -1 },
                new ObjSpot { Kind = ObjKind.EchoChest, Family = WarFamily.Storm, At = new Vector3(-1.6497f, 60f, 31.3557f), Yaw = 190f, Id = 4011, Link = -1 },
                new ObjSpot { Kind = ObjKind.Breakable, Family = WarFamily.Storm, At = new Vector3(-4.2f, 20f, 8.4f), Yaw = 0f, Id = 4012, Link = -1 },
                new ObjSpot { Kind = ObjKind.Breakable, Family = WarFamily.Storm, At = new Vector3(4.5f, 40f, 29.7942f), Yaw = 0f, Id = 4013, Link = -1 },
                new ObjSpot { Kind = ObjKind.Breakable, Family = WarFamily.Storm, At = new Vector3(3.6f, 78f, 43.6f), Yaw = 0f, Id = 4014, Link = -1 },
            };
        }
    }
}
